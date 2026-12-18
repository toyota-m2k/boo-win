using BooWin.model.editor;
using System;
using System.Linq;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("UnitMSTest")]

namespace BooWin.view.viewmodel;

internal sealed class EditSessionAutoSave : IDisposable {
    private readonly IDisposable _subscription;
    private bool _disposed;

    public EditSessionAutoSave(EditSession session, ChapterListViewModel chapters, IObservable<Unit> settingsChanged,
        Action save, IScheduler timerScheduler, IScheduler uiScheduler) {
        var chapterEdits = Observable.FromEvent(
                handler => chapters.Edited += handler,
                handler => chapters.Edited -= handler)
            .Do(_ => {
                if (!_disposed) {
                    // A player rebind can reload chapters before the delayed save runs.
                    session.Chapters = chapters.ChapterList.Value.ToList();
                }
            });
        _subscription = Observable.Merge(chapterEdits, settingsChanged)
            .Throttle(TimeSpan.FromSeconds(1), timerScheduler)
            .ObserveOn(uiScheduler)
            .Subscribe(_ => {
                if (!_disposed) save();
            });
    }

    public void Dispose() {
        _disposed = true;
        _subscription.Dispose();
    }
}
