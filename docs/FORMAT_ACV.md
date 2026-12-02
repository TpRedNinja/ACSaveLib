# Assassin's Creed Valhalla (PC) save format

Reader: `Games/Acv/AcvSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream, typed models), typed models in `AcvHeader.cs`, `AcvModels.cs`, `AcvProgressionModels.cs`, `AcvOptionsModels.cs` (see `docs/FIELDS_ACV.md`), CLI verb `acv <file> summary|tree [depth] [name]|flat|unknown`.

## Files
- Eight saves read, from the game's Ubisoft `savegames\<account id>\13504` folder: `ACV[AutoSave01..05].save`, `ACV[ManualSave01].save`, `ACV[EpisodeSave01].save`, `ACV[Options].save`. [confirmed]
- Plain header of `0x28` (40) bytes: u32 `0x24` | u32 `0` | 32 ASCII characters at `0x08`. There is no title. [confirmed]
- The 32 characters are `fd443af6...` in all seven game saves and `9ef707e4...` in the options save. [confirmed]

## Encryption
- From offset `0x28` to the end the data is XORed with a 16 byte key: byte `i` uses `key[(i - fileLength) mod 16]` (`XorTailCipher`). [confirmed]
- One key decrypts all eight saves, and it is the key of the Mirage saves read. [confirmed]
- The key is the MD5 of the Ubisoft account id (the lowercase text of the `savegames\<account id>` folder name, with hyphens) read backwards: byte `i` of the file is XORed with `md5[(fileLength - i) mod 16]`. [confirmed]
- The reader recovers the key from known plaintext and never fixes it in code: version `52`, magic `0x00FEDBAC`, the first four bytes of the constant at `0x38` (`71 18 01 AA`), then the container signature and header. One key position is not covered (the first chunk marker at `0x57`) and is found by search, validated by decompressing and parsing every container. [confirmed]

## Stream and containers
- Decrypted: u32 version `52` | u32 magic `0x00FEDBAC` | words at `0x30` to `0x47` (they differ between saves) | first container at `0x48`. [confirmed]
- Container: signature `33 AA FB 57 99 FA 04 10`, container version 3, codec 5 (Oodle Kraken), chunk size `0x40000`. [confirmed]
- The Kraken decoder, chunk reader and stored-chunk handling are those of Mirage (`Compression/Kraken*.cs`, `ChunkContainer.ReadAll(..., allowStoredChunks: true)`). [confirmed]
- Container counts: 38 in every game save, 8 in the options save. [confirmed]
- Each container is a property stream (CRC32 of the name = key) with items starting at offset 26, read with `PropertyReader.Parse(c, 26, c.Length, false, true)` (type `0x14` objects). [confirmed]
- The first container holds the header fields (`FileModifiedTime`, `Platform`, `Version`, `VersionString`, changelists, `IsOptions`, `DLCDependencies`, `DebugContext`); the metadata fields follow in the stream. `Version` is 20 in game saves and 0 in the options save. [confirmed]
- The top-level items of a game save are the Mirage list (`AccomplishmentManagerData`, `ExplorationSaveData`, `ProgressionSaveData`, `QuestSystemSaveData`, `SettlementManagerSaveData`, `CrewManagerSaveData`, and so on); the options save has `PlayerOptionsSaveData`, `UIProfileSaveData`, `AccomplishmentManagerData`, `OnlineProfileSaveData`, `CustomizeControlsSaveGameData`, `SinglePlayerOptionsSaveData`, `ControlsSaveData`, `OnlineProfileSaveDataTU`, `DLCUnlockSaveData`, `DLCLockSaveData`. [confirmed]

## Names
- 92 keys are named by CRC32 of a name in the ACViewer schema files (`AC_Mirage_1_1_0.schema` 83, `ACV.schema` 4, `ACD.schema` 4, `AC_Shadows_1_1_10.schema` 1); the rows were not seen in ACViewer. [likely]
- 9 keys are named by CRC32 of a pair of schema tokens where the key sits next to fields that fit the name: `Area`, `AttributesBool`, `LoyaltyValue`, `SelectedCustomizations`, `TimesFailed`, `AssociatedCharacter`, `CosmeticStructure`, `HighestScore`, `TargetCount`. [likely]
- 10 keys are named from ACViewer screenshots of the options save (`AssassinGlobalProfileData`, `OnlineProfileSaveData`): `PawnSaveData`, `SpawnedPawns`, `SpawnedPawn`, `PawnOnlineId`, `PawnProfileId`, `CustomizationIds`, `InventoryIds`, `ModifTimestampInSec`, `RecruitedOrDismissedPawns`, `RecruitedOrDismissedPawn`; the viewer shows the name at the same position in the stream and the CRC32 of the name equals the key (the viewer shows `ModifTimestampInSec` 1697992753, the same value as the key `74d1d107`). [confirmed]
- 7 keys are named from ACViewer screenshots of the game save `AssassinSaveGameData` (`UIMenuSaveData`): `IsMainQuestCategoryCollapsed`, `IsSideQuestCategoryCollapsed`, `IsMainQuestCompletedCategoryCollapsed`, `IsSideQuestCompletedCategoryCollapsed`, `NbNewPOIRevealed`, `LastDisclosureSpentThresholdCelebrated`, `HasMasteryNodesCelebrated`; the CRC32 of the name equals the key and the viewer shows each at its position. [confirmed]
- 4 keys are named from ACViewer screenshots of `CrewManagerSaveData` (`Units[0]/CustomziationData/Loadout/Data[0]/Item`): `FireBuildUpResistanceBonus` (`5423acc9`), `FireDamageResistanceBonus` (`48018480`), `HeavyAttackResistance` (`4e937ee8`) and `ItemLevel` (`4ccf5554`); the CRC32 of the name equals the key and each sits in the viewer's row order in the `ArmorAttributesInstanceData` stat objects. [confirmed]
- 3 keys are named from the ACViewer screenshots of `AIObjectListSaveDatas[0]` and `[2]`: `StackingStonesSaveData` (`5331254d`), `EntityObjectID` (`718bc4c7`, in `PersistedEntities` and `StoneOriginalData`; the viewer shows 1946755839667, the decoded value) and `LastCompleteLayers` (`6f7b95e2`, in `PersistedCompletionInfo`); the CRC32 of the name equals the key and the decoded object holds `StoneOriginalData`, `PersistedEntities` and `PersistedCompletionInfo` (cairn completion flags). [confirmed]
- 3 keys are named from ACViewer screenshots of `InquiryManagerSaveData` and `QuestActivitiesSaveData`: `ClueWasKnown` (`e2c3295d`) and `ClueWasFound` (`c88bec29`) in `CluesSaveData` (the viewer shows 0 and 1, the decoded values) and `QuestInstantiationHandle` (`74f063c5`) in `QuestActivity`; the CRC32 of each name equals the key. [confirmed]
- 2 keys are named from ACViewer screenshots of `AssassinProgressionSaveData` (`ProgressionCharacterData[0]/ShopDataList[7]/GeneratedData`, a `CollectorShopData`): `DeliveriesData` (`4b85c80c`, 9 entries) and `DeliveredItems` (`337359d7`, 1 entry in the first delivery); the CRC32 of each name equals the key and the decoded items match the viewer. [confirmed]
- 1 key is named from the ACViewer screenshot of `MetaAISaveDatas[2]/SpawnerData[177]/DeadUnits[0]`: `UnusedDead3UbiU8` (`611f7083`), after `UnusedDead2UbiU8`; the CRC32 of the name equals the key and the decoded value is 0 as in the viewer. [confirmed]
- 2 keys are named from the ACViewer screenshot of `ProgressionCharacterData[0]/InventoryLoadout/Data[0]/Item/AttributesData[0]/RuneSlots[0]/Rune/AttributesData[0]` (a `RuneItemAttributesInstanceData`): `Challenge` (`55f80bf2`, a reference; also in `MasteryChallengeSaveData` challenge saves) and `IsChallengeNewlyCompleted` (`646b143a`, U32 0), around `CurrentChallengeCount`; the CRC32 of each name equals the key. [confirmed]
- Pair matches that did not fit their position (for example `IvoryHostiles`) are not used.
- 42 distinct keys across the eight saves have no name: 6 tiny keys (`00000016`, `00000019`, `0000001d`, `00000025`, `0000002d`, `0000003a`) that are values and not property names, 1 in the options save (`6ea9d726`, the element of `OnlineProfileSaveDataTU/AdditionalOnlineSaves`), the rest in game saves. [likely]
