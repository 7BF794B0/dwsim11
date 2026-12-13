using System;
using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.Extensions.SolidCraft;
using DWSIM.Extensions.SolidCraft.Viewer3D.Fluent;
using NUnit.Framework;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>The maintenance envelopes of the 3D plant: the spaces kept free for bundles, rotors and drop zones, and what blocks them.</summary>
    [TestFixture]
    public class MaintenanceLayoutTests
    {
        static Flowsheet Plant()
        {
            var fs = Flowsheet.Create("maintenance").WithCompound("Water").WithPropertyPackage(PropertyPackages.SteamTables);
            var feed = fs.AddMaterialStream("1").At(300.Kelvin(), 101325.0.Pascal()).WithMassFlow(10.KgPerSecond());
            var s2 = fs.AddMaterialStream("2");
            var s3 = fs.AddMaterialStream("3");
            var s4 = fs.AddMaterialStream("4");
            var hot = fs.AddMaterialStream("5").At(400.Kelvin(), 500000.0.Pascal()).WithMassFlow(5.KgPerSecond());
            var hot2 = fs.AddMaterialStream("6");
            fs.AddPump("P-1").ConnectFeed(feed, 0).ConnectProduct(s2, 0);
            fs.AddHeatExchanger("E-1").ConnectFeed(hot, 0).ConnectFeed(s2, 1).ConnectProduct(hot2, 0).ConnectProduct(s3, 1);
            fs.AddSeparator("V-1").ConnectFeed(s3, 0).ConnectProduct(s4, 0);
            fs.AutoLayout();
            try { fs.Solve(); } catch (Exception) { }
            return fs;
        }

        static double[] BoxOf(Plant3D plant, string tag)
        {
            var model = DWSIM.Extensions.SolidCraft.Viewer3D.SceneBuilder.Model(plant.Flowsheet);
            var solids = ClashCheck.Solids(model);
            var item = solids.Keys.First(e => e.Tag == tag);
            var b = ClashCheck.Bounds(solids[item]);
            return new[] { b.Item1.X, b.Item1.Y, b.Item1.Z, b.Item2.X, b.Item2.Y, b.Item2.Z };
        }

        [Test]
        public void APumpsRotorAndDropZone()
        {
            var fs = Plant();
            var plant = Plant3D.Of(fs.Inner);
            plant.Place("P-1", 0, 0);
            plant.Place("E-1", 30, 0);
            plant.Place("V-1", 60, 0);
            var env = plant.Maintenance.Envelopes();
            var rotor = env.FirstOrDefault(e => e.Tag == "P-1" && e.Kind == "rotor");
            Assert.That(rotor, Is.Not.Null);
            Assert.That(env.Any(e => e.Tag == "P-1" && e.Kind == "drop"), Is.True);
            Assert.That(rotor.Clear, Is.True, string.Join(", ", rotor.Blockers));
            var pump = BoxOf(plant, "P-1");
            Assert.That(rotor.Box[0], Is.GreaterThanOrEqualTo(pump[3] - 1), "the rotor comes out on the motor side (+X)");

            // a vessel where the rotor comes out
            plant.Place("V-1", (pump[3] + rotor.Box[3]) / 2000 + 0.5, 0);
            rotor = plant.Maintenance.Envelopes().First(e => e.Tag == "P-1" && e.Kind == "rotor");
            Assert.That(rotor.Blockers, Does.Contain("V-1"));

            // turned to the other side, it is clear again
            plant.Maintenance.Flip(rotor.Id);
            rotor = plant.Maintenance.Envelopes().First(e => e.Tag == "P-1" && e.Kind == "rotor");
            Assert.That(rotor.Box[3], Is.LessThanOrEqualTo(pump[0] + 1));
            Assert.That(rotor.Clear, Is.True, string.Join(", ", rotor.Blockers));
            plant.Maintenance.Off(rotor.Id);
            Assert.That(plant.Maintenance.Envelopes().Any(e => e.Id == rotor.Id), Is.False);
        }

        [Test]
        public void AnExchangersBundleComesOutOnTheChannelSide()
        {
            var fs = Plant();
            var plant = Plant3D.Of(fs.Inner);
            plant.Place("P-1", -40, 0);
            plant.Place("V-1", 40, 0);
            plant.Place("E-1", 0, 0);
            var bundle = plant.Maintenance.Envelopes().FirstOrDefault(e => e.Tag == "E-1" && e.Kind == "bundle");
            Assert.That(bundle, Is.Not.Null);
            var hx = BoxOf(plant, "E-1");
            var shellLength = hx[3] - hx[0];
            Assert.That(bundle.Box[3], Is.LessThanOrEqualTo(hx[0] + 1), "the channel is on the -X side of the template");
            Assert.That(bundle.Box[3] - bundle.Box[0], Is.GreaterThan(0.6 * shellLength), "a bundle as long as the shell and 1 m more");
            Assert.That(bundle.HeavyLift, Is.True);
            // the exchanger turned a quarter: the bundle turns with it
            plant.Place("E-1", 0, 0, 0, 90);
            bundle = plant.Maintenance.Envelopes().First(e => e.Tag == "E-1" && e.Kind == "bundle");
            Assert.That(bundle.Box[4] - bundle.Box[1], Is.GreaterThan(bundle.Box[3] - bundle.Box[0]), "now along Y");
        }

        [Test]
        public void LaydownAreasAndTheWayInFromTheRoad()
        {
            var fs = Plant();
            var plant = Plant3D.Of(fs.Inner);
            plant.Place("P-1", 0, 0);
            plant.Place("E-1", 40, 0);
            plant.Place("V-1", 80, 0);
            var laydowns = plant.Maintenance.Laydowns();
            Assert.That(laydowns.Count, Is.EqualTo(3), "a laydown area for each group of equipment");
            Assert.That(laydowns.All(l => l.Box[2] - l.Box[0] >= 5999 && l.Box[3] - l.Box[1] >= 5999), Is.True);
            var hxLay = laydowns.First(l => l.Items.Contains("E-1"));
            var bundle = plant.Maintenance.Envelopes().First(e => e.Kind == "bundle");
            Assert.That(Math.Max(hxLay.Box[2] - hxLay.Box[0], hxLay.Box[3] - hxLay.Box[1]), Is.GreaterThanOrEqualTo(Math.Max(bundle.Box[3] - bundle.Box[0], bundle.Box[4] - bundle.Box[1]) + 1999), "long enough for the bundle");

            // without roads the edge of the plant is the way in
            Assert.That(plant.Maintenance.Access().All(r => r.Reachable), Is.True);

            // a fence round the pump and a road outside it: the pump's drop zone can't be reached
            plant.Site.AddLine("fence", -12, -12, 12, -12, 12, 12, -12, 12, -12, -12);
            plant.Site.AddLine("road", -60, -30, 120, -30);
            var access = plant.Maintenance.Access();
            var drop = access.First(r => r.Tag == "P-1" && r.Kind == "drop");
            Assert.That(drop.Reachable, Is.False, "fenced in");
            Assert.That(access.First(r => r.Tag.Contains("E-1") && r.Kind == "laydown").Reachable, Is.True);
            Assert.That(access.First(r => r.Tag.Contains("E-1") && r.Kind == "laydown").PathM, Is.GreaterThan(0));

            // a road through the fence is the gate
            plant.Site.AddLine("road", 0, -30, 0, -8);
            drop = plant.Maintenance.Access().First(r => r.Tag == "P-1" && r.Kind == "drop");
            Assert.That(drop.Reachable, Is.True, "in through the gate");

            // the user's laydown area
            plant.Maintenance.PlaceLaydown(hxLay.Id, new[] { 40.0, 20, 50, 30 });
            var moved = plant.Maintenance.Laydowns().First(l => l.Id == hxLay.Id);
            Assert.That(moved.User, Is.True);
            Assert.That(moved.Box[0], Is.EqualTo(40000));
        }
    }
}
