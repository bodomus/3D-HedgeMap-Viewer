namespace ThreeDHViewr.Core;

public static class HeightmapProcessor
{
    public static HeightmapDocument Apply(HeightmapDocument document, HeightmapProcessingOptions options)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);

        var values = document.Values.ToArray();

        if (options.Normalize)
        {
            values = Normalize(values);
        }

        if (options.Invert)
        {
            values = Invert(values);
        }

        for (var i = 0; i < options.SmoothPasses; i++)
        {
            values = Smooth(values, document.Width, document.Height);
        }

        return document.WithValues(values, document.Width, document.Height);
    }

    public static ushort[] Normalize(IReadOnlyList<ushort> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Count == 0)
        {
            return [];
        }

        var min = values.Min();
        var max = values.Max();

        if (min == max)
        {
            return Enumerable.Repeat((ushort)0, values.Count).ToArray();
        }

        var range = max - min;
        var normalized = new ushort[values.Count];

        for (var i = 0; i < values.Count; i++)
        {
            normalized[i] = (ushort)Math.Round((values[i] - min) * (double)ushort.MaxValue / range);
        }

        return normalized;
    }

    public static ushort[] Invert(IReadOnlyList<ushort> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var inverted = new ushort[values.Count];

        for (var i = 0; i < values.Count; i++)
        {
            inverted[i] = (ushort)(ushort.MaxValue - values[i]);
        }

        return inverted;
    }

    public static ushort[] Smooth(IReadOnlyList<ushort> values, int width, int height)
    {
        ValidateDimensions(values, width, height);

        var smoothed = new ushort[values.Count];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var sum = 0L;
                var count = 0;

                for (var yy = Math.Max(0, y - 1); yy <= Math.Min(height - 1, y + 1); yy++)
                {
                    for (var xx = Math.Max(0, x - 1); xx <= Math.Min(width - 1, x + 1); xx++)
                    {
                        sum += values[(yy * width) + xx];
                        count++;
                    }
                }

                smoothed[(y * width) + x] = (ushort)Math.Round(sum / (double)count);
            }
        }

        return smoothed;
    }

    public static HeightmapDocument ResizeNearest(HeightmapDocument document, int targetSize)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (targetSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetSize), "Target size must be positive.");
        }

        var resized = new ushort[targetSize * targetSize];

        for (var y = 0; y < targetSize; y++)
        {
            var sourceY = targetSize == 1
                ? 0
                : (int)Math.Round(y * (document.Height - 1) / (double)(targetSize - 1));

            for (var x = 0; x < targetSize; x++)
            {
                var sourceX = targetSize == 1
                    ? 0
                    : (int)Math.Round(x * (document.Width - 1) / (double)(targetSize - 1));

                resized[(y * targetSize) + x] = document.GetValue(sourceX, sourceY);
            }
        }

        var metadata = document.Metadata with
        {
            Width = targetSize,
            Height = targetSize
        };

        return document.WithValues(resized, targetSize, targetSize, metadata);
    }

    public static HeightmapDocument Crop(HeightmapDocument document, int x, int y, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (x < 0 || y < 0 || width <= 0 || height <= 0 || x + width > document.Width || y + height > document.Height)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Crop rectangle must be inside the source heightmap.");
        }

        var cropped = new ushort[width * height];

        for (var row = 0; row < height; row++)
        {
            Array.Copy(document.Values, ((y + row) * document.Width) + x, cropped, row * width, width);
        }

        var metadata = document.Metadata with
        {
            Width = width,
            Height = height
        };

        return document.WithValues(cropped, width, height, metadata);
    }

    private static void ValidateDimensions(IReadOnlyList<ushort> values, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Width and height must be positive.");
        }

        if (values.Count != width * height)
        {
            throw new ArgumentException("Height values length must match width * height.", nameof(values));
        }
    }
}
