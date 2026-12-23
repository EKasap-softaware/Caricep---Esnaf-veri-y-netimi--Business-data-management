namespace ksp1.Services.Reports
{
    public enum ColumnKind
    {
        Text,
        Money,
        Number,
        Date
    }

    public sealed record ReportColumn(string Title, ColumnKind Kind = ColumnKind.Text, double Width = 1);

    /// <summary>Hem Excel hem PDF aynı tabloyu kullanır; rakamlar iki dosyada da aynı çıkar.</summary>
    public sealed class ReportTable
    {
        public required string Title { get; init; }
        public required string ShopName { get; init; }
        public string? Subtitle { get; init; }
        public required IReadOnlyList<ReportColumn> Columns { get; init; }
        public List<object?[]> Rows { get; } = new();
        public List<(string Label, string Value)> Summary { get; } = new();
        public object?[]? Total { get; set; }
    }
}
