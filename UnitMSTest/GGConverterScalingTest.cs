using System.Drawing;
using System.Reflection;
using io.github.toyota32k.BooLib.Media;

namespace UnitMSTest;

[TestClass]
public class GGConverterScalingTest {
    private static Size? CalculateSize(IVideoInfo video, int limit) {
        var converter = new GGConverter { MaxLengthInPixel = limit };
        var analysis = new Analysis("", 0, video, AudioInfo.Empty, null);
        var method = typeof(GGConverter).GetMethod("calcVideoSizeForCompress", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (Size?)method.Invoke(converter, [analysis]);
    }

    [TestMethod]
    [DataRow(320, 240, 0, 160, -2)]
    [DataRow(320, 240, 90, -4, 160)]
    [DataRow(320, 240, -90, -4, 160)]
    [DataRow(320, 240, 180, 160, -2)]
    [DataRow(320, 240, 270, -4, 160)]
    [DataRow(240, 320, 0, -4, 160)]
    [DataRow(240, 320, 90, 160, -2)]
    [DataRow(240, 320, -90, 160, -2)]
    [DataRow(240, 320, 180, -4, 160)]
    [DataRow(240, 320, 270, 160, -2)]
    public void ScalingUsesAutoRotatedDimensions(int width, int height, int rotation, int expectedWidth, int expectedHeight) {
        var video = new VideoInfo("h264", "", TimeSpan.FromSeconds(1), 100_000, width, height, 30, rotation);
        Assert.AreEqual(new Size(expectedWidth, expectedHeight), CalculateSize(video, 160));
        Assert.AreEqual(width, video.Width);
        Assert.AreEqual(height, video.Height);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(90)]
    [DataRow(180)]
    [DataRow(270)]
    public void ScalingDoesNotEnlargeSmallOrLimitSizedVideo(int rotation) {
        var video = new VideoInfo("h264", "", TimeSpan.FromSeconds(1), 100_000, 160, 120, 30, rotation);
        Assert.IsNull(CalculateSize(video, 160));
        Assert.IsNull(CalculateSize(video, 320));
    }

    [TestMethod]
    public void EmptyVideoDoesNotRequireScaling() {
        Assert.IsNull(CalculateSize(VideoInfo.Empty, 160));
    }
}
