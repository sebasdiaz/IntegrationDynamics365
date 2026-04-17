using DualWriteMapper.Api.Models;

namespace DualWriteMapper.Api.Services;

public interface IDataverseMetadataService
{
    /// <summary>Returns the list of all tables in the Dataverse environment.</summary>
    Task<IReadOnlyList<EntitySummary>> GetEntitiesAsync(CancellationToken ct = default);

    /// <summary>Returns the attribute metadata for a specific Dataverse table (logicalName).</summary>
    Task<IReadOnlyList<FieldMetadata>> GetFieldsAsync(string logicalName, CancellationToken ct = default);
}
