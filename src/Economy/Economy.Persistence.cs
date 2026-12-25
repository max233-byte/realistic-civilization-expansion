using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;

public static partial class Economy
{
    public static void Load(SimpleGrid<LandTile> current, string encoded)
    {
        grid = current;
        development = null;
        damage = null;
        nations = new ConditionalWeakTable<Nation, Census>();
        if (current == null || current.width <= 0 || current.height <= 0 || (long)current.width * current.height > 16000000)
            return;
        int count = current.width * current.height;
        development = new float[count];
        damage = new float[count];
        Decode(encoded, development, damage);
    }

    public static string Encode(float[] dev, float[] scars)
    {
        if (dev == null || scars == null || dev.Length != scars.Length)
            return null;
        var bytes = new byte[checked(dev.Length * 8)];
        Buffer.BlockCopy(dev, 0, bytes, 0, dev.Length * 4);
        Buffer.BlockCopy(scars, 0, bytes, dev.Length * 4, dev.Length * 4);
        using (var stream = new MemoryStream())
        {
            using (var zip = new DeflateStream(stream, CompressionMode.Compress, true))
                zip.Write(bytes, 0, bytes.Length);
            return Convert.ToBase64String(stream.ToArray());
        }
    }

    public static bool Decode(string encoded, float[] dev, float[] scars)
    {
        if (string.IsNullOrEmpty(encoded) || dev == null || scars == null || dev.Length != scars.Length)
            return false;
        try
        {
            var bytes = new byte[checked(dev.Length * 8)];
            using (var stream = new MemoryStream(Convert.FromBase64String(encoded)))
            using (var zip = new DeflateStream(stream, CompressionMode.Decompress))
            {
                int read = 0;
                while (read < bytes.Length)
                {
                    int n = zip.Read(bytes, read, bytes.Length - read);
                    if (n == 0)
                        return false;
                    read += n;
                }

                if (zip.ReadByte() != -1)
                    return false;
            }

            Buffer.BlockCopy(bytes, 0, dev, 0, dev.Length * 4);
            Buffer.BlockCopy(bytes, dev.Length * 4, scars, 0, dev.Length * 4);
            for (int i = 0; i < dev.Length; i++)
            {
                if (float.IsNaN(dev[i]) || float.IsInfinity(dev[i]) || dev[i] < 0 || dev[i] > 3.5f)
                    dev[i] = 0;
                if (dev[i] > 0 && dev[i] < .35f)
                    dev[i] = .35f;
                scars[i] = (float)Clamp(scars[i], 0, .8);
            }

            return true;
        }
        catch (FormatException)
        {
        }
        catch (InvalidDataException)
        {
        }
        catch (IOException)
        {
        }
        catch (OverflowException)
        {
        }

        return false;
    }

    public static string Save()
    {
        return grid == Map.grid ? Encode(development, damage) : null;
    }
}
