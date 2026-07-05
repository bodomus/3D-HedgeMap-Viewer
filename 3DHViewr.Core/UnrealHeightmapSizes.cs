namespace ThreeDHViewr.Core;

public static class UnrealHeightmapSizes
{
    public static readonly int[] SupportedSizes = [505, 1009, 2017, 4033, 8129];

    public static bool IsSupported(int width, int height)
    {
        return width == height && SupportedSizes.Contains(width);
    }

    public static int GetNearestSize(int size)
    {
        return SupportedSizes
            .OrderBy(candidate => Math.Abs(candidate - size))
            .ThenBy(candidate => candidate)
            .First();
    }
}
