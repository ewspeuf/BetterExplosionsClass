using Unity.Entities;
using Unity.NetCode;

namespace BetterExplosionsClass
{
    /// <summary>
    /// Server-only cleanup system running immediately after vanilla ExplosionDamageSystem
    /// on the exact same simulation tick to restore temporarily shielded players.
    /// </summary>
    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(PredictedSimulationSystemGroup))]
    [UpdateAfter(typeof(ExplosionDamageSystem))]
    [UpdateBefore(typeof(TileDamageSystem))]
    [UpdateBefore(typeof(UpdateHealthSystemGroup))]
    public partial class ExplosiveScalingPostSystem : SystemBase
    {
        protected override void OnDestroy()
        {
            ServerShieldState.Remove(World);
        }

        protected override void OnUpdate()
        {
            ShieldedPlayersTracker<Entity> tracker = ServerShieldState.GetOrCreate(World);
            if (tracker == null || tracker.Count == 0)
            {
                return;
            }

            tracker.RestoreAll(
                e => EntityManager.Exists(e) && EntityManager.HasComponent<GodModeCD>(e),
                e => EntityManager.SetComponentEnabled<GodModeCD>(e, false));
        }
    }
}
