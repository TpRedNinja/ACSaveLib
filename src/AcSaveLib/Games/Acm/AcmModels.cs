using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acm
{
    public sealed class AcmAccomplishment
    {
        public ulong ObjectId { get; init; }
        public bool Inactive { get; init; }
        public bool Completed { get; init; }
        public uint CurrentCount { get; init; }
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
    }

    public sealed class AcmLocation
    {
        public ulong Location { get; init; }
        /// <summary>Low 32 bits of the LocationSaveData State enum.</summary>
        public uint State { get; init; }
        public int ActivityCount { get; init; }
        public uint Trust { get; init; }
    }

    /// <summary>One entry of QuestFlowSaveData.QuestOperators.</summary>
    public sealed class AcmQuestOperator
    {
        public ulong QuestOperator { get; init; }
        public ulong Quest { get; init; }
        /// <summary>Low 32 bits of the QuestStatus enum (4 = Completed).</summary>
        public uint Status { get; init; }
        public bool IsNew { get; init; }
        public uint StartTimeStamp { get; init; }
        public uint CelebratedTimeStamp { get; init; }
    }

    /// <summary>The ReplayMissionSaveData block of the account save: replayable missions and their challenges.</summary>
    public sealed class AcmReplayMission
    {
        public ulong QuestId { get; init; }
        public bool IsCompleted { get; init; }
        public bool IsNew { get; init; }
        public uint TryCount { get; init; }
    }

    public sealed class AcmReplayChallenge
    {
        public ulong MissionId { get; init; }
        public ulong ChallengeId { get; init; }
        public bool IsCompleted { get; init; }
    }

    /// <summary>Typed view of the named top-level fields of a Mirage game save. Fields that are not typed stay in <see cref="AcmSaveFile.Root"/>.</summary>
    public sealed class AcmGameData
    {
        public bool HasGameData { get; private set; }
        public uint PlaythroughIteration { get; private set; }
        public ulong World { get; private set; }
        public float TimeOfDay { get; private set; }
        public uint KillCount { get; private set; }
        public uint ConflictCount { get; private set; }
        public bool IsPermaDeathSave { get; private set; }
        public bool IsPlayerDeadInThisSave { get; private set; }
        public List<AcmAccomplishment> Accomplishments { get; private set; } = new();
        public List<AcmTerritory> Territories { get; private set; } = new();
        public int RhpCount { get; private set; }
        public List<AcmLocation> Locations { get; private set; } = new();
        public int IntelCount { get; private set; }
        public AcmProgression Progression { get; private set; } = new();
        public List<AcmQuestOperator> QuestOperators { get; private set; } = new();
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
        public List<AcmReplayMission> ReplayMissions { get; private set; } = new();
        public List<AcmReplayChallenge> ReplayChallenges { get; private set; } = new();

        private static readonly string[] DifficultyNames =
        {
            "BrushWithDeathTimingSetting", "BrushWithDeathDurationSetting", "DetectionEscape", "DetectionWhileAiming", "NPCDamageModifierSetting", "PlayerDamageModifierSetting",
            "HealRationRatioSetting", "AdrenalineRationRatioSetting", "ParryTimingWindowSetting", "PerfectDodgeTimingSetting", "PerfectDodgeDurationSetting",
        };

        public static AcmGameData From(List<Node> root)
        {
            var r = new AcmGameData();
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
                            r.Accomplishments.Add(new AcmAccomplishment { ObjectId = e.U64("ObjectID"), Inactive = e.Bool("Inactive"), Completed = e.Bool("Completed"), CurrentCount = e.U32("CurrentCount") });
                        break;
                    case "ExplorationSaveData" when n.Kind == NodeKind.Object:
                        foreach (var e in p.Elements("Territories"))
                        {
                            int done = 0, total = 0;
                            var t = e.Get("Completions");
                            if (t != null) foreach (var c in t.Elements) { total++; if ((new Props(c.Children).Enum("ExplorationState")) == 7) done++; }
                            r.Territories.Add(new AcmTerritory { Territory = e.U64("Territory"), Allegiance = e.U64("Allegiance"), Discovered = e.Bool("Discovered"), ProgressState = e.U64("ProgressState"), CompletionCount = total, CompletedCount = done });
                        }
                        r.RhpCount = p.ElementCount("RHPs"); r.IntelCount = p.ElementCount("Intels");
                        foreach (var e in p.Elements("Locations"))
                            r.Locations.Add(new AcmLocation { Location = e.U64("Location"), State = e.Enum("State"), ActivityCount = e.ElementCount("Activities"), Trust = e.U32("Trust") });
                        break;
                    case "ProgressionSaveData": r.Progression = AcmProgression.From(n); break;
                    case "QuestSystemSaveData" when n.Kind == NodeKind.Object:
                        r.CurrentQuest = p.U64("CurrentQuest"); r.CurrentQuestFlow = p.U64("CurrentQuestFlow"); r.LastCompletedQuest = p.U64("LastCompletedQuest");
                        foreach (var f in p.Elements("QuestFlowSaveData"))
                            foreach (var o in f.Elements("QuestOperators"))
                            {
                                var q = o.Obj("QuestSaveData");
                                r.QuestOperators.Add(new AcmQuestOperator { QuestOperator = o.U64("QuestOperator"), Quest = q.U64("Quest"), Status = q.Enum("Status"), IsNew = q.Bool("IsNew"), StartTimeStamp = q.U32("StartTimeStamp"), CelebratedTimeStamp = q.U32("CelebratedTimeStamp") });
                            }
                        break;
                    case "CustomDifficultySettings":
                        foreach (var name in DifficultyNames) r.CustomDifficulty[name] = p.Enum(name);
                        break;
                    case "MeteorBoostSaveData": r.MeteorBoostActive = p.Bool("IsActive"); r.MeteorBoostApplied = p.Bool("IsApplied"); break;
                    case "MeteorBoostSaveData2": r.StatsBoostingSkillLevel = p.U32("StatsBoostingSkillLevel"); break;
                    case "SkipPrologue": r.SkipPrologue = n.Value != 0; break;
                    case "SaveDataMergeDone": r.SaveDataMergeDone = n.Value != 0; break;
                    case "DLCPlaythroughSaveData": r.DlcPlaythroughStatus = p.Enum("DLCPlaythroughStatus"); break;
                }
            }
            // Account save: /06c03216 holds the replay data (keys 06c03216, 21ca0792, 87de9be5, 987a4f2f are not named yet).
            foreach (var n in root)
            {
                if (n.Key != 0x06c03216) continue;
                var rm = new Props(n.Children).GetByKey(0xe2ed3bfb);
                if (rm == null) continue;
                var rp = new Props(rm.Children);
                foreach (var g in rp.GetByKey(0x4ee7a6a5)?.Children ?? new List<Node>())
                    if (g.Key == 0x21ca0792)
                        foreach (var e in g.Elements)
                        {
                            var q = new Props(e.Children);
                            r.ReplayMissions.Add(new AcmReplayMission { QuestId = q.U64("QuestID"), IsCompleted = q.Bool("IsCompleted"), IsNew = q.Bool("IsNew"), TryCount = q.U32("TryCount") });
                        }
                foreach (var g in rp.GetByKey(0x87de9be5)?.Children ?? new List<Node>())
                    if (g.Key == 0x987a4f2f)
                        foreach (var e in g.Elements)
                        {
                            var q = new Props(e.Children);
                            r.ReplayChallenges.Add(new AcmReplayChallenge { MissionId = q.U64("MissionID"), ChallengeId = q.U64("ChallengeID"), IsCompleted = q.Bool("IsCompleted") });
                        }
            }
            return r;
        }
    }
}
