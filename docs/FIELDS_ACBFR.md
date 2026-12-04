# Assassin's Creed IV Black Flag Resynced fields

Typed models in `src/AcSaveLib/Games/Acbfr/` (`AcbfrSaveFile.Header`, `.Quests`, `.Exploration`, `.Progression`, `.GameData`, `.Options`). Everything else stays in `AcbfrSaveFile.Root` (`acbfr <file> tree|flat`). Format and names: `docs/FORMAT_ACBFR.md`. The models follow the Shadows layout (`docs/FIELDS_ACSH.md`); only the parts checked against the ACViewer XML exports of `ManualSave06` are marked confirmed.

## Header (`AcbfrHeader`)
- Fields: `FileModifiedTime` (Unix seconds, UTC), `Platform`, `BuildVersion` (`Code`, `Data`, `Version`, `VersionString`), `IsOptions`, `World`, `IsFullInstallationRequired`, `IsEligibleForNewGamePlus`, `TimePlayed`, `GlobalTimePlayed`, `Playthrough` (`CurrentIteration`, `TotalSaveCount`, `BuildHistory`), `DLCDependencies`, `PlayerLevel`, `PlayerPower`, `DifficultyMode` (enum), `KnowledgeLevel`, `LocationValue`, `TrackedQuestValue`, `AppPlayTimes`. [likely]
- `ManualSave06` decodes to level 1, `LocationValue` "Eleuthera", `TrackedQuestValue` "Now Hiring" (the viewer shows the same). [confirmed]
- The stream holds two metadata blocks: `HubRedSaveMetaData` (`CurrentChapter` 0 in `ManualSave06`) and `HubObdSaveMetaData` (`CurrentChapter` 3). `AcbfrHeader.HubRedChapter` is the first, `CurrentChapter` the last. [confirmed]
- `GlobalTimePlayed` and `AppPlayTime` are equal in the saves read; units of `TimePlayed` are not known.

## Quests (`AcbfrQuestSystem`)
- `QuestSystemSaveData.DatabaseSaveData.QuestStates`: `ManualSave06` has 84 quest states, 10 of them completed (status low 32 bits 1 = InProgress, 2 = Completed); the viewer shows the same counts. [confirmed]
- `AutoSave01` has 321 quest states, 85 completed. [likely]
- Quest ids are the raw `Key.Key` values; no id table exists yet.

## Exploration (`AcbfrExploration`)
- Read with the Shadows layout (`ExplorationSaveData.Territories` and `Locations`): 20 territories and 645 locations in `ManualSave06`. The viewer export of `ExplorationSaveGameData` lists the states `Hidden`, `InProgress` and `Completed`, so the Shadows state numbers do not apply. [guess]

## Progression (`AcbfrProgression`)
- `ProgressionSaveData.CharacterData`: 6 `ProgressionPlayerSaveData` in `ManualSave06` and `AutoSave01`; the viewer shows 6. [confirmed]
- Per character: `Data` items, `Gained` items, acquired skills, skill points and `Loadout`; the current character `0x20d0fa921e1` has 74 items in `Data` and 90 in `Gained` in `ManualSave06`. [likely]
- Item `AttributesSaveData` holds `HasCelebrated`, `IsDestroyed`, `MaxHealth` and `PreviousHealth` rows (see `docs/FORMAT_ACBFR.md`).

## Game data (`AcbfrGameData`)
- `Accomplishments`: `AccomplishmentManagerData.AccomplishmentEntries`: 66 entries, 6 completed in `ManualSave06` (13 in `AutoSave01`); the viewer shows the same. [confirmed]
- `Statistics` (`GameStatsManagerSaveData`): `PlayerCumulatedDistance` 13684, ran 3939, swam 269, rode 0 in `ManualSave06`; the viewer shows the same. Units are not verified. [confirmed]
- `Notoriety`: `NotorietySystemSaveData.NotorietyContainerSaveDataList[n].NotorietySaveDataList` (`Notoriety` handle, `CurrentNotorietyValue`, `CurrentNotorietyState` enum); one entry, value 0, state `Inactive`, in `ManualSave06`. [confirmed]
- `Season` (handle), `SeasonProgression` (float) and `ProgressionMode` (enum low 32 bits). [likely]
- `WorldLogicCompletions`: `UniverseSaveData.WorldSaveDataList[n].CompletedObjectSaveDataList` (`World` handle, `CompletedObjectID`, `CompletedObjectProgressTime`); the list is empty in `ManualSave06`. [confirmed]
- `PrimaryStoreItemCount`, `SecondaryStoreItemCount` and `IconOwners` (packed object ids, 555 in `ManualSave06`). [likely]

## Options (`AcbfrOptionsData`)
- The options save has 424 option values (read with the Shadows layout); names and meanings are not typed. [guess]
- Boot flow: `LastSeenVideoVersion` 1, `FirstTimeUserExperienceDone`, `NarrativePrologueDone` (the viewer shows the same). [confirmed]
