using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acm
{
    /// <summary>One DLC the save lists as a dependency (DLCDependencies, CumulativeDLCDependencies).</summary>
    public sealed class AcmDlcDependency
    {
        public uint PackageId { get; init; }
        public int NameLineId { get; init; }
        public string Name { get; init; } = "";
    }

    /// <summary>A localized text reference (OasisLineID in the localization and an optional literal text).</summary>
    public sealed class AcmUiString
    {
        public int OasisLineId { get; init; }
        public string TempString { get; init; } = "";

        public static AcmUiString From(Props p, string name) { var o = p.Obj(name); return new AcmUiString { OasisLineId = o.S32("OasisLineID"), TempString = o.Text("TempString") }; }
    }

    /// <summary>Header fields of a Mirage save (first container): file info, DLC list and the save metadata shown in the load menu.
    /// Game saves carry the metadata inline; the options and account saves hold only the first block.</summary>
    public sealed class AcmHeader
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
        public List<AcmDlcDependency> DlcDependencies { get; init; } = new();
        public string DebugContext { get; init; } = "";
        public uint DebugContextObject { get; init; }

        /// <summary>Enum SaveFileType (2 = ManualSave in ManualSave01); 0 when the save has no metadata.</summary>
        public uint FileType { get; init; }
        public AcmUiString Location { get; init; } = new();
        public AcmUiString TrackedQuest { get; init; } = new();
        public AcmUiString LastCompletedQuest { get; init; } = new();
        public uint TimePlayed { get; init; }
        public uint PlayerLevel { get; init; }
        public uint PlayerPower { get; init; }
        public bool CanChangePortal { get; init; }
        /// <summary>Low 32 bits of the DifficultyMode enum (2 = Hard in ManualSave01).</summary>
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
        public List<AcmDlcDependency> CumulativeDlcDependencies { get; init; } = new();

        private static List<AcmDlcDependency> Dlc(Props p, string name)
        {
            var l = new List<AcmDlcDependency>();
            foreach (var e in p.Elements(name))
                l.Add(new AcmDlcDependency { PackageId = e.U32("DLCPackageID"), NameLineId = e.Obj("DLCName").S32("OasisLineID"), Name = e.Text("DLCNameValue") });
            return l;
        }

        public static AcmHeader From(List<Node> nodes)
        {
            var p = new Props(nodes);
            var times = new List<uint>();
            foreach (var e in p.Obj("AppPlayTimeSaveData").Elements("AppPlayTimes")) times.Add(e.U32("PlayTime"));
            return new AcmHeader
            {
                FileModifiedTime = p.U32("FileModifiedTime"), Platform = p.U64("Platform"), Version = p.U32("Version"), VersionString = p.U64("VersionString"),
                CodeChangelist = p.U32("CodeChangelist"), DataChangelist = p.U32("DataChangelist"), SoundChangelist = p.U32("SoundChangelist"), IsOptions = p.Bool("IsOptions"),
                DlcDependencies = Dlc(p, "DLCDependencies"), DebugContext = p.Text("DebugContext"), DebugContextObject = p.U32("DebugContextObject"),
                FileType = p.Enum("FileType"), Location = AcmUiString.From(p, "Location"), TrackedQuest = AcmUiString.From(p, "TrackedQuest"), LastCompletedQuest = AcmUiString.From(p, "LastCompletedQuest"),
                TimePlayed = p.U32("TimePlayed"), PlayerLevel = p.U32("PlayerLevel"), PlayerPower = p.U32("PlayerPower"), CanChangePortal = p.Bool("CanChangePortal"),
                DifficultyMode = p.Enum("DifficultyMode"), SelectedCharacter = p.Obj("SelectedCharacter").U64("Character"), SelectedCharacterVariation = p.Obj("SelectedCharacter").U32("Variation"),
                World = p.U64("World"), PlaythroughId = p.U32("PlaythroughID"), GlobalTimePlayed = p.U32("GlobalTimePlayed"), OriginPlaythroughId = p.U32("OriginPlaythroughID"),
                PlaythroughIteration = p.U32("PlaythroughIteration"), IsEligibleForNewGamePlus = p.Bool("IsEligibleForNewGamePlus"), IsPlaygoCompleted = p.Bool("IsPlaygoCompleted"),
                IsPermaDeathSave = p.Bool("IsPermaDeathSave"), IsPlayerDeadInThisSave = p.Bool("IsPlayerDeadInThisSave"), AppPlayTimes = times,
                CumulativeDlcDependencies = Dlc(p, "CumulativeDLCDependencies"),
            };
        }
    }
}
