using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests saving and restoring selection shapes.</summary>
public sealed class SelectionShapeTests
{
    /// <summary>Verifies that a selection survives a save and restore cycle.</summary>
    [Fact]
    public void Should_RestoreSameSelection_When_JsonIsRoundTripped()
    {
        // arrange
        SelectionMask original = SelectionTools.FromEllipse(6, 6, new PixelRectangle(1, 1, 4, 4));

        // act
        string json = SelectionShapeSerializer.Serialize(original);
        SelectionMask restored = SelectionShapeSerializer.Deserialize(json, 6, 6);

        // assert
        Assert.True(original.ContentEquals(restored));
        Assert.DoesNotContain("255, 255, 255", json);
    }

    /// <summary>Verifies that a saved shape can be recreated for a document with different dimensions.</summary>
    [Fact]
    public void Should_RecreateShape_When_DocumentDimensionsDiffer()
    {
        // arrange
        SelectionMask original = SelectionTools.FromRectangle(2, 2, new PixelRectangle(0, 0, 2, 2));
        string json = SelectionShapeSerializer.Serialize(original);

        // act
        SelectionMask restored = SelectionShapeSerializer.Deserialize(json, 4, 4);

        // assert
        Assert.Equal(4, restored.Width);
        Assert.Equal(4, restored.Height);
        Assert.Equal(4, restored.Count);
        Assert.True(restored[1, 1]);
        Assert.False(restored[3, 3]);
    }
}
