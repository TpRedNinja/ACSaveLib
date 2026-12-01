using System;
using System.Collections.Generic;
using System.IO;
using AcSaveLib.Container;
using AcSaveLib.Crypto;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acm
{
    /// <summary>
    /// Assassin's Creed Mirage (PC) save file (<c>ACMirage[AutoSave01].save</c>, <c>[ManualSave01]</c>, <c>[Options]</c>, <c>[AccountSave01]</c>).
    /// File -> XOR tail cipher (from byte 0x28, 16 byte key anchored to the end of the file) -> chunked containers (Oodle Kraken, stored chunks possible) -> CRC32-keyed property stream.
    /// The key is recovered from known plaintext (version 52, magic 0x00FEDBAC, two constant words, the first container signature and its container header);
    /// it is never fixed in code. Read-only.
    /// </summary>
    public sealed class AcmSaveFile
    {
        /// <summary>The first 0x28 bytes are plain: u32 0x24, u32 0, then a 32 character ASCII id at 0x08.</summary>
        public const int EncryptedStart = 0x28;
        public const int ContainersStart = EncryptedStart + 0x20;
        /// <summary>Property items start at offset 26 of a decoded container.</summary>
        public const int ItemsStart = 26;
        public const byte FormatVersion = 52;

        // Known plaintext. The container count at 0x30 and the two words at 0x34 and 0x40 vary; the first chunk marker (0 or 1) at 0x57 is the one
        // key position the known plaintext does not cover and is found by search.
        private static readonly (int Offset, byte[] Plaintext)[] KnownPieces =
        {
            (EncryptedStart, new byte[] { FormatVersion, 0, 0, 0, 0xAC, 0xDB, 0xFE, 0 }),
            (EncryptedStart + 0x10, new byte[] { 0x71, 0x18, 0x01, 0xAA, 0x7F, 0x2C, 0xF2, 0xC4 }),
            (ContainersStart, new byte[] { 0x33, 0xAA, 0xFB, 0x57, 0x99, 0xFA, 0x04, 0x10, 0x03, 0x00, 0x05, 0x00, 0x00, 0x04, 0x00 }),
        };

        /// <summary>The 32 character ASCII id at 0x08 of the plain header.</summary>
        public string HeaderId { get; private set; } = "";
        /// <summary>The 16 byte XOR key recovered from this file.</summary>
        public byte[] Key { get; private set; } = Array.Empty<byte>();
        /// <summary>Decrypted but still compressed file bytes.</summary>
        public byte[] Decrypted { get; private set; } = Array.Empty<byte>();
        /// <summary>Decompressed containers in file order.</summary>
        public List<byte[]> Containers { get; private set; } = new();
        /// <summary>Property items of every container, in file order.</summary>
        public List<List<Node>> ContainerRoots { get; private set; } = new();
        /// <summary>Items of all containers, concatenated.</summary>
        public List<Node> Root { get; private set; } = new();
        /// <summary>Header fields (first container) and the save metadata.</summary>
        public AcmHeader Header { get; private set; } = new();
        /// <summary>Typed game data of a game save (and the replay data of the account save); null for the options save.</summary>
        public AcmGameData? Game { get; private set; }
        /// <summary>Typed options of an options save; null otherwise.</summary>
        public AcmOptionsData? Options { get; private set; }

        public static AcmSaveFile Load(string path) => Parse(File.ReadAllBytes(path));

        public static AcmSaveFile Parse(byte[] file)
        {
            if (file.Length < ContainersStart + 24) throw new InvalidDataException("File too small to be a Mirage save.");
            var r = new AcmSaveFile { HeaderId = System.Text.Encoding.ASCII.GetString(file, 8, 32) };
            List<byte[]>? containers = null;
            try
            {
                r.Key = XorTailCipher.RecoverKeyWithSearch(file, KnownPieces, 16, key =>
                {
                    try
                    {
                        var dec = XorTailCipher.Apply(file, EncryptedStart, key);
                        var list = ChunkContainer.ReadAll(dec, ContainersStart, allowStoredChunks: true);
                        if (list.Count < 1) return false;
                        foreach (var c in list) PropertyReader.Parse(c, ItemsStart, c.Length, false, true);
                        containers = list;
                        return true;
                    }
                    catch (Exception) { return false; }
                });
            }
            catch (ArgumentException e) { throw new InvalidDataException("Cannot recover the key: " + e.Message); }
            r.Decrypted = XorTailCipher.Apply(file, EncryptedStart, r.Key);
            if (r.Decrypted[EncryptedStart] != FormatVersion || BitConverter.ToUInt32(r.Decrypted, EncryptedStart + 4) != 0x00FEDBAC)
                throw new InvalidDataException("Not a Mirage save: the stream does not start with version 52 and the magic 0x00FEDBAC.");
            r.Containers = containers!;
            foreach (var c in r.Containers)
            {
                var items = PropertyReader.Parse(c, ItemsStart, c.Length, false, true);
                r.ContainerRoots.Add(items); r.Root.AddRange(items);
            }
            r.Header = AcmHeader.From(r.Root);
            if (r.Header.IsOptions) r.Options = AcmOptionsData.From(r.Root);
            else r.Game = AcmGameData.From(r.Root);
            return r;
        }
    }
}
