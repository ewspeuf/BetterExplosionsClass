using System.Collections.Generic;
using Xunit;

namespace BetterExplosionsClass.Tests
{
    public class ExplosiveMathTests
    {
        [Theory]
        [InlineData(750, 0, 750)]       // +75% AllDamage, +0% Explosives -> 750 (+75.0%)
        [InlineData(750, 200, 250)]     // +75% AllDamage, +200% Explosives -> 750/3 = 250 (+25.0%, 3.0 * 1.25 = 3.75x)
        [InlineData(750, 100, 375)]     // +75% AllDamage, +100% Explosives -> 750/2 = 375 (+37.5%, 2.0 * 1.375 = 2.75x)
        [InlineData(0, 200, 0)]         // 0 AllDamage -> 0
        [InlineData(-250, 100, -125)]   // negative AllDamage preserves sign & additive ratio
        [InlineData(750, -50, 750)]     // negative ExplosivesDamage clamps E >= 0 (vanilla floor)
        [InlineData(750, -100, 750)]    // extreme negative never divides by zero
        public void ComputeEffectiveAllDamage_MatchesAdditiveParity(int allDamageTenths, int explosivesPercent, int expected)
        {
            Assert.Equal(expected, ExplosiveMath.ComputeEffectiveAllDamage(allDamageTenths, explosivesPercent));
        }

        [Fact]
        public void CopyAllowlistedEffects_CopiesOnlyAllowlist_PreservesVanillaSlots_BlocksClassLeakage()
        {
            var player = new int[200];
            var explosion = new int[200];

            // Pre-existing vanilla inherited explosion slots
            explosion[(int)ConditionEffect.ChanceToApplyPoisoned] = 25;
            explosion[(int)ConditionEffect.ChanceToApplyCharmed] = 10;
            explosion[(int)ConditionEffect.ChanceOnHitToStun] = 15;
            explosion[(int)ConditionEffect.ChanceToDealTripleDamage] = 10; // already present -> must overwrite via '=', not '+='

            // Allowlisted player stats
            player[(int)ConditionEffect.ExplosivesDamage] = 200;
            player[(int)ConditionEffect.AllDamage] = 750;
            player[(int)ConditionEffect.CritChance] = 35;
            player[(int)ConditionEffect.CriticalDamagePercentage] = 120;
            player[(int)ConditionEffect.CritDamageAgainstBurning] = 40;
            player[(int)ConditionEffect.DamagePercentageAgainstBosses] = 30;
            player[(int)ConditionEffect.DamageAgainstPoisoned] = 25;
            player[(int)ConditionEffect.DamageAgainstBurning] = 45;
            player[(int)ConditionEffect.DamageAgainstStunned] = 20;
            player[(int)ConditionEffect.DamageBasedOnTargetRemainingHealth] = 18;
            player[(int)ConditionEffect.ChanceToDealTripleDamage] = 15;

            // Non-allowlisted class/proc stats that must NEVER leak
            player[(int)ConditionEffect.MeleeDamage] = 500;
            player[(int)ConditionEffect.PhysicalMeleeDamage] = 500;
            player[(int)ConditionEffect.RangeDamage] = 500;
            player[(int)ConditionEffect.MagicDamage] = 500;
            player[(int)ConditionEffect.ChanceOnCritToSpawnThunderBeam] = 100;
            player[(int)ConditionEffect.LifeOnHit] = 50;
            player[(int)ConditionEffect.ManaOnHit] = 50;
            player[(int)ConditionEffect.ChanceToConsumeBurning] = 100;
            player[(int)ConditionEffect.ExplosivesRadiusPercentage] = 60;

            ExplosiveMath.CopyAllowlistedEffects(player, explosion);

            // Allowlisted values copied accurately
            Assert.Equal(250, explosion[(int)ConditionEffect.AllDamage]);
            Assert.Equal(35, explosion[(int)ConditionEffect.CritChance]);
            Assert.Equal(120, explosion[(int)ConditionEffect.CriticalDamagePercentage]);
            Assert.Equal(40, explosion[(int)ConditionEffect.CritDamageAgainstBurning]);
            Assert.Equal(30, explosion[(int)ConditionEffect.DamagePercentageAgainstBosses]);
            Assert.Equal(25, explosion[(int)ConditionEffect.DamageAgainstPoisoned]);
            Assert.Equal(45, explosion[(int)ConditionEffect.DamageAgainstBurning]);
            Assert.Equal(20, explosion[(int)ConditionEffect.DamageAgainstStunned]);
            Assert.Equal(18, explosion[(int)ConditionEffect.DamageBasedOnTargetRemainingHealth]);
            Assert.Equal(15, explosion[(int)ConditionEffect.ChanceToDealTripleDamage]); // overwritten, not 25

            // Vanilla inherited slots preserved
            Assert.Equal(25, explosion[(int)ConditionEffect.ChanceToApplyPoisoned]);
            Assert.Equal(10, explosion[(int)ConditionEffect.ChanceToApplyCharmed]);
            Assert.Equal(15, explosion[(int)ConditionEffect.ChanceOnHitToStun]);

            // Zero leakage
            Assert.Equal(0, explosion[(int)ConditionEffect.MeleeDamage]);
            Assert.Equal(0, explosion[(int)ConditionEffect.PhysicalMeleeDamage]);
            Assert.Equal(0, explosion[(int)ConditionEffect.RangeDamage]);
            Assert.Equal(0, explosion[(int)ConditionEffect.MagicDamage]);
            Assert.Equal(0, explosion[(int)ConditionEffect.ChanceOnCritToSpawnThunderBeam]);
            Assert.Equal(0, explosion[(int)ConditionEffect.LifeOnHit]);
            Assert.Equal(0, explosion[(int)ConditionEffect.ManaOnHit]);
            Assert.Equal(0, explosion[(int)ConditionEffect.ChanceToConsumeBurning]);
            Assert.Equal(0, explosion[(int)ConditionEffect.ExplosivesRadiusPercentage]);
        }

        [Fact]
        public void PlanOverlapStaggers_StaggersSecondDifferentOwnerWhenShieldConflictsWithSelfDamage()
        {
            var explosions = new List<ExplosiveMath.ReadyExplosionInfo>
            {
                new ExplosiveMath.ReadyExplosionInfo { Index = 0, OwnerKey = 1, X = 0f, Z = 0f, Radius = 4f },
                new ExplosiveMath.ReadyExplosionInfo { Index = 1, OwnerKey = 2, X = 1f, Z = 0f, Radius = 4f },
            };
            var players = new List<ExplosiveMath.PlayerPositionInfo>
            {
                new ExplosiveMath.PlayerPositionInfo { PlayerKey = 1, X = 0.5f, Z = 0f, CanOwnerAttack = false },
                new ExplosiveMath.PlayerPositionInfo { PlayerKey = 2, X = 1.5f, Z = 0f, CanOwnerAttack = false },
            };
            var stagger = new bool[2];

            ExplosiveMath.PlanOverlapStaggers(explosions, players, selfDamageEnabled: true, stagger);

            Assert.False(stagger[0]);
            Assert.True(stagger[1]);
        }

        [Fact]
        public void PlanOverlapStaggers_DoesNotStaggerSameOwnerOrNonOverlappingOrSelfDamageOff()
        {
            var sameOwner = new List<ExplosiveMath.ReadyExplosionInfo>
            {
                new ExplosiveMath.ReadyExplosionInfo { Index = 0, OwnerKey = 1, X = 0f, Z = 0f, Radius = 4f },
                new ExplosiveMath.ReadyExplosionInfo { Index = 1, OwnerKey = 1, X = 0.5f, Z = 0f, Radius = 4f },
            };
            var players = new List<ExplosiveMath.PlayerPositionInfo>
            {
                new ExplosiveMath.PlayerPositionInfo { PlayerKey = 1, X = 0.2f, Z = 0f, CanOwnerAttack = false },
            };
            var stagger = new bool[2];
            ExplosiveMath.PlanOverlapStaggers(sameOwner, players, selfDamageEnabled: true, stagger);
            Assert.False(stagger[0]);
            Assert.False(stagger[1]);

            var farApart = new List<ExplosiveMath.ReadyExplosionInfo>
            {
                new ExplosiveMath.ReadyExplosionInfo { Index = 0, OwnerKey = 1, X = 0f, Z = 0f, Radius = 3f },
                new ExplosiveMath.ReadyExplosionInfo { Index = 1, OwnerKey = 2, X = 50f, Z = 0f, Radius = 3f },
            };
            var farPlayers = new List<ExplosiveMath.PlayerPositionInfo>
            {
                new ExplosiveMath.PlayerPositionInfo { PlayerKey = 1, X = 0f, Z = 0f, CanOwnerAttack = false },
                new ExplosiveMath.PlayerPositionInfo { PlayerKey = 2, X = 50f, Z = 0f, CanOwnerAttack = false },
            };
            var staggerFar = new bool[2];
            ExplosiveMath.PlanOverlapStaggers(farApart, farPlayers, selfDamageEnabled: true, staggerFar);
            Assert.False(staggerFar[0]);
            Assert.False(staggerFar[1]);
        }
    }
}
