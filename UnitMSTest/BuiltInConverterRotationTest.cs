using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Media.builtin;
using Windows.Graphics.Imaging;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using MediaProgress = io.github.toyota32k.BooLib.Media.Progress;

namespace UnitMSTest;

[TestClass]
public class BuiltInConverterRotationTest {
    private static readonly (byte R, byte G, byte B)[] Colors = [
        (255, 0, 0), (0, 255, 0), (0, 0, 255), (255, 255, 0)
    ];

    private static async Task<string> CreateVideoAsync(string directory, int seconds = 3) {
        const int width = 320, height = 240;
        var imagePath = Path.Combine(directory, "source.bmp");
        using (var writer = new BinaryWriter(File.Create(imagePath))) {
            writer.Write((ushort)0x4d42);
            writer.Write(54 + width * height * 3);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((ushort)1);
            writer.Write((ushort)24);
            writer.Write(0);
            writer.Write(width * height * 3);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);
            for (int y = height - 1; y >= 0; y--) {
                for (int x = 0; x < width; x++) {
                    var color = Colors[(y >= height / 2 ? 2 : 0) + (x >= width / 2 ? 1 : 0)];
                    writer.Write(color.B);
                    writer.Write(color.G);
                    writer.Write(color.R);
                }
            }
        }
        var image = await StorageFile.GetFileFromPathAsync(imagePath);
        var clip = await MediaClip.CreateFromImageFileAsync(image, TimeSpan.FromSeconds(seconds));
        var composition = new MediaComposition();
        composition.Clips.Add(clip);
        var profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Ntsc);
        profile.Video.Width = width;
        profile.Video.Height = height;
        profile.Video.PixelAspectRatio.Numerator = 1;
        profile.Video.PixelAspectRatio.Denominator = 1;
        var folder = await StorageFolder.GetFolderFromPathAsync(directory);
        var source = await folder.CreateFileAsync("source.mp4");
        var result = await composition.RenderToFileAsync(source, MediaTrimmingPreference.Precise, profile);
        Assert.AreEqual(TranscodeFailureReason.None, result);
        return source.Path;
    }

    private static async Task AssertVideoAsync(string path, RotationAngle angle, double seconds, TimeSpan position, uint width = 320, uint height = 240) {
        var file = await StorageFile.GetFileFromPathAsync(path);
        var clip = await MediaClip.CreateFromFileAsync(file);
        var props = clip.GetVideoEncodingProperties();
        bool sideways = angle is RotationAngle.Rotate90 or RotationAngle.Rotate270;
        if (angle != RotationAngle.None) {
            Assert.AreEqual(sideways ? height : width, props.Width);
            Assert.AreEqual(sideways ? width : height, props.Height);
        }
        Assert.IsLessThan(0.2, Math.Abs(clip.OriginalDuration.TotalSeconds - seconds), $"Duration: {clip.OriginalDuration}");
        var composition = new MediaComposition();
        composition.Clips.Add(clip);
        using var thumbnail = await composition.GetThumbnailAsync(position, (int)props.Width, (int)props.Height, VideoFramePrecision.NearestFrame);
        var decoder = await BitmapDecoder.CreateAsync(thumbnail);
        var pixels = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore,
            new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
        int[] order = angle switch {
            RotationAngle.Rotate90 => [2, 0, 3, 1],
            RotationAngle.Rotate180 => [3, 2, 1, 0],
            RotationAngle.Rotate270 => [1, 3, 0, 2],
            _ => [0, 1, 2, 3]
        };
        for (int i = 0; i < 4; i++) {
            var x = (int)props.Width * (i % 2 == 0 ? 1 : 3) / 4;
            var y = (int)props.Height * (i < 2 ? 1 : 3) / 4;
            var offset = (y * (int)props.Width + x) * 4;
            var expected = Colors[order[i]];
            Assert.IsTrue(Math.Abs(pixels[offset + 2] - expected.R) < 80 &&
                          Math.Abs(pixels[offset + 1] - expected.G) < 80 &&
                          Math.Abs(pixels[offset] - expected.B) < 80,
                          $"{angle} quadrant {i}: R={pixels[offset + 2]}, G={pixels[offset + 1]}, B={pixels[offset]}");
        }
    }

    [TestMethod]
    [DataRow(RotationAngle.None)]
    [DataRow(RotationAngle.Rotate90)]
    [DataRow(RotationAngle.Rotate180)]
    [DataRow(RotationAngle.Rotate270)]
    public async Task CompressAndExtractPreserveRotation(RotationAngle angle) {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory);
            var converter = new BuiltInConverter { Rotation = Rotation.Of(angle) };
            var compressed = Path.Combine(directory, "compressed.mp4");
            var result = await converter.CompressAsync(input, compressed, new MediaProgress());
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            await AssertVideoAsync(compressed, angle, 3, TimeSpan.FromSeconds(1));

            var extracted = Path.Combine(directory, "extracted.mp4");
            result = await converter.ExtractAsync(input, extracted, new PlayRange(500, 2000), ExtractOption.TRANSCODE, new MediaProgress());
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            await AssertVideoAsync(extracted, angle, 1.5, TimeSpan.FromSeconds(0.5));
        } finally {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public async Task RotationRespectsSizeAndFrameRateLimits() {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory);
            var output = Path.Combine(directory, "scaled.mp4");
            var converter = new BuiltInConverter { Rotation = Rotation.Rotate90, MaxLengthInPixel = 160, MaxFrameRate = 15 };
            var result = await converter.CompressAsync(input, output, new MediaProgress());
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            await AssertVideoAsync(output, RotationAngle.Rotate90, 3, TimeSpan.FromSeconds(1), 160, 120);
            var clip = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(output));
            var rate = clip.GetVideoEncodingProperties().FrameRate;
            Assert.AreEqual(15.0, (double)rate.Numerator / rate.Denominator, 0.01);
        } finally {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    [DataRow(RotationAngle.Rotate90)]
    [DataRow(RotationAngle.Rotate180)]
    [DataRow(RotationAngle.Rotate270)]
    public async Task MultipleRangesApplyRotationOnce(RotationAngle angle) {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory);
            var output = Path.Combine(directory, $"combined-{Guid.NewGuid():N}.mp4");
            var processor = new MediaProcessor(false) { Rotation = Rotation.Of(angle) };
            var result = await processor.TrimmingAsync(input, output, [new PlayRange(0, 1000), new PlayRange(1500, 2500)], new MediaProgress(), CancellationToken.None);
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            await AssertVideoAsync(output, angle, 2, TimeSpan.FromSeconds(0.5));
            await AssertVideoAsync(output, angle, 2, TimeSpan.FromSeconds(1.5));
        } finally {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    [DataRow(false, RotationAngle.None)]
    [DataRow(true, RotationAngle.None)]
    [DataRow(false, RotationAngle.Rotate270)]
    [DataRow(true, RotationAngle.Rotate270)]
    public async Task RenderingCanBeCancelled(bool useCancellationToken, RotationAngle angle) {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory, 20);
            using var cancellation = new CancellationTokenSource();
            var converter = new BuiltInConverter { Rotation = Rotation.Of(angle) };
            var progress = new MediaProgress();
            int cancelled = 0;
            progress.OnProgressChanged += value => {
                if (value.CurrentDuration > TimeSpan.Zero && Interlocked.Exchange(ref cancelled, 1) == 0) {
                    if (useCancellationToken) cancellation.Cancel();
                    else converter.Cancel();
                }
            };
            var result = await converter.CompressAsync(input, Path.Combine(directory, "cancelled.mp4"), progress, cancellation.Token);
            Assert.AreEqual(1, cancelled, "Rendering did not report progress.");
            Assert.IsFalse(result.Result);
            Assert.IsInstanceOfType<OperationCanceledException>(result.Exception);
        } finally {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public async Task PreviousCancellationTokenDoesNotCancelNextConversion() {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory, 20);
            using var previousCancellation = new CancellationTokenSource();
            var converter = new BuiltInConverter { Rotation = Rotation.Rotate270 };
            var first = await converter.CompressAsync(input, Path.Combine(directory, "first.mp4"), new MediaProgress(), previousCancellation.Token);
            Assert.IsTrue(first.Result, first.Exception?.ToString());
            var progress = new MediaProgress();
            progress.OnProgressChanged += value => {
                if (value.CurrentDuration > TimeSpan.Zero) previousCancellation.Cancel();
            };
            var second = await converter.CompressAsync(input, Path.Combine(directory, "second.mp4"), progress);
            Assert.IsTrue(previousCancellation.IsCancellationRequested, "Rendering did not report progress.");
            Assert.IsTrue(second.Result, second.Exception?.ToString());
        } finally {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public async Task PreCancelledRotationReturnsCancellation() {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory);
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var converter = new BuiltInConverter { Rotation = Rotation.Rotate270 };
            var result = await converter.CompressAsync(input, Path.Combine(directory, "cancelled.mp4"), new MediaProgress(), cancellation.Token);
            Assert.IsFalse(result.Result);
            Assert.IsInstanceOfType<OperationCanceledException>(result.Exception);
        } finally {
            Directory.Delete(directory, true);
        }
    }
}
