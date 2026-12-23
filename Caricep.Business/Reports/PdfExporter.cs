using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace ksp1.Services.Reports
{
    public static class PdfExporter
    {
        private const string FontName = "Open Sans";
        private const double PageWidthCm = 18;
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
        private static readonly Color Accent = new(15, 118, 110);
        private static readonly Color Muted = new(102, 117, 111);
        private static readonly Color Line = new(226, 232, 229);

        static PdfExporter()
        {
            GlobalFontSettings.FontResolver ??= new EmbeddedFonts();
        }

        public static byte[] Build(ReportTable table)
        {
            var document = new Document();
            document.Info.Title = table.Title;
            document.Info.Author = table.ShopName;
            var normal = document.Styles[StyleNames.Normal]!;
            normal.Font.Name = FontName;
            normal.Font.Size = 9;

            var section = document.AddSection();
            section.PageSetup.PageFormat = PageFormat.A4;
            section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(1.5);
            section.PageSetup.TopMargin = Unit.FromCentimeter(1.5);
            section.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

            var shop = section.AddParagraph(table.ShopName);
            shop.Format.Font.Size = 16;
            shop.Format.Font.Bold = true;
            var title = section.AddParagraph(table.Title + (table.Subtitle == null ? "" : " · " + table.Subtitle));
            title.Format.Font.Color = Muted;
            title.Format.Font.Size = 10;
            title.Format.SpaceAfter = Unit.FromCentimeter(.4);

            if (table.Summary.Count > 0)
            {
                AddSummary(section, table);
            }

            AddRows(section, table);

            var footer = section.Footers.Primary.AddParagraph();
            footer.Format.Font.Size = 8;
            footer.Format.Font.Color = Muted;
            footer.AddText("Caricep · " + DateTime.Now.ToString("dd.MM.yyyy HH:mm", Turkish) + " · Sayfa ");
            footer.AddPageField();
            footer.AddText(" / ");
            footer.AddNumPagesField();

            var renderer = new PdfDocumentRenderer { Document = document };
            renderer.RenderDocument();
            using var stream = new MemoryStream();
            renderer.PdfDocument.Save(stream, false);
            return stream.ToArray();
        }

        private static void AddSummary(Section section, ReportTable table)
        {
            var box = section.AddTable();
            box.Borders.Color = Line;
            box.Borders.Width = .5;
            box.TopPadding = box.BottomPadding = 4;
            foreach (var _ in table.Summary)
            {
                box.AddColumn(Unit.FromCentimeter(PageWidthCm / table.Summary.Count));
            }

            var row = box.AddRow();
            for (var i = 0; i < table.Summary.Count; i++)
            {
                var label = row.Cells[i].AddParagraph(table.Summary[i].Label);
                label.Format.Font.Size = 8;
                label.Format.Font.Color = Muted;
                var value = row.Cells[i].AddParagraph(table.Summary[i].Value);
                value.Format.Font.Bold = true;
                value.Format.Font.Size = 12;
            }

            section.AddParagraph().Format.SpaceAfter = 2;
        }

        private static void AddRows(Section section, ReportTable table)
        {
            var grid = section.AddTable();
            grid.TopPadding = grid.BottomPadding = 3;
            grid.Borders.Bottom.Color = Line;
            grid.Borders.Bottom.Width = .5;
            var totalWidth = table.Columns.Sum(x => x.Width);
            foreach (var column in table.Columns)
            {
                var added = grid.AddColumn(Unit.FromCentimeter(PageWidthCm * column.Width / totalWidth));
                added.Format.Alignment = column.Kind is ColumnKind.Money or ColumnKind.Number ? ParagraphAlignment.Right : ParagraphAlignment.Left;
            }

            var header = grid.AddRow();
            header.HeadingFormat = true;
            header.Shading.Color = Accent;
            header.Format.Font.Color = Colors.White;
            header.Format.Font.Bold = true;
            for (var i = 0; i < table.Columns.Count; i++)
            {
                header.Cells[i].AddParagraph(table.Columns[i].Title);
            }

            foreach (var values in table.Rows)
            {
                Fill(grid.AddRow(), table, values);
            }

            if (table.Total != null)
            {
                var total = grid.AddRow();
                total.Format.Font.Bold = true;
                total.Shading.Color = new Color(230, 244, 241);
                Fill(total, table, table.Total);
            }
        }

        private static void Fill(Row row, ReportTable table, object?[] values)
        {
            for (var i = 0; i < values.Length; i++)
            {
                row.Cells[i].AddParagraph(values[i] switch
                {
                    null => "",
                    decimal number => number.ToString(table.Columns[i].Kind == ColumnKind.Money ? "N2" : "#,##0.##", Turkish),
                    DateTime date => date.ToString("dd.MM.yyyy", Turkish),
                    var other => Breakable(other.ToString() ?? "")
                });
            }
        }

        // Boşluksuz çok uzun kelimeler hücreden taşmasın.
        private static string Breakable(string text) => string.Join(' ', text.Split(' ').Select(word =>
            word.Length <= 24 ? word : string.Join('\u00AD', word.Chunk(12).Select(x => new string(x)))));

        // Paylaşımlı hostingde sistem fontlarına erişilemeyebilir; fontlar DLL'in içinden okunur.
        private sealed class EmbeddedFonts : IFontResolver
        {
            public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) =>
                new(bold ? "OpenSans-Bold.ttf" : "OpenSans-Regular.ttf");

            public byte[] GetFont(string faceName)
            {
                using var stream = typeof(PdfExporter).Assembly.GetManifestResourceStream(faceName)
                    ?? throw new InvalidOperationException("Font bulunamadi: " + faceName);
                using var memory = new MemoryStream();
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }
    }
}
