using SpriteEditor.Core.Applications;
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

    /// <summary>Verifies that canceling a transaction restores the original pixels.</summary>
    [Fact]
    public void Should_RestoreOriginalPixels_When_TransactionIsCanceled()
    {
        // arrange
        var document = new ImageDocument(2, 2, Rgba.Black);

        // act
        using (DocumentTransaction transaction = document.BeginTransaction())
        {
            transaction.Pixels[0, 0] = Rgba.White;
            transaction.NotifyChanged();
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

    /// <summary>Verifies that differently written locations of one file are recognized.</summary>
    [Fact]
    public void Should_RecognizeFile_When_PathIsWrittenDifferently()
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
    public void Should_NotRecognizeFile_When_ImageHasNoPath()
    {
        // arrange
        var document = new ImageDocument(1, 1, Rgba.White);

        // act
        bool same = document.IsStoredAt(@"C:\sprites\hero.png");

        // assert
        Assert.False(same);
    }
}
