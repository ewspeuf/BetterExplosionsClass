using PugMod;
using UnityEngine;

namespace BetterExplosivesClass
{
    public class BetterExplosivesMod : IMod
    {
        public const string MOD_NAME = "BetterExplosivesClass";
        public const string MOD_VERSION = "1.0.0";

        public void EarlyInit()
        {
            Debug.Log($"[{MOD_NAME}] v{MOD_VERSION} loading...");
            BetterExplosivesOptions.Load();
        }

        public void Init()
        {
            ExplosivesMenu.TryInitialize();
            Debug.Log($"[{MOD_NAME}] Ready. SelfDamage={BetterExplosivesOptions.SelfDamage}");
        }

        public void Shutdown()
        {
            ExplosivesMenu.Cleanup();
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
