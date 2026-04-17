using DualWriteMapper.Api.Models;
using DualWriteMapper.Api.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;
using System.Text.Json;

namespace DualWriteMapper.Api.Functions;

/// <summary>
/// CRUD operations for MappingDocument.
///
/// GET    /api/mappings                        — list (optional ?sourceEnvironmentId= &amp;sourceEntityName=)
/// POST   /api/mappings                        — create
/// GET    /api/mappings/{id}?env={envId}       — get by id + partition key
/// PUT    /api/mappings/{id}                   — full replace
/// DELETE /api/mappings/{id}?env={envId}       — delete
/// </summary>
public class MappingFunctions(IMappingRepository repo, ILogger<MappingFunctions> logger)
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    // ── LIST ──────────────────────────────────────────────────────────────────

    [Function("MappingList")]
    public async Task<HttpResponseData> List(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "mappings")] HttpRequestData req,
        CancellationToken ct)
    {
        var envId = req.Query["sourceEnvironmentId"];
        var entityName = req.Query["sourceEntityName"];

        logger.LogInformation("GET /api/mappings envId={EnvId} entity={Entity}", envId, entityName);

        try
        {
            var mappings = await repo.ListAsync(envId, entityName, ct);
            return await OkJsonAsync(req, mappings);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error listing mappings");
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    // ── CREATE ────────────────────────────────────────────────────────────────

    [Function("MappingCreate")]
    public async Task<HttpResponseData> Create(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "mappings")] HttpRequestData req,
        CancellationToken ct)
    {
        logger.LogInformation("POST /api/mappings");

        MappingDocument? mapping;
        try
        {
            mapping = await JsonSerializer.DeserializeAsync<MappingDocument>(req.Body, JsonOpts, ct);
        }
        catch (JsonException ex)
        {
            return await ErrorAsync(req, HttpStatusCode.BadRequest, $"Invalid JSON: {ex.Message}");
        }

        if (mapping is null)
            return await ErrorAsync(req, HttpStatusCode.BadRequest, "Request body is required");

        if (string.IsNullOrWhiteSpace(mapping.Source.EnvironmentId))
            return await ErrorAsync(req, HttpStatusCode.BadRequest, "source.environmentId is required");

        if (string.IsNullOrWhiteSpace(mapping.Source.EntityName))
            return await ErrorAsync(req, HttpStatusCode.BadRequest, "source.entityName is required");

        // Ensure clean id on create
        mapping.Id = $"map_{Guid.NewGuid():N}";
        mapping.Metadata.CreatedBy = GetCallerIdentity(req);

        try
        {
            var created = await repo.CreateAsync(mapping, ct);
            var response = req.CreateResponse(HttpStatusCode.Created);
            await response.WriteAsJsonAsync(created, JsonOpts);
            return response;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating mapping");
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    // ── GET BY ID ─────────────────────────────────────────────────────────────

    [Function("MappingGet")]
    public async Task<HttpResponseData> Get(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "mappings/{id}")] HttpRequestData req,
        string id,
        CancellationToken ct)
    {
        // Partition key must be supplied as query param (Cosmos requires it for point reads)
        var envId = req.Query["env"];
        if (string.IsNullOrWhiteSpace(envId))
            return await ErrorAsync(req, HttpStatusCode.BadRequest, "Query param 'env' (sourceEnvironmentId) is required");

        logger.LogInformation("GET /api/mappings/{Id}", id);

        try
        {
            var mapping = await repo.GetAsync(id, envId, ct);
            if (mapping is null)
                return await ErrorAsync(req, HttpStatusCode.NotFound, $"Mapping '{id}' not found");

            return await OkJsonAsync(req, mapping);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching mapping {Id}", id);
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    // ── UPDATE ────────────────────────────────────────────────────────────────

    [Function("MappingUpdate")]
    public async Task<HttpResponseData> Update(
        [HttpTrigger(AuthorizationLevel.Function, "put", Route = "mappings/{id}")] HttpRequestData req,
        string id,
        CancellationToken ct)
    {
        logger.LogInformation("PUT /api/mappings/{Id}", id);

        MappingDocument? mapping;
        try
        {
            mapping = await JsonSerializer.DeserializeAsync<MappingDocument>(req.Body, JsonOpts, ct);
        }
        catch (JsonException ex)
        {
            return await ErrorAsync(req, HttpStatusCode.BadRequest, $"Invalid JSON: {ex.Message}");
        }

        if (mapping is null)
            return await ErrorAsync(req, HttpStatusCode.BadRequest, "Request body is required");

        // Enforce id consistency
        mapping.Id = id;

        try
        {
            var updated = await repo.UpdateAsync(mapping, GetCallerIdentity(req) ?? "unknown", ct);
            return await OkJsonAsync(req, updated);
        }
        catch (Microsoft.Azure.Cosmos.CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return await ErrorAsync(req, HttpStatusCode.NotFound, $"Mapping '{id}' not found");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating mapping {Id}", id);
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    // ── DELETE ────────────────────────────────────────────────────────────────

    [Function("MappingDelete")]
    public async Task<HttpResponseData> Delete(
        [HttpTrigger(AuthorizationLevel.Function, "delete", Route = "mappings/{id}")] HttpRequestData req,
        string id,
        CancellationToken ct)
    {
        var envId = req.Query["env"];
        if (string.IsNullOrWhiteSpace(envId))
            return await ErrorAsync(req, HttpStatusCode.BadRequest, "Query param 'env' (sourceEnvironmentId) is required");

        logger.LogInformation("DELETE /api/mappings/{Id}", id);

        try
        {
            await repo.DeleteAsync(id, envId, ct);
            return req.CreateResponse(HttpStatusCode.NoContent);
        }
        catch (Microsoft.Azure.Cosmos.CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return await ErrorAsync(req, HttpStatusCode.NotFound, $"Mapping '{id}' not found");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting mapping {Id}", id);
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    // -------------------------------------------------------------------------

    private static async Task<HttpResponseData> OkJsonAsync(HttpRequestData req, object payload)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(payload, JsonOpts);
        return response;
    }

    private static async Task<HttpResponseData> ErrorAsync(HttpRequestData req, HttpStatusCode status, string message)
    {
        var response = req.CreateResponse(status);
        await response.WriteAsJsonAsync(new { error = message }, JsonOpts);
        return response;
    }

    /// <summary>Extracts caller identity from SWA EasyAuth header (populated in Azure).</summary>
    private static string? GetCallerIdentity(HttpRequestData req)
    {
        if (req.Headers.TryGetValues("x-ms-client-principal-name", out var names))
            return names.FirstOrDefault();
        return null;
    }
}
