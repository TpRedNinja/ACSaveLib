using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acv
{
    /// <summary>One DLC the save lists as a dependency (DLCDependencies, CumulativeDLCDependencies).</summary>
    public sealed class AcvDlcDependency
    {
        public uint PackageId { get; init; }
        public int NameLineId { get; init; }
        public string Name { get; init; } = "";
    }

    /// <summary>A localized text reference (OasisLineID in the localization and an optional literal text).</summary>
    public sealed class AcvUiString
    {
        public int OasisLineId { get; init; }
        public string TempString { get; init; } = "";

        public static AcvUiString From(Props p, string name) { var o = p.Obj(name); return new AcvUiString { OasisLineId = o.S32("OasisLineID"), TempString = o.Text("TempString") }; }
    }

    /// <summary>Header fields of a Valhalla save (first container): file info, DLC list and the save metadata shown in the load menu.
    /// Game saves carry the metadata inline; the options save holds only the first block.</summary>
    public sealed class AcvHeader
    {
        /// <summary>Unix time in seconds (UTC); 0 in the options save.</summary>
        public uint FileModifiedTime { get; init; }
        public ulong Platform { get; init; }
        public uint Version { get; init; }
        public ulong VersionString { get; init; }
        public uint CodeChangelist { get; init; }
        public uint DataChangelist { get; init; }
        public uint SoundChangelist { get; init; }
        public bool IsOptions { get; init; }
        public List<AcvDlcDependency> DlcDependencies { get; init; } = new();
        public string DebugContext { get; init; } = "";
        public uint DebugContextObject { get; init; }

        /// <summary>Enum SaveFileType (2 in ManualSave01 and EpisodeSave01); 0 when the save has no metadata.</summary>
        public uint FileType { get; init; }
        public AcvUiString Location { get; init; } = new();
        public AcvUiString TrackedQuest { get; init; } = new();
        public AcvUiString LastCompletedQuest { get; init; } = new();
        public uint TimePlayed { get; init; }
        public uint PlayerLevel { get; init; }
        public uint PlayerPower { get; init; }
        public bool CanChangePortal { get; init; }
        /// <summary>Plain-text location, tracked quest and last completed quest (for example "Essexe", "An Uncommon Proposition", "Stray Naps").</summary>
        public string LocationValue { get; init; } = "";
        public string TrackedQuestValue { get; init; } = "";
        public string LastCompletedQuestValue { get; init; } = "";
        /// <summary>Low 32 bits of the DifficultyMode enum (6 in the saves read).</summary>
        public uint DifficultyMode { get; init; }
        public ulong SelectedCharacter { get; init; }
        public uint SelectedCharacterVariation { get; init; }
        public ulong World { get; init; }
        public uint PlaythroughId { get; init; }
        public uint GlobalTimePlayed { get; init; }
        public uint OriginPlaythroughId { get; init; }
        public uint PlaythroughIteration { get; init; }
        public bool IsEligibleForNewGamePlus { get; init; }
        public bool IsPlaygoCompleted { get; init; }
        public bool IsPermaDeathSave { get; init; }
        public bool IsPlayerDeadInThisSave { get; init; }
        /// <summary>Playtime per application id (AppPlayTimeSaveData); the id is a raw 54 byte value.</summary>
        public List<uint> AppPlayTimes { get; init; } = new();
        public List<AcvDlcDependency> CumulativeDlcDependencies { get; init; } = new();

        private static List<AcvDlcDependency> Dlc(Props p, string name)
        {
            var l = new List<AcvDlcDependency>();
            foreach (var e in p.Elements(name))
                l.Add(new AcvDlcDependency { PackageId = e.U32("DLCPackageID"), NameLineId = e.Obj("DLCName").S32("OasisLineID"), Name = e.Text("DLCNameValue") });
            return l;
        }

        public static AcvHeader From(List<Node> nodes)
        {
            var p = new Props(nodes);
            var times = new List<uint>();
            foreach (var e in p.Obj("AppPlayTimeSaveData").Elements("AppPlayTimes")) times.Add(e.U32("PlayTime"));
            return new AcvHeader
            {
                FileModifiedTime = p.U32("FileModifiedTime"), Platform = p.U64("Platform"), Version = p.U32("Version"), VersionString = p.U64("VersionString"),
                CodeChangelist = p.U32("CodeChangelist"), DataChangelist = p.U32("DataChangelist"), SoundChangelist = p.U32("SoundChangelist"), IsOptions = p.Bool("IsOptions"),
                DlcDependencies = Dlc(p, "DLCDependencies"), DebugContext = p.Text("DebugContext"), DebugContextObject = p.U32("DebugContextObject"),
                FileType = p.Enum("FileType"), Location = AcvUiString.From(p, "Location"), TrackedQuest = AcvUiString.From(p, "TrackedQuest"), LastCompletedQuest = AcvUiString.From(p, "LastCompletedQuest"),
                TimePlayed = p.U32("TimePlayed"), PlayerLevel = p.U32("PlayerLevel"), PlayerPower = p.U32("PlayerPower"), CanChangePortal = p.Bool("CanChangePortal"), LocationValue = p.Text("LocationValue"), TrackedQuestValue = p.Text("TrackedQuestValue"), LastCompletedQuestValue = p.Text("LastCompletedQuestValue"),
                DifficultyMode = p.Enum("DifficultyMode"), SelectedCharacter = p.Obj("SelectedCharacter").U64("Character"), SelectedCharacterVariation = p.Obj("SelectedCharacter").U32("Variation"),
                World = p.U64("World"), PlaythroughId = p.U32("PlaythroughID"), GlobalTimePlayed = p.U32("GlobalTimePlayed"), OriginPlaythroughId = p.U32("OriginPlaythroughID"),
                PlaythroughIteration = p.U32("PlaythroughIteration"), IsEligibleForNewGamePlus = p.Bool("IsEligibleForNewGamePlus"), IsPlaygoCompleted = p.Bool("IsPlaygoCompleted"),
                IsPermaDeathSave = p.Bool("IsPermaDeathSave"), IsPlayerDeadInThisSave = p.Bool("IsPlayerDeadInThisSave"), AppPlayTimes = times,
                CumulativeDlcDependencies = Dlc(p, "CumulativeDLCDependencies"),
            };
        }
    }
}
