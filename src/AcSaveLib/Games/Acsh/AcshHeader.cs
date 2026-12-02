using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acsh
{
    /// <summary>One build the playthrough was saved with (Playthrough.BuildHistory).</summary>
    public sealed class AcshBuildEntry
    {
        public uint Code { get; init; }
        public uint Data { get; init; }
        public uint Version { get; init; }
        public ulong VersionString { get; init; }
        public uint SaveCount { get; init; }
    }

    /// <summary>One DLC the save lists as a dependency (DLCDependencies).</summary>
    public sealed class AcshDlcDependency
    {
        public uint PackageId { get; init; }
        /// <summary>Literal name, for example "Claws of Awaji - Assassin's Creed Shadows"; empty when the save stores none.</summary>
        public string Name { get; init; } = "";
    }

    /// <summary>
    /// Header fields of a Shadows save (the first container): file info, build, playthrough, DLC list and the metadata shown in the load menu.
    /// Game saves carry the metadata inline; the options save holds only the first block.
    /// </summary>
    public sealed class AcshHeader
    {
        /// <summary>Unix time in seconds (UTC).</summary>
        public uint FileModifiedTime { get; init; }
        public ulong Platform { get; init; }
        public uint CodeChangelist { get; init; }
        public uint DataChangelist { get; init; }
        public uint BuildVersion { get; init; }
        public ulong BuildVersionString { get; init; }
        public bool IsOptions { get; init; }
        public ulong World { get; init; }
        public bool CanChangePortal { get; init; }
        public bool IsFullInstallationRequired { get; init; }
        public bool IsEligibleForNewGamePlus { get; init; }
        public uint TimePlayed { get; init; }
        public uint GlobalTimePlayed { get; init; }
        public uint CurrentIteration { get; init; }
        public uint TotalSaveCount { get; init; }
        public List<AcshBuildEntry> BuildHistory { get; init; } = new();
        public List<AcshDlcDependency> DlcDependencies { get; init; } = new();
        public uint CurrentChapter { get; init; }
        public uint PlayerLevel { get; init; }
        public uint PlayerPower { get; init; }
        /// <summary>Raw DifficultyMode enum value (low 32 bits the index, high 32 bits the CRC32 of the value name).</summary>
        public ulong DifficultyMode { get; init; }
        public uint KnowledgeLevel { get; init; }
        /// <summary>Location text shown in the load menu, for example "IZUMI SETTSU".</summary>
        public string LocationValue { get; init; } = "";
        /// <summary>Tracked quest text shown in the load menu, for example "Belly of the Beast".</summary>
        public string TrackedQuestValue { get; init; } = "";
        /// <summary>PlayTime of the first AppPlayTimes entry.</summary>
        public uint AppPlayTime { get; init; }

        public bool HasMetadata => PlayerLevel != 0 || LocationValue.Length > 0;

        public static AcshHeader From(List<Node> root)
        {
            var p = new Props(root);
            var bv = p.Obj("BuildVersion");
            var pt = p.Obj("Playthrough");
            var r = new AcshHeader
            {
                FileModifiedTime = p.U32("FileModifiedTime"), Platform = p.U64("Platform"),
                CodeChangelist = bv.U32("Code"), DataChangelist = bv.U32("Data"), BuildVersion = bv.U32("Version"), BuildVersionString = bv.U64("VersionString"),
                IsOptions = p.Bool("IsOptions"), World = p.U64("World"), CanChangePortal = p.Bool("CanChangePortal"),
                IsFullInstallationRequired = p.Bool("IsFullInstallationRequired"), IsEligibleForNewGamePlus = p.Bool("IsEligibleForNewGamePlus"),
                TimePlayed = p.U32("TimePlayed"), GlobalTimePlayed = p.U32("GlobalTimePlayed"),
                CurrentIteration = pt.U32("CurrentIteration"), TotalSaveCount = pt.U32("TotalSaveCount"),
                CurrentChapter = p.U32("CurrentChapter"), PlayerLevel = p.U32("PlayerLevel"), PlayerPower = p.U32("PlayerPower"),
                DifficultyMode = p.U64("DifficultyMode"), KnowledgeLevel = p.U32("KnowledgeLevel"),
                LocationValue = p.Text("LocationValue"), TrackedQuestValue = p.Text("TrackedQuestValue"),
            };
            foreach (var b in pt.Elements("BuildHistory"))
            {
                var v = b.Obj("Version");
                r.BuildHistory.Add(new AcshBuildEntry { Code = v.U32("Code"), Data = v.U32("Data"), Version = v.U32("Version"), VersionString = v.U64("VersionString"), SaveCount = b.U32("SaveCount") });
            }
            foreach (var d in p.Elements("DLCDependencies"))
                r.DlcDependencies.Add(new AcshDlcDependency { PackageId = d.U32("DLCPackageID"), Name = d.Text("DLCNameValue") });
            foreach (var a in p.Obj("AppPlayTime").Elements("AppPlayTimes")) { return Set(r, a.U32("PlayTime")); }
            return r;
        }

        private static AcshHeader Set(AcshHeader r, uint appPlayTime) => new()
        {
            FileModifiedTime = r.FileModifiedTime, Platform = r.Platform, CodeChangelist = r.CodeChangelist, DataChangelist = r.DataChangelist,
            BuildVersion = r.BuildVersion, BuildVersionString = r.BuildVersionString, IsOptions = r.IsOptions, World = r.World, CanChangePortal = r.CanChangePortal,
            IsFullInstallationRequired = r.IsFullInstallationRequired, IsEligibleForNewGamePlus = r.IsEligibleForNewGamePlus, TimePlayed = r.TimePlayed,
            GlobalTimePlayed = r.GlobalTimePlayed, CurrentIteration = r.CurrentIteration, TotalSaveCount = r.TotalSaveCount, BuildHistory = r.BuildHistory,
            DlcDependencies = r.DlcDependencies, CurrentChapter = r.CurrentChapter, PlayerLevel = r.PlayerLevel, PlayerPower = r.PlayerPower,
            DifficultyMode = r.DifficultyMode, KnowledgeLevel = r.KnowledgeLevel, LocationValue = r.LocationValue, TrackedQuestValue = r.TrackedQuestValue, AppPlayTime = appPlayTime,
        };
    }
}
