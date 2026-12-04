# Assassin's Creed Mirage (PC) save format

Reader: `Games/Acm/AcmSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream, typed models), typed models in `AcmHeader.cs`, `AcmModels.cs`, `AcmProgressionModels.cs`, `AcmOptionsModels.cs` (see `docs/FIELDS_ACM.md`), CLI verb `acm <file> summary|tree [depth] [name]|flat|unknown`. There are no typed models yet; every field is reachable through `tree` and `flat`.

## Files
- Fourteen saves read, from the game's Ubisoft `savegames\<account id>\6100` folder: `ACMirage[AutoSave01..05].save`, `ACMirage[ManualSave01..07].save`, `ACMirage[Options].save`, `ACMirage[AccountSave01].save`. [confirmed]
- Plain header of `0x28` (40) bytes: u32 `0x24` | u32 `0` | 32 ASCII characters at `0x08`. [confirmed]
- The 32 characters are `25b141ff...` in the AutoSaves, Options and AccountSave and `46cf5d8c...` in the ManualSaves. [confirmed]
- `ACMirage[ManualSave01]_Decrypt.save` (made by the owner) equals the reader's decryption except for the 32 id bytes, which it zeroes. [confirmed]

## Encryption
- From offset `0x28` to the end the data is XORed with a 16 byte key: byte `i` uses `key[(i - fileLength) mod 16]` (`XorTailCipher`). [confirmed]
- One key decrypts all fourteen saves. [confirmed]
- The key is the MD5 of the Ubisoft account id read backwards (byte `i` of the file uses `md5[(fileLength - i) mod 16]`): the Mirage key equals the Valhalla key, which equals that value for the account folder id (see `docs/FORMAT_ACV.md`). It is not the MD5 of the header ids. [confirmed]
- The reader recovers the key from known plaintext and never fixes it in code: version `52`, magic `0x00FEDBAC`, the constant `71 18 01 AA 7F 2C F2 C4` at `0x38`, then the container signature and header. One key position is not covered and is found by search (every container must decode and parse). [confirmed]

## Stream and containers
- Decrypted: u32 version `52` | u32 magic `0x00FEDBAC` | u32 at `0x30` (4 in ManualSave01, 5 in AutoSave01, 0 in Options) | u32 at `0x34` | `71 18 01 AA 7F 2C F2 C4` | two u32 values | first container at `0x48`. [confirmed]
- Container counts: AutoSave 43, ManualSave 39, Options 8, AccountSave 3. [confirmed]
- Container: signature `33 AA FB 57 99 FA 04 10`, container version 3, codec 5, chunk size `0x40000`. [confirmed]
- A chunk is stored (`00`, u32 size, bytes) or compressed (`01`, u32 compressed size, u32 uncompressed size, u32 checksum, data); `ChunkContainer.ReadAll(..., allowStoredChunks: true)` reads both. [confirmed]
- 16 bytes follow each container before the next signature. [likely]
- Codec 5 is Oodle Kraken (block bytes `8C 06`). The library decodes it with `Compression/Kraken*.cs`, a managed C# port, so no Oodle DLL and no game files are needed and it runs on any OS. The port follows the structure of the open source `ooz` decoder (powzix/ooz, no licence file in that repository); decoded sizes match on all 14 saves. [confirmed]
- Each container is a property stream (CRC32 of the name = key) with items starting at offset 26, read with `PropertyReader.Parse(c, 26, c.Length, false, true)` (type `0x14` objects). [confirmed]

## Names
- 445 keys are named from `ACViewer/schema/AC_Mirage_1_1_0.schema` (the CRC32 of a name in the schema equals the key). [confirmed]
- 37 keys are named from ACViewer screenshots of the options save: the viewer shows the name at the same position in the stream and the CRC32 of the name equals the key. 35 of them are in `PlayerOptionsSaveData` (for example `Contrast`, `CrouchToggle`, `HoldButtonBaseDuration`, `ReservedBoolOption01`), one is `PendingOnboarding` in `SecondaryStoreProfileSaveData` and one is `SaveData` in `AdditionalOnlineSaves`. [confirmed]
- 5 keys are named by position and CRC32: `IsPlaygoCompleted` is shown in ACViewer in `AssassinSaveGameMetaData` [confirmed]; `PermaDeathStat4`, `PermaDeathBool1`, `PermaDeathBool5`, `PermaDeathFloat3` fill gaps in the numbered `PermaDeath` run of the perma death meta data and their CRC32 equals the key [likely].
- 5 keys are named from ACViewer screenshots of the `ManualSave01` entries `AssassinSaveGamePermaDeathMetaData`, `AssassinSaveGameDataTU3_2`, `AssassinSaveGameDataTU8`, `AssassinSaveGameDataTU8_2` and `AssassinSaveGameDataS3` and by the stream position of the key (the CRC32 of the name equals the key): `ConflictCount`, `SkillsToCelebrate`, `RebelMissionSystemSaveData`, `UIMenuSaveDataTU8` (shown as the name of the entry `UIMenuSaveDataTU8: inlined UIMenuSaveDataTU8`), `SavedPlayerPositionInWorlds`. [confirmed]
- 3 keys are named from ACViewer screenshots of the `AssassinSaveGameDataS4_U1` entry (the CRC32 of the name equals the key): `ConditionalWatchedZoneSaveData`, `WatchedZoneObjects`, `AIObjectListSaveDataS4_U1`. [confirmed]
- `MeteorBoostSaveData` is named by CRC32 as the sibling of `MeteorBoostSaveData2`. [likely]
- 6 keys are named from ACViewer screenshots of the top level of `AssassinSaveGameData` (the CRC32 of the name equals the key): `PersistentTimerManagerSaveData`, `ConditionalEventComponentsSaveData`, `RiverRaidGameModeSaveData`, `AssaultStatesSaveData`, `GameActivityContainerSaveData`, `SystemicWeatherSaveData`. [confirmed]
- 2 keys are named from ACViewer screenshots of `ExplorationSaveData` (the CRC32 of the name equals the key): `Territories`, `RHPs`. [confirmed]
- 2 keys are named from ACViewer screenshots of `CommunitySaveData` (the CRC32 of the name equals the key): `NPCRulesetTreeAddon`, `IsPrisoner`. [confirmed]
- 2 keys are named from ACViewer screenshots of `MetaAISaveDatas` (the CRC32 of the name equals the key): `HasPlayerLaunchedPatrol` in `SpawnerData[]`, `ScriptedFaction` in `AliveUnits[]`. [confirmed]
- 5 keys are named from ACViewer screenshots of `GameStatsManagerSaveData` and `PersistenceManagerSaveData` (the CRC32 of the name equals the key): `BreakablesRanThroughDuringSprintBash`, `PathNodes`, `Index`, `MatchAllConditions`, `ConditionPropertyID`. [confirmed]
- 5 keys are named from ACViewer screenshots of `BountyManagerSaveData` and `OnlineGameSaveData` (the CRC32 of the name equals the key): `SponsorLocations`, `LocationPosition`, `LocalThreat`, `AssociatedObjectId`, `DataPlatformAttributesSaveData`. [confirmed]
- `AttributeID` is named by CRC32 as the first field of the `AttributesString[]` entries, next to `AttributeValue` (the viewer shows the array collapsed). [likely]
- 2 keys are named from ACViewer screenshots of `GameActivityContainerSaveData` (the CRC32 of the name equals the key): `GameActivitySaveData`, `GameActivityTaskSaveData`. [confirmed]
- `LootedCargos` is named from ACViewer screenshots of `RaidCargoSaveData` (the CRC32 of the name equals the key `6d98918e`). [confirmed]
- `AcquiredSkillUpgrades`, `SelectedLoadoutIndex` and `EquippedAssassinTool` in `ProgressionSaveData` are named from ACViewer screenshots (CRC32 of the name equals the key). [confirmed]
- `SortingType` in `UIMenuEquipmentPageSaveData/EquipmentSortSaveDatas` is named by CRC32 from `AC_Shadows_1_1_10.schema`; ACViewer was not seen showing it. [likely]
- `LocalizedString`, `UnlocalizedString`, `Modifiers`, `CompletedModifiers`, `ScenariosSaveData`, `ArmorTintSaveDatas`, `ArmorySaveData`, `ArmoryProgressionSaveDatas`, `SkipPrologue`, `BrushWithDeathDurationSetting`, `PerfectDodgeTimingSetting` and `ProgressionCharacterWorldSnapshot` are named from ACViewer screenshots (CRC32 of the name equals the key). [confirmed]
- `QuestID`, `TryCount`, `ReplaySaveData`, `ReplayMissionSaveData`, `AccountRewards`, `PlayedDialogues`, `LockIds`, `TerritoryPanelSaveData`, `SkillsPageSaveData`, `SmokeFireZoneSaveData`, `PersistenceObject`, `BurnBoxes`, `BountyDifficulty`, `SearchDifficulty`, `Loadouts`, `AttackResistance`, `CriticalBonus`, `SourceInfo`, `GlobalPosition`, `ExplorationState` and `ItemQuality` are named by CRC32 from the ACViewer schema files (`ItemQuality` from the enum type shown in the viewer); ACViewer was not seen showing these rows. [likely]
- `Played` (in `QuestResourceDialogueSaveData` entries of `QuestSystemSaveData`) is named from ACViewer screenshots. [confirmed]
- `AttributesBool` (key `670e87f9`, list of `AttributeID` and `AttributeValue` entries in `OnlineGameSaveData/OnlineCoreGameSaveData/DataPlatformAttributesSaveData`) is named by CRC32 of a schema token pair, with the same list found in the Valhalla saves; the row was not seen in ACViewer. [likely]
- 22 distinct keys across the fourteen saves have no name (18 property names and 4 tiny value keys): none in the options save, 7 in the account save (the viewer lists only its header), the rest in game saves. [confirmed]
