using Microsoft.EntityFrameworkCore;                                   // for Database.Migrate()
using Microsoft.OpenApi;
using WO.RAG.KnowledgeRetrieval.Api.Endpoints;
using WO.RAG.KnowledgeRetrieval.Api.Http;
using WO.RAG.KnowledgeRetrieval.Api.Indexing;
using WO.RAG.KnowledgeRetrieval.Api.Options;
using WO.RAG.KnowledgeRetrieval.Api.Swagger;
using WO.RAG.KnowledgeRetrieval.Application.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Core.Interfaces.Infrastructure;
using WO.RAG.KnowledgeRetrieval.Infrastructure.DocumentExtraction.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Disabled.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Embeddings.Onnx.Bert.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence;            // for AppDbContext
using WO.RAG.KnowledgeRetrieval.Infrastructure.Persistence.DependencyInjection;
using WO.RAG.KnowledgeRetrieval.Infrastructure.Storage.FileSystem.DependencyInjection;



var builder = WebApplication.CreateBuilder(args);

// The web server rejects request bodies above ~28.6 MB by default (413), BEFORE our upload endpoint can answer with
// its own 400 for files above Upload:MaxFileSizeBytes. Raise the server limit to the configured file limit plus room
// for the multipart envelope (2 MB), so the configured limit is the one that really applies. Two servers, two settings:
//  - Kestrel (Visual Studio, dotnet run, IIS out-of-process): ConfigureKestrel below.
//  - IIS in-process (the default under IIS): IISServerOptions below. Outside IIS this setting is simply not read.
// UNDER IIS there is a THIRD limit that code cannot change: requestFiltering/maxAllowedContentLength in web.config
// (also ~28.6 MB by default). It must be raised in web.config at deployment, by hand, to the same value.
long maxUploadBytes = builder.Configuration
    .GetSection(UploadOptions.SectionName)
    .Get<UploadOptions>()?.MaxFileSizeBytes ?? 0;

if (maxUploadBytes > 0)
{
    long maxRequestBytes = maxUploadBytes + 2L * 1024 * 1024;
    builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = maxRequestBytes);
    builder.Services.Configure<IISServerOptions>(iis => iis.MaxRequestBodySize = maxRequestBytes);
}

// Wire up every layer. Each project owns its own registration via an AddXxx extension method,
// so this composition root just composes them (Clean Architecture: the API knows all layers).
builder.Services
    .AddApplicationServices()
    .AddPersistence(builder.Configuration)
    .AddFileStorage(builder.Configuration)
    .AddDocumentExtraction();

// Embeddings: exactly ONE implementation is registered, chosen by the Indexing:Enabled switch.
//  - enabled  -> the real ONNX generator (loads the model at startup, validates the Embedding paths);
//  - disabled -> a stand-in that loads nothing, so the service can run without the model.
// A missing value (null) is treated as disabled here only so the code below can run; the options
// validation further down rejects it and stops the app at startup, so it never goes unnoticed.
bool indexingEnabled = builder.Configuration
    .GetSection(IndexingOptions.SectionName)
    .Get<IndexingOptions>()?.Enabled == true;

if (indexingEnabled)
    builder.Services.AddOnnxBertEmbeddings(builder.Configuration);
else
    builder.Services.AddDisabledEmbeddings();

// Indexing switch: bind and validate. A missing value is rejected at startup, so a forgotten
// setting cannot silently disable the feature.
builder.Services.AddOptions<IndexingOptions>()
    .Bind(builder.Configuration.GetSection(IndexingOptions.SectionName))
    .Validate(o => o.Enabled.HasValue, "Indexing:Enabled must be set explicitly (true or false).")
    .ValidateOnStart();

// Lets the application layer ask "is indexing enabled?" without reading configuration itself.
builder.Services.AddSingleton<IIndexingSettings, ConfiguredIndexingSettings>();

// API-key auth: bind options (fail fast if the key is missing) and register the per-endpoint filter.
builder.Services.AddOptions<ApiKeyOptions>()
    .Bind(builder.Configuration.GetSection(ApiKeyOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Key), "ApiKey:Key is required.")
    .ValidateOnStart();

builder.Services.AddScoped<ApiKeyEndpointFilter>();

// Upload limits: bind the "Upload" section (the upload endpoint reads MaxFileSizeBytes to reject
// oversized files with 400). Validate the limit is positive, failing fast at startup if misconfigured.
builder.Services.AddOptions<UploadOptions>()
    .Bind(builder.Configuration.GetSection(UploadOptions.SectionName))
    .Validate(o => o.MaxFileSizeBytes > 0, "Upload:MaxFileSizeBytes must be greater than 0.")
    .ValidateOnStart();

// Global exception handling: unhandled exceptions become a clean ProblemDetails 500 (logged once).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// AddProblemDetails() registers the framework's ProblemDetails service, which standardizes error
// bodies to the RFC 7807 "Problem Details" shape (type/title/status/detail). Its most useful effect:
// it AUTOMATICALLY enriches every problem response with the request's `traceId` (read from the
// current Activity / W3C trace context that ASP.NET creates per request) and the instance path.
// That is why our 401/404/500 bodies carry a `traceId` without us writing any code for it — the
// client can quote that id and we can find the exact request in the logs. It also lets
// Results.Problem(...) and UseExceptionHandler produce consistent, machine-readable error payloads.
builder.Services.AddProblemDetails();

// CORS: let the React app's configured origin call browser-facing endpoints (e.g., upload).
// Server-to-server callers (the MCP tool) are not affected by CORS.
const string CorsPolicy = "FrontendCors";
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
        {
        // "*" in Cors:AllowedOrigins means ANY origin (the default in appsettings.json: CORS must not get in the way).
        // To restrict it later, list the exact origins instead, e.g. ["http://10.201.1.37"]; no code change needed.
        if (allowedOrigins.Contains("*"))
            policy.AllowAnyOrigin();
        else
            policy.WithOrigins(allowedOrigins);

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

// Swagger/OpenAPI: Swashbuckle generates the OpenAPI document AND serves the Swagger UI.
builder.Services.AddEndpointsApiExplorer();

// Swagger/OpenAPI: Swashbuckle generates the OpenAPI document AND serves the Swagger UI.
builder.Services.AddSwaggerGen(options =>
{

    // Document metadata shown at the top of the Swagger UI.
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Knowledge Retrieval Service",
        Version = "v1",
        Description =
            "Document repository service: stores documents of any non-executable format and serves " +
            "them for download. Optionally, PDF, TXT, MD and HTML documents can be indexed locally " +
            "with an ONNX embedding model to enable semantic search over their content. Indexing can " +
            "be disabled for a whole deployment; GET /api/capabilities reports whether it is enabled. " +
            "No LLM/generation: this service stores documents and retrieves relevant passages; it " +
            "never writes answers.",
    });

    // Feed the compiler-generated XML doc file into Swagger, so the /// comments on DTOs and
    // endpoints appear as descriptions in the UI. The file name matches the assembly name.
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);

    // Also include the Core assembly's XML, so the request/response DTOs (SearchRequest,
    // DocumentSummary, etc.) that live in Core show their /// descriptions in the schemas.
    var coreXmlPath = Path.Combine(AppContext.BaseDirectory, "WO.RAG.KnowledgeRetrieval.Core.xml");
    options.IncludeXmlComments(coreXmlPath);

    // Document the optional X-Visibility-Labels header on the operations that apply the visibility filter.
    options.OperationFilter<VisibilityHeaderOperationFilter>();

    // Declare the API-key scheme so Swagger shows an "Authorize" button where you paste the key.
    // Sent as the "X-Api-Key" request header (matches ApiKeyOptions.HeaderName / the filter).
    const string schemeName = "ApiKey";
    options.AddSecurityDefinition(schemeName, new OpenApiSecurityScheme
    {
        Name = "X-Api-Key",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "API key for server-to-server endpoints. Paste the key configured in ApiKey:Key.",
    });

    // Apply the scheme globally. Swashbuckle 10 (Microsoft.OpenApi v2) takes a factory that receives
    // the OpenApiDocument and returns the requirement, so we wrap it in a lambda.
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference(schemeName, document),
            new List<string>()
        }
    });
});

var app = builder.Build();

// Force the embedding model to load at STARTUP (not on the first request): resolving the singleton
// now runs its constructor (loads the ONNX model + tokenizer, warms up, validates dimensions).
// This makes boot fail fast if the model is misconfigured, and keeps the first real request fast.
//
// Why a scope? At startup there is no HTTP request yet, so there is no automatic per-request scope.
// `app.Services` is the ROOT provider; resolving from it directly is discouraged (a scoped dependency
// resolved from the root would be captured for the app's whole life — a "captive dependency", which
// the container can even reject). So we open a MANUAL scope: a short-lived "fake request" in which it
// is safe to resolve anything (scoped or singleton). `using` disposes the scope at the end.
using (var scope = app.Services.CreateScope())
{

    // Apply any pending EF Core migrations at startup (creates the SQLite .db on first run and
    // keeps the schema up to date on later runs). This is our deployment strategy: the app
    // self-migrates — no `dotnet ef` on the server. Migrate() respects the migrations history
    // (unlike EnsureCreated), so it evolves the schema correctly over time.
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // Resolving the service is enough: the ACT of resolving builds the singleton, whose constructor
    // loads the model + warms up. We don't need the returned instance (it's a singleton and stays
    // alive for the app), so we don't store it — we only want the construction side effect.
    // GetRequiredService throws if it isn't registered (vs GetService, which would return null).
    var embeddingGenerator = scope.ServiceProvider.GetRequiredService<IEmbeddingGenerator>();

    // Safety net against a silent failure: documents indexed with a DIFFERENT embedding model than the
    // current one are left out of search (their vectors are not comparable). Say so loudly at startup,
    // so a model change without re-indexing is noticed. Only meaningful when indexing is enabled.
    if (indexingEnabled)
    {
        var documentRepository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
        int staleCount = await documentRepository.CountIndexedWithOtherModelAsync(embeddingGenerator.ModelId);
        if (staleCount > 0)
        {
            app.Logger.LogWarning(
                "{StaleCount} document(s) were indexed with an embedding model other than the current " +
                "'{CurrentModel}' and are EXCLUDED from search until re-indexed (un-index, then index).",
                staleCount, embeddingGenerator.ModelId);
        }
    }
}

// Pipeline order matters: the exception handler must be first so it catches everything after it.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();      // serves the OpenAPI JSON at /swagger/v1/swagger.json
    app.UseSwaggerUI();    // serves the classic Swagger UI at /swagger (open: no RequireApiKey on it)
}

app.UseHttpsRedirection();
app.UseCors(CorsPolicy);

// Endpoints. Each group maps itself via an extension method (mirrors the AddXxx DI pattern).
app
    .MapHealthEndpoints()
    .MapCapabilitiesEndpoints()
    .MapDocumentEndpoints();

app.Run();
