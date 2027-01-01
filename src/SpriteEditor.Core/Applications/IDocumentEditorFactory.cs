using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Applications;

/// <summary>Creates editing commands for a document.</summary>
public interface IDocumentEditorFactory
{
    /// <summary>Creates an editor for the supplied document.</summary>
    /// <param name="document">The document to edit.</param>
    /// <returns>Editing commands for the document.</returns>
    DocumentEditor Create(ImageDocument document);
}
