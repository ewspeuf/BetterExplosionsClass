using System.Collections.Generic;
using Xunit;

namespace BetterExplosionsClass.Tests
{
    public class ShieldedPlayersTrackerTests
    {
        [Fact]
        public void TryShield_DoesNotTouchPreExistingGodModePlayer()
        {
            var tracker = new ShieldedPlayersTracker<int>();
            var godMode = new Dictionary<int, bool> { [1] = true, [2] = false };

            tracker.TryShield(1, id => godMode[id], id => godMode[id] = true);
            tracker.TryShield(2, id => godMode[id], id => godMode[id] = true);

            Assert.Equal(1, tracker.Count);
            Assert.True(godMode[1]);
            Assert.True(godMode[2]);

            tracker.RestoreAll(id => godMode.ContainsKey(id), id => godMode[id] = false);

            Assert.Equal(0, tracker.Count);
            Assert.True(godMode[1]);   // admin GodMode preserved
            Assert.False(godMode[2]);  // temporary shield removed
        }

        [Fact]
        public void TryShield_IsIdempotent_AndRestoreSkipsDestroyedEntities()
        {
            var tracker = new ShieldedPlayersTracker<int>();
            var alive = new HashSet<int> { 10, 20 };
            var godMode = new Dictionary<int, bool> { [10] = false, [20] = false };

            tracker.TryShield(10, id => godMode[id], id => godMode[id] = true);
            tracker.TryShield(10, id => godMode[id], id => godMode[id] = true); // duplicate
            tracker.TryShield(20, id => godMode[id], id => godMode[id] = true);

            Assert.Equal(2, tracker.Count);
            alive.Remove(20); // destroyed mid-tick

            tracker.RestoreAll(id => alive.Contains(id), id => godMode[id] = false);

            Assert.Equal(0, tracker.Count);
            Assert.False(godMode[10]);
            Assert.True(godMode[20]); // skipped safely without throwing
        }
    }
}
