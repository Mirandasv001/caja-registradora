using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace CajaRegistradora
{
    /// <summary>
    /// Genera archivos nativos de Excel (.xlsx) con formato profesional
    /// (encabezados con color, bordes, formato moneda, filas alternadas y resumen)
    /// sin dependencias externas.
    /// </summary>
    public static class ExportadorExcel
    {
        public sealed record FilaVentaExport(
            long VentaId,
            string Fecha,
            string Codigo,
            string Producto,
            int Cantidad,
            decimal PrecioUnitario,
            decimal Subtotal);

        public static void ExportarVentas(
            string rutaArchivo,
            string periodoTexto,
            int cantidadVentas,
            decimal totalVendido,
            IReadOnlyList<FilaVentaExport> filas)
        {
            if (File.Exists(rutaArchivo))
                File.Delete(rutaArchivo);

            using var archivoZip = ZipFile.Open(rutaArchivo, ZipArchiveMode.Create);

            EscribirEntrada(archivoZip, "[Content_Types].xml", ConstruirContentTypes());
            EscribirEntrada(archivoZip, "_rels/.rels", ConstruirRelsRaiz());
            EscribirEntrada(archivoZip, "xl/workbook.xml", ConstruirWorkbook());
            EscribirEntrada(archivoZip, "xl/_rels/workbook.xml.rels", ConstruirWorkbookRels());
            EscribirEntrada(archivoZip, "xl/styles.xml", ConstruirStyles());
            EscribirEntrada(archivoZip, "xl/worksheets/sheet1.xml",
                ConstruirHojaVentas(periodoTexto, cantidadVentas, totalVendido, filas));
        }

        private static void EscribirEntrada(ZipArchive zip, string rutaInterna, string contenidoXml)
        {
            var entrada = zip.CreateEntry(rutaInterna, CompressionLevel.Optimal);
            using var stream = entrada.Open();
            using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            writer.Write(contenidoXml);
        }

        private static string Escapar(string? texto)
            => SecurityElement.Escape(texto ?? "") ?? "";

        private static string CeldaTexto(string referencia, string valor, int estilo)
            => $"<c r=\"{referencia}\" t=\"inlineStr\" s=\"{estilo}\"><is><t>{Escapar(valor)}</t></is></c>";

        private static string CeldaNumero(string referencia, decimal valor, int estilo)
            => $"<c r=\"{referencia}\" s=\"{estilo}\"><v>{valor.ToString(CultureInfo.InvariantCulture)}</v></c>";

        private static string CeldaVacia(string referencia, int estilo)
            => $"<c r=\"{referencia}\" s=\"{estilo}\"/>";

        private static string ConstruirContentTypes() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">
  <Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>
  <Default Extension=""xml"" ContentType=""application/xml""/>
  <Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>
  <Override PartName=""/xl/worksheets/sheet1.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
  <Override PartName=""/xl/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml""/>
</Types>";

        private static string ConstruirRelsRaiz() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/>
</Relationships>";

        private static string ConstruirWorkbook() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships"">
  <sheets>
    <sheet name=""Reporte de Ventas"" sheetId=""1"" r:id=""rId1""/>
  </sheets>
</workbook>";

        private static string ConstruirWorkbookRels() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet1.xml""/>
  <Relationship Id=""rId2"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>
</Relationships>";

        private static string ConstruirStyles() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<styleSheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
  <numFmts count=""2"">
    <numFmt numFmtId=""164"" formatCode=""&quot;$&quot;#,##0.00""/>
    <numFmt numFmtId=""165"" formatCode=""#,##0""/>
  </numFmts>
  <fonts count=""6"">
    <font><sz val=""10.5""/><color rgb=""FF0F172A""/><name val=""Segoe UI""/></font>
    <font><b/><sz val=""14""/><color rgb=""FFFFFFFF""/><name val=""Segoe UI""/></font>
    <font><sz val=""10""/><color rgb=""FFCBD5E1""/><name val=""Segoe UI""/></font>
    <font><b/><sz val=""10.5""/><color rgb=""FFFFFFFF""/><name val=""Segoe UI""/></font>
    <font><b/><sz val=""10.5""/><color rgb=""FF0F172A""/><name val=""Segoe UI""/></font>
    <font><b/><sz val=""12""/><color rgb=""FF15803D""/><name val=""Segoe UI""/></font>
  </fonts>
  <fills count=""6"">
    <fill><patternFill patternType=""none""/></fill>
    <fill><patternFill patternType=""gray125""/></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FF1E293B""/><bgColor indexed=""64""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFF8FAFC""/><bgColor indexed=""64""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFF1F5F9""/><bgColor indexed=""64""/></patternFill></fill>
    <fill><patternFill patternType=""solid""><fgColor rgb=""FFDCFCE7""/><bgColor indexed=""64""/></patternFill></fill>
  </fills>
  <borders count=""4"">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border>
      <left style=""thin""><color rgb=""FFCBD5E1""/></left>
      <right style=""thin""><color rgb=""FFCBD5E1""/></right>
      <top style=""thin""><color rgb=""FFCBD5E1""/></top>
      <bottom style=""thin""><color rgb=""FFCBD5E1""/></bottom>
      <diagonal/>
    </border>
    <border>
      <left style=""thin""><color rgb=""FF334155""/></left>
      <right style=""thin""><color rgb=""FF334155""/></right>
      <top style=""thin""><color rgb=""FF1E293B""/></top>
      <bottom style=""medium""><color rgb=""FF0F172A""/></bottom>
      <diagonal/>
    </border>
    <border>
      <left style=""thin""><color rgb=""FF16A34A""/></left>
      <right style=""thin""><color rgb=""FF16A34A""/></right>
      <top style=""thin""><color rgb=""FF16A34A""/></top>
      <bottom style=""medium""><color rgb=""FF16A34A""/></bottom>
      <diagonal/>
    </border>
  </borders>
  <cellStyleXfs count=""1"">
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0""/>
  </cellStyleXfs>
  <cellXfs count=""18"">
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0""/>
    <xf numFmtId=""0"" fontId=""1"" fillId=""2"" borderId=""0"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center"" indent=""1""/></xf>
    <xf numFmtId=""0"" fontId=""2"" fillId=""2"" borderId=""0"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center"" indent=""1""/></xf>
    <xf numFmtId=""0"" fontId=""3"" fillId=""2"" borderId=""2"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""3"" fillId=""2"" borderId=""2"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""3"" fillId=""2"" borderId=""2"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""right"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""165"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""164"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""right"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""0"" fillId=""3"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""0"" fillId=""3"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""165"" fontId=""0"" fillId=""3"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center""/></xf>
    <xf numFmtId=""164"" fontId=""0"" fillId=""3"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""right"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""4"" fillId=""4"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center""/></xf>
    <xf numFmtId=""165"" fontId=""4"" fillId=""0"" borderId=""1"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""right"" vertical=""center""/></xf>
    <xf numFmtId=""0"" fontId=""4"" fillId=""5"" borderId=""3"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center""/></xf>
    <xf numFmtId=""164"" fontId=""5"" fillId=""5"" borderId=""3"" xfId=""0"" applyNumberFormat=""1"" applyFont=""1"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""right"" vertical=""center""/></xf>
  </cellXfs>
  <cellStyles count=""1"">
    <cellStyle name=""Normal"" xfId=""0"" builtinId=""0""/>
  </cellStyles>
</styleSheet>";

        private static string ConstruirHojaVentas(
            string periodoTexto,
            int cantidadVentas,
            decimal totalVendido,
            IReadOnlyList<FilaVentaExport> filas)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.AppendLine("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb.AppendLine("  <sheetViews>");
            sb.AppendLine("    <sheetView workbookViewId=\"0\">");
            sb.AppendLine("      <pane ySplit=\"4\" topLeftCell=\"A5\" activePane=\"bottomLeft\" state=\"frozen\"/>");
            sb.AppendLine("    </sheetView>");
            sb.AppendLine("  </sheetViews>");
            sb.AppendLine("  <sheetFormatPr defaultRowHeight=\"21\"/>");
            sb.AppendLine("  <cols>");
            sb.AppendLine("    <col min=\"1\" max=\"1\" width=\"12\" customWidth=\"1\"/>");
            sb.AppendLine("    <col min=\"2\" max=\"2\" width=\"20\" customWidth=\"1\"/>");
            sb.AppendLine("    <col min=\"3\" max=\"3\" width=\"15\" customWidth=\"1\"/>");
            sb.AppendLine("    <col min=\"4\" max=\"4\" width=\"36\" customWidth=\"1\"/>");
            sb.AppendLine("    <col min=\"5\" max=\"5\" width=\"13\" customWidth=\"1\"/>");
            sb.AppendLine("    <col min=\"6\" max=\"6\" width=\"17\" customWidth=\"1\"/>");
            sb.AppendLine("    <col min=\"7\" max=\"7\" width=\"17\" customWidth=\"1\"/>");
            sb.AppendLine("  </cols>");
            sb.AppendLine("  <sheetData>");

            // Fila 1: Título principal
            sb.Append("    <row r=\"1\" ht=\"30\" customHeight=\"1\">");
            sb.Append(CeldaTexto("A1", "REPORTE DE VENTAS — CAJA REGISTRADORA", 1));
            for (char col = 'B'; col <= 'G'; col++)
                sb.Append(CeldaVacia($"{col}1", 1));
            sb.AppendLine("</row>");

            // Fila 2: Período
            sb.Append("    <row r=\"2\" ht=\"22\" customHeight=\"1\">");
            sb.Append(CeldaTexto("A2", $"Período: {periodoTexto}   •   Generado: {DateTime.Now:dd/MM/yyyy HH:mm}", 2));
            for (char col = 'B'; col <= 'G'; col++)
                sb.Append(CeldaVacia($"{col}2", 2));
            sb.AppendLine("</row>");

            // Fila 3: Separador
            sb.AppendLine("    <row r=\"3\" ht=\"10\" customHeight=\"1\"/>");

            // Fila 4: Encabezados de tabla
            sb.Append("    <row r=\"4\" ht=\"26\" customHeight=\"1\">");
            sb.Append(CeldaTexto("A4", "Venta #", 4));
            sb.Append(CeldaTexto("B4", "Fecha y Hora", 4));
            sb.Append(CeldaTexto("C4", "Código", 4));
            sb.Append(CeldaTexto("D4", "Producto", 3));
            sb.Append(CeldaTexto("E4", "Cantidad", 4));
            sb.Append(CeldaTexto("F4", "Precio Unitario", 5));
            sb.Append(CeldaTexto("G4", "Subtotal", 5));
            sb.AppendLine("</row>");

            // Filas de datos (con estilo alternado)
            int filaActual = 5;
            for (int i = 0; i < filas.Count; i++)
            {
                var f = filas[i];
                bool zebra = (i % 2 == 1);
                int sTextoIzq = zebra ? 10 : 6;
                int sTextoCen = zebra ? 11 : 7;
                int sEntero = zebra ? 12 : 8;
                int sMoneda = zebra ? 13 : 9;

                sb.Append($"    <row r=\"{filaActual}\" ht=\"22\" customHeight=\"1\">");
                sb.Append(CeldaNumero($"A{filaActual}", f.VentaId, sEntero));
                sb.Append(CeldaTexto($"B{filaActual}", f.Fecha, sTextoCen));
                sb.Append(CeldaTexto($"C{filaActual}", f.Codigo, sTextoCen));
                sb.Append(CeldaTexto($"D{filaActual}", f.Producto, sTextoIzq));
                sb.Append(CeldaNumero($"E{filaActual}", f.Cantidad, sEntero));
                sb.Append(CeldaNumero($"F{filaActual}", f.PrecioUnitario, sMoneda));
                sb.Append(CeldaNumero($"G{filaActual}", f.Subtotal, sMoneda));
                sb.AppendLine("</row>");
                filaActual++;
            }

            int ultimaFilaDatos = Math.Max(4, filaActual - 1);
            int filaCant = filaActual + 1;
            int filaTotal = filaActual + 2;

            // Fila separadora antes del resumen
            sb.AppendLine($"    <row r=\"{filaActual}\" ht=\"12\" customHeight=\"1\"/>");

            // Resumen: Cantidad de ventas
            sb.Append($"    <row r=\"{filaCant}\" ht=\"24\" customHeight=\"1\">");
            sb.Append(CeldaTexto($"E{filaCant}", "Cantidad de ventas:", 14));
            sb.Append(CeldaVacia($"F{filaCant}", 14));
            sb.Append(CeldaNumero($"G{filaCant}", cantidadVentas, 15));
            sb.AppendLine("</row>");

            // Resumen: Total de ventas
            sb.Append($"    <row r=\"{filaTotal}\" ht=\"28\" customHeight=\"1\">");
            sb.Append(CeldaTexto($"E{filaTotal}", "TOTAL DE VENTAS:", 16));
            sb.Append(CeldaVacia($"F{filaTotal}", 16));
            sb.Append(CeldaNumero($"G{filaTotal}", totalVendido, 17));
            sb.AppendLine("</row>");

            sb.AppendLine("  </sheetData>");
            sb.AppendLine($"  <autoFilter ref=\"A4:G{ultimaFilaDatos}\"/>");
            sb.AppendLine("  <mergeCells count=\"4\">");
            sb.AppendLine("    <mergeCell ref=\"A1:G1\"/>");
            sb.AppendLine("    <mergeCell ref=\"A2:G2\"/>");
            sb.AppendLine($"    <mergeCell ref=\"E{filaCant}:F{filaCant}\"/>");
            sb.AppendLine($"    <mergeCell ref=\"E{filaTotal}:F{filaTotal}\"/>");
            sb.AppendLine("  </mergeCells>");
            sb.AppendLine("  <pageSetup orientation=\"landscape\" fitToWidth=\"1\" fitToHeight=\"0\"/>");
            sb.AppendLine("</worksheet>");

            return sb.ToString();
        }
    }
}
