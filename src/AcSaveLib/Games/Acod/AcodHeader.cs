using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acod
{
    /// <summary>One DLC the save lists as a dependency (SaveGameDLCDependency).</summary>
    public sealed class AcodDlcDependency
    {
        public uint PackageId { get; init; }
        /// <summary>Id of the DLC title in the localization (the viewer shows it as OasisLineID).</summary>
        public int NameLineId { get; init; }
        /// <summary>English name as stored in the save (DLCNameValue), for example "Legacy of the First Blade: Episode 1".</summary>
        public string Name { get; init; } = "";
    }

    /// <summary>A localized text reference (UIString in ACViewer): the line id in the localization and an optional literal text.</summary>
    public sealed class AcodUiString
    {
        public int OasisLineId { get; init; }
        public string TempString { get; init; } = "";
    }

    /// <summary>The MetaData object stored inline in the header of a game save (AssassinSaveGameMetaData in ACViewer); the options save has a plain value instead.</summary>
    public sealed class AcodSaveMetaData
    {
        /// <summary>Enum value (the viewer shows 0xAA407948 with value 0).</summary>
        public uint Type { get; init; }
        public AcodUiString RichPresence { get; init; } = new();
        public AcodUiString RichPresenceParam { get; init; } = new();
        public AcodUiString Location { get; init; } = new();
        public AcodUiString TrackedQuest { get; init; } = new();
        public uint TimePlayed { get; init; }
        public uint PlayerLevel { get; init; }
        public bool CanChangePortal { get; init; }
        public bool HasAcquiredPlayerBoat { get; init; }
        /// <summary>Enum value of DifficultyMode (the viewer shows 0xEDB19556 with value 0).</summary>
        public uint DifficultyMode { get; init; }
        /// <summary>Object id of the selected progression character (the viewer shows Handle&lt;ProgressionCharacter&gt;).</summary>
        public ulong SelectedCharacter { get; init; }
        public ulong World { get; init; }
        public uint PlaythroughId { get; init; }
        public uint GlobalTimePlayed { get; init; }

        private static AcodUiString Ui(Props p, string name) { var o = p.Obj(name); return new AcodUiString { OasisLineId = o.S32("OasisLineID"), TempString = o.Text("TempString") }; }

        public static AcodSaveMetaData From(Props p) => new()
        {
            Type = p.Enum("Type"), RichPresence = Ui(p, "RichPresence"), RichPresenceParam = Ui(p, "RichPresenceParam"), Location = Ui(p, "Location"), TrackedQuest = Ui(p, "TrackedQuest"),
            TimePlayed = p.U32("TimePlayed"), PlayerLevel = p.U32("PlayerLevel"), CanChangePortal = p.Bool("CanChangePortal"), HasAcquiredPlayerBoat = p.Bool("HasAcquiredPlayerBoat"),
            DifficultyMode = p.Enum("DifficultyMode"), SelectedCharacter = p.U64("SelectedCharacter"), World = p.U64("World"), PlaythroughId = p.U32("PlaythroughID"), GlobalTimePlayed = p.U32("GlobalTimePlayed"),
        };
    }

    /// <summary>Header container of an Odyssey save (SaveGameFile in ACViewer; the three keys without a name in the first reading are GameVersion, DLCDependencies and DebugContext).</summary>
    public sealed class AcodHeader
    {
        /// <summary>Unix time in seconds (UTC); matches the time in the save title.</summary>
        public uint FileModifiedTime { get; init; }
        /// <summary>34 in the game saves read and 0 in the options save.</summary>
        public uint GameVersion { get; init; }
        public uint CodeChangelist { get; init; }
        public uint DataChangelist { get; init; }
        public uint SoundChangelist { get; init; }
        public bool IsOptions { get; init; }
        public List<AcodDlcDependency> DlcDependencies { get; init; } = new();
        public string DebugContext { get; init; } = "";
        public uint DebugContextObject { get; init; }
        /// <summary>Inline AssassinSaveGameMetaData in game saves; null in the options save (a plain value there).</summary>
        public AcodSaveMetaData? MetaData { get; init; }

        public static AcodHeader From(List<Node> nodes)
        {
            var p = new Props(nodes);
            var dlc = new List<AcodDlcDependency>();
            foreach (var e in p.Elements("DLCDependencies"))
                dlc.Add(new AcodDlcDependency { PackageId = e.U32("DLCPackageID"), NameLineId = e.Obj("DLCName").S32("OasisLineID"), Name = e.Text("DLCNameValue") });
            return new AcodHeader
            {
                FileModifiedTime = p.U32("FileModifiedTime"), GameVersion = p.U32("GameVersion"), CodeChangelist = p.U32("CodeChangelist"),
                DataChangelist = p.U32("DataChangelist"), SoundChangelist = p.U32("SoundChangelist"), IsOptions = p.Bool("IsOptions"),
                DlcDependencies = dlc, DebugContext = p.Text("DebugContext"), DebugContextObject = p.U32("DebugContextObject"),
                MetaData = p.Get("MetaData") is { Kind: NodeKind.Object } m ? AcodSaveMetaData.From(new Props(m.Children)) : null,
            };
        }
    }
}
