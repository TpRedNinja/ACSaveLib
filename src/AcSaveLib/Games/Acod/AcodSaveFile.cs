using System;
using System.Collections.Generic;
using System.IO;
using AcSaveLib.Container;
using AcSaveLib.Crypto;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acod
{
    /// <summary>
    /// Assassin's Creed Odyssey (PC) save file (title <c>ACOd[slot]-tm_...</c>).
    /// File -> XOR tail cipher (from byte 552, 16 byte key anchored to the end of the file) -> chunked LZO containers -> CRC32-keyed property stream.
    /// The key is recovered from known plaintext (version 49, magic 0x00FEDBAC, two constant header words, the first container signature and its container version);
    /// it is never fixed in code. Read-only.
    /// </summary>
    public sealed class AcodSaveFile
    {
        public const int EncryptedStart = 552;
        /// <summary>The UTF-16 title starts at 0x28; the 32 bytes before it hold an ASCII id.</summary>
        public const int TitleOffset = 0x28;
        /// <summary>Version, magic, container count and three more u32 values come before the first container signature.</summary>
        public const int ContainersStart = EncryptedStart + 28;
        /// <summary>Property items start at offset 26 of a decoded container.</summary>
        public const int ItemsStart = 26;
        public const byte FormatVersion = 49;

        // Known plaintext. The u32 at 560 is a small number (6 in an options save, 25 in game saves), so its upper three bytes are zero;
        // its low byte is the one key position the known plaintext does not cover and is found by search.
        private static readonly (int Offset, byte[] Plaintext)[] KnownPieces =
        {
            (EncryptedStart, new byte[] { FormatVersion, 0, 0, 0, 0xAC, 0xDB, 0xFE, 0 }),
            (EncryptedStart + 9, new byte[] { 0, 0, 0 }),
            (EncryptedStart + 12, new byte[] { 0x71, 0x18, 0x01, 0xAA, 0x12, 0x39, 0xE1, 0xF3 }),
            (ContainersStart, new byte[] { 0x33, 0xAA, 0xFB, 0x57, 0x99, 0xFA, 0x04, 0x10, 0x02, 0, 0, 0 }),
        };

        /// <summary>UTF-16 save title from the plaintext header (e.g. "ACOd[AutoSave01]-tm_2026_08_26_12_03_14").</summary>
        public string Title { get; private set; } = "";
        /// <summary>The 32 character ASCII id at 0x08 of the plaintext header.</summary>
        public string HeaderId { get; private set; } = "";
        /// <summary>The 16 byte XOR key recovered from this file.</summary>
        public byte[] Key { get; private set; } = Array.Empty<byte>();
        /// <summary>Decrypted but still compressed file bytes.</summary>
        public byte[] Decrypted { get; private set; } = Array.Empty<byte>();
        /// <summary>Decompressed containers in file order.</summary>
        public List<byte[]> Containers { get; private set; } = new();
        public byte[] HeaderStream => Containers[0];
        public AcodHeader Header { get; private set; } = new();
        /// <summary>Typed game data of a game save (empty for an options save).</summary>
        public AcodGameData Game { get; private set; } = new();
        /// <summary>Typed options of an options save (empty for a game save).</summary>
        public AcodOptionsData Options { get; private set; } = new();
        public bool IsOptions => Header.IsOptions;
        public List<Node> HeaderProperties { get; private set; } = new();
        /// <summary>Property items of every container after the header, in file order (index 0 is container 1).</summary>
        public List<List<Node>> ContainerRoots { get; private set; } = new();
        /// <summary>Items of all containers after the header, concatenated.</summary>
        public List<Node> Root { get; private set; } = new();

        public static AcodSaveFile Load(string path) => Parse(File.ReadAllBytes(path));

        public static AcodSaveFile Parse(byte[] file)
        {
            if (file.Length < ContainersStart + 24) throw new InvalidDataException("File too small to be an Odyssey save.");
            var r = new AcodSaveFile();
            r.Title = System.Text.Encoding.Unicode.GetString(file, TitleOffset, 0x200 - TitleOffset).Trim().TrimEnd((char)0).Trim();
            r.HeaderId = System.Text.Encoding.ASCII.GetString(file, 8, 32);
            List<byte[]>? containers = null;
            try
            {
                r.Key = XorTailCipher.RecoverKeyWithSearch(file, KnownPieces, 16, key =>
                {
                    try
                    {
                        var dec = XorTailCipher.Apply(file, EncryptedStart, key);
                        var list = ChunkContainer.ReadAll(dec, ContainersStart, allowStoredChunks: true);
                        if (list.Count < 2) return false;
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
                throw new InvalidDataException("Not an Odyssey save: the stream does not start with version 49 and the magic 0x00FEDBAC.");
            r.Containers = containers!;
            r.HeaderProperties = PropertyReader.Parse(r.HeaderStream, ItemsStart, r.HeaderStream.Length, false, true);
            for (int i = 1; i < r.Containers.Count; i++)
            {
                var items = PropertyReader.Parse(r.Containers[i], ItemsStart, r.Containers[i].Length, false, true);
                r.ContainerRoots.Add(items); r.Root.AddRange(items);
            }
            r.Header = AcodHeader.From(r.HeaderProperties);
            if (r.IsOptions) r.Options = AcodOptionsData.From(r.Root);
            else r.Game = AcodGameData.From(r.Root);
            return r;
        }
    }
}
