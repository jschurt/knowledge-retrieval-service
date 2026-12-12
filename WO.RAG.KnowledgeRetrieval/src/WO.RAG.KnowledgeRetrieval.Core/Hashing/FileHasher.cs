using System.Security.Cryptography;

namespace WO.RAG.KnowledgeRetrieval.Core.Hashing;

/// <summary>
/// Computes a stable content hash used for duplicate detection. Uses SHA-256 from the .NET base
/// class library (not an external dependency). This is intentionally a fixed system rule, not a
/// swappable strategy: changing it would invalidate all previously stored hashes and break dedup.
/// </summary>
public static class FileHasher
{
    /// <summary>
    /// Computes the SHA-256 hash of the stream's content, returned as a lowercase hex string.
    /// Reads the stream to the end; if the stream is seekable, its position is reset to 0 afterwards
    /// so the caller can read it again (e.g., to store or process the file).
    /// </summary>
    /// <param name="content">The content to hash.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The SHA-256 hash as a 64-character lowercase hexadecimal string.</returns>
    public static async Task<string> ComputeSha256Async(
        Stream content,
        CancellationToken cancellationToken = default)
    {
        byte[] hashBytes = await SHA256.HashDataAsync(content, cancellationToken);

        if (content.CanSeek)
            content.Position = 0;

        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
