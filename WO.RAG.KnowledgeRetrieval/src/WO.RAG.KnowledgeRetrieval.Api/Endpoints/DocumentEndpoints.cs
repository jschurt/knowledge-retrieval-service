using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using WO.RAG.KnowledgeRetrieval.Api.Http;
using WO.RAG.KnowledgeRetrieval.Api.Options;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Requests;
using WO.RAG.KnowledgeRetrieval.Core.DTOs.Responses;
using WO.RAG.KnowledgeRetrieval.Core.Enums;
using WO.RAG.KnowledgeRetrieval.Core.Helpers;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Services;
using WO.RAG.KnowledgeRetrieval.Core.Results;

namespace WO.RAG.KnowledgeRetrieval.Api.Endpoints;

/// <summary>
/// Endpoints for the /api/documents resource (list, detail, download, delete, upload, replace).
/// Each endpoint is thin: it injects a service, calls it, and maps the outcome to HTTP. No business
/// logic lives here.
/// </summary>
public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/documents — list all documents as lightweight summaries. No Result wrapper
        // (listing cannot fail by business rule; an empty list is valid), so we return 200 directly.
        // Server-to-server endpoint, so it requires the API key.
        app.MapGet("/api/documents", async (HttpRequest httpRequest, IDocumentManagementService service, CancellationToken cancellationToken) =>
        {
            var documents = await service.ListAsync(VisibilityHeader.Read(httpRequest), cancellationToken);
            return Results.Ok(documents);
        })
        .WithName("ListDocuments")
        .WithTags("Documents")
        .WithSummary("List all documents (metadata only, no content).")
        .RequireApiKey();


        // GET /api/documents/{id} — one document's summary. The {id} route value is model-bound to
        // the Guid parameter (a non-Guid in the URL is auto-rejected with 400 before our code runs).
        // Returns Result<DocumentSummary>, so .ToHttpResult() maps success -> 200 and NotFound -> 404.
        app.MapGet("/api/documents/{id:guid}", async (Guid id, HttpRequest httpRequest, IDocumentManagementService service, CancellationToken cancellationToken) =>
        {
            var result = await service.GetByIdAsync(id, VisibilityHeader.Read(httpRequest), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetDocumentById")
        .WithTags("Documents")
        .WithSummary("Get a single document's metadata by id.")
        .RequireApiKey();

        // DELETE /api/documents/{id} — remove the document (DB record + chunks via cascade, and the
        // physical file). Returns a non-generic Result, so .ToHttpResult() picks the Result overload:
        // success -> 204 No Content, NotFound -> 404.
        app.MapDelete("/api/documents/{id:guid}", async (Guid id, IDocumentManagementService service, CancellationToken cancellationToken) =>
        {
            var result = await service.DeleteAsync(id, cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("DeleteDocument")
        .WithTags("Documents")
        .WithSummary("Delete a document and its file.")
        .RequireApiKey();

        // PATCH /api/documents/{id} — change metadata (description, type, visibility labels) as JSON, without
        // re-uploading the file. Only the fields present in the body change. (PUT is "replace the content
        // with a new file"; this is a different intent, so it has its own verb.) Returns the updated summary.
        app.MapPatch("/api/documents/{id:guid}", async (Guid id, DocumentUpdateRequest request, IDocumentManagementService service, CancellationToken cancellationToken) =>
        {
            var result = await service.UpdateAsync(id, request, cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("UpdateDocument")
        .WithTags("Documents")
        .WithSummary("Change a document's description, type and/or visibility labels (partial update, no file).")
        .RequireApiKey();

        // GET /api/documents/{id}/file — download the physical file. Unlike the others, success is a
        // BINARY stream, not JSON — so we do NOT use .ToHttpResult() on success (that would try to
        // serialize the stream). We handle the Result by hand: success -> Results.File(...), failure
        // -> ToHttpResult() (NotFound -> 404). The content type is an HTTP concern, resolved HERE from
        // the file name's extension (FileExtensionContentTypeProvider), defaulting to octet-stream.
        app.MapGet("/api/documents/{id:guid}/file", async (Guid id, bool? inline, HttpRequest httpRequest, HttpResponse httpResponse, IDocumentManagementService service, CancellationToken cancellationToken) =>
        {
            var result = await service.GetFileAsync(id, VisibilityHeader.Read(httpRequest), cancellationToken);

            if (result.IsFailure)
                return result.ToHttpResult();

            DocumentFileResult file = result.Value;

            // Resolve the MIME type from the file name's extension; fall back to a generic binary
            // type if unknown. Results.File streams the content and disposes the stream when done
            // (which is why the service does not wrap it in a `using`).
            var provider = new FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(file.FileName, out string? contentType))
                contentType = "application/octet-stream";

            // Never let the browser guess a different type from the content (e.g., treat an uploaded file
            // as HTML/script): files are served with the type derived from the extension, and nothing else.
            httpResponse.Headers["X-Content-Type-Options"] = "nosniff";

            // inline=true asks the browser to DISPLAY the file instead of downloading it (the React app uses it
            // to open a manual on the cited page: ".../file?inline=true#page=12"; the "#page" part never reaches
            // the server). Only PDF may be shown inline: any other type (especially HTML) stays a download,
            // because showing uploaded HTML from our own origin could run its scripts against it.
            if (inline == true && contentType == "application/pdf")
            {
                httpResponse.Headers.ContentDisposition = "inline";
                return Results.File(file.Content, contentType);
            }

            return Results.File(file.Content, contentType, file.FileName);
        })
        .WithName("DownloadDocumentFile")
        .WithTags("Documents")
        .WithSummary("Download the original file of a document (add ?inline=true to display a PDF in the browser instead).")
        .RequireApiKey();

        // POST /api/documents/search — semantic search. The request body is bound to SearchRequest.
        // The service validates internally and returns a Result, so .ToHttpResult() maps invalid input
        // -> 400 and success -> 200 (with the ranked results; the list may be empty). POST (not GET)
        // because the query + filters travel as a structured JSON body. Server-to-server: requires the key.
        app.MapPost("/api/documents/search", async (SearchRequest request, HttpRequest httpRequest, IDocumentSearchService service, CancellationToken cancellationToken) =>
        {
            var result = await service.SearchAsync(request, VisibilityHeader.Read(httpRequest), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("SearchDocuments")
        .WithTags("Documents")
        .WithSummary("Semantic search over ingested documents.")
        .RequireApiKey();

        app.MapPost("/api/documents/upload", async (
                IFormFile file,
                [FromForm] DocumentType type,
                [FromForm] string? description,
                [FromForm] bool? indexDocumentForSearch,
                [FromForm] string? visibilityLabels,
                IOptions<UploadOptions> uploadOptions,
                IDocumentIngestionService service,
                CancellationToken cancellationToken) =>
            {
                // Reject oversized files early (before opening the stream or hitting the service).
                long maxBytes = uploadOptions.Value.MaxFileSizeBytes;
                if (file.Length > maxBytes)
                {
                    return Results.Problem(
                        title: "File too large.",
                        detail: $"The file is {file.Length} bytes; the maximum allowed is {maxBytes} bytes.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                // Translate the raw HTTP transport into the domain contract:
                //  - the content stream comes from the uploaded file,
                //  - the metadata (original file name + fields) becomes a DocumentUploadRequest.
                var request = new DocumentUploadRequest(file.FileName, type, description, indexDocumentForSearch ?? false, ParseLabels(visibilityLabels));

                await using Stream content = file.OpenReadStream();

                Result<IngestionResult> result = await service.IngestAsync(content, request, cancellationToken);

                // Success -> 200 with the IngestionResult (its Status says Created vs Duplicate);
                // failure -> ProblemDetails (validation -> 400, conflict -> 409, etc.).
                return result.ToHttpResult();
            })
            .WithName("UploadDocument")
            .WithTags("Documents")
            .WithSummary("Upload and ingest a new document.")
            .DisableAntiforgery()
            .RequireApiKey();

        // PUT /api/documents/{id} — replace an existing document's content with a new file (same id).
        // Twin of upload, but routes the {id} and calls ReplaceAsync (which preserves the id, drops the
        // old chunks, and reprocesses). ReplaceAsync returns NotFound internally if the id doesn't exist,
        // so .ToHttpResult() maps it to 404. Same size check and form binding as upload.
        app.MapPut("/api/documents/{id:guid}", async (
                Guid id,
                IFormFile file,
                [FromForm] DocumentType type,
                [FromForm] string? description,
                [FromForm] bool? indexDocumentForSearch,
                [FromForm] string? visibilityLabels,
                IOptions<UploadOptions> uploadOptions,
                IDocumentIngestionService service,
                CancellationToken cancellationToken) =>
            {
                long maxBytes = uploadOptions.Value.MaxFileSizeBytes;
                if (file.Length > maxBytes)
                {
                    return Results.Problem(
                        title: "File too large.",
                        detail: $"The file is {file.Length} bytes; the maximum allowed is {maxBytes} bytes.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var request = new DocumentUploadRequest(file.FileName, type, description, indexDocumentForSearch ?? false, ParseLabels(visibilityLabels));

                await using Stream content = file.OpenReadStream();

                Result<IngestionResult> result = await service.ReplaceAsync(id, content, request, cancellationToken);

                // Success -> 200 (IngestionResult, Status = Updated); NotFound -> 404; conflict -> 409, etc.
                return result.ToHttpResult();
            })
            .WithName("ReplaceDocument")
            .WithTags("Documents")
            .WithSummary("Replace an existing document's content with a new file.")
            .DisableAntiforgery()
            .RequireApiKey();

        // POST /api/documents/{id}/index — index an existing document.
        app.MapPost("/api/documents/{id:guid}/index", async (
                Guid id,
                IDocumentIngestionService service,
                CancellationToken cancellationToken) =>
        {

            Result<IngestionResult> result = await service.IndexAsync(id, cancellationToken);

            // Success -> 200 (IngestionResult, Status = Updated); NotFound -> 404; etc.
            return result.ToHttpResult();
        })
            .WithName("IndexDocument")
            .WithTags("Documents")
            .WithSummary("Index an existing document's content.")
            .RequireApiKey();

        // DELETE /api/documents/{id}/index — unindex an existing document.
        app.MapDelete("/api/documents/{id:guid}/index", async (
                Guid id,
                IDocumentIngestionService service,
                CancellationToken cancellationToken) =>
        {

            Result result = await service.UnindexAsync(id, cancellationToken);

            // Success -> 200; NotFound -> 404; conflict -> 409, etc.
            return result.ToHttpResult();
        })
            .WithName("UnindexDocument")
            .WithTags("Documents")
            .WithSummary("Unindex an existing document's content.")
            .RequireApiKey();



        return app;
    }

    /// <summary>
    /// Turns the "visibilityLabels" form field (comma separated, e.g. "staff, finance") into the list the
    /// application expects. Three cases matter, and the field being a plain string keeps them distinct:
    /// field absent (null)  -> null: on replace the current labels are kept;
    /// field present, empty -> empty list: all labels are removed (the document becomes visible to everyone);
    /// otherwise            -> the normalized labels.
    /// (A repeated form field bound to string[] fails when the endpoint is built, hence the single field.)
    /// </summary>
    private static IReadOnlyList<string>? ParseLabels(string? commaSeparated)
        => commaSeparated is null
            ? null
            : LabelNormalizer.NormalizeAll(commaSeparated.Split(','));
}
