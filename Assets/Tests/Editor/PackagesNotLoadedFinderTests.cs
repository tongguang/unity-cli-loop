using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor.PackageManager;

using io.github.hatayama.UnityCliLoop.FirstPartyTools;

namespace io.github.hatayama.UnityCliLoop.Tests.Editor
{
    /// <summary>
    /// Tests what is reported when Unity did not load what the package files ask for.
    /// </summary>
    [TestFixture]
    public sealed class PackagesNotLoadedFinderTests
    {
        private const string Sdk = "com.qq.weixin.minigame";
        private const string GitId = Sdk + "@https://example.org/sdk.git";
        private const string Manifest = "{\"dependencies\":{\"com.qq.weixin.minigame\":\"https://example.org/sdk.git\"}}";
        private const string LockFile = "{\"dependencies\":{\"com.qq.weixin.minigame\":{" +
            "\"source\":\"git\",\"version\":\"https://example.org/sdk.git\",\"depth\":0,\"hash\":\"abc123\"}}}";

        // Verifies that formatting edits and an unrelated dependency leave a previously unregistered SDK eligible.
        [TestCase("\n")]
        [TestCase("\r\n")]
        public void Find_UnchangedUnregisteredGitPackage_WarnsAndAllowsCompilation(string newline)
        {
            JObject startup = UnregisteredDependencies.Capture(Manifest, LockFile, new string[0]);
            string edited = "{\"dependencies\":{" + newline +
                "\"com.example.added\":\"1.0.0\",\"com.qq.weixin.minigame\":\"https://example.org/sdk.git\"}}";
            JObject current = UnregisteredDependencies.Capture(edited, LockFile + newline, new[] { "com.example.added" });
            UnregisteredDependencies.KeepUnchanged(current, startup);

            HashSet<string> skipped = new();
            if (UnregisteredDependencies.Matches(current, Sdk, PackageSource.Git, GitId, "abc123"))
            {
                skipped.Add(Sdk);
            }
            Dictionary<string, LoadedPackage> wanted = new() { [Sdk] = FakePackageManager.Package("0.1.21") };
            PackageLoadOutcome outcome = PackagesNotLoadedFinder.Find(wanted, new(), skipped);
            Assert.That(outcome.HasErrors, Is.False);
            Assert.That(outcome.Warning, Does.Contain(Sdk).And.Contain("0.1.21"));
        }

        // Verifies a different Git revision, package ID or source cannot use the startup exception.
        [TestCase(PackageSource.Git, GitId, "def456")]
        [TestCase(PackageSource.Git, GitId, null)]
        [TestCase(PackageSource.Git, Sdk + "@https://example.org/fork.git", "abc123")]
        [TestCase(PackageSource.Local, GitId, "abc123")]
        public void Matches_RejectsDifferentGitSources(PackageSource source, string id, string hash)
        {
            JObject startup = UnregisteredDependencies.Capture(Manifest, LockFile, new string[0]);
            Assert.That(UnregisteredDependencies.Matches(startup, Sdk, source, id, hash), Is.False);
        }

        // Verifies a registry dependency has to match both the requested version and the original registry.
        [TestCase(PackageSource.Registry, "1.0.0", "https://registry.example.org", true)]
        [TestCase(PackageSource.Registry, "1.0.1", "https://registry.example.org", false)]
        [TestCase(PackageSource.Registry, "1.0.0", "https://other.example.org", false)]
        [TestCase(PackageSource.Local, "1.0.0", "https://registry.example.org", false)]
        public void Matches_ChecksRegistryIdentity(PackageSource source, string version, string url, bool expected)
        {
            const string manifest = "{\"dependencies\":{\"sdk\":\"1.0.0\"}}";
            const string locked = "{\"dependencies\":{\"sdk\":{\"source\":\"registry\",\"version\":\"1.0.0\"," +
                "\"depth\":0,\"url\":\"https://registry.example.org\"}}}";
            JObject startup = UnregisteredDependencies.Capture(manifest, locked, new string[0]);
            Assert.That(UnregisteredDependencies.Matches(startup, "sdk", source, "sdk@" + version, url), Is.EqualTo(expected));
        }

        // Verifies a new or changed dependency cannot gain an exception during a domain reload or retry.
        [Test]
        public void KeepUnchanged_RejectsChangesToTheRequestOrLockedRevision()
        {
            JObject startup = UnregisteredDependencies.Capture(Manifest, LockFile, new string[0]);
            JObject moved = UnregisteredDependencies.Capture(Manifest.Replace("sdk.git", "fork.git"), LockFile, new string[0]);
            JObject updated = UnregisteredDependencies.Capture(Manifest, LockFile.Replace("abc123", "def456"), new string[0]);
            UnregisteredDependencies.KeepUnchanged(moved, startup);
            UnregisteredDependencies.KeepUnchanged(updated, startup);
            Assert.That(moved.HasValues, Is.False);
            Assert.That(updated.HasValues, Is.False);

            UnregisteredDependencies.KeepUnchanged(startup, new JObject());
            Assert.That(startup.HasValues, Is.False);
        }

        // Verifies a registered package, an absent lock entry and malformed files cannot establish an exception.
        [Test]
        public void Capture_RequiresAnUnregisteredLockedDependency()
        {
            Assert.That(UnregisteredDependencies.Capture(Manifest, LockFile, new[] { Sdk }).HasValues, Is.False);
            Assert.That(UnregisteredDependencies.Capture(Manifest, "{\"dependencies\":{}}", new string[0]).HasValues, Is.False);
            string indirect = LockFile.Replace("\"depth\":0", "\"depth\":1");
            Assert.That(UnregisteredDependencies.Capture(Manifest, indirect, new string[0]).HasValues, Is.False);
            Assert.That(UnregisteredDependencies.Capture("{", LockFile, new string[0]), Is.Null);
            Assert.That(UnregisteredDependencies.Capture(Manifest, "{", new string[0]), Is.Null);
        }

        // Verifies an SDK warning cannot hide a missing new package or a version mismatch in a registered one.
        [Test]
        public void Find_WhenAnotherDependencyFails_StillRefusesCompilation()
        {
            Dictionary<string, LoadedPackage> wanted = new()
            {
                [Sdk] = FakePackageManager.Package("0.1.21"),
                ["new"] = FakePackageManager.Package("1.0.0"),
                ["changed"] = FakePackageManager.Package("2.0.0")
            };
            Dictionary<string, LoadedPackage> loaded = new() { ["changed"] = FakePackageManager.Package("1.0.0") };
            PackageLoadOutcome outcome = PackagesNotLoadedFinder.Find(wanted, loaded, new HashSet<string> { Sdk, "changed" });
            Assert.That(outcome.HasErrors, Is.True);
            Assert.That(outcome.Errors, Has.Length.EqualTo(2));
            Assert.That(outcome.Errors[0], Does.StartWith("changed:"));
            Assert.That(outcome.Errors[1], Does.StartWith("new:"));
        }

        /// <summary>
        /// Verifies a missing package, one from another version or source, and one that is still loaded are each
        /// named, while a package that is loaded as asked is not.
        /// </summary>
        [Test]
        public void Find_WhenTheLoadedPackagesDiffer_NamesEachDifference()
        {
            Dictionary<string, LoadedPackage> wanted = new()
            {
                ["com.example.kept"] = FakePackageManager.Package("1.0.0"),
                ["com.example.missing"] = FakePackageManager.Package("2.0.0"),
                ["com.example.moved"] = new LoadedPackage { Version = "1.0.0", Source = "local" },
                ["com.example.upgraded"] = FakePackageManager.Package("1.1.0")
            };
            Dictionary<string, LoadedPackage> loaded = new()
            {
                ["com.example.kept"] = FakePackageManager.Package("1.0.0"),
                ["com.example.moved"] = FakePackageManager.Package("1.0.0"),
                ["com.example.removed"] = FakePackageManager.Package("3.0.0"),
                ["com.example.upgraded"] = FakePackageManager.Package("1.0.0")
            };

            PackageLoadOutcome outcome = PackagesNotLoadedFinder.Find(wanted, loaded, new HashSet<string>());

            Assert.That(outcome.Warning, Is.Null);
            Assert.That(outcome.Errors, Is.EqualTo(new[]
            {
                "com.example.missing: Unity found version 2.0.0 but did not load it",
                "com.example.moved: Unity found version 1.0.0 but did not load it",
                "com.example.removed: no longer needed, but Unity did not unload it",
                "com.example.upgraded: Unity found version 1.1.0 but did not load it"
            }));
        }
    }
}
