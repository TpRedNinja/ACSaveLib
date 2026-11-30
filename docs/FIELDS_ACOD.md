# Assassin's Creed Odyssey fields

Top-level items of a game save (`acod <file> tree 0`, `8.save`). Names are from `ACD.schema` unless marked.

- Single values: `LocationValue` (a string, "Lakonia"), `TrackedQuestValue`, `World`, `PlayerPortal`, `DynamicPlayerPortal`, `DynamicPlayerPortalPosition`, `DynamicPlayerPortalRotation` (29 raw bytes), `OverridePortal`, `TimeOfDay`, `TransitionProfile`, `DebugStarterID`.
- Objects: `AccomplishmentManagerData`, `ProgressionSaveData`, `OnlineGameSaveData`, `PermanentIconSaveData`, `PresentDaySaveData`, `ExplorationSaveData`, `PlayerOptionsSaveGameData`, `GameStatsManagerSaveData`, `DialogueSaveData`, `FactSaveData`, `WorldStateManagerSaveData`, `PersistentCharacterManagerSaveData`, `BountyManagerSaveData`, `InquiryManagerSaveData`, `UIMenuSaveData`, `UIMenuSaveDataTU3`, `UIMenuSaveDataFakeQuest`, `OSrvDamageSaveData`, `ProgressionCustomLoadoutSaveData`, `MetaAIPlayerObjectiveSaveData`, `StoryInfo`.
- Lists: `MetaAISaveDatas` (6), `AIObjectListSaveDatas` (6), `PersonalRideableSaveData` (14), `InteriorSaveDatas` (5), `AdditionalSaveDatas` (2), `ExplorationPerWorldsSaveData` (4), `WarSystemSavegameDatas` (`952894a3`, likely; 2 entries, each with `AssociatedWorld`).
- Raw blobs: `PointOfInterestComponentsSaveData` (`75646b84`, likely), `ProceduralQuestManagerSaveData`, `626cb350`.
- `WarSystemSavegameDatas` entries hold `WarLeaderData` (`6850f9ef`, likely; `Unit`, `OutOfPower`) and `ArenaPersistentUnitManager` (`51d8fc58`, likely; `OccupiedPersistentUnit`, `RemainingTime`). `MetaAISaveDatas` entries hold `ZoneSpawnerData` (`7657c686`, likely; `Owner`, `AliveUnits`). `ProgressionSaveData` holds `ProgressionCharacterSpawnInfos` (`54cae2c9`, likely) with `RespawnFlags` (`6c5d7cc1`, likely).
- 199 distinct keys are unnamed over the nine saves.
