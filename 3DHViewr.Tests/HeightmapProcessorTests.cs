using ThreeDHViewr.Core;

namespace ThreeDHViewr.Tests;

public sealed class HeightmapProcessorTests
{
    [Fact]
    public void Normalize_ExpandsValuesToFullRange()
    {
        var result = HeightmapProcessor.Normalize([10, 20, 30]);

        Assert.Equal([0, 32768, 65535], result);
    }

    [Fact]
    public void Invert_FlipsSixteenBitValues()
    {
        var result = HeightmapProcessor.Invert([0, 1000, 65535]);

        Assert.Equal([65535, 64535, 0], result);
    }

    [Fact]
    public void ResizeNearest_ProducesTargetSquare()
    {
        var document = CreateDocument(2, 2, [0, 100, 200, 300]);

        var resized = HeightmapProcessor.ResizeNearest(document, 3);

        Assert.Equal(3, resized.Width);
        Assert.Equal(3, resized.Height);
        Assert.Equal(9, resized.Values.Length);
        Assert.Equal(0, resized.GetValue(0, 0));
        Assert.Equal(300, resized.GetValue(2, 2));
    }

    [Fact]
    public void Crop_ReturnsRequestedRectangle()
    {
        var document = CreateDocument(3, 3, [1, 2, 3, 4, 5, 6, 7, 8, 9]);

        var cropped = HeightmapProcessor.Crop(document, 1, 1, 2, 2);

        Assert.Equal(2, cropped.Width);
        Assert.Equal(2, cropped.Height);
        Assert.Equal([5, 6, 8, 9], cropped.Values);
    }

    [Fact]
    public void UnrealHeightmapSizes_KnowsCommonSizes()
    {
        Assert.True(UnrealHeightmapSizes.IsSupported(1009, 1009));
        Assert.False(UnrealHeightmapSizes.IsSupported(1000, 1009));
        Assert.Equal(1009, UnrealHeightmapSizes.GetNearestSize(1100));
    }

    private static HeightmapDocument CreateDocument(int width, int height, ushort[] values)
    {
        return new HeightmapDocument(
            null,
            width,
            height,
            values,
            new HeightmapMetadata(width, height, 16, "Grayscale", "Gray", false, "Png"));
    }
}
