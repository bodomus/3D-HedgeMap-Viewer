namespace ThreeDHViewr.Core;

public sealed record HeightmapMetadata(
    int Width,
    int Height,
    int BitDepth,
    string ColorType,
    string ColorSpace,
    bool HasAlpha,
    string Format)
{
    public bool IsUnrealCompatibleSize => UnrealHeightmapSizes.IsSupported(Width, Height);
}
