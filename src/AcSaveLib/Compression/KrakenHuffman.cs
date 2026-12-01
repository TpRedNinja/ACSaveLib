using System;

namespace AcSaveLib.Compression
{
    // Managed port of the Kraken (Oodle) entropy decoders, translated from the open-source "ooz" decompressor by powzix (https://github.com/powzix/ooz).
    // Only the Kraken decoder (decoder type 6) is implemented. Arrays are bounds-checked; reads past the end of the input yield zero bits like the original's padded buffers.
    internal sealed class KBitReader
    {
        public byte[] D; public int P, PEnd; public uint Bits; public int BitPos;
        public KBitReader(byte[] d, int p, int pEnd) { D = d; P = p; PEnd = pEnd; Bits = 0; BitPos = 24; }

        public void Refill()
        {
            while (BitPos > 0)
            {
                Bits |= (uint)(P < PEnd ? D[P] : 0) << BitPos;
                BitPos -= 8; P++;
            }
        }
        /// <summary>Refill for a reader that walks backwards: <c>PEnd</c> is then the lowest readable index.</summary>
        public void RefillBackwards()
        {
            while (BitPos > 0)
            {
                P--;
                Bits |= (uint)(P >= PEnd && P < D.Length ? D[P] : 0) << BitPos;
                BitPos -= 8;
            }
        }
        public int ReadBit() { Refill(); return ReadBitNoRefill(); }
        public int ReadBitNoRefill() { int r = (int)(Bits >> 31); Bits <<= 1; BitPos += 1; return r; }
        public int ReadBitsNoRefill(int n) { int r = (int)(Bits >> (32 - n)); Bits <<= n; BitPos += n; return r; }
        public int ReadBitsNoRefillZero(int n) { int r = (int)(Bits >> 1 >> (31 - n)); Bits <<= n; BitPos += n; return r; }
        public static int CountLeadingZeros(uint v) => v == 0 ? 32 : System.Numerics.BitOperations.LeadingZeroCount(v);
    }

    internal static partial class Kraken
    {
        private sealed class HuffReader
        {
            public byte[] D = Array.Empty<byte>();
            public int Output, OutputEnd;
            public byte[] Out = Array.Empty<byte>();
            public int Src, SrcMid, SrcEnd, SrcMidOrg;
            public int SrcBitpos, SrcMidBitpos, SrcEndBitpos;
            public uint SrcBits, SrcMidBits, SrcEndBits;
        }

        private static uint U32(byte[] d, int p)
        {
            if (p >= 0 && p + 4 <= d.Length) return BitConverter.ToUInt32(d, p);
            uint v = 0;
            for (int i = 3; i >= 0; i--) v = (v << 8) | (p + i >= 0 && p + i < d.Length ? d[p + i] : (uint)0);
            return v;
        }
        private static uint U32BE(byte[] d, int p)
        {
            uint v = 0;
            for (int i = 0; i < 4; i++) v = (v << 8) | (p + i >= 0 && p + i < d.Length ? d[p + i] : (uint)0);
            return v;
        }
        private static uint U16(byte[] d, int p) => (uint)((p >= 0 && p < d.Length ? d[p] : 0) | ((p + 1 >= 0 && p + 1 < d.Length ? d[p + 1] : 0) << 8));
        private static uint U16BE(byte[] d, int p) { uint v = U16(d, p); return ((v >> 8) | (v << 8)) & 0xFFFF; }
        private static byte B(byte[] d, int p) => p >= 0 && p < d.Length ? d[p] : (byte)0;

        private static int Rev11(int i) { int r = 0; for (int b = 0; b < 11; b++) if ((i >> b & 1) != 0) r |= 1 << (10 - b); return r; }
        private static readonly int[] Rev11Table = BuildRev11();
        private static int[] BuildRev11() { var t = new int[2048]; for (int i = 0; i < 2048; i++) t[i] = Rev11(i); return t; }

        private static bool DecodeBytesCore(HuffReader hr, byte[] revLen, byte[] revSym)
        {
            var d = hr.D;
            int src = hr.Src; uint srcBits = hr.SrcBits; int srcBitpos = hr.SrcBitpos;
            int srcMid = hr.SrcMid; uint srcMidBits = hr.SrcMidBits; int srcMidBitpos = hr.SrcMidBitpos;
            int srcEnd = hr.SrcEnd; uint srcEndBits = hr.SrcEndBits; int srcEndBitpos = hr.SrcEndBitpos;
            int k, n;
            var o = hr.Out; int dst = hr.Output, dstEnd = hr.OutputEnd;
            if (src > srcMid) return false;
            if (hr.SrcEnd - srcMid >= 4 && dstEnd - dst >= 6)
            {
                dstEnd -= 5; srcEnd -= 4;
                while (dst < dstEnd && src <= srcMid && srcMid <= srcEnd)
                {
                    srcBits |= U32(d, src) << srcBitpos;
                    src += (31 - srcBitpos) >> 3;
                    srcEndBits |= U32BE(d, srcEnd) << srcEndBitpos;
                    srcEnd -= (31 - srcEndBitpos) >> 3;
                    srcMidBits |= U32(d, srcMid) << srcMidBitpos;
                    srcMid += (31 - srcMidBitpos) >> 3;
                    srcBitpos |= 0x18; srcEndBitpos |= 0x18; srcMidBitpos |= 0x18;
                    k = (int)(srcBits & 0x7FF); n = revLen[k]; srcBits >>= n; srcBitpos -= n; o[dst] = revSym[k];
                    k = (int)(srcEndBits & 0x7FF); n = revLen[k]; srcEndBits >>= n; srcEndBitpos -= n; o[dst + 1] = revSym[k];
                    k = (int)(srcMidBits & 0x7FF); n = revLen[k]; srcMidBits >>= n; srcMidBitpos -= n; o[dst + 2] = revSym[k];
                    k = (int)(srcBits & 0x7FF); n = revLen[k]; srcBits >>= n; srcBitpos -= n; o[dst + 3] = revSym[k];
                    k = (int)(srcEndBits & 0x7FF); n = revLen[k]; srcEndBits >>= n; srcEndBitpos -= n; o[dst + 4] = revSym[k];
                    k = (int)(srcMidBits & 0x7FF); n = revLen[k]; srcMidBits >>= n; srcMidBitpos -= n; o[dst + 5] = revSym[k];
                    dst += 6;
                }
                dstEnd += 5;
                src -= srcBitpos >> 3; srcBitpos &= 7;
                srcEnd += 4 + (srcEndBitpos >> 3); srcEndBitpos &= 7;
                srcMid -= srcMidBitpos >> 3; srcMidBitpos &= 7;
            }
            for (; ; )
            {
                if (dst >= dstEnd) break;
                if (srcMid - src <= 1)
                {
                    if (srcMid - src == 1) srcBits |= (uint)B(d, src) << srcBitpos;
                }
                else srcBits |= U16(d, src) << srcBitpos;
                k = (int)(srcBits & 0x7FF); n = revLen[k];
                srcBitpos -= n; srcBits >>= n;
                o[dst++] = revSym[k];
                src += (7 - srcBitpos) >> 3; srcBitpos &= 7;
                if (dst < dstEnd)
                {
                    if (srcEnd - srcMid <= 1)
                    {
                        if (srcEnd - srcMid == 1)
                        {
                            srcEndBits |= (uint)B(d, srcMid) << srcEndBitpos;
                            srcMidBits |= (uint)B(d, srcMid) << srcMidBitpos;
                        }
                    }
                    else
                    {
                        srcEndBits |= U16BE(d, srcEnd - 2) << srcEndBitpos;
                        srcMidBits |= U16(d, srcMid) << srcMidBitpos;
                    }
                    n = revLen[srcEndBits & 0x7FF];
                    o[dst++] = revSym[srcEndBits & 0x7FF];
                    srcEndBitpos -= n; srcEndBits >>= n;
                    srcEnd -= (7 - srcEndBitpos) >> 3; srcEndBitpos &= 7;
                    if (dst < dstEnd)
                    {
                        n = revLen[srcMidBits & 0x7FF];
                        o[dst++] = revSym[srcMidBits & 0x7FF];
                        srcMidBitpos -= n; srcMidBits >>= n;
                        srcMid += (7 - srcMidBitpos) >> 3; srcMidBitpos &= 7;
                    }
                }
                if (src > srcMid || srcMid > srcEnd) return false;
            }
            if (src != hr.SrcMidOrg || srcEnd != srcMid) return false;
            return true;
        }

        private static int ReadCodeLengthsOld(KBitReader bits, byte[] syms, uint[] codePrefix)
        {
            if (bits.ReadBitNoRefill() != 0)
            {
                int n, sym = 0, codelen, numSymbols = 0, avgBitsX4 = 32;
                int forcedBits = bits.ReadBitsNoRefill(2);
                uint thres = 1u << (31 - (int)(20u >> forcedBits));
                bool skipFirst = bits.ReadBit() != 0;
                do
                {
                    if (!skipFirst)
                    {
                        if ((bits.Bits & 0xff000000) == 0) return -1;
                        sym += bits.ReadBitsNoRefill(2 * (KBitReader.CountLeadingZeros(bits.Bits) + 1)) - 2 + 1;
                        if (sym >= 256) break;
                    }
                    skipFirst = false;
                    bits.Refill();
                    if ((bits.Bits & 0xff000000) == 0) return -1;
                    n = bits.ReadBitsNoRefill(2 * (KBitReader.CountLeadingZeros(bits.Bits) + 1)) - 2 + 1;
                    if (sym + n > 256) return -1;
                    bits.Refill();
                    numSymbols += n;
                    do
                    {
                        if (bits.Bits < thres) return -1;
                        int lz = KBitReader.CountLeadingZeros(bits.Bits);
                        int v = bits.ReadBitsNoRefill(lz + forcedBits + 1) + ((lz - 1) << forcedBits);
                        codelen = (-(v & 1) ^ (v >> 1)) + ((avgBitsX4 + 2) >> 2);
                        if (codelen < 1 || codelen > 11) return -1;
                        avgBitsX4 = codelen + ((3 * avgBitsX4 + 2) >> 2);
                        bits.Refill();
                        syms[codePrefix[codelen]++] = (byte)sym++;
                    } while (--n != 0);
                } while (sym != 256);
                return (sym == 256) && (numSymbols >= 2) ? numSymbols : -1;
            }
            else
            {
                int numSymbols = bits.ReadBitsNoRefill(8);
                if (numSymbols == 0) return -1;
                if (numSymbols == 1) syms[0] = (byte)bits.ReadBitsNoRefill(8);
                else
                {
                    int codelenBits = bits.ReadBitsNoRefill(3);
                    if (codelenBits > 4) return -1;
                    for (int i = 0; i < numSymbols; i++)
                    {
                        bits.Refill();
                        int sym = bits.ReadBitsNoRefill(8);
                        int codelen = bits.ReadBitsNoRefillZero(codelenBits) + 1;
                        if (codelen > 11) return -1;
                        syms[codePrefix[codelen]++] = (byte)sym;
                    }
                }
                return numSymbols;
            }
        }

        private static int ReadFluff(KBitReader bits, int numSymbols)
        {
            if (numSymbols == 256) return 0;
            int x = 257 - numSymbols;
            if (x > numSymbols) x = numSymbols;
            x *= 2;
            int y = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)(x - 1)) + 1;
            uint v = bits.Bits >> (32 - y);
            uint z = (uint)((1 << y) - x);
            if ((v >> 1) >= z) { bits.Bits <<= y; bits.BitPos += y; return (int)(v - z); }
            bits.Bits <<= (y - 1); bits.BitPos += (y - 1);
            return (int)(v >> 1);
        }

        private static readonly uint[] RiceValue =
        {
            0x80000000, 0x00000007, 0x10000006, 0x00000006, 0x20000005, 0x00000105, 0x10000005, 0x00000005,
            0x30000004, 0x00000204, 0x10000104, 0x00000104, 0x20000004, 0x00010004, 0x10000004, 0x00000004,
            0x40000003, 0x00000303, 0x10000203, 0x00000203, 0x20000103, 0x00010103, 0x10000103, 0x00000103,
            0x30000003, 0x00020003, 0x10010003, 0x00010003, 0x20000003, 0x01000003, 0x10000003, 0x00000003,
            0x50000002, 0x00000402, 0x10000302, 0x00000302, 0x20000202, 0x00010202, 0x10000202, 0x00000202,
            0x30000102, 0x00020102, 0x10010102, 0x00010102, 0x20000102, 0x01000102, 0x10000102, 0x00000102,
            0x40000002, 0x00030002, 0x10020002, 0x00020002, 0x20010002, 0x01010002, 0x10010002, 0x00010002,
            0x30000002, 0x02000002, 0x11000002, 0x01000002, 0x20000002, 0x00000012, 0x10000002, 0x00000002,
            0x60000001, 0x00000501, 0x10000401, 0x00000401, 0x20000301, 0x00010301, 0x10000301, 0x00000301,
            0x30000201, 0x00020201, 0x10010201, 0x00010201, 0x20000201, 0x01000201, 0x10000201, 0x00000201,
            0x40000101, 0x00030101, 0x10020101, 0x00020101, 0x20010101, 0x01010101, 0x10010101, 0x00010101,
            0x30000101, 0x02000101, 0x11000101, 0x01000101, 0x20000101, 0x00000111, 0x10000101, 0x00000101,
            0x50000001, 0x00040001, 0x10030001, 0x00030001, 0x20020001, 0x01020001, 0x10020001, 0x00020001,
            0x30010001, 0x02010001, 0x11010001, 0x01010001, 0x20010001, 0x00010011, 0x10010001, 0x00010001,
            0x40000001, 0x03000001, 0x12000001, 0x02000001, 0x21000001, 0x01000011, 0x11000001, 0x01000001,
            0x30000001, 0x00000021, 0x10000011, 0x00000011, 0x20000001, 0x00001001, 0x10000001, 0x00000001,
            0x70000000, 0x00000600, 0x10000500, 0x00000500, 0x20000400, 0x00010400, 0x10000400, 0x00000400,
            0x30000300, 0x00020300, 0x10010300, 0x00010300, 0x20000300, 0x01000300, 0x10000300, 0x00000300,
            0x40000200, 0x00030200, 0x10020200, 0x00020200, 0x20010200, 0x01010200, 0x10010200, 0x00010200,
            0x30000200, 0x02000200, 0x11000200, 0x01000200, 0x20000200, 0x00000210, 0x10000200, 0x00000200,
            0x50000100, 0x00040100, 0x10030100, 0x00030100, 0x20020100, 0x01020100, 0x10020100, 0x00020100,
            0x30010100, 0x02010100, 0x11010100, 0x01010100, 0x20010100, 0x00010110, 0x10010100, 0x00010100,
            0x40000100, 0x03000100, 0x12000100, 0x02000100, 0x21000100, 0x01000110, 0x11000100, 0x01000100,
            0x30000100, 0x00000120, 0x10000110, 0x00000110, 0x20000100, 0x00001100, 0x10000100, 0x00000100,
            0x60000000, 0x00050000, 0x10040000, 0x00040000, 0x20030000, 0x01030000, 0x10030000, 0x00030000,
            0x30020000, 0x02020000, 0x11020000, 0x01020000, 0x20020000, 0x00020010, 0x10020000, 0x00020000,
            0x40010000, 0x03010000, 0x12010000, 0x02010000, 0x21010000, 0x01010010, 0x11010000, 0x01010000,
            0x30010000, 0x00010020, 0x10010010, 0x00010010, 0x20010000, 0x00011000, 0x10010000, 0x00010000,
            0x50000000, 0x04000000, 0x13000000, 0x03000000, 0x22000000, 0x02000010, 0x12000000, 0x02000000,
            0x31000000, 0x01000020, 0x11000010, 0x01000010, 0x21000000, 0x01001000, 0x11000000, 0x01000000,
            0x40000000, 0x00000030, 0x10000020, 0x00000020, 0x20000010, 0x00001010, 0x10000010, 0x00000010,
            0x30000000, 0x00002000, 0x10001000, 0x00001000, 0x20000000, 0x00100000, 0x10000000, 0x00000000,
        };
        private static readonly byte[] RiceLen =
        {
            0, 1, 1, 2, 1, 2, 2, 3, 1, 2, 2, 3, 2, 3, 3, 4, 1, 2, 2, 3, 2, 3, 3, 4, 2, 3, 3, 4, 3, 4, 4, 5,
            1, 2, 2, 3, 2, 3, 3, 4, 2, 3, 3, 4, 3, 4, 4, 5, 2, 3, 3, 4, 3, 4, 4, 5, 3, 4, 4, 5, 4, 5, 5, 6,
            1, 2, 2, 3, 2, 3, 3, 4, 2, 3, 3, 4, 3, 4, 4, 5, 2, 3, 3, 4, 3, 4, 4, 5, 3, 4, 4, 5, 4, 5, 5, 6,
            2, 3, 3, 4, 3, 4, 4, 5, 3, 4, 4, 5, 4, 5, 5, 6, 3, 4, 4, 5, 4, 5, 5, 6, 4, 5, 5, 6, 5, 6, 6, 7,
            1, 2, 2, 3, 2, 3, 3, 4, 2, 3, 3, 4, 3, 4, 4, 5, 2, 3, 3, 4, 3, 4, 4, 5, 3, 4, 4, 5, 4, 5, 5, 6,
            2, 3, 3, 4, 3, 4, 4, 5, 3, 4, 4, 5, 4, 5, 5, 6, 3, 4, 4, 5, 4, 5, 5, 6, 4, 5, 5, 6, 5, 6, 6, 7,
            2, 3, 3, 4, 3, 4, 4, 5, 3, 4, 4, 5, 4, 5, 5, 6, 3, 4, 4, 5, 4, 5, 5, 6, 4, 5, 5, 6, 5, 6, 6, 7,
            3, 4, 4, 5, 4, 5, 5, 6, 4, 5, 5, 6, 5, 6, 6, 7, 4, 5, 5, 6, 5, 6, 6, 7, 5, 6, 6, 7, 6, 7, 7, 8,
        };

        private sealed class BitReader2 { public byte[] D = Array.Empty<byte>(); public int P, PEnd; public uint BitPos; }

        private static void Put32(byte[] dst, int p, uint v) { dst[p] = (byte)v; dst[p + 1] = (byte)(v >> 8); dst[p + 2] = (byte)(v >> 16); dst[p + 3] = (byte)(v >> 24); }

        private static bool DecodeGolombRiceLengths(byte[] dst, int size, BitReader2 br)
        {
            int p = br.P, pEnd = br.PEnd, dp = 0, dstEnd = size;
            if (p >= pEnd) return false;
            int count = -(int)br.BitPos;
            uint v = (uint)(br.D[p++] & (255 >> (int)br.BitPos));
            for (; ; )
            {
                if (v == 0) count += 8;
                else
                {
                    uint x = RiceValue[v];
                    Put32(dst, dp, (uint)count + (x & 0x0f0f0f0f));
                    Put32(dst, dp + 4, (x >> 4) & 0x0f0f0f0f);
                    dp += RiceLen[v];
                    if (dp >= dstEnd) break;
                    count = (int)(x >> 28);
                }
                if (p >= pEnd) return false;
                v = br.D[p++];
            }
            if (dp > dstEnd)
            {
                int n = dp - dstEnd;
                do v &= (v - 1); while (--n != 0);
            }
            int bitpos = 0;
            if ((v & 1) == 0)
            {
                p--;
                bitpos = 8 - System.Numerics.BitOperations.TrailingZeroCount(v);
            }
            br.P = p; br.BitPos = (uint)bitpos;
            return true;
        }

        private static bool DecodeGolombRiceBits(byte[] dst, int size, int bitcount, BitReader2 br)
        {
            if (bitcount == 0) return true;
            int p = br.P; int bitpos = (int)br.BitPos;
            int bitsRequired = bitpos + bitcount * size;
            int bytesRequired = (bitsRequired + 7) >> 3;
            if (bytesRequired > br.PEnd - p) return false;
            br.P = p + (bitsRequired >> 3); br.BitPos = (uint)(bitsRequired & 7);
            int bitIndex = bitpos;
            for (int i = 0; i < size; i++)
            {
                int v = 0;
                for (int b = 0; b < bitcount; b++, bitIndex++) v = (v << 1) | ((br.D[p + (bitIndex >> 3)] >> (7 - (bitIndex & 7))) & 1);
                dst[i] = (byte)(dst[i] * (1 << bitcount) + v);
            }
            return true;
        }

        private struct HuffRange { public ushort Symbol, Num; }

        private static int ConvertToRanges(HuffRange[] range, int numSymbols, int P, byte[] symlen, int sl, KBitReader bits)
        {
            int numRanges = P >> 1, v, symIdx = 0;
            if ((P & 1) != 0)
            {
                bits.Refill();
                v = symlen[sl++];
                if (v >= 8) return -1;
                symIdx = bits.ReadBitsNoRefill(v + 1) + (1 << (v + 1)) - 1;
            }
            int symsUsed = 0;
            for (int i = 0; i < numRanges; i++)
            {
                bits.Refill();
                v = symlen[sl];
                if (v >= 9) return -1;
                int num = bits.ReadBitsNoRefillZero(v) + (1 << v);
                v = symlen[sl + 1];
                if (v >= 8) return -1;
                int space = bits.ReadBitsNoRefill(v + 1) + (1 << (v + 1)) - 1;
                range[i].Symbol = (ushort)symIdx; range[i].Num = (ushort)num;
                symsUsed += num; symIdx += num + space; sl += 2;
            }
            if (symIdx >= 256 || symsUsed >= numSymbols || symIdx + numSymbols - symsUsed > 256) return -1;
            range[numRanges].Symbol = (ushort)symIdx; range[numRanges].Num = (ushort)(numSymbols - symsUsed);
            return numRanges + 1;
        }

        private static int ReadCodeLengthsNew(KBitReader bits, byte[] syms, uint[] codePrefix)
        {
            int forcedBits = bits.ReadBitsNoRefill(2);
            int numSymbols = bits.ReadBitsNoRefill(8) + 1;
            int fluff = ReadFluff(bits, numSymbols);
            var codeLen = new byte[512 + 32];
            var br2 = new BitReader2 { D = bits.D, PEnd = bits.PEnd };
            br2.BitPos = (uint)((bits.BitPos - 24) & 7);
            br2.P = bits.P - ((24 - bits.BitPos + 7) >> 3);
            if (!DecodeGolombRiceLengths(codeLen, numSymbols + fluff, br2)) return -1;
            Array.Clear(codeLen, numSymbols + fluff, 16);
            if (!DecodeGolombRiceBits(codeLen, numSymbols, forcedBits, br2)) return -1;
            bits.BitPos = 24; bits.P = br2.P; bits.Bits = 0;
            bits.Refill();
            bits.Bits <<= (int)br2.BitPos; bits.BitPos += (int)br2.BitPos;
            uint runningSum = 0x1e;
            for (int i = 0; i < numSymbols; i++)
            {
                int v = codeLen[i];
                v = -(v & 1) ^ (v >> 1);
                codeLen[i] = unchecked((byte)(v + (int)(runningSum >> 2) + 1));
                if (codeLen[i] < 1 || codeLen[i] > 11) return -1;
                runningSum = unchecked(runningSum + (uint)v);
            }
            var range = new HuffRange[130];
            int ranges = ConvertToRanges(range, numSymbols, fluff, codeLen, numSymbols, bits);
            if (ranges <= 0) return -1;
            int cp = 0;
            for (int i = 0; i < ranges; i++)
            {
                int sym = range[i].Symbol, n = range[i].Num;
                do { syms[codePrefix[codeLen[cp++]]++] = (byte)sym++; } while (--n != 0);
            }
            return numSymbols;
        }

        private static bool MakeLut(uint[] prefixOrg, uint[] prefixCur, byte[] bits2len, byte[] bits2sym, byte[] syms)
        {
            uint currslot = 0;
            for (uint i = 1; i < 11; i++)
            {
                uint start = prefixOrg[i];
                uint count = prefixCur[i] - start;
                if (count != 0)
                {
                    uint stepsize = 1u << (int)(11 - i);
                    uint numToSet = count << (int)(11 - i);
                    if (currslot + numToSet > 2048) return false;
                    Array.Fill(bits2len, (byte)i, (int)currslot, (int)numToSet);
                    int p = (int)currslot;
                    for (uint j = 0; j != count; j++, p += (int)stepsize) Array.Fill(bits2sym, syms[start + j], p, (int)stepsize);
                    currslot += numToSet;
                }
            }
            if (prefixCur[11] - prefixOrg[11] != 0)
            {
                uint numToSet = prefixCur[11] - prefixOrg[11];
                if (currslot + numToSet > 2048) return false;
                Array.Fill(bits2len, (byte)11, (int)currslot, (int)numToSet);
                Array.Copy(syms, (int)prefixOrg[11], bits2sym, (int)currslot, (int)numToSet);
                currslot += numToSet;
            }
            return currslot == 2048;
        }

        /// <summary>Huffman decode, type 1 (two streams) or 2 (four streams). Returns the number of source bytes used or -1.</summary>
        private static int DecodeBytesType12(byte[] d, int src, int srcSize, byte[] output, int outPos, int outputSize, int type)
        {
            int srcEnd = src + srcSize;
            var bits = new KBitReader(d, src, srcEnd);
            bits.Refill();
            uint[] codePrefixOrg = { 0x0, 0x0, 0x2, 0x6, 0xE, 0x1E, 0x3E, 0x7E, 0xFE, 0x1FE, 0x2FE, 0x3FE };
            uint[] codePrefix = (uint[])codePrefixOrg.Clone();
            var syms = new byte[1280];
            int numSyms;
            if (bits.ReadBitNoRefill() == 0) numSyms = ReadCodeLengthsOld(bits, syms, codePrefix);
            else if (bits.ReadBitNoRefill() == 0) numSyms = ReadCodeLengthsNew(bits, syms, codePrefix);
            else return -1;
            if (numSyms < 1) return -1;
            src = bits.P - ((24 - bits.BitPos) / 8);
            if (numSyms == 1)
            {
                Array.Fill(output, syms[0], outPos, outputSize);
                return src - srcEnd;
            }
            var lenLut = new byte[2048 + 16]; var symLut = new byte[2048 + 16];
            if (!MakeLut(codePrefixOrg, codePrefix, lenLut, symLut, syms)) return -1;
            var revLen = new byte[2048]; var revSym = new byte[2048];
            for (int i = 0; i < 2048; i++) { revLen[Rev11Table[i]] = lenLut[i]; revSym[Rev11Table[i]] = symLut[i]; }
            var hr = new HuffReader { D = d, Out = output };
            if (type == 1)
            {
                if (src + 3 > srcEnd) return -1;
                uint splitMid = U16(d, src);
                src += 2;
                hr.Output = outPos; hr.OutputEnd = outPos + outputSize;
                hr.Src = src; hr.SrcEnd = srcEnd; hr.SrcMidOrg = hr.SrcMid = src + (int)splitMid;
                if (!DecodeBytesCore(hr, revLen, revSym)) return -1;
            }
            else
            {
                if (src + 6 > srcEnd) return -1;
                int half = (outputSize + 1) >> 1;
                uint splitMid = U32(d, src) & 0xFFFFFF;
                src += 3;
                if (splitMid > (uint)(srcEnd - src)) return -1;
                int srcMid = src + (int)splitMid;
                uint splitLeft = U16(d, src);
                src += 2;
                if (srcMid - src < splitLeft + 2 || srcEnd - srcMid < 3) return -1;
                uint splitRight = U16(d, srcMid);
                if (srcEnd - (srcMid + 2) < splitRight + 2) return -1;
                hr.Output = outPos; hr.OutputEnd = outPos + half;
                hr.Src = src; hr.SrcEnd = srcMid; hr.SrcMidOrg = hr.SrcMid = src + (int)splitLeft;
                if (!DecodeBytesCore(hr, revLen, revSym)) return -1;
                hr = new HuffReader { D = d, Out = output };
                hr.Output = outPos + half; hr.OutputEnd = outPos + outputSize;
                hr.Src = srcMid + 2; hr.SrcEnd = srcEnd; hr.SrcMidOrg = hr.SrcMid = srcMid + 2 + (int)splitRight;
                if (!DecodeBytesCore(hr, revLen, revSym)) return -1;
            }
            return srcSize;
        }
    }
}
