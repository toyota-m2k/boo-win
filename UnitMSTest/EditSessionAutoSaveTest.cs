using BooWin.model;
using BooWin.model.editor;
using BooWin.view.viewmodel;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Subjects;

namespace UnitMSTest;

[TestClass]
public class EditSessionAutoSaveTest {
    [TestMethod]
    public void SettingsAndUndoRedoAreSavedWithoutDependingOnChapterDirtyState() {
        var chapters = new ChapterListViewModel(null!);
        var session = new EditSession { Chapters = [new Chapter { Position = 1000 }] };
        var timer = new HistoricalScheduler();
        using var settingsChanged = new Subject<Unit>();
        var crf = 23;
        var saves = new List<(long[] Positions, int Crf)>();
        using var autoSave = new EditSessionAutoSave(session, chapters, settingsChanged,
            () => saves.Add((session.Chapters!.Select(c => c.Position).ToArray(), crf)),
            timer, ImmediateScheduler.Instance);

        chapters.Clear(session.Chapters);
        timer.AdvanceBy(TimeSpan.FromSeconds(2));
        Assert.IsEmpty(saves);
        Assert.IsFalse(chapters.IsDirty);

        crf = 18;
        settingsChanged.OnNext(Unit.Default);
        timer.AdvanceBy(TimeSpan.FromMilliseconds(999));
        Assert.IsEmpty(saves);
        timer.AdvanceBy(TimeSpan.FromMilliseconds(1));
        Assert.HasCount(1, saves);
        CollectionAssert.AreEqual(new long[] { 1000 }, saves[0].Positions);
        Assert.AreEqual(18, saves[0].Crf);

        Assert.IsTrue(chapters.AddChapter(2000));
        Assert.IsTrue(chapters.IsDirty);
        timer.AdvanceBy(TimeSpan.FromSeconds(1));
        CollectionAssert.AreEqual(new long[] { 1000, 2000 }, saves[1].Positions);

        chapters.Undo();
        Assert.IsFalse(chapters.IsDirty);
        timer.AdvanceBy(TimeSpan.FromSeconds(1));
        CollectionAssert.AreEqual(new long[] { 1000 }, saves[2].Positions);

        chapters.Redo();
        timer.AdvanceBy(TimeSpan.FromSeconds(1));
        CollectionAssert.AreEqual(new long[] { 1000, 2000 }, saves[3].Positions);
        Assert.HasCount(4, saves);
    }

    [TestMethod]
    public void LoadingAndRebindingDoNotOverwriteSessionChapters() {
        var chapters = new ChapterListViewModel(null!);
        var session = new EditSession { Chapters = [new Chapter { Position = 1000 }] };
        var timer = new HistoricalScheduler();
        using var settingsChanged = new Subject<Unit>();
        var saves = new List<long[]>();
        using var autoSave = new EditSessionAutoSave(session, chapters, settingsChanged,
            () => saves.Add(session.Chapters!.Select(c => c.Position).ToArray()),
            timer, ImmediateScheduler.Instance);

        chapters.Clear(null);
        settingsChanged.OnNext(Unit.Default);
        timer.AdvanceBy(TimeSpan.FromSeconds(1));
        CollectionAssert.AreEqual(new long[] { 1000 }, saves[0]);

        chapters.Clear(session.Chapters);
        Assert.IsTrue(chapters.AddChapter(2000));
        CollectionAssert.AreEqual(new long[] { 1000, 2000 }, session.Chapters!.Select(c => c.Position).ToArray());
        chapters.Clear(null);
        chapters.Clear(session.Chapters);
        timer.AdvanceBy(TimeSpan.FromSeconds(1));
        CollectionAssert.AreEqual(new long[] { 1000, 2000 }, saves[1]);
        CollectionAssert.AreEqual(new long[] { 1000, 2000 }, chapters.ChapterList.Value.Select(c => c.Position).ToArray());
    }

    [TestMethod]
    public void MixedChangesAreDebouncedAndSavedOnUiScheduler() {
        var chapters = new ChapterListViewModel(null!);
        var session = new EditSession { Chapters = [] };
        var timer = new HistoricalScheduler();
        var ui = new HistoricalScheduler();
        using var settingsChanged = new Subject<Unit>();
        var saves = new List<long[]>();
        using var autoSave = new EditSessionAutoSave(session, chapters, settingsChanged,
            () => saves.Add(session.Chapters!.Select(c => c.Position).ToArray()), timer, ui);
        chapters.Clear(session.Chapters);

        Assert.IsTrue(chapters.AddChapter(1000));
        timer.AdvanceBy(TimeSpan.FromMilliseconds(700));
        settingsChanged.OnNext(Unit.Default);
        timer.AdvanceBy(TimeSpan.FromMilliseconds(700));
        Assert.IsEmpty(saves);
        timer.AdvanceBy(TimeSpan.FromMilliseconds(300));
        Assert.IsEmpty(saves);
        ui.AdvanceBy(TimeSpan.FromMilliseconds(1));
        Assert.HasCount(1, saves);
        CollectionAssert.AreEqual(new long[] { 1000 }, saves[0]);
    }

    [TestMethod]
    public void DisposalCancelsPendingSaveAndStopsTrackingEdits() {
        var chapters = new ChapterListViewModel(null!);
        var session = new EditSession { Chapters = [new Chapter { Position = 1000 }] };
        var timer = new HistoricalScheduler();
        var ui = new HistoricalScheduler();
        using var settingsChanged = new Subject<Unit>();
        var saveCount = 0;
        var autoSave = new EditSessionAutoSave(session, chapters, settingsChanged,
            () => saveCount++, timer, ui);
        chapters.Clear(session.Chapters);

        Assert.IsTrue(chapters.AddChapter(2000));
        timer.AdvanceBy(TimeSpan.FromSeconds(1));
        autoSave.Dispose();
        ui.AdvanceBy(TimeSpan.FromSeconds(1));
        Assert.AreEqual(0, saveCount);

        Assert.IsTrue(chapters.AddChapter(3000));
        settingsChanged.OnNext(Unit.Default);
        timer.AdvanceBy(TimeSpan.FromSeconds(2));
        ui.AdvanceBy(TimeSpan.FromSeconds(1));
        Assert.AreEqual(0, saveCount);
        CollectionAssert.AreEqual(new long[] { 1000, 2000 }, session.Chapters!.Select(c => c.Position).ToArray());
    }
}
