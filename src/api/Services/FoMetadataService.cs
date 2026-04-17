using DualWriteMapper.Api.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client;
using System.Text.Json;

namespace DualWriteMapper.Api.Services;

/// <summary>
/// Reads entity and field metadata from the D365 F&O OData metadata endpoint.
///
/// Auth:  Client Credentials → audience = {FO_BASE_URL}/
/// Cache: 30 minutes (metadata changes infrequently)
///
/// F&O Endpoints used:
///   GET /metadata/DataEntities?$select=Name,LabelId,PublicEntityName,DataManagementEnabled
///   GET /metadata/DataEntities('{name}')/Properties
/// </summary>
public class FoMetadataService : IFoMetadataService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfidentialClientApplication _msal;
    private readonly string _foBaseUrl;
    private readonly string[] _scopes;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);
    private const string EntitiesCacheKey = "fo:entities";

    public FoMetadataService(
        IHttpClientFactory httpFactory,
        IMemoryCache cache,
        IConfiguration config)
    {
        _httpFactory = httpFactory;
        _cache = cache;

        _foBaseUrl = config["FO_BASE_URL"]!.TrimEnd('/');
        var tenantId = config["TENANT_ID"]!;
        var clientId = config["FO_CLIENT_ID"]!;
        var clientSecret = config["FO_CLIENT_SECRET"]!;

        // F&O token audience is the base URL itself
        _scopes = [$"{_foBaseUrl}/.default"];

        _msal = ConfidentialClientApplicationBuilder
            .Create(clientId)
            .WithClientSecret(clientSecret)
            .WithAuthority($"https://login.microsoftonline.com/{tenantId}")
            .Build();
    }

    public async Task<IReadOnlyList<EntitySummary>> GetEntitiesAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(EntitiesCacheKey, out IReadOnlyList<EntitySummary>? cached))
            return cached!;

        var token = await AcquireTokenAsync(ct);
        var client = _httpFactory.CreateClient("FoClient");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var entities = new List<EntitySummary>();
        var nextLink = $"{_foBaseUrl}/metadata/DataEntities" +
                       "?$select=Name,LabelId,PublicEntityName,DataManagementEnabled" +
                       "&$top=1000";

        // Follow @odata.nextLink to handle pagination (F&O has 1000-record pages)
        while (!string.IsNullOrEmpty(nextLink))
        {
            var response = await client.GetAsync(nextLink, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            var page = JsonDocument.Parse(json);
            var root = page.RootElement;

            if (root.TryGetProperty("value", out var values))
            {
                foreach (var item in values.EnumerateArray())
                {
                    entities.Add(new EntitySummary(
                        Name: item.GetStringOrEmpty("Name"),
                        Label: item.GetStringOrNull("LabelId"),
                        PublicName: item.GetStringOrNull("PublicEntityName"),
                        IsCustom: false
                    ));
                }
            }

            nextLink = root.TryGetProperty("@odata.nextLink", out var next)
                ? next.GetString()
                : null;
        }

        var result = (IReadOnlyList<EntitySummary>)entities;
        _cache.Set(EntitiesCacheKey, result, CacheTtl);
        return result;
    }

    public async Task<IReadOnlyList<FieldMetadata>> GetFieldsAsync(string entityName, CancellationToken ct = default)
    {
        var cacheKey = $"fo:fields:{entityName}";
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<FieldMetadata>? cached))
            return cached!;

        var token = await AcquireTokenAsync(ct);
        var client = _httpFactory.CreateClient("FoClient");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Get entity properties (fields) via the Properties navigation
        var url = $"{_foBaseUrl}/metadata/DataEntities('{Uri.EscapeDataString(entityName)}')/Properties";
        var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var doc = JsonDocument.Parse(json);
        var fields = new List<FieldMetadata>();

        if (doc.RootElement.TryGetProperty("value", out var values))
        {
            foreach (var prop in values.EnumerateArray())
            {
                var dataType = prop.GetStringOrEmpty("DataType");
                var edmType = MapFoDataType(dataType);

                fields.Add(new FieldMetadata(
                    Name: prop.GetStringOrEmpty("Name"),
                    Label: prop.GetStringOrNull("Label"),
                    DataType: edmType,
                    MaxLength: prop.TryGetProperty("StringSize", out var ss) && ss.TryGetInt32(out var len) ? len : null,
                    IsMandatory: prop.TryGetProperty("Mandatory", out var m) && m.GetBoolean(),
                    IsPrimaryKey: prop.TryGetProperty("IsKey", out var k) && k.GetBoolean(),
                    IsPrimaryName: false,
                    IsReadOnly: prop.TryGetProperty("IsReadOnly", out var ro) && ro.GetBoolean(),
                    OptionSetName: prop.GetStringOrNull("EnumType")
                ));
            }
        }

        var result = (IReadOnlyList<FieldMetadata>)fields;
        _cache.Set(cacheKey, result, CacheTtl);
        return result;
    }

    // -------------------------------------------------------------------------

    private async Task<string> AcquireTokenAsync(CancellationToken ct)
    {
        var result = await _msal.AcquireTokenForClient(_scopes)
                                .ExecuteAsync(ct);
        return result.AccessToken;
    }

    /// <summary>Normalises F&O internal data type names to a display-friendly label.</summary>
    private static string MapFoDataType(string foType) => foType switch
    {
        "String" => "String",
        "Integer" => "Integer",
        "Int64" => "Integer64",
        "Real" => "Decimal",
        "Date" => "Date",
        "UtcDateTime" => "DateTime",
        "Enum" => "OptionSet",
        "Container" => "Binary",
        "Guid" => "UniqueIdentifier",
        _ => foType
    };
}

// ---------------------------------------------------------------------------
// JsonElement extension helpers
// ---------------------------------------------------------------------------
internal static class JsonElementExtensions
{
    public static string GetStringOrEmpty(this JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) ? v.GetString() ?? string.Empty : string.Empty;

    public static string? GetStringOrNull(this JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) ? v.GetString() : null;
}
