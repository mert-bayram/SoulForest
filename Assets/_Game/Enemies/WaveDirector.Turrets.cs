using System.Collections.Generic;
using Walogamejam.Turrets;

namespace Walogamejam.Enemies
{
    // Turrets on the arena (Turret.All, every peer). The host clears them when a new match starts.
    public sealed partial class WaveDirector
    {
        public IReadOnlyList<Turret> Turrets => Turret.All;

        void ServerClearTurrets()
        {
            var all = new List<Turret>(Turret.All);
            foreach (var turret in all)
                if (turret != null && turret.IsSpawned) turret.NetworkObject.Despawn();
        }
    }
}
