using System.Globalization;
using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BuenaOnda.Api.Reports.Rendering;

/// <summary>Columna de una tabla de PDF: encabezado, ancho relativo y alineación a la derecha para números.</summary>
internal sealed record PdfColumn(string Header, float Width = 1, bool Right = false);

/// <summary>
/// Capa mínima sobre QuestPDF: página A4 con encabezado (restaurante, título, período, quién genera) y pie con número de página,
/// tablas con encabezado repetido y gráficos de barras y líneas en SVG generados aquí.
/// Licencia Community de QuestPDF (gratuita por debajo de 1 M USD anuales de ingresos): decisión registrada en la SPEC-11.
/// </summary>
internal sealed class PdfDoc(string restaurant, string title, string period, string generatedBy, bool landscape = false)
{
    public const string ContentType = "application/pdf";

    private readonly List<Action<ColumnDescriptor>> blocks = [];

    static PdfDoc() => QuestPDF.Settings.License = LicenseType.Community;

    /// <summary>Lo que sigue empieza en una página nueva.</summary>
    public void PageBreak() => blocks.Add(c => c.Item().PageBreak());

    public void Heading(string text) => blocks.Add(c => c.Item().PaddingTop(10).Text(text).FontSize(13).Bold());

    public void Indicators(IReadOnlyList<(string Label, string Value, string? Trend)> items) => blocks.Add(c => c.Item().PaddingVertical(6).Row(row =>
    {
        foreach (var (label, value, trend) in items)
        {
            row.RelativeItem().Border(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(6).Column(card =>
            {
                card.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken2);
                card.Item().Text(value).FontSize(13).Bold();
                if (trend is not null)
                {
                    card.Item().Text(trend).FontSize(8);
                }
            });
        }
    }));

    public void Table(IReadOnlyList<PdfColumn> columns, IReadOnlyList<IReadOnlyList<string>> rows, IReadOnlyList<string>? totals = null) =>
        blocks.Add(c => c.Item().PaddingTop(4).Table(table =>
        {
            table.ColumnsDefinition(def =>
            {
                foreach (var column in columns)
                {
                    def.RelativeColumn(column.Width);
                }
            });

            // El encabezado se repite en cada página.
            table.Header(header =>
            {
                foreach (var column in columns)
                {
                    var cell = header.Cell().Background("#1F4E79").Padding(4);
                    (column.Right ? cell.AlignRight() : cell).Text(column.Header).FontColor(Colors.White).Bold().FontSize(9);
                }
            });

            foreach (var row in rows)
            {
                for (var i = 0; i < columns.Count; i++)
                {
                    var cell = table.Cell().BorderBottom(0.25f).BorderColor(Colors.Grey.Lighten2).Padding(3);
                    (columns[i].Right ? cell.AlignRight() : cell).Text(i < row.Count ? row[i] : "").FontSize(9);
                }
            }

            if (totals is not null)
            {
                for (var i = 0; i < columns.Count; i++)
                {
                    var cell = table.Cell().Background(Colors.Grey.Lighten3).Padding(3);
                    (columns[i].Right ? cell.AlignRight() : cell).Text(i < totals.Count ? totals[i] : "").Bold().FontSize(9);
                }
            }
        }));

    private IReadOnlyList<PdfColumn>? pageColumns;

    /// <summary>
    /// Tabla de grupos que no se parten entre páginas (una venta con sus cobros). El encabezado de columnas va en el
    /// encabezado de cada página, así se repite aunque cada grupo sea un bloque propio.
    /// </summary>
    public void GroupedTable(IReadOnlyList<PdfColumn> columns, IEnumerable<(IReadOnlyList<string> Head, IReadOnlyList<string> Details, bool Highlight)> groups)
    {
        pageColumns = columns;

        foreach (var (head, details, highlight) in groups)
        {
            blocks.Add(c => c.Item().ShowEntire().Table(table =>
            {
                table.ColumnsDefinition(def =>
                {
                    foreach (var column in columns)
                    {
                        def.RelativeColumn(column.Width);
                    }
                });

                for (var i = 0; i < columns.Count; i++)
                {
                    var cell = table.Cell().Background(Colors.Grey.Lighten4).BorderTop(0.25f).BorderColor(Colors.Grey.Lighten1).Padding(3);
                    var text = (columns[i].Right ? cell.AlignRight() : cell).Text(i < head.Count ? head[i] : "").FontSize(8.5f).Bold();

                    if (highlight)
                    {
                        text.FontColor(Colors.Red.Darken2);
                    }
                }

                foreach (var detail in details)
                {
                    table.Cell().ColumnSpan((uint)columns.Count).PaddingLeft(16).PaddingVertical(1).Text(detail).FontSize(8).FontColor(Colors.Grey.Darken2);
                }
            }));
        }
    }

    /// <summary>Bloque que no se parte entre páginas (una venta con sus cobros).</summary>
    public void Block(Action<IContainer> content) => blocks.Add(c => c.Item().ShowEntire().PaddingTop(4).Element(content));

    /// <summary>Gráfico con leyenda: qué mide la serie (con su unidad) y qué representa cada eje.</summary>
    public void Chart(ChartKind kind, string chartTitle, string seriesName, string xAxis, string yAxis, IReadOnlyList<string> labels, IReadOnlyList<decimal> values, float width = 480, float height = 180) =>
        blocks.Add(c => c.Item().PaddingTop(6).ShowEntire().Column(col =>
        {
            col.Item().Text(chartTitle).FontSize(10).Bold();
            col.Item().PaddingVertical(2).Row(legend =>
            {
                legend.AutoItem().PaddingTop(2).Width(8).Height(8).Background("#1F4E79");
                legend.AutoItem().PaddingLeft(4).Text(seriesName).FontSize(8);
                legend.AutoItem().PaddingLeft(10).Text($"Eje vertical: {yAxis} · Eje horizontal: {xAxis}").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
            col.Item().Width(width).Height(height).Svg(ChartSvg.Render(kind, labels, values, width, height));
        }));

    public byte[] Build() => Document.Create(document => document.Page(page =>
    {
        page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
        page.Margin(28);
        page.DefaultTextStyle(x => x.FontSize(10));

        page.Header().Column(h =>
        {
            h.Item().Text(restaurant).FontSize(16).Bold();
            h.Item().Text(title).FontSize(12);
            h.Item().Text($"{period} · Generado por {generatedBy}").FontSize(8).FontColor(Colors.Grey.Darken1);
            h.Item().PaddingTop(4).LineHorizontal(0.5f);

            if (pageColumns is { } columns)
            {
                h.Item().Table(table =>
                {
                    table.ColumnsDefinition(def =>
                    {
                        foreach (var column in columns)
                        {
                            def.RelativeColumn(column.Width);
                        }
                    });

                    foreach (var column in columns)
                    {
                        var cell = table.Cell().Background("#1F4E79").Padding(3);
                        (column.Right ? cell.AlignRight() : cell).Text(column.Header).FontColor(Colors.White).Bold().FontSize(8.5f);
                    }
                });
            }
        });

        page.Content().Column(content =>
        {
            foreach (var block in blocks)
            {
                block(content);
            }
        });

        page.Footer().AlignCenter().Text(text =>
        {
            text.DefaultTextStyle(x => x.FontSize(8));
            text.Span("Página ");
            text.CurrentPageNumber();
            text.Span(" de ");
            text.TotalPages();
        });
    })).GeneratePdf();
}

/// <summary>Gráficos simples (barras y líneas) como SVG, sin bibliotecas de gráficos.</summary>
internal static class ChartSvg
{
    public static string Render(ChartKind kind, IReadOnlyList<string> labels, IReadOnlyList<decimal> values, float width, float height)
    {
        const float left = 50, bottom = 28, top = 8, right = 8;
        var plotW = width - left - right;
        var plotH = height - top - bottom;
        var max = values.Count == 0 ? 0m : values.Max();
        if (max <= 0)
        {
            max = 1;
        }

        string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        var svg = new StringBuilder($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(width)}\" height=\"{F(height)}\" viewBox=\"0 0 {F(width)} {F(height)}\">");
        svg.Append($"<line x1=\"{F(left)}\" y1=\"{F(top + plotH)}\" x2=\"{F(left + plotW)}\" y2=\"{F(top + plotH)}\" stroke=\"#999\"/>");
        svg.Append($"<line x1=\"{F(left)}\" y1=\"{F(top)}\" x2=\"{F(left)}\" y2=\"{F(top + plotH)}\" stroke=\"#999\"/>");
        svg.Append($"<text x=\"{F(left - 4)}\" y=\"{F(top + 8)}\" font-size=\"8\" text-anchor=\"end\" fill=\"#555\">{max.ToString("#,##0", CultureInfo.InvariantCulture)}</text>");
        svg.Append($"<text x=\"{F(left - 4)}\" y=\"{F(top + plotH)}\" font-size=\"8\" text-anchor=\"end\" fill=\"#555\">0</text>");

        var n = values.Count;
        if (n > 0)
        {
            var step = plotW / n;
            var labelEvery = Math.Max(1, (int)Math.Ceiling(n / 12.0));
            var points = new List<string>();

            for (var i = 0; i < n; i++)
            {
                var h = (float)(values[i] / max) * plotH;
                var x = left + (step * i);
                var cx = x + (step / 2);

                if (kind == ChartKind.Bars)
                {
                    svg.Append($"<rect x=\"{F(x + (step * 0.15f))}\" y=\"{F(top + plotH - h)}\" width=\"{F(step * 0.7f)}\" height=\"{F(h)}\" fill=\"#1F4E79\"/>");
                }
                else
                {
                    points.Add($"{F(cx)},{F(top + plotH - h)}");
                }

                if (i % labelEvery == 0)
                {
                    svg.Append($"<text x=\"{F(cx)}\" y=\"{F(top + plotH + 12)}\" font-size=\"8\" text-anchor=\"middle\" fill=\"#555\">{System.Security.SecurityElement.Escape(labels[i])}</text>");
                }
            }

            if (kind == ChartKind.Line)
            {
                svg.Append($"<polyline points=\"{string.Join(' ', points)}\" fill=\"none\" stroke=\"#1F4E79\" stroke-width=\"1.5\"/>");
            }
        }

        return svg.Append("</svg>").ToString();
    }
}
