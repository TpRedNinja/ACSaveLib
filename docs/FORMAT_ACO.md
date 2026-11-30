# Assassin's Creed Origins (PC) save format

Reader: `Games/Aco/AcoSaveFile.cs` (read-only: key recovery, decryption, decompression, property stream, typed header, game and options data), CLI verb `aco <file> summary|header|models|tree [depth] [name]|flat|unknown`. Fields are in `FIELDS_ACO.md`.

## Files
- Ten saves read, from two places: the game's Ubisoft `savegames\<account id>\4923` folder (`1.save` and `2.save`, `3.save` and `4.save`) and the owner's older Origins folder (`1.save`, `2.save`, `3.save`, `4.save`, `100% 1.save`, `100% 2.save`). [confirmed]
- `1.save` and `2.save` are options saves (header `SaveGameID` 8, `IsOptions` 1, titles `[8]` and `[58]`); `3.save`, `4.save`, `100% 1.save` and `100% 2.save` are game saves (titles `[0]` and `[50]`). A slot number plus 50 is a copy of the same save: the decoded property streams of slot 0 and slot 50 are identical. [confirmed on all five pairs]
- The title is UTF-16 at offset `0x28` and keeps the Unity prefix: `AC4BF[<slot>]-tm_<yyyy>_<mm>_<dd>_<hh>_<mm>_<ss>`. [confirmed]
- Plain header of `0x228` (552) bytes, the same as Unity and Syndicate: u32 `0x224` | u32 `0` | 32 ASCII characters at `0x08` | UTF-16 title from `0x28`. The 32 characters are the same in the saves of one folder written together and differ between the two folders. [confirmed]

## Encryption
- From offset 552 to the end the data is XORed with a 16 byte key: byte `i` uses `key[(i - fileLength) mod 16]` (`XorTailCipher`, as in Black Flag, Unity and Syndicate). [confirmed]
- The key is the MD5 of the Ubisoft account id string (lowercase, dashed GUID text, the folder name under `savegames`) with `key[i] = md5[(16 - i) mod 16]`. The key recovered from all ten saves equals this derivation for the owner's account id, so both folders belong to the same account. [confirmed]
- The reader recovers the key from known plaintext (version `44`, magic `0x00FEDBAC`, then the container signature and the container version `02 00 00 00`) and never fixes it in code. [confirmed]

## Stream and containers
- Decrypted, the stream is: u32 version `44` | u32 `0x00FEDBAC` | three u32 values | first container at 572. [confirmed]
- Containers are chunked LZO1x (chunk size 32768) with the Black Flag layout (`ChunkContainer`), container version `2` as in Syndicate. Every block of the ten saves decodes to its stated size. [confirmed]
- Every save has 4 containers. Game saves: header (341 bytes), the game data (about 1 MB), a 6935 byte container (`ContextID`, then `c9ec43cc` and `38d8e61e`) and a 167 byte container (`ContextID`, `d848b335`). Options saves: header, the profile container (`PlayerOptionsSaveData`, `4fd5e2b9`, `AccomplishmentManagerData`, `OnlineProfileSaveData`), a container with `SinglePlayerOptionsSaveData` and a last container with a second `PlayerOptionsSaveData` of unnamed keys. [confirmed]
- Each container is a property stream with items starting at offset 26 (`PropertyReader`), as in Unity. [confirmed]

## Header
- Items: `Version` (44), `MagicNumber` (`0x00FEDBAC`), `DLCPackagesBits`, `CodeChangelist`, `SaveGameID`, `IsOptions`, `TimePlayed`, `PlayerLevel`, `SaveGameDate`, plus `IsBoosted` (`ff94fb9f`) and unnamed keys `3154b4b9`, `5004b713`, `69dfde03`, `509c70d2`, `00000019`. [confirmed]
- `DLCPackagesBits` is `0x2200000` in all ten saves. `CodeChangelist` is 6896179 in the older folder and 8722302 in the `4923` folder (game patch level). `SaveGameDate` is Unix seconds in UTC and matches the title time. [confirmed]
- Options saves have `SaveGameID` 8, `IsOptions` 1 and `PlayerLevel`, `TimePlayed` and `SaveGameDate` of 0. [confirmed]
- `PlayerLevel` is 49 in `100% 1.save` and 42 in the other game saves. Not yet compared with the level the game shows. [guess]

## Open
- 58 distinct keys are unnamed over the ten saves (`aco <file> unknown`): 50 in a game save and 9 in an options save. ACViewer screenshots exist for the options save and the top level of one game save (`4923/3.save`); 7 options keys were named from them (confirmed) and 10 keys are `Property_0x` in the viewer (3 in the header, 7 in the game data).
- The key derivation function and the container writer in `ACOrigins.exe` have not been looked at; the IDA database has the module loaded. Property names are not stored as strings in the exe.
