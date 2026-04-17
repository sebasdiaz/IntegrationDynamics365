using DualWriteMapper.Api.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;
using System.Text.Json;

namespace DualWriteMapper.Api.Functions;

/// <summary>
/// Exposes Dataverse entity and attribute metadata.
///
/// GET /api/dv/entities
/// GET /api/dv/entities/{logicalName}/fields
/// </summary>
public class DataverseMetadataFunctions(IDataverseMetadataService dvService, ILogger<DataverseMetadataFunctions> logger)
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    [Function("DvGetEntities")]
    public async Task<HttpResponseData> GetEntities(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "dv/entities")] HttpRequestData req,
        CancellationToken ct)
    {
        logger.LogInformation("GET /api/dv/entities");

        try
        {
            var entities = await dvService.GetEntitiesAsync(ct);

            var search = req.Query["search"];
            if (!string.IsNullOrWhiteSpace(search))
            {
                entities = entities
                    .Where(e => e.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || (e.Label?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
                    .ToList();
            }

            return await OkJsonAsync(req, entities);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching Dataverse entities");
            return await ErrorAsync(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    [Function("DvGetEntityFields")]
    public async Task<HttpResponseData> GetEntityFields(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "dv/entities/{logicalName}/fields")] HttpRequestData req,
        string logicalName,
        CancellationToken ct)
    {
        logger.LogInformation("GET /api/dv/entities/{LogicalName}/fields", logicalName);

        try
        {
            var fields = await dvService.GetFieldsAsync(logicalName, ct);
            return await OkJsonAsync(req, fields);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return await ErrorAsync(req, HttpStatusCode.NotFound, $"Entity '{logicalName}' not found in Dataverse");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching Dataverse fields for {Entity}", logicalName);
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
