using System.Text.Json.Serialization;

namespace DualWriteMapper.Api.Models;

/// <summary>
/// Root document stored in Cosmos DB container "Mappings".
/// Partition key: /source/environmentId
/// </summary>
public class MappingDocument
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = $"map_{Guid.NewGuid():N}";

    public string SchemaVersion { get; set; } = "1.0";
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>draft | active | archived</summary>
    public string Status { get; set; } = "draft";

    public List<string> Tags { get; set; } = [];

    public EnvironmentRef Source { get; set; } = new();
    public EnvironmentRef Target { get; set; } = new();

    public List<FieldMappingEntry> FieldMappings { get; set; } = [];

    /// <summary>Reserved for Phase 2 sync engine configuration. Null in Phase 1.</summary>
    public object? SyncConfig { get; set; }

    public MappingMetadata Metadata { get; set; } = new();
}

public class EnvironmentRef
{
    /// <summary>FnO | Dataverse</summary>
    public string SystemType { get; set; } = string.Empty;

    /// <summary>Logical environment identifier (e.g. "prod-fo-001").</summary>
    public string EnvironmentId { get; set; } = string.Empty;

    public string EnvironmentUrl { get; set; } = string.Empty;

    /// <summary>DataEntity | Table</summary>
    public string EntityType { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;
    public string? EntityLabel { get; set; }
}

public class MappingMetadata
{
    public string? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? ModifiedBy { get; set; }
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;
    public int Version { get; set; } = 1;
    public List<ChangeLogEntry> ChangeLog { get; set; } = [];
}

public class ChangeLogEntry
{
    public int Version { get; set; }
    public string? ChangedBy { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Summary { get; set; }
}
