using System;
using System.IO;
using System.Linq;
using PlayerState;
using Unity.Entities;
using Xunit;

namespace BetterExplosionsClass.Tests
{
    public class ReviewFixesTests
    {
        private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

        [Fact]
        public void ExplosiveMath_IsTargetablePlayerState_RejectsDeathAndNoClip()
        {
            var alive = new PlayerStateCD { level1State = PlayerStateEnum.Walk };
            var dead = new PlayerStateCD { level1State = PlayerStateEnum.Death };
            var noclip = new PlayerStateCD { level1State = PlayerStateEnum.NoClip };
            var teleporting = new PlayerStateCD { level1State = PlayerStateEnum.Teleporting };

            Assert.True(ExplosiveMath.IsTargetablePlayerState(alive));
            Assert.False(ExplosiveMath.IsTargetablePlayerState(dead));
            Assert.False(ExplosiveMath.IsTargetablePlayerState(noclip));
            Assert.False(ExplosiveMath.IsTargetablePlayerState(teleporting));

            string preSrc = File.ReadAllText(Path.Combine(RepoRoot, "Scripts", "Systems", "ExplosiveScalingPreSystem.cs"));
            Assert.Contains("ComponentType.Exclude<EntityDestroyedCD>()", preSrc);
            Assert.Contains("ComponentType.ReadOnly<Simulate>()", preSrc);
            Assert.Contains("ComponentType.ReadOnly<PlayerStateCD>()", preSrc);
            Assert.Contains("IsTargetablePlayerState", preSrc);
        }

        [Fact]
        public void ExplosiveScalingSystems_TightlyBracketExplosionDamageSystem_ExcludingOtherAttackSystems()
        {
            var preAfter = typeof(ExplosiveScalingPreSystem)
                .GetCustomAttributes(typeof(UpdateAfterAttribute), inherit: false)
                .Cast<UpdateAfterAttribute>()
                .Select(a => a.SystemType)
                .ToList();
            var preBefore = typeof(ExplosiveScalingPreSystem)
                .GetCustomAttributes(typeof(UpdateBeforeAttribute), inherit: false)
                .Cast<UpdateBeforeAttribute>()
                .Select(a => a.SystemType)
                .ToList();

            Assert.Contains(typeof(AttackPlayerSystem), preAfter);
            Assert.Contains(typeof(PlayerAttackSystem), preAfter);
            Assert.Contains(typeof(ExplosionDamageSystem), preBefore);

            var postAfter = typeof(ExplosiveScalingPostSystem)
                .GetCustomAttributes(typeof(UpdateAfterAttribute), inherit: false)
                .Cast<UpdateAfterAttribute>()
                .Select(a => a.SystemType)
                .ToList();
            var postBefore = typeof(ExplosiveScalingPostSystem)
                .GetCustomAttributes(typeof(UpdateBeforeAttribute), inherit: false)
                .Cast<UpdateBeforeAttribute>()
                .Select(a => a.SystemType)
                .ToList();

            Assert.Contains(typeof(ExplosionDamageSystem), postAfter);
            Assert.Contains(typeof(TileDamageSystem), postBefore);
            Assert.Contains(typeof(UpdateHealthSystemGroup), postBefore);
        }

        [Fact]
        public void ExplosionsMenu_CanEditSettings_AllowsTitleAndHost_BlocksRemoteClient()
        {
            Assert.True(ExplosionsMenu.CanEditSettings(inGame: false, hasLocalServer: false));
            Assert.True(ExplosionsMenu.CanEditSettings(inGame: true, hasLocalServer: true));
            Assert.False(ExplosionsMenu.CanEditSettings(inGame: true, hasLocalServer: false));
        }

        [Fact]
        public void BetterExplosionsMod_CanBeUnloaded_ReturnsFalse_ToPreventDuplicateEcsSystems()
        {
            var mod = new BetterExplosionsMod();
            Assert.False(mod.CanBeUnloaded());
        }

        [Fact]
        public void ExplosiveMath_ShouldRunInWorld_RunsOnServerAndLocalHostClient_SkipsRemoteVanillaClient()
        {
            Assert.True(ExplosiveMath.ShouldRunInWorld(isServerWorld: true, hasLocalServerWorld: true));
            Assert.True(ExplosiveMath.ShouldRunInWorld(isServerWorld: true, hasLocalServerWorld: false));
            Assert.True(ExplosiveMath.ShouldRunInWorld(isServerWorld: false, hasLocalServerWorld: true));
            Assert.False(ExplosiveMath.ShouldRunInWorld(isServerWorld: false, hasLocalServerWorld: false));
        }

        [Fact]
        public void ExplosiveScalingPreSystem_SupportsClientPredictionWithLocalServerGuard()
        {
            var filter = (WorldSystemFilterAttribute)typeof(ExplosiveScalingPreSystem)
                .GetCustomAttributes(typeof(WorldSystemFilterAttribute), inherit: false)
                .Single();

            Assert.True((filter.FilterFlags & WorldSystemFilterFlags.ServerSimulation) != 0);
            Assert.True((filter.FilterFlags & WorldSystemFilterFlags.ClientSimulation) != 0);

            string preSrc = File.ReadAllText(Path.Combine(RepoRoot, "Scripts", "Systems", "ExplosiveScalingPreSystem.cs"));
            Assert.Contains("ExplosiveMath.ShouldRunInWorld", preSrc);
        }
    }
}
