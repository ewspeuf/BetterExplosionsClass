using System;
using System.Collections.Generic;
using PlayerState;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Transforms;
using UnityEngine;

namespace BetterExplosionsClass
{
    /// <summary>
    /// Runs right before vanilla ExplosionDamageSystem on ServerSimulation (authoritative)
    /// and on ClientSimulation only when a local server is active (single-player / P2P host)
    /// so predicted damage/crit numbers match server hits cleanly without double numbers.
    /// Injects allowlisted Explosives-valid stats onto ready player-owned explosions
    /// (cameFromExplosive == true) and enforces Self-Damage + world Friendly Fire rules.
    /// </summary>
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation | WorldSystemFilterFlags.ClientSimulation)]
    [UpdateInGroup(typeof(PredictedSimulationSystemGroup))]
    [UpdateAfter(typeof(AttackPlayerSystem))]
    [UpdateAfter(typeof(PlayerAttackSystem))]
    [UpdateBefore(typeof(ExplosionDamageSystem))]
    public partial class ExplosiveScalingPreSystem : SystemBase
    {
        private struct CandidateExplosion
        {
            public Entity Entity;
            public Entity Owner;
            public ExplosionCD Explosion;
            public float3 Position;
        }

        private struct LivingPlayer
        {
            public Entity Entity;
            public float3 Position;
            public FactionCD Faction;
        }

        private EntityQuery _explosionQuery;
        private EntityQuery _playerQuery;
        private EntityQuery _networkTimeQuery;
        private EntityQuery _worldInfoQuery;

        private readonly List<CandidateExplosion> _candidates = new List<CandidateExplosion>();
        private readonly List<LivingPlayer> _livingPlayers = new List<LivingPlayer>();
        private readonly List<ExplosiveMath.ReadyExplosionInfo> _readyInfos = new List<ExplosiveMath.ReadyExplosionInfo>();
        private readonly List<ExplosiveMath.PlayerPositionInfo> _playerInfos = new List<ExplosiveMath.PlayerPositionInfo>();
        private readonly Dictionary<int, FactionCD> _ownerFactionByKey = new Dictionary<int, FactionCD>();
        private int _loggedErrors;

        protected override void OnCreate()
        {
            _explosionQuery = GetEntityQuery(
                ComponentType.ReadWrite<ExplosionCD>(),
                ComponentType.ReadOnly<OwnerReferenceCD>(),
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<Simulate>(),
                ComponentType.Exclude<EntityDestroyedCD>());

            _playerQuery = GetEntityQuery(
                ComponentType.ReadOnly<PlayerGhost>(),
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<FactionCD>(),
                ComponentType.ReadOnly<PlayerStateCD>(),
                ComponentType.Exclude<EntityDestroyedCD>());

            _networkTimeQuery = GetEntityQuery(ComponentType.ReadOnly<NetworkTime>());
            _worldInfoQuery = GetEntityQuery(ComponentType.ReadOnly<WorldInfoCD>());

            RequireForUpdate<NetworkTime>();
        }

        protected override void OnDestroy()
        {
            ServerShieldState.Remove(World);
        }

        protected override void OnUpdate()
        {
            bool isServerWorld = World.IsServer();
            if (!ExplosiveMath.ShouldRunInWorld(isServerWorld, HasLocalServerWorld()))
            {
                return;
            }

            if (_explosionQuery.IsEmptyIgnoreFilter || !_networkTimeQuery.TryGetSingleton<NetworkTime>(out NetworkTime networkTime))
            {
                return;
            }

            try
            {
                ProcessReadyExplosions(networkTime.ServerTick, isServerWorld);
            }
            catch (Exception ex)
            {
                if (_loggedErrors++ < 5)
                {
                    Debug.LogWarning($"[{BetterExplosionsMod.MOD_NAME}] ExplosiveScalingPreSystem error: {ex}");
                }
            }
        }

        private static bool HasLocalServerWorld()
        {
            var worlds = World.All;
            for (int i = 0; i < worlds.Count; i++)
            {
                World w = worlds[i];
                if (w != null && w.IsCreated && w.IsServer())
                {
                    return true;
                }
            }

            return false;
        }

        private void ProcessReadyExplosions(NetworkTick currentTick, bool isServerWorld)
        {
            _candidates.Clear();

            using (NativeArray<Entity> entities = _explosionQuery.ToEntityArray(Allocator.Temp))
            using (NativeArray<ExplosionCD> explosions = _explosionQuery.ToComponentDataArray<ExplosionCD>(Allocator.Temp))
            using (NativeArray<OwnerReferenceCD> owners = _explosionQuery.ToComponentDataArray<OwnerReferenceCD>(Allocator.Temp))
            using (NativeArray<LocalTransform> transforms = _explosionQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp))
            {
                for (int i = 0; i < entities.Length; i++)
                {
                    ExplosionCD exp = explosions[i];
                    if (!exp.cameFromExplosive || exp.hasDealtDamage)
                    {
                        continue;
                    }

                    if (!exp.delayTimer.isRunning || !exp.delayTimer.IsTimerElapsed(currentTick))
                    {
                        continue;
                    }

                    Entity owner = owners[i].owner;
                    if (owner == Entity.Null || !EntityManager.Exists(owner) || !EntityManager.HasComponent<PlayerGhost>(owner))
                    {
                        continue;
                    }

                    _candidates.Add(new CandidateExplosion
                    {
                        Entity = entities[i],
                        Owner = owner,
                        Explosion = exp,
                        Position = transforms[i].Position,
                    });
                }
            }

            if (_candidates.Count == 0)
            {
                return;
            }

            bool selfDamage = BetterExplosionsOptions.SelfDamage;
            WorldInfoCD worldInfo = _worldInfoQuery.TryGetSingleton<WorldInfoCD>(out WorldInfoCD wi) ? wi : default;

            bool[] staggerFlags = null;
            if (isServerWorld && selfDamage)
            {
                CollectLivingPlayers();
                if (_candidates.Count > 1 && _livingPlayers.Count > 0)
                {
                    staggerFlags = PlanStaggers(worldInfo);
                }
            }

            ShieldedPlayersTracker<Entity> tracker = isServerWorld ? ServerShieldState.GetOrCreate(World) : null;

            for (int i = 0; i < _candidates.Count; i++)
            {
                CandidateExplosion cand = _candidates[i];
                if (!EntityManager.Exists(cand.Entity) || !EntityManager.Exists(cand.Owner))
                {
                    continue;
                }

                if (staggerFlags != null && staggerFlags[i])
                {
                    ExplosionCD delayed = cand.Explosion;
                    delayed.delayTimer.Start(currentTick, 1u);
                    EntityManager.SetComponentData(cand.Entity, delayed);
                    continue;
                }

                InjectAllowlistedEffects(cand.Owner, cand.Entity);
                ApplySelfDamageAndFriendlyFire(cand, selfDamage, isServerWorld, worldInfo, tracker);
            }
        }

        private void CollectLivingPlayers()
        {
            _livingPlayers.Clear();
            if (_playerQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            using (NativeArray<Entity> playerEntities = _playerQuery.ToEntityArray(Allocator.Temp))
            using (NativeArray<LocalTransform> playerTransforms = _playerQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp))
            using (NativeArray<FactionCD> playerFactions = _playerQuery.ToComponentDataArray<FactionCD>(Allocator.Temp))
            using (NativeArray<PlayerStateCD> playerStates = _playerQuery.ToComponentDataArray<PlayerStateCD>(Allocator.Temp))
            {
                for (int i = 0; i < playerEntities.Length; i++)
                {
                    if (!ExplosiveMath.IsTargetablePlayerState(playerStates[i]))
                    {
                        continue;
                    }

                    _livingPlayers.Add(new LivingPlayer
                    {
                        Entity = playerEntities[i],
                        Position = playerTransforms[i].Position,
                        Faction = playerFactions[i],
                    });
                }
            }
        }

        private bool[] PlanStaggers(WorldInfoCD worldInfo)
        {
            _readyInfos.Clear();
            _playerInfos.Clear();
            _ownerFactionByKey.Clear();

            for (int i = 0; i < _candidates.Count; i++)
            {
                CandidateExplosion c = _candidates[i];
                _readyInfos.Add(new ExplosiveMath.ReadyExplosionInfo
                {
                    Index = i,
                    OwnerKey = c.Owner.Index,
                    X = c.Position.x,
                    Z = c.Position.z,
                    Radius = c.Explosion.radius,
                });

                if (!_ownerFactionByKey.ContainsKey(c.Owner.Index) && EntityManager.HasComponent<FactionCD>(c.Owner))
                {
                    _ownerFactionByKey[c.Owner.Index] = EntityManager.GetComponentData<FactionCD>(c.Owner);
                }
            }

            for (int i = 0; i < _livingPlayers.Count; i++)
            {
                LivingPlayer p = _livingPlayers[i];
                _playerInfos.Add(new ExplosiveMath.PlayerPositionInfo
                {
                    PlayerKey = p.Entity.Index,
                    X = p.Position.x,
                    Z = p.Position.z,
                    CanOwnerAttack = false,
                });
            }

            bool[] staggerFlags = new bool[_candidates.Count];
            ExplosiveMath.PlanOverlapStaggers(
                _readyInfos,
                _playerInfos,
                selfDamageEnabled: true,
                (ownerKey, playerIndex) =>
                {
                    if (!_ownerFactionByKey.TryGetValue(ownerKey, out FactionCD ownerFaction))
                    {
                        return false;
                    }

                    return ownerFaction.CanAttack(_livingPlayers[playerIndex].Faction, worldInfo);
                },
                staggerFlags);

            return staggerFlags;
        }

        private void InjectAllowlistedEffects(Entity owner, Entity explosionEntity)
        {
            if (!EntityManager.HasBuffer<SummarizedConditionEffectsBuffer>(owner))
            {
                return;
            }

            int playerLen = EntityManager.GetBuffer<SummarizedConditionEffectsBuffer>(owner).Length;
            if (playerLen <= 0)
            {
                return;
            }

            if (!EntityManager.HasBuffer<SummarizedConditionEffectsBuffer>(explosionEntity))
            {
                EntityManager.AddBuffer<SummarizedConditionEffectsBuffer>(explosionEntity);
            }

            DynamicBuffer<SummarizedConditionEffectsBuffer> explosionBuf = EntityManager.GetBuffer<SummarizedConditionEffectsBuffer>(explosionEntity);
            if (explosionBuf.Length < playerLen)
            {
                explosionBuf.Resize(playerLen, NativeArrayOptions.ClearMemory);
            }

            DynamicBuffer<SummarizedConditionEffectsBuffer> playerBuf = EntityManager.GetBuffer<SummarizedConditionEffectsBuffer>(owner);
            ExplosiveMath.CopyAllowlistedEffects(playerBuf, explosionBuf);
        }

        private void ApplySelfDamageAndFriendlyFire(
            in CandidateExplosion cand,
            bool selfDamage,
            bool isServerWorld,
            in WorldInfoCD worldInfo,
            ShieldedPlayersTracker<Entity> tracker)
        {
            bool ownerHasFaction = EntityManager.HasComponent<FactionCD>(cand.Owner);
            FactionCD ownerFaction = ownerHasFaction ? EntityManager.GetComponentData<FactionCD>(cand.Owner) : default;

            if (!selfDamage)
            {
                if (ownerHasFaction && EntityManager.HasComponent<FactionCD>(cand.Entity))
                {
                    EntityManager.SetComponentData(cand.Entity, ownerFaction);
                }
                return;
            }

            if (!isServerWorld || tracker == null)
            {
                return;
            }

            for (int p = 0; p < _livingPlayers.Count; p++)
            {
                LivingPlayer other = _livingPlayers[p];
                if (other.Entity == cand.Owner)
                {
                    continue;
                }

                if (!ExplosiveMath.IsWithinShieldRange(cand.Position.x, cand.Position.z, other.Position.x, other.Position.z, cand.Explosion.radius))
                {
                    continue;
                }

                bool canAttackOther = ownerHasFaction && ownerFaction.CanAttack(other.Faction, worldInfo);
                if (canAttackOther)
                {
                    continue;
                }

                if (!EntityManager.Exists(other.Entity) || !EntityManager.HasComponent<GodModeCD>(other.Entity))
                {
                    continue;
                }

                tracker.TryShield(
                    other.Entity,
                    e => EntityManager.IsComponentEnabled<GodModeCD>(e),
                    e => EntityManager.SetComponentEnabled<GodModeCD>(e, true));
            }
        }
    }
}
