// This file is part of DWSIM, distributed under the GNU GPL v3 or later.

using DWSIM.Automation.FluentAPI;
using DWSIM.Drawing.SkiaSharp;
using DWSIM.GlobalSettings;
using NUnit.Framework;
using SkiaSharp;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class FlowsheetLabelTests
    {
        [Test]
        public void CyrillicTextAndPropertyHeadersUseRealGlyphsWithTheDefaultFlowsheetFont()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            var fs = Flowsheet.Create().WithCompound("Water").WithPropertyPackage(PropertyPackages.SteamTables);
            fs.AddMaterialStream("Feed").PositionAt(30, 30);
            var surface = (GraphicsSurface)fs.Inner.GetSurface();
            surface.Flowsheet = fs.Inner;
            var title = fs.AddText("Title", "", 15, 100).Object;
            var table = fs.AddPropertyTable("Properties", 15, 180).Show("Feed", "PROP_MS_2").Object;
            using var bitmap = new SKBitmap(960, 400);
            using var canvas = new SKCanvas(bitmap);
            (int text, int header) Widths(char letter)
            {
                table.HeaderText = new string(letter, 56);
                title.Text = table.HeaderText + "\r\nADR";
                surface.UpdateCanvas(canvas);
                return (title.Width, table.Width);
            }

            // Both strings have identical widths when every glyph is a missing-character box.
            var narrow = Widths('г');
            var wide = Widths('ш');
            Assert.That(wide.text, Is.GreaterThan(narrow.text));
            Assert.That(wide.header, Is.GreaterThan(narrow.header));
        }
    }
}
