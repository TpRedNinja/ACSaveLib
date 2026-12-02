using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acm
{
    /// <summary>One TerritoryCompletionSaveData entry: a collectible or activity of a territory and its exploration state.</summary>
    public sealed class AcmTerritoryCompletion
    {
        public ulong CompletionObject { get; init; }
        /// <summary>Low 32 bits of the ExplorationState enum (7 = completed).</summary>
        public uint ExplorationState { get; init; }
        public bool IsCompleted => ExplorationState == 7;
    }

    public sealed class AcmTerritory
    {
        public ulong Territory { get; init; }
        public ulong Allegiance { get; init; }
        public bool Discovered { get; init; }
        public ulong ProgressState { get; init; }
        /// <summary>Number of TerritoryCompletionSaveData entries; each holds a CompletionObject and an ExplorationState enum.</summary>
        public int CompletionCount { get; init; }
        public int CompletedCount { get; init; }
        public List<AcmTerritoryCompletion> Completions { get; init; } = new();
    }

    /// <summary>One activity of a location (a quest with a target count).</summary>
    public sealed class AcmLocationActivity
    {
        public uint TargetCount { get; init; }
    }

    public sealed class AcmLocation
    {
        public ulong Location { get; init; }
        /// <summary>Low 32 bits of the LocationSaveData State enum.</summary>
        public uint State { get; init; }
        public int ActivityCount { get; init; }
        public uint Trust { get; init; }
        public List<AcmLocationActivity> Activities { get; init; } = new();
    }

    /// <summary>One Intel entry: an entity the player has found intel for, with its position as stored (raw bytes).</summary>
    public sealed class AcmIntel
    {
        public ulong Entity { get; init; }
        public byte[] EntityPosition { get; init; } = System.Array.Empty<byte>();
    }

    /// <summary>One RHP entry (a point of the exploration system with a synchronised flag).</summary>
    public sealed class AcmRhp
    {
        public ulong RhpEntity { get; init; }
        public bool Synchronized { get; init; }
        public bool KnownTerritoryCompletionsSynced { get; init; }
    }

    /// <summary>An InventoryItemData entry (collectable bookkeeping per item).</summary>
    public sealed class AcmCollectedItem
    {
        public ulong Item { get; init; }
        public bool New { get; init; }
        public bool Acknowledged { get; init; }
        public bool AlreadyPossessed { get; init; }
        /// <summary>Low 32 bits of the CollectableState enum.</summary>
        public uint CollectableState { get; init; }
    }

    /// <summary>ExplorationSaveData: territories with their completions, locations with activities, intels and RHPs.</summary>
    public sealed class AcmExploration
    {
        public List<AcmTerritory> Territories { get; private set; } = new();
        public List<AcmLocation> Locations { get; private set; } = new();
        public List<AcmIntel> Intels { get; private set; } = new();
        public List<AcmRhp> Rhps { get; private set; } = new();

        public static AcmExploration From(Props p)
        {
            var r = new AcmExploration();
            foreach (var e in p.Elements("Territories"))
            {
                var list = new List<AcmTerritoryCompletion>();
                int done = 0;
                foreach (var c in e.Elements("Completions"))
                {
                    var item = new AcmTerritoryCompletion { CompletionObject = c.U64("CompletionObject"), ExplorationState = c.Enum("ExplorationState") };
                    if (item.IsCompleted) done++;
                    list.Add(item);
                }
                r.Territories.Add(new AcmTerritory { Territory = e.U64("Territory"), Allegiance = e.U64("Allegiance"), Discovered = e.Bool("Discovered"), ProgressState = e.U64("ProgressState"), CompletionCount = list.Count, CompletedCount = done, Completions = list });
            }
            foreach (var e in p.Elements("Locations"))
            {
                var acts = new List<AcmLocationActivity>();
                foreach (var a in e.Elements("Activities")) acts.Add(new AcmLocationActivity { TargetCount = a.U32("TargetCount") });
                r.Locations.Add(new AcmLocation { Location = e.U64("Location"), State = e.Enum("State"), ActivityCount = acts.Count, Trust = e.U32("Trust"), Activities = acts });
            }
            foreach (var e in p.Elements("Intels"))
                r.Intels.Add(new AcmIntel { Entity = e.U64("Entity"), EntityPosition = e.Get("EntityPosition")?.Bytes ?? System.Array.Empty<byte>() });
            foreach (var e in p.Elements("RHPs"))
                r.Rhps.Add(new AcmRhp { RhpEntity = e.U64("RHPEntity"), Synchronized = e.Bool("Synchronized"), KnownTerritoryCompletionsSynced = e.Bool("KnownTerritoryCompletionsSynced") });
            return r;
        }
    }
}
