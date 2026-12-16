using System;
using System.Collections.Generic;
using Unity.Entities;

namespace BetterExplosionsClass
{
    /// <summary>
    /// Tracks players temporarily granted GodModeCD for a single simulation tick so
    /// ExplosiveScalingPostSystem restores only players whose GodModeCD was originally off.
    /// </summary>
    internal sealed class ShieldedPlayersTracker<TEntity>
    {
        private readonly List<TEntity> _shielded = new List<TEntity>();
        private readonly HashSet<TEntity> _shieldedSet = new HashSet<TEntity>();

        internal int Count => _shielded.Count;

        internal void TryShield(TEntity player, Func<TEntity, bool> isAlreadyGodMode, Action<TEntity> enableGodMode)
        {
            if (_shieldedSet.Contains(player))
            {
                return;
            }

            if (isAlreadyGodMode != null && isAlreadyGodMode(player))
            {
                return;
            }

            enableGodMode?.Invoke(player);
            _shieldedSet.Add(player);
            _shielded.Add(player);
        }

        internal void RestoreAll(Func<TEntity, bool> exists, Action<TEntity> disableGodMode)
        {
            for (int i = 0; i < _shielded.Count; i++)
            {
                TEntity player = _shielded[i];
                if (exists != null && !exists(player))
                {
                    continue;
                }

                disableGodMode?.Invoke(player);
            }

            _shielded.Clear();
            _shieldedSet.Clear();
        }
    }

    internal static class ServerShieldState
    {
        private static readonly Dictionary<World, ShieldedPlayersTracker<Entity>> TrackersByWorld =
            new Dictionary<World, ShieldedPlayersTracker<Entity>>();

        internal static ShieldedPlayersTracker<Entity> GetOrCreate(World world)
        {
            if (world == null)
            {
                return null;
            }

            if (!TrackersByWorld.TryGetValue(world, out ShieldedPlayersTracker<Entity> tracker))
            {
                tracker = new ShieldedPlayersTracker<Entity>();
                TrackersByWorld[world] = tracker;
            }

            return tracker;
        }

        internal static void Remove(World world)
        {
            if (world != null)
            {
                TrackersByWorld.Remove(world);
            }
        }
    }
}
