using System;
using System.Collections.Generic;
using PlayerState;
using Unity.Entities;

namespace BetterExplosivesClass
{
    /// <summary>
    /// Pure additive damage math, allowlisted ConditionEffect copying, and
    /// same-tick multi-owner overlap staggering logic.
    /// </summary>
    internal static class ExplosiveMath
    {
        internal const float ShieldRadiusPadding = 1.5f;

        internal static readonly ConditionEffect[] RawAllowlistedEffects =
        {
            ConditionEffect.CritChance,
            ConditionEffect.CriticalDamagePercentage,
            ConditionEffect.CritDamageAgainstBurning,
            ConditionEffect.DamagePercentageAgainstBosses,
            ConditionEffect.DamageAgainstPoisoned,
            ConditionEffect.DamageAgainstBurning,
            ConditionEffect.DamageAgainstStunned,
            ConditionEffect.DamageBasedOnTargetRemainingHealth,
            ConditionEffect.ChanceToDealTripleDamage,
        };

        internal struct ReadyExplosionInfo
        {
            public int Index;
            public int OwnerKey;
            public float X;
            public float Z;
            public float Radius;
        }

        internal struct PlayerPositionInfo
        {
            public int PlayerKey;
            public float X;
            public float Z;
            public bool CanOwnerAttack;
        }

        /// <summary>
        /// Computes the effective AllDamage value (in 1/1000 units, matching CalculateDamage's
        /// damageIncreasePercentage / 1000f bucket) so that an explosion pre-multiplied by
        /// (1 + max(0, ExplosivesDamage) / 100f) scales additively as (1 + Explosives% + All%).
        /// </summary>
        internal static int ComputeEffectiveAllDamage(int playerAllDamageTenths, int playerExplosivesDamagePercent)
        {
            if (playerAllDamageTenths == 0)
            {
                return 0;
            }

            float explosivesBonus = Math.Max(0, playerExplosivesDamagePercent) / 100f;
            float denominator = Math.Max(0.01f, 1f + explosivesBonus);
            return (int)Math.Round(playerAllDamageTenths / denominator, MidpointRounding.AwayFromZero);
        }

        internal static void CopyAllowlistedEffects(int[] playerEffects, int[] explosionEffects)
        {
            if (playerEffects == null || explosionEffects == null)
            {
                return;
            }

            int allDamageIdx = (int)ConditionEffect.AllDamage;
            int explosivesIdx = (int)ConditionEffect.ExplosivesDamage;
            if (allDamageIdx < playerEffects.Length && allDamageIdx < explosionEffects.Length)
            {
                int expPct = explosivesIdx < playerEffects.Length ? playerEffects[explosivesIdx] : 0;
                explosionEffects[allDamageIdx] = ComputeEffectiveAllDamage(playerEffects[allDamageIdx], expPct);
            }

            for (int i = 0; i < RawAllowlistedEffects.Length; i++)
            {
                int idx = (int)RawAllowlistedEffects[i];
                if (idx >= 0 && idx < playerEffects.Length && idx < explosionEffects.Length)
                {
                    explosionEffects[idx] = playerEffects[idx];
                }
            }
        }

        internal static void CopyAllowlistedEffects(
            DynamicBuffer<SummarizedConditionEffectsBuffer> playerEffects,
            DynamicBuffer<SummarizedConditionEffectsBuffer> explosionEffects)
        {
            int allDamageIdx = (int)ConditionEffect.AllDamage;
            int explosivesIdx = (int)ConditionEffect.ExplosivesDamage;
            if (allDamageIdx < playerEffects.Length && allDamageIdx < explosionEffects.Length)
            {
                int expPct = explosivesIdx < playerEffects.Length ? playerEffects[explosivesIdx].value : 0;
                var entry = explosionEffects[allDamageIdx];
                entry.value = ComputeEffectiveAllDamage(playerEffects[allDamageIdx].value, expPct);
                explosionEffects[allDamageIdx] = entry;
            }

            for (int i = 0; i < RawAllowlistedEffects.Length; i++)
            {
                int idx = (int)RawAllowlistedEffects[i];
                if (idx >= 0 && idx < playerEffects.Length && idx < explosionEffects.Length)
                {
                    var entry = explosionEffects[idx];
                    entry.value = playerEffects[idx].value;
                    explosionEffects[idx] = entry;
                }
            }
        }

        internal static bool ShouldRunInWorld(bool isServerWorld, bool hasLocalServerWorld)
        {
            return isServerWorld || hasLocalServerWorld;
        }

        internal static bool IsTargetablePlayerState(PlayerStateCD state)
        {
            return !PlayerController.IsDyingOrDead(state) && !state.HasAnyState(PlayerStateEnum.NoClip);
        }

        internal static bool IsWithinShieldRange(float ax, float az, float bx, float bz, float explosionRadius)
        {
            float maxDist = Math.Max(0f, explosionRadius) + ShieldRadiusPadding;
            float dx = ax - bx;
            float dz = az - bz;
            return (dx * dx + dz * dz) <= (maxDist * maxDist);
        }

        internal static void PlanOverlapStaggers(
            IReadOnlyList<ReadyExplosionInfo> readyExplosions,
            IReadOnlyList<PlayerPositionInfo> players,
            bool selfDamageEnabled,
            bool[] staggerFlags)
        {
            PlanOverlapStaggers(
                readyExplosions,
                players,
                selfDamageEnabled,
                (ownerKey, playerIndex) => players[playerIndex].CanOwnerAttack,
                staggerFlags);
        }

        /// <summary>
        /// When self-damage is enabled, temporary GodModeCD shielding is tick-wide across all
        /// explosions executing in ExplosionDamageSystem. If a second explosion from a different
        /// owner would either have its owner shielded by an earlier explosion OR would shield an
        /// earlier explosion's owner who is within their own blast radius, stagger the second
        /// explosion by 1 tick (~16 ms) so each blast shields its exact non-hostile target set.
        /// </summary>
        internal static void PlanOverlapStaggers(
            IReadOnlyList<ReadyExplosionInfo> readyExplosions,
            IReadOnlyList<PlayerPositionInfo> players,
            bool selfDamageEnabled,
            Func<int, int, bool> canOwnerAttackPlayerIndex,
            bool[] staggerFlags)
        {
            if (staggerFlags == null)
            {
                return;
            }

            for (int i = 0; i < staggerFlags.Length; i++)
            {
                staggerFlags[i] = false;
            }

            if (!selfDamageEnabled || readyExplosions == null || readyExplosions.Count <= 1 || players == null || players.Count == 0)
            {
                return;
            }

            var activeSelfVulnerableOwners = new HashSet<int>();
            var activeShieldedPlayers = new HashSet<int>();
            var candidateShields = new List<int>();

            for (int i = 0; i < readyExplosions.Count && i < staggerFlags.Length; i++)
            {
                ReadyExplosionInfo exp = readyExplosions[i];
                candidateShields.Clear();

                bool ownerInOwnBlast = false;
                bool conflict = false;

                for (int p = 0; p < players.Count; p++)
                {
                    PlayerPositionInfo pl = players[p];
                    if (!IsWithinShieldRange(exp.X, exp.Z, pl.X, pl.Z, exp.Radius))
                    {
                        continue;
                    }

                    if (pl.PlayerKey == exp.OwnerKey)
                    {
                        ownerInOwnBlast = true;
                        if (activeShieldedPlayers.Contains(exp.OwnerKey))
                        {
                            conflict = true;
                            break;
                        }
                    }
                    else if (!canOwnerAttackPlayerIndex(exp.OwnerKey, p))
                    {
                        if (activeSelfVulnerableOwners.Contains(pl.PlayerKey))
                        {
                            conflict = true;
                            break;
                        }
                        candidateShields.Add(pl.PlayerKey);
                    }
                }

                if (conflict)
                {
                    staggerFlags[i] = true;
                    continue;
                }

                if (ownerInOwnBlast)
                {
                    activeSelfVulnerableOwners.Add(exp.OwnerKey);
                }

                for (int s = 0; s < candidateShields.Count; s++)
                {
                    activeShieldedPlayers.Add(candidateShields[s]);
                }
            }
        }
    }
}
