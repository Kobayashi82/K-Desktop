using System.Runtime.InteropServices.WindowsRuntime;
using KDesktop.Assistant.Tools.Builtin;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace KDesktop.Assistant.Tests;

/// <summary>
/// A picture file for the model's vision (read_file, the clipboard, «Lo que sabe»): made smaller and turned upright. A
/// phone's photo is stored on its side with an EXIF orientation; scaled by its upright size its rows were scrambled and the
/// model saw «a glitched image with scan lines» (5.0.463).
/// </summary>
public sealed class PictureFileTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), "kdesktop-picture-" + Guid.NewGuid().ToString("N")[..8] + ".jpg");

    public void Dispose() => File.Delete(_file);

    [Fact]
    public async Task APhotoOnItsSideComesUprightAndWhole()
    {
        // Stored 400×200, red on top and blue below, with «turn 90° clockwise» (EXIF 6): upright it is 200×400, blue on the
        // left and red on the right.
        await File.WriteAllBytesAsync(_file, await SidewaysJpegAsync());
        var picture = await PictureFile.LoadAsync(_file, 100, CancellationToken.None);
        Assert.NotNull(picture);
        var pixels = picture.Value.Pixels;
        Assert.Equal((50, 100), (pixels.Width, pixels.Height));
        Assert.True(IsBlue(pixels, 8, 50), "the left is blue");
        Assert.True(IsRed(pixels, 42, 50), "the right is red");
        Assert.True(IsBlue(pixels, 8, 5) && IsRed(pixels, 42, 95), "the same at the top and at the bottom");

        // The JPEG for the model has the same size, upright.
        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(picture.Value.Jpeg.AsBuffer());
        stream.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        Assert.Equal((50u, 100u), (decoder.PixelWidth, decoder.PixelHeight));
    }

    private static bool IsRed(Core.Platform.BgraImage image, int x, int y)
    {
        var i = y * image.Stride + x * 4;
        return image.Pixels[i + 2] > 180 && image.Pixels[i] < 80;
    }

    private static bool IsBlue(Core.Platform.BgraImage image, int x, int y)
    {
        var i = y * image.Stride + x * 4;
        return image.Pixels[i] > 180 && image.Pixels[i + 2] < 80;
    }

    private static async Task<byte[]> SidewaysJpegAsync()
    {
        const int width = 400, height = 200;
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var i = (y * width + x) * 4;
                if (y < height / 2) pixels[i + 2] = 255;
                else pixels[i] = 255;
                pixels[i + 3] = 255;
            }
        using var output = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, width, height, 96, 96, pixels);
        await encoder.BitmapProperties.SetPropertiesAsync([
            new KeyValuePair<string, BitmapTypedValue>("System.Photo.Orientation", new BitmapTypedValue((ushort)6, Windows.Foundation.PropertyType.UInt16)),
        ]);
        await encoder.FlushAsync();
        var bytes = new byte[output.Size];
        output.Seek(0);
        await output.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);
        return bytes;
    }
}
