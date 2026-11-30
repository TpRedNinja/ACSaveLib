using System;

namespace AcSaveLib.Compression
{
    internal static partial class Kraken
    {
        private sealed class LzTable
        {
            public Slice Cmd, Lit;
            public int[] Offs = Array.Empty<int>(); public int[] Lens = Array.Empty<int>();
        }

        private static uint ReadDistance(KBitReader bits, uint v, bool backwards)
        {
            uint w, m, n, rv;
            if (v < 0xF0)
            {
                n = (v >> 4) + 4;
                w = Rotl(bits.Bits | 1, (int)n);
                bits.BitPos += (int)n;
                m = (2u << (int)n) - 1;
                bits.Bits = w & ~m;
                rv = ((w & m) << 4) + (v & 0xF) - 248;
            }
            else
            {
                n = v - 0xF0 + 4;
                w = Rotl(bits.Bits | 1, (int)n);
                bits.BitPos += (int)n;
                m = (2u << (int)n) - 1;
                bits.Bits = w & ~m;
                rv = 8322816 + ((w & m) << 12);
                if (backwards) bits.RefillBackwards(); else bits.Refill();
                rv += bits.Bits >> 20;
                bits.BitPos += 12;
                bits.Bits <<= 12;
            }
            if (backwards) bits.RefillBackwards(); else bits.Refill();
            return rv;
        }

        private static bool ReadLength(KBitReader bits, out uint v, bool backwards)
        {
            v = 0;
            if (bits.Bits == 0) return false;
            int n = KBitReader.CountLeadingZeros(bits.Bits);
            if (n > 12) return false;
            bits.BitPos += n; bits.Bits <<= n;
            if (backwards) bits.RefillBackwards(); else bits.Refill();
            n += 7;
            bits.BitPos += n;
            v = unchecked((bits.Bits >> (32 - n)) - 64);
            bits.Bits <<= n;
            if (backwards) bits.RefillBackwards(); else bits.Refill();
            return true;
        }

        private static uint ReadMoreThan24Bits(KBitReader bits, int n, bool backwards)
        {
            uint rv;
            if (n <= 24) rv = (uint)bits.ReadBitsNoRefillZero(n);
            else
            {
                rv = (uint)bits.ReadBitsNoRefill(24) << (n - 24);
                if (backwards) bits.RefillBackwards(); else bits.Refill();
                rv += (uint)bits.ReadBitsNoRefill(n - 24);
            }
            if (backwards) bits.RefillBackwards(); else bits.Refill();
            return rv;
        }

        private static bool UnpackOffsets(byte[] d, int src, int srcEnd, Slice packedOffs, Slice packedOffsExtra, int multiDistScale, Slice packedLen, int[] offsStream, int[] lenStream)
        {
            var bitsA = new KBitReader(d, src, srcEnd); bitsA.Refill();
            var bitsB = new KBitReader(d, src, src) { P = srcEnd }; bitsB.RefillBackwards();
            int u32LenStreamSize = 0, n;
            if (bitsB.Bits < 0x2000) return false;
            n = 31 - (31 - System.Numerics.BitOperations.LeadingZeroCount(bitsB.Bits));
            bitsB.BitPos += n; bitsB.Bits <<= n;
            bitsB.RefillBackwards();
            n++;
            u32LenStreamSize = (int)(bitsB.Bits >> (32 - n)) - 1;
            bitsB.BitPos += n; bitsB.Bits <<= n;
            bitsB.RefillBackwards();
            int oi = 0;
            int count = packedOffs.Len;
            if (multiDistScale == 0)
            {
                int pi = 0;
                while (pi != count)
                {
                    offsStream[oi++] = -(int)ReadDistance(bitsA, packedOffs.Data[packedOffs.Off + pi++], false);
                    if (pi == count) break;
                    offsStream[oi++] = -(int)ReadDistance(bitsB, packedOffs.Data[packedOffs.Off + pi++], true);
                }
            }
            else
            {
                int pi = 0;
                while (pi != count)
                {
                    uint cmd = packedOffs.Data[packedOffs.Off + pi++];
                    if ((cmd >> 3) > 26) return false;
                    uint offs = ((8 + (cmd & 7)) << (int)(cmd >> 3)) | ReadMoreThan24Bits(bitsA, (int)(cmd >> 3), false);
                    offsStream[oi++] = 8 - (int)offs;
                    if (pi == count) break;
                    cmd = packedOffs.Data[packedOffs.Off + pi++];
                    if ((cmd >> 3) > 26) return false;
                    offs = ((8 + (cmd & 7)) << (int)(cmd >> 3)) | ReadMoreThan24Bits(bitsB, (int)(cmd >> 3), true);
                    offsStream[oi++] = 8 - (int)offs;
                }
                if (multiDistScale != 1)
                    for (int i = 0; i < oi; i++) offsStream[i] = multiDistScale * offsStream[i] - packedOffsExtra.Data[packedOffsExtra.Off + i];
            }
            if (u32LenStreamSize > 512 || u32LenStreamSize < 0) return false;
            var u32 = new uint[512];
            int k;
            for (k = 0; k + 1 < u32LenStreamSize; k += 2)
            {
                if (!ReadLength(bitsA, out u32[k], false)) return false;
                if (!ReadLength(bitsB, out u32[k + 1], true)) return false;
            }
            if (k < u32LenStreamSize)
                if (!ReadLength(bitsA, out u32[k], false)) return false;
            bitsA.P -= (24 - bitsA.BitPos) >> 3;
            bitsB.P += (24 - bitsB.BitPos) >> 3;
            if (bitsA.P != bitsB.P) return false;
            int up = 0;
            for (int i = 0; i < packedLen.Len; i++)
            {
                uint v = packedLen.Data[packedLen.Off + i];
                if (v == 255) { if (up >= u32LenStreamSize) return false; v = u32[up++] + 255; }
                lenStream[i] = (int)v + 3;
            }
            return up == u32LenStreamSize;
        }

        private static bool ReadLzTable(int mode, byte[] d, int src, int srcEnd, byte[] dst, int dstPos, int dstSize, int offset, LzTable lz)
        {
            if (mode > 1) return false;
            if (srcEnd - src < 13) return false;
            if (offset == 0)
            {
                Buffer.BlockCopy(d, src, dst, dstPos, 8);
                src += 8;
            }
            if ((d[src] & 0x80) != 0) return false;
            int n = DecodeBytes(d, src, srcEnd, out lz.Lit, dstSize);
            if (n < 0) return false;
            src += n;
            n = DecodeBytes(d, src, srcEnd, out lz.Cmd, dstSize);
            if (n < 0) return false;
            src += n;
            if (srcEnd - src < 3) return false;
            int offsScaling = 0;
            Slice packedOffs, packedOffsExtra = default;
            if ((d[src] & 0x80) != 0)
            {
                offsScaling = d[src] - 127;
                src++;
                n = DecodeBytes(d, src, srcEnd, out packedOffs, lz.Cmd.Len);
                if (n < 0) return false;
                src += n;
                if (offsScaling != 1)
                {
                    n = DecodeBytes(d, src, srcEnd, out packedOffsExtra, packedOffs.Len);
                    if (n < 0 || packedOffsExtra.Len != packedOffs.Len) return false;
                    src += n;
                }
            }
            else
            {
                n = DecodeBytes(d, src, srcEnd, out packedOffs, lz.Cmd.Len);
                if (n < 0) return false;
                src += n;
            }
            n = DecodeBytes(d, src, srcEnd, out var packedLen, dstSize >> 2);
            if (n < 0) return false;
            src += n;
            lz.Offs = new int[packedOffs.Len + 1];
            lz.Lens = new int[packedLen.Len + 1];
            if (!UnpackOffsets(d, src, srcEnd, packedOffs, packedOffsExtra, offsScaling, packedLen, lz.Offs, lz.Lens)) return false;
            Array.Resize(ref lz.Offs, packedOffs.Len);
            Array.Resize(ref lz.Lens, packedLen.Len);
            return true;
        }

        /// <summary>Runs the literal/match commands. <paramref name="mode"/> 0 adds each literal to the byte at the last match offset, mode 1 copies literals as they are.</summary>
        private static bool ProcessLzRuns(int mode, byte[] dst, int dstStart, int dstPos, int dstEnd, LzTable lz)
        {
            var cmd = lz.Cmd; var lit = lz.Lit;
            int litPos = lit.Off, litEnd = lit.Off + lit.Len;
            int lenPos = 0, offsPos = 0;
            var recent = new int[7];
            recent[3] = -8; recent[4] = -8; recent[5] = -8;
            int lastOffset = -8;
            for (int ci = 0; ci < cmd.Len; ci++)
            {
                uint f = cmd.Data[cmd.Off + ci];
                int litlen = (int)(f & 3);
                int offsIndex = (int)(f >> 6);
                int matchlen = (int)((f >> 2) & 0xF);
                if (litlen == 3)
                {
                    if (lenPos >= lz.Lens.Length) return false;
                    litlen = lz.Lens[lenPos++];
                }
                recent[6] = offsPos < lz.Offs.Length ? lz.Offs[offsPos] : 0;
                if (litlen < 0 || litPos + litlen > litEnd || dstPos + litlen > dstEnd) return false;
                if (mode == 0)
                    for (int i = 0; i < litlen; i++) dst[dstPos + i] = (byte)(lit.Data[litPos + i] + dst[dstPos + i + lastOffset]);
                else Buffer.BlockCopy(lit.Data, litPos, dst, dstPos, litlen);
                dstPos += litlen; litPos += litlen;
                int offset = recent[offsIndex + 3];
                recent[offsIndex + 3] = recent[offsIndex + 2];
                recent[offsIndex + 2] = recent[offsIndex + 1];
                recent[offsIndex + 1] = recent[offsIndex + 0];
                recent[3] = offset;
                lastOffset = offset;
                if (offsIndex == 3) offsPos++;
                if (offset >= 0 || -(long)offset > dstPos - dstStart) return false;
                int copyFrom = dstPos + offset;
                if (matchlen != 15) matchlen += 2;
                else
                {
                    if (lenPos >= lz.Lens.Length) return false;
                    matchlen = 14 + lz.Lens[lenPos++];
                    if (matchlen < 0 || matchlen > dstEnd - dstPos) return false;
                }
                if (dstPos + matchlen > dstEnd) return false;
                for (int i = 0; i < matchlen; i++) dst[dstPos + i] = dst[copyFrom + i];
                dstPos += matchlen;
            }
            if (offsPos != lz.Offs.Length || lenPos != lz.Lens.Length) return false;
            int finalLen = dstEnd - dstPos;
            if (finalLen != litEnd - litPos) return false;
            if (mode == 0)
                for (int i = 0; i < finalLen; i++) dst[dstPos + i] = (byte)(lit.Data[litPos + i] + dst[dstPos + i + lastOffset]);
            else Buffer.BlockCopy(lit.Data, litPos, dst, dstPos, finalLen);
            return true;
        }

        private static int DecodeQuantum(byte[] dst, int dstPos, int dstEnd, int dstStart, byte[] d, int src, int srcEnd)
        {
            int srcIn = src;
            while (dstEnd - dstPos != 0)
            {
                int dstCount = dstEnd - dstPos;
                if (dstCount > 0x20000) dstCount = 0x20000;
                if (srcEnd - src < 4) return -1;
                int chunkhdr = d[src + 2] | d[src + 1] << 8 | d[src] << 16;
                int srcUsed;
                if ((chunkhdr & 0x800000) == 0)
                {
                    srcUsed = DecodeBytes(d, src, srcEnd, out var s, dstCount);
                    if (srcUsed < 0 || s.Len != dstCount) return -1;
                    Buffer.BlockCopy(s.Data, s.Off, dst, dstPos, dstCount);
                }
                else
                {
                    src += 3;
                    srcUsed = chunkhdr & 0x7FFFF;
                    int mode = (chunkhdr >> 19) & 0xF;
                    if (srcEnd - src < srcUsed) return -1;
                    if (srcUsed < dstCount)
                    {
                        var lz = new LzTable();
                        if (!ReadLzTable(mode, d, src, src + srcUsed, dst, dstPos, dstCount, dstPos - dstStart, lz)) return -1;
                        int runStart = dstPos + ((dstPos - dstStart) == 0 ? 8 : 0);
                        if (!ProcessLzRuns(mode, dst, dstStart, runStart, dstPos + dstCount, lz)) return -1;
                    }
                    else if (srcUsed > dstCount || mode != 0) return -1;
                    else Buffer.BlockCopy(d, src, dst, dstPos, dstCount);
                }
                src += srcUsed;
                dstPos += dstCount;
            }
            return src - srcIn;
        }

        /// <summary>Decompresses an Oodle Kraken buffer (decoder type 6) of exactly <paramref name="dstLen"/> output bytes.</summary>
        public static byte[] Decompress(byte[] d, int src, int srcLen, int dstLen)
        {
            var dst = new byte[dstLen + 64];
            int srcEnd = src + srcLen, offset = 0;
            bool uncompressed = false, useChecksums = false; int decoderType = 0;
            while (dstLen - offset != 0)
            {
                int srcIn = src;
                if ((offset & 0x3FFFF) == 0)
                {
                    int b = d[src];
                    if ((b & 0xF) != 0xC || ((b >> 4) & 3) != 0) throw new System.IO.InvalidDataException("Bad Oodle block header.");
                    uncompressed = ((b >> 6) & 1) != 0;
                    int b1 = d[src + 1];
                    decoderType = b1 & 0x7F; useChecksums = (b1 >> 7) != 0;
                    if (decoderType != 6) throw new NotSupportedException($"Oodle decoder type {decoderType} is not supported (only Kraken, 6).");
                    src += 2;
                }
                int left = Math.Min(0x40000, dstLen - offset);
                if (uncompressed)
                {
                    if (srcEnd - src < left) throw new System.IO.InvalidDataException("Truncated Oodle block.");
                    Buffer.BlockCopy(d, src, dst, offset, left);
                    src += left; offset += left; continue;
                }
                // quantum header
                uint v = (uint)((d[src] << 16) | (d[src + 1] << 8) | d[src + 2]);
                uint size = v & 0x3FFFF;
                uint compressedSize, checksum = 0;
                if (size != 0x3ffff)
                {
                    compressedSize = size + 1;
                    src += useChecksums ? 6 : 3;
                }
                else
                {
                    if ((v >> 18) != 1) throw new System.IO.InvalidDataException("Bad Oodle quantum header.");
                    checksum = d[src + 3]; compressedSize = 0; src += 4;
                }
                if (srcEnd - src < compressedSize) throw new System.IO.InvalidDataException("Truncated Oodle quantum.");
                if (compressedSize > left) throw new System.IO.InvalidDataException("Oodle quantum larger than its output.");
                if (compressedSize == 0) { Array.Fill(dst, (byte)checksum, offset, left); offset += left; continue; }
                if (compressedSize == left) { Buffer.BlockCopy(d, src, dst, offset, left); src += left; offset += left; continue; }
                int nUsed;
                try { nUsed = DecodeQuantum(dst, offset, offset + left, 0, d, src, src + (int)compressedSize); }
                catch (IndexOutOfRangeException) { throw new System.IO.InvalidDataException("Corrupt Oodle data."); }
                if (nUsed != compressedSize) throw new System.IO.InvalidDataException("Corrupt Oodle quantum.");
                src += nUsed; offset += left;
            }
            if (src != srcEnd) throw new System.IO.InvalidDataException("Oodle buffer has trailing bytes.");
            Array.Resize(ref dst, dstLen);
            return dst;
        }
    }
}
