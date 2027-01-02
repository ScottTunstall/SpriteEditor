namespace SpriteEditor.Core.History;

/// <summary>The undo and redo steps of one document, limited by number and by memory.</summary>
internal sealed class DocumentHistory
{
    private const int MaximumSteps = 100;
    private const int BytesPerPixel = 4;
    private readonly List<DocumentSnapshot> _undo = [];
    private readonly Stack<DocumentSnapshot> _redo = [];

    internal bool CanUndo => _undo.Count > 0;
    internal bool CanRedo => _redo.Count > 0;

    /// <summary>Records the state before an edit, and forgets the oldest steps if there are now too many.</summary>
    /// <param name="before">The state before the edit.</param>
    /// <param name="byteLimit">The most memory to use. The latest step is always kept, however large it is.</param>
    internal void Add(DocumentSnapshot before, long byteLimit)
    {
        _redo.Clear();
        _undo.Add(before);
        int excess = Math.Max(_undo.Count - MaximumSteps, CountStepsOver(byteLimit));
        _undo.RemoveRange(0, excess);
    }

    /// <summary>Goes back one step.</summary>
    /// <param name="current">The state to return to on redo.</param>
    /// <returns>The state before the last edit.</returns>
    internal DocumentSnapshot Undo(DocumentSnapshot current)
    {
        DocumentSnapshot previous = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Push(current);
        return previous;
    }

    /// <summary>Goes forward one step.</summary>
    /// <param name="current">The state to return to on undo.</param>
    /// <returns>The state after the edit that was undone.</returns>
    internal DocumentSnapshot Redo(DocumentSnapshot current)
    {
        _undo.Add(current);
        return _redo.Pop();
    }

    // Counts back from the latest step, so that the ones that do not fit are the oldest.
    private int CountStepsOver(long byteLimit)
    {
        var counted = new HashSet<object>(ReferenceEqualityComparer.Instance);
        long size = 0;
        for (int index = _undo.Count - 1; index >= 0; index--)
        {
            size += GetAddedSize(_undo[index], counted);
            if (size > byteLimit && index < _undo.Count - 1)
            {
                return index + 1;
            }
        }

        return 0;
    }

    // Steps that only changed the selection share their pixels with the step before, so count those once.
    private static long GetAddedSize(DocumentSnapshot snapshot, HashSet<object> counted)
    {
        long size = counted.Add(snapshot.Pixels) ? (long)snapshot.Pixels.Length * BytesPerPixel : 0;
        return snapshot.Selection is { } selection && counted.Add(selection)
            ? size + (long)selection.Width * selection.Height
            : size;
    }
}
