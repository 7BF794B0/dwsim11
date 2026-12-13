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

using System.Collections.Generic;

namespace DWSIM.Extensions.SolidCraft.Viewer3D.Fluent
{
    /// <summary>
    /// The maintenance of the plant (see <see cref="MaintenanceLayout"/>): the spaces kept free to pull out bundles, take
    /// out rotors, lower internals and catalyst, withdraw filter elements and lift large valves, and what blocks them.
    /// </summary>
    public sealed class Plant3DMaintenance
    {
        readonly Plant3D plant;

        internal Plant3DMaintenance(Plant3D owner)
        {
            plant = owner;
        }

        public MaintenanceSettings Settings() => MaintenanceSettings.Load(plant.Flowsheet);

        public void Save(MaintenanceSettings settings) => MaintenanceSettings.Save(plant.Flowsheet, settings);

        /// <summary>The envelopes of the plant, with the things that block each one.</summary>
        public List<MaintenanceEnvelope> Envelopes() => MaintenanceLayout.Find(SceneBuilder.Model(plant.Flowsheet), plant.Flowsheet);

        /// <summary>The id of an envelope of an item (its tag or name) and kind ("bundle", "rotor", "drop", ...).</summary>
        public string IdOf(string tag, string kind) => "mnt-" + kind + "-" + plant.IdOf(tag);

        /// <summary>Turns an envelope to the other side of its item, or back.</summary>
        public Plant3DMaintenance Flip(string envelopeId, bool flipped = true)
        {
            var s = Settings();
            s.Of(envelopeId, true).Flip = flipped;
            Save(s);
            return this;
        }

        /// <summary>Leaves an envelope out of the plant (the team handles that job another way), or brings it back.</summary>
        public Plant3DMaintenance Off(string envelopeId, bool off = true)
        {
            var s = Settings();
            s.Of(envelopeId, true).Off = off;
            Save(s);
            return this;
        }
    }
}
