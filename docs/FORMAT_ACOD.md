# Assassin's Creed Odyssey (PC) save format

Reader: `Games/Acod/AcodSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream, typed header), CLI verb `acod <file> summary|header|tree [depth] [name]|flat|unknown`. Typed game and options models are not written yet; the data is reachable through `tree` and `flat`.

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
- Each container is a property stream with items starting at offset 26. [confirmed]
- Game save container 0 (header) is 8597 bytes and the main data containers are 0.8 MB to 4.2 MB each.

## Header
- Items (ACViewer calls the object `SaveGameFile`): `FileModifiedTime`, `GameVersion`, `CodeChangelist`, `DataChangelist`, `SoundChangelist`, `IsOptions`, `DLCDependencies`, `DebugContext`, `DebugContextObject`, `MetaData`. Names and types confirmed in ACViewer on the options save.
- `FileModifiedTime` is Unix seconds in UTC and matches the time in the title in game saves; it is 0 in the options save. [confirmed]
- `GameVersion` is 34 in all game saves and 0 in the options save. [confirmed]
- `CodeChangelist`, `DataChangelist` and `SoundChangelist` are 0 in all nine saves. [confirmed]
- `DLCDependencies` is a list of 42 `SaveGameDLCDependency` objects in all nine saves: `DLCPackageID` (u32), `DLCName` (a `UIString` with `OasisLineID` and an empty `TempString`) and `DLCNameValue` (the English name). The first is package 3, line 2446794, "Legacy of the First Blade: Episode 1", as the viewer shows. [confirmed]
- `MetaData` is an `ObjectPtr<SaveGameMetaData>` that the viewer shows as NotValid in the options save; the stored value is 3 in the options save and 0 in game saves. [confirmed]

## Names
- 415 keys are named from `ACViewer/schema/ACD.schema` (the CRC32 of a name equals the key). [confirmed]
- 24 more are CRC32 matches of variants of schema names (a `SaveData`, `Data` or `Entry` ending added or dropped, plurals). [likely]
- 11 names and 3 `Property_0x<HASH>` keys (`776922C4`, `EFFC402F`, `B019AE3E`) come from ACViewer screenshots of the options save; `Unused3` and `Unused7` are CRC32 matches of the `Unused<N>` series. [likely for the two]
- The exe has no property name strings: `ACOdyssey.exe` holds about 9.6 thousand identifier strings and none matches an unnamed key.

## Open
- 183 distinct keys are unnamed over the nine saves (`acod <file> unknown`). ACViewer opens the options save (`1.save`); game saves have not been opened in it.
- Typed models for the game and options data (the header is typed).
- Three raw blobs in game saves: `PointOfInterestComponentsSaveData` (1.3 MB), `ProceduralQuestManagerSaveData` (36 KB) and `626cb350` (27 KB).
