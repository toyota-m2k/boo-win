using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Media.builtin;
using System.Buffers.Binary;
using System.Text;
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

    private static void SetInputRotation(string path, RotationAngle angle) {
        var bytes = File.ReadAllBytes(path);
        int FindBox(int start, int end, string type) {
            for (int position = start; position + 8 <= end;) {
                int size = checked((int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(position, 4)));
                if (size < 8 || size > end - position) {
                    throw new InvalidDataException("Invalid MP4 test fixture box size.");
                }
                if (Encoding.ASCII.GetString(bytes, position + 4, 4) == type) return position;
                position += size;
            }
            throw new InvalidDataException($"Missing MP4 test fixture box: {type}");
        }
        int FindChild(int parent, string type) {
            int size = checked((int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(parent, 4)));
            return FindBox(parent + 8, parent + size, type);
        }
        int moov = FindBox(0, bytes.Length, "moov");
        int trak = FindChild(moov, "trak");
        int tkhd = FindChild(trak, "tkhd");
        int matrixOffset = tkhd + (bytes[tkhd + 8] == 1 ? 60 : 48);
        (int a, int b, int c, int d) = angle switch {
            RotationAngle.Rotate90 => (0, 1, -1, 0),
            RotationAngle.Rotate180 => (-1, 0, 0, -1),
            RotationAngle.Rotate270 => (0, -1, 1, 0),
            _ => (1, 0, 0, 1)
        };
        int[] matrix = [a << 16, b << 16, 0, c << 16, d << 16, 0, 0, 0, 1 << 30];
        for (int i = 0; i < matrix.Length; i++) {
            BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(matrixOffset + i * 4, 4), matrix[i]);
        }
        File.WriteAllBytes(path, bytes);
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
    [DataRow(RotationAngle.None)]
    [DataRow(RotationAngle.Rotate90)]
    [DataRow(RotationAngle.Rotate180)]
    [DataRow(RotationAngle.Rotate270)]
    public async Task RotationRespectsSizeAndFrameRateLimits(RotationAngle angle) {
        var directory = Path.Combine(Path.GetTempPath(), "boo-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory);
            var output = Path.Combine(directory, "scaled.mp4");
            var converter = new BuiltInConverter { Rotation = Rotation.Of(angle), MaxLengthInPixel = 160, MaxFrameRate = 15 };
            var result = await converter.CompressAsync(input, output, new MediaProgress());
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            await AssertVideoAsync(output, angle, 3, TimeSpan.FromSeconds(1), 160, 120);
            var clip = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(output));
            var props = clip.GetVideoEncodingProperties();
            bool sideways = angle is RotationAngle.Rotate90 or RotationAngle.Rotate270;
            Assert.AreEqual(sideways ? 120u : 160u, props.Width);
            Assert.AreEqual(sideways ? 160u : 120u, props.Height);
            Assert.AreEqual(1u, props.PixelAspectRatio.Numerator);
            Assert.AreEqual(1u, props.PixelAspectRatio.Denominator);
            var rate = props.FrameRate;
            Assert.AreEqual(15.0, (double)rate.Numerator / rate.Denominator, 0.01);
        } finally {
            Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    [DataRow(RotationAngle.None)]
    [DataRow(RotationAngle.Rotate90)]
    [DataRow(RotationAngle.Rotate180)]
    [DataRow(RotationAngle.Rotate270)]
    public async Task InputRotationRespectsSizeLimitAcrossOperations(RotationAngle angle) {
        var directory = Path.Combine(Path.GetTempPath(), "boo-input-rotation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            var input = await CreateVideoAsync(directory);
            SetInputRotation(input, angle);
            bool sideways = angle is RotationAngle.Rotate90 or RotationAngle.Rotate270;
            var converter = new BuiltInConverter { MaxLengthInPixel = 160, MaxFrameRate = 15 };
            var analysis = await converter.AnalyzeAsync(input);
            Assert.IsNotNull(analysis);
            Assert.AreEqual(sideways ? 240 : 320, analysis.Video.Width);
            Assert.AreEqual(sideways ? 320 : 240, analysis.Video.Height);

            var compressed = Path.Combine(directory, "compressed.mp4");
            var extracted = Path.Combine(directory, "extracted.mp4");
            var combined = Path.Combine(directory, "combined.mp4");
            var compression = await converter.CompressAsync(input, compressed, new MediaProgress());
            Assert.IsTrue(compression.Result, compression.Exception?.ToString());
            var extraction = await converter.ExtractAsync(input, extracted, new PlayRange(500, 2000), ExtractOption.TRANSCODE, new MediaProgress());
            Assert.IsTrue(extraction.Result, extraction.Exception?.ToString());
            var combination = await converter.CombineAsync([input, input], combined, true, new MediaProgress());
            Assert.IsTrue(combination.Result, combination.Exception?.ToString());

            foreach (var output in new[] { compressed, extracted, combined }) {
                var clip = await MediaClip.CreateFromFileAsync(await StorageFile.GetFileFromPathAsync(output));
                var props = clip.GetVideoEncodingProperties();
                Assert.AreEqual(sideways ? 120u : 160u, props.Width, output);
                Assert.AreEqual(sideways ? 160u : 120u, props.Height, output);
                Assert.AreEqual(1u, props.PixelAspectRatio.Numerator, output);
                Assert.AreEqual(1u, props.PixelAspectRatio.Denominator, output);
                Assert.IsLessThanOrEqualTo(160u, Math.Max(props.Width, props.Height), output);
            }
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
            var processor = new MediaProcessor(false) { Rotation = Rotation.Of(angle), MaxLengthInPixel = 160 };
            var result = await processor.TrimmingAsync(input, output, [new PlayRange(233, 1233), new PlayRange(1567, 2567)], new MediaProgress(), CancellationToken.None);
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            await AssertVideoAsync(output, angle, 2, TimeSpan.FromSeconds(0.5), 160, 120);
            await AssertVideoAsync(output, angle, 2, TimeSpan.FromSeconds(1.5), 160, 120);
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
