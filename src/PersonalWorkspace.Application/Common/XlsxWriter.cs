using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Globalization;

namespace PersonalWorkspace.Application.Common;

/// <summary>
/// Minimal OOXML (.xlsx) writer: một sheet, chữ và số, không style.
/// Đủ để mở bằng Excel/LibreOffice mà không cần thêm thư viện ngoài.
/// </summary>
public static class XlsxWriter
{
    private const string ContentTypes =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>
        """;

    private const string RootRels =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
        """;

    private const string WorkbookRels =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>
        """;

    public static byte[] Build(
        string sheetName,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(archive, "[Content_Types].xml", ContentTypes);
            Write(archive, "_rels/.rels", RootRels);
            Write(archive, "xl/workbook.xml", BuildWorkbook(sheetName));
            Write(archive, "xl/_rels/workbook.xml.rels", WorkbookRels);
            Write(archive, "xl/worksheets/sheet1.xml", BuildSheet(headers, rows));
        }

        return stream.ToArray();
    }

    private static string BuildWorkbook(string sheetName)
    {
        var safeName = Escape(sheetName.Length > 31 ? sheetName[..31] : sheetName);
        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="{safeName}" sheetId="1" r:id="rId1"/></sheets></workbook>
            """;
    }

    private static string BuildSheet(
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        var builder = new StringBuilder();
        builder.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        builder.Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>""");

        AppendRow(builder, headers.Cast<object?>().ToList(), rowNumber: 1);

        var rowNumber = 2;
        foreach (var row in rows)
        {
            AppendRow(builder, row, rowNumber);
            rowNumber++;
        }

        builder.Append("</sheetData></worksheet>");
        return builder.ToString();
    }

    private static void AppendRow(StringBuilder builder, IReadOnlyList<object?> values, int rowNumber)
    {
        builder.Append($"<row r=\"{rowNumber}\">");
        for (var index = 0; index < values.Count; index++)
        {
            var reference = $"{ColumnName(index)}{rowNumber}";
            var value = values[index];
            switch (value)
            {
                case null:
                    break;
                case decimal or int or long or double or float:
                    builder.Append($"<c r=\"{reference}\"><v>{Convert.ToString(value, CultureInfo.InvariantCulture)}</v></c>");
                    break;
                case DateTime dt:
                    builder.Append($"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}</t></is></c>");
                    break;
                case DateTimeOffset dto:
                    builder.Append($"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{dto.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}</t></is></c>");
                    break;
                case bool b:
                    builder.Append($"<c r=\"{reference}\" t=\"b\"><v>{(b ? "1" : "0")}</v></c>");
                    break;
                default:
                    builder.Append($"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{Escape(value.ToString() ?? string.Empty)}</t></is></c>");
                    break;
            }
        }
        builder.Append("</row>");
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        var current = index;
        do
        {
            name = (char)('A' + current % 26) + name;
            current = current / 26 - 1;
        } while (current >= 0);
        return name;
    }

    private static string Escape(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (!XmlConvert.IsXmlChar(ch))
            {
                continue;
            }

            switch (ch)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&apos;"); break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }


    private static void Write(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}
