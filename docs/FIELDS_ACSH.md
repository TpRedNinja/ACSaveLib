# Assassin's Creed Shadows fields

Typed models in `src/AcSaveLib/Games/Acsh/` (`AcshSaveFile.Header`, `.Quests`, `.Exploration`, `.Progression`, `.GameData`, `.Options`). Everything else stays in `AcshSaveFile.Root` (`acsh <file> tree|flat`). Format and names: `docs/FORMAT_ACSH.md`.

## Header (`AcshHeader`)
- Fields: `FileModifiedTime` (Unix seconds, UTC; matches the file time of each save), `Platform`, `BuildVersion` (`Code`, `Data`, `Version` 11 or 15, `VersionString`), `IsOptions`, `World`, `CanChangePortal`, `IsFullInstallationRequired`, `IsEligibleForNewGamePlus`, `TimePlayed`, `GlobalTimePlayed`, `Playthrough` (`CurrentIteration`, `TotalSaveCount`, `BuildHistory`), `DLCDependencies`, `CurrentChapter`, `PlayerLevel`, `PlayerPower`, `DifficultyMode` (enum), `KnowledgeLevel`, `LocationValue`, `TrackedQuestValue`, `AppPlayTimes`. [confirmed]
- `ManualSave01` decodes to chapter 7, level 100, power 300, knowledge level 3, `LocationValue` "IZUMI SETTSU", `TrackedQuestValue` "Belly of the Beast", `TimePlayed` 48190, `TotalSaveCount` 1089. [likely]
- `DLCDependencies` has 3 entries (package ids 7, 18, 20); package 20 carries the text "Claws of Awaji - Assassin's Creed® Shadows". [confirmed]
- Units of `TimePlayed` and `GlobalTimePlayed` are not known. The options save has all of them 0.

## Quests (`AcshQuestSystem`)
- `QuestSystemSaveData` (viewer class `QuestSystemSaveData`): `DatabaseSaveData` (`QuestStateDatabaseSaveData`) with `QuestStates` (231 `QuestState` entries), `GlobalVariablesSaveData` (`ContainerSaves`, 461 entries), `QuestSaveData` (83), `QuestFlowSaveData` (5), `CurrentQuest`, `CurrentQuestKey`, `ActiveQuestFlows` (2), `ActiveQuests` (36), `SwitchStoryQuest`, `SwitchPoint` and `SwitchStorySaveData`. [confirmed]
- `QuestState`: `Key.Key` (quest id, `QuestKey`), `Status` (`QuestStatus` enum), `AchievedOutcome` (handle), `QuestPhase` (enum), `Parts` (`LiveQuestStatePart`), `ObjectiveStates` (`QuestObjectiveState`: `Key.Key`, `Status` as `QuestObjectiveStatus`, `AchievedOutcome`, `Parts`) and `ResourceStates` (`QuestResourceState`: `Key.Key`, `Parts`). [confirmed]
- Status low 32 bits: 1 = InProgress, 2 = Completed; `ManualSave01` has 91 completed quests, `AutoSave01` 89, `AutoSave05` 87. [confirmed]
- `QuestPhase` 1 = Revealed. [confirmed]
- Quest ids are the raw `Key.Key` values; no id table exists yet.

## Exploration (`AcshExploration`)
- `ExplorationSaveData.Territories` (32: `Territory`, `Allegiance`, `Discovered`, `ProgressState`, `Districts` with `District` and `IsDiscovered`) and `Locations` (1999 in `ManualSave01`: `Location`, `State`, `Trust`). [likely]
- Location `State` low 32 bits: 2 = Known, 4 = Discovered, 7 = Completed; 360 locations are completed in `ManualSave01`. [likely]

## Progression (`AcshProgression`)
- `ProgressionSaveData` (`ProgressionSaveDataContainer`): `GlobalData` (`ProgressionGlobalData`: `ProgressionCharacter`, `CurrentCharacter`, `ProgressionPower`), `CharacterData` (12 `ProgressionPlayerSaveData`, each with a `ProgressionCharacter` handle and `ChildrenData`), `Data` (3) and `ProgressionWorldSnapshotContainer`. [confirmed]
- `ChildrenData` of a player (11 entries for the current character, 5 for the first): `ProgressionGenericSaveData` with `XPProgressionData` (`XP`, `MasterXP`, `MasterLevel`), `SkillProgressionSaveData` (`UnlockedSkills`, `AcquiredSkills`, `AcquiredSkillPoints`, `AcquiredSpecialSkillPoints`, `MaxSpentSkillPoints`, `NewlyAcquiredSkills`, `NewlyUnlockedSkills`), `InventoryProgressionSaveData` (`Data`, `Gained`, `Loadout`, `HiddenSlots`), generic data with `ProgressionRealizationData` (`SelectedPrimaryWeaponSlot`, `SelectedSecondaryWeaponSlot`) and `SpecialAbilityProgressionData` (`MappedSpecialAbilities` of `Slot`, `WheelTag`, `Ability.SpecialAbility`), `PlayerCachedProgressionSaveData`, `HealthProgressionData`, `ResourceBankProgressionData`, `MultiLoadoutProgressionSaveData` (`DataEntries`, `NextID`, `CurrentID`), `PersistentModifiersProgressionData` and `ShopProgressionSaveData`. [confirmed]
- `Data`, `Gained` and `Loadout`: `InventorySaveData.Data` is a list of `ItemDataSaveData` (`Item` as `InventoryItemInstanceSaveData`: `ItemSettings` handle, `ItemID`, `Level`, `AdditionalCategorization.InventoryTags.TagIds`, `AttributesSaveData` with `Quality`; `State`: `Timestamp`, `New`; `Quantity`); `Loadout.Data` is a list of `LoadoutItemSaveData` (`ItemID`, `Slot` handle). [confirmed]
- The first character `0x22F7AB576E1` shows 95 items in `Data`, 95 in `Gained` and 216 acquired skills with 438 skill points (the viewer shows the same); the current character `0x1EAE7181E5A` has 271 items in `Data`, 426 in `Gained`, 229 acquired skills, 300 unlocked skills and `MaxSpentSkillPoints` 287. [confirmed]
- `AcshProgressionCharacter.Items` is `Data` (the current inventory) and `GainedItems` is `Gained`; `HasGained(itemSettings)` tests the gained list and `HasItem` tests both. Whether `Gained` lists every item ever obtained is not verified. [guess]

## Options
- The options save has `PlayerOptionsSaveData`-style objects; the option list is `48071ad4/PropertyValues[]` with `55345fc6` (option id hash) and `721754d3` (value), 380 entries. Not typed; names unknown. [guess]

## Game data (`AcshGameData`, `AcshGameModels.cs`)
- `Accomplishments`: `AccomplishmentManagerData.AccomplishmentEntries` (`ObjectID`, `Inactive`, `Completed`, `CurrentCount`, `MonitorEntries`); 704 entries in `ManualSave01`, 95 completed. [confirmed]
- `Statistics`: `GameStatsManagerSaveData` cumulated distances (total, swam, rode, ran, sled, swam on horse), eagle time, breakables, `TimePlayed` 48190, `ShotTerritories`; units of the distances are not verified. [confirmed]
- `Notoriety`: `NotorietySystemSaveData.NotorietySaveData` (59 entries: `Notoriety` handle, `CurrentNotorietyValue`, `CurrentNotorietyState` enum, three timestamps). [confirmed]
- `Season`, `SeasonProgression` (float, 0.285542 in `ManualSave01`, as in the viewer) and `ProgressionMode` (0 = Play). [confirmed]
- `Smuggling`: `SmugglingSystemSaveData.SmugglingSaveData` (`StockpileEntityID`, `SmugglingType`, `RewardDefinitions`); the `SmugglingType` data driven enum is not typed. [confirmed]
- `WorldLogicCompletions`: `UniverseSaveData.WorldSaveDataList[n].CompletedObjectSaveDataList` (`CompletedObjectID`, `CompletedObjectProgressTime`); 18 objects in the first world of `ManualSave01`. [confirmed]
- `PrimaryStoreItemCount`, `SecondaryStoreItemCount` (online store inventories) and `IconOwners` (packed object ids, 1323 in `ManualSave01`). [confirmed]

## Options (`AcshOptionsData`, `AcshOptionsModels.cs`)
- Options save only: boot flow flags (`LastSeenVideoVersion`, `FirstTimeUserExperienceDone`, `NarrativePrologueDone`), Ubisoft Connect and store profile values, `OnlineUnlocks`, `StoreSaveData` counts, `SecondaryStoreProfileSaveData`, the 380 `OptionsSaveData.PropertyValues` option ids (counted and listed, values not typed), `CustomizeControlData` (an XML string of control options), `DLCLockingSaveData.UnlockedIDs` and the 2 accomplishment entries. [confirmed]
- The reader decodes `UnlockedIDs` as 49 and 77 (two bytes); ACViewer shows two U32 entries 12544 and 19712 for the same bytes, so the id width is not verified. [guess]

## Not typed
- Settlement, community members, ally/associate data, encyclopedia and the other universe and world data stay in the node tree.

## Unnamed keys
8 distinct keys over the seven saves (not counting the keys `00000016`, `00000019` and `0000002d`, which are raw blobs inside variable values and are not named), with the highest occurrence count in one save and an example path (taken from `ManualSave01` or the options save).

| key | count | example path |
| --- | --- | --- |
| `01646901` | 1 | `(only in other saves)` |
| `057508c7` | 5 | `/be9e6a5e[0]/057508c7 = 1295788368` |
| `2ad5378e` | 1 | `(only in other saves)` |
| `38b42fdb` | 1 | `(only in other saves)` |
| `39322ef4` | 1 | `(only in other saves)` |
| `3c605486` | 1 | `(only in other saves)` |
| `59caf086` | 1 | `(only in other saves)` |
| `69735ecb` | 1 | `(only in other saves)` |
| `6c057fd7` | 114 | `(only in other saves)` |
| `6d0e8278` | 1 | `/6d0e8278 = 0` |
| `85e523d4` | 1 | `/85e523d4 = 18446744073709551615` |
| `9a103e27` | 5 | `/be9e6a5e[0]/9a103e27 = 2226923763314` |
| `be9e6a5e` | 1 | `/be9e6a5e[0]/9a103e27 = 2226923763314` |
| `d2f94d03` | 1 | `(only in other saves)` |
| `d40731c4` | 1 | `(only in other saves)` |
| `de7722a5` | 1 | `(only in other saves)` |
| `fe5efc6c` | 1 | `/fe5efc6c[0]` (options save, array of 3 `ModifierSetterContainerPhotoModeItemSetting`) |

Keys named from ACViewer XML (`PropertyID` rows, shown as `Property_0x`): `be9e6a5e` (list of `TemperamentAwarenessSaveEntry`), `9a103e27` (handle) and `057508c7` (Single) inside those entries, `2ad5378e` (list), `01646901` (list) and `69735ecb` (handle) in `SwitchStorySaveData`, `39322ef4` (UInt32, last value of `AssassinSaveGameData`), `6d0e8278` (UInt32, last value of `HubRedSaveMetaData`), `85e523d4` (UInt64, the only value of `UIOpportunitySaveGameData`) [confirmed].
