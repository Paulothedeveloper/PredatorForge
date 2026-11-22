using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PredatorForge.Ui;

/// <summary>
/// Writes a multi-size .ico from a vector drawing, so the app icon is produced from the same
/// geometry as the mark on screen and never drifts from it. Each size is drawn on its own (not
/// scaled down from the biggest), stored as PNG inside the .ico (valid since Windows Vista).
/// </summary>
public static class IconWriter
{
    public static readonly int[] Sizes = { 16, 24, 32, 48, 64, 128, 256 };

    /// <summary>draw(dc, size) paints one square icon of that many pixels.</summary>
    public static void Save(string path, Action<DrawingContext, int> draw, IEnumerable<int>? sizes = null)
    {
        var images = new List<(int size, byte[] png)>();
        foreach (int size in sizes ?? Sizes)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) draw(dc, size);
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var ms = new MemoryStream();
            encoder.Save(ms);
            images.Add((size, ms.ToArray()));
        }

        using var file = new BinaryWriter(File.Create(path));
        file.Write((short)0); file.Write((short)1); file.Write((short)images.Count);
        int offset = 6 + 16 * images.Count;
        foreach (var (size, png) in images)
        {
            file.Write((byte)(size >= 256 ? 0 : size)); file.Write((byte)(size >= 256 ? 0 : size));
            file.Write((byte)0); file.Write((byte)0);
            file.Write((short)1); file.Write((short)32);
            file.Write(png.Length); file.Write(offset);
            offset += png.Length;
        }
        foreach (var (_, png) in images) file.Write(png);
    }

    /// <summary>One PNG of the same drawing, for docs and for checking a size by eye.</summary>
    public static void SavePng(string path, Action<DrawingContext, int> draw, int size)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen()) draw(dc, size);
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var fs = File.Create(path);
        encoder.Save(fs);
    }
}
