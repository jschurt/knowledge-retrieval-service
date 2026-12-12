using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Storage.FileSystem.Options;

namespace WO.RAG.KnowledgeRetrieval.Infrastructure.Storage.FileSystem;

/// <summary>
/// Stores document files on the local file system, under a configurable base directory.
/// Files are named by the document id (+ extension). Document.StoragePath keeps only the RELATIVE
/// path (the file name), so the base directory can change without invalidating stored paths.
/// </summary>
public class FileStorage : IFileStorage
{
    private readonly string _basePath;
    private readonly ILogger<FileStorage> _logger;

    public FileStorage(IOptions<FileStorageOptions> options, ILogger<FileStorage> logger)
    {
        _basePath = options.Value.BasePath;
        _logger = logger;

        // Ensure the base directory exists (created once, on construction).
        Directory.CreateDirectory(_basePath);
    }

    /// <summary>Combines the configurable base directory with a relative storage path.</summary>
    private string ResolveFullPath(string relativePath) => Path.Combine(_basePath, relativePath);


    public async Task<string> SaveAsync(
        Stream content,
        Guid documentId,
        string fileExtension,
        CancellationToken cancellationToken = default)
    {
        // The relative path is what we persist (in Document.StoragePath): just the file name,
        // derived from the document id + extension. Naming by id avoids collisions.
        var relativePath = documentId + fileExtension;
        var fullPath = ResolveFullPath(relativePath);

        // Create/overwrite the file and copy the stream into it.
        await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        _logger.LogInformation("Saved file for document {DocumentId} at {RelativePath}.", documentId, relativePath);

        return relativePath;
    }

    public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveFullPath(storagePath);

        if (!File.Exists(fullPath))
        {
            _logger.LogWarning("File not found for storage path {StoragePath}.", storagePath);
            throw new FileNotFoundException($"Stored file not found: {storagePath}", fullPath);
        }

        // Return a read-only stream; the CALLER is responsible for disposing it.
        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveFullPath(storagePath);

        // Idempotent: deleting a missing file is not an error.
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted file at {StoragePath}.", storagePath);
        }

        return Task.CompletedTask;
    }

}
