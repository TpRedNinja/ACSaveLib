# Assassin's Creed Valhalla fields

Typed models in `src/AcSaveLib/Games/Acv/` (`AcvSaveFile.Header`, `.Game`, `.Options`). Fields not typed stay in `AcvSaveFile.Root` (`acv <file> tree|flat`). Names: see `docs/FORMAT_ACV.md`. The layout is Mirage's (`docs/FIELDS_ACM.md`); these are the Valhalla values.

## Header (`AcvHeader`)
- Header fields: `FileModifiedTime` (Unix seconds, UTC; 0 in the options save; matches the file time of each save), `Platform`, `Version` (20 in game saves), `VersionString`, `CodeChangelist`, `DataChangelist`, `SoundChangelist`, `IsOptions`, `DLCDependencies`, `DebugContext`, `DebugContextObject`. [confirmed]
- `DLCDependencies` has 3 entries (package ids 12, 41, 42) and `CumulativeDLCDependencies` 6 (12, 20, 30, 41, 42, 148); entries hold `DLCPackageID`, `DLCName.OasisLineID` and `DLCNameValue`. [likely]
- Metadata in game saves: `FileType` (enum `SaveFileType`, low 32 bits 2 in `ManualSave01` and `EpisodeSave01`), `Location`, `TrackedQuest`, `LastCompletedQuest`, `HumanReadableSaveName` (objects of `OasisLineID` and `TempString`), `LocationValue`, `TrackedQuestValue`, `LastCompletedQuestValue` (plain strings), `TimePlayed`, `PlayerLevel`, `PlayerPower`, `CanChangePortal`, `DifficultyMode` (enum, low 32 bits 6), `SelectedCharacter` (`Character`, `Variation`), `World`, `PlaythroughID`, `GlobalTimePlayed`, `OriginPlaythroughID`, `PlaythroughIteration`, `IsEligibleForNewGamePlus`, `AppPlayTimeSaveData`. [likely]
- `ManualSave01` decodes to level 200, power 537, `TimePlayed` 242707, `GlobalTimePlayed` 338931, `LocationValue` "Essexe", `TrackedQuestValue` "An Uncommon Proposition", `LastCompletedQuestValue` "Stray Naps". [likely]
- Units of `TimePlayed` and `GlobalTimePlayed` are not known.

## Game data (`AcvGameData`)
- `AccomplishmentManagerData.AccomplishmentEntries`: `ObjectID`, `Inactive`, `Completed`, `CurrentCount`; 305 entries (72 completed in `ManualSave01`). [likely]
- `ExplorationSaveData`: `Territories` (71; `Territory`, `Allegiance`, `Discovered`, `ProgressState`, `Completions`), `Locations` (1542 in `ManualSave01`; `Location`, `State`, `Activities`, `Trust`), `RHPs` (63; `RHPEntity`, `Synchronized`, `KnownTerritoryCompletionsSynced`), `Intels` (1671; `Entity`, `EntityPosition` as raw bytes). [likely]
- `QuestSystemSaveData`: `QuestFlowSaveData[].QuestOperators` (774 in `ManualSave01`; `QuestOperator`, `QuestSaveData.Quest`, `Status` enum with 4 = Completed, `IsNew`, `StartTimeStamp`, `CelebratedTimeStamp`), `CurrentQuest`, `CurrentQuestFlow`, `LastCompletedQuest`. 231 operators have status 4 in `ManualSave01`. [likely]
- `SettlementManagerSaveData.AreasSaveData`: 24 entries of `Area`, `Data`, `StructureSlotsSaveData` and `CosmeticSlotsSaveData`. [likely]
- `CrewManagerSaveData.Units`: 23 `CrewUnitSaveData` entries of `UnitData`, `DefaultRole`, `RiverRaidRole`, `IsRecruited`, `IsNew`, `UniqueID`, `Username`, `CustomziationData`, `ProfileID`, `ExpGameModes`, `LoyaltyValue` (50 in the entries read). [likely]
- `CustomDifficultySettings`, `MeteorBoostSaveData`, `MeteorBoostSaveData2`, `SkipPrologue`, `SaveDataMergeDone` and `DLCPlaythroughSaveData` are read as in Mirage. [likely]

## Progression (`AcvProgression`)
- `ProgressionSaveData`: `InventoryItemDataRepository.InventoryItemDataList` (1661 in `ManualSave01`), `ProgressionCharacterData` (3 entries), `DataInitialized`, `InventoryItemUnicityCounter`, `ProgressionPower` (537), `ProgressionCharacter`, `CurrentCharacter`. [likely]
- ACViewer shows `InventoryItemDataRepository.InventoryItemDataList` (3203 entries in `ManualSave01_1`) as `InventoryItemData` objects with `Item` (a handle to an `InventoryItemSettings`, the first is `ACK_Fist`), `New`, `Acknowledged` and `CollectableState` (enum `InventoryItemCollectableState`, value `2` is `Collected`). [confirmed]
- Each `ProgressionCharacterData` entry has the Mirage fields plus `AdrenalinPoints` (400 in the first entry). The first character (`0x1932A82ACE5`, the `SelectedCharacter`) has 696 acquired skills, 536 skill points, max life 327, XP 991250, master level 132, renown 3500 and 643 inventory entries; the other two have max life 10. [likely]

## Options (`AcvOptionsData`)
- `OnlineProfileSaveData` of the options save holds `PawnSaveData` (`SpawnedPawns`: 23 entries of `PawnOnlineId`, `PawnProfileId` (`LowWord`, `HighWord`), `CustomizationIds` (14 ObjectIDs), `InventoryIds` (8 ObjectIDs), `ModifTimestampInSec`; `RecruitedOrDismissedPawns`: 1 entry of `PawnOnlineId`, `PawnProfileId`, `IsRecruited`). These are not typed. [confirmed]
- `PlayerOptionsSaveData` in the options save, read as in Mirage. Enum options are stored as U64 with the value in the low 32 bits. [likely]

## Not typed
- Everything else stays in the node tree; 40 distinct keys are unnamed in the ten game saves (34 property names and 6 tiny value keys).
- Typed models: quests in `AcvQuestModels.cs` (`AcvQuestSystem`, `AcvQuestOperator` with completed and in-progress checkpoint counts), collectibles in `AcvCollectibleModels.cs` (`AcvExploration`: territories with each completion and its exploration state, locations with activities, intels with entity and raw position, RHPs). The `InventoryItemDataList` entries are `AcvCollectedItem` in `AcvProgressionModels.cs`. [confirmed]
