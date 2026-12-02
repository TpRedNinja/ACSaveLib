# Assassin's Creed Shadows (PC) save format

Reader: `Games/Acsh/AcshSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream, typed models), typed models in `AcshHeader.cs` and `AcshModels.cs` (see `docs/FIELDS_ACSH.md`), CLI verb `acsh <file> summary|tree [depth] [name]|flat|unknown`.

## Files
- Seven saves read, from the game's Ubisoft `savegames\<account id>\1081` folder: `ACShadows[AutoSave01..05].save`, `ACShadows[ManualSave01].save`, `ACShadows[Options].save`. [confirmed]
- Plain header of `0x28` (40) bytes: u32 `0x24` | u32 `0` | 32 zero bytes. There is no title and no id text. [confirmed]

## Encryption
- From offset `0x28` to the end the data is XORed with a 16 byte key: byte `i` of the file uses `md5[(fileLength - i) mod 16]` (`XorTailCipher`), the Mirage and Valhalla layout. [confirmed]
- The key is the MD5 of the Ubisoft account id (the folder name under `savegames`, with hyphens) and is the same in all seven saves. [confirmed]
- The reader recovers the key from known plaintext and never fixes it in code: version `54`, magic `0x00FEDBAC`, the constant at `0x3C` (`71 18 01 AA 1D 7D 9F 91`) and the first container signature. One key position is not covered and is found by search, validated by decompressing and parsing every container. [confirmed]

## Stream and containers
- Decrypted: u32 `0x00FEDBAC` magic bytes `AC DB FE 00` at `0x28` | u32 version `54` at `0x2C` | container count at `0x30` | a word at `0x34` | constant at `0x3C` | first container at `0x4C`. [confirmed]
- Container: signature `33 AA FB 57 99 FA 04 10`, container version 3, codec 5 (Oodle Kraken), read by the managed decoder in `Compression/Kraken*.cs` with `ChunkContainer.ReadAll(..., allowStoredChunks: true)`. [confirmed]
- Container counts: 59 in each game save, 8 in the options save. [confirmed]
- Each decoded container is a property stream (CRC32 of the name = key) with items starting at offset 26 (`PropertyReader.Parse`, type `0x14` objects). [confirmed]
- The first container holds the header fields (`FileModifiedTime`, `Platform`, `BuildVersion`, `IsOptions`, `739fb386` object model descriptors, `World`, `TimePlayed`, `Playthrough`, `DLCDependencies`); the metadata and the game systems follow in the stream. [confirmed]
- A game save has 132 top-level items (142 in `AutoSave05`, built with build 15); the options save has 31. [confirmed]

## Names
- 395 keys are named by CRC32 of a name in `ACViewer/schema/AC_Shadows_1_1_10.schema` (the rows were not seen in ACViewer); with the names already shared with the other games 770 of the 921 distinct keys are named. [likely]
- Enum values are stored as U64: the low 32 bits are the index, the high 32 bits the CRC32 of the value name. This confirms QuestStatus 1 = InProgress (`ABD12953`), 2 = Completed (`B809DECD`), the quest `Revealed` value (`B704C6F0`, index 1) and location State 4 = Discovered (`9A721114`). [confirmed]
- By the same CRC32 of the high word: `Known` (`BB073106`, location State 2), `Unknown` (`629B9E5B`, territory ProgressState 1) and `Neutral` (`6B99DC6C`, allegiance 0). [likely]
- 5 keys are named from ACViewer screenshots of the options save `SaveGameFile`: `Descriptors` (`739fb386`, holds `ObjectModelDescriptors` and `References`), `Sound` (`394fec80`, in `BuildVersion`, 255923), `EntryNameCrc` (`42f781a2`, in the enum descriptors), `EnumDataDesc` (`52cfd584`, the element class of `Enums`) and `PropertyID` (`55345fc6`, likely; also the option id in the options `PropertyValues` entries); the CRC32 of each name equals the key. [confirmed]
- `Descriptors.ObjectModelDescriptors` lists the class and enum layout of the file: `Classes` (51 `ClassDataDesc` in the options save, stored as one raw blob that the reader does not parse), `Enums` (4: ids `0x1AD527CB`, `0x2DAD13E3`, `0xBEC21CFF`, `0xC024B29D` with 4, 27, 33 and 13 entries of `EntryNameCrc` and `Value`), `Signature`, `Version` 5, `FastLoadSerializerVersion` 7; the enum id is the CRC32 of the enum name (`Platform` = `0xC024B29D`). `References` lists `ClassReferences` (63) and `EnumReferences` (5) of `TargetTypeID`, `ReferrerClassID`, `ReferrerPropertyID`. Class ids are the CRC32 of the class name (`PropertyDataDesc` = `0x61AC490B`, `TypeDataDesc` = `0x1F4ECC03`). The class names and property names are empty in the save (`<Unknown>`). [confirmed]
- 8 keys are named from ACViewer screenshots of `AssassinQuestSaveData` in `ManualSave01`: `QuestStates` (`697788ac`, 231 `QuestState`), `ObjectiveStates` (`52079d4a`), `QuestObjectiveState` (`32591d3d`, element class), `AchievedOutcome` (`4f887805`, a `Handle<QuestOutcome>`; the viewer shows `0x000002392ACFA2A8` for the decoded 2444554642088), `QuestPhase` (`6c0e26f6`, enum, 1 = Revealed), `ResourceStates` (`5a899c0d`), `GlobalVariablesSaveData` (`3877c4f6`) and `SwitchStorySaveData` (`52491135`); the CRC32 of each name equals the key. The viewer also shows `QuestStatus` 1 = InProgress and `QuestObjectiveStatus` 1 = InProgress, 2 = Completed. [confirmed]
- 10 keys are named from ACViewer screenshots of `AssassinProgressionSaveData` in `ManualSave01`: `Gained` (`51ffa18a`, an `InventorySaveData` next to `Data` and `Loadout`), `MaxSpentSkillPoints` (`74e1abbb`), `NewlyUnlockedSkills` (`73a55f7d`), `InventoryTags` (`48f10673`, a `TagSet` of `TagIds`), `NextID` (`783b0bb8`) and `CurrentID` (`51621014`) in `MultiLoadoutProgressionSaveData`, and the element classes `MultiLoadoutSaveData` (`47bdefc0`), `SkillProgressionSaveData` (`4f46a9b0`), `LoadoutItemSaveData` (`52ee6a12`) and `InventoryItemInstanceSaveData` (`78b29320`); the CRC32 of each name equals the key. [confirmed]
- 129 distinct keys are unnamed; the list with an example path each is in `docs/FIELDS_ACSH.md`. No `ACShadows.exe` name strings were read (IDA was not reachable).
