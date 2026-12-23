using System.Drawing.Imaging;
using Gnab.Settings;
using Encoder = System.Drawing.Imaging.Encoder;

namespace Gnab.Imaging;

public static class ImageSaver
{
    private static readonly ImageCodecInfo JpegEncoder = ImageCodecInfo.GetImageEncoders()
        .First(codec => codec.FormatID == ImageFormat.Jpeg.Guid);

    public static string Extension(ImageFormatOption option) => option switch
    {
        ImageFormatOption.Png => "png",
        ImageFormatOption.Jpeg => "jpg",
        ImageFormatOption.Bmp => "bmp",
        ImageFormatOption.Gif => "gif",
        ImageFormatOption.Tiff => "tiff",
        _ => "png"
    };

    public static string SaveDialogFilter(ImageFormatOption option)
    {
        var ext = Extension(option);
        return $"{ext.ToUpperInvariant()} Image (*.{ext})|*.{ext}|All Files (*.*)|*.*";
    }

    /// <summary>
    /// Saves into <paramref name="folder"/> without ever replacing an existing file: if the name is taken
    /// (e.g. two captures in the same second) it tries "name_2", "name_3" and so on.
    /// </summary>
    /// <returns>The path actually written.</returns>
    public static string SaveUnique(Bitmap bitmap, string folder, string baseName, ImageFormatOption option, int jpegQuality)
    {
        for (var n = 1; ; n++)
        {
            var suffix = n == 1 ? "" : $"_{n}";
            var path = Path.Combine(folder, $"{baseName}{suffix}.{Extension(option)}");

            FileStream stream;
            try
            {
                // CreateNew makes the "is it taken?" check and the claim one atomic step.
                stream = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite);
            }
            catch (IOException) when (File.Exists(path))
            {
                continue;
            }

            try
            {
                using (stream)
                {
                    Save(bitmap, stream, option, jpegQuality);
                }

                return path;
            }
            catch
            {
                // Don't leave a truncated image behind (e.g. disk full) looking like a good capture.
                try { File.Delete(path); } catch { /* best-effort */ }
                throw;
            }
        }
    }

    public static void Save(Bitmap bitmap, string path, ImageFormatOption option, int jpegQuality)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite);
        Save(bitmap, stream, option, jpegQuality);
    }

    private static void Save(Bitmap bitmap, Stream stream, ImageFormatOption option, int jpegQuality)
    {
        if (option == ImageFormatOption.Jpeg)
        {
            using var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(Encoder.Quality, (long)Math.Clamp(jpegQuality, 1, 100));
            bitmap.Save(stream, JpegEncoder, parameters);
            return;
        }

        var format = option switch
        {
            ImageFormatOption.Bmp => ImageFormat.Bmp,
            ImageFormatOption.Gif => ImageFormat.Gif,
            ImageFormatOption.Tiff => ImageFormat.Tiff,
            _ => ImageFormat.Png
        };
        bitmap.Save(stream, format);
    }
}
