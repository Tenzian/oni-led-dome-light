// Generates the art in anim/ from the installed game: one copy per colour of the Gravitas "LED
// Light" prop (GravitasLabLight), with its purple glass recoloured.
//
// Run from the repository root:  dotnet run --file tools/GenerateAnims.cs
// If the game is not at the default path:
//     dotnet run --file tools/GenerateAnims.cs -- "<game folder>\OxygenNotIncluded_Data"
//
// The art belongs to Klei, so neither it nor the output is committed.
//
// The glass is the only purple in the lit dome (light_bloom), the unlit dome (light_off) and the
// lower part of the icon (ui). The purple stripe on the housing is left alone. The source anim
// names its states the wrong way round for a working light, with the glowing dome in "off", so the
// two names are swapped. The build name is changed per colour, because the game batches anims by
// build name and two files must not share one.
//
// The glass colours here must match DomeLightColours.cs, which holds the matching light colours.
// White is not a blueprint there, it is the art the building has without one.
using System.IO.Compression;
using System.Text;

const string SourceName = "gravitas_lab_light";
const string OutputName = "ledDomeLight";
const string AssetsFile = "sharedassets0.assets";

// Rows of the "ui" symbol above this one are the housing.
const int IconGlassTop = 45;

var colours = new (string Name, byte R, byte G, byte B)[]
{
    ("Red", 255, 40, 40),
    ("Green", 40, 230, 70),
    ("Blue", 50, 90, 255),
    ("Cyan", 0, 233, 255),
    ("Magenta", 255, 0, 220),
    ("Yellow", 255, 235, 40),
    ("Violet", 150, 60, 255),
    ("Orange", 255, 140, 0),
    ("White", 255, 255, 255),
};

var dataDir = args.Length > 0
    ? args[0]
    : @"D:\Games\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data";
var assets = File.ReadAllBytes(Path.Combine(dataDir, AssetsFile));

var build = ReadTextAsset(assets, SourceName + "_build");
var anim = SwapAnimNames(ReadTextAsset(assets, SourceName + "_anim"), "off", "on");
var atlas = ReadTexture(assets, dataDir, SourceName + "_0", out var width, out var height);
var symbols = ReadSymbolRects(build, width, height);

foreach (var (name, r, g, b) in colours)
{
    var newName = OutputName + name;
    var outDir = Path.Combine("anim", "assets", newName);
    Directory.CreateDirectory(outDir);

    var recoloured = (byte[])atlas.Clone();
    RecolourGlass(recoloured, width, symbols["light_bloom"], 0, (r, g, b));
    RecolourGlass(recoloured, width, symbols["light_off"], 0, (r, g, b));
    RecolourGlass(recoloured, width, symbols["ui"], IconGlassTop, (r, g, b));

    File.WriteAllBytes(Path.Combine(outDir, newName + ".png"), EncodePng(recoloured, width, height));
    File.WriteAllBytes(Path.Combine(outDir, newName + "_anim.bytes"), anim);
    File.WriteAllBytes(Path.Combine(outDir, newName + "_build.bytes"), RenameBuild(build, SourceName, newName));
    Console.WriteLine($"Wrote {outDir}");
}

static byte[] DecodeDxt5(byte[] dxt, int width, int height)
{
    var pixels = new byte[width * height * 4];
    for (var block = 0; block < width / 4 * (height / 4); block++)
    {
        var p = block * 16;
        int a0 = dxt[p], a1 = dxt[p + 1];
        var alphaBits = BitConverter.ToUInt64(dxt, p) >> 16;
        var c0 = Rgb565(BitConverter.ToUInt16(dxt, p + 8));
        var c1 = Rgb565(BitConverter.ToUInt16(dxt, p + 10));
        var colourBits = BitConverter.ToUInt32(dxt, p + 12);
        for (var i = 0; i < 16; i++)
        {
            var ai = (int)((alphaBits >> (3 * i)) & 7);
            var alpha = ai switch
            {
                0 => a0,
                1 => a1,
                _ when a0 > a1 => ((8 - ai) * a0 + (ai - 1) * a1) / 7,
                6 => 0,
                7 => 255,
                _ => ((6 - ai) * a0 + (ai - 1) * a1) / 5,
            };
            var (r, g, b) = ((colourBits >> (2 * i)) & 3) switch
            {
                0 => c0,
                1 => c1,
                2 => ((2 * c0.R + c1.R) / 3, (2 * c0.G + c1.G) / 3, (2 * c0.B + c1.B) / 3),
                _ => ((c0.R + 2 * c1.R) / 3, (c0.G + 2 * c1.G) / 3, (c0.B + 2 * c1.B) / 3),
            };

            // Unity stores textures bottom row first.
            var x = (block % (width / 4)) * 4 + i % 4;
            var y = height - 1 - (block / (width / 4) * 4 + i / 4);
            var o = (y * width + x) * 4;
            (pixels[o], pixels[o + 1], pixels[o + 2], pixels[o + 3]) = ((byte)r, (byte)g, (byte)b, (byte)alpha);
        }
    }

    return pixels;
}

static byte[] EncodePng(byte[] pixels, int width, int height)
{
    var stride = width * 4;
    var filtered = new byte[height * (stride + 1)];
    for (var y = 0; y < height; y++)
    {
        Buffer.BlockCopy(pixels, y * stride, filtered, y * (stride + 1) + 1, stride);
    }

    var compressed = new MemoryStream();
    using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
    {
        zlib.Write(filtered);
    }

    var output = new MemoryStream();
    output.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
    var header = new byte[13];
    WriteInt32BigEndian(header, 0, width);
    WriteInt32BigEndian(header, 4, height);
    header[8] = 8; // bit depth
    header[9] = 6; // RGBA
    WriteChunk(output, "IHDR", header);
    WriteChunk(output, "IDAT", compressed.ToArray());
    WriteChunk(output, "IEND", Array.Empty<byte>());
    return output.ToArray();
}

// Offset of the data that follows a serialised Unity object name: int32 length, the characters,
// then padding to four bytes.
static int FindObject(byte[] assets, string name)
{
    var bytes = Encoding.ASCII.GetBytes(name);
    var needle = BitConverter.GetBytes(bytes.Length).Concat(bytes).ToArray();
    var at = assets.AsSpan().IndexOf(needle);
    if (at < 0)
    {
        throw new InvalidDataException($"'{name}' is not in {AssetsFile}. Has the game changed?");
    }

    return at + 4 + ((bytes.Length + 3) & ~3);
}

static void RecolourGlass(byte[] pixels, int width, (int Left, int Top, int Right, int Bottom) rect, int skipRows, (byte R, byte G, byte B) target)
{
    for (var y = rect.Top + skipRows; y < rect.Bottom; y++)
    {
        for (var x = rect.Left; x < rect.Right; x++)
        {
            var i = (y * width + x) * 4;
            var (r, g, b) = (pixels[i], pixels[i + 1], pixels[i + 2]);
            if (pixels[i + 3] == 0 || r * 4 <= g * 5 || b * 4 <= g * 5)
            {
                continue;
            }

            // Keeps the source's shading, and its paler centre as a highlight.
            var max = Math.Max(r, b);
            var value = max / 255.0;
            var white = Math.Max(0, (double)g / max - 0.38) * 2;
            pixels[i] = Shade(target.R, value, white);
            pixels[i + 1] = Shade(target.G, value, white);
            pixels[i + 2] = Shade(target.B, value, white);
        }
    }
}

// Layout: "BILD", int32 version, int32 symbol count, int32 frame count, int32 name length, name,
// then data that does not refer to the name.
static byte[] RenameBuild(byte[] build, string oldName, string newName)
{
    const int NameLengthOffset = 16;
    var oldLength = BitConverter.ToInt32(build, NameLengthOffset);
    if (Encoding.ASCII.GetString(build, NameLengthOffset + 4, oldLength) != oldName)
    {
        throw new InvalidDataException($"Build name is not '{oldName}'.");
    }

    var output = new MemoryStream();
    output.Write(build, 0, NameLengthOffset);
    output.Write(BitConverter.GetBytes(newName.Length));
    output.Write(Encoding.ASCII.GetBytes(newName));
    var restOffset = NameLengthOffset + 4 + oldLength;
    output.Write(build, restOffset, build.Length - restOffset);
    return output.ToArray();
}

static (int R, int G, int B) Rgb565(int c)
{
    return (((c >> 11) * 527 + 23) >> 6, (((c >> 5) & 63) * 259 + 33) >> 6, ((c & 31) * 527 + 23) >> 6);
}

// Pixel rectangle of each symbol's first frame, by symbol name.
static Dictionary<string, (int Left, int Top, int Right, int Bottom)> ReadSymbolRects(byte[] build, int width, int height)
{
    var reader = new BinaryReader(new MemoryStream(build));
    reader.ReadBytes(8);
    var symbolCount = reader.ReadInt32();
    reader.ReadInt32();
    ReadString(reader);

    var rects = new List<(int Hash, (int, int, int, int) Rect)>();
    for (var symbol = 0; symbol < symbolCount; symbol++)
    {
        var hash = reader.ReadInt32();
        reader.ReadBytes(12);
        var frameCount = reader.ReadInt32();
        for (var frame = 0; frame < frameCount; frame++)
        {
            // Source frame, duration, image index, then pivot and size as four floats.
            reader.ReadBytes(28);
            var (u1, v1, u2, v2) = (reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            if (frame == 0)
            {
                rects.Add((hash, ((int)(u1 * width), (int)(v1 * height), (int)Math.Ceiling(u2 * width), (int)Math.Ceiling(v2 * height))));
            }
        }
    }

    var names = new Dictionary<int, string>();
    for (var i = reader.ReadInt32(); i > 0; i--)
    {
        var hash = reader.ReadInt32();
        names[hash] = ReadString(reader);
    }

    return rects.ToDictionary(entry => names[entry.Hash], entry => entry.Rect);
}

static byte[] ReadTextAsset(byte[] assets, string name)
{
    var at = FindObject(assets, name);
    return assets.AsSpan(at + 4, BitConverter.ToInt32(assets, at)).ToArray();
}

// Texture2D fields after the name: one int32 of flags, width, height, data size, mips stripped,
// format. The pixels are in the .resS file named further on, preceded by int64 offset and int32
// size.
static byte[] ReadTexture(byte[] assets, string dataDir, string name, out int width, out int height)
{
    const int Dxt5 = 12;
    var at = FindObject(assets, name);
    width = BitConverter.ToInt32(assets, at + 4);
    height = BitConverter.ToInt32(assets, at + 8);
    if (BitConverter.ToInt32(assets, at + 20) != Dxt5)
    {
        throw new InvalidDataException($"'{name}' is no longer a DXT5 texture.");
    }

    var path = assets.AsSpan(at, 200).IndexOf(Encoding.ASCII.GetBytes(AssetsFile + ".resS"));
    if (path < 0)
    {
        throw new InvalidDataException($"'{name}' has no streamed data.");
    }

    var dxt = new byte[width * height];
    using var stream = File.OpenRead(Path.Combine(dataDir, AssetsFile + ".resS"));
    stream.Position = BitConverter.ToInt64(assets, at + path - 16);
    stream.ReadExactly(dxt);
    return DecodeDxt5(dxt, width, height);
}

static string ReadString(BinaryReader reader)
{
    return Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32()));
}

static byte Shade(byte channel, double value, double white)
{
    return (byte)Math.Round(value * (channel * (1 - white) + 255 * white));
}

// Layout: "ANIM", three int32, int32 anim count, then per anim its name, name hash, frame rate and
// frames. Each frame is a bounding box and elements of 60 bytes each. Only the two (name, hash)
// records change places.
static byte[] SwapAnimNames(byte[] anim, string first, string second)
{
    var records = new Dictionary<string, (int Start, int Length)>();
    var reader = new BinaryReader(new MemoryStream(anim));
    reader.ReadBytes(16);
    for (var i = reader.ReadInt32(); i > 0; i--)
    {
        var start = (int)reader.BaseStream.Position;
        var name = ReadString(reader);
        reader.ReadInt32();
        records[name] = (start, (int)reader.BaseStream.Position - start);
        reader.ReadSingle();
        for (var frame = reader.ReadInt32(); frame > 0; frame--)
        {
            reader.ReadBytes(16);
            var elements = reader.ReadInt32();
            reader.ReadBytes(elements * 60);
        }
    }

    var a = records[first];
    var b = records[second];
    if (a.Start > b.Start)
    {
        (a, b) = (b, a);
    }

    var output = new MemoryStream();
    output.Write(anim, 0, a.Start);
    output.Write(anim, b.Start, b.Length);
    output.Write(anim, a.Start + a.Length, b.Start - a.Start - a.Length);
    output.Write(anim, a.Start, a.Length);
    output.Write(anim, b.Start + b.Length, anim.Length - b.Start - b.Length);
    return output.ToArray();
}

static void WriteChunk(Stream output, string type, byte[] data)
{
    var typeBytes = Encoding.ASCII.GetBytes(type);
    var lengthBytes = new byte[4];
    WriteInt32BigEndian(lengthBytes, 0, data.Length);
    output.Write(lengthBytes);
    output.Write(typeBytes);
    output.Write(data);

    var crc = 0xFFFFFFFFu;
    foreach (var value in typeBytes.Concat(data))
    {
        crc ^= value;
        for (var bit = 0; bit < 8; bit++)
        {
            crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
    }

    var crcBytes = new byte[4];
    WriteInt32BigEndian(crcBytes, 0, (int)~crc);
    output.Write(crcBytes);
}

static void WriteInt32BigEndian(byte[] bytes, int pos, int value)
{
    bytes[pos] = (byte)(value >> 24);
    bytes[pos + 1] = (byte)(value >> 16);
    bytes[pos + 2] = (byte)(value >> 8);
    bytes[pos + 3] = (byte)value;
}
