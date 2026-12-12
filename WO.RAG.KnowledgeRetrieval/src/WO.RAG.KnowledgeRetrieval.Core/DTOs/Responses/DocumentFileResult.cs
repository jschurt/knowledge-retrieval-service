namespace WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;

/// <summary>
/// The payload for a file download: the file's content stream plus the file name the HTTP layer
/// needs to serve it (Content-Disposition). The MIME content type is intentionally NOT here — it is
/// an HTTP presentation concern, resolved at the endpoint from the file name's extension, so the
/// Application layer stays free of web-specific MIME logic.
///
/// NOTE — this is NOT a JSON-serializable response like the other DTOs here. It carries an OPEN
/// <see cref="Stream"/>, so it is never serialized as a response body; the endpoint hands the stream
/// to Results.File(...), which streams the bytes to the client.
///
/// OWNERSHIP: the service OPENS the stream and transfers ownership to the CALLER (the endpoint).
/// The caller is responsible for disposing it — in practice, Results.File(...) disposes it after the
/// response is sent. The service must NOT wrap the stream in a `using` (that would close it before it
/// is sent, breaking the download).
/// </summary>
/// <param name="Content">The file's content as a readable stream (owned by the caller after return).</param>
/// <param name="FileName">Original file name, used for the Content-Disposition header (e.g., "manual.pdf").</param>
public record DocumentFileResult(
    Stream Content,
    string FileName);
