using System;
using System.Text;
using Newtonsoft.Json;
using PugMod;
using UnityEngine;

namespace BetterExplosionsClass
{
    internal interface IOptionsStorage
    {
        bool FileExists(string path);
        byte[] Read(string path);
        void Write(string path, byte[] bytes);
        bool DirectoryExists(string path);
        void CreateDirectory(string path);
    }

    internal static class BetterExplosionsOptions
    {
        internal const string FILE_PATH = BetterExplosionsMod.MOD_NAME + "/Options.json";
        internal const string BACKUP_FILE_PATH = BetterExplosionsMod.MOD_NAME + "/Options.json.bak";

        private static readonly IOptionsStorage DefaultStorage = new ConfigFilesystemStorage();
        private static IOptionsStorage _activeStorage = DefaultStorage;
        private static OptionsData _data = new OptionsData();

        internal static event Action OptionsChanged;

        internal static bool SelfDamage
        {
            get => _data.SelfDamage;
            set
            {
                if (_data.SelfDamage == value)
                {
                    return;
                }

                _data.SelfDamage = value;
                Save();
                OptionsChanged?.Invoke();
            }
        }

        internal static void Load(IOptionsStorage storage = null)
        {
            _activeStorage = storage ?? DefaultStorage;
            byte[] rawBytes = null;
            try
            {
                if (!_activeStorage.FileExists(FILE_PATH))
                {
                    _data = new OptionsData();
                    Save(_activeStorage);
                    return;
                }

                rawBytes = _activeStorage.Read(FILE_PATH);
                if (rawBytes == null || rawBytes.Length == 0)
                {
                    throw new JsonException("Options.json is empty.");
                }

                string json = Encoding.UTF8.GetString(rawBytes);
                OptionsData loaded = JsonConvert.DeserializeObject<OptionsData>(json);
                if (loaded == null)
                {
                    throw new JsonException("Options.json deserialized to null.");
                }

                _data = loaded;
            }
            catch (Exception ex)
            {
                SafeLogWarning($"[{BetterExplosionsMod.MOD_NAME}] Failed to load Options.json, backing up to Options.json.bak and using defaults: {ex.Message}");
                if (rawBytes != null && rawBytes.Length > 0)
                {
                    TryWriteBackup(_activeStorage, rawBytes);
                }

                _data = new OptionsData();
                Save(_activeStorage);
            }
        }

        internal static void ResetToDefaults(IOptionsStorage storage = null)
        {
            if (storage != null)
            {
                _activeStorage = storage;
            }

            _data = new OptionsData();
            Save(_activeStorage);
            OptionsChanged?.Invoke();
        }

        internal static void Save(IOptionsStorage storage = null)
        {
            IOptionsStorage target = storage ?? _activeStorage ?? DefaultStorage;
            try
            {
                if (!target.DirectoryExists(BetterExplosionsMod.MOD_NAME))
                {
                    target.CreateDirectory(BetterExplosionsMod.MOD_NAME);
                }

                string json = JsonConvert.SerializeObject(_data, Formatting.Indented);
                target.Write(FILE_PATH, Encoding.UTF8.GetBytes(json));
            }
            catch (Exception ex)
            {
                SafeLogWarning($"[{BetterExplosionsMod.MOD_NAME}] Failed to save Options.json: {ex.Message}");
            }
        }

        private static void TryWriteBackup(IOptionsStorage target, byte[] rawBytes)
        {
            try
            {
                if (!target.DirectoryExists(BetterExplosionsMod.MOD_NAME))
                {
                    target.CreateDirectory(BetterExplosionsMod.MOD_NAME);
                }

                target.Write(BACKUP_FILE_PATH, rawBytes);
            }
            catch (Exception backupEx)
            {
                SafeLogWarning($"[{BetterExplosionsMod.MOD_NAME}] Failed to back up Options.json: {backupEx.Message}");
            }
        }

        private static void SafeLogWarning(string message)
        {
            try
            {
                if (API.ModLoader != null)
                {
                    Debug.LogWarning(message);
                }
            }
            catch
            {
                // Non-Unity unit test runner.
            }
        }

        private sealed class OptionsData
        {
            public bool SelfDamage { get; set; } = true;
        }

        private sealed class ConfigFilesystemStorage : IOptionsStorage
        {
            public bool FileExists(string path) => API.ConfigFilesystem != null && API.ConfigFilesystem.FileExists(path);
            public byte[] Read(string path) => API.ConfigFilesystem.Read(path);
            public void Write(string path, byte[] bytes) => API.ConfigFilesystem.Write(path, bytes);
            public bool DirectoryExists(string path) => API.ConfigFilesystem != null && API.ConfigFilesystem.DirectoryExists(path);
            public void CreateDirectory(string path) => API.ConfigFilesystem.CreateDirectory(path);
        }
    }
}
