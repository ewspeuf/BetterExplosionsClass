using System;
using PugMod;
using UnityEngine;

namespace BetterExplosivesClass
{
    public class BetterExplosivesMod : IMod
    {
        public const string MOD_NAME = "BetterExplosivesClass";
        public const string MOD_VERSION = "1.0.0";

        internal static Action OnMenuInitialize { get; set; }
        internal static Action OnMenuCleanup { get; set; }

        public void EarlyInit()
        {
            Debug.Log($"[{MOD_NAME}] v{MOD_VERSION} loading...");
            BetterExplosivesOptions.Load();
        }

        public void Init()
        {
            OnMenuInitialize?.Invoke();
            Debug.Log($"[{MOD_NAME}] Ready. SelfDamage={BetterExplosivesOptions.SelfDamage}");
        }

        public void Shutdown()
        {
            OnMenuCleanup?.Invoke();
            Debug.Log($"[{MOD_NAME}] Unloaded.");
        }

        public void ModObjectLoaded(UnityEngine.Object obj)
        {
        }

        public bool CanBeUnloaded()
        {
            return true;
        }

        public void Update()
        {
        }
    }
}
