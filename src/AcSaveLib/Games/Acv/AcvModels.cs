using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acv
{
    public sealed class AcvAccomplishment
    {
        public ulong ObjectId { get; init; }
        public bool Inactive { get; init; }
        public bool Completed { get; init; }
        public uint CurrentCount { get; init; }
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
    }

    public sealed class AcvLocation
    {
        public ulong Location { get; init; }
        /// <summary>Low 32 bits of the LocationSaveData State enum.</summary>
        public uint State { get; init; }
        public int ActivityCount { get; init; }
        public uint Trust { get; init; }
    }

    /// <summary>One entry of QuestFlowSaveData.QuestOperators.</summary>
    public sealed class AcvQuestOperator
    {
        public ulong QuestOperator { get; init; }
        public ulong Quest { get; init; }
        /// <summary>Low 32 bits of the QuestStatus enum (4 = Completed).</summary>
        public uint Status { get; init; }
        public bool IsNew { get; init; }
        public uint StartTimeStamp { get; init; }
        public uint CelebratedTimeStamp { get; init; }
    }

    public sealed class AcvSettlementArea
    {
        public ulong Area { get; init; }
        public int StructureSlotCount { get; init; }
        public int CosmeticSlotCount { get; init; }
    }

    /// <summary>One CrewUnitSaveData entry (a raider of the crew).</summary>
    public sealed class AcvCrewUnit
    {
        public ulong UnitData { get; init; }
        public ulong DefaultRole { get; init; }
        public ulong RiverRaidRole { get; init; }
        public bool IsRecruited { get; init; }
        public bool IsNew { get; init; }
        public uint UniqueId { get; init; }
        public uint LoyaltyValue { get; init; }
    }

    /// <summary>Typed view of the named top-level fields of a Valhalla game save. Fields that are not typed stay in <see cref="AcvSaveFile.Root"/>.</summary>
    public sealed class AcvGameData
    {
        public bool HasGameData { get; private set; }
        public uint PlaythroughIteration { get; private set; }
        public ulong World { get; private set; }
        public float TimeOfDay { get; private set; }
        public uint KillCount { get; private set; }
        public uint ConflictCount { get; private set; }
        public bool IsPermaDeathSave { get; private set; }
        public bool IsPlayerDeadInThisSave { get; private set; }
        public List<AcvAccomplishment> Accomplishments { get; private set; } = new();
        public List<AcvTerritory> Territories { get; private set; } = new();
        public int RhpCount { get; private set; }
        public List<AcvLocation> Locations { get; private set; } = new();
        public int IntelCount { get; private set; }
        public AcvProgression Progression { get; private set; } = new();
        public List<AcvQuestOperator> QuestOperators { get; private set; } = new();
        public ulong CurrentQuest { get; private set; }
        public ulong CurrentQuestFlow { get; private set; }
        public ulong LastCompletedQuest { get; private set; }
        public Dictionary<string, uint> CustomDifficulty { get; private set; } = new();
        public uint StatsBoostingSkillLevel { get; private set; }
        public bool MeteorBoostActive { get; private set; }
        public bool MeteorBoostApplied { get; private set; }
        public bool SkipPrologue { get; private set; }
        public bool SaveDataMergeDone { get; private set; }
        public uint DlcPlaythroughStatus { get; private set; }
        public List<AcvSettlementArea> SettlementAreas { get; private set; } = new();
        public List<AcvCrewUnit> CrewUnits { get; private set; } = new();
        public int MasteryChallengeLocationCount { get; private set; }

        private static readonly string[] DifficultyNames =
        {
            "BrushWithDeathTimingSetting", "BrushWithDeathDurationSetting", "DetectionEscape", "DetectionWhileAiming", "NPCDamageModifierSetting", "PlayerDamageModifierSetting",
            "HealRationRatioSetting", "AdrenalineRationRatioSetting", "ParryTimingWindowSetting", "PerfectDodgeTimingSetting", "PerfectDodgeDurationSetting",
        };

        public static AcvGameData From(List<Node> root)
        {
            var r = new AcvGameData();
            foreach (var n in root)
            {
                var p = new Props(n.Children);
                switch (n.Name)
                {
                    case "PlaythroughIteration": r.HasGameData = true; r.PlaythroughIteration = (uint)n.Value; break;
                    case "World": r.World = n.Value; break;
                    case "TimeOfDay": r.TimeOfDay = System.BitConverter.UInt32BitsToSingle((uint)n.Value); break;
                    case "KillCount": r.KillCount = (uint)n.Value; break;
                    case "ConflictCount": r.ConflictCount = (uint)n.Value; break;
                    case "IsPermaDeathSave": r.IsPermaDeathSave = n.Value != 0; break;
                    case "IsPlayerDeadInThisSave": r.IsPlayerDeadInThisSave = n.Value != 0; break;
                    case "AccomplishmentManagerData":
                        foreach (var e in p.Elements("AccomplishmentEntries"))
                            r.Accomplishments.Add(new AcvAccomplishment { ObjectId = e.U64("ObjectID"), Inactive = e.Bool("Inactive"), Completed = e.Bool("Completed"), CurrentCount = e.U32("CurrentCount") });
                        break;
                    case "ExplorationSaveData" when n.Kind == NodeKind.Object:
                        foreach (var e in p.Elements("Territories"))
                        {
                            int done = 0, total = 0;
                            var t = e.Get("Completions");
                            if (t != null) foreach (var c in t.Elements) { total++; if ((new Props(c.Children).Enum("ExplorationState")) == 7) done++; }
                            r.Territories.Add(new AcvTerritory { Territory = e.U64("Territory"), Allegiance = e.U64("Allegiance"), Discovered = e.Bool("Discovered"), ProgressState = e.U64("ProgressState"), CompletionCount = total, CompletedCount = done });
                        }
                        r.RhpCount = p.ElementCount("RHPs"); r.IntelCount = p.ElementCount("Intels");
                        foreach (var e in p.Elements("Locations"))
                            r.Locations.Add(new AcvLocation { Location = e.U64("Location"), State = e.Enum("State"), ActivityCount = e.ElementCount("Activities"), Trust = e.U32("Trust") });
                        break;
                    case "ProgressionSaveData": r.Progression = AcvProgression.From(n); break;
                    case "QuestSystemSaveData" when n.Kind == NodeKind.Object:
                        r.CurrentQuest = p.U64("CurrentQuest"); r.CurrentQuestFlow = p.U64("CurrentQuestFlow"); r.LastCompletedQuest = p.U64("LastCompletedQuest");
                        foreach (var f in p.Elements("QuestFlowSaveData"))
                            foreach (var o in f.Elements("QuestOperators"))
                            {
                                var q = o.Obj("QuestSaveData");
                                r.QuestOperators.Add(new AcvQuestOperator { QuestOperator = o.U64("QuestOperator"), Quest = q.U64("Quest"), Status = q.Enum("Status"), IsNew = q.Bool("IsNew"), StartTimeStamp = q.U32("StartTimeStamp"), CelebratedTimeStamp = q.U32("CelebratedTimeStamp") });
                            }
                        break;
                    case "CustomDifficultySettings":
                        foreach (var name in DifficultyNames) r.CustomDifficulty[name] = p.Enum(name);
                        break;
                    case "MeteorBoostSaveData": r.MeteorBoostActive = p.Bool("IsActive"); r.MeteorBoostApplied = p.Bool("IsApplied"); break;
                    case "MeteorBoostSaveData2": r.StatsBoostingSkillLevel = p.U32("StatsBoostingSkillLevel"); break;
                    case "SettlementManagerSaveData" when n.Kind == NodeKind.Object:
                        foreach (var e in p.Elements("AreasSaveData"))
                            r.SettlementAreas.Add(new AcvSettlementArea { Area = e.U64("Area"), StructureSlotCount = e.ElementCount("StructureSlotsSaveData"), CosmeticSlotCount = e.ElementCount("CosmeticSlotsSaveData") });
                        break;
                    case "CrewManagerSaveData" when n.Kind == NodeKind.Object:
                        foreach (var e in p.Elements("Units"))
                            r.CrewUnits.Add(new AcvCrewUnit { UnitData = e.U64("UnitData"), DefaultRole = e.U64("DefaultRole"), RiverRaidRole = e.U64("RiverRaidRole"), IsRecruited = e.Bool("IsRecruited"), IsNew = e.Bool("IsNew"), UniqueId = e.U32("UniqueID"), LoyaltyValue = e.U32("LoyaltyValue") });
                        break;
                    case "SkipPrologue": r.SkipPrologue = n.Value != 0; break;
                    case "SaveDataMergeDone": r.SaveDataMergeDone = n.Value != 0; break;
                    case "DLCPlaythroughSaveData": r.DlcPlaythroughStatus = p.Enum("DLCPlaythroughStatus"); break;
                }
            }
            return r;
        }
    }
}
