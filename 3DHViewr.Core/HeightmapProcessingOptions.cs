namespace ThreeDHViewr.Core;

public sealed record HeightmapProcessingOptions(
    bool Normalize = false,
    bool Invert = false,
    int SmoothPasses = 0);
