
using Microsoft.Extensions.DependencyInjection;
using WG.MiEditor.Core.Services.Drawing.Editing.History.Model;
using WG.MiEditor.Shared.AutoScanning;
using WG.MiEditor.Shared.Configuration.AppSettings;

namespace WG.MiEditor.Core.Services.Drawing.Editing.History.Journal;

/// <summary>
/// Keeps recent operations available for undo and redo. Uses linked lists so the oldest
/// entries can be evicted when depth or memory limits are reached. Entries move between
/// undo and redo lists, and recording clears redo.
///
/// Thread-safe: recording may occur on a worker thread while undo and redo are driven
/// from the UI, so all access is locked.
/// </summary>
[RegisterService(ServiceLifetime.Singleton, As = new[] { typeof(IEditHistoryJournal) })]
public sealed class EditHistoryJournal : IEditHistoryJournal
{
    private readonly LinkedList<EditOperationEntry> undoCache = new();
    private readonly LinkedList<EditOperationEntry> redoCache = new();

    private readonly object gate = new();

    private readonly int maxDepth;
    private readonly long maxTotalBytes;

    /// <summary>
    /// Uses <see cref="EditHistoryConfiguration"/> defaults so the values are defined in one place.
    /// Dependency injection should prefer the overload taking <see cref="EditHistoryConfiguration"/>;
    /// this overload exists for environments where it is not registered.
    /// </summary>
    public EditHistoryJournal()
        : this(new EditHistoryConfiguration())
    {
    }

    public EditHistoryJournal(EditHistoryConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentOutOfRangeException.ThrowIfLessThan(configuration.MaxUndoDepth, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(configuration.MaxTotalBytes, 1);

        maxDepth = configuration.MaxUndoDepth;
        maxTotalBytes = configuration.MaxTotalBytes;
    }

    public event EventHandler? Changed;

    public bool CanUndo
    {
        get { lock (gate) { return undoCache.Count > 0; } }
    }

    public bool CanRedo
    {
        get { lock (gate) { return redoCache.Count > 0; } }
    }

    public int UndoDepth
    {
        get { lock (gate) { return undoCache.Count; } }
    }

    public int RedoDepth
    {
        get { lock (gate) { return redoCache.Count; } }
    }

    public bool Record(EditOperationEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        bool recorded;
        bool changed;

        lock (gate)
        {
            // A new operation makes the redo history unreachable from the current state, so it is
            // always cleared first, even if the operation is too large to keep.
            changed = redoCache.Count > 0;
            redoCache.Clear();

            // Evicting the entire history is pointless if this operation still would not fit, so
            // the existing history is left unchanged and the caller is notified.
            recorded = entry.ApproximateSizeInBytes() <= maxTotalBytes;

            if (recorded)
            {
                undoCache.AddLast(entry);
                changed = true;

                while (undoCache.Count > maxDepth)
                {
                    undoCache.RemoveFirst();
                }

                // The new entry is already known to fit, so eviction always stops with at least
                // that entry remaining.
                while (undoCache.Count > 1 && TotalSize() > maxTotalBytes)
                {
                    undoCache.RemoveFirst();
                }
            }
        }

        if (changed)
        {
            RaiseChanged();
        }

        return recorded;
    }

    public EditOperationEntry? PeekUndo()
    {
        lock (gate) { return undoCache.Last?.Value; }
    }

    public EditOperationEntry? PeekRedo()
    {
        lock (gate) { return redoCache.Last?.Value; }
    }

    public EditOperationEntry? PopUndoToRedo()
    {
        EditOperationEntry? entry;

        lock (gate)
        {
            entry = RemoveLast(undoCache);
            if (entry is null)
            {
                return null;
            }

            redoCache.AddLast(entry);
        }

        RaiseChanged();

        return entry;
    }

    public EditOperationEntry? PopRedoToUndo()
    {
        EditOperationEntry? entry;

        lock (gate)
        {
            entry = RemoveLast(redoCache);
            if (entry is null)
            {
                return null;
            }

            undoCache.AddLast(entry);
        }

        RaiseChanged();

        return entry;
    }

    public EditOperationEntry? DiscardUndo()
    {
        EditOperationEntry? entry;

        lock (gate)
        {
            entry = RemoveLast(undoCache);
        }

        if (entry is not null)
        {
            RaiseChanged();
        }

        return entry;
    }

    public void ClearRedo()
    {
        lock (gate)
        {
            if (redoCache.Count == 0)
            {
                return;
            }

            redoCache.Clear();
        }

        RaiseChanged();
    }

    public void RemapObjectId(string layerName, long oldObjectId, long newObjectId)
    {
        if (oldObjectId == newObjectId)
        {
            return;
        }

        bool remapped;

        lock (gate)
        {
            remapped = Remap(undoCache, layerName, oldObjectId, newObjectId);
            remapped |= Remap(redoCache, layerName, oldObjectId, newObjectId);
        }

        if (remapped)
        {
            RaiseChanged();
        }
    }

    public int DropEntriesReferencing(IReadOnlyCollection<FeatureIdentity> identities)
    {
        ArgumentNullException.ThrowIfNull(identities);

        if (identities.Count == 0)
        {
            return 0;
        }

        int dropped;

        lock (gate)
        {
            dropped = Drop(undoCache, identities) + Drop(redoCache, identities);
        }

        if (dropped > 0)
        {
            RaiseChanged();
        }

        return dropped;
    }

    public void Clear()
    {
        lock (gate)
        {
            if (undoCache.Count == 0 && redoCache.Count == 0)
            {
                return;
            }

            undoCache.Clear();
            redoCache.Clear();
        }

        RaiseChanged();
    }

    /// <summary>
    /// Calculated on demand rather than maintained incrementally. At this scale, walking
    /// the lists is simpler and less error-prone than keeping a running total in sync.
    /// </summary>
    private long TotalSize()
    {
        long total = 0;

        foreach (var entry in undoCache)
        {
            total += entry.ApproximateSizeInBytes();
        }

        foreach (var entry in redoCache)
        {
            total += entry.ApproximateSizeInBytes();
        }

        return total;
    }

    private static EditOperationEntry? RemoveLast(LinkedList<EditOperationEntry> list)
    {
        var last = list.Last;
        if (last is null)
        {
            return null;
        }

        list.RemoveLast();

        return last.Value;
    }

    private static bool Remap(
        LinkedList<EditOperationEntry> list,
        string layerName,
        long oldObjectId,
        long newObjectId)
    {
        var changed = false;

        for (var node = list.First; node is not null; node = node.Next)
        {
            var entry = node.Value;
            var changes = new List<FeatureChange>(entry.Changes.Count);
            var entryChanged = false;

            foreach (var change in entry.Changes)
            {
                var before = RemapSnapshot(change.Before, layerName, oldObjectId, newObjectId);
                var after = RemapSnapshot(change.After, layerName, oldObjectId, newObjectId);

                if (ReferenceEquals(before, change.Before) && ReferenceEquals(after, change.After))
                {
                    changes.Add(change);
                    continue;
                }

                entryChanged = true;
                changes.Add(change.WithSnapshots(before, after));
            }

            if (entryChanged)
            {
                node.Value = entry with { Changes = changes };
                changed = true;
            }
        }

        return changed;
    }

    private static FeatureSnapshot? RemapSnapshot(
        FeatureSnapshot? snapshot,
        string layerName,
        long oldObjectId,
        long newObjectId)
    {
        if (snapshot is null
            || snapshot.Identity.ObjectId != oldObjectId
            || !string.Equals(snapshot.Identity.LayerName, layerName, StringComparison.OrdinalIgnoreCase))
        {
            return snapshot;
        }

        return snapshot with { Identity = snapshot.Identity with { ObjectId = newObjectId } };
    }

    private static int Drop(LinkedList<EditOperationEntry> list, IReadOnlyCollection<FeatureIdentity> identities)
    {
        var dropped = 0;
        var node = list.First;

        while (node is not null)
        {
            var next = node.Next;

            if (identities.Any(identity => node.Value.References(identity)))
            {
                list.Remove(node);
                dropped++;
            }

            node = next;
        }

        return dropped;
    }

    // Raised outside the lock so a handler that calls back into the journal cannot deadlock.
    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
