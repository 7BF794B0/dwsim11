//    Copy, paste and clone of objects with their data (issues #154 and #156).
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

using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.Interfaces;
using NUnit.Framework;

namespace DWSIM.FluentAPI.Tests
{
    [TestFixture]
    public class CopyPasteTest
    {
        private static Flowsheet Feed(string name)
        {
            var fs = Flowsheet.Create(name).WithCompounds("Methane", "Ethane", "Propane").WithPropertyPackage(PropertyPackages.PengRobinson);
            fs.AddMaterialStream("FEED1").At(40.0.Celsius(), 2000000.0.Pascal()).WithMassFlow(3.0.KgPerSecond())
                .WithComposition(c => c.Mole("Methane", 0.7).Mole("Ethane", 0.2).Mole("Propane", 0.1));
            fs.Solve();
            return fs;
        }

        private static IMaterialStream Stream(Flowsheet fs, string tag) =>
            (IMaterialStream)fs.Inner.SimulationObjects.Values.Single(o => o.GraphicObject.Tag == tag);

        [Test]
        public void APastedStreamCarriesTheDataOfTheCopiedOne()
        {
            var fs = Feed("CopyPaste");
            var feed = Stream(fs, "FEED1");
            var packages = fs.Inner.PropertyPackages.Count;
            var objects = fs.Inner.SimulationObjects.Count;

            var pasted = ((DWSIM.FlowsheetBase.FlowsheetBase)fs.Inner).PasteObjectsXml(((DWSIM.FlowsheetBase.FlowsheetBase)fs.Inner).GetObjectsXml(new[] { ((ISimulationObject)feed).Name }), 40);
            Assert.That(pasted.Count, Is.EqualTo(1));
            var copy = (IMaterialStream)pasted[0];
            Assert.That(((ISimulationObject)copy).GraphicObject.Tag, Is.EqualTo("FEED1_copy"));
            Assert.That(((ISimulationObject)copy).GraphicObject.X, Is.EqualTo(((ISimulationObject)feed).GraphicObject.X + 40));
            Assert.That(copy.GetTemperature(), Is.EqualTo(feed.GetTemperature()).Within(1e-9));
            Assert.That(copy.GetPressure(), Is.EqualTo(feed.GetPressure()).Within(1e-9));
            Assert.That(copy.GetMassFlow(), Is.EqualTo(feed.GetMassFlow()).Within(1e-9));
            Assert.That(copy.GetOverallComposition(), Is.EqualTo(feed.GetOverallComposition()).Within(1e-12));
            Assert.That(((ISimulationObject)copy).PropertyPackage, Is.SameAs(((ISimulationObject)feed).PropertyPackage),
                "a paste in the same flowsheet uses its property package");
            Assert.That(fs.Inner.PropertyPackages.Count, Is.EqualTo(packages));
            Assert.That(fs.Inner.SimulationObjects.Count, Is.EqualTo(objects + 1));
            Assert.That(((ISimulationObject)copy).Name, Is.Not.EqualTo(((ISimulationObject)feed).Name));
            Assert.That(((ISimulationObject)copy).Name, Is.EqualTo(((ISimulationObject)copy).GraphicObject.Name));
            Assert.That(fs.Inner.SimulationObjects[((ISimulationObject)copy).Name], Is.SameAs(copy), "the copy is part of the simulation");

            // the copy solves on its own
            fs.Solve();
            Assert.That(copy.GetTemperature(), Is.EqualTo(313.15).Within(1e-6));

            // into another flowsheet the property package comes along as a copy
            var other = Flowsheet.Create("Other").WithCompounds("Methane", "Ethane", "Propane").WithPropertyPackage(PropertyPackages.PengRobinson);
            var before = other.Inner.PropertyPackages.Count;
            var moved = ((DWSIM.FlowsheetBase.FlowsheetBase)other.Inner).PasteObjectsXml(((DWSIM.FlowsheetBase.FlowsheetBase)fs.Inner).GetObjectsXml(new[] { ((ISimulationObject)feed).Name }), 40);
            Assert.That(moved.Single().GraphicObject.Tag, Is.EqualTo("FEED1"));
            Assert.That(other.Inner.PropertyPackages.Count, Is.EqualTo(before + 1));
            Assert.That(((ISimulationObject)moved.Single()).PropertyPackage.Tag, Does.EndWith(" (C)"));
            Assert.That(((IMaterialStream)moved.Single()).GetMassFlow(), Is.EqualTo(3.0).Within(1e-9));
        }

        // An absorber and its four streams copied into a new simulation without compounds (issue #204): the
        // compounds come along, the streams keep their compositions, the column keeps the stages of its feeds,
        // and the pasted objects solve to the same answer as the originals.
        [Test]
        public void ObjectsPastedIntoAnEmptySimulationSolveThere()
        {
            var fs = Flowsheet.Create("CopySource").WithCompounds("Water", "Ammonia", "Nitrogen").WithPropertyPackage(PropertyPackages.NRTL);
            var water = fs.AddMaterialStream("WATER FEED").At(298.15.Kelvin(), 101325.0.Pascal()).WithMolarFlow(100.MolPerSecond());
            water.WithComposition(c => { c.Mole("Water", 1.0); c.Mole("Ammonia", 0.0); c.Mole("Nitrogen", 0.0); });
            var gas = fs.AddMaterialStream("GAS FEED").At(303.15.Kelvin(), 101325.0.Pascal()).WithMolarFlow(20.MolPerSecond());
            gas.WithComposition(c => { c.Mole("Water", 0.0); c.Mole("Ammonia", 0.05); c.Mole("Nitrogen", 0.95); });
            var top = fs.AddMaterialStream("CLEAN GAS");
            var bottoms = fs.AddMaterialStream("RICH WATER");
            var col = fs.AddAbsorptionColumn("T100").WithNumberOfStages(10).WithTopPressure(101325.0.Pascal()).WithColumnPressureDrop(0.0.Pascal());
            col.Object.ConnectFeed(water.Object, 0);
            col.Object.ConnectFeed(gas.Object, 9);
            col.WithTopProduct(top).WithBottoms(bottoms);
            col.Object.MaxIterations = 200;
            Assert.That(fs.TrySolve(), Is.Empty);
            double yNH3 = top.OverallMoleFraction("Ammonia");

            var names = new[] { col.Object.Name, water.Object.Name, gas.Object.Name, top.Object.Name, bottoms.Object.Name };
            var xml = ((DWSIM.FlowsheetBase.FlowsheetBase)fs.Inner).GetObjectsXml(names);
            var target = Flowsheet.Create("CopyTarget");
            Assert.That(target.Inner.SelectedCompounds, Is.Empty);
            var pasted = ((DWSIM.FlowsheetBase.FlowsheetBase)target.Inner).PasteObjectsXml(xml, 40);
            Assert.That(pasted.Count, Is.EqualTo(5));

            Assert.That(target.Inner.SelectedCompounds.Keys, Is.EquivalentTo(new[] { "Water", "Ammonia", "Nitrogen" }),
                "the pasted streams bring their compounds to the simulation");
            var pastedCol = pasted.OfType<DWSIM.UnitOperations.UnitOperations.AbsorptionColumn>().Single();
            var feedStages = pastedCol.MaterialStreams.Values
                .Where(si => si.StreamBehavior == DWSIM.UnitOperations.UnitOperations.Auxiliary.SepOps.StreamInformation.Behavior.Feed)
                .ToDictionary(si => target.Inner.SimulationObjects[si.StreamID].GraphicObject.Tag, si => pastedCol.StageIndex(si.AssociatedStage));
            Assert.That(feedStages["WATER FEED"], Is.EqualTo(0), "the column keeps the stage of each feed");
            Assert.That(feedStages["GAS FEED"], Is.EqualTo(9));

            Assert.That(target.TrySolve(), Is.Empty, "the pasted objects solve in the new simulation");
            var pastedTop = (IMaterialStream)pasted.Single(o => o.GraphicObject.Tag == "CLEAN GAS");
            var ammonia = target.Inner.SelectedCompounds.Keys.ToList().IndexOf("Ammonia");
            Assert.That(pastedTop.GetOverallComposition()[ammonia], Is.EqualTo(yNH3).Within(1e-6 * yNH3 + 1e-12));

            // into a simulation that has other compounds and a stream of its own: the new compounds join after
            // its own, its stream gets them at zero, and the pasted streams follow the simulation's order
            var busy = Flowsheet.Create("CopyBusy").WithCompounds("Methane", "Ammonia").WithPropertyPackage(PropertyPackages.PengRobinson);
            var own = busy.AddMaterialStream("OWN").At(300.0.Kelvin(), 101325.0.Pascal()).WithMolarFlow(1.MolPerSecond())
                .WithComposition(c => { c.Mole("Methane", 1.0); c.Mole("Ammonia", 0.0); });
            var into = ((DWSIM.FlowsheetBase.FlowsheetBase)busy.Inner).PasteObjectsXml(xml, 40);
            Assert.That(busy.Inner.SelectedCompounds.Keys, Is.EqualTo(new[] { "Methane", "Ammonia", "Water", "Nitrogen" }));
            Assert.That(own.Object.Phases[0].Compounds.Keys, Is.EqualTo(busy.Inner.SelectedCompounds.Keys));
            var gasCopy = (IMaterialStream)into.Single(o => o.GraphicObject.Tag == "GAS FEED");
            Assert.That(((DWSIM.Thermodynamics.Streams.MaterialStream)gasCopy).Phases[0].Compounds.Keys, Is.EqualTo(busy.Inner.SelectedCompounds.Keys));
            Assert.That(gasCopy.GetOverallComposition(), Is.EqualTo(new[] { 0.0, 0.05, 0.0, 0.95 }).Within(1e-12));
            Assert.That(busy.TrySolve(), Is.Empty, "the pasted objects and the stream of the simulation solve together");
            var busyTop = (IMaterialStream)into.Single(o => o.GraphicObject.Tag == "CLEAN GAS");
            Assert.That(busyTop.GetOverallComposition()[1], Is.EqualTo(yNH3).Within(1e-6 * yNH3 + 1e-12),
                "the pasted column keeps the package it was solved with");
        }
    }
}
