using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class MantenimientoHistorialForm : FormBase, IIdiomaObserver
    {
        private readonly BE.Prenda              _prenda;
        private readonly BLL.Interfaces.IPrendaService  _prendaBLL;
        private Idioma                          _idioma = GestorIdioma.IdiomaActual;

        public MantenimientoHistorialForm(BE.Prenda prenda, BLL.Interfaces.IPrendaService prendaBLL)
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvHistorial);
            _prenda    = prenda;
            _prendaBLL = prendaBLL;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            AplicarIdioma(_idioma);
            CargarHistorial();
        }

        public void UpdateLanguage(Idioma idioma)
        {
            AplicarIdioma(idioma);
            CargarHistorial();
        }

        private void AplicarIdioma(Idioma idioma)
        {
            _idioma = idioma;
            this.Text      = Tr("frm.mantenimiento", "Historial de Mantenimiento");
            lblTitulo.Text = $"{Tr("frm.mantenimiento", "Historial de Mantenimiento")}: {_prenda.Nombre}";
            btnCerrar.Text = Tr("btn.mant.cerrar", "Cerrar");

            TraducirHeadersGrilla();
        }

        private void TraducirHeadersGrilla()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            void RH(string col, string key, string fb)
            {
                if (dgvHistorial.Columns.Contains(col))
                    dgvHistorial.Columns[col].HeaderText = t.ContainsKey(key) ? t[key].Texto : fb;
            }
            RH("Entrada",  "col.mant.entrada",  "Entrada");
            RH("Salida",   "col.mant.salida",   "Salida");
            RH("Duracion", "col.mant.duracion", "Duración (días)");
            RH("Origen",   "col.mant.origen",   "Origen");
            RH("Actor",    "col.mant.actor",    "Responsable");
            RH("Estado",   "col.mant.estado",   "Estado");
        }

        private void CargarHistorial()
        {
            try
            {
                var registros = _prendaBLL.ObtenerHistorialMantenimiento(_prenda.IdPrenda);

                if (registros == null || registros.Count == 0)
                {
                    lblSinRegistros.Text    = Tr("msg.mant.sinregistros", "Esta prenda no tiene historial de mantenimiento.");
                    lblSinRegistros.Visible = true;
                    dgvHistorial.Visible    = false;
                    return;
                }

                lblSinRegistros.Visible = false;
                dgvHistorial.Visible    = true;

                string abierto  = Tr("mant.abierto",  "En limpieza");
                string cerrado  = Tr("mant.cerrado",  "Finalizado");
                string sinFecha = "-";
                string origenDevolucion = Tr("mant.origen.devolucion", "Devolución de pedido");
                string origenManual     = Tr("mant.origen.manual",     "Manual");

                var tabla = new DataTable();
                tabla.Columns.Add("Entrada",  typeof(string));
                tabla.Columns.Add("Salida",   typeof(string));
                tabla.Columns.Add("Duracion", typeof(string));
                tabla.Columns.Add("Origen",   typeof(string));
                tabla.Columns.Add("Actor",    typeof(string));
                tabla.Columns.Add("Estado",   typeof(string));

                foreach (var r in registros)
                {
                    tabla.Rows.Add(
                        r.FechaEntrada.ToString("g"),
                        r.FechaSalida.HasValue ? r.FechaSalida.Value.ToString("g") : sinFecha,
                        r.DuracionDias.HasValue ? r.DuracionDias.Value.ToString() : "-",
                        r.VieneDeDevolucion ? origenDevolucion : origenManual,
                        r.Actor ?? "-",
                        r.EstaAbierto ? abierto : cerrado);
                }

                dgvHistorial.DataSource = tabla;
                TraducirHeadersGrilla();

                foreach (DataGridViewRow row in dgvHistorial.Rows)
                {
                    if (row.Cells["Estado"].Value?.ToString() == abierto)
                        row.DefaultCellStyle.ForeColor = Tema.Alerta;
                }
            }
            catch (Exception ex)
            {
                var tErr = Traductor.ObtenerTraducciones(_idioma);
                string fmtErr = tErr.ContainsKey("err.mant.cargar")
                    ? tErr["err.mant.cargar"].Texto
                    : "Error al cargar historial: {0}";
                string msg = MensajeDeError(ex);
                lblSinRegistros.Text    = string.Format(fmtErr, msg);
                lblSinRegistros.Visible = true;
                dgvHistorial.Visible    = false;
            }
        }

        private void BtnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
