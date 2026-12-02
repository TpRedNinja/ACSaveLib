using System;
using System.Collections.Generic;
using System.IO;
using AcSaveLib.Container;
using AcSaveLib.Crypto;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acv
{
    /// <summary>
    /// Assassin's Creed Valhalla (PC) save file (<c>ACV[AutoSave01].save</c>, <c>[ManualSave01]</c>, <c>[EpisodeSave01]</c>, <c>[Options]</c>).
    /// File -> XOR tail cipher (from byte 0x28, 16 byte key anchored to the end of the file) -> chunked containers (Oodle Kraken, stored chunks possible) -> CRC32-keyed property stream.
    /// The key is recovered from known plaintext (version 52, magic 0x00FEDBAC, one constant word, the first container signature and its container header);
    /// it is never fixed in code. Read-only.
    /// </summary>
    public sealed class AcvSaveFile
    {
        /// <summary>The first 0x28 bytes are plain: u32 0x24, u32 0, then a 32 character ASCII id at 0x08.</summary>
        public const int EncryptedStart = 0x28;
        public const int ContainersStart = EncryptedStart + 0x20;
        /// <summary>Property items start at offset 26 of a decoded container.</summary>
        public const int ItemsStart = 26;
        public const byte FormatVersion = 52;

        // Known plaintext. The words at 0x30, 0x34, 0x3C and 0x40 vary and only the first four bytes at 0x38 are constant; the first chunk marker (0 or 1) at 0x57 is the one
        // key position the known plaintext does not cover and is found by search.
        private static readonly (int Offset, byte[] Plaintext)[] KnownPieces =
        {
            (EncryptedStart, new byte[] { FormatVersion, 0, 0, 0, 0xAC, 0xDB, 0xFE, 0 }),
            (EncryptedStart + 0x10, new byte[] { 0x71, 0x18, 0x01, 0xAA }),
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
        public AcvHeader Header { get; private set; } = new();
        /// <summary>Typed game data of a game save; null for the options save.</summary>
        public AcvGameData? Game { get; private set; }
        /// <summary>Typed options of an options save; null otherwise.</summary>
        public AcvOptionsData? Options { get; private set; }

        public static AcvSaveFile Load(string path) => Parse(File.ReadAllBytes(path));

        public static AcvSaveFile Parse(byte[] file)
        {
            if (file.Length < ContainersStart + 24) throw new InvalidDataException("File too small to be a Valhalla save.");
            var r = new AcvSaveFile { HeaderId = System.Text.Encoding.ASCII.GetString(file, 8, 32) };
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
                throw new InvalidDataException("Not a Valhalla save: the stream does not start with version 52 and the magic 0x00FEDBAC.");
            r.Containers = containers!;
            foreach (var c in r.Containers)
            {
                var items = PropertyReader.Parse(c, ItemsStart, c.Length, false, true);
                r.ContainerRoots.Add(items); r.Root.AddRange(items);
            }
            r.Header = AcvHeader.From(r.Root);
            if (r.Header.IsOptions) r.Options = AcvOptionsData.From(r.Root);
            else r.Game = AcvGameData.From(r.Root);
            return r;
        }
    }
}
