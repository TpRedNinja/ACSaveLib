using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Aco
{
    /// <summary>An inventory item reference: the item handle and its level (Item/Item and Item/Level in the save).</summary>
    public sealed class AcoItemRef
    {
        public ulong Item { get; init; }
        public uint Level { get; init; }
    }

    /// <summary>One entry of an Items list: item and level, Quantity, and the New flag and Timestamp (Timestamp unit not confirmed).</summary>
    public sealed class AcoInventoryEntry
    {
        public AcoItemRef Item { get; init; } = new();
        public uint Quantity { get; init; }
        public bool New { get; init; }
        public ulong Timestamp { get; init; }

        public static AcoInventoryEntry From(Props e)
        {
            var i = e.Obj("Item");
            var s = e.Obj("State");
            return new AcoInventoryEntry { Item = new AcoItemRef { Item = i.U64("Item"), Level = i.U32("Level") }, Quantity = e.U32("Quantity"), New = s.Bool("New"), Timestamp = s.U64("Timestamp") };
        }

        public static List<AcoInventoryEntry> ListFrom(Props holder, string itemsName = "Items")
        {
            var l = new List<AcoInventoryEntry>();
            foreach (var e in holder.Elements(itemsName)) l.Add(From(e));
            return l;
        }
    }

    /// <summary>A shop of a progression character: the ShopEntity and its items.</summary>
    public sealed class AcoShop
    {
        public ulong ShopEntity { get; init; }
        public List<AcoInventoryEntry> Items { get; init; } = new();
    }

    /// <summary>One ProgressionCharacterData entry (6 in the saves read). Unnamed keys stay in the node tree.</summary>
    public sealed class AcoProgressionCharacter
    {
        public ulong ProgressionCharacter { get; init; }
        public uint Xp { get; init; }
        public uint MaxLife { get; init; }
        public uint AcquiredSkillPoints { get; init; }
        public List<ulong> UnlockedSkills { get; init; } = new();
        public List<ulong> AcquiredSkills { get; init; } = new();
        public List<ulong> DiscoveredMissions { get; init; } = new();
        public List<ulong> GainedInventoryItems { get; init; } = new();
        public AcoItemRef SelectedMeleeWeapon { get; init; } = new();
        public AcoItemRef SelectedRangedWeapon { get; init; } = new();
        /// <summary>InventoryData: every owned item with level and quantity.</summary>
        public List<AcoInventoryEntry> Inventory { get; init; } = new();
        /// <summary>Loadout item list (Items under InventoryLoadout/Data entries): item and level per slot.</summary>
        public List<AcoItemRef> Loadout { get; init; } = new();
        public List<AcoShop> Shops { get; init; } = new();
        /// <summary>SavedInventoryList entries: the Tag and its items.</summary>
        public int SavedInventoryCount { get; init; }

        public static AcoProgressionCharacter From(Props p)
        {
            var loadout = new List<AcoItemRef>();
            foreach (var d in p.Obj("InventoryLoadout").Elements("Data")) { var i = d.Obj("Item"); loadout.Add(new AcoItemRef { Item = i.U64("Item"), Level = i.U32("Level") }); }
            var shops = new List<AcoShop>();
            foreach (var s in p.Elements("ShopDataList")) shops.Add(new AcoShop { ShopEntity = s.U64("ShopEntity"), Items = AcoInventoryEntry.ListFrom(s.Obj("94ce5478")) });
            AcoItemRef Sel(string n) { var o = p.Obj(n); return new AcoItemRef { Item = o.U64("Item"), Level = o.U32("Level") }; }
            return new AcoProgressionCharacter
            {
                ProgressionCharacter = p.Obj("ProgressionCharacterSelector").U64("ProgressionCharacter"),
                Xp = p.U32("XP"), MaxLife = p.U32("MaxLife"), AcquiredSkillPoints = p.U32("AcquiredSkillPoints"),
                UnlockedSkills = p.Packed("UnlockedSkills"), AcquiredSkills = p.Packed("AcquiredSkills"),
                DiscoveredMissions = p.Packed("DiscoveredMissions"), GainedInventoryItems = p.Packed("GainedInventoryItems"),
                SelectedMeleeWeapon = Sel("SelectedMeleeWeapon"), SelectedRangedWeapon = Sel("SelectedRangedWeapon"),
                Inventory = AcoInventoryEntry.ListFrom(p.Obj("InventoryData")),
                Loadout = loadout, Shops = shops, SavedInventoryCount = p.ElementCount("SavedInventoryList"),
            };
        }
    }

    /// <summary>An InventoryItemData entry of ProgressionSaveData.InventoryItemDataRepository (collectable bookkeeping per item).</summary>
    public sealed class AcoCollectedItem
    {
        public ulong Item { get; init; }
        public bool Locked { get; init; }
        public bool New { get; init; }
        public bool Available { get; init; }
        /// <summary>Low 32 bits of the InventoryItemData CollectableState enum (the high 32 bits hold the hash of the value's name; 0 = UnDiscovered).</summary>
        public uint CollectableState { get; init; }
    }

    /// <summary>ProgressionSaveData (and, with the same layout, the progression of the second progression object).</summary>
    public sealed class AcoPlayerProgression
    {
        public bool DataInitialized { get; init; }
        public List<AcoProgressionCharacter> Characters { get; init; } = new();
        public List<ulong> QuestItemsCollectedAmounts { get; init; } = new();
        public List<AcoCollectedItem> CollectedItems { get; init; } = new();

        public static AcoPlayerProgression From(Node n)
        {
            var p = new Props(n.Children);
            var r = new AcoPlayerProgression { DataInitialized = p.Bool("DataInitialized"), QuestItemsCollectedAmounts = p.Packed("QuestItemsCollectedAmounts") };
            foreach (var e in p.Elements("ProgressionCharacterData")) r.Characters.Add(AcoProgressionCharacter.From(e));
            foreach (var e in p.Obj("InventoryItemDataRepository").Elements("InventoryItemDataList"))
                r.CollectedItems.Add(new AcoCollectedItem { Item = e.U64("Item"), Locked = e.Bool("Locked"), New = e.Bool("New"), Available = e.Bool("Available"), CollectableState = e.Enum("CollectableState") });
            return r;
        }
    }
}
