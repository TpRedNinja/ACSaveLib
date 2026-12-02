using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acv
{
    /// <summary>One TerritoryCompletionSaveData entry: a collectible or activity of a territory and its exploration state.</summary>
    public sealed class AcvTerritoryCompletion
    {
        public ulong CompletionObject { get; init; }
        /// <summary>Low 32 bits of the ExplorationState enum (7 = completed).</summary>
        public uint ExplorationState { get; init; }
        public bool IsCompleted => ExplorationState == 7;
    }

    public sealed class AcvTerritory
    {
        public ulong Territory { get; init; }
        public ulong Allegiance { get; init; }
        public bool Discovered { get; init; }
        public ulong ProgressState { get; init; }
        /// <summary>Number of TerritoryCompletionSaveData entries; each holds a CompletionObject and an ExplorationState enum.</summary>
        public int CompletionCount { get; init; }
        public int CompletedCount { get; init; }
        public List<AcvTerritoryCompletion> Completions { get; init; } = new();
    }

    /// <summary>One activity of a location (a quest with a target count).</summary>
    public sealed class AcvLocationActivity
    {
        public uint TargetCount { get; init; }
    }

    public sealed class AcvLocation
    {
        public ulong Location { get; init; }
        /// <summary>Low 32 bits of the LocationSaveData State enum.</summary>
        public uint State { get; init; }
        public int ActivityCount { get; init; }
        public uint Trust { get; init; }
        public List<AcvLocationActivity> Activities { get; init; } = new();
    }

    /// <summary>One Intel entry: an entity the player has found intel for, with its position as stored (raw bytes).</summary>
    public sealed class AcvIntel
    {
        public ulong Entity { get; init; }
        public byte[] EntityPosition { get; init; } = System.Array.Empty<byte>();
    }

    /// <summary>One RHP entry (a point of the exploration system with a synchronised flag).</summary>
    public sealed class AcvRhp
    {
        public ulong RhpEntity { get; init; }
        public bool Synchronized { get; init; }
        public bool KnownTerritoryCompletionsSynced { get; init; }
    }

    /// <summary>An InventoryItemData entry (collectable bookkeeping per item).</summary>
    public sealed class AcvCollectedItem
    {
        public ulong Item { get; init; }
        public bool New { get; init; }
        public bool Acknowledged { get; init; }
        public bool AlreadyPossessed { get; init; }
        /// <summary>Low 32 bits of the CollectableState enum.</summary>
        public uint CollectableState { get; init; }
    }

    /// <summary>ExplorationSaveData: territories with their completions, locations with activities, intels and RHPs.</summary>
    public sealed class AcvExploration
    {
        public List<AcvTerritory> Territories { get; private set; } = new();
        public List<AcvLocation> Locations { get; private set; } = new();
        public List<AcvIntel> Intels { get; private set; } = new();
        public List<AcvRhp> Rhps { get; private set; } = new();

        public static AcvExploration From(Props p)
        {
            var r = new AcvExploration();
            foreach (var e in p.Elements("Territories"))
            {
                var list = new List<AcvTerritoryCompletion>();
                int done = 0;
                foreach (var c in e.Elements("Completions"))
                {
                    var item = new AcvTerritoryCompletion { CompletionObject = c.U64("CompletionObject"), ExplorationState = c.Enum("ExplorationState") };
                    if (item.IsCompleted) done++;
                    list.Add(item);
                }
                r.Territories.Add(new AcvTerritory { Territory = e.U64("Territory"), Allegiance = e.U64("Allegiance"), Discovered = e.Bool("Discovered"), ProgressState = e.U64("ProgressState"), CompletionCount = list.Count, CompletedCount = done, Completions = list });
            }
            foreach (var e in p.Elements("Locations"))
            {
                var acts = new List<AcvLocationActivity>();
                foreach (var a in e.Elements("Activities")) acts.Add(new AcvLocationActivity { TargetCount = a.U32("TargetCount") });
                r.Locations.Add(new AcvLocation { Location = e.U64("Location"), State = e.Enum("State"), ActivityCount = acts.Count, Trust = e.U32("Trust"), Activities = acts });
            }
            foreach (var e in p.Elements("Intels"))
                r.Intels.Add(new AcvIntel { Entity = e.U64("Entity"), EntityPosition = e.Get("EntityPosition")?.Bytes ?? System.Array.Empty<byte>() });
            foreach (var e in p.Elements("RHPs"))
                r.Rhps.Add(new AcvRhp { RhpEntity = e.U64("RHPEntity"), Synchronized = e.Bool("Synchronized"), KnownTerritoryCompletionsSynced = e.Bool("KnownTerritoryCompletionsSynced") });
            return r;
        }
    }
}
