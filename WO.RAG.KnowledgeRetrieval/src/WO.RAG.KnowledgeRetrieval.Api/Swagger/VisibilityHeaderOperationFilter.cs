using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using WO.RAG.KnowledgeRetrieval.Api.Http;

namespace WO.RAG.KnowledgeRetrieval.Api.Swagger;

/// <summary>
/// Documents the optional "X-Visibility-Labels" request header in Swagger, on the operations that apply the
/// visibility filter (list, detail, download and search). The header is read by <see cref="VisibilityHeader"/>
/// and passed to the application as a parameter, so Swagger cannot discover it from the endpoint signatures.
/// </summary>
public sealed class VisibilityHeaderOperationFilter : IOperationFilter
{
    // The operations (by the name given with WithName) that honor the header.
    private static readonly HashSet<string> FilteredOperations = new(StringComparer.Ordinal)
    {
        "ListDocuments",
        "GetDocumentById",
        "DownloadDocumentFile",
        "SearchDocuments",
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.OperationId is null || !FilteredOperations.Contains(operation.OperationId))
            return;

        operation.Parameters ??= new List<IOpenApiParameter>();
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = VisibilityHeader.Name,
            In = ParameterLocation.Header,
            Required = false,
            Description =
                "Comma-separated visibility labels the caller may see, e.g. \"staff,general\". " +
                "Header absent = no filtering (everything). Header present but empty = only documents " +
                "without labels. Otherwise: documents without labels plus documents sharing at least one " +
                "of these labels. A convenience filter, not a security barrier.",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        });
    }
}
