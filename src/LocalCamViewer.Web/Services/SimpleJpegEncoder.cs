namespace LocalCamViewer.Web.Services;

/// <summary>
/// Minimal baseline JPEG encoder for locally generated demo frames.
/// Avoids third-party imaging libraries and cloud-hosted assets.
/// </summary>
internal static class SimpleJpegEncoder
{
    private static readonly int[] ZigZag =
    [
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5,
        12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
        35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51,
        58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63
    ];

    private static readonly int[] StdLuminanceQuant =
    [
        16, 11, 10, 16, 24, 40, 51, 61,
        12, 12, 14, 19, 26, 58, 60, 55,
        14, 13, 16, 24, 40, 57, 69, 56,
        14, 17, 22, 29, 51, 87, 80, 62,
        18, 22, 37, 56, 68, 109, 103, 77,
        24, 35, 55, 64, 81, 104, 113, 92,
        49, 64, 78, 87, 103, 121, 120, 101,
        72, 92, 95, 98, 112, 100, 103, 99
    ];

    private static readonly int[] StdChrominanceQuant =
    [
        17, 18, 24, 47, 99, 99, 99, 99,
        18, 21, 26, 66, 99, 99, 99, 99,
        24, 26, 56, 99, 99, 99, 99, 99,
        47, 66, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99
    ];

    private static readonly byte[] DcLuminanceBits = [0, 0, 1, 5, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0];
    private static readonly byte[] DcLuminanceValues = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];
    private static readonly byte[] DcChrominanceBits = [0, 0, 3, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0];
    private static readonly byte[] DcChrominanceValues = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];

    private static readonly byte[] AcLuminanceBits = [0, 0, 2, 1, 3, 3, 2, 4, 3, 5, 5, 4, 4, 0, 0, 1, 0x7d];
    private static readonly byte[] AcLuminanceValues =
    [
        0x01, 0x02, 0x03, 0x00, 0x04, 0x11, 0x05, 0x12, 0x21, 0x31, 0x41, 0x06, 0x13, 0x51, 0x61, 0x07,
        0x22, 0x71, 0x14, 0x32, 0x81, 0x91, 0xa1, 0x08, 0x23, 0x42, 0xb1, 0xc1, 0x15, 0x52, 0xd1, 0xf0,
        0x24, 0x33, 0x62, 0x72, 0x82, 0x09, 0x0a, 0x16, 0x17, 0x18, 0x19, 0x1a, 0x25, 0x26, 0x27, 0x28,
        0x29, 0x2a, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x3a, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48, 0x49,
        0x4a, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59, 0x5a, 0x63, 0x64, 0x65, 0x66, 0x67, 0x68, 0x69,
        0x6a, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79, 0x7a, 0x83, 0x84, 0x85, 0x86, 0x87, 0x88, 0x89,
        0x8a, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97, 0x98, 0x99, 0x9a, 0xa2, 0xa3, 0xa4, 0xa5, 0xa6, 0xa7,
        0xa8, 0xa9, 0xaa, 0xb2, 0xb3, 0xb4, 0xb5, 0xb6, 0xb7, 0xb8, 0xb9, 0xba, 0xc2, 0xc3, 0xc4, 0xc5,
        0xc6, 0xc7, 0xc8, 0xc9, 0xca, 0xd2, 0xd3, 0xd4, 0xd5, 0xd6, 0xd7, 0xd8, 0xd9, 0xda, 0xe1, 0xe2,
        0xe3, 0xe4, 0xe5, 0xe6, 0xe7, 0xe8, 0xe9, 0xea, 0xf1, 0xf2, 0xf3, 0xf4, 0xf5, 0xf6, 0xf7, 0xf8,
        0xf9, 0xfa
    ];

    private static readonly byte[] AcChrominanceBits = [0, 0, 2, 1, 2, 4, 4, 3, 4, 7, 5, 4, 4, 0, 1, 2, 0x77];
    private static readonly byte[] AcChrominanceValues =
    [
        0x00, 0x01, 0x02, 0x03, 0x11, 0x04, 0x05, 0x21, 0x31, 0x06, 0x12, 0x41, 0x51, 0x07, 0x61, 0x71,
        0x13, 0x22, 0x32, 0x81, 0x08, 0x14, 0x42, 0x91, 0xa1, 0xb1, 0xc1, 0x09, 0x23, 0x33, 0x52, 0xf0,
        0x15, 0x62, 0x72, 0xd1, 0x0a, 0x16, 0x24, 0x34, 0xe1, 0x25, 0xf1, 0x17, 0x18, 0x19, 0x1a, 0x26,
        0x27, 0x28, 0x29, 0x2a, 0x35, 0x36, 0x37, 0x38, 0x39, 0x3a, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48,
        0x49, 0x4a, 0x53, 0x54, 0x55, 0x56, 0x57, 0x58, 0x59, 0x5a, 0x63, 0x64, 0x65, 0x66, 0x67, 0x68,
        0x69, 0x6a, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79, 0x7a, 0x82, 0x83, 0x84, 0x85, 0x86, 0x87,
        0x88, 0x89, 0x8a, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97, 0x98, 0x99, 0x9a, 0xa2, 0xa3, 0xa4, 0xa5,
        0xa6, 0xa7, 0xa8, 0xa9, 0xaa, 0xb2, 0xb3, 0xb4, 0xb5, 0xb6, 0xb7, 0xb8, 0xb9, 0xba, 0xc2, 0xc3,
        0xc4, 0xc5, 0xc6, 0xc7, 0xc8, 0xc9, 0xca, 0xd2, 0xd3, 0xd4, 0xd5, 0xd6, 0xd7, 0xd8, 0xd9, 0xda,
        0xe2, 0xe3, 0xe4, 0xe5, 0xe6, 0xe7, 0xe8, 0xe9, 0xea, 0xf2, 0xf3, 0xf4, 0xf5, 0xf6, 0xf7, 0xf8,
        0xf9, 0xfa
    ];

    public static byte[] EncodeRgb(byte[] rgb, int width, int height, int quality = 70)
    {
        quality = Math.Clamp(quality, 1, 100);
        var yTable = ScaleQuant(StdLuminanceQuant, quality);
        var cTable = ScaleQuant(StdChrominanceQuant, quality);
        var yDiv = ComputeDivisors(yTable);
        var cDiv = ComputeDivisors(cTable);

        var dcY = BuildHuffman(DcLuminanceBits, DcLuminanceValues);
        var acY = BuildHuffman(AcLuminanceBits, AcLuminanceValues);
        var dcC = BuildHuffman(DcChrominanceBits, DcChrominanceValues);
        var acC = BuildHuffman(AcChrominanceBits, AcChrominanceValues);

        using var ms = new MemoryStream();
        WriteHeaders(ms, width, height, yTable, cTable);

        var bitWriter = new BitWriter(ms);
        var yBlock = new float[64];
        var cbBlock = new float[64];
        var crBlock = new float[64];
        var lastDcY = 0;
        var lastDcCb = 0;
        var lastDcCr = 0;

        var paddedWidth = (width + 7) & ~7;
        var paddedHeight = (height + 7) & ~7;

        for (var y = 0; y < paddedHeight; y += 8)
        {
            for (var x = 0; x < paddedWidth; x += 8)
            {
                FillBlocks(rgb, width, height, x, y, yBlock, cbBlock, crBlock);
                lastDcY = WriteBlock(bitWriter, yBlock, yDiv, dcY, acY, lastDcY);
                lastDcCb = WriteBlock(bitWriter, cbBlock, cDiv, dcC, acC, lastDcCb);
                lastDcCr = WriteBlock(bitWriter, crBlock, cDiv, dcC, acC, lastDcCr);
            }
        }

        bitWriter.Flush();
        ms.WriteByte(0xFF);
        ms.WriteByte(0xD9);
        return ms.ToArray();
    }

    private static void FillBlocks(byte[] rgb, int width, int height, int startX, int startY, float[] yBlock, float[] cbBlock, float[] crBlock)
    {
        for (var row = 0; row < 8; row++)
        {
            var py = Math.Min(height - 1, startY + row);
            for (var col = 0; col < 8; col++)
            {
                var px = Math.Min(width - 1, startX + col);
                var i = (py * width + px) * 3;
                var r = rgb[i];
                var g = rgb[i + 1];
                var b = rgb[i + 2];
                var index = row * 8 + col;
                yBlock[index] = (0.299f * r) + (0.587f * g) + (0.114f * b) - 128f;
                cbBlock[index] = (-0.168736f * r) - (0.331264f * g) + (0.5f * b);
                crBlock[index] = (0.5f * r) - (0.418688f * g) - (0.081312f * b);
            }
        }
    }

    private static int WriteBlock(BitWriter writer, float[] block, float[] divisors, HuffmanTable dcTable, HuffmanTable acTable, int lastDc)
    {
        Dct(block);
        var quantized = new int[64];
        for (var i = 0; i < 64; i++)
        {
            quantized[ZigZag[i]] = (int)MathF.Round(block[i] * divisors[i]);
        }

        var dc = quantized[0];
        WriteDc(writer, dcTable, dc - lastDc);
        var zeroCount = 0;
        for (var i = 1; i < 64; i++)
        {
            var value = quantized[i];
            if (value == 0)
            {
                zeroCount++;
                continue;
            }

            while (zeroCount >= 16)
            {
                WriteSymbol(writer, acTable, 0xF0);
                zeroCount -= 16;
            }

            var bits = BitCount(value);
            WriteSymbol(writer, acTable, (zeroCount << 4) | bits);
            writer.WriteBits(value < 0 ? value - 1 : value, bits);
            zeroCount = 0;
        }

        if (zeroCount > 0)
        {
            WriteSymbol(writer, acTable, 0x00);
        }

        return dc;
    }

    private static void WriteDc(BitWriter writer, HuffmanTable table, int value)
    {
        var size = value == 0 ? 0 : BitCount(value);
        WriteSymbol(writer, table, size);
        if (size > 0)
        {
            writer.WriteBits(value < 0 ? value - 1 : value, size);
        }
    }

    private static void WriteSymbol(BitWriter writer, HuffmanTable table, int symbol)
    {
        writer.WriteBits(table.Codes[symbol], table.Sizes[symbol]);
    }

    private static void Dct(float[] block)
    {
        Span<float> temp = stackalloc float[64];
        for (var i = 0; i < 8; i++)
        {
            Dct1D(block.AsSpan(i * 8, 8), temp.Slice(i * 8, 8));
        }

        Span<float> column = stackalloc float[8];
        Span<float> output = stackalloc float[8];
        for (var i = 0; i < 8; i++)
        {
            for (var j = 0; j < 8; j++)
            {
                column[j] = temp[j * 8 + i];
            }

            Dct1D(column, output);
            for (var j = 0; j < 8; j++)
            {
                block[j * 8 + i] = output[j];
            }
        }
    }

    private static void Dct1D(ReadOnlySpan<float> input, Span<float> output)
    {
        for (var k = 0; k < 8; k++)
        {
            var sum = 0f;
            for (var n = 0; n < 8; n++)
            {
                sum += input[n] * MathF.Cos(((2 * n) + 1) * k * MathF.PI / 16f);
            }

            output[k] = sum * (k == 0 ? 0.35355339059f : 0.5f);
        }
    }

    private static int[] ScaleQuant(int[] table, int quality)
    {
        var scale = quality < 50 ? 5000 / quality : 200 - (quality * 2);
        var scaled = new int[64];
        for (var i = 0; i < 64; i++)
        {
            scaled[i] = Math.Clamp(((table[i] * scale) + 50) / 100, 1, 255);
        }

        return scaled;
    }

    private static float[] ComputeDivisors(int[] quant)
    {
        var divisors = new float[64];
        for (var row = 0; row < 8; row++)
        {
            for (var col = 0; col < 8; col++)
            {
                var i = row * 8 + col;
                var a = row == 0 ? 1f / MathF.Sqrt(2f) : 1f;
                var b = col == 0 ? 1f / MathF.Sqrt(2f) : 1f;
                divisors[i] = 1f / (quant[i] * a * b * 8f);
            }
        }

        return divisors;
    }

    private static HuffmanTable BuildHuffman(byte[] bits, byte[] values)
    {
        var codes = new int[256];
        var sizes = new int[256];
        var code = 0;
        var k = 0;
        for (var i = 1; i <= 16; i++)
        {
            for (var j = 0; j < bits[i]; j++)
            {
                sizes[values[k]] = i;
                codes[values[k]] = code;
                code++;
                k++;
            }

            code <<= 1;
        }

        return new HuffmanTable(codes, sizes);
    }

    private static void WriteHeaders(Stream stream, int width, int height, int[] yTable, int[] cTable)
    {
        stream.WriteByte(0xFF); stream.WriteByte(0xD8);
        stream.WriteByte(0xFF); stream.WriteByte(0xE0);
        stream.WriteByte(0x00); stream.WriteByte(0x10);
        stream.Write("JFIF\0"u8);
        stream.WriteByte(0x01); stream.WriteByte(0x01);
        stream.WriteByte(0x00);
        stream.WriteByte(0x00); stream.WriteByte(0x01);
        stream.WriteByte(0x00); stream.WriteByte(0x01);
        stream.WriteByte(0x00); stream.WriteByte(0x00);

        WriteQuantTable(stream, 0, yTable);
        WriteQuantTable(stream, 1, cTable);

        stream.WriteByte(0xFF); stream.WriteByte(0xC0);
        stream.WriteByte(0x00); stream.WriteByte(0x11);
        stream.WriteByte(0x08);
        stream.WriteByte((byte)(height >> 8)); stream.WriteByte((byte)(height & 0xFF));
        stream.WriteByte((byte)(width >> 8)); stream.WriteByte((byte)(width & 0xFF));
        stream.WriteByte(0x03);
        stream.WriteByte(0x01); stream.WriteByte(0x11); stream.WriteByte(0x00);
        stream.WriteByte(0x02); stream.WriteByte(0x11); stream.WriteByte(0x01);
        stream.WriteByte(0x03); stream.WriteByte(0x11); stream.WriteByte(0x01);

        WriteHuffmanTable(stream, 0x00, DcLuminanceBits, DcLuminanceValues);
        WriteHuffmanTable(stream, 0x10, AcLuminanceBits, AcLuminanceValues);
        WriteHuffmanTable(stream, 0x01, DcChrominanceBits, DcChrominanceValues);
        WriteHuffmanTable(stream, 0x11, AcChrominanceBits, AcChrominanceValues);

        stream.WriteByte(0xFF); stream.WriteByte(0xDA);
        stream.WriteByte(0x00); stream.WriteByte(0x0C);
        stream.WriteByte(0x03);
        stream.WriteByte(0x01); stream.WriteByte(0x00);
        stream.WriteByte(0x02); stream.WriteByte(0x11);
        stream.WriteByte(0x03); stream.WriteByte(0x11);
        stream.WriteByte(0x00); stream.WriteByte(0x3F); stream.WriteByte(0x00);
    }

    private static void WriteQuantTable(Stream stream, byte id, int[] table)
    {
        stream.WriteByte(0xFF); stream.WriteByte(0xDB);
        stream.WriteByte(0x00); stream.WriteByte(0x43);
        stream.WriteByte(id);
        for (var i = 0; i < 64; i++)
        {
            stream.WriteByte((byte)table[ZigZag[i]]);
        }
    }

    private static void WriteHuffmanTable(Stream stream, byte id, byte[] bits, byte[] values)
    {
        var length = 19 + values.Length;
        stream.WriteByte(0xFF); stream.WriteByte(0xC4);
        stream.WriteByte((byte)(length >> 8)); stream.WriteByte((byte)(length & 0xFF));
        stream.WriteByte(id);
        for (var i = 1; i <= 16; i++)
        {
            stream.WriteByte(bits[i]);
        }

        stream.Write(values);
    }

    private static int BitCount(int value)
    {
        value = Math.Abs(value);
        var bits = 0;
        while (value > 0)
        {
            bits++;
            value >>= 1;
        }

        return bits;
    }

    private readonly record struct HuffmanTable(int[] Codes, int[] Sizes);

    private sealed class BitWriter
    {
        private readonly Stream _stream;
        private int _buffer;
        private int _bits;

        public BitWriter(Stream stream) => _stream = stream;

        public void WriteBits(int value, int count)
        {
            if (count == 0)
            {
                return;
            }

            _buffer = (_buffer << count) | (value & ((1 << count) - 1));
            _bits += count;
            while (_bits >= 8)
            {
                var b = (byte)((_buffer >> (_bits - 8)) & 0xFF);
                _stream.WriteByte(b);
                if (b == 0xFF)
                {
                    _stream.WriteByte(0x00);
                }

                _bits -= 8;
            }
        }

        public void Flush()
        {
            if (_bits > 0)
            {
                WriteBits((1 << (8 - _bits)) - 1, 8 - _bits);
            }
        }
    }
}
