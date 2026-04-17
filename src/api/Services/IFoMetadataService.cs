using DualWriteMapper.Api.Models;

namespace DualWriteMapper.Api.Services;

public interface IFoMetadataService
{
    /// <summary>Returns the list of all Data Entities in the F&O environment.</summary>
    Task<IReadOnlyList<EntitySummary>> GetEntitiesAsync(CancellationToken ct = default);

    /// <summary>Returns the field metadata for a specific Data Entity by its internal name.</summary>
    Task<IReadOnlyList<FieldMetadata>> GetFieldsAsync(string entityName, CancellationToken ct = default);
}
