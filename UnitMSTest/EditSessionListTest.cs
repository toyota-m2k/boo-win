using BooWin.model;
using BooWin.model.editor;
using BooWin.view.viewmodel;
using System.Collections.Specialized;

namespace UnitMSTest;

[TestClass]
public class EditSessionListTest {
    private static EditSession Session(string id, string name, int chapterCount = 0) => new() {
        SessionId = id,
        Item = new MediaItem { Name = name },
        OrgChapters = Enumerable.Range(0, chapterCount).Select(_ => new Chapter()).ToList(),
    };

    [TestMethod]
    public void SynchronizeUpdatesItemsWithoutReorderingOrReplacingThem() {
        var sessions = new EditSessionList();
        sessions.Synchronize(new[] { Session("first", "First"), Session("second", "Second") });
        var first = sessions[0];
        var second = sessions[1];
        var collectionChanges = new List<NotifyCollectionChangedAction>();
        var propertyChanges = new List<string?>();
        sessions.CollectionChanged += (_, e) => collectionChanges.Add(e.Action);
        second.PropertyChanged += (_, e) => propertyChanges.Add(e.PropertyName);
        var updatedSecond = Session("second", "Updated", 2);

        sessions.Synchronize(new[] { updatedSecond, Session("first", "First") });

        Assert.AreSame(first, sessions[0]);
        Assert.AreSame(second, sessions[1]);
        Assert.AreSame(updatedSecond, second.Session);
        Assert.AreEqual("Updated", second.Name);
        StringAssert.Contains(second.Summary, "2 chapters");
        Assert.HasCount(0, collectionChanges);
        CollectionAssert.Contains(propertyChanges, string.Empty);
    }

    [TestMethod]
    public void SynchronizeRemovesMissingItemsAndAppendsNewItems() {
        var sessions = new EditSessionList();
        sessions.Synchronize(new[] { Session("first", "First"), Session("second", "Second") });
        var second = sessions[1];
        var changes = new List<NotifyCollectionChangedAction>();
        sessions.CollectionChanged += (_, e) => changes.Add(e.Action);

        sessions.Synchronize(new[] { Session("third", "Third"), Session("second", "Updated") });

        Assert.HasCount(2, sessions);
        Assert.AreSame(second, sessions[0]);
        Assert.AreEqual("Updated", sessions[0].Name);
        Assert.AreEqual("third", sessions[1].Session.SessionId);
        CollectionAssert.AreEqual(new[] { NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Add }, changes);
    }
}
