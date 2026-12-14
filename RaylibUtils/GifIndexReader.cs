namespace RaylibUtils;

/// <summary>
/// A GIF frame as palette indices plus its palette.
/// </summary>
public sealed class GifIndexImage
{
    public int Width { get; init; }
    public int Height { get; init; }
    public byte[] Indices { get; init; } = Array.Empty<byte>();
    public byte[] Palette { get; init; } = Array.Empty<byte>(); // 256 RGB triplets
}

/// <summary>
/// Reads the palette index of every pixel in the first frame of a GIF, so transparency can be
/// decided per palette index instead of per colour. Returns null for anything it does not 
/// handle, and the caller then falls back to the colour-based loader.
/// </summary>
public static class GifIndexReader
{
    public static GifIndexImage? Read(byte[] bytes)
    {
        if (bytes.Length < 13 || bytes[0] != 'G' || bytes[1] != 'I' || bytes[2] != 'F')
            return null;

        int screenFlags = bytes[10];
        int pos = 13;
        byte[] globalPalette = Array.Empty<byte>();
        if ((screenFlags & 0x80) != 0)
        {
            int size = 3 * (1 << ((screenFlags & 0x07) + 1));
            if (pos + size > bytes.Length) return null;
            globalPalette = bytes[pos..(pos + size)];
            pos += size;
        }

        while (pos < bytes.Length)
        {
            byte block = bytes[pos++];
            if (block == 0x21) // extension: skip label and sub-blocks
            {
                pos++;
                if (!SkipSubBlocks(bytes, ref pos)) return null;
            }
            else if (block == 0x2C) // image descriptor: first frame only
            {
                if (pos + 9 > bytes.Length) return null;
                int left = bytes[pos] | (bytes[pos + 1] << 8);
                int top = bytes[pos + 2] | (bytes[pos + 3] << 8);
                int width = bytes[pos + 4] | (bytes[pos + 5] << 8);
                int height = bytes[pos + 6] | (bytes[pos + 7] << 8);
                byte flags = bytes[pos + 8];
                pos += 9;

                // Frames placed away from the top-left corner are left to the old loader
                if (left != 0 || top != 0) return null;

                byte[] palette = globalPalette;
                if ((flags & 0x80) != 0)
                {
                    int size = 3 * (1 << ((flags & 0x07) + 1));
                    if (pos + size > bytes.Length) return null;
                    palette = bytes[pos..(pos + size)];
                    pos += size;
                }

                if (pos >= bytes.Length) return null;
                int minCodeSize = bytes[pos++];
                if (minCodeSize < 1 || minCodeSize > 8) return null;

                byte[]? data = ReadSubBlocks(bytes, ref pos);
                if (data == null) return null;

                byte[]? indices = Lzw(data, minCodeSize, width * height);
                if (indices == null) return null;
                if ((flags & 0x40) != 0) indices = Deinterlace(indices, width, height);

                var paletteFull = new byte[256 * 3];
                Array.Copy(palette, paletteFull, Math.Min(palette.Length, paletteFull.Length));

                return new GifIndexImage
                {
                    Width = width,
                    Height = height,
                    Indices = indices,
                    Palette = paletteFull,
                };
            }
            else
            {
                return null; // trailer before any image, or not a GIF block
            }
        }
        return null;
    }

    private static bool SkipSubBlocks(byte[] bytes, ref int pos)
    {
        while (true)
        {
            if (pos >= bytes.Length) return false;
            int len = bytes[pos++];
            if (len == 0) return true;
            pos += len;
        }
    }

    private static byte[]? ReadSubBlocks(byte[] bytes, ref int pos)
    {
        var result = new List<byte>();
        while (true)
        {
            if (pos >= bytes.Length) return result.ToArray(); // no terminator: keep what there is
            int len = bytes[pos++];
            if (len == 0) return result.ToArray();
            if (pos + len > bytes.Length) return null;
            for (int i = 0; i < len; i++) result.Add(bytes[pos + i]);
            pos += len;
        }
    }

    /// <summary>
    /// LZW decode to palette indices. Returns null on a corrupt stream.
    /// </summary>
    private static byte[]? Lzw(byte[] data, int minCodeSize, int pixelCount)
    {
        int clear = 1 << minCodeSize;
        int end = clear + 1;
        int codeSize = minCodeSize + 1;
        int nextCode = end + 1;

        var prefix = new int[4096];
        var suffix = new byte[4096];
        for (int i = 0; i < clear; i++)
        {
            prefix[i] = -1;
            suffix[i] = (byte)i;
        }
        prefix[clear] = -1;
        prefix[end] = -1;

        var output = new byte[pixelCount];
        var stack = new byte[4096];
        int outPos = 0, prev = -1, pos = 0, bitBuf = 0, bitCount = 0;

        while (outPos < pixelCount)
        {
            while (bitCount < codeSize)
            {
                if (pos >= data.Length) return output; // data ran out: keep what was decoded
                bitBuf |= data[pos++] << bitCount;
                bitCount += 8;
            }
            int code = bitBuf & ((1 << codeSize) - 1);
            bitBuf >>= codeSize;
            bitCount -= codeSize;

            if (code == clear)
            {
                codeSize = minCodeSize + 1;
                nextCode = end + 1;
                prev = -1;
                continue;
            }
            if (code == end) break;

            if (prev < 0) // first code after a clear
            {
                if (code >= clear) return null;
                output[outPos++] = (byte)code;
                prev = code;
                continue;
            }

            int src;
            if (code < nextCode) src = code;
            else if (code == nextCode) src = prev;
            else return null; // corrupt stream

            byte first = FirstChar(src, prefix, suffix);

            int n = 0;
            for (int t = src; t >= 0; t = prefix[t]) stack[n++] = suffix[t];
            for (int k = n - 1; k >= 0 && outPos < pixelCount; k--) output[outPos++] = stack[k];
            if (code == nextCode && outPos < pixelCount) output[outPos++] = first;

            if (nextCode < 4096)
            {
                prefix[nextCode] = prev;
                suffix[nextCode] = first;
                nextCode++;
                if (nextCode == (1 << codeSize) && codeSize < 12) codeSize++;
            }
            prev = code;
        }
        return output;
    }

    private static byte FirstChar(int code, int[] prefix, byte[] suffix)
    {
        int c = code;
        while (prefix[c] >= 0) c = prefix[c];
        return suffix[c];
    }

    private static byte[] Deinterlace(byte[] src, int width, int height)
    {
        var dst = new byte[src.Length];
        int row = 0;
        foreach (var (start, step) in new[] { (0, 8), (4, 8), (2, 4), (1, 2) })
        {
            for (int y = start; y < height; y += step)
            {
                Array.Copy(src, row * width, dst, y * width, width);
                row++;
            }
        }
        return dst;
    }
}
