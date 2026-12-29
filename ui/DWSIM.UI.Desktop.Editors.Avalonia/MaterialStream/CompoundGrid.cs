using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using DWSIM.ExtensionMethods;
using DWSIM.Interfaces;
using DWSIM.Localization;
using CompoundAmounts = DWSIM.Thermodynamics.Streams.CompoundAmounts;
using MaterialStream = DWSIM.Thermodynamics.Streams.MaterialStream;

namespace DWSIM.UI.Desktop.Editors
{

    /// <summary>
    /// Compound amounts of one phase, on the basis the editor selects: the two column
    /// Compound / Amount table of the WinForms material stream editor.
    ///
    /// Editing writes to the rows only; <see cref="Amounts"/> is what the editor hands to
    /// CompoundAmounts.Apply when the user accepts the changes, which is how the WinForms
    /// editor commits as well.
    /// </summary>
    public sealed class CompoundGrid : DataGrid
    {

        public sealed class Row : INotifyPropertyChanged
        {
            private double _amount;

            public Row(string compound, double amount, string format)
            {
                Compound = compound;
                _amount = amount;
                Format = format;
            }

            public string Compound { get; private set; }
            public string Format { get; set; }

            public double Value { get { return _amount; } }

            /// <summary>The amount as shown and typed, in the number format of the flowsheet.</summary>
            public string Amount
            {
                get { 
                    return _amount.ToString(Format, CultureInfo.CurrentCulture); 
                }
                set
                {
                    if (value.IsValidDoubleFlexible()) _amount = value.ToDoubleFromCurrent();
                    Raise(nameof(Amount));
                }
            }

            /// <summary>Sets the amount without going through the text.</summary>
            public void Set(double amount)
            {
                _amount = amount;
                Raise(nameof(Amount));
            }

            public event PropertyChangedEventHandler PropertyChanged;
            private void Raise(string name)
            {
                if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(name));
            }
        }

        private readonly ObservableCollection<Row> _rows = new ObservableCollection<Row>();
        private readonly IUnitsOfMeasure _su;
        private readonly string _nf;

        private MaterialStream _stream;
        private IPhase _phase;
        private CompoundAmounts.Basis _basis = CompoundAmounts.Basis.MoleFractions;
        private bool _percentage;

        /// <summary>
        /// Avalonia looks the control theme up by the exact type of the control, so a DataGrid
        /// subclass gets no template and renders as an empty rectangle. This points the lookup
        /// back at DataGrid.
        /// </summary>
        protected override System.Type StyleKeyOverride { get { return typeof(DataGrid); } }

        public CompoundGrid(IUnitsOfMeasure su, string numberFormat, bool editable)
        {
            _su = su;
            _nf = numberFormat;

            AutoGenerateColumns = false;
            CanUserSortColumns = false;
            IsReadOnly = !editable;
            ItemsSource = _rows;
            
            Columns.Add(new DataGridTextColumn
            {
                Header = "Compound",
                Binding = new Binding(nameof(Row.Compound)) { Mode = BindingMode.OneWay},
                IsReadOnly = true,
                Width = new DataGridLength(60, DataGridLengthUnitType.Star)
            });

            Columns.Add(new DataGridTextColumn
            {
                Header = "Amount",
                Binding = new Binding(nameof(Row.Amount))
                {
                    Mode = editable ? BindingMode.TwoWay : BindingMode.OneWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.LostFocus
                },
                IsReadOnly = !editable,
                Width = new DataGridLength(40, DataGridLengthUnitType.Star)
            });

            CellEditEnded += (s, e) => { if (Edited != null) Edited(); };

            // Enter commits the cell and drops straight into editing the amount below, so a whole
            // column of compositions can be typed quickly: type, Enter, type, Enter, as the
            // WinForms grid allows. Handled in the tunnel phase so the grid's own Enter handling
            // (which would only commit and move) does not also run and move the selection twice.
            AddHandler(KeyDownEvent, OnEnterEditNext, RoutingStrategies.Tunnel, handledEventsToo: true);

            // Ctrl+C copies the column as compound<TAB>amount lines, Ctrl+V takes a column copied from a
            // spreadsheet or from another stream, as the WinForms grid does; the menu offers the same
            AddHandler(KeyDownEvent, OnCopyPaste, RoutingStrategies.Tunnel, handledEventsToo: true);
            var menu = new ContextMenu();
            var copy = new MenuItem { Header = L10n.T("Copy") };
            copy.Click += async (s, e) => await CopyToClipboard();
            menu.Items.Add(copy);
            if (editable)
            {
                var paste = new MenuItem { Header = L10n.T("Paste") };
                paste.Click += async (s, e) => await PasteFromClipboard();
                menu.Items.Add(paste);
            }
            ContextMenu = menu;
        }

        private async void OnCopyPaste(object sender, KeyEventArgs e)
        {
            var command = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
            if (!command || (e.Key != Key.C && e.Key != Key.V)) return;
            // inside a cell being typed in, the text box copies and pastes its own text
            if (e.Source is TextBox) return;
            e.Handled = true;
            if (e.Key == Key.C) await CopyToClipboard();
            else if (!IsReadOnly) await PasteFromClipboard();
        }

        /// <summary>Puts the column on the clipboard as compound&lt;TAB&gt;amount lines.</summary>
        public async System.Threading.Tasks.Task CopyToClipboard()
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null) return;
            await clipboard.SetTextAsync(CopyText());
        }

        /// <summary>The column as compound&lt;TAB&gt;amount lines, the amounts in full precision.</summary>
        public string CopyText()
        {
            return string.Join(Environment.NewLine,
                _rows.Select(r => r.Compound + "\t" + r.Value.ToString("G15", CultureInfo.CurrentCulture)));
        }

        private async System.Threading.Tasks.Task PasteFromClipboard()
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null) return;
            var text = await clipboard.GetTextAsync();
            if (string.IsNullOrWhiteSpace(text)) return;
            var skipped = PasteText(text);
            if (skipped.Count > 0 && PasteSkipped != null) PasteSkipped(skipped);
        }

        /// <summary>
        /// Takes amounts from text: compound&lt;TAB&gt;amount lines go to the compounds they name, and lines
        /// with a number alone fill the column from the selected compound down. Returns the lines it
        /// couldn't use.
        /// </summary>
        public List<string> PasteText(string text)
        {
            var skipped = new List<string>();
            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
                .Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            var next = Math.Max(0, SelectedIndex);
            foreach (var line in lines)
            {
                var parts = line.Split(new[] { '\t', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray();
                if (parts.Length >= 2 && !parts[0].IsValidDoubleFlexible())
                {
                    var row = _rows.FirstOrDefault(r => string.Equals(r.Compound, parts[0], StringComparison.OrdinalIgnoreCase));
                    if (row != null && parts[1].IsValidDoubleFlexible()) row.Set(parts[1].ToDoubleFromCurrent());
                    else skipped.Add(line);
                }
                else if (parts.Length >= 1 && parts[parts.Length - 1].IsValidDoubleFlexible() && next < _rows.Count)
                {
                    _rows[next].Set(parts[parts.Length - 1].ToDoubleFromCurrent());
                    next++;
                }
                else skipped.Add(line);
            }
            if (Edited != null) Edited();
            return skipped;
        }

        /// <summary>Raised after a paste with the lines that didn't match a compound or a row.</summary>
        public event Action<List<string>> PasteSkipped;

        /// <summary>Commits the current amount and opens the one below for editing, for fast entry.</summary>
        private void OnEnterEditNext(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || IsReadOnly) return;

            CommitEdit(DataGridEditingUnit.Row, true);

            var next = SelectedIndex + 1;
            if (next >= 0 && next < _rows.Count)
            {
                SelectedIndex = next;
                ScrollIntoView(_rows[next], Columns[1]);
            }
            e.Handled = true;

            // the new row has to be realized before it can enter edit mode
            Dispatcher.UIThread.Post(() =>
            {
                CurrentColumn = Columns[1];
                BeginEdit();
            }, DispatcherPriority.Background);
        }

        /// <summary>Raised after the user commits a cell, or one of the actions runs.</summary>
        public event Action Edited;

        /// <summary>The basis the amounts are shown on. Setting it refills the grid.</summary>
        public CompoundAmounts.Basis Basis
        {
            get { return _basis; }
            set
            {
                _basis = value;
                Populate(_stream, _phase);
            }
        }

        /// <summary>Whether the basis is one of the two fractions, which can be shown as percentages.</summary>
        public static bool IsFraction(CompoundAmounts.Basis basis)
        {
            return basis == CompoundAmounts.Basis.MoleFractions || basis == CompoundAmounts.Basis.MassFractions;
        }

        /// <summary>What the fractions add up to as shown: 100 for percentages, 1 otherwise.</summary>
        public double FullScale
        {
            get { return _percentage && IsFraction(_basis) ? 100.0 : 1.0; }
        }

        /// <summary>Shows the fraction bases as percentages, as the WinForms checkbox does.</summary>
        public bool ShowAsPercentage
        {
            get { return _percentage; }
            set
            {
                if (_percentage == value) return;
                _percentage = value;
                // the amounts on screen change scale in place, so what was typed and not yet accepted stays
                if (IsFraction(_basis))
                {
                    var factor = value ? 100.0 : 0.01;
                    foreach (var row in _rows) row.Set(row.Value * factor);
                }
                if (Edited != null) Edited();
            }
        }

        /// <summary>The unit of the current basis, empty for the dimensionless ones.</summary>
        public string Units
        {
            get { return CompoundAmounts.Units(_basis, _su); }
        }

        /// <summary>What the user typed, ready for CompoundAmounts.Apply.</summary>
        public Dictionary<string, double> Amounts
        {
            get { return _rows.ToDictionary(x => x.Compound, x => x.Value); }
        }

        /// <summary>Sum of the amount column, which the editors show as the total.</summary>
        public double Total
        {
            get { return _rows.Sum(x => x.Value); }
        }

        /// <summary>Fills the grid from a phase. Call again after a solve.</summary>
        public void Populate(MaterialStream stream, IPhase phase)
        {
            _stream = stream;
            _phase = phase;
            _rows.Clear();

            if (stream != null && phase != null && phase.Compounds != null)
            {
                try
                {
                    var amounts = CompoundAmounts.Read(stream, phase, _basis, _su, _percentage);
                    // rows in the flowsheet's compound order
                    var order = phase.Compounds.Values.InFlowsheetOrder(c => c.ConstantProperties, stream.GetFlowsheet()?.FlowsheetOptions);
                    foreach (var c in order)
                        if (amounts.TryGetValue(c.Name, out var value)) _rows.Add(new Row(c.Name, value, _nf));
                }
                catch (Exception) { }
            }

            // The Total label is this grid's only Edited subscriber; raise it here so the total
            // reflects the loaded amounts immediately, not only after the first edit.
            if (Edited != null) Edited();
        }

        // ---------------------------------------------------------------------
        // The actions of the input tab, which work on the column, not the stream
        // ---------------------------------------------------------------------

        public void Normalize()
        {
            var total = Total;
            if (total == 0.0) return;
            foreach (var row in _rows) row.Set(row.Value / total * FullScale);
            if (Edited != null) Edited();
        }

        public void Equalize()
        {
            if (_rows.Count == 0) return;
            foreach (var row in _rows) row.Set(FullScale / _rows.Count);
            if (Edited != null) Edited();
        }

        public void Erase()
        {
            foreach (var row in _rows) row.Set(0.0);
            if (Edited != null) Edited();
        }

        /// <summary>Fills the selected compound so that the column adds up to one (100 as percentages).</summary>
        public void Complete()
        {
            var selected = SelectedItem as Row;
            if (selected == null) return;

            var others = _rows.Where(x => x != selected).Sum(x => x.Value);
            selected.Set(Math.Max(0.0, FullScale - others));
            if (Edited != null) Edited();
        }

    }

}
