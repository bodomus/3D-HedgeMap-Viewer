using ImageMagick;

namespace ThreeDHViewr.Core;

public sealed class HeightmapPngService
{
    public HeightmapDocument Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var image = new MagickImage(path);
        image.AutoOrient();

        var width = checked((int)image.Width);
        var height = checked((int)image.Height);
        var values = new ushort[width * height];

        using var pixels = image.GetPixels();

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var pixel = pixels.GetValue(x, y);
                values[(y * width) + x] = ToHeightValue(pixel ?? []);
            }
        }

        var metadata = new HeightmapMetadata(
            width,
            height,
            checked((int)image.Depth),
            image.ColorType.ToString(),
            image.ColorSpace.ToString(),
            image.HasAlpha,
            image.Format.ToString());

        return new HeightmapDocument(path, width, height, values, metadata);
    }

    public void SaveAs16BitGrayscalePng(HeightmapDocument document, string path)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var image = new MagickImage(MagickColors.Black, (uint)document.Width, (uint)document.Height)
        {
            Depth = 16,
            ColorType = ColorType.Grayscale,
            ColorSpace = ColorSpace.Gray,
            Format = MagickFormat.Png
        };

        using var pixels = image.GetPixels();

        for (var y = 0; y < document.Height; y++)
        {
            for (var x = 0; x < document.Width; x++)
            {
                var value = document.GetValue(x, y);
                pixels.SetPixel(x, y, [value]);
            }
        }

        image.Strip();
        image.Write(path, MagickFormat.Png);
    }

    private static ushort ToHeightValue(ushort[] pixel)
    {
        if (pixel.Length == 0)
        {
            return 0;
        }

        if (pixel.Length == 1)
        {
            return pixel[0];
        }

        var red = pixel[0];
        var green = pixel.Length > 1 ? pixel[1] : red;
        var blue = pixel.Length > 2 ? pixel[2] : red;

        return (ushort)Math.Round((0.2126 * red) + (0.7152 * green) + (0.0722 * blue));
    }
}
