using System.Drawing.Imaging;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace Gnab.Imaging;

/// <summary>
/// Pulls text out of a captured bitmap using the OCR engine built into Windows (Windows.Media.Ocr).
/// It runs fully offline, ships with Windows 10/11, and needs no API key or model download.
/// </summary>
public static class OcrService
{
    /// <summary>
    /// Runs on a background thread — RecognizeAsync has no UI-thread affinity, and keeping it off the UI
    /// thread lets a caller safely block on the returned task without deadlocking on a sync context.
    /// </summary>
    /// <returns>
    /// Null when Windows has no OCR language pack installed, so no recognition could be attempted —
    /// distinct from a successful run that simply found no text (empty string).
    /// </returns>
    public static async Task<string?> RecognizeAsync(Bitmap bitmap)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine is null) return null;

        // The OCR engine rejects images larger than MaxImageDimension on a side, so shrink first,
        // preserving aspect ratio. Full-screen grabs on a large or high-DPI display can exceed it.
        var ratio = (double)OcrEngine.MaxImageDimension / Math.Max(bitmap.Width, bitmap.Height);
        using var scaled = ratio < 1
            ? new Bitmap(bitmap, Math.Max(1, (int)(bitmap.Width * ratio)), Math.Max(1, (int)(bitmap.Height * ratio)))
            : null;

        using var stream = new MemoryStream();
        (scaled ?? bitmap).Save(stream, ImageFormat.Png);
        stream.Position = 0;

        var decoder = await BitmapDecoder.CreateAsync(stream.AsRandomAccessStream());
        using var software = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);

        return (await engine.RecognizeAsync(software)).Text ?? string.Empty;
    }
}
