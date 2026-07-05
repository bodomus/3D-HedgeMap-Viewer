# 3D HedgeMap Viewer

Windows desktop viewer for PNG heightmaps with UE5-oriented 16-bit grayscale PNG export.

## Projects

- `3DHViewr.App` - WPF UI and HelixToolkit terrain preview.
- `3DHViewr.Core` - heightmap loading, processing, resizing, cropping, and export.
- `3DHViewr.Tests` - focused xUnit coverage for heightmap behavior.

## Tooling paths

Keep source files under `J:\Projects\c#\3dViewer\3D HedgeMap Viewer`.
Before running .NET commands, redirect temporary and package paths to `A:`.

```powershell
$env:TEMP='A:\CodexTemp\Temp'
$env:TMP='A:\CodexTemp\Temp'
$env:NUGET_PACKAGES='A:\CodexTemp\NuGetPackages'
$env:DOTNET_CLI_HOME='A:\CodexTemp\DotNetHome'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
```

## Commands

```powershell
dotnet build '.\3DHViewr.slnx'
dotnet test '.\3DHViewr.slnx'
dotnet run --project '.\3DHViewr.App\3DHViewr.App.csproj'
```

## v1 behavior

- Open PNG heightmaps, including grayscale and RGB/RGBA images.
- Preview terrain in 3D with orbit, zoom, pan, and reset view.
- Resize to common UE Landscape sizes: `505`, `1009`, `2017`, `4033`, `8129`.
- Apply basic processing: invert, normalize, smooth, crop.
- Export UE5-oriented `16-bit grayscale PNG`.
