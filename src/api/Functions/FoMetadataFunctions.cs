using DualWriteMapper.Api.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;
using System.Text.Json;

namespace DualWriteMapper.Api.Functions;

/// <summary>
/// Exposes F&O entity and field metadata.
///
/// GET /api/fo/entities
/// GET /api/fo/entities/{name}/fields
/// </summary>
public class FoMetadataFunctions(IFoMetadataService foService, ILogger<FoMetadataFunctions> logger)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [Function("FoGetEntities")]
    public async Task<HttpResponseData> GetEntities(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "fo/entities")] HttpRequestData req,
        CancellationToken ct)
    {
        logger.LogInformation("GET /api/fo/entities");

        try
        {
            var entities = await foService.GetEntitiesAsync(ct);

            // Optional server-side search filter: ?search=customer
            var search = req.Query["search"];
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLowerInvariant();
                entities = entities
                    .Where(e => e.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                             || (e.Label?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                    .ToList();
            }

            return await OkJsonAsync(req, entities);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching F&O entities");
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    [Function("FoGetEntityFields")]
    public async Task<HttpResponseData> GetEntityFields(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "fo/entities/{name}/fields")] HttpRequestData req,
        string name,
        CancellationToken ct)
    {
        logger.LogInformation("GET /api/fo/entities/{Name}/fields", name);

        try
        {
            var fields = await foService.GetFieldsAsync(name, ct);
            return await OkJsonAsync(req, fields);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return await ErrorAsync(req, HttpStatusCode.NotFound, $"Entity '{name}' not found in F&O");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching F&O fields for {Entity}", name);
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
}
