using System;

namespace AcSaveLib.Crypto
{
    /// <summary>
    /// Repeating-key XOR whose key phase is anchored to the END of the file
    /// (key index = (i - fileLength) mod keyLength). Used by AC4 Black Flag saves.
    /// The key can be recovered from any known plaintext, so no per-user ID is needed for AC4.
    /// </summary>
    public static class XorTailCipher
    {
        /// <summary>Recovers the key from a known plaintext located at <paramref name="offset"/>.</summary>
        public static byte[] RecoverKey(byte[] file, int offset, byte[] knownPlaintext, int keyLength)
        {
            if (knownPlaintext.Length < keyLength) throw new ArgumentException("Known plaintext must cover a full key period.");
            if (offset + keyLength > file.Length) throw new ArgumentException("File too short.");
            var key = new byte[keyLength];
            for (int j = 0; j < keyLength; j++)
            {
                int idx = Mod(offset + j - file.Length, keyLength);
                key[idx] = (byte)(file[offset + j] ^ knownPlaintext[j]);
            }
            return key;
        }

        /// <summary>
        /// Recovers the key from several known plaintext pieces (each at its own file offset) when no single run covers a full key period.
        /// Every key position must be covered and pieces that overlap a position must agree.
        /// </summary>
        public static byte[] RecoverKey(byte[] file, (int Offset, byte[] Plaintext)[] pieces, int keyLength)
        {
            var key = new byte[keyLength];
            var known = new bool[keyLength];
            foreach (var (offset, plain) in pieces)
            {
                if (offset + plain.Length > file.Length) throw new ArgumentException("File too short.");
                for (int j = 0; j < plain.Length; j++)
                {
                    int idx = Mod(offset + j - file.Length, keyLength);
                    byte k = (byte)(file[offset + j] ^ plain[j]);
                    if (known[idx] && key[idx] != k) throw new ArgumentException("Known plaintext pieces disagree.");
                    key[idx] = k; known[idx] = true;
                }
            }
            for (int i = 0; i < keyLength; i++) if (!known[i]) throw new ArgumentException("Known plaintext does not cover the whole key.");
            return key;
        }

        /// <summary>
        /// Like <see cref="RecoverKey(byte[], (int, byte[])[], int)"/> but allows ONE key position to be left uncovered by the known plaintext:
        /// all 256 values are tried for it and the first one that <paramref name="validate"/> accepts is used (validate gets the full candidate key).
        /// </summary>
        public static byte[] RecoverKeyWithSearch(byte[] file, (int Offset, byte[] Plaintext)[] pieces, int keyLength, Func<byte[], bool> validate)
        {
            var key = new byte[keyLength];
            var known = new bool[keyLength];
            foreach (var (offset, plain) in pieces)
            {
                if (offset + plain.Length > file.Length) throw new ArgumentException("File too short.");
                for (int j = 0; j < plain.Length; j++)
                {
                    int idx = Mod(offset + j - file.Length, keyLength);
                    byte k = (byte)(file[offset + j] ^ plain[j]);
                    if (known[idx] && key[idx] != k) throw new ArgumentException("Known plaintext pieces disagree.");
                    key[idx] = k; known[idx] = true;
                }
            }
            int unknown = -1;
            for (int i = 0; i < keyLength; i++)
            {
                if (known[i]) continue;
                if (unknown >= 0) throw new ArgumentException("More than one key position is not covered by the known plaintext.");
                unknown = i;
            }
            if (unknown < 0) return validate(key) ? key : throw new ArgumentException("The recovered key was rejected.");
            for (int v = 0; v < 256; v++)
            {
                key[unknown] = (byte)v;
                if (validate(key)) return key;
            }
            throw new ArgumentException("No value for the uncovered key position was accepted.");
        }

        /// <summary>Returns a decrypted copy; bytes before <paramref name="start"/> are copied unchanged.</summary>
        public static byte[] Apply(byte[] file, int start, byte[] key)
        {
            var o = (byte[])file.Clone();
            for (int i = start; i < o.Length; i++)
                o[i] ^= key[Mod(i - o.Length, key.Length)];
            return o;
        }

        private static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
    }
}
