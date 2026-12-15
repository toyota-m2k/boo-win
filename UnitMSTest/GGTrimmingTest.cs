using System.Diagnostics;
using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Media.ffmpeg;
using MediaProgress = io.github.toyota32k.BooLib.Media.Progress;

namespace UnitMSTest;

[TestClass]
[DoNotParallelize]
public class GGTrimmingTest {
    [TestMethod]
    public async Task MultipleRangesTranscodeBeforeCopying() {
        if (!await GGConfig.IsFFmpegAvailableAsync()) {
            Assert.Inconclusive("FFmpeg is required for this integration test.");
        }
        var directory = Path.Combine(Path.GetTempPath(), "boo-gg-trimming-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var encoders = GGEncoder.AvailableEncoders;
        var originalEncoders = encoders.ToArray();
        encoders.Clear();
        encoders.Add(GGEncoder.Software);
        try {
            var input = Path.Combine(directory, "source.mp4");
            var output = Path.Combine(directory, "trimmed.mp4");
            var startInfo = new ProcessStartInfo(GGConfig.ResolveFFMpegPath()) {
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var argument in new[] {
                "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc2=size=320x240:rate=30:duration=4",
                "-c:v", "libx264", "-g", "120", "-keyint_min", "120", "-sc_threshold", "0",
                "-metadata", "creation_time=2026-11-11T03:07:23Z", "-y", input
            }) startInfo.ArgumentList.Add(argument);
            using (var process = Process.Start(startInfo)!) {
                var error = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                Assert.AreEqual(0, process.ExitCode, await error);
            }

            var processor = new MediaProcessor(true) {
                MaxLengthInPixel = 160,
                MaxFrameRate = 30,
                PreferCodec = VideoCodecOption.H264,
                Rotation = Rotation.Rotate90,
                CRF = 25
            };
            var result = await processor.TrimmingAsync(input, output,
                [new PlayRange(1200, 1700), new PlayRange(3200, 3700)], new MediaProgress(), CancellationToken.None);
            Assert.IsTrue(result.Result, result.Exception?.ToString());
            Assert.AreEqual(1.0, result.After.Duration.TotalSeconds, 1.0 / 30);
            Assert.AreEqual(120, result.After.Video.Width);
            Assert.AreEqual(160, result.After.Video.Height);
            Assert.AreEqual("h264", result.After.Video.CodecName);
            Assert.AreEqual(result.Before.CreationDate, result.After.CreationDate);
            Assert.IsNotNull(result.After.CreationDate);

            using var stream = File.OpenRead(output);
            using var reader = new BinaryReader(stream);
            long moov = -1, mdat = -1;
            while (stream.Position + 8 <= stream.Length) {
                long position = stream.Position;
                var bytes = reader.ReadBytes(4);
                Array.Reverse(bytes);
                uint size = BitConverter.ToUInt32(bytes);
                string type = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4));
                Assert.IsGreaterThanOrEqualTo(8u, size);
                if (type == "moov") moov = position;
                if (type == "mdat") mdat = position;
                stream.Position = position + size;
            }
            Assert.IsGreaterThanOrEqualTo(0L, moov);
            Assert.IsGreaterThan(moov, mdat, "Final output must have faststart layout.");
        } finally {
            encoders.Clear();
            encoders.AddRange(originalEncoders);
            Directory.Delete(directory, true);
        }
    }
}
