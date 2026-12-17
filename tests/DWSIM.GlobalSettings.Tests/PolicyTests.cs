//    Tests for the administrator policies.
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

using System;
using System.IO;
using NUnit.Framework;

namespace DWSIM.GlobalSettings.Tests
{
    [TestFixture, NonParallelizable]
    public class PolicyTests
    {
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".ini");
        }

        [TearDown]
        public void TearDown()
        {
            Policy.LoadForTesting(null);
            if (File.Exists(_path)) File.Delete(_path);
        }

        private void Load(params string[] lines)
        {
            File.WriteAllLines(_path, lines);
            Policy.LoadForTesting(_path);
        }

        [Test]
        public void WithoutPoliciesEverythingIsAllowed()
        {
            Load("[Misc]", "UpdateCheck = 0");

            Assert.That(Policy.IsActive, Is.False);
            Assert.That(Policy.Source, Is.Empty);
            Assert.That(Policy.UpdateCheckAllowed, Is.True);
            Assert.That(Policy.AutomaticUpdatesAllowed, Is.True);
            Assert.That(Policy.AIAssistantAllowed, Is.True);
            Assert.That(Policy.Requires(Policy.AssistantLocalOnly), Is.False);
            Assert.That(Policy.AssistantEnvironment(), Is.Empty);
        }

        [Test]
        public void ZeroAndFalseTurnFeaturesOff()
        {
            Load("[Policy]", "UpdateCheck = 0", "AIAssistant = false", "AssistantScripts = No");

            Assert.That(Policy.IsActive, Is.True);
            Assert.That(Policy.Source, Is.EqualTo(_path));
            Assert.That(Policy.UpdateCheckAllowed, Is.False);
            Assert.That(Policy.AIAssistantAllowed, Is.False);
            Assert.That(Policy.AssistantScriptsAllowed, Is.False);
            Assert.That(Policy.AssistantScreenContextAllowed, Is.True);
        }

        [Test]
        public void TurningTheCheckOffAlsoStopsTheDownload()
        {
            Load("[Policy]", "UpdateCheck = 0");
            Assert.That(Policy.AutomaticUpdatesAllowed, Is.False);

            Load("[Policy]", "AutomaticUpdates = 0");
            Assert.That(Policy.UpdateCheckAllowed, Is.True);
            Assert.That(Policy.AutomaticUpdatesAllowed, Is.False);
        }

        [Test]
        public void AValueThatIsNotABooleanLeavesTheFeatureAllowed()
        {
            Load("[Policy]", "UpdateCheck = maybe", "AssistantLocalOnly = maybe");

            Assert.That(Policy.IsSet(Policy.UpdateCheck), Is.True);
            Assert.That(Policy.GetBoolean(Policy.UpdateCheck), Is.Null);
            Assert.That(Policy.UpdateCheckAllowed, Is.True);
            Assert.That(Policy.Requires(Policy.AssistantLocalOnly), Is.False);
        }

        [Test]
        public void NamesAreCaseInsensitive()
        {
            Load("[Policy]", "aiassistant = 0", "ASSISTANTLOCALONLY = 1");

            Assert.That(Policy.AIAssistantAllowed, Is.False);
            Assert.That(Policy.Requires(Policy.AssistantLocalOnly), Is.True);
        }

        [Test]
        public void EntriesFollowTheOrderOfTheNames()
        {
            Load("[Policy]", "AssistantProviders = local;custom", "Zeta = 1", "UpdateCheck = 0");

            var entries = Policy.Entries();
            Assert.That(entries.Count, Is.EqualTo(3));
            Assert.That(entries[0].Key, Is.EqualTo("UpdateCheck"));
            Assert.That(entries[1].Key, Is.EqualTo("AssistantProviders"));
            Assert.That(entries[1].Value, Is.EqualTo("local;custom"));
            Assert.That(entries[2].Key, Is.EqualTo("Zeta"));
        }

        [Test]
        public void TheAssistantGetsItsPoliciesThroughTheEnvironment()
        {
            Load("[Policy]", "UpdateCheck = 0", "AssistantScripts = 0", "AssistantProviders = local;custom",
                 "AssistantCustomEndpoint = https://llm.example.com/v1");

            var env = Policy.AssistantEnvironment();
            Assert.That(env["DWSIM_DISABLE_SCRIPTS"], Is.EqualTo("1"));
            Assert.That(env["DWSIM_POLICY_ASSISTANTSCRIPTS"], Is.EqualTo("0"));
            Assert.That(env["DWSIM_POLICY_ASSISTANTPROVIDERS"], Is.EqualTo("local;custom"));
            Assert.That(env["DWSIM_POLICY_ASSISTANTCUSTOMENDPOINT"], Is.EqualTo("https://llm.example.com/v1"));
            Assert.That(env.ContainsKey("DWSIM_POLICY_UPDATECHECK"), Is.False);
        }

        [Test]
        public void NetworkScriptAndPluginPoliciesTurnTheirFeaturesOff()
        {
            Load("[Policy]", "OnlineDatabases = 0", "OnlineContent = no", "Scripts = 0", "UserPlugins = false");

            Assert.That(Policy.OnlineDatabasesAllowed, Is.False);
            Assert.That(Policy.OnlineContentAllowed, Is.False);
            Assert.That(Policy.ScriptsAllowed, Is.False);
            Assert.That(Policy.UserPluginsAllowed, Is.False);
            // turning every script off turns off the assistant's scripts too, and the assistant hears about it
            Assert.That(Policy.AssistantScriptsAllowed, Is.False);
            var env = Policy.AssistantEnvironment();
            Assert.That(env["DWSIM_DISABLE_SCRIPTS"], Is.EqualTo("1"));
            Assert.That(env["DWSIM_POLICY_SCRIPTS"], Is.EqualTo("0"));
            Assert.That(env.ContainsKey("DWSIM_POLICY_ONLINEDATABASES"), Is.False);
        }

        [Test]
        public void WithoutTheListenersPolicyServersListenWhereTheyAsk()
        {
            Load("[Policy]", "UpdateCheck = 0");

            Assert.That(Policy.ListenersLoopbackOnly, Is.False);
            Assert.That(Policy.ListenAddress(System.Net.IPAddress.Any), Is.EqualTo(System.Net.IPAddress.Any));
            Assert.That(Policy.ListenHost("0.0.0.0"), Is.EqualTo("0.0.0.0"));
            Assert.That(Policy.ListenHost("+"), Is.EqualTo("+"));
        }

        [Test]
        public void TheLoopbackPolicyKeepsServersOnThisComputer()
        {
            Load("[Policy]", "NetworkListeners = Loopback");

            Assert.That(Policy.ListenersLoopbackOnly, Is.True);
            Assert.That(Policy.ListenAddress(System.Net.IPAddress.Any), Is.EqualTo(System.Net.IPAddress.Loopback));
            Assert.That(Policy.ListenAddress(System.Net.IPAddress.IPv6Any), Is.EqualTo(System.Net.IPAddress.IPv6Loopback));
            Assert.That(Policy.ListenAddress(System.Net.IPAddress.Parse("192.168.1.20")), Is.EqualTo(System.Net.IPAddress.Loopback));
            Assert.That(Policy.ListenAddress(System.Net.IPAddress.Loopback), Is.EqualTo(System.Net.IPAddress.Loopback));
            Assert.That(Policy.ListenHost("0.0.0.0"), Is.EqualTo("127.0.0.1"));
            Assert.That(Policy.ListenHost("+"), Is.EqualTo("127.0.0.1"));
            Assert.That(Policy.ListenHost("server01"), Is.EqualTo("127.0.0.1"));
            Assert.That(Policy.ListenHost("localhost"), Is.EqualTo("localhost"));
            Assert.That(Policy.ListenHost("::1"), Is.EqualTo("::1"));
        }

        [Test]
        public void AnyOtherListenersValueLeavesTheServersAlone()
        {
            Load("[Policy]", "NetworkListeners = Any");

            Assert.That(Policy.ListenersLoopbackOnly, Is.False);
            Assert.That(Policy.ListenAddress(System.Net.IPAddress.Any), Is.EqualTo(System.Net.IPAddress.Any));
        }

        [Test]
        public void ParseBooleanReadsTheUsualForms()
        {
            Assert.That(Policy.ParseBoolean("1"), Is.True);
            Assert.That(Policy.ParseBoolean(" TRUE "), Is.True);
            Assert.That(Policy.ParseBoolean("on"), Is.True);
            Assert.That(Policy.ParseBoolean("0"), Is.False);
            Assert.That(Policy.ParseBoolean("off"), Is.False);
            Assert.That(Policy.ParseBoolean(""), Is.Null);
            Assert.That(Policy.ParseBoolean(null), Is.Null);
        }
    }
}
