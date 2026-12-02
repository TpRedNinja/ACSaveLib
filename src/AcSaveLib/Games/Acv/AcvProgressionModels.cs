using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acv
{
    /// <summary>An item as stored in loadouts and inventories (Item object: ItemRef, UIItemInfo, Level, UniqueId, Initialized).</summary>
    public sealed class AcvItem
    {
        public ulong ItemRef { get; init; }
        public ulong UiItemInfo { get; init; }
        public uint Level { get; init; }
        public ulong UniqueId { get; init; }
        public bool Initialized { get; init; }
        /// <summary>Number of AttributesData entries (stat blocks of the item).</summary>
        public int AttributeCount { get; init; }

        public static AcvItem From(Props d) => new()
        {
            ItemRef = d.U64("ItemRef"), UiItemInfo = d.U64("UIItemInfo"), Level = d.U32("Level"), UniqueId = d.U64("UniqueId"),
            Initialized = d.Bool("Initialized"), AttributeCount = d.ElementCount("AttributesData"),
        };
    }

    public sealed class AcvInventoryEntry
    {
        public AcvItem Item { get; init; } = new();
        public uint Quantity { get; init; }
        public bool New { get; init; }
        public uint Timestamp { get; init; }

        public static List<AcvInventoryEntry> ReadList(Props container)
        {
            var l = new List<AcvInventoryEntry>();
            foreach (var e in container.Elements("Items"))
                l.Add(new AcvInventoryEntry { Item = AcvItem.From(e.Obj("Item")), Quantity = e.U32("Quantity"), New = e.Obj("State").Bool("New"), Timestamp = e.Obj("State").U32("Timestamp") });
            return l;
        }
    }

    public sealed class AcvLoadoutEntry
    {
        public ulong Slot { get; init; }
        public AcvItem Item { get; init; } = new();
    }

    /// <summary>One entry of ProgressionSaveData.ProgressionCharacterData (ProgressionPlayerData).</summary>
    public sealed class AcvProgressionCharacter
    {
        public ulong Character { get; init; }
        public List<AcvLoadoutEntry> Loadout { get; init; } = new();
        public ulong EquippedAssassinTool { get; init; }
        public List<ulong> HiddenSlots { get; init; } = new();
        public List<AcvInventoryEntry> Inventory { get; init; } = new();
        public List<AcvInventoryEntry> Stash { get; init; } = new();
        public List<AcvInventoryEntry> Gained { get; init; } = new();
        /// <summary>Float (0 to 1 in the saves read).</summary>
        public float CurrentLifeRatio { get; init; }
        public uint MaxLife { get; init; }
        public List<ulong> AcquiredSkills { get; init; } = new();
        public List<ulong> AcquiredSkillUpgrades { get; init; } = new();
        public List<ulong> AcquiredSkillUpgradeTiers { get; init; } = new();
        public uint AcquiredSkillPoints { get; init; }
        public uint AcquiredSpecialSkillPoints { get; init; }
        public int ShopCount { get; init; }
        public uint SelectedLoadoutIndex { get; init; }
        public uint Xp { get; init; }
        public uint MasterXp { get; init; }
        public uint MasterLevel { get; init; }
        public uint Renown { get; init; }
        public uint Charisma { get; init; }
        public uint MaxPower { get; init; }
        public uint AdrenalinPoints { get; init; }
    }

    /// <summary>An InventoryItemData entry (collectable bookkeeping per item).</summary>
    public sealed class AcvCollectedItem
    {
        public ulong Item { get; init; }
        public bool New { get; init; }
        public bool Acknowledged { get; init; }
        public bool AlreadyPossessed { get; init; }
        /// <summary>Low 32 bits of the InventoryItemData CollectableState enum (2 = Collected).</summary>
        public uint CollectableState { get; init; }
        public bool IsCollected => CollectableState == 2;
    }

    /// <summary>ProgressionSaveData.</summary>
    public sealed class AcvProgression
    {
        public List<AcvCollectedItem> CollectedItems { get; private set; } = new();
        public List<AcvProgressionCharacter> Characters { get; private set; } = new();
        public bool DataInitialized { get; private set; }
        public uint InventoryItemUnicityCounter { get; private set; }
        public bool NaturalWalkthrough { get; private set; }
        public uint ProgressionPower { get; private set; }
        public ulong ProgressionCharacter { get; private set; }
        public ulong CurrentCharacter { get; private set; }

        public static AcvProgression From(Node n)
        {
            var p = new Props(n.Children);
            var r = new AcvProgression
            {
                DataInitialized = p.Bool("DataInitialized"), InventoryItemUnicityCounter = p.U32("InventoryItemUnicityCounter"),
                NaturalWalkthrough = p.Bool("NaturalWalkthrough"), ProgressionPower = p.U32("ProgressionPower"),
                ProgressionCharacter = p.Obj("ProgressionCharacter").U64("ProgressionCharacter"), CurrentCharacter = p.Obj("CurrentCharacter").U64("ProgressionCharacter"),
            };
            foreach (var e in p.Obj("InventoryItemDataRepository").Elements("InventoryItemDataList"))
                r.CollectedItems.Add(new AcvCollectedItem { Item = e.U64("Item"), New = e.Bool("New"), Acknowledged = e.Bool("Acknowledged"), AlreadyPossessed = e.Bool("AlreadyPossessed"), CollectableState = e.Enum("CollectableState") });
            foreach (var c in p.Elements("ProgressionCharacterData"))
            {
                var lo = c.Obj("InventoryLoadout");
                var loadout = new List<AcvLoadoutEntry>();
                foreach (var e in lo.Elements("Data")) loadout.Add(new AcvLoadoutEntry { Slot = e.Obj("Slot").U64("Slot"), Item = AcvItem.From(e.Obj("Item")) });
                r.Characters.Add(new AcvProgressionCharacter
                {
                    Character = c.U64("ProgressionCharacter"), Loadout = loadout, EquippedAssassinTool = lo.U64("EquippedAssassinTool"), HiddenSlots = c.Packed("HiddenSlots"),
                    Inventory = AcvInventoryEntry.ReadList(c.Obj("InventoryData")), Stash = AcvInventoryEntry.ReadList(c.Obj("InventoryStashData")), Gained = AcvInventoryEntry.ReadList(c.Obj("GainedData")),
                    CurrentLifeRatio = c.Float("CurrentLifeRatio"), MaxLife = c.U32("MaxLife"), AcquiredSkills = c.Packed("AcquiredSkills"),
                    AcquiredSkillUpgrades = c.Packed("AcquiredSkillUpgrades"), AcquiredSkillUpgradeTiers = c.Packed("AcquiredSkillUpgradeTiers"),
                    AcquiredSkillPoints = c.U32("AcquiredSkillPoints"), AcquiredSpecialSkillPoints = c.U32("AcquiredSpecialSkillPoints"), ShopCount = c.ElementCount("ShopDataList"),
                    SelectedLoadoutIndex = c.U32("SelectedLoadoutIndex"), Xp = c.U32("XP"), MasterXp = c.U32("MasterXP"), MasterLevel = c.U32("MasterLevel"),
                    Renown = c.U32("Renown"), Charisma = c.U32("Charisma"), MaxPower = c.U32("MaxPower"), AdrenalinPoints = c.U32("AdrenalinPoints"),
                });
            }
            return r;
        }
    }
}
