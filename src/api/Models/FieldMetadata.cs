namespace DualWriteMapper.Api.Models;

/// <summary>Unified field descriptor, normalised from F&O or Dataverse metadata.</summary>
public record FieldMetadata(
    string Name,
    string? Label,
    string DataType,
    int? MaxLength,
    bool IsMandatory,
    bool IsPrimaryKey,
    bool IsPrimaryName,
    bool IsReadOnly,
    string? OptionSetName
);
