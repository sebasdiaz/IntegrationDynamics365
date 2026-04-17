using DualWriteMapper.Api.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace DualWriteMapper.Api.Services;

/// <summary>
/// Persists MappingDocument objects in Cosmos DB NoSQL.
/// Container: Mappings
/// Partition key: /source/environmentId
/// </summary>
public class CosmosDbMappingRepository : IMappingRepository
{
    private readonly Container _container;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public CosmosDbMappingRepository(CosmosClient cosmosClient, IConfiguration config)
    {
        var dbName = config["COSMOS_DATABASE"] ?? "DualWriteMapper";
        var containerName = config["COSMOS_CONTAINER_MAPPINGS"] ?? "Mappings";
        _container = cosmosClient.GetContainer(dbName, containerName);
    }

    public async Task<MappingDocument> CreateAsync(MappingDocument mapping, CancellationToken ct = default)
    {
        mapping.Metadata.CreatedAt = DateTimeOffset.UtcNow;
        mapping.Metadata.ModifiedAt = DateTimeOffset.UtcNow;
        mapping.Metadata.Version = 1;
        mapping.Metadata.ChangeLog.Add(new ChangeLogEntry
        {
            Version = 1,
            ChangedBy = mapping.Metadata.CreatedBy,
            ChangedAt = mapping.Metadata.CreatedAt,
            Summary = "Initial mapping created"
        });

        var response = await _container.CreateItemAsync(
            mapping,
            new PartitionKey(mapping.Source.EnvironmentId),
            cancellationToken: ct);

        return response.Resource;
    }

    public async Task<MappingDocument?> GetAsync(string id, string environmentId, CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<MappingDocument>(
                id,
                new PartitionKey(environmentId),
                cancellationToken: ct);

            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<MappingDocument>> ListAsync(
        string? sourceEnvironmentId = null,
        string? sourceEntityName = null,
        CancellationToken ct = default)
    {
        var query = _container.GetItemLinqQueryable<MappingDocument>(
            requestOptions: sourceEnvironmentId is not null
                ? new QueryRequestOptions { PartitionKey = new PartitionKey(sourceEnvironmentId) }
                : null);

        IQueryable<MappingDocument> filtered = query;

        if (!string.IsNullOrEmpty(sourceEntityName))
            filtered = filtered.Where(m => m.Source.EntityName == sourceEntityName);

        var iterator = filtered.OrderByDescending(m => m.Metadata.ModifiedAt).ToFeedIterator();
        var results = new List<MappingDocument>();

        while (iterator.HasMoreResults)
        {
            var page = await iterator.ReadNextAsync(ct);
            results.AddRange(page);
        }

        return results;
    }

    public async Task<MappingDocument> UpdateAsync(MappingDocument mapping, string updatedBy, CancellationToken ct = default)
    {
        mapping.Metadata.ModifiedAt = DateTimeOffset.UtcNow;
        mapping.Metadata.ModifiedBy = updatedBy;
        mapping.Metadata.Version++;
        mapping.Metadata.ChangeLog.Add(new ChangeLogEntry
        {
            Version = mapping.Metadata.Version,
            ChangedBy = updatedBy,
            ChangedAt = mapping.Metadata.ModifiedAt,
            Summary = "Mapping updated"
        });

        var response = await _container.ReplaceItemAsync(
            mapping,
            mapping.Id,
            new PartitionKey(mapping.Source.EnvironmentId),
            cancellationToken: ct);

        return response.Resource;
    }

    public async Task DeleteAsync(string id, string environmentId, CancellationToken ct = default)
    {
        await _container.DeleteItemAsync<MappingDocument>(
            id,
            new PartitionKey(environmentId),
            cancellationToken: ct);
    }
}
