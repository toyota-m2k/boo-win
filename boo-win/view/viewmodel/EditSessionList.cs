using BooWin.model.editor;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace BooWin.view.viewmodel;

public sealed class EditSessionListItem : INotifyPropertyChanged {
    public EditSession Session { get; private set; }
    public string Name => Session.Name;
    public string Summary => Session.Summary;
    public string StatusText => Session.StatusText;
    public bool IsInvalid => Session.IsInvalid;

    public event PropertyChangedEventHandler? PropertyChanged;

    public EditSessionListItem(EditSession session) {
        Session = session;
    }

    public void Update(EditSession session) {
        Session = session;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }
}

public sealed class EditSessionList : ObservableCollection<EditSessionListItem> {
    public void Synchronize(IEnumerable<EditSession> sessions) {
        var incoming = sessions.ToDictionary(session => session.SessionId);
        foreach (var item in this.ToList()) {
            if (incoming.Remove(item.Session.SessionId, out var updated)) {
                item.Update(updated);
            } else {
                Remove(item);
            }
        }
        foreach (var session in incoming.Values) {
            Add(new EditSessionListItem(session));
        }
    }
}
