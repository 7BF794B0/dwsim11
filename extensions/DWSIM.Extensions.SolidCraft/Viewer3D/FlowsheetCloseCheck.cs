//    Copyright 2026 Daniel Wagner O. de Medeiros
//
//    This file is part of DWSIM.
//
//    DWSIM is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    DWSIM is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

using DWSIM.Interfaces;

namespace DWSIM.Extensions.SolidCraft.Viewer3D
{
    /// <summary>
    /// Tells whether the window of a flowsheet closed: a disposed Windows form, or a cross-platform view
    /// that was loaded and is not any more, or that now shows another flowsheet. A flowsheet without a
    /// window (the Fluent API) never counts as closed.
    /// </summary>
    internal sealed class FlowsheetCloseCheck
    {
        readonly IFlowsheet fs;
        readonly object gui;
        bool guiWasLoaded;

        public FlowsheetCloseCheck(IFlowsheet flowsheet, object flowsheetGui)
        {
            fs = flowsheet;
            gui = flowsheetGui;
        }

        public bool Closed()
        {
            var disposed = fs.GetType().GetProperty("IsDisposed")?.GetValue(fs) as bool?;
            if (disposed == true) return true;
            if (gui == null) return false;
            var type = gui.GetType();
            var shown = type.GetProperty("FlowsheetObject")?.GetValue(gui);
            if (shown != null && !ReferenceEquals(shown, fs)) return true;
            var loaded = type.GetProperty("IsLoaded")?.GetValue(gui) as bool?;
            if (loaded == true) guiWasLoaded = true;
            return loaded == false && guiWasLoaded;
        }
    }
}
