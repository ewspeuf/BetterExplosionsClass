using System.Collections.Generic;
using System.Text;
using Xunit;

namespace BetterExplosionsClass.Tests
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
            BetterExplosionsOptions.Load(storage);

            Assert.True(BetterExplosionsOptions.SelfDamage);
            Assert.True(storage.FileExists(BetterExplosionsOptions.FILE_PATH));
        }

        [Fact]
        public void SetSelfDamage_PersistsAndReloadsFalse()
        {
            var storage = new InMemoryStorage();
            BetterExplosionsOptions.Load(storage);
            BetterExplosionsOptions.SelfDamage = false;

            BetterExplosionsOptions.ResetToDefaults(new InMemoryStorage());
            Assert.True(BetterExplosionsOptions.SelfDamage);

            BetterExplosionsOptions.Load(storage);
            Assert.False(BetterExplosionsOptions.SelfDamage);
        }

        [Fact]
        public void Load_WhenCorruptJson_BacksUpAndFallsBackToDefaults()
        {
            var storage = new InMemoryStorage();
            byte[] badBytes = Encoding.UTF8.GetBytes("{ not valid json");
            storage.Files[BetterExplosionsOptions.FILE_PATH] = badBytes;

            BetterExplosionsOptions.Load(storage);

            Assert.True(BetterExplosionsOptions.SelfDamage);
            Assert.True(storage.FileExists(BetterExplosionsOptions.BACKUP_FILE_PATH));
            Assert.Equal(badBytes, storage.Files[BetterExplosionsOptions.BACKUP_FILE_PATH]);
        }

        [Fact]
        public void ResetToDefaults_RestoresSelfDamageTrueAndFiresOptionsChanged()
        {
            var storage = new InMemoryStorage();
            BetterExplosionsOptions.Load(storage);
            BetterExplosionsOptions.SelfDamage = false;
            bool fired = false;
            System.Action handler = () => fired = true;
            BetterExplosionsOptions.OptionsChanged += handler;
            try
            {
                BetterExplosionsOptions.ResetToDefaults(storage);

                Assert.True(BetterExplosionsOptions.SelfDamage);
                Assert.True(fired);
            }
            finally
            {
                BetterExplosionsOptions.OptionsChanged -= handler;
            }
        }
    }
}
