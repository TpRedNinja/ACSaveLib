using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acbfr
{
    internal static class AcbfrHelp
    {
        /// <summary>Elements of an array addressed by raw key (for properties without a known name).</summary>
        public static IEnumerable<Props> ElementsByKey(Props p, uint key)
        {
            var n = p.GetByKey(key);
            if (n == null) yield break;
            foreach (var e in n.Elements) yield return new Props(e.Children);
        }

        public static int CountByKey(Props p, uint key) => p.GetByKey(key)?.Elements.Count ?? 0;
        public static ulong U64ByKey(Props p, uint key) => p.GetByKey(key)?.Value ?? 0;
    }

    /// <summary>Quest status, low 32 bits of the QuestStatus enum (high 32 bits are the CRC32 of the value name).</summary>
    public static class AcbfrQuestStatus
    {
        public const uint InProgress = 1;
        public const uint Completed = 2;
    }

    /// <summary>One entry of QuestSystemSaveData.DatabaseSaveData.QuestStates: a quest with its status, objective states and resource states.</summary>
    public sealed class AcbfrQuestState
    {
        /// <summary>QuestState.Key.Key, the quest id.</summary>
        public ulong Quest { get; init; }
        /// <summary>Low 32 bits of the status enum (1 = InProgress, 2 = Completed).</summary>
        public uint Status { get; init; }
        /// <summary>AchievedOutcome, a handle to a QuestOutcome (0 when none).</summary>
        public ulong AchievedOutcome { get; init; }
        /// <summary>QuestPhase enum, low 32 bits (1 = Revealed).</summary>
        public uint Phase { get; init; }
        public int PartCount { get; init; }
        /// <summary>ObjectiveStates (QuestObjectiveState: Key, Status, AchievedOutcome, Parts).</summary>
        public List<AcbfrQuestSubState> SubStates { get; init; } = new();
        /// <summary>Number of ResourceStates entries (QuestResourceState).</summary>
        public int ResourceCount { get; init; }

        public bool IsCompleted => Status == AcbfrQuestStatus.Completed;
        public bool IsInProgress => Status == AcbfrQuestStatus.InProgress;
    }

    public sealed class AcbfrQuestSubState
    {
        public ulong Key { get; init; }
        public uint Status { get; init; }
        public ulong AchievedOutcome { get; init; }
        public bool IsCompleted => Status == AcbfrQuestStatus.Completed;
    }

    /// <summary>QuestSystemSaveData: every quest state of the save.</summary>
    public sealed class AcbfrQuestSystem
    {
        public List<AcbfrQuestState> Quests { get; private set; } = new();

        public int CompletedCount { get { int c = 0; foreach (var q in Quests) if (q.IsCompleted) c++; return c; } }

        public AcbfrQuestState? Find(ulong quest) => Quests.Find(q => q.Quest == quest);

        public static AcbfrQuestSystem From(Props root)
        {
            var r = new AcbfrQuestSystem();
            var db = root.Obj("QuestSystemSaveData").Obj("DatabaseSaveData");
            foreach (var q in db.Elements("QuestStates"))
            {
                var s = new AcbfrQuestState
                {
                    Quest = q.Obj("Key").U64("Key"), Status = q.Enum("Status"), AchievedOutcome = q.U64("AchievedOutcome"),
                    Phase = q.Enum("QuestPhase"), PartCount = q.ElementCount("Parts"),
                    ResourceCount = q.ElementCount("ResourceStates"),
                    SubStates = new List<AcbfrQuestSubState>(),
                };
                foreach (var sub in q.Elements("ObjectiveStates"))
                    s.SubStates.Add(new AcbfrQuestSubState { Key = sub.Obj("Key").U64("Key"), Status = sub.Enum("Status"), AchievedOutcome = sub.U64("AchievedOutcome") });
                r.Quests.Add(s);
            }
            return r;
        }
    }

    /// <summary>One entry of ExplorationSaveData.Locations.</summary>
    public sealed class AcbfrLocation
    {
        public ulong Location { get; init; }
        /// <summary>Low 32 bits of the location state enum (2 = Known, 4 = Discovered, 7 = Completed).</summary>
        public uint State { get; init; }
        public uint Trust { get; init; }
        public bool IsCompleted => State == 7;
        public bool IsDiscovered => State >= 4;
    }

    public sealed class AcbfrDistrict
    {
        public ulong District { get; init; }
        public bool IsDiscovered { get; init; }
    }

    /// <summary>One entry of ExplorationSaveData.Territories.</summary>
    public sealed class AcbfrTerritory
    {
        public ulong Territory { get; init; }
        /// <summary>Low 32 bits of the allegiance enum (0 = Neutral).</summary>
        public uint Allegiance { get; init; }
        public bool Discovered { get; init; }
        /// <summary>Low 32 bits of the progress state enum (1 = Unknown).</summary>
        public uint ProgressState { get; init; }
        public List<AcbfrDistrict> Districts { get; init; } = new();
    }

    public sealed class AcbfrExploration
    {
        public List<AcbfrTerritory> Territories { get; private set; } = new();
        public List<AcbfrLocation> Locations { get; private set; } = new();

        public int CompletedLocations { get { int c = 0; foreach (var l in Locations) if (l.IsCompleted) c++; return c; } }

        public static AcbfrExploration From(Props root)
        {
            var r = new AcbfrExploration();
            var e = root.Obj("ExplorationSaveData");
            foreach (var t in e.Elements("Territories"))
            {
                var ter = new AcbfrTerritory { Territory = t.U64("Territory"), Allegiance = t.Enum("Allegiance"), Discovered = t.Bool("Discovered"), ProgressState = t.Enum("ProgressState") };
                foreach (var d in t.Elements("Districts")) ter.Districts.Add(new AcbfrDistrict { District = d.U64("District"), IsDiscovered = d.Bool("IsDiscovered") });
                r.Territories.Add(ter);
            }
            foreach (var l in e.Elements("Locations"))
                r.Locations.Add(new AcbfrLocation { Location = l.U64("Location"), State = l.Enum("State"), Trust = l.U32("Trust") });
            return r;
        }
    }

    /// <summary>One inventory item (Item.ItemSettings with the quantity).</summary>
    public sealed class AcbfrInventoryItem
    {
        public ulong ItemSettings { get; init; }
        public uint ItemId { get; init; }
        public uint Level { get; init; }
        public uint Quantity { get; init; }
        public ulong Timestamp { get; init; }
        public bool IsNew { get; init; }
    }

    /// <summary>One loadout slot.</summary>
    public sealed class AcbfrLoadoutEntry
    {
        public uint ItemId { get; init; }
        public ulong Slot { get; init; }
    }

    /// <summary>One entry of ProgressionSaveData.CharacterData.</summary>
    public sealed class AcbfrProgressionCharacter
    {
        public ulong Character { get; init; }
        /// <summary>ChildrenData entry type 4f46a9b0 AcquiredSkills (packed ids).</summary>
        public List<ulong> AcquiredSkills { get; init; } = new();
        public uint AcquiredSkillPoints { get; init; }
        public uint AcquiredSpecialSkillPoints { get; init; }
        /// <summary>Items of InventoryProgressionSaveData.Data (the current inventory).</summary>
        public List<AcbfrInventoryItem> Items { get; init; } = new();
        /// <summary>Items of InventoryProgressionSaveData.Gained (an InventorySaveData of every item gained).</summary>
        public List<AcbfrInventoryItem> GainedItems { get; init; } = new();
        public List<AcbfrLoadoutEntry> Loadout { get; init; } = new();

        public bool HasItem(ulong itemSettings)
        {
            foreach (var i in Items) if (i.ItemSettings == itemSettings) return true;
            return HasGained(itemSettings);
        }

        /// <summary>True when the item is in the Gained list.</summary>
        public bool HasGained(ulong itemSettings)
        {
            foreach (var i in GainedItems) if (i.ItemSettings == itemSettings) return true;
            return false;
        }

        public bool HasSkill(ulong skill) => AcquiredSkills.Contains(skill);
    }

    public sealed class AcbfrProgression
    {
        public ulong CurrentCharacter { get; private set; }
        public uint ProgressionPower { get; private set; }
        public List<AcbfrProgressionCharacter> Characters { get; private set; } = new();

        public AcbfrProgressionCharacter? FindCharacter(ulong character) => Characters.Find(c => c.Character == character);

        private static List<AcbfrInventoryItem> Items(Props list)
        {
            var r = new List<AcbfrInventoryItem>();
            foreach (var d in list.Elements("Data"))
            {
                var it = d.Obj("Item"); var st = d.Obj("State");
                r.Add(new AcbfrInventoryItem { ItemSettings = it.U64("ItemSettings"), ItemId = it.U32("ItemID"), Level = it.U32("Level"), Quantity = d.U32("Quantity"), Timestamp = st.U64("Timestamp"), IsNew = st.Bool("New") });
            }
            return r;
        }

        public static AcbfrProgression From(Props root)
        {
            var p = root.Obj("ProgressionSaveData");
            var r = new AcbfrProgression { CurrentCharacter = p.Obj("GlobalData").Obj("CurrentCharacter").U64("Character"), ProgressionPower = p.Obj("GlobalData").U32("ProgressionPower") };
            foreach (var c in p.Elements("CharacterData"))
            {
                var ch = new AcbfrProgressionCharacter();
                var skills = new List<ulong>(); uint pts = 0, spts = 0;
                var items = new List<AcbfrInventoryItem>(); var gained = new List<AcbfrInventoryItem>(); var loadout = new List<AcbfrLoadoutEntry>();
                foreach (var child in c.Elements("ChildrenData"))
                {
                    var sk = child.Get("AcquiredSkills");
                    if (sk != null) { skills = sk.Packed ?? new List<ulong>(); pts = child.U32("AcquiredSkillPoints"); spts = child.U32("AcquiredSpecialSkillPoints"); }
                    var data = child.Obj("Data");
                    if (child.Get("Loadout") != null || child.Get("Data") != null)
                    {
                        items.AddRange(Items(data));
                        gained.AddRange(Items(child.Obj("Gained")));
                        foreach (var l in child.Obj("Loadout").Elements("Data")) loadout.Add(new AcbfrLoadoutEntry { ItemId = l.U32("ItemID"), Slot = l.U64("Slot") });
                    }
                }
                r.Characters.Add(new AcbfrProgressionCharacter { Character = c.U64("ProgressionCharacter"), AcquiredSkills = skills, AcquiredSkillPoints = pts, AcquiredSpecialSkillPoints = spts, Items = items, GainedItems = gained, Loadout = loadout });
            }
            return r;
        }
    }
}
