using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests document state, transactions, and history.</summary>
public sealed class ImageDocumentTests
{
    /// <summary>Verifies that an empty selection is treated as no selection.</summary>
    [Fact]
    public void Should_TreatEmptySelectionAsNoSelection_When_SelectionIsEmpty()
    {
        // arrange
        var document = new ImageDocument(4, 4, Rgba.White);

        // act
        document.Execute(transaction => transaction.SetSelection(new SelectionMask(4, 4)));

        // assert
        Assert.Null(document.Selection);
    }

    /// <summary>Verifies that an edit is saved as an undoable action.</summary>
    [Fact]
    public void Should_SaveUndoableEdit_When_TransactionIsCommitted()
    {
        // arrange
        var document = new ImageDocument(2, 2, Rgba.White);
        var editor = new DocumentEditor(document);

        // act
        editor.FillSelection(Rgba.Black);

        // assert
        Assert.True(document.IsDirty);
        Assert.True(document.CanUndo);
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
    }

    /// <summary>Verifies that undo restores the pixels from before the edit.</summary>
    [Fact]
    public void Should_RestorePreviousPixels_When_UndoIsCalled()
    {
        // arrange
        var document = new ImageDocument(2, 2, Rgba.White);
        var editor = new DocumentEditor(document);
        editor.FillSelection(Rgba.Black);

        // act
        document.Undo();

        // assert
        Assert.Equal(Rgba.White, document.Pixels[0, 0]);
        Assert.True(document.CanRedo);
    }

    /// <summary>Verifies that redo reapplies the edit reversed by undo.</summary>
    [Fact]
    public void Should_ReapplyEdit_When_RedoIsCalled()
    {
        // arrange
        var document = new ImageDocument(2, 2, Rgba.White);
        var editor = new DocumentEditor(document);
        editor.FillSelection(Rgba.Black);
        document.Undo();

        // act
        document.Redo();

        // assert
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
    }

    /// <summary>Verifies that cancelling a transaction restores the original pixels.</summary>
    [Fact]
    public void Should_RestoreOriginalPixels_When_TransactionIsCanceled()
    {
        // arrange
        var document = new ImageDocument(2, 2, Rgba.Black);

        // act
        using (DocumentTransaction transaction = document.BeginTransaction())
        {
            transaction.Pixels[0, 0] = Rgba.White;
            transaction.Cancel();
        }

        // assert
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
    }

    /// <summary>Verifies that marking an image as saved clears its dirty state.</summary>
    [Fact]
    public void Should_ClearDirtyState_When_ImageIsMarkedSaved()
    {
        // arrange
        var document = new ImageDocument(2, 2, Rgba.White);

        // act
        document.MarkSaved(null);

        // assert
        Assert.False(document.IsDirty);
    }

    /// <summary>Verifies that a document cannot be created with a selection of the wrong size.</summary>
    [Fact]
    public void Should_Throw_When_SelectionDimensionsDoNotMatch()
    {
        // arrange
        var buffer = new PixelBuffer(2, 2);
        var selection = new SelectionMask(1, 1);

        // act
        Exception? exception = Record.Exception(() => ImageDocument.FromBuffer(buffer, selection));

        // assert
        Assert.IsType<ArgumentException>(exception);
    }

    /// <summary>Verifies that differently written locations of one file are recognised.</summary>
    [Fact]
    public void Should_RecogniseFile_When_PathIsWrittenDifferently()
    {
        // arrange
        var document = new ImageDocument(1, 1, Rgba.White);
        document.MarkSaved(@"C:\sprites\hero.png");

        // act
        bool same = document.IsStoredAt(@"c:\Sprites\walk\..\HERO.PNG");
        bool other = document.IsStoredAt(@"C:\sprites\villain.png");

        // assert
        Assert.True(same);
        Assert.False(other);
    }

    /// <summary>Verifies that an image without a file matches no location.</summary>
    [Fact]
    public void Should_NotRecogniseFile_When_ImageHasNoPath()
    {
        // arrange
        var document = new ImageDocument(1, 1, Rgba.White);

        // act
        bool same = document.IsStoredAt(@"C:\sprites\hero.png");

        // assert
        Assert.False(same);
    }

    /// <summary>Verifies that nothing outside a transaction sees its changes before they are saved.</summary>
    [Fact]
    public void Should_HideChanges_When_TransactionIsNotCommitted()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);
        var events = new List<string>();
        document.Changed += (_, _) => events.Add("pixels");
        document.SelectionChanged += (_, _) => events.Add("selection");

        // act
        using DocumentTransaction transaction = document.BeginTransaction();
        transaction.Pixels[0, 0] = Rgba.Black;
        transaction.SetSelection(SelectionMask.Full(2, 1));

        // assert
        Assert.Equal(Rgba.White, document.Pixels[0, 0]);
        Assert.Null(document.Selection);
        Assert.Empty(events);
    }

    /// <summary>Verifies that listeners see the finished edit, with the pixels and the selection both changed.</summary>
    [Fact]
    public void Should_NotifyOnceEverythingHasChanged_When_TransactionIsCommitted()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);
        var seen = new List<(string Name, Rgba Colour, int? Selected)>();
        document.Changed += (_, _) => seen.Add(("pixels", document.Pixels[0, 0], document.Selection?.Count));
        document.SelectionChanged += (_, _) => seen.Add(("selection", document.Pixels[0, 0], document.Selection?.Count));

        // act
        document.Execute(transaction =>
        {
            transaction.SetSelection(SelectionMask.Full(2, 1));
            transaction.Pixels[0, 0] = Rgba.Black;
        });

        // assert
        Assert.Equal([("pixels", Rgba.Black, 2), ("selection", Rgba.Black, 2)], seen);
    }

    /// <summary>Verifies that an edit that fails part-way leaves the image as it was and ready for the next edit.</summary>
    [Fact]
    public void Should_LeaveImageUnchanged_When_EditFails()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);

        // act
        Exception? exception = Record.Exception(() => document.Execute(transaction =>
        {
            transaction.Pixels[0, 0] = Rgba.Black;
            throw new InvalidOperationException("Failed");
        }));

        // assert
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(Rgba.White, document.Pixels[0, 0]);
        Assert.False(document.CanUndo);
        document.BeginTransaction().Dispose();
    }

    /// <summary>Verifies that the oldest undo steps are forgotten when they would use too much memory.</summary>
    /// <param name="steps">How many steps the limit has room for.</param>
    /// <param name="expected">How many steps should be kept.</param>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(50, 5)]
    public void Should_KeepLatestSteps_When_MemoryLimitIsReached(int steps, int expected)
    {
        // arrange
        const int BytesPerStep = 10 * 10 * 4;
        var document = new ImageDocument(10, 10, Rgba.White) { HistoryByteLimit = steps * BytesPerStep };
        for (byte level = 1; level <= 5; level++)
        {
            Fill(document, new Rgba(level, 0, 0, 255));
        }

        // act
        int undone = UndoAll(document);

        // assert
        Assert.Equal(expected, undone);
        Assert.Equal(expected == 5 ? Rgba.White : new Rgba((byte)(5 - expected), 0, 0, 255), document.Pixels[0, 0]);
    }

    /// <summary>Verifies that changing only the selection does not use up memory for copies of the pixels.</summary>
    [Fact]
    public void Should_CountPixelsOnce_When_OnlySelectionChanges()
    {
        // arrange
        const int RoomForOneImageAndTenSelections = 10 * 10 * (4 + 10);
        var document = new ImageDocument(10, 10, Rgba.White) { HistoryByteLimit = RoomForOneImageAndTenSelections };
        for (int width = 1; width <= 10; width++)
        {
            SelectionMask selection = SelectionTools.FromRectangle(10, 10, new PixelRectangle(0, 0, width, 1));
            document.Execute(transaction => transaction.SetSelection(selection));
        }

        // act
        int undone = UndoAll(document);

        // assert
        Assert.Equal(10, undone);
        Assert.Null(document.Selection);
    }

    /// <summary>Verifies that no more than one hundred steps are kept, however small they are.</summary>
    [Fact]
    public void Should_KeepOneHundredSteps_When_ThereAreMore()
    {
        // arrange
        var document = new ImageDocument(1, 1, Rgba.White);
        for (byte level = 1; level <= 120; level++)
        {
            Fill(document, new Rgba(level, 0, 0, 255));
        }

        // act
        int undone = UndoAll(document);

        // assert
        Assert.Equal(100, undone);
        Assert.Equal(new Rgba(20, 0, 0, 255), document.Pixels[0, 0]);
    }

    private static void Fill(ImageDocument document, Rgba colour) =>
        document.Execute(transaction => PixelPainter.Fill(transaction.Pixels, null, colour));

    private static int UndoAll(ImageDocument document)
    {
        int undone = 0;
        while (document.CanUndo)
        {
            document.Undo();
            undone++;
        }

        return undone;
    }
}
