namespace DualWriteMapper.Api.Models;

/// <summary>Lightweight entity descriptor returned by the browser endpoints.</summary>
public record EntitySummary(
    string Name,
    string? Label,
    string? PublicName,
    bool IsCustom
);
