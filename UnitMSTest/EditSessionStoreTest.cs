using BooWin.DI.contract;
using BooWin.DI.implement;
using BooWin.model;
using BooWin.model.editor;

namespace UnitMSTest;

[TestClass]
public class EditSessionStoreTest {
    private sealed class TestConfig(string cachePath) : IAppConfigService {
        public string AppTitle => "Test";
        public string AppName => "Test";
        public Version AppVersion => new(1, 0);
        public string AppDataPath => cachePath;
        public string CachePath => cachePath;
        public string TempPath => cachePath;
        public string DBName => "test.db";
        public string DBPath => Path.Combine(cachePath, DBName);
        public string SettingsName => "settings.json";
        public string SettingsPath => Path.Combine(cachePath, SettingsName);
        public bool IsMSIX => false;
        public string MiscConfig => "";
        public bool NeedsConfirmOnExit { get; set; }
        public void Restart() => throw new NotSupportedException();
    }

    [TestMethod]
    public void SaveAndDeleteNotifyAfterStoreChanges() {
        var cachePath = Path.Combine(Path.GetTempPath(), $"boo-session-test-{Guid.NewGuid():N}");
        var sessionsPath = Path.Combine(cachePath, "sessions");
        var sessionPath = Path.Combine(sessionsPath, "test.json");
        Directory.CreateDirectory(cachePath);
        try {
            var store = new EditSessionStore(new TestConfig(cachePath));
            var observedCounts = new List<int>();
            store.Changed += () => observedCounts.Add(store.List().Count);

            store.Save(new EditSession { SessionId = "test" });
            store.Delete("test", deleteCache: false);

            CollectionAssert.AreEqual(new[] { 1, 0 }, observedCounts);
            Assert.IsFalse(File.Exists(sessionPath));
        } finally {
            if (File.Exists(sessionPath)) File.Delete(sessionPath);
            if (Directory.Exists(sessionsPath)) Directory.Delete(sessionsPath);
            Directory.Delete(cachePath);
        }
    }

    [TestMethod]
    public void DiscardNotifiesAfterSessionAndCacheAreDeleted() {
        var cachePath = Path.Combine(Path.GetTempPath(), $"boo-session-test-{Guid.NewGuid():N}");
        var sessionsPath = Path.Combine(cachePath, "sessions");
        var sessionPath = Path.Combine(sessionsPath, "test.json");
        var mediaPath = Path.Combine(cachePath, "test.mp4");
        Directory.CreateDirectory(cachePath);
        try {
            var store = new EditSessionStore(new TestConfig(cachePath));
            File.WriteAllText(mediaPath, "cache");
            store.Save(new EditSession { SessionId = "test", FilePath = mediaPath, SourceKind = EditSourceKind.Google });
            var snapshots = new List<(int Count, bool CacheExists)>();
            store.Changed += () => snapshots.Add((store.List().Count, File.Exists(mediaPath)));

            store.DiscardItem(CacheMediaItem.Create(mediaPath, new MediaItem(), EditSourceKind.Google));

            CollectionAssert.AreEqual(new[] { (0, false) }, snapshots);
            Assert.IsFalse(File.Exists(sessionPath));
        } finally {
            if (File.Exists(sessionPath)) File.Delete(sessionPath);
            if (File.Exists(mediaPath)) File.Delete(mediaPath);
            if (Directory.Exists(sessionsPath)) Directory.Delete(sessionsPath);
            Directory.Delete(cachePath);
        }
    }
}
