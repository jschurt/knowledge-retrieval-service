namespace WO.RAG.KnowledgeRetrieval.Core.Models;

/// <summary>
/// A raw text chunk produced by the chunker: text plus the page it came from (if any).
/// This is the material used to later build a DocumentChunk entity — it intentionally
/// has no Id, DocumentId, or embedding yet; those are added in later ingestion steps.
/// Keeping it separate keeps the chunker unaware of persistence and embeddings.
/// 
/// public record TextChunk(int? PageNumber, string Content);
/// </summary>
/// <param name="PageNumber">
/// The 1-based page number this chunk came from, or null for formats without pages.
/// </param>
/// <param name="Content">The clean text of the chunk (no "passage: " prefix).</param>
public record TextChunk(int? PageNumber, string Content);
