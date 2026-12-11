using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Servicios.Multiidioma;
using Color = System.Drawing.Color;

namespace GUI.Exportacion
{
    public class ExportadorPdf : Exportador
    {
        private static readonly BaseColor VinoOscuro = Convertir(Tema.RosaOscuro);
        private static readonly BaseColor VinoClaro  = Convertir(Tema.RosaPalido);
        private static readonly BaseColor VinoMedio  = Convertir(Tema.RosaTinta);
        private static readonly BaseColor Tinta      = Convertir(Tema.Tinta);
        private static readonly BaseColor Borde      = Convertir(Tema.Borde);

        public ExportadorPdf(string origen)
        {
            _formato = "PDF";
            _origen  = origen;
        }

        public override string Exportar(ReporteExportable reporte, IWin32Window propietario)
        {
            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string T(string k, string fb) => t.ContainsKey(k) ? t[k].Texto : fb;

            if (reporte.EsTabular && (reporte.Datos == null || reporte.Datos.Rows.Count == 0))
            {
                MessageBox.Show(propietario,
                    T("err.pdf.sinDatos", "No hay datos para exportar."),
                    T("lbl.exportarpdf",  "Exportar PDF"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            string ruta;
            using (var dlg = new SaveFileDialog
            {
                Title            = T("lbl.exportarpdf", "Exportar PDF"),
                Filter           = "PDF (*.pdf)|*.pdf",
                FileName         = NombreSeguro(reporte.NombreArchivo ?? reporte.Titulo ?? "Reporte") + ".pdf",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                OverwritePrompt  = true
            })
            {
                if (dlg.ShowDialog(propietario) != DialogResult.OK) return null;
                ruta = dlg.FileName;
            }

            Generar(reporte, ruta, T, _origen);

            try { Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true }); }
            catch (Exception ex) { Trace.TraceWarning("[ExportadorPdf] No se pudo abrir el PDF: " + ex.Message); }
            return ruta;
        }

        static ExportadorPdf() => FijarVersionITextSharp();

        internal static bool FijarVersionITextSharp()
        {
            const BindingFlags Estatico = BindingFlags.Static | BindingFlags.NonPublic;
            var tipo = typeof(iTextSharp.text.Version);
            var cache = tipo.GetField("version", Estatico);
            var fijar = tipo.GetMethod("AtomicSetVersion", Estatico, null, new[] { tipo }, null);
            var texto = tipo.GetField("iTextVersion", BindingFlags.Instance | BindingFlags.NonPublic);
            if (cache == null || fijar == null || texto == null) return false;
            if (cache.GetValue(null) != null) return true;
            var version = (iTextSharp.text.Version)Activator.CreateInstance(tipo, true);
            texto.SetValue(version, (string)texto.GetValue(version) + iTextSharp.text.Version.AGPL);
            fijar.Invoke(null, new object[] { version });
            return true;
        }

        public static void Generar(ReporteExportable reporte, string ruta, Func<string, string, string> T, string origen = null)
        {
            var tamanio = reporte.EsTabular ? PageSize.A4.Rotate() : PageSize.A4;
            string temporal = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(ruta)) ?? ".",
                                           "~" + Path.GetFileNameWithoutExtension(ruta) + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            bool completo = false;
            FileStream fs;
            try { fs = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { throw ErrorAlGuardar(ruta); }
            try
            {
                var doc = new Document(tamanio, 30, 30, 30, 40);
                var writer = PdfWriter.GetInstance(doc, fs);
                writer.PageEvent = new PiePagina(string.Format(
                    T("bit.pdf.pagina.total", "WardrobeFlow {0} · Página {1} de {2}"),
                    VersionAplicacion(), PiePagina.MarcaPagina, PiePagina.MarcaTotal));
                doc.AddTitle(reporte.Titulo ?? "");
                doc.AddCreator("WardrobeFlow");
                doc.AddSubject(origen ?? "");
                doc.Open();

                if (reporte.EsCompuesto)
                    Compuesto(doc, reporte, T);
                else
                {
                    Encabezado(doc, reporte, T);
                    if (reporte.EsTabular) Tabla(doc, reporte);
                    else                   Texto(doc, reporte);
                }

                doc.Close();
                completo = true;
            }
            finally
            {
                fs.Dispose();
                if (!completo) BorrarTemporal(temporal);
            }

            try
            {
                if (File.Exists(ruta)) File.Delete(ruta);
                File.Move(temporal, ruta);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                BorrarTemporal(temporal);
                throw ErrorAlGuardar(ruta);
            }
        }

        private static BE.AppException ErrorAlGuardar(string ruta) =>
            new BE.AppException("err.pdf.enuso",
                "No se pudo guardar el PDF en «{0}»: el archivo está abierto en otro programa o la carpeta no permite escribir. Ciérrelo (o elija otro nombre) y vuelva a intentarlo.",
                ruta);

        private static void BorrarTemporal(string temporal)
        {
            try { if (File.Exists(temporal)) File.Delete(temporal); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { Trace.TraceWarning("[ExportadorPdf] No se pudo borrar el temporal " + temporal + ": " + ex.Message); }
        }

        private static void Encabezado(Document doc, ReporteExportable reporte, Func<string, string, string> T)
        {
            var barra = new PdfPTable(1) { WidthPercentage = 100, SpacingAfter = 4 };
            barra.AddCell(new PdfPCell(new Phrase(reporte.Titulo ?? "", Fuente(Fuentes.TituloNegrita, 13, BaseColor.WHITE)))
            {
                BackgroundColor = VinoOscuro, Border = Rectangle.NO_BORDER,
                PaddingTop = 5, PaddingBottom = 7, PaddingLeft = 6
            });
            doc.Add(barra);

            string sub = $"{T("rpt.txt.generado", "Generado")}: {DateTime.Now:g}";
            if (reporte.EsTabular)
                sub += "   |   " + string.Format(T("msg.bit.registros", "{0} registro(s)"), reporte.Datos.Rows.Count);
            doc.Add(new Paragraph(sub, Fuente(Fuentes.Normal, 8, VinoMedio)) { SpacingAfter = 6 });
        }

        private static void Tabla(Document doc, ReporteExportable reporte)
        {
            DataTable datos = reporte.Datos;
            int nCols = datos.Columns.Count;
            var tabla = new PdfPTable(nCols) { WidthPercentage = 100, HeaderRows = 1 };

            for (int c = 0; c < nCols; c++)
            {
                string nombre = reporte.Encabezados != null && c < reporte.Encabezados.Length
                    ? reporte.Encabezados[c] : datos.Columns[c].ColumnName;
                tabla.AddCell(new PdfPCell(new Phrase(nombre, Fuente(Fuentes.TituloNegrita, 8, BaseColor.WHITE)))
                {
                    BackgroundColor = VinoOscuro, BorderColor = VinoOscuro, Padding = 4
                });
            }

            bool alternar = false;
            foreach (DataRow fila in datos.Rows)
            {
                for (int c = 0; c < nCols; c++)
                    tabla.AddCell(new PdfPCell(new Phrase(fila[c]?.ToString() ?? "", Fuente(Fuentes.Normal, 7.5f, Tinta)))
                    {
                        BackgroundColor = alternar ? VinoClaro : BaseColor.WHITE,
                        BorderColor = Borde, BorderWidth = 0.5f, Padding = 3
                    });
                alternar = !alternar;
            }
            doc.Add(tabla);
        }

        private static void Texto(Document doc, ReporteExportable reporte)
        {
            var fuente = Fuente(Fuentes.Mono, 8.5f, Tinta);
            foreach (string linea in (reporte.TextoPlano ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
                doc.Add(new Paragraph(linea.Length == 0 ? " " : linea, fuente) { Leading = 11.5f });
        }

        private static void Compuesto(Document doc, ReporteExportable reporte, Func<string, string, string> T)
        {
            foreach (var s in reporte.Secciones)
            {
                if (s.PaginaNueva) doc.NewPage();
                if (s.EsPortada)
                {
                    doc.Add(new Paragraph(" ") { SpacingBefore = 120 });
                    doc.Add(new Paragraph(s.Titulo ?? reporte.Titulo ?? "", Fuente(Fuentes.TituloNegrita, 24, VinoOscuro))
                        { Alignment = Element.ALIGN_CENTER, SpacingAfter = 18 });
                    foreach (string p in s.Parrafos)
                        doc.Add(new Paragraph(p, Fuente(Fuentes.Normal, 11, Tinta)) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 4 });
                    doc.Add(new Paragraph($"{T("rpt.txt.generado", "Generado")}: {DateTime.Now:g}", Fuente(Fuentes.Normal, 9, VinoMedio))
                        { Alignment = Element.ALIGN_CENTER, SpacingBefore = 24 });
                    continue;
                }

                if (!string.IsNullOrEmpty(s.Titulo))
                {
                    var barra = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 8, SpacingAfter = 4, KeepTogether = true };
                    barra.AddCell(new PdfPCell(new Phrase(s.Titulo, Fuente(Fuentes.TituloNegrita, 11, BaseColor.WHITE)))
                    {
                        BackgroundColor = VinoOscuro, Border = Rectangle.NO_BORDER, PaddingTop = 3, PaddingBottom = 5, PaddingLeft = 6
                    });
                    doc.Add(barra);
                }
                foreach (string p in s.Parrafos)
                    doc.Add(new Paragraph(p, Fuente(Fuentes.Normal, 9, Tinta)) { SpacingAfter = 3 });

                if (s.Tabla != null && s.Tabla.Rows.Count > 0)
                {
                    int nCols = s.Tabla.Columns.Count;
                    var tabla = new PdfPTable(nCols) { WidthPercentage = 100, HeaderRows = 1, SpacingBefore = 4, SpacingAfter = 6 };
                    for (int c = 0; c < nCols; c++)
                        tabla.AddCell(new PdfPCell(new Phrase(s.Encabezados != null && c < s.Encabezados.Length ? s.Encabezados[c] : s.Tabla.Columns[c].ColumnName,
                            Fuente(Fuentes.TituloNegrita, 7.5f, BaseColor.WHITE))) { BackgroundColor = VinoMedio, BorderColor = VinoMedio, Padding = 3 });
                    bool alternar = false;
                    foreach (DataRow fila in s.Tabla.Rows)
                    {
                        for (int c = 0; c < nCols; c++)
                            tabla.AddCell(new PdfPCell(new Phrase(fila[c]?.ToString() ?? "", Fuente(Fuentes.Normal, 7, Tinta)))
                            {
                                BackgroundColor = alternar ? VinoClaro : BaseColor.WHITE, BorderColor = Borde, BorderWidth = 0.5f, Padding = 2.5f
                            });
                        alternar = !alternar;
                    }
                    doc.Add(tabla);
                }

                if (s.Imagen != null && s.Imagen.Length > 0)
                {
                    var imagen = Image.GetInstance(s.Imagen);
                    float ancho = doc.PageSize.Width - doc.LeftMargin - doc.RightMargin;
                    imagen.ScaleToFit(ancho, 300f);
                    imagen.Alignment = Element.ALIGN_CENTER;
                    imagen.SpacingAfter = 6;
                    doc.Add(imagen);
                }
            }
        }

        internal static string VersionAplicacion()
        {
            var v = typeof(ExportadorPdf).Assembly.GetName().Version;
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }

        private sealed class PiePagina : PdfPageEventHelper
        {
            public const string MarcaPagina = "{1}";
            public const string MarcaTotal  = "{2}";
            private const float Tamanio = 8f;
            private const float Descenso = 4f;

            private readonly string _formato;
            private readonly string _sufijo;
            private PdfTemplate _total;
            private int _ultimaPagina;

            public PiePagina(string formato)
            {
                _formato = formato;
                int corte = formato.IndexOf(MarcaTotal, StringComparison.Ordinal);
                _sufijo = corte < 0 ? string.Empty : formato.Substring(corte + MarcaTotal.Length);
            }

            public override void OnOpenDocument(PdfWriter writer, Document document)
            {
                float ancho = Base(Fuentes.Normal).GetWidthPoint("99999" + _sufijo, Tamanio) + Tamanio;
                _total = writer.DirectContent.CreateTemplate(ancho, Tamanio + 2 * Descenso);
            }

            public override void OnEndPage(PdfWriter writer, Document document)
            {
                _ultimaPagina = writer.PageNumber;
                var cb = writer.DirectContent;
                float y = document.BottomMargin - 14;
                cb.SetColorStroke(VinoOscuro);
                cb.SetLineWidth(1f);
                cb.MoveTo(document.LeftMargin, y + 10);
                cb.LineTo(document.PageSize.Width - document.RightMargin, y + 10);
                cb.Stroke();

                var fuente = Fuente(Fuentes.Normal, Tamanio, VinoMedio);
                string texto = _formato.Replace(MarcaPagina, writer.PageNumber.ToString());
                int corte = texto.IndexOf(MarcaTotal, StringComparison.Ordinal);
                string antes = corte < 0 ? texto : texto.Substring(0, corte);
                ColumnText.ShowTextAligned(cb, Element.ALIGN_LEFT, new Phrase(antes, fuente), document.LeftMargin, y, 0);
                if (corte < 0 || _total == null) return;

                float x = document.LeftMargin + fuente.BaseFont.GetWidthPoint(antes, Tamanio);
                cb.AddTemplate(_total, x, y - Descenso);
            }

            public override void OnCloseDocument(PdfWriter writer, Document document)
            {
                if (_total == null) return;
                string total = _ultimaPagina.ToString();
                ColumnText.ShowTextAligned(_total, Element.ALIGN_LEFT,
                    new Phrase(total + _sufijo.Replace(MarcaPagina, total), Fuente(Fuentes.Normal, Tamanio, VinoMedio)),
                    0, Descenso, 0);
            }
        }

        private enum Fuentes { Normal, TituloNegrita, Mono }

        private static Font Fuente(Fuentes tipo, float tamanio, BaseColor color) =>
            new Font(Base(tipo), tamanio, Font.NORMAL, color);

        private static BaseFont _normal, _negrita, _mono;

        private static BaseFont Base(Fuentes tipo)
        {
            switch (tipo)
            {
                case Fuentes.TituloNegrita: return _negrita ?? (_negrita = Cargar("segoeuib.ttf", "arialbd.ttf"));
                case Fuentes.Mono:          return _mono    ?? (_mono    = Cargar("consola.ttf", "cour.ttf"));
                default:                    return _normal  ?? (_normal  = Cargar("segoeui.ttf", "arial.ttf"));
            }
        }

        private static BaseFont Cargar(params string[] archivos)
        {
            string carpeta = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            foreach (string a in archivos)
            {
                string ruta = Path.Combine(carpeta, a);
                if (File.Exists(ruta))
                    return BaseFont.CreateFont(ruta, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            }
            return BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
        }

        private static BaseColor Convertir(Color c) => new BaseColor(c.R, c.G, c.B);

        private static string NombreSeguro(string nombre)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) nombre = nombre.Replace(c, '_');
            return nombre.Trim();
        }
    }
}
