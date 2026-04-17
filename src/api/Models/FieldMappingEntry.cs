namespace DualWriteMapper.Api.Models;

/// <summary>A single source→target field pairing inside a MappingDocument.</summary>
public class FieldMappingEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    public FieldRef Source { get; set; } = new();
    public FieldRef Target { get; set; } = new();

    /// <summary>direct | valueMap | expression | constant | ignore</summary>
    public string TransformType { get; set; } = "direct";

    /// <summary>Optional expression string (e.g. for 'expression' transform type).</summary>
    public string? TransformExpression { get; set; }

    /// <summary>Key/value pairs for 'valueMap' transform type.</summary>
    public Dictionary<string, object>? ValueMap { get; set; }

    public string? Notes { get; set; }
    public bool Enabled { get; set; } = true;
}

public class FieldRef
{
    public string Name { get; set; } = string.Empty;
    public string? Label { get; set; }
    public string? DataType { get; set; }
    public int? MaxLength { get; set; }
    public bool IsKey { get; set; }
    public bool IsMandatory { get; set; }
}
