using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

using DWSIM.Interfaces;
using DWSIM.Localization;
using DWSIM.UI.Shared.Avalonia;

using Input = DWSIM.UnitOperations.UnitOperations.Input;
using cv = DWSIM.SharedClasses.SystemsOfUnits.Converter;

namespace DWSIM.UI.Desktop.Editors
{

    /// <summary>
    /// The value box the classic DWSIM opens when an Input object is clicked: the current value of
    /// the property the object points at, shown in the unit chosen on the Input, written back to
    /// the target object (and the flowsheet re-solved) when the value is applied.
    ///
    /// The engine asks the UI host for this dialog through
    /// <see cref="DWSIM.FlowsheetBase.GraphicObjectControlPanelModeEditors.InputEditor"/>; the host
    /// assigns that delegate at startup. The value goes through
    /// <see cref="Input.SetPropertyValue"/> converted to the unit the target's setter reads - SI,
    /// except for the dimensions whose SI unit set names another unit (a diameter is in mm) - which
    /// is the same path a script uses, so the target object ends up with exactly the number the
    /// user typed.
    /// </summary>
    public static class InputValueEditor
    {

        /// <summary>The value box open for each Input object, so a repeated click brings it back
        /// instead of leaving a second copy on screen.</summary>
        private static readonly Dictionary<string, EditorWindow> OpenWindows = new Dictionary<string, EditorWindow>();

        /// <summary>Opens (or refreshes) the value box of <paramref name="input"/>.</summary>
        public static void Show(Input input)
        {
            if (input == null) return;

            var flowsheet = input.GetFlowsheet();
            if (flowsheet == null) return;

            var key = input.Name ?? string.Empty;
            if (OpenWindows.TryGetValue(key, out var previous))
            {
                OpenWindows.Remove(key);
                CloseQuietly(previous);
            }

            var su = flowsheet.FlowsheetOptions.SelectedUnitSystem;
            var nf = flowsheet.FlowsheetOptions.NumberFormat;
            var unit = DisplayUnit(input, su);

            var panel = AvaloniaCommon.GetDefaultContainer();

            panel.CreateAndAddTwoLabelsRow(L10n.T("Object"), ObjectTag(input));
            panel.CreateAndAddTwoLabelsRow(L10n.T("Property"), PropertyLabel(input, flowsheet));
            panel.CreateAndAddTwoLabelsRow(L10n.T("Units"), string.IsNullOrEmpty(unit) ? "-" : unit);

            var value = DisplayValue(input, unit);
            var box = new TextBox
            {
                Text = FormatValue(value, nf),
                // the width of the values in the rows above, so that the value column lines up
                Width = 160,
                TextAlignment = TextAlignment.Right
            };
            panel.CreateAndAddLabelAndControlRow(L10n.T("Value"), box);

            var window = AvaloniaCommon.GetDefaultEditorForm(
                ObjectTag(input) + ": " + L10n.T("Input Value"), 380, 140, panel);

            void Close()
            {
                OpenWindows.Remove(key);
                CloseQuietly(window);
            }

            void Apply()
            {
                if (!TryWrite(input, unit, box.Text))
                {
                    box.Foreground = Brushes.Red;
                    return;
                }
                Solve(flowsheet, input);
                Close();
            }

            var (ok, cancel) = panel.CreateAndAddTwoButtonsRow(
                L10n.T("OK"), null, L10n.T("Cancel"), null,
                (button, args) => Apply(), (button, args) => Close());
            ok.IsDefault = true;
            cancel.IsCancel = true;

            box.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { Apply(); e.Handled = true; }
                else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            };
            box.TextChanged += (s, e) =>
            {
                if (TryParseValue(box.Text, out _)) box.ClearValue(TemplatedControl.ForegroundProperty);
                else box.Foreground = Brushes.Red;
            };

            OpenWindows[key] = window;
            window.Show();
            box.Focus();
            box.SelectAll();
        }

        /// <summary>Closes an editor that the user may already have closed himself.</summary>
        private static void CloseQuietly(EditorWindow window)
        {
            try
            {
                window.Close();
            }
            catch (Exception)
            {
                // already closed
            }
        }

        // ------------------------------------------------------------------ display helpers

        /// <summary>The tag of the object, as the flowsheet shows it.</summary>
        internal static string ObjectTag(Input input) => input.GraphicObject?.Tag ?? "";

        /// <summary>The name of the target property, translated as the editors show it.</summary>
        internal static string PropertyLabel(Input input, IFlowsheet flowsheet)
        {
            var property = input.SelectedProperty ?? "";
            if (string.IsNullOrEmpty(property)) return "";
            try
            {
                var label = flowsheet.GetTranslatedString(property);
                return string.IsNullOrEmpty(label) ? property : label;
            }
            catch (Exception)
            {
                return property;
            }
        }

        /// <summary>
        /// The unit the value is shown in: the display unit chosen on the Input object, or, when
        /// none was chosen, the unit of the target property in the flowsheet's unit system. Empty
        /// for a dimensionless property.
        /// </summary>
        internal static string DisplayUnit(Input input, IUnitsOfMeasure su)
        {
            if (!string.IsNullOrEmpty(input.SelectedPropertyUnits)) return input.SelectedPropertyUnits;
            try
            {
                var unit = input.GetPropertyUnit("Value", su);
                return unit == null || unit == "NF" ? "" : unit;
            }
            catch (Exception)
            {
                return "";
            }
        }

        /// <summary>The current value of the target property in <paramref name="unit"/>, or NaN
        /// when the Input points at nothing readable.</summary>
        internal static double DisplayValue(Input input, string unit)
        {
            try
            {
                var reported = Convert.ToDouble(input.GetPropertyValue("Value"), CultureInfo.InvariantCulture);
                if (double.IsNaN(reported) || double.IsInfinity(reported)) return double.NaN;
                var si = cv.ConvertForPropertyRead(input, "Value", reported);
                return string.IsNullOrEmpty(unit) ? si : cv.ConvertFromSI(unit, si);
            }
            catch (Exception)
            {
                return double.NaN;
            }
        }

        internal static string FormatValue(double value, string numberFormat) =>
            double.IsNaN(value) ? "" : value.ToString(numberFormat, CultureInfo.CurrentCulture);

        internal static bool TryParseValue(string text, out double value) =>
            UnitOpEditorRows.TryParse(text, out value);

        // ------------------------------------------------------------------ writing

        /// <summary>
        /// Writes the typed display value to the target property. Returns false when the text is
        /// not a number or the Input does not point at a writable property.
        /// </summary>
        internal static bool TryWrite(Input input, string unit, string text)
        {
            if (!TryParseValue(text, out var typed)) return false;

            // an Input that points at nothing writes nowhere, but its own SetPropertyValue still
            // answers true, so the target is checked here before the value is applied
            var flowsheet = input.GetFlowsheet();
            if (flowsheet == null || string.IsNullOrEmpty(input.SelectedProperty)) return false;
            var target = flowsheet.SimulationObjects.Values
                .FirstOrDefault(x => x.Name == input.SelectedObjectID);
            if (target == null) return false;

            double value;
            try
            {
                // the target reads the value in the unit its setter uses: SI, except for the
                // dimensions whose SI unit set names another unit (a diameter is in mm)
                value = cv.ConvertForPropertyWrite(input, "Value", unit, typed);
            }
            catch (Exception)
            {
                return false;
            }

            try
            {
                return input.SetPropertyValue("Value", value);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Re-solves the flowsheet from the object whose property was changed.</summary>
        internal static void Solve(IFlowsheet flowsheet, Input input)
        {
            try
            {
                var target = flowsheet.SimulationObjects.Values
                    .FirstOrDefault(x => x.Name == input.SelectedObjectID);
                flowsheet.RequestCalculation(target, false);
                flowsheet.UpdateInterface();
            }
            catch (Exception)
            {
                // the value is already written; a failed repaint must not undo it
            }
        }

    }

}
