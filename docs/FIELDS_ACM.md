# Assassin's Creed Mirage fields

Typed models in `src/AcSaveLib/Games/Acm/` (`AcmSaveFile.Header`, `.Game`, `.Options`). Fields not typed stay in `AcmSaveFile.Root` (`acm <file> tree|flat`). Names: see `docs/FORMAT_ACM.md`.

## Header (`AcmHeader`)
- Header fields: `FileModifiedTime` (Unix seconds, UTC; 0 in the options save), `Platform`, `Version` (7 in game and account saves, 0 in the options save), `VersionString`, `CodeChangelist`, `DataChangelist`, `SoundChangelist`, `IsOptions`, `DLCDependencies`, `DebugContext`, `DebugContextObject`. [confirmed]
- `DLCDependencies` entries hold `DLCPackageID`, `DLCName.OasisLineID` and `DLCNameValue`; `CumulativeDLCDependencies` has the same layout. [likely]
- Metadata in game saves: `FileType` (enum `SaveFileType`, 2 = ManualSave in `ManualSave01`), `Location`, `TrackedQuest`, `LastCompletedQuest` (objects of `OasisLineID` and `TempString`), `TimePlayed`, `PlayerLevel`, `PlayerPower`, `CanChangePortal`, `DifficultyMode` (enum, 2 = Hard in `ManualSave01`), `SelectedCharacter` (`Character`, `Variation`), `World`, `PlaythroughID`, `GlobalTimePlayed`, `OriginPlaythroughID`, `PlaythroughIteration`, `IsEligibleForNewGamePlus`, `IsPlaygoCompleted`, `IsPermaDeathSave`, `IsPlayerDeadInThisSave`, `AppPlayTimeSaveData.AppPlayTimes` (`AppId` raw 54 bytes, `PlayTime`). [confirmed]
- `ManualSave01` metadata decodes to level 2, power 69, `TimePlayed` 4309, `GlobalTimePlayed` 90917, 15 kills, 15 conflicts, permadeath on. [likely]
- Units of `TimePlayed` and `GlobalTimePlayed` are not known.

## Game data (`AcmGameData`)
- `AccomplishmentManagerData.AccomplishmentEntries`: `ObjectID`, `Inactive`, `Completed`, `CurrentCount`; 156 entries in `ManualSave` saves, 182 in `AutoSave` saves. [confirmed]
- `ExplorationSaveData`: `Territories` (`Territory`, `Allegiance`, `Discovered`, `ProgressState`, `Completions` of `CompletionObject` and `ExplorationState`), `Locations` (`Location`, `State`, `Activities`, `Trust`), `RHPs` (`RHPEntity`, `Synchronized`, `KnownTerritoryCompletionsSynced`), `Intels` (`Entity`, `EntityPosition` as raw bytes). [confirmed]
- `QuestSystemSaveData`: `QuestFlowSaveData[].QuestOperators` (`QuestOperator`, `QuestSaveData.Quest`, `Status` enum with 4 = Completed, `IsNew`, `StartTimeStamp`, `CelebratedTimeStamp`), `CurrentQuest`, `CurrentQuestFlow`, `LastCompletedQuest`. [confirmed]
- `CustomDifficultySettings`: 11 enum settings (`BrushWithDeathTimingSetting`, `BrushWithDeathDurationSetting`, `DetectionEscape`, `DetectionWhileAiming`, `NPCDamageModifierSetting`, `PlayerDamageModifierSetting`, `HealRationRatioSetting`, `AdrenalineRationRatioSetting`, `ParryTimingWindowSetting`, `PerfectDodgeTimingSetting`, `PerfectDodgeDurationSetting`), stored as the low 32 bits. [confirmed]
- `MeteorBoostSaveData` (`IsActive`, `IsApplied`) and `MeteorBoostSaveData2.StatsBoostingSkillLevel`; `SkipPrologue`, `SaveDataMergeDone`, `DLCPlaythroughSaveData.DLCPlaythroughStatus`. [confirmed]

## Progression (`AcmProgression`)
- `ProgressionSaveData`: `InventoryItemDataRepository.InventoryItemDataList` (`Item`, `New`, `Acknowledged`, `AlreadyPossessed`, `CollectableState` enum), `ProgressionCharacterData` (4 entries), `DataInitialized`, `InventoryItemUnicityCounter`, `NaturalWalkthrough`, `ProgressionPower`, `ProgressionCharacter`, `CurrentCharacter`. [confirmed]
- Each `ProgressionCharacterData` entry holds `ProgressionCharacter`, `InventoryLoadout` (`Data` of `Item` and `Slot`, `EquippedAssassinTool`), `HiddenSlots`, `InventoryData`, `InventoryStashData` and `GainedData` (`Items` of `Item`, `Quantity`, `State`), `CurrentLifeRatio` (float), `MaxLife`, `AcquiredSkills`, `AcquiredSkillUpgrades`, `AcquiredSkillUpgradeTiers`, `AcquiredSkillPoints`, `AcquiredSpecialSkillPoints`, `ShopDataList`, `SelectedLoadoutIndex`, `XP`, `MasterXP`, `MasterLevel`, `Renown`, `Charisma`, `MaxPower`. [confirmed]
- An `Item` object holds `ItemRef`, `UIItemInfo`, `Level`, `UniqueId`, `AttributesData` (stat blocks, counted only) and `Initialized`. [confirmed]
- The character with `ProgressionCharacter` `0x1E55957200C` has max life 100 and the largest inventory in all saves read; the other three have max life 10. [likely]

## Options (`AcmOptionsData`)
- `PlayerOptionsSaveData` in the options save: subtitle, language, volume, camera and mouse sensitivity, brightness and contrast, toggle, difficulty, HDR, HUD and aim assist options (see the property list of `acm <Options save> flat`). Enum options are stored as U64 with the value in the low 32 bits. [confirmed]

## Account save
- `AccountSave01` holds the replay data: `ReplayMissionSaveData.ReplaySaveData` entries of `QuestID`, `IsCompleted`, `IsNew`, `TryCount` (25 entries, all completed) and challenge entries of `MissionID`, `ChallengeID`, `IsCompleted` (100 entries), plus `AccountRewards`. The three container keys `06c03216`, `21ca0792`, `87de9be5` and `987a4f2f` are unnamed and read by key. [likely]

## Not typed
- Everything else stays in the node tree; 17 distinct keys are unnamed (13 property names and 4 tiny value keys). `324d5d2d` is `AfflictionSpawnData`, `441aec84` is `ReplayRewardProgressSaveData`, and `5a87b460`, `f8cd3505` and `53b5eacc` are `Property_0x` rows in the ACViewer XML export of `AutoSave01` [confirmed].
- Typed models: quests in `AcmQuestModels.cs` (`AcmQuestSystem`, `AcmQuestOperator` with completed and in-progress checkpoint counts), collectibles in `AcmCollectibleModels.cs` (`AcmExploration`: territories with each completion and its exploration state, locations with activities, intels with entity and raw position, RHPs). The `InventoryItemDataList` entries are `AcmCollectedItem` in `AcmProgressionModels.cs`. [confirmed]
