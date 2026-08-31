namespace Astraeus.Shared.Dtos.Responses
{
    public sealed record ColumnDefinition(string ColumnName, string DataType);
    public sealed record TableRowEntry(string ColumnName, object? Value);
    public sealed record TableRow(IReadOnlyList<TableRowEntry> Entries);
    public sealed record TableContentResult(IReadOnlyList<ColumnDefinition> Structure, IReadOnlyList<TableRow> Rows);
}
