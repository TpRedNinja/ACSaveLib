# Assassin's Creed IV Black Flag Resynced (PC) save format

Reader: `Games/Acbfr/AcbfrSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream; no typed models yet), CLI verb `acbfr <file> summary|tree [depth] [name]|flat|unknown`.

## Files
- 17 saves read, from the game's Ubisoft `savegames\<account id>\66088` folder: `ACBlackFlag[AutoSave01..10].save`, `ACBlackFlag[ManualSave01..06].save`, `ACBlackFlag[Options].save`. [confirmed]
- Plain header of `0x28` (40) bytes: u32 `0x24` | u32 `0` | 32 ASCII hex characters (an id that differs between saves, shared by some). [confirmed]

## Encryption
- From offset `0x28` to the end the data is XORed with a 16 byte key: byte `i` of the file uses `md5[(fileLength - i) mod 16]` (`XorTailCipher`). [confirmed]
- The key is the MD5 of the Ubisoft account id (the folder name under `savegames`, with hyphens) and is the same in all 17 saves. [confirmed]
- The reader recovers the key from known plaintext and never fixes it in code: magic `0x00FEDBAC` with version `54`, the constant at `0x3C` (`71 18 01 AA 85 37 C1 DF`) and the first container signature. [confirmed]

## Stream and containers
- Decrypted: magic `AC DB FE 00` at `0x28` | u32 version `54` at `0x2C` | container count at `0x30` | a word at `0x34` | constant at `0x3C` | first container at `0x4C`. [confirmed]
- Container: signature `33 AA FB 57 99 FA 04 10`, container version 3, codec 5 (Oodle Kraken), read by the managed decoder with `ChunkContainer.ReadAll(..., allowStoredChunks: true)`. [confirmed]
- Container counts: 52 in each game save, 8 in the options save. [confirmed]
- Each decoded container is a property stream (CRC32 of the name = key) with items starting at offset 26. [confirmed]
- A game save has 114 top-level items (115 in `AutoSave04`), the options save has 31. [confirmed]

## Names
- 105 keys are named by CRC32 of a name in `ACViewer/schema/AC_BF_Resync_1_0_7.schema` (the rows were not seen in ACViewer). [likely]
- 25 keys are named by CRC32 of class name strings in `ACBlackFlag.exe` (`FortSaveData`, `KenwayFleetSaveData`, `KenwayFleetSectorSaveData`, `ConditionalEventSaveData`, `HarpooningSaveData`, `TemperamentGameSaveData`, `CrewRoleGameSaveData`, `CrewSpawnRecordSaveData`, `RestrictedSaveData` and 16 more; the exe holds class names, not field names). [likely]
- 31 keys are named from the `PropertyName` rows and 66 keys from the `PropertyID` rows (shown as `Property_0x`) of the ACViewer XML exports of `ManualSave06` (`ItemIDs`, `RootData`, `OperatorSaveData`, `EventNodeID`, `WorldSaveEntries`, `LocationEntries`, `ShipSlotData`, `MapReport`, `FortSaveDatas`, `CabinPosition`, `BindingID` and 20 more). [confirmed]
- 5 keys are named by CRC32 of word combinations of schema words: `IsLocal` (`4d7cc04a`) and `Transform` (`f543030e`) in `SpawnStrategySaveData` records, `IsDestroyed` (`6498ec2e`), `MaxHealth` (`72a64911`) and `PreviousHealth` (`65d24b36`) in item `AttributesSaveData` (the two health values are equal, 1163575296, in the saves read). [guess]
- 19 distinct property keys and 7 tiny value keys (`00000016`, `00000019`, `0000001a`, `0000001d`, `0000001e`, `00000025`, `0000002d`) are unnamed over the 17 saves; none of them matches a name in any schema in the ACViewer `schema` folder or a string in `ACBlackFlag.exe`; the keys left sit inside objects the XML exports of `ManualSave06` list only as `Property_0x` parents or not at all (item `AttributesSaveData`, `HarpooningSaveDatas`, `FogOfWarDatas`, `EntityContainer`, `Modificators`, `ResourceContainer`, `ItemsSaveData/State`). [confirmed]

## Unnamed keys by save
- `AutoSave01` holds 15 of the 19 (`192e5235`, `22338f32`, `4567c998`, `4b09fdb4`, `638bd5fc`, `63e47fe1`, `718ac147`, `82347357`, `995256b1`, `a43c9d33`, `caa15471`, `cabeff46`, `d4c775c5`, `e4c28566`, `ebc3b40f`). [confirmed]
- `AutoSave04` alone holds `3e87a2c7`, `427f9f0f` and `8ecfcceb`; the options save alone holds `fe5efc6c`. [confirmed]
- `ManualSave06` holds none of the 19 (the 10 widespread ones are in `ManualSave01` and in most autosaves). [confirmed]
