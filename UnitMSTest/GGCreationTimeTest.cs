using System.Diagnostics;
using FFMpegCore;
using io.github.toyota32k.BooLib.Media;
using io.github.toyota32k.BooLib.Media.ffmpeg;
using MediaProgress = io.github.toyota32k.BooLib.Media.Progress;

namespace UnitMSTest;

[TestClass]
[DoNotParallelize]
public class GGCreationTimeTest {
    [TestMethod]
    public void CreationTimeArgumentConvertsOffsetToUtc() {
        var date = new DateTimeOffset(2026, 11, 11, 12, 7, 23, TimeSpan.FromHours(9));
        Assert.AreEqual("-map_metadata -1 -map_metadata:s -1 -metadata creation_time=\"2026-11-11T03:07:23.000000Z\" -metadata:s creation_time=\"2026-11-11T03:07:23.000000Z\"",
            new GGConverter.CreationTimeArgument(date).Text);
    }

    [TestMethod]
    public void MissingCreationTimeOnlyDisablesMetadataCopy() {
        Assert.AreEqual("-map_metadata -1 -map_metadata:s -1", new GGConverter.CreationTimeArgument(null).Text);
    }

    [TestMethod]
    [DataRow("apple")]
    [DataRow("standard")]
    [DataRow("missing")]
    public async Task AllOperationsPreserveOnlyKnownCreationTime(string sourceDate) {
        if (!await GGConfig.IsFFmpegAvailableAsync()) {
            Assert.Inconclusive("FFmpeg is required for this integration test.");
        }
        GGConfig.Configure();
        var directory = Path.Combine(Path.GetTempPath(), "boo-creation-time-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var encoders = GGEncoder.AvailableEncoders;
        var originalEncoders = encoders.ToArray();
        encoders.Clear();
        encoders.Add(GGEncoder.Software);
        try {
            var input = Path.Combine(directory, "source.mp4");
            var arguments = new List<string> {
                "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=size=64x64:rate=10:duration=1",
                "-f", "lavfi", "-i", "sine=frequency=400:duration=1", "-c:v", "libx264", "-c:a", "aac",
                "-metadata", "title=discard-container", "-metadata:s:v:0", "title=discard-stream"
            };
            if (sourceDate == "apple") {
                arguments.AddRange(new[] { "-metadata", "com.apple.quicktime.creationdate=2026-11-11T12:07:23+09:00", "-movflags", "+use_metadata_tags" });
            } else if (sourceDate == "standard") {
                arguments.AddRange(new[] { "-metadata", "creation_time=2026-11-11T03:07:23Z" });
            }
            arguments.AddRange(new[] { "-y", input });
            var startInfo = new ProcessStartInfo(GGConfig.ResolveFFMpegPath()) {
                UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true
            };
            foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);
            using (var process = Process.Start(startInfo)!) {
                var error = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                Assert.AreEqual(0, process.ExitCode, await error);
            }
            var before = await GGAnalyzer.AnalyzeAsync(input);
            DateTimeOffset? expected = sourceDate == "missing" ? null : new DateTimeOffset(2026, 11, 11, 3, 7, 23, TimeSpan.Zero);
            Assert.AreEqual(expected, before.CreationDate);
            var converter = new GGConverter();
            foreach (var operation in new[] { "compress", "extract-copy", "extract-transcode", "combine-copy", "combine-transcode" }) {
                var output = Path.Combine(directory, operation + ".mp4");
                var progress = new MediaProgress();
                var result = operation switch {
                    "compress" => await converter.CompressAsync(input, output, progress),
                    "extract-copy" => await converter.ExtractAsync(input, output, new PlayRange(0, 500), ExtractOption.QUICK_NO_FASTSTART, progress),
                    "extract-transcode" => await converter.ExtractAsync(input, output, new PlayRange(0, 500), ExtractOption.TRANSCODE, progress),
                    "combine-copy" => await converter.CombineAsync([input, input], output, false, progress),
                    _ => await converter.CombineAsync([input, input], output, true, progress)
                };
                Assert.IsTrue(result.Result, $"{operation}: {result.Exception}");
                Assert.AreEqual(expected, result.After.CreationDate, operation);
                var probe = await FFProbe.AnalyseAsync(output);
                var tagSets = new List<Dictionary<string, string>?> { probe.Format.Tags };
                tagSets.AddRange(probe.VideoStreams.Select(stream => stream.Tags));
                tagSets.AddRange(probe.AudioStreams.Select(stream => stream.Tags));
                foreach (var tags in tagSets) {
                    Assert.IsNotNull(tags, operation);
                    Assert.IsFalse(tags.ContainsKey("title"), operation);
                    Assert.IsFalse(tags.ContainsKey("com.apple.quicktime.creationdate"), operation);
                    if (expected.HasValue) {
                        Assert.IsTrue(tags.TryGetValue("creation_time", out var value), operation);
                        Assert.AreEqual("2026-11-11T03:07:23.000000Z", value, operation);
                    } else {
                        Assert.IsFalse(tags.ContainsKey("creation_time"), operation);
                    }
                }
            }
        } finally {
            encoders.Clear();
            encoders.AddRange(originalEncoders);
            Directory.Delete(directory, true);
        }
    }
}
