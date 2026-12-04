# Assassin's Creed Rogue (PC) save format

## Files
- Game saves (`3.save` to `8.save` in the Ubisoft savegames folder `...\savegames\<account id>\934`) and profile saves (`1.save`, `2.save`) share one layout; the profile saves are about 3 KB. [confirmed]
- The title is UTF-16 at offset 4 and is built as `ACC[<slot>]-pr_<id>-tm_<yyyy_mm_dd hh:mm:ss>` (function `Save_MakeTitle`, `0x14000B560` in `ACC.exe`). [confirmed]
- The first 552 bytes (0x228) are plain (title and padding); the rest is encrypted. [confirmed]

## Encryption
- The file is XORed from offset 552 to the end with a 16 byte key, indexed by the number of bytes remaining: byte `i` uses `key[(fileLength - i) & 0xF]`. [confirmed]
- This is the same cipher as AC4 (`XorTailCipher`) with the key listed in the opposite order (AC4 code indexes `key[(i - fileLength) mod 16]`). [confirmed]
- The decrypted data starts at 552 with version `0x24` (36; Black Flag is 35), magic `0x00FEDBAC` and 8 zero bytes, so the key can be recovered from known plaintext like AC4. [confirmed]
- The save code is `Save_ReadSlot` (`0x1400199D0`) and `Save_WriteSlot` (`0x1400195A0`); both XOR the whole buffer with the 16 bytes at `this+100`. [confirmed]

## The game key
- The key is the MD5 of the first Uplay CD key string with a leading `ORBIT` removed (`Save_GetUplayCdKeys` `0x14001EDB0` builds the string, `Save_MakeKeyFromCdKey` `0x14000B4D0` hashes it and stores the 16 bytes at `this+100`). [confirmed]
- In all 8 saves tested the key is the MD5 of the empty string: `d41d8cd98f00b204e9800998ecf8427e`, used with the index above. The saves come from two sources: the owner's Ubisoft savegames folder and a downloaded save pack. [confirmed]
- The first CD key string is therefore empty (or only `ORBIT`) for these saves. [likely]
- Saves from an account that returns a real CD key would use a different key; the library must recover the key from the known plaintext, not hard-code it. [likely]

## Header and container
- Decrypted offset 576 starts the first chunk container with the same layout as AC4 (`33 aa fb 57 99 fa 04 10 01 00 00 00 ...`). [confirmed]
- The containers decompress with the AC4 codec (LZO1x). Reader: `Games/Acrogue/AcrogueSaveFile.cs` (C#, read-only, recovers the key for version 36 from known plaintext), CLI verb `acrogue` (`summary|models|header|tree|flat|unknown`). [confirmed]
- Rogue has its own models (`RogueModels.cs`, `RogueFieldModels.cs`, `RogueMissionModels.cs`, `RoguePlayerProgressionModels.cs`); the same names as Black Flag are used. Rogue game saves fill: narrative and side missions, accomplishments, stats, animus database, map icons, messages, fleet and player progression are filled. [confirmed]
- The `100% file - 2.save` of the save pack reads 69 of 69 narrative missions completed and 268 of 312 side missions completed. [likely]
- Unknown keys (no name in `names.txt`): 4 in profile saves, 0 in game saves; 12 keys are named from the `ACC` and `AC4` schema files of ACViewer's folder (the CRC32 of the name equals the key), among them `cd986d96` HelpType and `c3a87f61` ResourceId. [confirmed]

## Profile saves
- Profile and options saves (`1.save`, `2.save`) have three containers: the header, a global profile container (`ContextID`, `PlayerOptionsSaveData`, `AccomplishmentManagerData`) and a last container (`ContextID`, `SinglePlayerOptionsSaveData`). [confirmed]
- The Rogue reader takes the last container as the main stream (`Stream`), so for profile saves it shows `SinglePlayerOptionsSaveData`; the global profile container is `ProfileRoot`. [confirmed]
- ACViewer shows the global profile container with the names listed in `names.txt` under the Rogue profile section; it does not show the last container. [confirmed]

## Header
- The header properties start at offset 26 of the header container (the main stream's offset), after the root header. [confirmed]
- `SaveGameName` (header) is a type 0x1A string (u32 length, ASCII characters, 0 byte): "Test" in the test saves, "Abstergo", "Options" in an options save; read with `Props.AnsiString`. [confirmed]
- `0x510BDEDB` (header, U32) is 1 in all 5 game saves tested (including the 100% save) and 0 in the 3 profile and options saves; Black Flag and Freedom Cry headers do not have it. [confirmed]
- The meaning of `0x510BDEDB` is not known. [guess]
- `0x1C011834` is in the header (1048575 in the 100% save, 524288 in an early game save per ACViewer, 0 in options saves) and `0xB4D48994` is also in the header (0 in the 100% save); neither has a name. [confirmed]
