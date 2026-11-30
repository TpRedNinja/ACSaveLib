using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acod
{
    public sealed class AcodAccomplishment
    {
        public ulong ObjectId { get; init; }
        public bool Inactive { get; init; }
        public bool Completed { get; init; }
        public uint CurrentCount { get; init; }
    }

    public sealed class AcodStatistic
    {
        public uint StatId { get; init; }
        /// <summary>Float for the player profile statistics (the viewer shows 210.0 for id 65536, the header TimePlayed); hero statistics read the same way.</summary>
        public float StatValue { get; init; }
    }

    public sealed class AcodInventoryItem
    {
        public ulong Item { get; init; }
        public bool New { get; init; }
        public bool Acknowledged { get; init; }
        /// <summary>Low 32 bits of the CollectableState enum (the high 32 bits hold the hash of the value's name).</summary>
        public uint CollectableState { get; init; }
    }

    public sealed class AcodItemLock
    {
        public ulong ObjectId { get; init; }
        public uint LockMask { get; init; }
        public uint UnlockMask { get; init; }
    }

    public sealed class AcodWorldState
    {
        public ulong StateId { get; init; }
        public bool Active { get; init; }
        public bool AlreadyActivated { get; init; }
    }

    public sealed class AcodTutorial
    {
        public ulong Tutorial { get; init; }
        public bool WasPlayed { get; init; }
    }

    /// <summary>Exploration data of one world (ExplorationManagerPerWorldSaveData).</summary>
    public sealed class AcodExplorationWorld
    {
        public ulong World { get; init; }
        public List<ulong> DiscoveredTerritories { get; init; } = new();
        public List<ulong> SynchronizedRhps { get; init; } = new();
        /// <summary>Number of entries of Locations (the entries are objects; they stay in the node tree).</summary>
        public int LocationCount { get; init; }
    }

    /// <summary>One quest of a quest flow (QuestOperators entry: QuestSaveData of an operator).</summary>
    public sealed class AcodQuest
    {
        public ulong QuestOperator { get; init; }
        public ulong Quest { get; init; }
        /// <summary>Low 32 bits of the Status enum; the meaning of the values is not confirmed.</summary>
        public uint Status { get; init; }
        public bool IsInProgress { get; init; }
        public bool IsNew { get; init; }
        public uint StartTimeStamp { get; init; }
        public uint VersionHash { get; init; }
        public int ObjectiveCount { get; init; }
        public int StarterCount { get; init; }
        public int CompletedCheckpointCount { get; init; }
        public int InProgressCheckpointCount { get; init; }
    }

    public sealed class AcodQuestFlow
    {
        public ulong QuestFlow { get; init; }
        public ulong TrackedQuest { get; init; }
        public int CompletedCheckpointCount { get; init; }
        public int InProgressCheckpointCount { get; init; }
        public List<AcodQuest> Quests { get; init; } = new();
    }

    /// <summary>The game data containers of an Odyssey game save: typed models of the named fields. Unnamed keys and the large raw blobs stay in the node tree.</summary>
    public sealed class AcodGameData
    {
        public bool HasGameData { get; private set; }
        public uint PlaythroughIteration { get; private set; }
        public bool IsEligibleForNewGamePlus { get; private set; }
        public string Location { get; private set; } = "";
        public string TrackedQuestName { get; private set; } = "";
        public ulong World { get; private set; }
        public ulong PlayerPortal { get; private set; }
        public ulong DynamicPlayerPortal { get; private set; }
        public ulong OverridePortal { get; private set; }
        public ulong TransitionProfile { get; private set; }
        public float TimeOfDay { get; private set; }
        public uint DifficultyMode { get; private set; }
        /// <summary>Raw U64 values of GameStatsManagerSaveData (units not known).</summary>
        public ulong PlayerUsedEagleCumulatedTime { get; private set; }
        public ulong PlayerSwamCumulatedDistance { get; private set; }
        public ulong PlayerRodeCumulatedDistance { get; private set; }
        public ulong PlayerRanCumulatedDistance { get; private set; }
        public List<AcodAccomplishment> Accomplishments { get; private set; } = new();
        /// <summary>The ProgressionSaveData object that holds data (the copy inside AssassinSaveGameData is empty).</summary>
        public AcodPlayerProgression Progression { get; private set; } = new();
        public List<AcodInventoryItem> InventoryItems { get; private set; } = new();
        public List<AcodStatistic> PlayerStatistics { get; private set; } = new();
        public List<AcodStatistic> HeroStatistics { get; private set; } = new();
        public List<AcodItemLock> ItemLocks { get; private set; } = new();
        public List<AcodWorldState> WorldStates { get; private set; } = new();
        public List<AcodTutorial> Tutorials { get; private set; } = new();
        public List<AcodExplorationWorld> Exploration { get; private set; } = new();
        public List<AcodQuestFlow> QuestFlows { get; private set; } = new();
        public List<ulong> DiscoveredIcons { get; private set; } = new();
        public List<ulong> NewPresentDayFileEntries { get; private set; } = new();

        public static AcodGameData From(List<Node> root)
        {
            var r = new AcodGameData();
            foreach (var n in root)
            {
                var p = new Props(n.Children);
                switch (n.Name)
                {
                    case "PlaythroughIteration": r.HasGameData = true; r.PlaythroughIteration = (uint)n.Value; break;
                    case "IsEligibleForNewGamePlus": r.IsEligibleForNewGamePlus = n.Value != 0; break;
                    case "LocationValue": if (n.Text != null) r.Location = n.Text; break;
                    case "TrackedQuestValue": if (n.Text != null) r.TrackedQuestName = n.Text; break;
                    case "World": if (n.Value != 0) r.World = n.Value; break;
                    case "PlayerPortal": if (n.Value != 0) r.PlayerPortal = n.Value; break;
                    case "DynamicPlayerPortal": if (n.Value != 0) r.DynamicPlayerPortal = n.Value; break;
                    case "OverridePortal": if (n.Value != 0) r.OverridePortal = n.Value; break;
                    case "TransitionProfile": if (n.Value != 0) r.TransitionProfile = n.Value; break;
                    case "TimeOfDay": r.TimeOfDay = System.BitConverter.UInt32BitsToSingle((uint)n.Value); break;
                    case "PlayerOptionsSaveGameData": if (p.Get("DifficultyMode") != null) r.DifficultyMode = p.Enum("DifficultyMode"); break;
                    case "GameStatsManagerSaveData":
                        r.PlayerUsedEagleCumulatedTime = p.U64("PlayerUsedEagleCumulatedTime"); r.PlayerSwamCumulatedDistance = p.U64("PlayerSwamCumulatedDistance");
                        r.PlayerRodeCumulatedDistance = p.U64("PlayerRodeCumulatedDistance"); r.PlayerRanCumulatedDistance = p.U64("PlayerRanCumulatedDistance");
                        break;
                    case "AccomplishmentManagerData":
                        foreach (var e in p.Elements("AccomplishmentEntries"))
                            r.Accomplishments.Add(new AcodAccomplishment { ObjectId = e.U64("ObjectID"), Inactive = e.Bool("Inactive"), Completed = e.Bool("Completed"), CurrentCount = e.U32("CurrentCount") });
                        break;
                    case "ProgressionSaveData" when n.Kind == NodeKind.Object:
                        { var pr = AcodPlayerProgression.From(n); if (pr.Characters.Count > 0 || pr.DataInitialized) r.Progression = pr; }
                        foreach (var e in p.Obj("InventoryItemDataRepository").Elements("InventoryItemDataList"))
                            r.InventoryItems.Add(new AcodInventoryItem { Item = e.U64("Item"), New = e.Bool("New"), Acknowledged = e.Bool("Acknowledged"), CollectableState = e.Enum("CollectableState") });
                        break;
                    case "OnlineGameSaveData":
                        foreach (var e in p.Obj("PlayerProfileSaveData").Elements("Statistics")) r.PlayerStatistics.Add(new AcodStatistic { StatId = e.U32("StatId"), StatValue = e.Float("StatValue") });
                        foreach (var e in p.Obj("HeroStatsSaveData").Elements("Statistics")) r.HeroStatistics.Add(new AcodStatistic { StatId = e.U32("StatId"), StatValue = e.Float("StatValue") });
                        foreach (var e in p.Obj("ItemLockSaveData").Elements("ItemLockSaveDataEntries"))
                            r.ItemLocks.Add(new AcodItemLock { ObjectId = e.U64("ObjectID"), LockMask = e.U32("LockMask"), UnlockMask = e.U32("UnlockMask") });
                        break;
                    case "PermanentIconSaveData": r.DiscoveredIcons.AddRange(p.Packed("DiscoveredIcons")); break;
                    case "PresentDaySaveData": r.NewPresentDayFileEntries.AddRange(p.Packed("NewFileEntries")); break;
                    case "WorldStateManagerSaveData":
                        foreach (var e in p.Elements("StateSaveDataList"))
                            r.WorldStates.Add(new AcodWorldState { StateId = e.U64("StateID"), Active = e.Bool("Active"), AlreadyActivated = e.Bool("AlreadyActivated") });
                        break;
                    case "TutorialSystemSaveData":
                        foreach (var e in p.Elements("TutorialSaveData")) r.Tutorials.Add(new AcodTutorial { Tutorial = e.U64("Tutorial"), WasPlayed = e.Bool("WasPlayed") });
                        break;
                    case "ExplorationPerWorldsSaveData":
                        foreach (var e in n.Elements)
                        {
                            var ep = new Props(e.Children); var d = ep.Obj("Data");
                            r.Exploration.Add(new AcodExplorationWorld { World = ep.U64("World"), DiscoveredTerritories = d.Packed("DiscoveredTerritories"), SynchronizedRhps = d.Packed("SynchronizedRHPs"), LocationCount = d.ElementCount("Locations") });
                        }
                        break;
                    case "QuestSystemSaveData" when n.Kind == NodeKind.Object:
                        foreach (var f in p.Elements("QuestFlowSaveData")) r.QuestFlows.Add(ReadFlow(f));
                        break;
                }
            }
            return r;
        }

        private static AcodQuestFlow ReadFlow(Props f)
        {
            var cp = f.Obj("QuestCheckpointContainer");
            var flow = new AcodQuestFlow
            {
                QuestFlow = f.U64("QuestFlow"), TrackedQuest = f.U64("TrackedQuest"),
                CompletedCheckpointCount = cp.ElementCount("CompletedCheckpoints"), InProgressCheckpointCount = cp.ElementCount("InProgressCheckpoints"),
            };
            foreach (var o in f.Elements("QuestOperators"))
            {
                var q = o.Obj("QuestSaveData");
                if (q.IsEmpty) continue;
                var qc = q.Obj("QuestCheckpointContainer");
                flow.Quests.Add(new AcodQuest
                {
                    QuestOperator = o.U64("QuestOperator"), Quest = q.U64("Quest"), Status = q.Enum("Status"), IsInProgress = q.Bool("IsInProgress"), IsNew = q.Bool("IsNew"),
                    StartTimeStamp = q.U32("StartTimeStamp"), VersionHash = q.U32("VersionHash"), ObjectiveCount = q.ElementCount("QuestObjectives"), StarterCount = q.ElementCount("QuestStarters"),
                    CompletedCheckpointCount = qc.ElementCount("CompletedCheckpoints"), InProgressCheckpointCount = qc.ElementCount("InProgressCheckpoints"),
                });
            }
            return flow;
        }
    }
}
