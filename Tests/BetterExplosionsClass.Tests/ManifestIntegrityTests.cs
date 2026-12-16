using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace BetterExplosionsClass.Tests
{
    public class ManifestIntegrityTests
    {
        private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

        [Fact]
        public void ModManifest_HasServerSideFlags_AndListsAllScripts()
        {
            string manifestPath = Path.Combine(RepoRoot, "ModManifest.json");
            Assert.True(File.Exists(manifestPath));

            JObject json = JObject.Parse(File.ReadAllText(manifestPath));
            Assert.Equal("BetterExplosionsClass", (string)json["name"]);
            Assert.Equal(0, (int)json["requiredOn"]);
            Assert.False((bool)json["disableHarmonyPatching"]);
            Assert.False((bool)json["disableScripts"]);
            Assert.True((bool)json["accessesExtraAssemblies"]);

            var listed = json["files"]
                .Select(f => ((string)f["path"]).Replace('\\', '/'))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            string scriptsDir = Path.Combine(RepoRoot, "Scripts");
            var actual = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories)
                .Select(p => Path.GetRelativePath(RepoRoot, p).Replace('\\', '/'))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(actual, listed);
            Assert.Contains("Scripts/UI/ExplosionsMenu.cs", listed);
            Assert.Contains("Scripts/UI/ExplosionsOptionBase.cs", listed);
            Assert.Contains("Scripts/Systems/ExplosiveScalingPreSystem.cs", listed);
            Assert.Contains("Scripts/Systems/ExplosiveScalingPostSystem.cs", listed);
        }

        [Fact]
        public void EcsSystems_ServerAndGuardedClientFiltersAreValid()
        {
            string preSrc = File.ReadAllText(Path.Combine(RepoRoot, "Scripts", "Systems", "ExplosiveScalingPreSystem.cs"));
            Assert.Contains("ServerSimulation", preSrc);
            Assert.Contains("ShouldRunInWorld", preSrc);

            string postSrc = File.ReadAllText(Path.Combine(RepoRoot, "Scripts", "Systems", "ExplosiveScalingPostSystem.cs"));
            Assert.Contains("ServerSimulation", postSrc);
            Assert.DoesNotContain("ClientSimulation", postSrc);
        }
    }
}
