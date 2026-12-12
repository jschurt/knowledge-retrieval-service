namespace WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;

/// <summary>
/// Stores and retrieves the physical document files, abstracting away where/how they are kept
/// (local disk today, could be cloud storage later). Keeps the application layer free of direct
/// file I/O. This is a capability the domain REQUIRES.
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Saves the given content and returns the opaque storage path to persist (in Document.StoragePath).
    /// The caller provides a stable KEY (the document id) and the file EXTENSION; the implementation
    /// decides the physical name/path from those. The returned path is treated as opaque by callers.
    /// </summary>
    /// <param name="content">The file content to store.</param>
    /// <param name="documentId">The document's id — the stable identity of the file.</param>
    /// <param name="fileExtension">The file extension to preserve (e.g., ".pdf").</param>
    /// <returns>The opaque storage path where the file was saved.</returns>
    Task<string> SaveAsync(
        Stream content,
        Guid documentId,
        string fileExtension,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens the file at the given storage path for reading (e.g., to stream it in a download).
    /// </summary>
    /// <param name="storagePath">The path returned by SaveAsync (as stored in Document.StoragePath).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A readable stream of the file's content. The caller is responsible for disposing it.</returns>
    Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the file at the given storage path. Does nothing if it does not exist.
    /// </summary>
    /// <param name="storagePath">The path returned by SaveAsync.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default);
}
