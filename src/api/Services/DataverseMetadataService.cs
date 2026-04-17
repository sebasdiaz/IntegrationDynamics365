using DualWriteMapper.Api.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client;
using System.Text.Json;

namespace DualWriteMapper.Api.Services;

/// <summary>
/// Reads table and attribute metadata from the Dataverse Web API.
///
/// Auth:  Client Credentials → audience = {DV_ORG_URL}/
/// Cache: 30 minutes
///
/// Dataverse Endpoints used:
///   GET /api/data/v9.2/EntityDefinitions
///     ?$select=LogicalName,DisplayName,PrimaryIdAttribute,PrimaryNameAttribute,IsCustomEntity,IsValidForAdvancedFind
///   GET /api/data/v9.2/EntityDefinitions(LogicalName='{name}')/Attributes
///     ?$select=LogicalName,DisplayName,AttributeType,RequiredLevel,MaxLength,IsPrimaryId,IsPrimaryName,IsValidForCreate,IsValidForUpdate
/// </summary>
public class DataverseMetadataService : IDataverseMetadataService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfidentialClientApplication _msal;
    private readonly string _dvOrgUrl;
    private readonly string[] _scopes;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);
    private const string EntitiesCacheKey = "dv:entities";

    public DataverseMetadataService(
        IHttpClientFactory httpFactory,
        IMemoryCache cache,
        IConfiguration config)
    {
        _httpFactory = httpFactory;
        _cache = cache;

        _dvOrgUrl = config["DV_ORG_URL"]!.TrimEnd('/');
        var tenantId = config["TENANT_ID"]!;
        var clientId = config["DV_CLIENT_ID"]!;
        var clientSecret = config["DV_CLIENT_SECRET"]!;

        // Dataverse token audience is the org URL (no trailing slash, no /api/data path)
        _scopes = [$"{_dvOrgUrl}/.default"];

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
        var client = _httpFactory.CreateClient("DvClient");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var entities = new List<EntitySummary>();
        // Filter to entities that are valid for Advanced Find to reduce noise (~1,000 vs ~3,000)
        var url = "EntityDefinitions" +
                  "?$select=LogicalName,DisplayName,IsCustomEntity,IsValidForAdvancedFind" +
                  "&$filter=IsValidForAdvancedFind eq true";

        while (!string.IsNullOrEmpty(url))
        {
            var response = await client.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            var page = JsonDocument.Parse(json);
            var root = page.RootElement;

            if (root.TryGetProperty("value", out var values))
            {
                foreach (var item in values.EnumerateArray())
                {
                    var displayName = ExtractLocalizedLabel(item, "DisplayName");

                    entities.Add(new EntitySummary(
                        Name: item.GetStringOrEmpty("LogicalName"),
                        Label: displayName,
                        PublicName: item.GetStringOrNull("LogicalName"),
                        IsCustom: item.TryGetProperty("IsCustomEntity", out var ic) && ic.GetBoolean()
                    ));
                }
            }

            // Dataverse uses @odata.nextLink for pagination
            url = root.TryGetProperty("@odata.nextLink", out var next)
                ? next.GetString() ?? string.Empty
                : string.Empty;
        }

        var result = (IReadOnlyList<EntitySummary>)entities;
        _cache.Set(EntitiesCacheKey, result, CacheTtl);
        return result;
    }

    public async Task<IReadOnlyList<FieldMetadata>> GetFieldsAsync(string logicalName, CancellationToken ct = default)
    {
        var cacheKey = $"dv:fields:{logicalName}";
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<FieldMetadata>? cached))
            return cached!;

        var token = await AcquireTokenAsync(ct);
        var client = _httpFactory.CreateClient("DvClient");
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var url = $"EntityDefinitions(LogicalName='{Uri.EscapeDataString(logicalName)}')/Attributes" +
                  "?$select=LogicalName,DisplayName,AttributeType,RequiredLevel,MaxLength," +
                  "IsPrimaryId,IsPrimaryName,IsValidForCreate,IsValidForUpdate,AttributeOf";

        var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var doc = JsonDocument.Parse(json);
        var fields = new List<FieldMetadata>();

        if (doc.RootElement.TryGetProperty("value", out var values))
        {
            foreach (var attr in values.EnumerateArray())
            {
                // Skip virtual attributes (child of another attribute)
                var attributeOf = attr.GetStringOrNull("AttributeOf");
                if (!string.IsNullOrEmpty(attributeOf))
                    continue;

                var attrType = attr.GetStringOrEmpty("AttributeType");
                var displayName = ExtractLocalizedLabel(attr, "DisplayName");
                var requiredLevel = ExtractRequiredLevel(attr);

                fields.Add(new FieldMetadata(
                    Name: attr.GetStringOrEmpty("LogicalName"),
                    Label: displayName,
                    DataType: MapDvAttributeType(attrType),
                    MaxLength: attr.TryGetProperty("MaxLength", out var ml) && ml.TryGetInt32(out var maxLen) ? maxLen : null,
                    IsMandatory: requiredLevel == "ApplicationRequired" || requiredLevel == "SystemRequired",
                    IsPrimaryKey: attr.TryGetProperty("IsPrimaryId", out var pk) && pk.GetBoolean(),
                    IsPrimaryName: attr.TryGetProperty("IsPrimaryName", out var pn) && pn.GetBoolean(),
                    IsReadOnly: !(
                        (attr.TryGetProperty("IsValidForCreate", out var vc) && vc.GetBoolean()) ||
                        (attr.TryGetProperty("IsValidForUpdate", out var vu) && vu.GetBoolean())
                    ),
                    OptionSetName: attrType is "Picklist" or "State" or "Status" or "MultiSelectPicklist"
                        ? attr.GetStringOrNull("OptionSet") ?? attrType
                        : null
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
        var result = await _msal.AcquireTokenForClient(_scopes).ExecuteAsync(ct);
        return result.AccessToken;
    }

    /// <summary>Extracts the UserLocalizedLabel from a Dataverse localized label property.</summary>
    private static string? ExtractLocalizedLabel(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var labelProp))
            return null;

        if (labelProp.TryGetProperty("UserLocalizedLabel", out var userLabel) &&
            userLabel.ValueKind != JsonValueKind.Null &&
            userLabel.TryGetProperty("Label", out var labelValue))
        {
            return labelValue.GetString();
        }

        return null;
    }

    private static string? ExtractRequiredLevel(JsonElement element)
    {
        if (!element.TryGetProperty("RequiredLevel", out var rl))
            return null;
        if (rl.TryGetProperty("Value", out var val))
            return val.GetString();
        return rl.GetString();
    }

    /// <summary>Maps Dataverse AttributeType to a display-friendly label.</summary>
    private static string MapDvAttributeType(string dvType) => dvType switch
    {
        "String" => "String",
        "Memo" => "Text (Multi-line)",
        "Integer" => "Integer",
        "BigInt" => "Integer64",
        "Decimal" => "Decimal",
        "Double" => "Float",
        "Money" => "Currency",
        "Boolean" => "Boolean",
        "DateTime" => "DateTime",
        "Lookup" => "Lookup",
        "Customer" => "Customer",
        "Owner" => "Owner",
        "Picklist" => "OptionSet",
        "MultiSelectPicklist" => "MultiSelect OptionSet",
        "State" => "State",
        "Status" => "Status",
        "Uniqueidentifier" => "UniqueIdentifier",
        "Image" => "Image",
        "File" => "File",
        "Virtual" => "Virtual",
        _ => dvType
    };
}
