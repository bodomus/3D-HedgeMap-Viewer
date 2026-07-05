using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using Microsoft.Win32;
using ThreeDHViewr.Core;

namespace ThreeDHViewr.App;

public partial class MainWindow : Window
{
    private const int MaxPreviewSamplesPerAxis = 241;

    private readonly HeightmapPngService _pngService = new();
    private HeightmapDocument? _currentDocument;
    private ModelVisual3D? _terrainVisual;

    public MainWindow()
    {
        InitializeComponent();
        TargetSizeComboBox.ItemsSource = UnrealHeightmapSizes.SupportedSizes;
        TargetSizeComboBox.SelectedItem = 1009;
        UpdateHeightScaleText();
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open heightmap PNG",
            Filter = "PNG files (*.png)|*.png|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            _currentDocument = _pngService.Load(dialog.FileName);
            CropXTextBox.Text = "0";
            CropYTextBox.Text = "0";
            CropWidthTextBox.Text = _currentDocument.Width.ToString(CultureInfo.InvariantCulture);
            CropHeightTextBox.Text = _currentDocument.Height.ToString(CultureInfo.InvariantCulture);

            var nearestSize = UnrealHeightmapSizes.GetNearestSize(Math.Max(_currentDocument.Width, _currentDocument.Height));
            TargetSizeComboBox.SelectedItem = nearestSize;

            RebuildTerrain();
            UpdateFileInfo();
            SetStatus("PNG loaded.");
        }
        catch (Exception ex)
        {
            ShowError("Could not open PNG.", ex);
        }
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            SetStatus("Open a PNG first.");
            return;
        }

        var exportDocument = _currentDocument;

        if (!exportDocument.Metadata.IsUnrealCompatibleSize)
        {
            var targetSize = GetSelectedTargetSize();
            var result = MessageBox.Show(
                this,
                $"Current size is {exportDocument.Width}x{exportDocument.Height}. Export as UE-compatible {targetSize}x{targetSize}?",
                "Resize before export",
                MessageBoxButton.OKCancel,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.OK)
            {
                return;
            }

            exportDocument = HeightmapProcessor.ResizeNearest(exportDocument, targetSize);
        }

        var sourceName = Path.GetFileNameWithoutExtension(exportDocument.SourcePath) ?? "heightmap";
        var dialog = new SaveFileDialog
        {
            Title = "Export UE5 16-bit PNG",
            FileName = $"{sourceName}_UE5_16bit.png",
            Filter = "PNG files (*.png)|*.png"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            _pngService.SaveAs16BitGrayscalePng(exportDocument, dialog.FileName);
            SetStatus($"Exported {exportDocument.Width}x{exportDocument.Height} 16-bit grayscale PNG.");
        }
        catch (Exception ex)
        {
            ShowError("Could not export PNG.", ex);
        }
    }

    private void ResizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            SetStatus("Open a PNG first.");
            return;
        }

        var targetSize = GetSelectedTargetSize();
        _currentDocument = HeightmapProcessor.ResizeNearest(_currentDocument, targetSize);
        CropXTextBox.Text = "0";
        CropYTextBox.Text = "0";
        CropWidthTextBox.Text = targetSize.ToString(CultureInfo.InvariantCulture);
        CropHeightTextBox.Text = targetSize.ToString(CultureInfo.InvariantCulture);

        RebuildTerrain();
        UpdateFileInfo();
        SetStatus($"Resized to {targetSize}x{targetSize}.");
    }

    private void ApplyProcessingButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            SetStatus("Open a PNG first.");
            return;
        }

        var options = new HeightmapProcessingOptions(
            NormalizeCheckBox.IsChecked == true,
            InvertCheckBox.IsChecked == true,
            SmoothPasses: (int)Math.Round(SmoothSlider.Value));

        _currentDocument = HeightmapProcessor.Apply(_currentDocument, options);
        RebuildTerrain();
        UpdateFileInfo();
        SetStatus("Processing applied.");
    }

    private void CropButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            SetStatus("Open a PNG first.");
            return;
        }

        if (!TryReadCrop(out var x, out var y, out var width, out var height))
        {
            SetStatus("Crop values must be valid integers.");
            return;
        }

        try
        {
            _currentDocument = HeightmapProcessor.Crop(_currentDocument, x, y, width, height);
            CropXTextBox.Text = "0";
            CropYTextBox.Text = "0";
            CropWidthTextBox.Text = _currentDocument.Width.ToString(CultureInfo.InvariantCulture);
            CropHeightTextBox.Text = _currentDocument.Height.ToString(CultureInfo.InvariantCulture);
            RebuildTerrain();
            UpdateFileInfo();
            SetStatus($"Cropped to {_currentDocument.Width}x{_currentDocument.Height}.");
        }
        catch (Exception ex)
        {
            ShowError("Could not crop heightmap.", ex);
        }
    }

    private void ResetViewButton_Click(object sender, RoutedEventArgs e)
    {
        Viewport.ZoomExtents();
    }

    private void HeightScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdateHeightScaleText();

        if (_currentDocument is not null)
        {
            RebuildTerrain(zoomExtents: false);
        }
    }

    private void RebuildTerrain(bool zoomExtents = true)
    {
        if (_currentDocument is null)
        {
            return;
        }

        if (_terrainVisual is not null)
        {
            Viewport.Children.Remove(_terrainVisual);
        }

        _terrainVisual = new ModelVisual3D
        {
            Content = BuildTerrainModel(_currentDocument, HeightScaleSlider.Value)
        };

        Viewport.Children.Add(_terrainVisual);

        if (zoomExtents)
        {
            Viewport.ZoomExtents();
        }
    }

    private static GeometryModel3D BuildTerrainModel(HeightmapDocument document, double heightScale)
    {
        var step = Math.Max(1, (int)Math.Ceiling(Math.Max(document.Width, document.Height) / (double)MaxPreviewSamplesPerAxis));
        var xSamples = BuildSampleIndices(document.Width, step);
        var ySamples = BuildSampleIndices(document.Height, step);
        var mesh = new MeshGeometry3D();

        for (var yIndex = 0; yIndex < ySamples.Count; yIndex++)
        {
            var y = ySamples[yIndex];
            for (var xIndex = 0; xIndex < xSamples.Count; xIndex++)
            {
                var x = xSamples[xIndex];
                var centeredX = x - ((document.Width - 1) / 2.0);
                var centeredZ = y - ((document.Height - 1) / 2.0);
                var height = document.GetValue(x, y) / (double)ushort.MaxValue * heightScale;
                mesh.Positions.Add(new Point3D(centeredX, height, centeredZ));
            }
        }

        var columns = xSamples.Count;
        var rows = ySamples.Count;

        for (var y = 0; y < rows - 1; y++)
        {
            for (var x = 0; x < columns - 1; x++)
            {
                var topLeft = (y * columns) + x;
                var topRight = topLeft + 1;
                var bottomLeft = topLeft + columns;
                var bottomRight = bottomLeft + 1;

                mesh.TriangleIndices.Add(topLeft);
                mesh.TriangleIndices.Add(bottomLeft);
                mesh.TriangleIndices.Add(topRight);
                mesh.TriangleIndices.Add(topRight);
                mesh.TriangleIndices.Add(bottomLeft);
                mesh.TriangleIndices.Add(bottomRight);
            }
        }

        var material = MaterialHelper.CreateMaterial(Color.FromRgb(118, 170, 125), 0.35);

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material
        };
    }

    private static List<int> BuildSampleIndices(int length, int step)
    {
        var indices = new List<int>();

        for (var value = 0; value < length; value += step)
        {
            indices.Add(value);
        }

        if (indices[^1] != length - 1)
        {
            indices.Add(length - 1);
        }

        return indices;
    }

    private int GetSelectedTargetSize()
    {
        return TargetSizeComboBox.SelectedItem is int size ? size : 1009;
    }

    private bool TryReadCrop(out int x, out int y, out int width, out int height)
    {
        return int.TryParse(CropXTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out x)
            & int.TryParse(CropYTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out y)
            & int.TryParse(CropWidthTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out width)
            & int.TryParse(CropHeightTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out height);
    }

    private void UpdateFileInfo()
    {
        if (_currentDocument is null)
        {
            FileInfoTextBlock.Text = "No PNG loaded";
            return;
        }

        var metadata = _currentDocument.Metadata;
        var ueStatus = metadata.IsUnrealCompatibleSize ? "UE-compatible size" : "Needs resize for UE";
        var previewStep = Math.Max(1, (int)Math.Ceiling(Math.Max(_currentDocument.Width, _currentDocument.Height) / (double)MaxPreviewSamplesPerAxis));

        FileInfoTextBlock.Text =
            $"{Path.GetFileName(_currentDocument.SourcePath) ?? "Unsaved heightmap"}\n" +
            $"{_currentDocument.Width}x{_currentDocument.Height}, {metadata.BitDepth}-bit, {metadata.ColorType}, {metadata.ColorSpace}\n" +
            $"{ueStatus}\n" +
            $"Preview sampling step: {previewStep}";
    }

    private void UpdateHeightScaleText()
    {
        if (HeightScaleTextBlock is not null)
        {
            HeightScaleTextBlock.Text = $"{HeightScaleSlider.Value:0} world units";
        }
    }

    private void SetStatus(string message)
    {
        StatusTextBlock.Text = message;
    }

    private void ShowError(string title, Exception ex)
    {
        SetStatus($"{title} {ex.Message}");
        MessageBox.Show(this, ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
