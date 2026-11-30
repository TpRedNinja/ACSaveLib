# Assassin's Creed Origins fields

Layout, key and containers are in `FORMAT_ACO.md`. The reader is `Games/Aco` (read-only); typed models are in `AcoModels.cs` (`AcoGameData`), `AcoMissionModels.cs`, `AcoPlayerProgressionModels.cs`, `AcoOptionsModels.cs` and `AcoHeader.cs`. Names are in `Names/names.txt`.

## Game save (container 1)
- Top-level items: ContextID, NarrativeMissionHistory, SideMissionHistory, CurrentRoot, CurrentMission, World, PlayerPortal, MissionPortal, TransitionProfile, TimeOfDay, AnimusDatabaseData, TutorialData, CraftingData, BlackBoxData, AccomplishmentManagerData, ProgressionSaveData, ProgressionSnapshotDelta, OnlineGameSaveData, DistrictManagerSaveData, PermanentIconSaveData and about 20 objects with unnamed keys. [confirmed]
- NarrativeMissionHistory and SideMissionHistory have the Syndicate layout: `Identifier`, `GroupSaveData[]` (`Group`, `MissionSaveData[]` with `Mission`, `HighestSynchronization`, `TimePlayed`, `PersistentFlags`, `CompletedSteps`, `MissionOutputSaveData`, `MissionConstraintSaveData`, `ResetMissionConstraintSaveData`, unnamed `32e74463`). The 100% save has 226 narrative groups with 839 missions and 4 side groups with 91 missions; `HighestSynchronization` is 0 or 2 in the groups seen. [confirmed layout, meaning of the values not confirmed]
- AccomplishmentManagerData has 693 `AccomplishmentEntries` (`ObjectID`, `Inactive`, `Completed`, `CurrentCount`); 213 are completed in the 100% save. Which entry is which achievement is not known. [confirmed layout]
- ProgressionSaveData (`02ffb23a`) holds `ProgressionCharacterData[]` (6 entries), `DataInitialized`, `QuestItemsCollectedAmounts` and unnamed lists. [likely name]
- A progression character has `ProgressionCharacterSelector` (`ProgressionCharacter` handle), `XP`, `MaxLife`, `AcquiredSkillPoints`, `UnlockedSkills`, `AcquiredSkills`, `DiscoveredMissions`, `GainedInventoryItems`, `SelectedMeleeWeapon` and `SelectedRangedWeapon` (Item and Level), `InventoryData` (`Items[]` of Item and Level, `Quantity`, a state with `New` and `Timestamp`), `InventoryLoadout` (`Data[]` of Slot and Item), `ShopDataList` (`ShopEntity` and items) and `SavedInventoryList`. [layout confirmed, names likely]
- Character 0 has the most data (618201 XP, 599 acquired skills and 495 inventory entries in the 100% save). The meaning of the XP unit and the character handles is not known.
- OnlineGameSaveData has `PlayerProfileSaveData` and `HeroStatsSaveData` (`Statistics[]` of `StatId` and `StatValue`, 224 and 23 entries), `ItemLockSaveData`, `SecondaryStoreSaveData` and unnamed objects. [confirmed layout]
- PermanentIconSaveData holds `DiscoveredIcons` (138 entries in the 100% save, 93 in the `4923` game save). [confirmed]

## Options save
- PlayerOptionsSaveData: DisplaySubtitles, language handles, volumes (floats), Vibration, camera sensitivities, invert flags, CameraInserts, Brightness, Blood, HUDPreset, HUDUpdatesDisabled, HighlightEffectsHidden plus unnamed keys. OnlineProfileSaveData: UplayActions, UplayULCRewards, UplayWelcomeDone, UplayWelcomeBackDone, LastNewsSeen. SinglePlayerOptionsSaveData: FlyingMachineControls, two cannon invert flags and 5 unnamed keys. [confirmed]

## Names
- Names come from the shared `names.txt` (Unity and Syndicate names resolve unchanged) and 50 more from CRC32 dictionary matches of words from the other games' names (section "Origins (ACO)", likely, not seen in ACViewer). Matches of three words are accepted only where the structure fits (`ProgressionSaveData`, `ProgressionSnapshotDelta`, `SelectedMeleeWeapon`, `SelectedRangedWeapon`, `NewCraftingItems`, `ShopDataList`).
- Unnamed: 189 distinct keys over the ten saves; 142 in a game save, 53 in an options save. The 5 keys `5b95f10b`, `e2fd32bc`, `82768a63`, `ceecf865`, `832dff4e` of `SinglePlayerOptionsSaveData` are the same as in Unity and Syndicate.
