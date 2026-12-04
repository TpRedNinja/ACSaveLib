using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acbfr
{
    /// <summary>One AccomplishmentEntrySavegame (an achievement or accomplishment object with its progress).</summary>
    public sealed class AcbfrAccomplishment
    {
        public ulong ObjectId { get; init; }
        public bool Inactive { get; init; }
        public bool Completed { get; init; }
        public uint CurrentCount { get; init; }
        public int MonitorEntryCount { get; init; }

        internal static List<AcbfrAccomplishment> ReadAll(Props accomplishmentManager)
        {
            var list = new List<AcbfrAccomplishment>();
            foreach (var e in accomplishmentManager.Elements("AccomplishmentEntries"))
                list.Add(new AcbfrAccomplishment
                {
                    ObjectId = e.U64("ObjectID"), Inactive = e.Bool("Inactive"), Completed = e.Bool("Completed"),
                    CurrentCount = e.U32("CurrentCount"), MonitorEntryCount = e.ElementCount("MonitorEntries"),
                });
            return list;
        }
    }

    /// <summary>
    /// Contents of a Black Flag Resynced options save (<c>ACBlack Flag Resynced[Options].save</c>): boot flow, Ubisoft Connect and store profile values,
    /// accomplishment entries, DLC locking and the custom controls string. The 380 option values (<c>OptionsSaveData.PropertyValues</c>,
    /// <c>PropertyID</c> hash and a value object) are counted but not typed, because their ids have no names.
    /// </summary>
    public sealed class AcbfrOptionsData
    {
        public uint LastSeenVideoVersion { get; private set; }
        public bool FirstTimeUserExperienceDone { get; private set; }
        public bool NarrativePrologueDone { get; private set; }
        public bool UbisoftConnectWelcomeDone { get; private set; }
        public bool UbisoftConnectWelcomeBackDone { get; private set; }
        public ulong UbisoftConnectActions { get; private set; }
        public ulong UbisoftConnectUlcRewards { get; private set; }
        public uint LastNewsSeen { get; private set; }
        public ulong OnlineUnlocks { get; private set; }
        /// <summary>StoreSaveData counts: addons, packs, characters, weapons, companions, property, timer savers, owned.</summary>
        public uint AddonsCount { get; private set; }
        public uint PacksCount { get; private set; }
        public uint CharacterCount { get; private set; }
        public uint WeaponsCount { get; private set; }
        public uint CompanionsCount { get; private set; }
        public uint PropertyCount { get; private set; }
        public uint TimerSaverCount { get; private set; }
        public uint OwnedCount { get; private set; }
        public uint SynchedHelixCredits { get; private set; }
        public bool PendingOnboarding { get; private set; }
        /// <summary>Number of OptionsSaveData.PropertyValues entries (ContextualPropertyValue).</summary>
        public int OptionValueCount { get; private set; }
        /// <summary>Option id (PropertyID hash) of each OptionsSaveData.PropertyValues entry.</summary>
        public List<uint> OptionIds { get; private set; } = new();
        /// <summary>CustomizeControlsSaveGameData.CustomizeControlData, an XML string of control options.</summary>
        public string CustomizeControlData { get; private set; } = "";
        /// <summary>DLCLockingSaveData.UnlockedIDs and LockedIDs as the reader decodes the packed list (bytes); ACViewer shows two U32 entries 12544 and 19712 for the same bytes, so the id width is not verified.</summary>
        public List<uint> UnlockedDlcIds { get; private set; } = new();
        public List<uint> LockedDlcIds { get; private set; } = new();
        public List<AcbfrAccomplishment> Accomplishments { get; private set; } = new();

        public static AcbfrOptionsData From(List<Node> root)
        {
            var r = new AcbfrOptionsData();
            var p = new Props(root);
            r.LastSeenVideoVersion = p.U32("LastSeenVideoVersion");
            r.FirstTimeUserExperienceDone = p.Bool("FirstTimeUserExperienceDone");
            r.NarrativePrologueDone = p.Bool("NarrativePrologueDone");
            r.UbisoftConnectWelcomeDone = p.Bool("UbisoftConnectWelcomeDone");
            r.UbisoftConnectWelcomeBackDone = p.Bool("UbisoftConnectWelcomeBackDone");
            r.UbisoftConnectActions = p.U64("UbisoftConnectActions");
            r.UbisoftConnectUlcRewards = p.U64("UbisoftConnectULCRewards");
            r.LastNewsSeen = p.U32("LastNewsSeen");
            r.OnlineUnlocks = p.U64("OnlineUnlocks");
            var store = p.Obj("StoreSaveData");
            r.AddonsCount = store.U32("AddonsCount"); r.PacksCount = store.U32("PacksCount"); r.CharacterCount = store.U32("CharacterCount");
            r.WeaponsCount = store.U32("WeaponsCount"); r.CompanionsCount = store.U32("CompanionsCount"); r.PropertyCount = store.U32("PropertyCount");
            r.TimerSaverCount = store.U32("TimerSaverCount"); r.OwnedCount = store.U32("OwnedCount");
            var second = p.Obj("SecondaryStoreProfileSaveData");
            r.SynchedHelixCredits = second.U32("SynchedHelixCredits"); r.PendingOnboarding = second.Bool("PendingOnboarding");
            var options = p.Obj("OptionsSaveData");
            r.OptionValueCount = options.ElementCount("PropertyValues");
            foreach (var e in options.Elements("PropertyValues")) r.OptionIds.Add(e.U32("PropertyID"));
            r.CustomizeControlData = p.Obj("CustomizeControlsSaveGameData").AnsiString("CustomizeControlData");
            var dlc = p.Obj("DLCLockingSaveData");
            r.UnlockedDlcIds = dlc.PackedU32("UnlockedIDs"); r.LockedDlcIds = dlc.PackedU32("LockedIDs");
            r.Accomplishments = AcbfrAccomplishment.ReadAll(p.Obj("AccomplishmentManagerData"));
            return r;
        }
    }
}
