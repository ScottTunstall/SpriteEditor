using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

public sealed class CoreTests
{
    [Fact]
    public void PixelBufferStoresRowMajorRgbaValues()
    {
        var buffer = new PixelBuffer(2, 2, Rgba.White)
        {
            [1, 0] = new Rgba(1, 2, 3, 4)
        };

        Assert.Equal(new Rgba(1, 2, 3, 4), buffer[1, 0]);
        Assert.Equal(Rgba.White, buffer[0, 1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer[2, 0]);
    }

    [Fact]
    public void RectangleSelectionClipsAndCombines()
    {
        SelectionMask first = SelectionTools.FromRectangle(4, 4,
            new PixelRectangle(-1, -1, 3, 3));
        SelectionMask second = SelectionTools.FromRectangle(4, 4,
            new PixelRectangle(1, 1, 3, 3));

        SelectionMask added = first.Combine(second, SelectionCombineMode.Add);
        SelectionMask intersected = first.Combine(second, SelectionCombineMode.Intersect);

        Assert.True(added[0, 0]);
        Assert.True(added[3, 3]);
        Assert.True(intersected[1, 1]);
        Assert.False(intersected[0, 0]);
        Assert.Equal(1, intersected.Count);
    }

    [Fact]
    public void LassoAndEllipseProduceHardEdgedMasks()
    {
        SelectionMask lasso = SelectionTools.FromLasso(5, 5,
        [
            new PixelPoint(1, 1), new PixelPoint(4, 1), new PixelPoint(4, 4), new PixelPoint(1, 4)
        ]);
        SelectionMask ellipse = SelectionTools.FromEllipse(5, 5, new PixelRectangle(0, 0, 5, 5));

        Assert.True(lasso[2, 2]);
        Assert.False(lasso[0, 0]);
        Assert.True(ellipse[2, 2]);
        Assert.False(ellipse[0, 0]);
    }

    [Fact]
    public void MagicWandCanBeContiguousOrGlobal()
    {
        var buffer = new PixelBuffer(3, 1, Rgba.White)
        {
            [1, 0] = Rgba.Black,
            [2, 0] = Rgba.White
        };

        SelectionMask connected = SelectionTools.MagicWand(buffer, new PixelPoint(0, 0), 0);
        SelectionMask global = SelectionTools.MagicWand(buffer, new PixelPoint(0, 0), 0, contiguous: false);

        Assert.Equal(1, connected.Count);
        Assert.Equal(2, global.Count);
        Assert.False(connected[1, 0]);
        Assert.False(global[1, 0]);
    }

    [Fact]
    public void OutlineMergesStraightEdgesIntoCorners()
    {
        SelectionMask selection = SelectionTools.FromRectangle(8, 8, new PixelRectangle(2, 3, 4, 2));

        PixelPoint[] loop = Assert.Single(SelectionOutline.Trace(selection));

        Assert.Equal(4, loop.Length);
        Assert.Equal(
            new HashSet<PixelPoint> { new(2, 3), new(6, 3), new(6, 5), new(2, 5) },
            loop.ToHashSet());
    }

    [Fact]
    public void OutlineIncludesHolesAndSeparateAreas()
    {
        SelectionMask ring = SelectionTools.FromRectangle(9, 9, new PixelRectangle(0, 0, 5, 5))
            .Combine(SelectionTools.FromRectangle(9, 9, new PixelRectangle(1, 1, 3, 3)), SelectionCombineMode.Subtract);
        SelectionMask diagonal = ring.Combine(
            SelectionTools.FromRectangle(9, 9, new PixelRectangle(5, 5, 2, 2)), SelectionCombineMode.Add);

        Assert.Equal(2, SelectionOutline.Trace(ring).Count);
        int length = SelectionOutline.Trace(diagonal).Sum(loop => loop
            .Zip(loop.Skip(1).Append(loop[0]), (a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y)).Sum());
        Assert.Equal(20 + 12 + 8, length);
        Assert.Empty(SelectionOutline.Trace(new SelectionMask(4, 4)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OutlineCoversEveryEdgeOfAnIrregularSelection(int seed)
    {
        var random = new Random(seed);
        var pixels = new PixelBuffer(23, 17, Rgba.White);
        for (int index = 0; index < pixels.Length; index++)
        {
            pixels[index % 23, index / 23] = index > 0 && random.Next(2) == 0 ? Rgba.White : Rgba.Black;
        }

        SelectionMask selection = SelectionTools.MagicWand(pixels, new PixelPoint(0, 0), 0, contiguous: false);
        int expected = Enumerable.Range(0, pixels.Length)
            .Select(index => new PixelPoint(index % 23, index / 23))
            .Where(selection.Contains)
            .Sum(point => new[] { point.Offset(1, 0), point.Offset(-1, 0), point.Offset(0, 1), point.Offset(0, -1) }
                .Count(neighbor => !selection.Contains(neighbor)));

        int length = SelectionOutline.Trace(selection).Sum(loop => loop
            .Zip(loop.Skip(1).Append(loop[0]), (a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y)).Sum());

        Assert.Equal(expected, length);
    }

    [Fact]
    public void EmptySelectionMeansNoSelection()
    {
        var document = new ImageDocument(4, 4, Rgba.White);

        document.Execute(transaction => transaction.SetSelection(new SelectionMask(4, 4)));

        Assert.Null(document.Selection);
    }

    [Theory]
    [InlineData(1, 4, 4)]
    [InlineData(2, 4, 5)]
    [InlineData(3, 3, 5)]
    [InlineData(4, 3, 6)]
    [InlineData(5, 2, 6)]
    public void BrushPaintsExactlyItsSize(int brushSize, int first, int last)
    {
        var buffer = new PixelBuffer(10, 10, Rgba.White);
        var point = new PixelPoint(4, 4);

        PixelPainter.DrawLine(buffer, point, point, Rgba.Black, brushSize);

        Assert.Equal(brushSize * brushSize, buffer.ToArray().Count(color => color == Rgba.Black));
        Assert.Equal(Rgba.Black, buffer[first, first]);
        Assert.Equal(Rgba.Black, buffer[last, last]);
    }

    [Fact]
    public void HiddenRgbOfTransparentPixelsDoesNotAffectMatching()
    {
        var magenta = new Rgba(255, 0, 255, 0);
        var buffer = new PixelBuffer(3, 1, Rgba.Transparent)
        {
            [1, 0] = magenta,
            [2, 0] = Rgba.Black
        };

        SelectionMask selection = SelectionTools.MagicWand(buffer, new PixelPoint(0, 0), 0);
        ColorPalette palette = PaletteReader.FromPixels(buffer);

        Assert.Equal(magenta, buffer[1, 0]);
        Assert.Equal(2, selection.Count);
        Assert.Equal(2, palette.Entries.Count);
        Assert.Equal(255, magenta.Difference(Rgba.Black));
    }

    [Fact]
    public void TransformsPreserveExpectedPixels()
    {
        var buffer = new PixelBuffer(2, 3)
        {
            [0, 0] = Rgba.Black,
            [1, 2] = Rgba.White
        };

        PixelBuffer rotated = ImageTransforms.Rotate90Clockwise(buffer);
        PixelBuffer flipped = ImageTransforms.FlipHorizontal(buffer);
        PixelBuffer resized = ImageTransforms.Resize(buffer, 4, 6);

        Assert.Equal(3, rotated.Width);
        Assert.Equal(2, rotated.Height);
        Assert.Equal(Rgba.Black, rotated[2, 0]);
        Assert.Equal(Rgba.White, flipped[0, 2]);
        Assert.Equal(4, resized.Width);
        Assert.Equal(6, resized.Height);
    }

    [Fact]
    public void DocumentCommitsUndoRedoAndCancelsPreview()
    {
        var document = new ImageDocument(2, 2, Rgba.White);
        var editor = new DocumentEditor(document);
        editor.FillSelection(Rgba.Black);

        Assert.True(document.IsDirty);
        Assert.True(document.CanUndo);
        document.Undo();
        Assert.Equal(Rgba.White, document.Pixels[0, 0]);
        Assert.True(document.CanRedo);
        document.Redo();
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);

        using (DocumentTransaction transaction = document.BeginTransaction())
        {
            transaction.Pixels[0, 0] = Rgba.White;
            transaction.NotifyChanged();
            transaction.Cancel();
        }

        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
        document.MarkSaved(null);
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void PaletteReadersHandleGplPalAndAnimatorProCol()
    {
        ColorPalette gpl = PaletteReader.ReadGpl("GIMP Palette\nName: Test\n# comment\n255 0 1 Red\n2 3 4 Blue\n");
        ColorPalette pal = PaletteReader.ReadPal("JASC-PAL\n0100\n2\n10 20 30\n40 50 60\n");
        var col = new byte[776];
        col[4] = 0x23;
        col[5] = 0xB1;
        col[8] = 9;
        col[9] = 8;
        col[10] = 7;

        ColorPalette animator = PaletteReader.ReadCol(col);

        Assert.Equal("Test", gpl.Name);
        Assert.Equal(new Rgba(255, 0, 1, 255), gpl.Entries[0].Color);
        Assert.Equal(2, pal.Entries.Count);
        Assert.Equal(new Rgba(9, 8, 7, 255), animator.Entries[0].Color);
        Assert.Equal(256, animator.Entries.Count);
    }

    [Fact]
    public void SelectionJsonRoundTripsTheMask()
    {
        SelectionMask original = SelectionTools.FromEllipse(6, 6, new PixelRectangle(1, 1, 4, 4));
        string json = SelectionShapeSerializer.Serialize(original);
        SelectionMask restored = SelectionShapeSerializer.Deserialize(json, 6, 6);

        Assert.True(original.ContentEquals(restored));
        Assert.DoesNotContain("255, 255, 255", json);
    }

    [Fact]
    public void CropToNonRectangularSelectionClearsOutsideCorners()
    {
        var document = new ImageDocument(5, 5, Rgba.White);
        var editor = new DocumentEditor(document);
        document.Execute(transaction => transaction.SetSelection(
            SelectionTools.FromEllipse(5, 5, new PixelRectangle(0, 0, 5, 5))));

        editor.CropToSelection();

        Assert.Equal(5, document.Pixels.Width);
        Assert.Equal(Rgba.Transparent, document.Pixels[0, 0]);
        Assert.Equal(Rgba.White, document.Pixels[2, 2]);
    }

    [Fact]
    public void PalReaderSkipsBlankLinesBetweenEntries()
    {
        ColorPalette palette = PaletteReader.ReadPal(
            "JASC-PAL\n0100\n2\n1 2 3\n\n4 5 6\n");

        Assert.Equal(2, palette.Entries.Count);
        Assert.Equal(new Rgba(4, 5, 6, 255), palette.Entries[1].Color);
    }

    [Fact]
    public void CopyMoveLeavesTheOriginalPixelsInPlace()
    {
        var buffer = new PixelBuffer(2, 1, Rgba.White)
        {
            [0, 0] = Rgba.Black
        };

        PixelBuffer moved = ImageTransforms.MovePixels(buffer, null, 1, 0, copy: true);

        Assert.Equal(Rgba.Black, moved[0, 0]);
        Assert.Equal(Rgba.Black, moved[1, 0]);
    }

    [Fact]
    public void RecolorHonorsToleranceAndSelection()
    {
        var buffer = new PixelBuffer(2, 1, new Rgba(10, 10, 10, 255))
        {
            [1, 0] = new Rgba(20, 20, 20, 255)
        };
        SelectionMask selection = SelectionTools.FromRectangle(2, 1, new PixelRectangle(0, 0, 1, 1));

        PixelPainter.Recolor(buffer, selection, new Rgba(10, 10, 10, 255), Rgba.Black, tolerance: 5);

        Assert.Equal(Rgba.Black, buffer[0, 0]);
        Assert.Equal(new Rgba(20, 20, 20, 255), buffer[1, 0]);
    }

    [Fact]
    public void GeometryAndRgbaHelpersRoundTripValues()
    {
        Assert.Equal(new PixelPoint(0, 0), PixelPoint.Zero);

        var rectangle = new PixelRectangle(1, 1, 2, 2);
        Assert.True(rectangle.Contains(new PixelPoint(1, 1)));
        Assert.False(rectangle.Contains(new PixelPoint(3, 3)));

        var color = new Rgba(1, 2, 3, 4);
        Assert.Equal(color, Rgba.FromArgb(color.ToArgb()));
        Assert.Equal(new Rgba(1, 2, 3, 9), color.WithAlpha(9));
    }

    [Fact]
    public void PixelBufferCanCopyAndExportPixels()
    {
        var source = new PixelBuffer(2, 1, Rgba.Black)
        {
            [1, 0] = Rgba.White
        };
        Rgba[] values = source.ToArray();
        values[0] = Rgba.Transparent;

        Assert.Equal(Rgba.Black, source[0, 0]);
        Assert.Equal(Rgba.White, values[1]);

        var destination = new PixelBuffer(2, 1, Rgba.Transparent);
        destination.CopyFrom(source);
        Assert.Equal(source[0, 0], destination[0, 0]);
        Assert.Equal(source[1, 0], destination[1, 0]);
        Assert.Throws<ArgumentException>(() => destination.CopyFrom(new PixelBuffer(1, 1)));
    }

    [Fact]
    public void SelectionCanBeCleared()
    {
        SelectionMask selection = SelectionTools.FromRectangle(3, 3, new PixelRectangle(0, 0, 3, 3));
        selection.Clear();

        Assert.Equal(0, selection.Count);
        Assert.False(selection[0, 0]);
    }

    [Fact]
    public void DocumentEditorSupportsRecolorAndGradientCommands()
    {
        var document = new ImageDocument(2, 1, Rgba.White);
        var editor = new DocumentEditor(document);
        editor.Recolor(new PixelPoint(0, 0), Rgba.Black, Rgba.White, 0, RecolorMode.SamplingOnce);
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);

        editor.DrawLinearGradient(new PixelPoint(0, 0), new PixelPoint(1, 0), Rgba.Black, Rgba.White);
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
        Assert.Equal(Rgba.White, document.Pixels[1, 0]);
    }
}
