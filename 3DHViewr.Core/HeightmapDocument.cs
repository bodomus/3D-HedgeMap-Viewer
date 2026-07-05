namespace ThreeDHViewr.Core;

public sealed record HeightmapDocument(
    string? SourcePath,
    int Width,
    int Height,
    ushort[] Values,
    HeightmapMetadata Metadata)
{
    public int PixelCount => Width * Height;

    public ushort GetValue(int x, int y) => Values[(y * Width) + x];

    public HeightmapDocument WithValues(ushort[] values, int width, int height, HeightmapMetadata? metadata = null)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Length != width * height)
        {
            throw new ArgumentException("Height values length must match width * height.", nameof(values));
        }

        return this with
        {
            Width = width,
            Height = height,
            Values = values,
            Metadata = metadata ?? Metadata with { Width = width, Height = height }
        };
    }
}
