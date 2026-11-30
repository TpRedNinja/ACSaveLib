using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Aco
{
    public sealed class AcoAccomplishment
    {
        public ulong ObjectId { get; init; }
        public bool Inactive { get; init; }
        public bool Completed { get; init; }
        public uint CurrentCount { get; init; }
    }

    public sealed class AcoStatistic
    {
        public uint StatId { get; init; }
        public uint StatValue { get; init; }
    }

    /// <summary>The main container of an Origins game save: typed models of the named top-level fields. Unnamed keys stay in the node tree.</summary>
    public sealed class AcoGameData
    {
        public bool HasGameData { get; private set; }
        public uint ContextId { get; private set; }
        public MissionHistory Narrative { get; private set; } = new();
        public MissionHistory Side { get; private set; } = new();
        public ulong CurrentRoot { get; private set; }
        public ulong CurrentMission { get; private set; }
        public ulong World { get; private set; }
        public ulong PlayerPortal { get; private set; }
        public ulong MissionPortal { get; private set; }
        public ulong TransitionProfile { get; private set; }
        public ulong TimeOfDay { get; private set; }
        public uint AnimusNumRecentEntries { get; private set; }
        public List<ulong> AnimusUnlockedEntries { get; private set; } = new();
        public List<ulong> AnimusEntriesData { get; private set; } = new();
        public List<ulong> UnlockedTutorials { get; private set; } = new();
        public List<ulong> NewTutorials { get; private set; } = new();
        public List<ulong> NewCraftingItems { get; private set; } = new();
        public List<ulong> DiscoveredPOIElements { get; private set; } = new();
        public List<AcoAccomplishment> Accomplishments { get; private set; } = new();
        public AcoPlayerProgression Progression { get; private set; } = new();
        /// <summary>Number of UncollectedInventoryItemsOnMapDelta entries of ProgressionSnapshotDelta.</summary>
        public int SnapshotDeltaUncollectedCount { get; private set; }
        /// <summary>OnlineGameSaveData > PlayerProfileSaveData > Statistics.</summary>
        public List<AcoStatistic> PlayerStatistics { get; private set; } = new();
        /// <summary>OnlineGameSaveData > HeroStatsSaveData > Statistics.</summary>
        public List<AcoStatistic> HeroStatistics { get; private set; } = new();
        public List<ulong> DiscoveredIcons { get; private set; } = new();

        public static AcoGameData From(List<Node> root)
        {
            var r = new AcoGameData();
            foreach (var n in root)
            {
                var p = new Props(n.Children);
                switch (n.Name)
                {
                    case "ContextID": r.ContextId = (uint)n.Value; break;
                    case "NarrativeMissionHistory": r.HasGameData = true; r.Narrative = MissionHistory.From(n); break;
                    case "SideMissionHistory": r.Side = MissionHistory.From(n); break;
                    case "CurrentRoot": r.CurrentRoot = n.Value; break;
                    case "CurrentMission": r.CurrentMission = n.Value; break;
                    case "World": r.World = n.Value; break;
                    case "PlayerPortal": r.PlayerPortal = n.Value; break;
                    case "MissionPortal": r.MissionPortal = n.Value; break;
                    case "TransitionProfile": r.TransitionProfile = n.Value; break;
                    case "TimeOfDay": r.TimeOfDay = n.Value; break;
                    case "AnimusDatabaseData": r.AnimusNumRecentEntries = p.U32("NumRecentEntries"); r.AnimusUnlockedEntries = p.Packed("UnlockedEntries"); r.AnimusEntriesData = p.Packed("EntriesData"); break;
                    case "TutorialData": r.UnlockedTutorials = p.Packed("UnlockedTutorials"); r.NewTutorials = p.Packed("NewTutorials"); break;
                    case "CraftingData": r.NewCraftingItems = p.Packed("NewCraftingItems"); break;
                    case "BlackBoxData": r.DiscoveredPOIElements = p.Packed("DiscoveredPOIElements"); break;
                    case "AccomplishmentManagerData":
                        foreach (var e in p.Elements("AccomplishmentEntries"))
                            r.Accomplishments.Add(new AcoAccomplishment { ObjectId = e.U64("ObjectID"), Inactive = e.Bool("Inactive"), Completed = e.Bool("Completed"), CurrentCount = e.U32("CurrentCount") });
                        break;
                    case "ProgressionSaveData": r.Progression = AcoPlayerProgression.From(n); break;
                    case "ProgressionSnapshotDelta": r.SnapshotDeltaUncollectedCount = p.Packed("UncollectedInventoryItemsOnMapDelta").Count; break;
                    case "OnlineGameSaveData":
                        foreach (var e in p.Obj("PlayerProfileSaveData").Elements("Statistics")) r.PlayerStatistics.Add(new AcoStatistic { StatId = e.U32("StatId"), StatValue = e.U32("StatValue") });
                        foreach (var e in p.Obj("HeroStatsSaveData").Elements("Statistics")) r.HeroStatistics.Add(new AcoStatistic { StatId = e.U32("StatId"), StatValue = e.U32("StatValue") });
                        break;
                    case "PermanentIconSaveData": r.DiscoveredIcons = p.Packed("DiscoveredIcons"); break;
                }
            }
            return r;
        }
    }
}
