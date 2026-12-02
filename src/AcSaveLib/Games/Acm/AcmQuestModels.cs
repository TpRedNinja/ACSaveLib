using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acm
{
    /// <summary>One entry of QuestFlowSaveData.QuestOperators (one quest of the quest system: main quests, side quests and activities).</summary>
    public sealed class AcmQuestOperator
    {
        public ulong QuestOperator { get; init; }
        public ulong Quest { get; init; }
        /// <summary>Low 32 bits of the QuestStatus enum (4 = Completed).</summary>
        public uint Status { get; init; }
        public bool IsNew { get; init; }
        public uint StartTimeStamp { get; init; }
        public uint CelebratedTimeStamp { get; init; }
        /// <summary>Number of QuestCheckpointContainer.CompletedCheckpoints entries.</summary>
        public int CompletedCheckpointCount { get; init; }
        /// <summary>Number of QuestCheckpointContainer.InProgressCheckpoints entries.</summary>
        public int InProgressCheckpointCount { get; init; }

        public bool IsCompleted => Status == 4;
    }

    /// <summary>QuestSystemSaveData: the current quest and every quest operator of every quest flow.</summary>
    public sealed class AcmQuestSystem
    {
        public ulong CurrentQuest { get; private set; }
        public ulong CurrentQuestFlow { get; private set; }
        public ulong LastCompletedQuest { get; private set; }
        public List<AcmQuestOperator> QuestOperators { get; private set; } = new();

        public static AcmQuestSystem From(Props p)
        {
            var r = new AcmQuestSystem { CurrentQuest = p.U64("CurrentQuest"), CurrentQuestFlow = p.U64("CurrentQuestFlow"), LastCompletedQuest = p.U64("LastCompletedQuest") };
            foreach (var f in p.Elements("QuestFlowSaveData"))
                foreach (var o in f.Elements("QuestOperators"))
                {
                    var q = o.Obj("QuestSaveData");
                    var cp = q.Obj("QuestCheckpointContainer");
                    r.QuestOperators.Add(new AcmQuestOperator
                    {
                        QuestOperator = o.U64("QuestOperator"), Quest = q.U64("Quest"), Status = q.Enum("Status"), IsNew = q.Bool("IsNew"),
                        StartTimeStamp = q.U32("StartTimeStamp"), CelebratedTimeStamp = q.U32("CelebratedTimeStamp"),
                        CompletedCheckpointCount = cp.ElementCount("CompletedCheckpoints"), InProgressCheckpointCount = cp.ElementCount("InProgressCheckpoints"),
                    });
                }
            return r;
        }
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
}
