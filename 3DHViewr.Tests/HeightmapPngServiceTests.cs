using ImageMagick;
using ThreeDHViewr.Core;

namespace ThreeDHViewr.Tests;

public sealed class HeightmapPngServiceTests
{
    private readonly HeightmapPngService _service = new();

    [Fact]
    public void Load_ReadsRgbPngAndConvertsToDeterministicHeight()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");

        try
        {
            using (var image = new MagickImage(MagickColors.Black, 2, 1))
            {
                using var pixels = image.GetPixels();
                pixels.SetPixel(0, 0, [ushort.MaxValue, 0, 0]);
                pixels.SetPixel(1, 0, [0, ushort.MaxValue, 0]);
                image.Write(path, MagickFormat.Png);
            }

            var document = _service.Load(path);

            Assert.Equal(2, document.Width);
            Assert.Equal(1, document.Height);
            Assert.Equal((ushort)13933, document.Values[0]);
            Assert.Equal((ushort)46871, document.Values[1]);
            Assert.False(document.Metadata.HasAlpha);
        }
        finally
        {
            TryDelete(path);
        }
    }

    [Fact]
    public void SaveAs16BitGrayscalePng_WritesReadableSixteenBitPng()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        var document = new HeightmapDocument(
            null,
            2,
            2,
            [0, 1024, 32768, 65535],
            new HeightmapMetadata(2, 2, 16, "Grayscale", "Gray", false, "Png"));

        try
        {
            _service.SaveAs16BitGrayscalePng(document, path);

            using var info = new MagickImage(path);
            var roundtrip = _service.Load(path);

            Assert.Equal(16, checked((int)info.Depth));
            Assert.Equal(ColorType.Grayscale, info.ColorType);
            Assert.Equal(document.Values, roundtrip.Values);
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void TryDelete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
