using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Applications;

/// <summary>Creates the standard document editor implementation.</summary>
public sealed class DocumentEditorFactory : IDocumentEditorFactory
{
    /// <summary>Creates an editor for the supplied document.</summary>
    /// <param name="document">The document to edit.</param>
    /// <returns>Editing commands for the document.</returns>
    public DocumentEditor Create(ImageDocument document) => new(document);
}
