using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acsh
{
    /// <summary>GameStatsManagerSaveData: cumulated distances (units not verified) and time played.</summary>
    public sealed class AcshStatistics
    {
        public ulong PlayerCumulatedDistance { get; init; }
        public ulong PlayerSwamCumulatedDistance { get; init; }
        public ulong PlayerRodeCumulatedDistance { get; init; }
        public ulong PlayerRanCumulatedDistance { get; init; }
        public ulong PlayerSledCumulatedDistance { get; init; }
        public ulong PlayerSwamHorseCumulatedDistance { get; init; }
        public ulong PlayerUsedEagleCumulatedTime { get; init; }
        public ulong BreakablesRanThroughDuringSprintBash { get; init; }
        public ulong TimePlayed { get; init; }
        public int ShotTerritoryCount { get; init; }

        internal static AcshStatistics From(Props p) => new AcshStatistics
        {
            PlayerCumulatedDistance = p.U64("PlayerCumulatedDistance"), PlayerSwamCumulatedDistance = p.U64("PlayerSwamCumulatedDistance"),
            PlayerRodeCumulatedDistance = p.U64("PlayerRodeCumulatedDistance"), PlayerRanCumulatedDistance = p.U64("PlayerRanCumulatedDistance"),
            PlayerSledCumulatedDistance = p.U64("PlayerSledCumulatedDistance"), PlayerSwamHorseCumulatedDistance = p.U64("PlayerSwamHorseCumulatedDistance"),
            PlayerUsedEagleCumulatedTime = p.U64("PlayerUsedEagleCumulatedTime"), BreakablesRanThroughDuringSprintBash = p.U64("BreakablesRanThroughDuringSprintBash"),
            TimePlayed = p.U64("TimePlayed"), ShotTerritoryCount = p.Packed("ShotTerritories").Count,
        };
    }

    /// <summary>One NotorietySaveData entry (a notoriety object with its value and state timestamps).</summary>
    public sealed class AcshNotoriety
    {
        /// <summary>Handle of the Notoriety object.</summary>
        public ulong Notoriety { get; init; }
        public uint CurrentValue { get; init; }
        /// <summary>CurrentNotorietyState enum, low 32 bits (the high 32 bits are the CRC32 of the value name).</summary>
        public uint State { get; init; }
        public ulong StateHash { get; init; }
        public ulong TimeStampOnValueChange { get; init; }
        public ulong TimeStampOnUpStateChange { get; init; }
        public ulong TimeStampOnDownStateChange { get; init; }
    }

    /// <summary>One SmugglingSaveData entry: a stockpile entity (the smuggling type enum is stored as a data driven enum and is not typed).</summary>
    public sealed class AcshSmuggling
    {
        public ulong StockpileEntityId { get; init; }
        public int RewardDefinitionCount { get; init; }
    }

    /// <summary>One entry of WorldLogicCompletionSaveDataObject: a world with the objects completed in it.</summary>
    public sealed class AcshWorldLogicCompletion
    {
        public ulong World { get; init; }
        public List<AcshCompletedObject> CompletedObjects { get; init; } = new();
    }

    public sealed class AcshCompletedObject
    {
        public ulong ObjectId { get; init; }
        /// <summary>CompletedObjectProgressTime (units not verified).</summary>
        public ulong ProgressTime { get; init; }
    }

    /// <summary>
    /// Further game save blocks with named fields: accomplishments, statistics, notoriety, season, smuggling, world logic completion
    /// and the online store inventories. Everything else stays in the node tree.
    /// </summary>
    public sealed class AcshGameData
    {
        public List<AcshAccomplishment> Accomplishments { get; private set; } = new();
        public AcshStatistics Statistics { get; private set; } = new();
        public List<AcshNotoriety> Notoriety { get; private set; } = new();
        /// <summary>Handle of the current Season, SeasonProgression as a float and the ProgressionMode enum (low 32 bits, 0 = Play).</summary>
        public ulong Season { get; private set; }
        public float SeasonProgression { get; private set; }
        public uint SeasonProgressionMode { get; private set; }
        public List<AcshSmuggling> Smuggling { get; private set; } = new();
        public List<AcshWorldLogicCompletion> WorldLogicCompletions { get; private set; } = new();
        /// <summary>Number of items in PrimaryStoreInventorySaveData (ULC items) and SecondaryStoreInventorySaveData (SStore items).</summary>
        public int PrimaryStoreItemCount { get; private set; }
        public int SecondaryStoreItemCount { get; private set; }
        /// <summary>IconOwners, a packed list of object ids (discovered map icons).</summary>
        public List<ulong> IconOwners { get; private set; } = new();

        public static AcshGameData From(List<Node> root)
        {
            var r = new AcshGameData();
            var p = new Props(root);
            r.Accomplishments = AcshAccomplishment.ReadAll(p.Obj("AccomplishmentManagerData"));
            r.Statistics = AcshStatistics.From(p.Obj("GameStatsManagerSaveData"));
            foreach (var e in p.Obj("NotorietySystemSaveData").Elements("NotorietySaveData"))
                r.Notoriety.Add(new AcshNotoriety
                {
                    Notoriety = e.U64("Notoriety"), CurrentValue = e.U32("CurrentNotorietyValue"), State = e.Enum("CurrentNotorietyState"),
                    StateHash = e.U64("CurrentNotorietyState") >> 32, TimeStampOnValueChange = e.U64("TimeStampOnValueChange"),
                    TimeStampOnUpStateChange = e.U64("TimeStampOnUpStateChange"), TimeStampOnDownStateChange = e.U64("TimeStampOnDownStateChange"),
                });
            r.Season = p.U64("Season"); r.SeasonProgression = p.Float("SeasonProgression"); r.SeasonProgressionMode = p.Enum("ProgressionMode");
            foreach (var e in p.Obj("SmugglingSystemSaveData").Elements("SmugglingSaveData"))
                r.Smuggling.Add(new AcshSmuggling { StockpileEntityId = e.U64("StockpileEntityID"), RewardDefinitionCount = e.Packed("RewardDefinitions").Count });
            foreach (var n in root)
            {
                if (n.Name != "UniverseSaveData") continue;
                foreach (var w in new Props(n.Children).Elements("WorldSaveDataList"))
                {
                    if (w.Get("CompletedObjectSaveDataList") == null) continue;
                    var c = new AcshWorldLogicCompletion { World = w.U64("World") };
                    foreach (var o in w.Elements("CompletedObjectSaveDataList"))
                        c.CompletedObjects.Add(new AcshCompletedObject { ObjectId = o.U64("CompletedObjectID"), ProgressTime = o.U64("CompletedObjectProgressTime") });
                    r.WorldLogicCompletions.Add(c);
                }
            }
            foreach (var u in p.Obj("PrimaryStoreInventorySaveData").Elements("ULCsSaveData")) r.PrimaryStoreItemCount += u.ElementCount("ULCItemsSaveData");
            r.SecondaryStoreItemCount = p.Obj("SecondaryStoreInventorySaveData").ElementCount("SStoreItemsSaveData");
            r.IconOwners = p.Packed("IconOwners");
            return r;
        }
    }
}
