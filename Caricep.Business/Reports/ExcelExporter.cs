using ClosedXML.Excel;

namespace ksp1.Services.Reports
{
    public static class ExcelExporter
    {
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public static byte[] Build(ReportTable table)
        {
            using var book = new XLWorkbook();
            var sheet = book.AddWorksheet("Rapor");
            var width = table.Columns.Count;

            sheet.Cell(1, 1).SetValue(table.ShopName).Style.Font.SetBold().Font.SetFontSize(14);
            sheet.Cell(2, 1).SetValue(table.Title + (table.Subtitle == null ? "" : " - " + table.Subtitle)).Style.Font.SetFontColor(XLColor.FromHtml("#66756F"));
            var row = 3;
            foreach (var (label, value) in table.Summary)
            {
                sheet.Cell(row++, 1).SetValue(label + ": " + value);
            }

            var header = ++row;
            for (var i = 0; i < width; i++)
            {
                var cell = sheet.Cell(header, i + 1);
                cell.SetValue(table.Columns[i].Title);
                cell.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#0F766E"));
                cell.Style.Alignment.SetHorizontal(IsNumeric(table.Columns[i]) ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Left);
            }

            foreach (var values in table.Rows)
            {
                Write(sheet, ++row, table, values);
            }

            sheet.Range(header, 1, Math.Max(row, header), width).SetAutoFilter();
            if (table.Total != null)
            {
                Write(sheet, ++row, table, table.Total);
                sheet.Range(row, 1, row, width).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E6F4F1"));
            }

            sheet.SheetView.FreezeRows(header);
            for (var i = 0; i < width; i++)
            {
                sheet.Column(i + 1).Width = table.Columns[i].Kind switch
                {
                    ColumnKind.Text => Math.Max(14, table.Columns[i].Width * 16),
                    _ => 15
                };
            }

            sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            sheet.PageSetup.FitToPages(1, 0);
            using var stream = new MemoryStream();
            book.SaveAs(stream);
            return stream.ToArray();
        }

        private static bool IsNumeric(ReportColumn column) => column.Kind is ColumnKind.Money or ColumnKind.Number;

        // Metinler SetValue ile yazılır; "=" ile başlayan bir isim formül olarak çalışmaz.
        private static void Write(IXLWorksheet sheet, int row, ReportTable table, object?[] values)
        {
            for (var i = 0; i < values.Length; i++)
            {
                var cell = sheet.Cell(row, i + 1);
                switch (values[i])
                {
                    case null:
                        break;
                    case decimal number:
                        cell.SetValue(number);
                        cell.Style.NumberFormat.Format = table.Columns[i].Kind == ColumnKind.Money ? "#,##0.00 \"TL\"" : "#,##0.##";
                        break;
                    case DateTime date:
                        cell.SetValue(date);
                        cell.Style.DateFormat.Format = "dd.mm.yyyy";
                        cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
                        break;
                    default:
                        cell.SetValue(values[i]!.ToString());
                        break;
                }
            }
        }
    }
}
