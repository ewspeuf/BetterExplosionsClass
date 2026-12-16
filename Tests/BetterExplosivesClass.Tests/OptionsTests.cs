using System.Collections.Generic;
using System.Text;
using Xunit;

namespace BetterExplosivesClass.Tests
{
    public class OptionsTests
    {
        private sealed class InMemoryStorage : IOptionsStorage
        {
            public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
            public readonly HashSet<string> Dirs = new HashSet<string>();
            public bool FileExists(string path) => Files.ContainsKey(path);
            public byte[] Read(string path) => Files[path];
            public void Write(string path, byte[] bytes) => Files[path] = bytes;
            public bool DirectoryExists(string path) => Dirs.Contains(path);
            public void CreateDirectory(string path) => Dirs.Add(path);
        }

        [Fact]
        public void Load_WhenMissing_CreatesDefaultOptionsWithSelfDamageTrue()
        {
            var storage = new InMemoryStorage();
            BetterExplosivesOptions.Load(storage);

            Assert.True(BetterExplosivesOptions.SelfDamage);
            Assert.True(storage.FileExists(BetterExplosivesOptions.FILE_PATH));
        }

        [Fact]
        public void SetSelfDamage_PersistsAndReloadsFalse()
        {
            var storage = new InMemoryStorage();
            BetterExplosivesOptions.Load(storage);
            BetterExplosivesOptions.SelfDamage = false;

            BetterExplosivesOptions.ResetToDefaults(new InMemoryStorage());
            Assert.True(BetterExplosivesOptions.SelfDamage);

            BetterExplosivesOptions.Load(storage);
            Assert.False(BetterExplosivesOptions.SelfDamage);
        }

        [Fact]
        public void Load_WhenCorruptJson_BacksUpAndFallsBackToDefaults()
        {
            var storage = new InMemoryStorage();
            byte[] badBytes = Encoding.UTF8.GetBytes("{ not valid json");
            storage.Files[BetterExplosivesOptions.FILE_PATH] = badBytes;

            BetterExplosivesOptions.Load(storage);

            Assert.True(BetterExplosivesOptions.SelfDamage);
            Assert.True(storage.FileExists(BetterExplosivesOptions.BACKUP_FILE_PATH));
            Assert.Equal(badBytes, storage.Files[BetterExplosivesOptions.BACKUP_FILE_PATH]);
        }

        [Fact]
        public void ResetToDefaults_RestoresSelfDamageTrueAndFiresOptionsChanged()
        {
            var storage = new InMemoryStorage();
            BetterExplosivesOptions.Load(storage);
            BetterExplosivesOptions.SelfDamage = false;
            bool fired = false;
            System.Action handler = () => fired = true;
            BetterExplosivesOptions.OptionsChanged += handler;
            try
            {
                BetterExplosivesOptions.ResetToDefaults(storage);

                Assert.True(BetterExplosivesOptions.SelfDamage);
                Assert.True(fired);
            }
            finally
            {
                BetterExplosivesOptions.OptionsChanged -= handler;
            }
        }
    }
}
