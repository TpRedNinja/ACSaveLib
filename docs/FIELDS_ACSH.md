# Assassin's Creed Shadows fields

Typed models in `src/AcSaveLib/Games/Acsh/` (`AcshSaveFile.Header`, `.Quests`, `.Exploration`, `.Progression`). Everything else stays in `AcshSaveFile.Root` (`acsh <file> tree|flat`). Format and names: `docs/FORMAT_ACSH.md`.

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

## Not typed
- Accomplishments, statistics, settlement, community members, ally/associate data, universe and world data stay in the node tree.

## Unnamed keys
129 distinct keys over the seven saves, with the highest occurrence count in one save and an example path (taken from `ManualSave01` or the options save).

| key | count | example path |
| --- | --- | --- |
| `00000016` | 1591 | `/CommunitySaveData/UniqueMembers[0]/VariableContainer/VariablesSaveData[0]/Value/00000016 = raw 26` |
| `00000019` | 194 | `/00000019 = raw 174` |
| `0000002d` | 56 | `/CommunitySaveData/UniqueMembers[12]/VariableContainer/VariablesSaveData[0]/Value/0000002d = raw 49` |
| `01646901` | 1 | `(only in other saves)` |
| `0232a77e` | 72 | `/UniverseSaveData/WorldSaveDataList[0]/InstanceSaveDataList[0]/LayoutQuestSaveData/0232a77e = 2274863562947` |
| `057508c7` | 5 | `/be9e6a5e[0]/057508c7 = 1295788368` |
| `14c0e207` | 111 | `(only in other saves)` |
| `18601959` | 1 | `(only in other saves)` |
| `280c79bb` | 1 | `/280c79bb = 0` |
| `2ad5378e` | 1 | `(only in other saves)` |
| `2e82ffae` | 1 | `/ExplorationWorldSaveData[0]/ExplorationSaveData[1]/2e82ffae = packed[5]` |
| `3347f784` | 13 | `(only in other saves)` |
| `366eaf59` | 7 | `(only in other saves)` |
| `36702e0d` | 14 | `/Groups[0]/36702e0d = packed[1]` |
| `38b42fdb` | 1 | `(only in other saves)` |
| `39322ef4` | 1 | `(only in other saves)` |
| `3c605486` | 1 | `(only in other saves)` |
| `3d4fb9d8` | 1 | `/Playthrough/3d4fb9d8 = 0` |
| `3e32370e` | 5 | `(only in other saves)` |
| `3fd5ddda` | 1 | `/ExplorationWorldSaveData[0]/ExplorationSaveData[1]/3fd5ddda = packed[0]` |
| `41a2a906` | 1 | `/41a2a906/Entities[0]/Entity = 2289612697422` |
| `441988fc` | 7 | `(only in other saves)` |
| `4601c3f1` | 1 | `(only in other saves)` |
| `468d57a2` | 18 | `/UniverseSaveData/WorldSaveDataList[0]/CompletedObjectSaveDataList[0]/468d57a2 = 2178804098294` |
| `46d9f3fb` | 3 | `(only in other saves)` |
| `46f776bd` | 3311 | `/SettlementManagerSaveData/SettlementManagerDatas[0]/ElementsSaveData[0]/ElementFallbackSaveData/46f776bd = 10` |
| `4719c88c` | 229 | `/UIEncyclopediaSaveData/ItemsSaveData[0]/6fb2825d[0]/4719c88c = 0` |
| `47c55cff` | 41 | `/UniverseSaveData/WorldSaveDataList[0]/RuntimeSaveDataList[0]/47c55cff = 0` |
| `48071ad4` | 1 | `/48071ad4/PropertyValues[0]/55345fc6 = 3891440868` |
| `480ac0dd` | 1 | `/SaveData/480ac0dd = 1842962400` |
| `48477ca4` | 42 | `/UniverseSaveData/WorldSaveDataList[0]/InstanceSaveDataList[0]/ExtraSaveData/48477ca4 = packed[0]` |
| `487f52aa` | 1 | `/Playthrough/487f52aa = 0` |
| `4934c2a2` | 1 | `/4934c2a2/ULCsSaveData[0]/ULCId = 4049637896469086213` |
| `493c2b8f` | 8 | `/UniverseSaveData/WorldSaveDataList[0]/ContextContainerSaveDataList[0]/6fb74772[0]/493c2b8f = 0` |
| `49438e57` | 3439 | `/SettlementManagerSaveData/SettlementManagerDatas[0]/ElementsSaveData[0]/49438e57 = 4` |
| `49c9b7ab` | 371 | `(only in other saves)` |
| `4a50ff1d` | 7 | `/AllyAssociateSaveDataArray[0]/4a50ff1d = 15034129468815835137` |
| `4a78f412` | 1 | `/4a78f412 = 0` |
| `4b0f86be` | 1 | `/SettlementManagerSaveData/4b0f86be = 3562` |
| `4bae58a9` | 1 | `/4bae58a9/OasisLineID = 12438107875066500908` |
| `4c870b14` | 1 | `/SaveData/4c870b14/RegisteredIcons = packed[72]` |
| `4c9d2455` | 186 | `(only in other saves)` |
| `4d36c371` | 63 | `(only in other saves)` |
| `4dbc7768` | 2 | `(only in other saves)` |
| `4ff787fb` | 2 | `/6f170ed7/WorldSaveDataArray[0]/4ff787fb[0]/Notoriety = 2298154554466` |
| `5073cb67` | 1 | `/InstanceRunnerSaveData/5073cb67[0]/Memory/VisitedChoices = packed[0]` |
| `50a047b9` | 116 | `/UniverseSaveData/WorldSaveDataList[0]/InstanceSaveDataList[0]/LayoutQuestSaveData/AdditionalSaveData[0]/Quest` |
| `50ebe2d0` | 6 | `(only in other saves)` |
| `52faaa89` | 1 | `/PlayerDeedWorldSaveDataArray[0]/52faaa89/AccumulatedNotorietyModifierSaveDataArray[0]/Notoriety = 21849373928` |
| `53d30202` | 54 | `(only in other saves)` |
| `53e08e90` | 3303 | `(only in other saves)` |
| `54b6fad7` | 1 | `/SaveData/54b6fad7 = 1` |
| `559e8867` | 1 | `/559e8867 = packed[1]` |
| `57b33eb2` | 2 | `(only in other saves)` |
| `57eb5d08` | 2 | `/64e56ec8/SmugglingSaveData[0]/57eb5d08 = 2281691450066` |
| `597de4cf` | 25 | `/698ec12e/SStoreItemsSaveData[0]/597de4cf = 0` |
| `599e94ec` | 1 | `(only in other saves)` |
| `59caf086` | 1 | `(only in other saves)` |
| `5a2d8d3d` | 152 | `/InquiryObjectSaveDataArray[0]/5a2d8d3d = 1` |
| `5aa5ce43` | 9 | `/UniverseSaveData/WorldSaveDataList[0]/GeneratorsSaveDataList[0]/5aa5ce43 = 1` |
| `5ac909de` | 1 | `/PlayerDeedWorldSaveDataArray[0]/52faaa89/TugOfWarAccumulatedNotorietyModifierSaveDataArray[0]/5ac909de[0]/Mod` |
| `5e00b739` | 1 | `(only in other saves)` |
| `5f140802` | 30 | `(only in other saves)` |
| `5f21ada9` | 452 | `(only in other saves)` |
| `5f3377e8` | 1 | `/ProgressionSaveData/Data[0]/ProgressionData/5f3377e8 = raw 37` |
| `6137c1e2` | 1 | `(only in other saves)` |
| `61e7245a` | 11 | `/NotorietySystemSaveData/NotorietyContainerSaveData[0]/61e7245a = 2145610602047` |
| `627cad29` | 30 | `/AllyExplorationWorldSaveDataArray[0]/AllyExplorationSaveDataArray[0]/MaximumSaveDataArray[0]/627cad29 = 22272` |
| `62a7f9cb` | 3 | `/ProgressionSaveData/Data[1]/ProgressionData/ChildrenData[0]/Entries[0]/62a7f9cb = 2352614206968` |
| `62f6ac22` | 1 | `(only in other saves)` |
| `649bbfa7` | 1 | `(only in other saves)` |
| `64ddff21` | 1 | `/SlotSaveData/SlotsEntrySaveDataArray[0]/64ddff21 = 3375639258` |
| `64e56ec8` | 1 | `/64e56ec8/SmugglingSaveData[0]/57eb5d08 = 2281691450066` |
| `661558d4` | 4 | `/SettlementManagerSaveData/SettlementManagerDatas[0]/661558d4 = 2172252680182` |
| `670a2b66` | 42 | `/UniverseSaveData/WorldSaveDataList[0]/InstanceSaveDataList[0]/ReservationData/670a2b66 = 18127506039430447104` |
| `68f6b550` | 1 | `/68f6b550 = 1` |
| `69735ecb` | 1 | `(only in other saves)` |
| `698ec12e` | 1 | `/698ec12e/SStoreItemsSaveData[0]/ItemId = raw 54` |
| `6a38eada` | 573 | `(only in other saves)` |
| `6a613a22` | 83 | `/UniverseSaveData/WorldSaveDataList[0]/InstanceSaveDataList[0]/6a613a22 = 46` |
| `6a7b943e` | 1 | `(only in other saves)` |
| `6aac8540` | 1033 | `/CommunitySaveData/UniqueMembers[0]/6aac8540 = 0` |
| `6bc91322` | 2 | `/4934c2a2/ULCsSaveData[0]/6bc91322[0]/ObjectID = 2240850728508` |
| `6c057fd7` | 114 | `(only in other saves)` |
| `6c0aa0f8` | 666 | `/AllyExplorationWorldSaveDataArray[0]/AllyExplorationSaveDataArray[0]/OpportunitySaveDataArray[0]/6c0aa0f8 = 0` |
| `6d0e8278` | 1 | `/6d0e8278 = 0` |
| `6e4543b6` | 1 | `(only in other saves)` |
| `6e800a23` | 4 | `(only in other saves)` |
| `6ec6c1d7` | 8 | `/QuestSystemSaveData/QuestSaveData[3]/QuestObjectives[4]/6ec6c1d7 = 0` |
| `6f170ed7` | 1 | `/6f170ed7/WorldSaveDataArray[0]/World = 2132420736533` |
| `6fb2825d` | 173 | `/UIEncyclopediaSaveData/ItemsSaveData[0]/6fb2825d[0]/4719c88c = 0` |
| `6fb74772` | 12 | `/UniverseSaveData/WorldSaveDataList[0]/ContextContainerSaveDataList[0]/6fb74772[0]/Tag = raw 37` |
| `700f307f` | 1 | `/700f307f = raw 29` |
| `70c52007` | 186 | `/SaveEntries[0]/ProceduralQuestSaveData/AdditionalSaveData[0]/QuestUISaveData/QuestObjectives[0]/70c52007 = 0` |
| `713e1bc8` | 152 | `/InquiryObjectSaveDataArray[0]/713e1bc8 = 65535` |
| `7155766b` | 1 | `/AllyExplorationWorldSaveDataArray[0]/ScoutSaveData/7155766b = 6` |
| `71acd8a7` | 111 | `/MetaAISaveDatas[0]/SpawnerData[0]/71acd8a7 = 1161463668` |
| `7207b81f` | 4 | `/SaveEntries[0]/ProceduralQuestSaveData/QuestSaveData/ExtensionContainer/QuestExtensionSaveDataList[0]/7207b81` |
| `721754d3` | 380 | `/48071ad4/PropertyValues[0]/Value/721754d3 = 1` |
| `72b4497b` | 1 | `/InstanceRunnerSaveData/72b4497b[0]/Instance = 2189601589900` |
| `732e7fc0` | 5 | `(only in other saves)` |
| `733ae989` | 1 | `/SaveData/733ae989 = 0` |
| `7452aa4c` | 1 | `(only in other saves)` |
| `7507c0a0` | 1 | `(only in other saves)` |
| `763816ac` | 1 | `/763816ac = 2226064266055` |
| `765b49b8` | 3 | `(only in other saves)` |
| `79325ed3` | 3 | `/ProgressionSaveData/CharacterData[8]/ChildrenData[7]/ProgressionData/ResourceVaultSaveDatas[0]/79325ed3 = 546` |
| `7968bdab` | 666 | `/AllyExplorationWorldSaveDataArray[0]/AllyExplorationSaveDataArray[0]/OpportunitySaveDataArray[0]/7968bdab = 1` |
| `7994f9d5` | 1 | `/SaveData/7994f9d5 = packed[0]` |
| `79bfb2fe` | 8 | `/UniverseSaveData/WorldSaveDataList[0]/ContextContainerSaveDataList[0]/6fb74772[0]/79bfb2fe = 10` |
| `79ce8c91` | 81 | `(only in other saves)` |
| `7c8923e6` | 4 | `/SaveEntries[0]/ProceduralQuestSaveData/QuestSaveData/ExtensionContainer/QuestExtensionSaveDataList[0]/7c8923e` |
| `7cf77b6d` | 1 | `/7cf77b6d = 0` |
| `85e523d4` | 1 | `/85e523d4 = 18446744073709551615` |
| `88146f1d` | 1 | `/88146f1d = 5822195221928083457` |
| `9a103e27` | 5 | `/be9e6a5e[0]/9a103e27 = 2226923763314` |
| `aed62872` | 1 | `/UniverseSaveData/WorldSaveDataList[0]/aed62872[0]/Identifier = raw 37` |
| `b0e4db76` | 2 | `/MetaAISaveDatas[0]/b0e4db76/AliveUnits[0]/CommunityMember = 2281676512999` |
| `ba791feb` | 1 | `/SaveData/ba791feb = packed[2]` |
| `be9e6a5e` | 1 | `/be9e6a5e[0]/9a103e27 = 2226923763314` |
| `c9de8433` | 1 | `/ExplorationSaveData[0]/c9de8433 = packed[4]` |
| `ccfc4148` | 1 | `/ccfc4148 = raw 101` |
| `d2f94d03` | 1 | `(only in other saves)` |
| `d40731c4` | 1 | `(only in other saves)` |
| `de7722a5` | 1 | `(only in other saves)` |
| `df18907a` | 1 | `/UniverseSaveData/WorldSaveDataList[0]/aed62872[0]/df18907a = packed[5]` |
| `e963098a` | 1 | `/Playthrough/e963098a = 0` |
| `fe5efc6c` | 1 | `(only in other saves)` |
