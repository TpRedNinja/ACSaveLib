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
        /// <summary>The viewer shows MetaData as an ObjectPtr&lt;SaveGameMetaData&gt; (NotValid in the options save); the stored value is 3 in the options save and 0 in game saves.</summary>
        public uint MetaData { get; init; }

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
                DlcDependencies = dlc, DebugContext = p.Text("DebugContext"), DebugContextObject = p.U32("DebugContextObject"), MetaData = p.U32("MetaData"),
            };
        }
    }
}
