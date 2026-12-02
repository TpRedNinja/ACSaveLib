using System.Collections.Generic;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acod
{
    /// <summary>An item as stored in the loadout and the inventory of a progression character (<c>Item.Data</c>).</summary>
    public sealed class AcodItemData
    {
        public ulong Item { get; init; }
        public uint Level { get; init; }
        public uint UpgradeLevel { get; init; }
        /// <summary>Low 32 bits of the PlayStyle enum.</summary>
        public uint PlayStyle { get; init; }
        /// <summary>Low 32 bits of the Rarity enum.</summary>
        public uint Rarity { get; init; }
        public ulong UniqueId { get; init; }
        /// <summary>Definition handles of the four item perk slots (keys <c>D691F0F5</c>, <c>82CA8C55</c>, <c>EF1012C3</c>, <c>803848D3</c>, unnamed in the viewer; 0 = empty).</summary>
        public ulong[] PerkDefinitions { get; init; } = new ulong[4];
    }

    public sealed class AcodLoadoutEntry
    {
        public ulong Slot { get; init; }
        public AcodItemData Item { get; init; } = new();
    }

    public sealed class AcodInventoryEntry
    {
        public AcodItemData Item { get; init; } = new();
        public uint Quantity { get; init; }
        public bool New { get; init; }
        public uint Timestamp { get; init; }
    }

    public sealed class AcodPerkChallenge
    {
        public ulong ItemPerkChallenge { get; init; }
        public bool Unlocked { get; init; }
        public uint CurrentCount { get; init; }
    }

    /// <summary>One entry of ProgressionSaveData.ProgressionCharacterData.</summary>
    public sealed class AcodProgressionCharacter
    {
        public ulong Character { get; init; }
        public bool UseCurrent { get; init; }
        public List<AcodLoadoutEntry> Loadout { get; init; } = new();
        public List<AcodInventoryEntry> Inventory { get; init; } = new();
        public List<AcodPerkChallenge> PerkChallenges { get; init; } = new();
    }

    /// <summary>An InventoryItemData entry of ProgressionSaveData.InventoryItemDataRepository (collectable bookkeeping per item).</summary>
    public sealed class AcodInventoryItem
    {
        public ulong Item { get; init; }
        public bool New { get; init; }
        public bool Acknowledged { get; init; }
        /// <summary>Low 32 bits of the InventoryItemData CollectableState enum (the high 32 bits hold the hash of the value's name; 2 = Collected).</summary>
        public uint CollectableState { get; init; }
        public bool IsCollected => CollectableState == 2;
    }

    public sealed class AcodPlayerProgression
    {
        public bool DataInitialized { get; private set; }
        public uint InventoryItemUnicityCounter { get; private set; }
        public ulong SwapCharacterOverride { get; private set; }
        public ulong SelectedProgressionCharacter { get; private set; }
        public List<AcodProgressionCharacter> Characters { get; private set; } = new();

        private static readonly uint[] PerkKeys = { 0xD691F0F5, 0x82CA8C55, 0xEF1012C3, 0x803848D3 };

        public static AcodPlayerProgression From(Node n)
        {
            var p = new Props(n.Children);
            var r = new AcodPlayerProgression
            {
                DataInitialized = p.Bool("DataInitialized"), InventoryItemUnicityCounter = p.U32("InventoryItemUnicityCounter"),
                SwapCharacterOverride = p.U64("SwapCharacterOverride"), SelectedProgressionCharacter = p.U64("SelectedProgressionCharacter"),
            };
            foreach (var c in p.Elements("ProgressionCharacterData"))
            {
                var sel = c.Obj("ProgressionCharacterSelector");
                var ch = new AcodProgressionCharacter { Character = sel.U64("ProgressionCharacter"), UseCurrent = sel.Bool("UseCurrent") };
                foreach (var e in c.Obj("InventoryLoadout").Elements("Data")) ch.Loadout.Add(new AcodLoadoutEntry { Slot = e.Obj("Slot").U64("Slot"), Item = ReadItem(e.Obj("Item").Obj("Data")) });
                foreach (var e in c.Obj("InventoryData").Elements("Items"))
                    ch.Inventory.Add(new AcodInventoryEntry { Item = ReadItem(e.Obj("Item").Obj("Data")), Quantity = e.U32("Quantity"), New = e.Obj("State").Bool("New"), Timestamp = e.Obj("State").U32("Timestamp") });
                foreach (var e in c.Elements("ItemPerkChallengeProgression"))
                    ch.PerkChallenges.Add(new AcodPerkChallenge { ItemPerkChallenge = e.U64("ItemPerkChallenge"), Unlocked = e.Bool("Unlocked"), CurrentCount = e.U32("CurrentCount") });
                r.Characters.Add(ch);
            }
            return r;
        }

        private static AcodItemData ReadItem(Props d)
        {
            var perks = new ulong[4];
            var pc = d.Obj("ItemPerksContainer");
            for (int i = 0; i < 4; i++) perks[i] = new Props(pc.GetByKey(PerkKeys[i])?.Children).U64("Definition");
            return new AcodItemData { Item = d.U64("Item"), Level = d.U32("Level"), UpgradeLevel = d.U32("UpgradeLevel"), PlayStyle = d.Enum("PlayStyle"), Rarity = d.Enum("Rarity"), UniqueId = d.U64("UniqueId"), PerkDefinitions = perks };
        }
    }
}
