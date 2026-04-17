using DualWriteMapper.Api.Models;

namespace DualWriteMapper.Api.Services;

public interface IMappingRepository
{
    Task<MappingDocument> CreateAsync(MappingDocument mapping, CancellationToken ct = default);
    Task<MappingDocument?> GetAsync(string id, string environmentId, CancellationToken ct = default);
    Task<IReadOnlyList<MappingDocument>> ListAsync(string? sourceEnvironmentId = null, string? sourceEntityName = null, CancellationToken ct = default);
    Task<MappingDocument> UpdateAsync(MappingDocument mapping, string updatedBy, CancellationToken ct = default);
    Task DeleteAsync(string id, string environmentId, CancellationToken ct = default);
}
