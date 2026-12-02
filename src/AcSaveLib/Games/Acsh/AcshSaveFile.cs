using System;
using System.Collections.Generic;
using System.IO;
using AcSaveLib.Container;
using AcSaveLib.Crypto;
using AcSaveLib.Stream;

namespace AcSaveLib.Games.Acsh
{
    /// <summary>
    /// Assassin's Creed Shadows (PC) save file (<c>ACShadows[AutoSave01].save</c>, <c>[ManualSave01]</c>, <c>[Options]</c>).
    /// File -> XOR tail cipher (from byte 0x28, 16 byte key anchored to the end of the file) -> chunked containers (Oodle Kraken) -> CRC32-keyed property stream.
    /// The key is recovered from known plaintext (the magic 0x00FEDBAC, version 54, two constant words and the first container signature);
    /// it is never fixed in code. Read-only.
    /// </summary>
    public sealed class AcshSaveFile
    {
        /// <summary>The first 0x28 bytes are plain: u32 0x24 and zeros.</summary>
        public const int EncryptedStart = 0x28;
        /// <summary>The first container signature sits at 0x4c (Mirage and Valhalla: 0x48).</summary>
        public const int ContainersStart = 0x4C;
        /// <summary>Property items start at offset 26 of a decoded container.</summary>
        public const int ItemsStart = 26;
        public const byte FormatVersion = 54;

        // Known plaintext. The magic comes first, then the version (Mirage and Valhalla: version first). The container count at 0x30 and
        // the word at 0x34 vary; the two constant words at 0x3c and the container signature cover every key position.
        private static readonly (int Offset, byte[] Plaintext)[] KnownPieces =
        {
            (EncryptedStart, new byte[] { 0xAC, 0xDB, 0xFE, 0, FormatVersion, 0, 0, 0 }),
            (0x3C, new byte[] { 0x71, 0x18, 0x01, 0xAA, 0x1D, 0x7D, 0x9F, 0x91 }),
            (ContainersStart, new byte[] { 0x33, 0xAA, 0xFB, 0x57, 0x99, 0xFA, 0x04, 0x10, 0x03, 0x00, 0x05, 0x00, 0x00, 0x04, 0x00 }),
        };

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

        /// <summary>Typed header (first container fields).</summary>
        public AcshHeader Header => AcshHeader.From(Root);

        public AcshQuestSystem Quests => AcshQuestSystem.From(new Props(Root));
        public AcshExploration Exploration => AcshExploration.From(new Props(Root));
        public AcshProgression Progression => AcshProgression.From(new Props(Root));
        /// <summary>Accomplishments, statistics, notoriety, season, smuggling and world logic completion (game saves).</summary>
        public AcshGameData GameData => AcshGameData.From(Root);
        /// <summary>Typed options (options save).</summary>
        public AcshOptionsData Options => AcshOptionsData.From(Root);

        public static AcshSaveFile Load(string path) => Parse(File.ReadAllBytes(path));

        public static AcshSaveFile Parse(byte[] file)
        {
            if (file.Length < ContainersStart + 24) throw new InvalidDataException("File too small to be a Shadows save.");
            var r = new AcshSaveFile();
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
            if (r.Decrypted[EncryptedStart + 4] != FormatVersion || BitConverter.ToUInt32(r.Decrypted, EncryptedStart) != 0x00FEDBAC)
                throw new InvalidDataException("Not a Shadows save: the stream does not start with the magic 0x00FEDBAC and version 54.");
            r.Containers = containers!;
            foreach (var c in r.Containers)
            {
                var items = PropertyReader.Parse(c, ItemsStart, c.Length, false, true);
                r.ContainerRoots.Add(items); r.Root.AddRange(items);
            }
            return r;
        }
    }
}
