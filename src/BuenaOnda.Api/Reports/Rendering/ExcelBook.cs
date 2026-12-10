using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using Xdr = DocumentFormat.OpenXml.Drawing.Spreadsheet;

namespace BuenaOnda.Api.Reports.Rendering;

/// <summary>Formato de una columna de tabla.</summary>
internal enum ColumnKind { Text, Integer, Money, Percent, Date, DateTime }

internal sealed record ExcelColumn(string Header, ColumnKind Kind = ColumnKind.Text, bool Total = false);

internal enum ChartKind { Bars, Line }

/// <summary>Rango de datos de una tabla ya escrita; sirve de origen para un gráfico.</summary>
internal sealed record TableRange(string SheetName, int HeaderRow, int FirstRow, int LastRow, int FirstColumn, IReadOnlyList<ExcelColumn> Columns);

/// <summary>
/// Capa mínima sobre el SDK Open XML: hojas con título, tablas de Excel (filtros, encabezado fijo, fila de totales, formatos),
/// gráficos nativos y hojas listas para imprimir. Se usa una vez: <see cref="Build"/> devuelve el archivo.
/// </summary>
internal sealed class ExcelBook
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // Índices de estilo (ver Stylesheet más abajo).
    private const uint StyleTitle = 1, StyleHeader = 2, StyleInteger = 3, StyleMoney = 4, StylePercent = 5, StyleDate = 6, StyleDateTime = 7,
        StyleBold = 8, StyleBoldInteger = 9, StyleBoldMoney = 10, StyleRed = 11;

    private readonly List<ExcelSheet> sheets = [];

    public ExcelSheet AddSheet(string name, bool landscape = true)
    {
        var sheet = new ExcelSheet(name, landscape);
        sheets.Add(sheet);
        return sheet;
    }

    public byte[] Build()
    {
        using var stream = new MemoryStream();

        using (var doc = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = doc.AddWorkbookPart();
            workbookPart.Workbook = new Workbook(new Sheets());
            workbookPart.AddNewPart<WorkbookStylesPart>().Stylesheet = BuildStylesheet();
            workbookPart.Workbook.Save();

            uint tableId = 1;
            for (var i = 0; i < sheets.Count; i++)
            {
                sheets[i].Write(workbookPart, (uint)(i + 1), ref tableId);
            }

            workbookPart.Workbook.Save();
        }

        return stream.ToArray();
    }

    internal static string ColumnName(int index) =>
        index < 26 ? ((char)('A' + index)).ToString() : ColumnName((index / 26) - 1) + (char)('A' + (index % 26));

    internal static uint StyleFor(ColumnKind kind, bool bold = false) => kind switch
    {
        ColumnKind.Integer => bold ? StyleBoldInteger : StyleInteger,
        ColumnKind.Money => bold ? StyleBoldMoney : StyleMoney,
        ColumnKind.Percent => StylePercent,
        ColumnKind.Date => StyleDate,
        ColumnKind.DateTime => StyleDateTime,
        _ => bold ? StyleBold : 0,
    };

    internal static uint TitleStyle => StyleTitle;
    internal static uint HeaderStyle => StyleHeader;
    internal static uint RedStyle => StyleRed;

    private static Stylesheet BuildStylesheet() => new(
        new NumberingFormats(
            new NumberingFormat { NumberFormatId = 164, FormatCode = "#,##0.00" },
            new NumberingFormat { NumberFormatId = 165, FormatCode = "dd/mm/yyyy" },
            new NumberingFormat { NumberFormatId = 166, FormatCode = "dd/mm/yyyy hh:mm:ss" },
            new NumberingFormat { NumberFormatId = 167, FormatCode = "0.0%" }),
        new Fonts(
            new Font(new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 14 }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 11 }, new Color { Rgb = "FFFFFFFF" }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),
            new Font(new FontSize { Val = 11 }, new Color { Rgb = "FFC00000" }, new FontName { Val = "Calibri" })),
        new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
            new Fill(new PatternFill(new ForegroundColor { Rgb = "FF1F4E79" }) { PatternType = PatternValues.Solid })),
        new Borders(new Border()),
        new CellStyleFormats(new CellFormat()),
        new CellFormats(
            new CellFormat(),                                                                                    // 0 normal
            new CellFormat { FontId = 1, ApplyFont = true },                                                     // 1 título
            new CellFormat { FontId = 2, FillId = 2, ApplyFont = true, ApplyFill = true },                       // 2 encabezado
            new CellFormat { NumberFormatId = 3, ApplyNumberFormat = true },                                     // 3 entero (#,##0)
            new CellFormat { NumberFormatId = 164, ApplyNumberFormat = true },                                   // 4 importe
            new CellFormat { NumberFormatId = 167, ApplyNumberFormat = true },                                   // 5 porcentaje
            new CellFormat { NumberFormatId = 165, ApplyNumberFormat = true },                                   // 6 fecha
            new CellFormat { NumberFormatId = 166, ApplyNumberFormat = true },                                   // 7 fecha y hora
            new CellFormat { FontId = 3, ApplyFont = true },                                                     // 8 negrita
            new CellFormat { FontId = 3, NumberFormatId = 3, ApplyFont = true, ApplyNumberFormat = true },       // 9 negrita entero
            new CellFormat { FontId = 3, NumberFormatId = 164, ApplyFont = true, ApplyNumberFormat = true },     // 10 negrita importe
            new CellFormat { FontId = 4, ApplyFont = true }),                                                   // 11 rojo
        new DifferentialFormats(
            new DifferentialFormat(new Font(new Color { Rgb = "FFC00000" }))));

    internal sealed class ExcelSheet(string name, bool landscape)
    {
        private readonly List<(int Row, int Column, object? Value, uint Style)> cells = [];
        private readonly List<PendingTable> tables = [];
        private readonly List<PendingChart> charts = [];
        private readonly List<string> redWhenPositive = [];
        private readonly List<string> redWhenNegative = [];
        private int nextRow = 1;

        private sealed record PendingTable(string Name, TableRange Range, IReadOnlyList<IReadOnlyList<object?>> Rows);
        private sealed record PendingChart(ChartKind Kind, string Title, TableRange Source, int CategoryColumn, int[] ValueColumns, int AnchorColumn, int AnchorRow);

        public string Name { get; } = name;

        /// <summary>Fila donde se escribirá lo próximo.</summary>
        public int NextRow => nextRow;

        public void Title(string text)
        {
            cells.Add((nextRow, 0, text, StyleTitle));
            nextRow += 2;
        }

        /// <summary>Par etiqueta-valor (indicadores del resumen).</summary>
        public void Label(string label, object? value, ColumnKind kind = ColumnKind.Text)
        {
            cells.Add((nextRow, 0, label, StyleBold));
            cells.Add((nextRow, 1, value, StyleFor(kind)));
            nextRow++;
        }

        public void Skip(int rows = 1) => nextRow += rows;

        /// <summary>
        /// Tabla de Excel con filtros, encabezado y fila de totales. Los valores son texto, números o <see cref="DateTime"/>
        /// (fecha del restaurante, sin zona); <c>null</c> deja la celda vacía.
        /// </summary>
        public TableRange Table(string tableName, IReadOnlyList<ExcelColumn> columns, IReadOnlyList<IReadOnlyList<object?>> rows,
            int firstColumn = 0, bool freezeHeader = false)
        {
            var headerRow = nextRow;
            var first = headerRow + 1;
            var last = headerRow + Math.Max(rows.Count, 1);
            var range = new TableRange(Name, headerRow, first, last, firstColumn, columns);

            // Con una tabla sin filas Excel exige al menos una fila de datos: se deja vacía.
            tables.Add(new PendingTable(tableName, range, rows));
            if (freezeHeader)
            {
                FreezeRow = headerRow;
            }

            nextRow = last + 3; // datos + fila de totales + separación
            return range;
        }

        /// <summary>Pinta de rojo las celdas de la columna mayores que cero (deuda) o menores que cero (diferencia de caja).</summary>
        public void HighlightRed(TableRange range, int column, bool whenPositive)
        {
            var reference = $"{ColumnName(range.FirstColumn + column)}{range.FirstRow}:{ColumnName(range.FirstColumn + column)}{range.LastRow}";
            (whenPositive ? redWhenPositive : redWhenNegative).Add(reference);
        }

        public void Chart(ChartKind kind, string title, TableRange source, int categoryColumn, int[] valueColumns, int anchorColumn, int anchorRow) =>
            charts.Add(new PendingChart(kind, title, source, categoryColumn, valueColumns, anchorColumn, anchorRow));

        private int? FreezeRow { get; set; }

        internal void Write(WorkbookPart workbookPart, uint sheetId, ref uint tableId)
        {
            var part = workbookPart.AddNewPart<WorksheetPart>();
            var relId = workbookPart.GetIdOfPart(part);

            foreach (var table in tables)
            {
                AddTableCells(table);
            }

            var maxColumn = cells.Count == 0 ? 0 : cells.Max(c => c.Column);
            var widths = ColumnWidths(maxColumn + 1);

            var sheetData = new SheetData();
            foreach (var row in cells.GroupBy(c => c.Row).OrderBy(g => g.Key))
            {
                var xmlRow = new Row { RowIndex = (uint)row.Key };
                foreach (var cell in row.OrderBy(c => c.Column))
                {
                    xmlRow.Append(MakeCell(cell.Row, cell.Column, cell.Value, cell.Style));
                }

                sheetData.Append(xmlRow);
            }

            var worksheet = new Worksheet();
            var views = new SheetViews(new SheetView { WorkbookViewId = 0 });
            if (FreezeRow is { } freeze)
            {
                views.GetFirstChild<SheetView>()!.Append(new Pane
                {
                    VerticalSplit = freeze,
                    TopLeftCell = $"A{freeze + 1}",
                    ActivePane = PaneValues.BottomLeft,
                    State = PaneStateValues.Frozen,
                });
            }

            worksheet.Append(new SheetProperties(new PageSetupProperties { FitToPage = true }));
            worksheet.Append(views);
            worksheet.Append(new SheetFormatProperties { DefaultRowHeight = 15 });

            var columns = new Columns();
            for (var i = 0; i < widths.Length; i++)
            {
                columns.Append(new Column { Min = (uint)(i + 1), Max = (uint)(i + 1), Width = widths[i], CustomWidth = true });
            }

            worksheet.Append(columns);
            worksheet.Append(sheetData);

            uint priority = 1;
            foreach (var (references, op) in new[] { (redWhenPositive, ConditionalFormattingOperatorValues.GreaterThan), (redWhenNegative, ConditionalFormattingOperatorValues.LessThan) })
            {
                foreach (var reference in references)
                {
                    worksheet.Append(new ConditionalFormatting(new ConditionalFormattingRule(new Formula("0"))
                    {
                        Type = ConditionalFormatValues.CellIs,
                        FormatId = 0,
                        Priority = (int)priority++,
                        Operator = op,
                    })
                    { SequenceOfReferences = new ListValue<StringValue> { InnerText = reference } });
                }
            }

            worksheet.Append(new PageMargins { Left = 0.5, Right = 0.5, Top = 0.6, Bottom = 0.6, Header = 0.3, Footer = 0.3 });
            worksheet.Append(new PageSetup
            {
                Orientation = landscape ? OrientationValues.Landscape : OrientationValues.Portrait,
                PaperSize = 9, // A4
                FitToWidth = 1,
                FitToHeight = 0,
            });
            worksheet.Append(new HeaderFooter(new OddFooter("&CPágina &P de &N")));

            // Las partes hijas (tablas, dibujo) se enlazan al final del worksheet.
            var tableParts = new TableParts { Count = (uint)tables.Count };
            foreach (var table in tables)
            {
                var tablePart = part.AddNewPart<TableDefinitionPart>();
                tablePart.Table = BuildTable(table, tableId++);
                tableParts.Append(new TablePart { Id = part.GetIdOfPart(tablePart) });
            }

            if (charts.Count > 0)
            {
                var drawingPart = part.AddNewPart<DrawingsPart>();
                drawingPart.WorksheetDrawing = new Xdr.WorksheetDrawing();
                for (var i = 0; i < charts.Count; i++)
                {
                    AddChart(drawingPart, charts[i], (uint)(i + 1));
                }

                worksheet.Append(new Drawing { Id = part.GetIdOfPart(drawingPart) });
                drawingPart.WorksheetDrawing.Save();
            }

            if (tables.Count > 0)
            {
                worksheet.Append(tableParts);
            }

            part.Worksheet = worksheet;
            part.Worksheet.Save();

            workbookPart.Workbook.GetFirstChild<Sheets>()!.Append(new Sheet { Id = relId, SheetId = sheetId, Name = Name });
        }

        private void AddTableCells(PendingTable table)
        {
            var range = table.Range;
            for (var c = 0; c < range.Columns.Count; c++)
            {
                cells.Add((range.HeaderRow, range.FirstColumn + c, range.Columns[c].Header, StyleHeader));
            }

            for (var r = 0; r < table.Rows.Count; r++)
            {
                for (var c = 0; c < range.Columns.Count; c++)
                {
                    var value = c < table.Rows[r].Count ? table.Rows[r][c] : null;
                    cells.Add((range.FirstRow + r, range.FirstColumn + c, value, StyleFor(range.Columns[c].Kind)));
                }
            }

            // Fila de totales: SUBTOTAL respeta los filtros de la tabla; el valor en caché permite verla sin recalcular.
            var totalsRow = range.LastRow + 1;
            for (var c = 0; c < range.Columns.Count; c++)
            {
                var column = range.Columns[c];
                var style = StyleFor(column.Kind, bold: true);
                if (c == 0)
                {
                    cells.Add((totalsRow, range.FirstColumn, "Total", StyleBold));
                }
                else if (column.Total)
                {
                    var sum = table.Rows.Sum(row => c < row.Count && row[c] is not null and not string ? Convert.ToDecimal(row[c], System.Globalization.CultureInfo.InvariantCulture) : 0m);
                    cells.Add((totalsRow, range.FirstColumn + c, new TotalFormula($"SUBTOTAL(109,{table.Name}[{EscapeColumn(column.Header)}])", sum), style));
                }
            }
        }

        internal sealed record TotalFormula(string Formula, decimal Cached);

        private static string EscapeColumn(string header) =>
            string.Concat(header.Select(ch => ch is '[' or ']' or '#' or '\'' ? "'" + ch : ch.ToString()));

        private static Table BuildTable(PendingTable table, uint id)
        {
            var range = table.Range;
            var first = $"{ColumnName(range.FirstColumn)}{range.HeaderRow}";
            var last = $"{ColumnName(range.FirstColumn + range.Columns.Count - 1)}{range.LastRow + 1}";
            var columns = new TableColumns { Count = (uint)range.Columns.Count };

            for (var c = 0; c < range.Columns.Count; c++)
            {
                var column = new TableColumn { Id = (uint)(c + 1), Name = range.Columns[c].Header };
                if (c == 0)
                {
                    column.TotalsRowLabel = "Total";
                }
                else if (range.Columns[c].Total)
                {
                    column.TotalsRowFunction = TotalsRowFunctionValues.Sum;
                }

                columns.Append(column);
            }

            return new Table(new AutoFilter { Reference = $"{first}:{ColumnName(range.FirstColumn + range.Columns.Count - 1)}{range.LastRow}" }, columns,
                new TableStyleInfo { Name = "TableStyleMedium2", ShowRowStripes = true })
            {
                Id = id,
                Name = table.Name,
                DisplayName = table.Name,
                Reference = $"{first}:{last}",
                TotalsRowCount = 1,
            };
        }

        private static Cell MakeCell(int row, int column, object? value, uint style)
        {
            var reference = $"{ColumnName(column)}{row}";
            var cell = new Cell { CellReference = reference, StyleIndex = style };

            switch (value)
            {
                case null:
                    break;
                case string text:
                    cell.DataType = CellValues.InlineString;
                    cell.InlineString = new InlineString(new Text(Clean(text)) { Space = SpaceProcessingModeValues.Preserve });
                    break;
                case TotalFormula total:
                    cell.CellFormula = new CellFormula(total.Formula);
                    cell.CellValue = new CellValue(total.Cached.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    break;
                case DateTime date:
                    cell.CellValue = new CellValue(date.ToOADate().ToString(System.Globalization.CultureInfo.InvariantCulture));
                    break;
                case IFormattable number:
                    cell.CellValue = new CellValue(number.ToString(null, System.Globalization.CultureInfo.InvariantCulture));
                    break;
                default:
                    throw new InvalidOperationException("Tipo de celda no admitido.");
            }

            return cell;
        }

        // Las celdas no admiten caracteres de control XML: se descartan.
        private static string Clean(string text) => new([.. text.Where(c => c is '\t' or '\n' or '\r' || c >= ' ')]);

        private double[] ColumnWidths(int count)
        {
            var widths = new double[count];
            Array.Fill(widths, 10);
            foreach (var (row, column, value, style) in cells)
            {
                var length = value switch
                {
                    string text => text.Length * (style is StyleTitle ? 1.6 : 1.0) + (style == StyleHeader ? 4 : 2),
                    null => 0,
                    DateTime => 20,
                    _ => 14,
                };
                if (style != StyleTitle) // El título se desborda sobre las celdas vecinas.
                {
                    widths[column] = Math.Max(widths[column], Math.Min(length, 60));
                }
            }

            return widths;
        }

        private static void AddChart(DrawingsPart drawingPart, PendingChart chart, uint index)
        {
            var chartPart = drawingPart.AddNewPart<ChartPart>();
            var source = chart.Source;
            var sheetRef = $"'{source.SheetName.Replace("'", "''")}'";

            string Range(int column) =>
                $"{sheetRef}!${ColumnName(source.FirstColumn + column)}${source.FirstRow}:${ColumnName(source.FirstColumn + column)}${source.LastRow}";

            var plot = new C.PlotArea(new C.Layout());
            OpenXmlCompositeElement series = chart.Kind == ChartKind.Bars
                ? new C.BarChart(new C.BarDirection { Val = C.BarDirectionValues.Column }, new C.BarGrouping { Val = C.BarGroupingValues.Clustered }, new C.VaryColors { Val = false })
                : new C.LineChart(new C.Grouping { Val = C.GroupingValues.Standard }, new C.VaryColors { Val = false });

            for (var i = 0; i < chart.ValueColumns.Length; i++)
            {
                var column = chart.ValueColumns[i];
                var serie = chart.Kind == ChartKind.Bars ? (OpenXmlCompositeElement)new C.BarChartSeries() : new C.LineChartSeries();
                serie.Append(new C.Index { Val = (uint)i }, new C.Order { Val = (uint)i });
                serie.Append(new C.SeriesText(new C.StringReference(
                    new C.Formula($"{sheetRef}!${ColumnName(source.FirstColumn + column)}${source.HeaderRow}"))));
                if (chart.Kind == ChartKind.Line)
                {
                    serie.Append(new C.Marker(new C.Symbol { Val = C.MarkerStyleValues.None }));
                }

                serie.Append(new C.CategoryAxisData(new C.StringReference(new C.Formula(Range(chart.CategoryColumn)))));
                serie.Append(new C.Values(new C.NumberReference(new C.Formula(Range(column)))));
                if (chart.Kind == ChartKind.Line)
                {
                    serie.Append(new C.Smooth { Val = false });
                }

                series.Append(serie);
            }

            if (chart.Kind == ChartKind.Bars)
            {
                series.Append(new C.GapWidth { Val = 80 });
            }
            else
            {
                series.Append(new C.ShowMarker { Val = true });
            }

            series.Append(new C.AxisId { Val = 1001 }, new C.AxisId { Val = 1002 });
            plot.Append(series);
            plot.Append(new C.CategoryAxis(new C.AxisId { Val = 1001 }, new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                new C.Delete { Val = false }, new C.AxisPosition { Val = C.AxisPositionValues.Bottom }, new C.NumberingFormat { FormatCode = "General", SourceLinked = true },
                new C.MajorTickMark { Val = C.TickMarkValues.None }, new C.MinorTickMark { Val = C.TickMarkValues.None }, new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                new C.CrossingAxis { Val = 1002 }, new C.Crosses { Val = C.CrossesValues.AutoZero }, new C.AutoLabeled { Val = true }, new C.LabelAlignment { Val = C.LabelAlignmentValues.Center }, new C.LabelOffset { Val = 100 }));
            plot.Append(new C.ValueAxis(new C.AxisId { Val = 1002 }, new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                new C.Delete { Val = false }, new C.AxisPosition { Val = C.AxisPositionValues.Left }, new C.MajorGridlines(), new C.NumberingFormat { FormatCode = "#,##0", SourceLinked = false },
                new C.MajorTickMark { Val = C.TickMarkValues.None }, new C.MinorTickMark { Val = C.TickMarkValues.None }, new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                new C.CrossingAxis { Val = 1001 }, new C.Crosses { Val = C.CrossesValues.AutoZero }, new C.CrossBetween { Val = C.CrossBetweenValues.Between }));

            var titleRun = new A.Run(new A.Text(chart.Title));
            chartPart.ChartSpace = new C.ChartSpace(
                new C.Chart(
                    new C.Title(new C.ChartText(new C.RichText(new A.BodyProperties(), new A.ListStyle(), new A.Paragraph(titleRun))), new C.Overlay { Val = false }),
                    new C.AutoTitleDeleted { Val = false },
                    plot,
                    new C.Legend(new C.LegendPosition { Val = C.LegendPositionValues.Bottom }, new C.Overlay { Val = false }),
                    new C.PlotVisibleOnly { Val = true }));
            chartPart.ChartSpace.Save();

            var anchor = new Xdr.TwoCellAnchor(
                new Xdr.FromMarker(new Xdr.ColumnId(chart.AnchorColumn.ToString()), new Xdr.ColumnOffset("0"), new Xdr.RowId((chart.AnchorRow - 1).ToString()), new Xdr.RowOffset("0")),
                new Xdr.ToMarker(new Xdr.ColumnId((chart.AnchorColumn + 7).ToString()), new Xdr.ColumnOffset("0"), new Xdr.RowId((chart.AnchorRow + 16).ToString()), new Xdr.RowOffset("0")),
                new Xdr.GraphicFrame(
                    new Xdr.NonVisualGraphicFrameProperties(new Xdr.NonVisualDrawingProperties { Id = index + 1, Name = $"Gráfico {index}" }, new Xdr.NonVisualGraphicFrameDrawingProperties()),
                    new Xdr.Transform(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = 0, Cy = 0 }),
                    new A.Graphic(new A.GraphicData(new C.ChartReference { Id = drawingPart.GetIdOfPart(chartPart) })
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart" })),
                new Xdr.ClientData());
            drawingPart.WorksheetDrawing.Append(anchor);
        }
    }
}
