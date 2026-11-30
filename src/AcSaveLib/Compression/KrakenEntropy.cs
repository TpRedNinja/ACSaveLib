using System;

namespace AcSaveLib.Compression
{
    internal static partial class Kraken
    {
        /// <summary>A decoded array: <c>Data[Off .. Off+Len)</c>.</summary>
        internal struct Slice
        {
            public byte[] Data; public int Off, Len;
            public Slice(byte[] d, int off, int len) { Data = d; Off = off; Len = len; }
        }

        /// <summary>Reads the size header of an entropy coded block and returns its decoded size, or -1.</summary>
        private static int GetBlockSize(byte[] d, int src, int srcEnd, out int destSize, int destCapacity)
        {
            destSize = 0;
            int srcOrg = src, srcSize, dstSize;
            if (srcEnd - src < 2) return -1;
            int chunkType = (d[src] >> 4) & 0x7;
            if (chunkType == 0)
            {
                if (d[src] >= 0x80) { srcSize = ((d[src] << 8) | d[src + 1]) & 0xFFF; src += 2; }
                else
                {
                    if (srcEnd - src < 3) return -1;
                    srcSize = (d[src] << 16) | (d[src + 1] << 8) | d[src + 2];
                    if ((srcSize & ~0x3ffff) != 0) return -1;
                    src += 3;
                }
                if (srcSize > destCapacity || srcEnd - src < srcSize) return -1;
                destSize = srcSize;
                return src + srcSize - srcOrg;
            }
            if (chunkType >= 6) return -1;
            if (d[src] >= 0x80)
            {
                if (srcEnd - src < 3) return -1;
                uint bits = (uint)((d[src] << 16) | (d[src + 1] << 8) | d[src + 2]);
                srcSize = (int)(bits & 0x3ff);
                dstSize = srcSize + (int)((bits >> 10) & 0x3ff) + 1;
                src += 3;
            }
            else
            {
                if (srcEnd - src < 5) return -1;
                uint bits = ((uint)d[src + 1] << 24) | ((uint)d[src + 2] << 16) | ((uint)d[src + 3] << 8) | d[src + 4];
                srcSize = (int)(bits & 0x3ffff);
                dstSize = (int)((((bits >> 18) | ((uint)d[src] << 14)) & 0x3FFFF) + 1);
                if (srcSize >= dstSize) return -1;
                src += 5;
            }
            if (srcEnd - src < srcSize || dstSize > destCapacity) return -1;
            destSize = dstSize;
            return srcSize;
        }

        /// <summary>Decodes one entropy coded array. Returns the number of source bytes consumed, or -1. A stored array is returned as a slice of the source without copying.</summary>
        private static int DecodeBytes(byte[] d, int src, int srcEnd, out Slice result, int outputCap)
        {
            result = default;
            int srcOrg = src, srcSize, dstSize;
            if (srcEnd - src < 2) return -1;
            int chunkType = (d[src] >> 4) & 0x7;
            if (chunkType == 0)
            {
                if (d[src] >= 0x80) { srcSize = ((d[src] << 8) | d[src + 1]) & 0xFFF; src += 2; }
                else
                {
                    if (srcEnd - src < 3) return -1;
                    srcSize = (d[src] << 16) | (d[src + 1] << 8) | d[src + 2];
                    if ((srcSize & ~0x3ffff) != 0) return -1;
                    src += 3;
                }
                if (srcSize > outputCap || srcEnd - src < srcSize) return -1;
                result = new Slice(d, src, srcSize);
                return src + srcSize - srcOrg;
            }
            if (d[src] >= 0x80)
            {
                if (srcEnd - src < 3) return -1;
                uint bits = (uint)((d[src] << 16) | (d[src + 1] << 8) | d[src + 2]);
                srcSize = (int)(bits & 0x3ff);
                dstSize = srcSize + (int)((bits >> 10) & 0x3ff) + 1;
                src += 3;
            }
            else
            {
                if (srcEnd - src < 5) return -1;
                uint bits = ((uint)d[src + 1] << 24) | ((uint)d[src + 2] << 16) | ((uint)d[src + 3] << 8) | d[src + 4];
                srcSize = (int)(bits & 0x3ffff);
                dstSize = (int)((((bits >> 18) | ((uint)d[src] << 14)) & 0x3FFFF) + 1);
                if (srcSize >= dstSize) return -1;
                src += 5;
            }
            if (srcEnd - src < srcSize || dstSize > outputCap) return -1;
            var dst = new byte[dstSize + 16];
            int used = -1;
            switch (chunkType)
            {
                case 2: case 4: used = DecodeBytesType12(d, src, srcSize, dst, 0, dstSize, chunkType >> 1); break;
                case 5: used = DecodeRecursive(d, src, srcSize, dst, dstSize); break;
                case 3: used = DecodeRle(d, src, srcSize, dst, dstSize); break;
                case 1: used = DecodeTans(d, src, srcSize, dst, dstSize); break;
            }
            if (used != srcSize) return -1;
            result = new Slice(dst, 0, dstSize);
            return src + srcSize - srcOrg;
        }

        private static int DecodeRecursive(byte[] d, int src, int srcSize, byte[] output, int outputSize)
        {
            int srcOrg = src, outPos = 0, outEnd = outputSize, srcEnd = src + srcSize;
            if (srcSize < 6) return -1;
            int n = d[src] & 0x7f;
            if (n < 2) return -1;
            if ((d[src] & 0x80) == 0)
            {
                src++;
                do
                {
                    int dec = DecodeBytes(d, src, srcEnd, out var s, outEnd - outPos);
                    if (dec < 0) return -1;
                    Buffer.BlockCopy(s.Data, s.Off, output, outPos, s.Len);
                    outPos += s.Len; src += dec;
                } while (--n != 0);
                if (outPos != outEnd) return -1;
                return src - srcOrg;
            }
            else
            {
                var arrays = new Slice[1];
                int dec = DecodeMultiArray(d, src, srcEnd, outEnd, arrays, 1, out int decodedSize);
                if (dec < 0) return -1;
                Buffer.BlockCopy(arrays[0].Data, arrays[0].Off, output, 0, arrays[0].Len);
                outPos += decodedSize;
                if (outPos != outEnd) return -1;
                return dec;
            }
        }

        private static uint BitMask(int n) => unchecked((2u << n) - 1);
        private static uint Rotl(uint v, int n) => (v << (n & 31)) | (v >> ((32 - n) & 31));

        /// <summary>Multi array decode. The arrays come back as slices; their total size is returned in <paramref name="totalSizeOut"/>.</summary>
        private static int DecodeMultiArray(byte[] d, int src, int srcEnd, int dstCapacity, Slice[] arrays, int arrayCount, out int totalSizeOut)
        {
            totalSizeOut = 0;
            int srcOrg = src;
            if (srcEnd - src < 4) return -1;
            int numArraysInFile = d[src++];
            if ((numArraysInFile & 0x80) == 0) return -1;
            numArraysInFile &= 0x3f;
            int totalSize = 0;
            if (numArraysInFile == 0)
            {
                int cap = dstCapacity;
                for (int i = 0; i < arrayCount; i++)
                {
                    int dec = DecodeBytes(d, src, srcEnd, out var s, cap);
                    if (dec < 0) return -1;
                    cap -= s.Len; arrays[i] = s; src += dec; totalSize += s.Len;
                }
                totalSizeOut = totalSize;
                return src - srcOrg;
            }
            var entropy = new Slice[32];
            for (int i = 0; i < numArraysInFile; i++)
            {
                int dec = DecodeBytes(d, src, srcEnd, out var s, 0x6C000);
                if (dec < 0) return -1;
                entropy[i] = s; totalSize += s.Len; src += dec;
            }
            totalSizeOut = totalSize;
            if (srcEnd - src < 3) return -1;
            int Q = (int)U16(d, src);
            src += 2;
            if (GetBlockSize(d, src, srcEnd, out int outSize, totalSize) < 0) return -1;
            int numIndexes = outSize;
            int numLens = numIndexes - arrayCount;
            if (numLens < 1) return -1;
            byte[] intervalLenlog2, intervalIndexes;
            if ((Q & 0x8000) != 0)
            {
                int n = DecodeBytes(d, src, srcEnd, out var idx, numIndexes);
                if (n < 0 || idx.Len != numIndexes) return -1;
                src += n;
                intervalIndexes = new byte[numIndexes]; intervalLenlog2 = new byte[numIndexes];
                for (int i = 0; i < numIndexes; i++) { int t = idx.Data[idx.Off + i]; intervalLenlog2[i] = (byte)(t >> 4); intervalIndexes[i] = (byte)(t & 0xF); }
                numLens = numIndexes;
            }
            else
            {
                int lenlog2Chunk = numIndexes - arrayCount;
                int n = DecodeBytes(d, src, srcEnd, out var idx, numIndexes);
                if (n < 0 || idx.Len != numIndexes) return -1;
                src += n;
                intervalIndexes = new byte[numIndexes]; Buffer.BlockCopy(idx.Data, idx.Off, intervalIndexes, 0, numIndexes);
                n = DecodeBytes(d, src, srcEnd, out var ll, lenlog2Chunk);
                if (n < 0 || ll.Len != lenlog2Chunk) return -1;
                src += n;
                intervalLenlog2 = new byte[Math.Max(numIndexes, lenlog2Chunk)]; Buffer.BlockCopy(ll.Data, ll.Off, intervalLenlog2, 0, lenlog2Chunk);
                for (int i = 0; i < lenlog2Chunk; i++) if (intervalLenlog2[i] > 16) return -1;
            }
            var decodedIntervals = new uint[numLens + 2];
            int varbitsComplen = Q & 0x3FFF;
            if (srcEnd - src < varbitsComplen) return -1;
            int f = src; uint bitsF = 0; int bitposF = 24;
            int srcEndActual = src + varbitsComplen;
            int b = srcEndActual; uint bitsB = 0; int bitposB = 24;
            int ii;
            for (ii = 0; ii + 2 <= numLens; ii += 2)
            {
                bitsF |= U32BE(d, f) >> (24 - bitposF);
                f += (bitposF + 7) >> 3;
                bitsB |= U32(d, b - 4) >> (24 - bitposB);
                b -= (bitposB + 7) >> 3;
                int numbitsF = intervalLenlog2[ii], numbitsB = intervalLenlog2[ii + 1];
                bitsF = Rotl(bitsF | 1, numbitsF);
                bitposF += numbitsF - 8 * ((bitposF + 7) >> 3);
                bitsB = Rotl(bitsB | 1, numbitsB);
                bitposB += numbitsB - 8 * ((bitposB + 7) >> 3);
                uint valueF = bitsF & BitMask(numbitsF); bitsF &= ~BitMask(numbitsF);
                uint valueB = bitsB & BitMask(numbitsB); bitsB &= ~BitMask(numbitsB);
                decodedIntervals[ii] = valueF; decodedIntervals[ii + 1] = valueB;
            }
            if (ii < numLens)
            {
                bitsF |= U32BE(d, f) >> (24 - bitposF);
                int numbitsF = intervalLenlog2[ii];
                bitsF = Rotl(bitsF | 1, numbitsF);
                decodedIntervals[ii] = bitsF & BitMask(numbitsF);
            }
            if (intervalIndexes[numIndexes - 1] != 0) return -1;
            int indi = 0, leni = 0, source;
            int incrementLeni = (Q & 0x8000) != 0 ? 1 : 0;
            int dstCap = dstCapacity;
            for (int arri = 0; arri < arrayCount; arri++)
            {
                var acc = new System.IO.MemoryStream();
                if (indi >= numIndexes) return -1;
                while ((source = intervalIndexes[indi++]) != 0)
                {
                    if (source > numArraysInFile) return -1;
                    if (leni >= numLens) return -1;
                    int curLen = (int)decodedIntervals[leni++];
                    var e = entropy[source - 1];
                    if (curLen > e.Len || curLen > dstCap - (int)acc.Length) return -1;
                    acc.Write(e.Data, e.Off, curLen);
                    entropy[source - 1] = new Slice(e.Data, e.Off + curLen, e.Len - curLen);
                }
                leni += incrementLeni;
                var bytes = acc.ToArray();
                arrays[arri] = new Slice(bytes, 0, bytes.Length);
            }
            if (indi != numIndexes || leni != numLens) return -1;
            for (int i = 0; i < numArraysInFile; i++) if (entropy[i].Len != 0) return -1;
            return srcEndActual - srcOrg;
        }

        private static int DecodeRle(byte[] d, int src, int srcSize, byte[] dst, int dstSize)
        {
            if (srcSize <= 1)
            {
                if (srcSize != 1) return -1;
                Array.Fill(dst, d[src], 0, dstSize);
                return 1;
            }
            int dp = 0, dstEnd = dstSize;
            byte[] cmd = d; int cmdPtr = src + 1, cmdPtrEnd = src + srcSize;
            if (d[src] != 0)
            {
                int n = DecodeBytes(d, src, src + srcSize, out var s, 0x6C000);
                if (n <= 0) return -1;
                int cmdLen = srcSize - n + s.Len;
                cmd = new byte[cmdLen];
                Buffer.BlockCopy(s.Data, s.Off, cmd, 0, s.Len);
                Buffer.BlockCopy(d, src + n, cmd, s.Len, srcSize - n);
                cmdPtr = 0; cmdPtrEnd = cmdLen;
            }
            int rleByte = 0;
            while (cmdPtr < cmdPtrEnd)
            {
                uint c = cmd[cmdPtrEnd - 1];
                if (c - 1 >= 0x2f)
                {
                    cmdPtrEnd--;
                    uint toCopy = (~c) & 0xF, toRle = c >> 4;
                    if (dstEnd - dp < (long)toCopy + toRle || cmdPtrEnd - cmdPtr < toCopy) return -1;
                    Buffer.BlockCopy(cmd, cmdPtr, dst, dp, (int)toCopy); cmdPtr += (int)toCopy; dp += (int)toCopy;
                    Array.Fill(dst, (byte)rleByte, dp, (int)toRle); dp += (int)toRle;
                }
                else if (c >= 0x10)
                {
                    uint data = U16(cmd, cmdPtrEnd - 2) - 4096;
                    cmdPtrEnd -= 2;
                    uint toCopy = data & 0x3F, toRle = data >> 6;
                    if (dstEnd - dp < (long)toCopy + toRle || cmdPtrEnd - cmdPtr < toCopy) return -1;
                    Buffer.BlockCopy(cmd, cmdPtr, dst, dp, (int)toCopy); cmdPtr += (int)toCopy; dp += (int)toCopy;
                    Array.Fill(dst, (byte)rleByte, dp, (int)toRle); dp += (int)toRle;
                }
                else if (c == 1)
                {
                    rleByte = cmd[cmdPtr++];
                    cmdPtrEnd--;
                }
                else if (c >= 9)
                {
                    uint toRle = unchecked((U16(cmd, cmdPtrEnd - 2) - 0x8ff) * 128);
                    cmdPtrEnd -= 2;
                    if (dstEnd - dp < (long)toRle) return -1;
                    Array.Fill(dst, (byte)rleByte, dp, (int)toRle); dp += (int)toRle;
                }
                else
                {
                    uint toCopy = unchecked((U16(cmd, cmdPtrEnd - 2) - 511) * 64);
                    cmdPtrEnd -= 2;
                    if (cmdPtrEnd - cmdPtr < (long)toCopy || dstEnd - dp < (long)toCopy) return -1;
                    Buffer.BlockCopy(cmd, cmdPtr, dst, dp, (int)toCopy); dp += (int)toCopy; cmdPtr += (int)toCopy;
                }
            }
            if (cmdPtrEnd != cmdPtr) return -1;
            if (dp != dstEnd) return -1;
            return srcSize;
        }

        // ---- tANS ----
        private sealed class TansData { public uint AUsed, BUsed; public byte[] A = new byte[256 + 8]; public uint[] B = new uint[256 + 8]; }
        private struct TansLutEnt { public uint X; public byte BitsX, Symbol; public ushort W; }

        private static bool TansDecodeTable(KBitReader bits, int lBits, TansData td)
        {
            bits.Refill();
            if (bits.ReadBitNoRefill() != 0)
            {
                int Q = bits.ReadBitsNoRefill(3);
                int numSymbols = bits.ReadBitsNoRefill(8) + 1;
                if (numSymbols < 2) return false;
                int fluff = ReadFluff(bits, numSymbols);
                int totalRice = fluff + numSymbols;
                var rice = new byte[512 + 32];
                var br2 = new BitReader2 { D = bits.D, PEnd = bits.PEnd };
                br2.P = bits.P - ((24 - bits.BitPos + 7) >> 3);
                br2.BitPos = (uint)((bits.BitPos - 24) & 7);
                if (!DecodeGolombRiceLengths(rice, totalRice, br2)) return false;
                Array.Clear(rice, totalRice, 16);
                bits.BitPos = 24; bits.P = br2.P; bits.Bits = 0;
                bits.Refill();
                bits.Bits <<= (int)br2.BitPos; bits.BitPos += (int)br2.BitPos;
                var range = new HuffRange[140];
                fluff = ConvertToRanges(range, numSymbols, fluff, rice, numSymbols, bits);
                if (fluff < 0) return false;
                bits.Refill();
                uint L = 1u << lBits;
                int curRice = 0, average = 6, somesum = 0, ai = 0, bi = 0;
                for (int ri = 0; ri < fluff; ri++)
                {
                    int symbol = range[ri].Symbol, num = range[ri].Num;
                    do
                    {
                        bits.Refill();
                        int nextra = Q + rice[curRice++];
                        if (nextra > 15) return false;
                        int v = bits.ReadBitsNoRefillZero(nextra) + (1 << nextra) - (1 << Q);
                        int averageDiv4 = average >> 2;
                        int limit = 2 * averageDiv4;
                        if (v <= limit) v = averageDiv4 + (-(v & 1) ^ (int)((uint)v >> 1));
                        if (limit > v) limit = v;
                        v += 1;
                        average += limit - averageDiv4;
                        td.A[ai] = (byte)symbol;
                        td.B[bi] = (uint)((symbol << 16) + v);
                        if (v == 1) ai++;
                        if (v >= 2) bi++;
                        somesum += v;
                        symbol += 1;
                    } while (--num != 0);
                }
                td.AUsed = (uint)ai; td.BUsed = (uint)bi;
                return somesum == L;
            }
            else
            {
                var seen = new bool[256];
                uint L = 1u << lBits;
                int count = bits.ReadBitsNoRefill(3) + 1;
                int bitsPerSym = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)lBits) + 1;
                int maxDeltaBits = bits.ReadBitsNoRefill(bitsPerSym);
                if (maxDeltaBits == 0 || maxDeltaBits > lBits) return false;
                int ai = 0, bi = 0, weight = 0, totalWeights = 0;
                do
                {
                    bits.Refill();
                    int sym = bits.ReadBitsNoRefill(8);
                    if (seen[sym]) return false;
                    int delta = bits.ReadBitsNoRefill(maxDeltaBits);
                    weight += delta;
                    if (weight == 0) return false;
                    seen[sym] = true;
                    if (weight == 1) td.A[ai++] = (byte)sym;
                    else td.B[bi++] = (uint)((sym << 16) + weight);
                    totalWeights += weight;
                } while (--count != 0);
                bits.Refill();
                int sym2 = bits.ReadBitsNoRefill(8);
                if (seen[sym2]) return false;
                if (L - totalWeights < weight || L - totalWeights <= 1) return false;
                td.B[bi++] = (uint)((sym2 << 16) + (L - totalWeights));
                td.AUsed = (uint)ai; td.BUsed = (uint)bi;
                Array.Sort(td.A, 0, ai);
                Array.Sort(td.B, 0, bi);
                return true;
            }
        }

        private static void TansInitLut(TansData td, int lBits, TansLutEnt[] lut)
        {
            var pointers = new int[4];
            int L = 1 << lBits;
            int aUsed = (int)td.AUsed;
            uint slotsLeft = (uint)(L - aUsed);
            uint sa = slotsLeft >> 2;
            pointers[0] = 0;
            uint sb = sa + ((slotsLeft & 3) > 0 ? 1u : 0);
            pointers[1] = (int)sb;
            sb += sa + ((slotsLeft & 3) > 1 ? 1u : 0);
            pointers[2] = (int)sb;
            sb += sa + ((slotsLeft & 3) > 2 ? 1u : 0);
            pointers[3] = (int)sb;
            {
                int singles = (int)slotsLeft;
                var le = new TansLutEnt { W = 0, BitsX = (byte)lBits, X = (1u << lBits) - 1 };
                for (int i = 0; i < aUsed; i++) { lut[singles + i] = le; lut[singles + i].Symbol = td.A[i]; }
            }
            int weightsSum = 0;
            for (int i = 0; i < td.BUsed; i++)
            {
                int weight = (int)(td.B[i] & 0xffff);
                int symbol = (int)(td.B[i] >> 16);
                if (weight > 4)
                {
                    int symBits = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)weight);
                    int Z = lBits - symBits;
                    var le = new TansLutEnt { Symbol = (byte)symbol, BitsX = (byte)Z, X = (1u << Z) - 1, W = unchecked((ushort)((L - 1) & (weight << Z))) };
                    int whatToAdd = 1 << Z;
                    int X = (1 << (symBits + 1)) - weight;
                    for (int j = 0; j < 4; j++)
                    {
                        int dst = pointers[j];
                        int Y = (weight + ((weightsSum - j - 1) & 3)) >> 2;
                        if (X >= Y)
                        {
                            for (int n = Y; n != 0; n--) { lut[dst++] = le; le.W = unchecked((ushort)(le.W + whatToAdd)); }
                            X -= Y;
                        }
                        else
                        {
                            for (int n = X; n != 0; n--) { lut[dst++] = le; le.W = unchecked((ushort)(le.W + whatToAdd)); }
                            Z--;
                            whatToAdd >>= 1;
                            le.BitsX = (byte)Z; le.W = 0; le.X >>= 1;
                            for (int n = Y - X; n != 0; n--) { lut[dst++] = le; le.W = unchecked((ushort)(le.W + whatToAdd)); }
                            X = weight;
                        }
                        pointers[j] = dst;
                    }
                }
                else
                {
                    uint bits = ((1u << weight) - 1) << (weightsSum & 3);
                    bits |= bits >> 4;
                    int n = weight, ww = weight;
                    do
                    {
                        int idx = System.Numerics.BitOperations.TrailingZeroCount(bits);
                        bits &= bits - 1;
                        int dst = pointers[idx]++;
                        int weightBits = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)ww);
                        lut[dst].Symbol = (byte)symbol;
                        lut[dst].BitsX = (byte)(lBits - weightBits);
                        lut[dst].X = (1u << (lBits - weightBits)) - 1;
                        lut[dst].W = unchecked((ushort)((L - 1) & (ww++ << (lBits - weightBits))));
                    } while (--n != 0);
                }
                weightsSum += weight;
            }
        }

        private static int DecodeTans(byte[] d, int src, int srcSize, byte[] dst, int dstSize)
        {
            if (srcSize < 8 || dstSize < 5) return -1;
            int srcEnd = src + srcSize;
            var br = new KBitReader(d, src, srcEnd);
            br.Refill();
            if (br.ReadBitNoRefill() != 0) return -1;
            int lBits = br.ReadBitsNoRefill(2) + 8;
            var td = new TansData();
            if (!TansDecodeTable(br, lBits, td)) return -1;
            src = br.P - (24 - br.BitPos) / 8;
            if (src >= srcEnd) return -1;
            var lut = new TansLutEnt[(1 << lBits) + 16];
            TansInitLut(td, lBits, lut);
            uint lMask = (1u << lBits) - 1;
            uint bitsF = U32(d, src); src += 4;
            uint bitsB = U32BE(d, srcEnd - 4); srcEnd -= 4;
            uint bitposF = 32, bitposB = 32;
            uint state0 = bitsF & lMask, state1 = bitsB & lMask;
            bitsF >>= lBits; bitposF -= (uint)lBits; bitsB >>= lBits; bitposB -= (uint)lBits;
            uint state2 = bitsF & lMask, state3 = bitsB & lMask;
            bitsF >>= lBits; bitposF -= (uint)lBits; bitsB >>= lBits; bitposB -= (uint)lBits;
            bitsF |= U32(d, src) << (int)bitposF;
            src += (int)((31 - bitposF) >> 3);
            bitposF |= 24;
            uint state4 = bitsF & lMask;
            bitsF >>= lBits; bitposF -= (uint)lBits;
            int ptrF = src - (int)(bitposF >> 3); int bpF = (int)(bitposF & 7);
            int ptrB = srcEnd + (int)(bitposB >> 3); int bpB = (int)(bitposB & 7);
            int dp = 0, dpEnd = dstSize - 5;
            if (ptrF > ptrB) return -1;
            if (dp < dpEnd)
            {
                TansLutEnt e;
                for (; ; )
                {
                    bitsF |= U32(d, ptrF) << bpF; ptrF += (31 - bpF) >> 3; bpF |= 24;
                    e = lut[state0]; dst[dp++] = e.Symbol; bpF -= e.BitsX; state0 = (bitsF & e.X) + e.W; bitsF >>= e.BitsX; if (dp >= dpEnd) break;
                    e = lut[state1]; dst[dp++] = e.Symbol; bpF -= e.BitsX; state1 = (bitsF & e.X) + e.W; bitsF >>= e.BitsX; if (dp >= dpEnd) break;
                    bitsF |= U32(d, ptrF) << bpF; ptrF += (31 - bpF) >> 3; bpF |= 24;
                    e = lut[state2]; dst[dp++] = e.Symbol; bpF -= e.BitsX; state2 = (bitsF & e.X) + e.W; bitsF >>= e.BitsX; if (dp >= dpEnd) break;
                    e = lut[state3]; dst[dp++] = e.Symbol; bpF -= e.BitsX; state3 = (bitsF & e.X) + e.W; bitsF >>= e.BitsX; if (dp >= dpEnd) break;
                    bitsF |= U32(d, ptrF) << bpF; ptrF += (31 - bpF) >> 3; bpF |= 24;
                    e = lut[state4]; dst[dp++] = e.Symbol; bpF -= e.BitsX; state4 = (bitsF & e.X) + e.W; bitsF >>= e.BitsX; if (dp >= dpEnd) break;
                    bitsB |= U32BE(d, ptrB - 4) << bpB; ptrB -= (31 - bpB) >> 3; bpB |= 24;
                    e = lut[state0]; dst[dp++] = e.Symbol; bpB -= e.BitsX; state0 = (bitsB & e.X) + e.W; bitsB >>= e.BitsX; if (dp >= dpEnd) break;
                    e = lut[state1]; dst[dp++] = e.Symbol; bpB -= e.BitsX; state1 = (bitsB & e.X) + e.W; bitsB >>= e.BitsX; if (dp >= dpEnd) break;
                    bitsB |= U32BE(d, ptrB - 4) << bpB; ptrB -= (31 - bpB) >> 3; bpB |= 24;
                    e = lut[state2]; dst[dp++] = e.Symbol; bpB -= e.BitsX; state2 = (bitsB & e.X) + e.W; bitsB >>= e.BitsX; if (dp >= dpEnd) break;
                    e = lut[state3]; dst[dp++] = e.Symbol; bpB -= e.BitsX; state3 = (bitsB & e.X) + e.W; bitsB >>= e.BitsX; if (dp >= dpEnd) break;
                    bitsB |= U32BE(d, ptrB - 4) << bpB; ptrB -= (31 - bpB) >> 3; bpB |= 24;
                    e = lut[state4]; dst[dp++] = e.Symbol; bpB -= e.BitsX; state4 = (bitsB & e.X) + e.W; bitsB >>= e.BitsX; if (dp >= dpEnd) break;
                }
            }
            if (ptrB - ptrF + (bpF >> 3) + (bpB >> 3) != 0) return -1;
            if (((state0 | state1 | state2 | state3 | state4) & ~0xFFu) != 0) return -1;
            dst[dpEnd] = (byte)state0; dst[dpEnd + 1] = (byte)state1; dst[dpEnd + 2] = (byte)state2; dst[dpEnd + 3] = (byte)state3; dst[dpEnd + 4] = (byte)state4;
            return srcSize;
        }
    }
}
