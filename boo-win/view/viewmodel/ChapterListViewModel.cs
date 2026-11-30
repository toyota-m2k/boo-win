using BooWin.DI.contract;
using BooWin.model;
using Reactive.Bindings;
using Reactive.Bindings.TinyLinq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BooWin.view.viewmodel;

public class ChapterListViewModel
{
    #region Companion
    public const long MIN_CHAPTER_SPAN = 100L;

    public static IEnumerable<TimeRange> ReverseRange(IEnumerable<TimeRange> ranges) {
        long checking = 0L;
        foreach (var r in ranges) {
            if (checking < r.Start) {
                yield return new TimeRange(checking, r.Start);
            }
            checking = r.End;
            if (checking == 0L) {
                yield break; // 残りは最後まで有効（これ以降、無効領域はない）
            }
        }
        yield return new TimeRange(checking, 0L); // 残りは最後まで有効（これ以降、無効領域はない）
    }
    public static IList<TimeRange> TerminateRanges(IList<TimeRange> ranges, long duration) {
        for (var i = 0; i < ranges.Count; i++) {
            ranges[i] = ranges[i].Terminate(duration);
        }
        return ranges;
    }
    #endregion

    #region Chapter List

    public ReactiveProperty<IList<Chapter>> ChapterList { get; } = new ReactiveProperty<IList<Chapter>>(new List<Chapter>());
    public ReactiveProperty<Chapter?> CurrentChapter { get; } = new();
    public ReadOnlyReactiveProperty<string> ChapterLabel { get; }
    public ReactiveProperty<TimeRange> CuttingRange { get; } = new (TimeRange.Empty);
    //private SortedList<long, Chapter> mChapters = new SortedList<long, Chapter>();
    private ChapterListEditor mChapters = new ChapterListEditor();
    public ReadOnlyReactiveProperty<bool> CanUndo { get; }
    public ReadOnlyReactiveProperty<bool> CanRedo { get; }
    public ReactiveCommand UndoCommand { get; } = new();
    public ReactiveCommand RedoCommand { get; } = new();

    public ReactiveCommand NextChapterCommand { get; } = new();
    public ReactiveCommand PrevChapterCommand { get; } = new();
    public ReactiveCommand AddChapterCommand { get; } = new();
    public ReactiveCommand RemoveChapterCommand { get; } = new();
    public ReactiveCommand ToggleSkipChapterCommand { get; } = new();
    public ReactiveCommand SetChapterLabelCommand { get; } = new();


    private List<List<Chapter>> mChapterHistory = new List<List<Chapter>>();
    private ReactiveProperty<int> HistoryIndex = new(-1);
    private int mHistoryIndex {
        get => HistoryIndex.Value;
        set => HistoryIndex.Value = value;
    }

    public bool IsDirty => mHistoryIndex > 0;

    private IDialogService _dialogService;
    public ChapterListViewModel(IDialogService dialogService) {
        _dialogService = dialogService;
        ChapterLabel = CurrentChapter.Select(chapter => chapter?.Label ?? string.Empty).ToReadOnlyReactiveProperty<string>();
        CanUndo = HistoryIndex.Select(i => i > 0).ToReadOnlyReactiveProperty();
        CanRedo = HistoryIndex.Select(i => i < mChapterHistory.Count - 1).ToReadOnlyReactiveProperty();
        UndoCommand.Subscribe(Undo);
        RedoCommand.Subscribe(Redo);
    }

    private void OnUpdateChapterList() {
        var list = mChapters.ToList();
        ClearRangeCache();
        ChapterList.Value = list;
        // 履歴の最後の要素と同じなら、履歴に追加しない
        if (mHistoryIndex < mChapterHistory.Count - 1) {
            mChapterHistory.RemoveRange(mHistoryIndex + 1, mChapterHistory.Count - mHistoryIndex - 1);
        }
        mChapterHistory.Add(list);
        mHistoryIndex = mChapterHistory.Count - 1;
    }

    public void Clear(List<Chapter>? newChapter) {
        lock(mChapters) {
            mChapters.Set(newChapter);
            mChapterHistory.Clear();
            OnUpdateChapterList();      
            mHistoryIndex = 0;
        }
    }

    public bool AddChapter(Chapter chapter) {
        lock (mChapters) {
            if(!mChapters.AddChapter(chapter)) {
                return false;
            }
            OnUpdateChapterList();
            return true;
        }
    }
    public bool AddChapter(long position, bool skip=false) {
        return AddChapter(new Chapter() { Position = position, Skip=skip });
    }

    public bool RemoveChapter(long position) {
        var chapter = mChapters.GetChapterAt(position);
        if (chapter != null) {
            return RemoveChapter(chapter);
        }
        return false;
    }

    public bool RemoveChapter(Chapter chapter) {
        lock (mChapters) {
            if (mChapters.RemoveChapter(chapter)) {
                OnUpdateChapterList();
                return true;
            }
            return false;
        }
    }

    public void CutToStart(long pos) {
        lock (mChapters) {
            var all = mChapters.ToList();
            var chapterAtHead = mChapters.GetJustChapterAt(0);
            foreach (var c in all) {
                if (c.Position<pos) {
                    mChapters.RemoveChapter(c);
                }
            }
            mChapters.AddChapter(new Chapter { Position = 0, Label= chapterAtHead?.Label ??"", Skip = true});
            mChapters.AddChapter(new Chapter { Position = pos, Skip = false });
            OnUpdateChapterList();
        }
    }
    public void CutToEnd(long pos) {
        lock (mChapters) {
            var all = mChapters.ToList();
            var chapterAtPos = mChapters.GetJustChapterAt(pos);
            foreach (var c in all) {
                if (c.Position >= pos) {
                    mChapters.RemoveChapter(c);
                }
            }
            mChapters.AddChapter(new Chapter { Position = pos, Label= chapterAtPos?.Label ?? "", Skip = true});
            OnUpdateChapterList();
        }
    }

    public void CutRange(long start, long end, long duration) {
        if (start==0) {
            CutToStart(end);
        }
        if (end>=duration-200) {
            CutToEnd(start);
        }
        lock (mChapters) {
            var all = mChapters.ToList();
            var startChapter = mChapters.GetJustChapterAt(start);
            var endChapter = mChapters.GetJustChapterAt(end);
            foreach (var c in all) {
                if (c.Position >= start && c.Position <= end) {
                    mChapters.RemoveChapter(c);
                }
            }
            mChapters.AddChapter(new Chapter { Position = start, Label = startChapter?.Label ?? "", Skip = true });
            mChapters.AddChapter(new Chapter { Position = end, Label = endChapter?.Label ?? "", Skip = false });
            OnUpdateChapterList();
        }
    }


    public bool UpdateChapter(long position, string? label, bool? skip) {
        return UpdateChapter(mChapters.GetChapterAt(position), label, skip);
    }


    public bool UpdateChapter(Chapter? chapter, string? label, bool? skip) {
        if (chapter == null) {
            return false;
        }
        lock (mChapters) {
            if (mChapters.UpdateChapter(chapter, label, skip)) {
                OnUpdateChapterList();
                return true;
            }
            return false;
        }
    }

    public async void RenameChapter(Chapter chapter) {
        var name = await _dialogService.ShowInputText(title: "Chapter Name", message: "Enter new chapter name:", initialText: chapter.Label ?? "", placeholder: "Chapter Name", acceptEmptyString: true);
        if (name != null) {
            UpdateChapter(chapter.Position, name, null);
        }
    }
    public async void RenameChapter(long position) {
        var chapter = mChapters.GetChapterAt(position);
        if (chapter != null) {
            RenameChapter(chapter);
        }
    }

    public void ToggleSkipChapter(Chapter chapter) {
        UpdateChapter(chapter, null, !chapter.Skip);
    }
    public void ToggleSkipChapter(long position) {
        var chapter = mChapters.GetChapterAt(position);
        if (chapter != null) {
            UpdateChapter(chapter, null, !chapter.Skip);
        } else {
            AddChapter(0, skip: true);
        }
    }

    public void Undo() {
        lock (mChapters) {
            if (mHistoryIndex > 0) {
                mHistoryIndex--;
                var list = mChapterHistory[mHistoryIndex];
                mChapters.Set(list);
                ClearRangeCache();  // Skip属性が変化したかチェックすべきだが、そこまで厳密にやることもないだろう。
                ChapterList.Value = list;
            }
        }
    }

    public void Redo() {
        lock (mChapters) {
            if (mHistoryIndex < mChapterHistory.Count - 1) {
                mHistoryIndex++;
                var list = mChapterHistory[mHistoryIndex];
                mChapters.Set(list);
                ClearRangeCache();
                ChapterList.Value = list;
            }
        }
    }

    #endregion

    #region Find Chapter


    ///**
    // * 指定位置(current)近傍のインデックスを取得
    // * 
    // * @param prev (out) currentの前（なければ-1）
    // * @param next (out) currentの次（なければ-1）
    // * @return true: currentがヒット（prevとnextにひとつ前/後のindexがセットされる）
    // *         false: ヒットしていない
    // */
    //public static int GetNeighbourIndexOf<T>(SortedList<long, T> list, long current, out int prev, out int next) {
    //    prev = next = -1;
    //    int count = list.Count, s = 0, e = count - 1, m;
    //    if (e < 0) {
    //        return -1;
    //    }

    //    var markers = list.Keys;
    //    if (markers[e] < current) {
    //        prev = e;
    //        return -1;
    //    }

    //    while (s < e) {
    //        m = (s + e) / 2;
    //        long v = markers[m];
    //        if (v == current) {
    //            prev = m - 1;
    //            if (m < count - 1) {
    //                next = m + 1;
    //            }
    //            return m;
    //        }
    //        else if (v < current) {
    //            s = m + 1;
    //        }
    //        else // current < markers[m]
    //        {
    //            e = m;
    //        }
    //    }
    //    next = s;
    //    prev = s - 1;
    //    return -1;
    //}

    //public int FindChapter(long posMs, out int prev, out int next) {
    //    lock (mChapters) {
    //        return GetNeighbourIndexOf(mChapters, posMs, out prev, out next);
    //    }
    //}

    public Chapter? NextChapter(long current) {
        lock (mChapters) {
            return mChapters.NextChapter(current);
        }
    }

    public Chapter? PrevChapter(long current) {
        lock (mChapters) {
            return mChapters.PrevChapter(current);
        }
    }

    public Chapter? NextEnabledChapter(long current) {
        lock (mChapters) {
            return mChapters.NextEnabledChapter(current);
        }
    }

    public Chapter? PrevEnabledChapter(long current, bool isPlaying) {
        lock (mChapters) {
            return mChapters.PrevEnabledChapter(current, isPlaying);
        }
    }

    public Chapter? GetChapterAt(long current) {
        lock (mChapters) {
            return mChapters.GetChapterAt(current);
        }
    }

    ///**
    // * 現在位置から後方で、最も近い有効区間の位置を返す。
    // */
    //public (long?, Chapter?) GetNextPlayableChapter(long pos) {
    //    var chapter = GetChapterAt(pos);
    //    if (chapter != null && !chapter.Enabled) {
    //        // posは無効化チャプター内に位置している
    //        // 次の有効チャプターの先頭を探す
    //        chapter = NextEnabledChapter(pos);
    //        if (chapter != null) {
    //            return (chapter.Position, chapter);
    //        }
    //        else {
    //            return (null, null);
    //        }
    //    }
    //    // 現在位置が有効
    //    return (pos, chapter);
    //}

    public long FirstEnabledPosition() {
        lock (mChapters) {
            return (EnabledRanges.Count > 0) ? EnabledRanges.First().Start : 0L;
        }
    }
    public long LastEnabledPosition(long duration) {
        lock (mChapters) {
            return (EnabledRanges.Count > 0) ? EnabledRanges.Last().ActualEnd(duration) : duration;
        }
    }
    #endregion

    #region Chapter Ranges

    //private IEnumerable<Chapter> ChapterListWithHeadChapter() {
    //    if (mChapters.Count == 0 || mChapters.Values.First().Position > 0L) {
    //        yield return new Chapter { Position = 0L, Skip = false };
    //    }
    //    foreach (var chapter in mChapters.Values) {
    //        yield return chapter;
    //    }
    //}

    //private IEnumerable<TimeRange> GetEnabledRanges() {
    //    var skipping = false;
    //    var checking = 0L;
    //    foreach (var r in ChapterListWithHeadChapter()) {
    //        if (skipping != r.Skip) {
    //            if (r.Skip) {
    //                // enabled --> disabled at r.position
    //                skipping = true;
    //                if (checking < r.Position) {
    //                    yield return new TimeRange(checking, r.Position);
    //                    checking = r.Position;
    //                }
    //            }
    //            else {
    //                // disabled --> enabled at r.position
    //                skipping = false;
    //                checking = r.Position;
    //            }
    //        }
    //    }
    //    if (!skipping) {
    //        yield return new TimeRange(checking);
    //    }
    //}

    //private IEnumerable<TimeRange> GetDisabledRanges() {
    //    return ReverseRange(EnabledRanges);
    //}

    private List<TimeRange>? mEnabledRangeCache = null;
    private List<TimeRange>? mDisabledRangeCache = null;

    private void ClearRangeCache() {
        mEnabledRangeCache = null;
        mDisabledRangeCache = null;
    }

    public IList<TimeRange> EnabledRanges {
        get {
            lock (mChapters) {
                if (mEnabledRangeCache != null) {
                    return mEnabledRangeCache;
                }
                mEnabledRangeCache = mChapters.GetEnabledRanges().ToList();
                return mEnabledRangeCache;
            }
        }
    }

    public IList<TimeRange> DisabledRanges {
        get {
            lock (mChapters) {
                if (mDisabledRangeCache != null) {
                    return mDisabledRangeCache;
                }
                mDisabledRangeCache = ReverseRange(EnabledRanges).ToList();
                return mDisabledRangeCache;
            }
        }
    }

    #endregion
}
