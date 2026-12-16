using PugMod;
using UnityEngine;

namespace BetterExplosionsClass
{
    public class BetterExplosionsMod : IMod
    {
        public const string MOD_NAME = "BetterExplosionsClass";
        public const string MOD_VERSION = "1.0.0";

        public void EarlyInit()
        {
            Debug.Log($"[{MOD_NAME}] v{MOD_VERSION} loading...");
            BetterExplosionsOptions.Load();
        }

        public void Init()
        {
            ExplosionsMenu.TryInitialize();
            Debug.Log($"[{MOD_NAME}] Ready. SelfDamage={BetterExplosionsOptions.SelfDamage}");
        }

        public void Shutdown()
        {
            ExplosionsMenu.Cleanup();
            Debug.Log($"[{MOD_NAME}] Unloaded.");
        }

        public void ModObjectLoaded(UnityEngine.Object obj)
        {
        }

        public bool CanBeUnloaded()
        {
            return false;
        }

        public void Update()
        {
        }
    }
}
