using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using GUI.Analitica;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class ReporteNegocioForm : FormBase, IIdiomaObserver
    {
        private static readonly Dictionary<BE.ReporteAnalitica, Func<VistaReporteAnalitica>> Vistas =
            new Dictionary<BE.ReporteAnalitica, Func<VistaReporteAnalitica>>
            {
                [BE.ReporteAnalitica.AnalisisAbandono]     = () => new VistaAbandono(),
                [BE.ReporteAnalitica.VentasVendedor]       = () => new VistaVentasVendedor(),
                [BE.ReporteAnalitica.RotacionPrendas]      = () => new VistaRotacion(),
                [BE.ReporteAnalitica.TiemposMantenimiento] = () => new VistaMantenimiento(),
                [BE.ReporteAnalitica.EscasezStock]         = () => new VistaEscasez(),
                [BE.ReporteAnalitica.RecomendacionPrendas] = () => new VistaRecomendacion(),
            };

        private readonly VistaReporteAnalitica _vista;

        public BE.ReporteAnalitica Reporte { get; }

        protected override Label MensajeLabel => lblResultado;

        public ReporteNegocioForm(BE.ReporteAnalitica reporte)
        {
            InitializeComponent();
            Estilos.EstiloFormulario.BotonPrimario(btnGenerar);
            Estilos.EstiloFormulario.BotonSecundario(btnExportarPdf);
            Estilos.EstiloFormulario.BotonSecundario(btnExportarCsv);
            Estilos.EstiloFormulario.Grilla(dgv);
            btnExportarPdf.Enabled = btnExportarCsv.Enabled = false;

            Reporte = reporte;
            _vista = Vistas[reporte]();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var filtros = _vista.Filtros;
            if (filtros != null) pnlFiltros.Controls.Add(filtros);
            Traducir(GestorIdioma.IdiomaActual);

            try { _vista.AsegurarCargada(); }
            catch (Exception ex) { MostrarError(ex); }
        }

        public void UpdateLanguage(Idioma idioma) => Traducir(idioma);

        private void Traducir(Idioma idioma)
        {
            this.Text           = _vista.Titulo;
            lblTitulo.Text      = _vista.Titulo;
            btnGenerar.Text     = Tr("abandono.generar", "Generar");
            btnExportarPdf.Text = Tr("bit.menu.exportarpdf", "Exportar a PDF");
            btnExportarCsv.Text = Tr("rpt.menu.guardarcsv", "Guardar como .CSV");

            if (_vista.FiltrosCreados) _vista.Traducir();

            var encabezados = _vista.Encabezados;
            if (dgv.Columns.Count == encabezados.Length)
                for (int i = 0; i < encabezados.Length; i++)
                    dgv.Columns[i].HeaderText = encabezados[i];
        }

        private void BtnGenerar_Click(object sender, EventArgs e)
        {
            try
            {
                if (_vista.AsegurarCargada())
                {
                    lblResultado.ForeColor = System.Drawing.Color.DimGray;
                    lblResultado.Text = Tr("analitica.filtroscargados", "Se cargaron los filtros del reporte: revíselos y pulse Generar.");
                    return;
                }
                var resultado = _vista.Generar();
                if (resultado == null)
                {
                    dgv.DataSource = null;
                    btnExportarPdf.Enabled = btnExportarCsv.Enabled = false;
                    lblResultado.ForeColor = System.Drawing.Color.DimGray;
                    lblResultado.Text = Tr("analitica.faltafiltro", "Falta elegir un filtro del reporte, o no hay opciones para elegir (por ejemplo, no hay clientes).");
                    return;
                }

                var encabezados = _vista.Encabezados;
                dgv.DataSource = resultado.Tabla;
                for (int i = 0; i < encabezados.Length && i < dgv.Columns.Count; i++)
                    dgv.Columns[i].HeaderText = encabezados[i];
                btnExportarPdf.Enabled = btnExportarCsv.Enabled = resultado.Cantidad > 0;

                lblResultado.ForeColor = resultado.ColorMensaje;
                lblResultado.Text = resultado.Mensaje;
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnExportarPdf_Click(object sender, EventArgs e) => Exportar("pdf");

        private void BtnExportarCsv_Click(object sender, EventArgs e) => Exportar("csv");

        private void Exportar(string formato)
        {
            var datos = dgv.DataSource as DataTable;
            if (datos == null || datos.Rows.Count == 0)
            {
                MessageBox.Show(
                    Tr("err.pdf.sinDatos", "No hay datos para exportar."),
                    _vista.Titulo,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var reporte = new Exportacion.ReporteExportable
            {
                Titulo = _vista.Titulo,
                NombreArchivo = _vista.NombreArchivo,
                Encabezados = _vista.Encabezados,
                Datos = datos
            };

            Exportacion.GeneradorReporte generador = _vista.CrearGenerador();
            generador.Exportar(formato, reporte, this);
        }
    }
}
