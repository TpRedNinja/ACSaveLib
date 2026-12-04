# Assassin's Creed Odyssey (PC) save format

Reader: `Games/Acod/AcodSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream, typed header, typed game and options models), CLI verb `acod <file> summary|models|header|tree [depth] [name]|flat|unknown`. Fields without a typed model (the raw blobs, `CommunitySaveData`, `MetaAISaveDatas`, `AIObjectListSaveDatas`, `PersistentCharacterManagerSaveData`, `AdditionalSaveDatas`, unnamed keys) are reachable through `tree` and `flat`.

## Files
- Nine saves read, from the game's Ubisoft `savegames\<account id>\5092` folder: `1.save` (options), `2.save` to `6.save` (AutoSave01 to AutoSave05) and `7.save` to `9.save` (ManualSave01 to ManualSave03). [confirmed from the titles]
- `Decrypt_8.save` in the same folder is a decrypted game save (title ManualSave02, header id `cfa0610a...`); it was the known plaintext for the stream layout. [confirmed]
- Title: UTF-16 at offset `0x28`, `ACOd[<name>]-tm_<yyyy>_<mm>_<dd>_<hh>_<mm>_<ss>` (local time). [confirmed]
- Plain header of `0x228` (552) bytes: u32 `0x224` | u32 `0` | 32 ASCII characters at `0x08` | UTF-16 title from `0x28`. [confirmed]
- The 32 ASCII characters are `c064d2b85e19154eed499dd00502ef4c` in eight saves and `cfa0610a568d371196c6344f398b724e` in `7.save`; one key decrypts all nine. [confirmed]
- Sizes: the options save is 7941 bytes, game saves 556 KB to 1.07 MB.

## Encryption
- From offset 552 to the end the data is XORed with a 16 byte key: byte `i` uses `key[(i - fileLength) mod 16]` (`XorTailCipher`). [confirmed]
- The key is the MD5 of the Ubisoft account id string (lowercase dashed GUID, the folder name under `savegames`) with `key[i] = md5[(16 - i) mod 16]`, as in Origins. Equal to the recovered key on all nine saves. [confirmed]
- The reader recovers the key from known plaintext and never fixes it in code: version `49`, magic `0x00FEDBAC`, zeros for the upper three bytes of the u32 at 560, the two constant words at 564, then the container signature and container version `02 00 00 00`. [confirmed]
- The byte of the key that lines up with offset 560 (the low byte of that u32) is not covered by known plaintext; `XorTailCipher.RecoverKeyWithSearch` tries all 256 values and keeps the one for which every container decodes and parses. The same byte results on all nine saves. [confirmed]

## Stream and containers
- Decrypted, the stream is: u32 version `49` | u32 magic `0x00FEDBAC` | u32 container count minus 2 (6 in the options save, 25 in game saves) | `71 18 01 AA 12 39 E1 F3` (constant in all nine saves) | two u32 values | first container at 580. [confirmed; "count minus 2" is likely]
- The options save has 8 containers and game saves 27. [confirmed]
- Container: signature `33 AA FB 57 99 FA 04 10`, container version 2, codec 0 (LZO1x), chunk size 1024. [confirmed]
- A chunk is either compressed (`01`, u32 compressed size, u32 uncompressed size, u32 checksum, data) or stored (`00`, u32 size, the bytes). Stored chunks are new in Odyssey; `ChunkContainer.Read` handles them only when `allowStoredChunks` is set so other games read as before. [confirmed]
- Every container ends with 16 bytes before the next signature. [likely]
- Each container is a property stream with items starting at offset 26.
- Items of type `0x14` are objects with the object id copy at body+28, then u32 size (item length minus 36) and u32 length (size minus 8), children from body+40 (the inline `MetaData` in the header, `TutorialSystemSaveData`, inventory items, `ProgressionCustomLoadoutSaveData`, parts of `QuestSystemSaveData` and `PersistentCharacterManagerSaveData`). The reader parses them only when `PropertyReader.Parse(..., type14Objects: true)` is set, which `Games/Acod` does; the other games read them as raw items, unchanged. [confirmed: `TutorialStateSaveData` children match the viewer's `Tutorial` handles and `WasPlayed`] [confirmed]
- Game save container 0 (header) is 8597 bytes and the main data containers are 0.8 MB to 4.2 MB each.

## Header
- Items (ACViewer calls the object `SaveGameFile`): `FileModifiedTime`, `GameVersion`, `CodeChangelist`, `DataChangelist`, `SoundChangelist`, `IsOptions`, `DLCDependencies`, `DebugContext`, `DebugContextObject`, `MetaData`. Names and types confirmed in ACViewer on the options save.
- `FileModifiedTime` is Unix seconds in UTC and matches the time in the title in game saves; it is 0 in the options save. [confirmed]
- `GameVersion` is 34 in all game saves and 0 in the options save. [confirmed]
- `CodeChangelist`, `DataChangelist` and `SoundChangelist` are 0 in all nine saves. [confirmed]
- `DLCDependencies` is a list of 42 `SaveGameDLCDependency` objects in all nine saves: `DLCPackageID` (u32), `DLCName` (a `UIString` with `OasisLineID` and an empty `TempString`) and `DLCNameValue` (the English name). The first is package 3, line 2446794, "Legacy of the First Blade: Episode 1", as the viewer shows. [confirmed]
- `MetaData` in a game save is an inline `AssassinSaveGameMetaData` object (item type `0x14`, see 2.2) that the viewer shows expanded: `Type` (enum `0xAA407948`, 0), `RichPresence`, `RichPresenceParam`, `Location` and `TrackedQuest` (each a `UIString` with `OasisLineID` and `TempString`), `TimePlayed`, `PlayerLevel`, `CanChangePortal`, `HasAcquiredPlayerBoat`, `DifficultyMode` (enum `0xEDB19556`), `SelectedCharacter` and `World` (object ids), `PlaythroughID` and `GlobalTimePlayed`. All values read from `2.save` equal the viewer's (level 99, `TimePlayed` 210, `GlobalTimePlayed` 906816, `PlaythroughID` 1787759461, `OasisLineID` 2259281, 914558, 912657 and 914558, `SelectedCharacter` 0x122F9F0799D, `World` 0xC0262B40BB). In the options save it is a plain value (3). Units of the time values are not known. [confirmed]

## Names
- 415 keys are named from `ACViewer/schema/ACD.schema` (the CRC32 of a name equals the key). [confirmed]
- 24 more are CRC32 matches of variants of schema names (a `SaveData`, `Data` or `Entry` ending added or dropped, plurals). [likely]
- 11 names and 3 `Property_0x<HASH>` keys (`776922C4`, `EFFC402F`, `B019AE3E`) come from ACViewer screenshots of the options save; `Unused3` and `Unused7` are CRC32 matches of the `Unused<N>` series. [likely for the two]
- 103 names (CRC32 of the name equals the key; `Employment` is shown as `Property_0xF0559F48` by the viewer, likely) and 89 `Property_0x<HASH>` keys (nine in `AssassinSaveGameMetaDataTU9`, `215E537C`, 29 inside `AssassinSaveGameData` and 6 in `TU3`, `TU4` and `AssassinCommunitySaveData`, 1 in `AssassinQuestSaveData` and 9 in `TU8`, `NewGamePlus`, `DLC2`, `CustomLoadout`, `Vortex` and `StoryPackFakeQuest`, 34 in `UGCSaveData`, `UGCStoryInfoSaveData`, `UGCTU10SaveData` and `AssassinSaveGameDataDLCMythical`) come from ACViewer screenshots of the game save `2.save`. [confirmed]
- `6a2b7f24` (`SynchronizedRHPs`) is also a key in Origins saves; it is named there too, by the same CRC32 match [likely].
- The exe has no property name strings: `ACOdyssey.exe` holds about 9.6 thousand identifier strings and none matches an unnamed key.

## Open
- 7 distinct keys are unnamed over the nine saves (`acod <file> unknown`; 3 in the options save: `ce8bea16`, `6ef60c3c`, `ffbac3fc`; 3 are tiny value keys `00000016`, `00000019`, `0000002d`; 1 is `39b736b2`, the last top-level property of game saves). `63e0a367` (`ProceduralQuestOperatorWorldSpecificSaveData`), `1a66f6db` (`MetaAICageSaveData`) and `af0f6d29` (`CageState`) are named from the class hashes and property names ACViewer shows in the XML export of `7.save` (the CRC32 of each name equals the key) [confirmed]; `Property_0x3A23A542` (list in `FireComponentSaveData`) is named as ACViewer shows it. ACViewer opens the options save (`1.save`) and the game save `2.save` (AutoSave01); screenshots cover the header and all 25 objects, see `docs/FIELDS_ACOD.md`.
- Typed models for `CommunitySaveData`, `MetaAISaveDatas`, `AIObjectListSaveDatas`, `PersistentCharacterManagerSaveData`, `AdditionalSaveDatas` and the other objects not listed under "Typed models" in `docs/FIELDS_ACOD.md`.
- Two raw blobs in game saves: `PointOfInterestComponentsSaveData` (1.3 MB in `8.save`, 6 KB in `2.save`) and `ProceduralQuestManagerSaveData` (36 KB in `8.save`, 21 KB in `2.save`); the viewer shows `ProceduralQuestManagerSaveData` with `QuestGroupUniversalSaveData.QuestGroupSaveDatas` (264 entries), `ObjectHistorySaveData.Items` and `NextCombinationInstanceUniqueID`.
