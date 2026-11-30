using System;
using System.Collections.Generic;
using System.IO;
using AcSaveLib.Container;
using AcSaveLib.Crypto;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Aco
{
    /// <summary>
    /// Assassin's Creed Origins (.save, PC). Layout is documented in docs/FORMAT_ACO.md.
    /// File -> XOR tail cipher (from byte 552, 16 byte key anchored to the end of the file) -> chunked LZO containers -> CRC32-keyed property stream.
    /// The key is recovered from known plaintext (version 44, magic 0x00FEDBAC, the first container signature and its container version); it is never fixed in code. Read-only.
    /// </summary>
    public sealed class AcoSaveFile
    {
        public const int EncryptedStart = 552;
        /// <summary>The UTF-16 title starts at 0x28; the 32 bytes before it hold an ASCII id.</summary>
        public const int TitleOffset = 0x28;
        /// <summary>The first container signature starts 20 bytes after the encrypted start: version, magic and three u32 values come before it.</summary>
        public const int ContainersStart = EncryptedStart + 20;
        /// <summary>Property items start at offset 26 of a decoded container.</summary>
        public const int ItemsStart = 26;
        public const byte FormatVersion = 44;

        // Known plaintext: version and magic at the start, then the container signature and the container version (2).
        private static readonly (int Offset, byte[] Plaintext)[] KnownPieces =
        {
            (EncryptedStart, new byte[] { FormatVersion, 0, 0, 0, 0xAC, 0xDB, 0xFE, 0 }),
            (ContainersStart, new byte[] { 0x33, 0xAA, 0xFB, 0x57, 0x99, 0xFA, 0x04, 0x10, 0x02, 0, 0, 0 }),
        };

        /// <summary>UTF-16 save title from the plaintext header (e.g. "AC4BF[0]-tm_2024_12_31_07_28_19").</summary>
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
        /// <summary>The last container.</summary>
        public AcoHeader Header { get; private set; } = new();
        /// <summary>Typed game data of a game save (empty for an options save).</summary>
        public AcoGameData Game { get; private set; } = new();
        /// <summary>Typed options of an options save (empty for a game save).</summary>
        public AcoOptionsData Options { get; private set; } = new();
        public bool IsOptions => Header.IsOptions;
        public byte[] Stream => Containers[Containers.Count - 1];
        public List<Node> HeaderProperties { get; private set; } = new();
        /// <summary>Property items of every container after the header, in file order (index 0 is container 1).</summary>
        public List<List<Node>> ContainerRoots { get; private set; } = new();
        /// <summary>Items of all containers after the header, concatenated.</summary>
        public List<Node> Root { get; private set; } = new();

        public static AcoSaveFile Load(string path) => Parse(File.ReadAllBytes(path));

        public static AcoSaveFile Parse(byte[] file)
        {
            if (file.Length < ContainersStart + 24) throw new InvalidDataException("File too small to be an Origins save.");
            var r = new AcoSaveFile();
            r.Title = System.Text.Encoding.Unicode.GetString(file, TitleOffset, 0x200 - TitleOffset).Trim().TrimEnd((char)0).Trim();
            r.HeaderId = System.Text.Encoding.ASCII.GetString(file, 8, 32);
            try { r.Key = XorTailCipher.RecoverKey(file, KnownPieces, 16); }
            catch (ArgumentException e) { throw new InvalidDataException("Cannot recover the key: " + e.Message); }
            r.Decrypted = XorTailCipher.Apply(file, EncryptedStart, r.Key);
            if (r.Decrypted[EncryptedStart] != FormatVersion || BitConverter.ToUInt32(r.Decrypted, EncryptedStart + 4) != 0x00FEDBAC)
                throw new InvalidDataException("Not an Origins save: the stream does not start with version 44 and the magic 0x00FEDBAC.");
            r.Containers = ChunkContainer.ReadAll(r.Decrypted, ContainersStart);
            if (r.Containers.Count < 2) throw new InvalidDataException("Expected a header container and a main container.");
            r.HeaderProperties = PropertyReader.Parse(r.HeaderStream, ItemsStart, r.HeaderStream.Length);
            for (int i = 1; i < r.Containers.Count; i++)
            {
                var items = PropertyReader.Parse(r.Containers[i], ItemsStart, r.Containers[i].Length);
                r.ContainerRoots.Add(items); r.Root.AddRange(items);
            }
            r.Header = AcoHeader.From(r.HeaderProperties);
            if (r.IsOptions) r.Options = AcoOptionsData.From(r.Root);
            else r.Game = AcoGameData.From(r.Root);
            return r;
        }
    }
}
