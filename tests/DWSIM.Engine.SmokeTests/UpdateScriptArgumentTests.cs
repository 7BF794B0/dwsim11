//    The arguments of the update script on macOS and Linux (DanWBR/dwsim11#201).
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

using DWSIM.SharedClasses;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// .NET splits ProcessStartInfo.Arguments by the rules of the Windows command line on every platform, so the
    /// script path, the process id, the package and the installed app have to be quoted that way; the single quotes
    /// of a shell reached bash as part of the file name, and the script never ran.
    /// </summary>
    [TestFixture]
    public class UpdateScriptArgumentTests
    {
        [TestCase("/tmp/DWSIM-update/install-update.sh", "/tmp/DWSIM-update/install-update.sh")]
        [TestCase("12345", "12345")]
        [TestCase("/Applications/My Apps/DWSIM.app", "\"/Applications/My Apps/DWSIM.app\"")]
        [TestCase("/Users/o'neil/DWSIM.app", "/Users/o'neil/DWSIM.app")]
        [TestCase("a \"b\"", "\"a \\\"b\\\"\"")]
        [TestCase("dir with space\\", "\"dir with space\\\\\"")]
        [TestCase("", "\"\"")]
        public void AnArgumentIsQuotedForTheDotNetParser(string argument, string expected)
        {
            Assert.That(UpdateCheck.QuoteArgument(argument), Is.EqualTo(expected));
        }
    }
}
