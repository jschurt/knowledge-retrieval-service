namespace WO.RAG.KnowledgeRetrieval.Core.Models;

/// <summary>
/// A unit of extracted text, optionally tagged with a page number.
/// Immutable value object used during ingestion to preserve traceability.
/// </summary>
/// <param name="PageNumber">
/// The 1-based page number in the source document, or null for formats without pages
/// (e.g., TXT, Markdown, HTML).
/// </param>
/// <param name="Text">The raw text of this unit.</param>
public record ExtractedText(int? PageNumber, string Text);
