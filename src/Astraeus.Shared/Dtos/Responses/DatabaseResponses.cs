namespace Astraeus.Shared.Dtos.Responses
{
    public sealed record ColumnDefinition(string ColumnName, string DataType);
    public sealed record TableRowEntry(string ColumnName, object? Value);
    public sealed record TableRow(Dictionary<string, object?> PrimaryKeys, List<TableRowEntry> Entries);
    public sealed record TableContentResultOld(List<ColumnDefinition> Structure, List<TableRow> Rows);

    public sealed class TableStructureResult
    {
        public required string TableName { get; init; }
        public required IReadOnlyList<TableColumnDefinition> Columns { get; init; }
        public required IReadOnlyList<TableRowIndex> Indexes { get; init; }
    }

    public sealed class TableColumnDefinition
    {
        public required string ColumnName { get; init; }
        public required string DataType { get; set; }
        public required bool IsNullable { get; init; }
        //public required string CheckConstraint { get; init; }
        public object? ColumnDefault { get; init; }
        public string? ForeignKey { get; set; }
        public string? Comment { get; init; }
        public int? CharacterMaximumLength { get; init; }
        public int? NumericPrecision { get; init; }
        public int? NumericScale { get; init; }
    }

    public sealed class TableRowIndex
    {
        public required string IndexName { get; init; }
        public required bool IsUnique { get; init; }
        public required IReadOnlyList<string> ColumnNames { get; init; }
    }

    public sealed class TableContentResult
    {
        public required IReadOnlyList<TableRow> Rows { get; init; }
    }
}
