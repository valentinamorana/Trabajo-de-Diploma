using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Servicios.Multiidioma;
using Docs = GUI.Exportacion.DocumentosPromocion;

namespace GUI
{
    public partial class SugerirPromocionForm : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.ISugerenciaPromocionService sugerenciaBLL = new BLL.SugerenciaPromocion();
        private readonly BLL.Interfaces.IPlanSuscripcionService planBLL = new BLL.PlanSuscripcion();
        private readonly BLL.AnalisisPromociones analisisBLL = new BLL.AnalisisPromociones();

        private List<BE.PlanSuscripcion> _planes = new List<BE.PlanSuscripcion>();
        private List<BE.SugerenciaPromocion> _sugerencias = new List<BE.SugerenciaPromocion>();

        private BE.OrigenMetrica _origen = BE.OrigenMetrica.Manual;

        private Action _precarga;

        public int? UltimaSugerenciaRegistrada { get; private set; }

        public void Precargar(int? idPlan, BE.TipoDescuento tipo, decimal ingresoEnRiesgo, decimal tasaRetencion,
                              string motivo, BE.OrigenMetrica origen)
        {
            _precarga = () =>
            {
                if (idPlan.HasValue && _planes.Exists(p => p.IdPlan == idPlan.Value)) cmbPlan.SelectedValue = idPlan.Value;
                cmbTipoDescuento.SelectedItem = tipo;
                numIngresoEnRiesgo.Value = Math.Min(numIngresoEnRiesgo.Maximum, Math.Max(numIngresoEnRiesgo.Minimum, Math.Round(ingresoEnRiesgo, 2)));
                numTasaRetencion.Value = Math.Min(numTasaRetencion.Maximum, Math.Max(numTasaRetencion.Minimum, Math.Round(tasaRetencion, 2)));
                string texto = motivo ?? string.Empty;
                txtMotivo.Text = texto.Length > 500 ? texto.Substring(0, 499) + "…" : texto;
                _origen = origen;
                MostrarOrigen();
            };
        }

        public SugerirPromocionForm()
        {
            InitializeComponent();
            GUI.Estilos.EstiloFormulario.Grilla(dgvSugerencias);
            btnEnviar.BackColor = Tema.Exito;
            btnAnalizar.BackColor = Tema.RosaPrimario;
            btnImprimirSugerencia.BackColor = Tema.RosaOscuro;
            lblOrigen.ForeColor = Tema.TextoMuted;
            lblSugerenciasTitulo.ForeColor = Tema.Tinta;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            CargarSugerencias();
        }

        private void Traducir(Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            foreach (Control c in Controls)
                if (c.Tag != null && t.ContainsKey(c.Tag.ToString()))
                    c.Text = t[c.Tag.ToString()].Texto;
            MostrarOrigen();
            TraducirHeaders();
            CargarPeriodos();
        }

        private sealed class PeriodoItem
        {
            public int Dias { get; set; }
            public string Texto { get; set; }
            public override string ToString() => Texto;
        }

        private void CargarPeriodos()
        {
            int elegido = (cmbPeriodo.SelectedItem as PeriodoItem)?.Dias ?? BLL.AnalisisPromociones.DiasPeriodoPorDefecto;
            cmbPeriodo.Items.Clear();
            foreach (int dias in new[] { 30, 90, 180, 365 })
            {
                var item = new PeriodoItem { Dias = dias, Texto = Tr("promocion.periodo." + dias, dias == 365 ? "Último año" : $"Últimos {dias} días") };
                cmbPeriodo.Items.Add(item);
                if (dias == elegido) cmbPeriodo.SelectedItem = item;
            }
        }

        private void MostrarOrigen()
        {
            lblOrigen.Text = Tr("promocion.origenactual", "Origen de la sugerencia: {0}", new object[] { Docs.Origen(_origen) });
            ActualizarBeneficio(this, EventArgs.Empty);
        }

        private void ActualizarBeneficio(object sender, EventArgs e)
        {
            decimal beneficio = BE.SugerenciaPromocion.CalcularBeneficio(numIngresoEnRiesgo.Value, numTasaRetencion.Value);
            lblBeneficioCalculado.Text = $"{Tr("promocion.beneficioestimado", "Beneficio est.:")} {beneficio:C2}";
        }

        private void TraducirHeaders()
        {
            void RH(string col, string clave, string fb)
            {
                if (dgvSugerencias.Columns.Contains(col)) dgvSugerencias.Columns[col].HeaderText = Tr(clave, fb);
            }
            RH("ID", "col.promo.id", "ID");
            RH("Fecha", "col.promo.fecha", "Fecha");
            RH("Aplica a", "col.promo.aplicaa", "Aplica a");
            RH("Origen", "col.promo.origen", "Origen");
            RH("Beneficio Est.", "col.promo.beneficioest", "Beneficio Est.");
            RH("Retención %", "col.promo.tasaretencion", "Retención %");
            RH("Estado", "col.promo.estado", "Estado");
        }

        private void SugerirPromocionForm_Load(object sender, EventArgs e)
        {
            try
            {
                _planes = planBLL.ObtenerActivos();
                cmbPlan.DataSource = _planes;
                cmbPlan.DisplayMember = nameof(BE.PlanSuscripcion.Nombre);
                cmbPlan.ValueMember = nameof(BE.PlanSuscripcion.IdPlan);
                cmbTipoDescuento.DataSource = Enum.GetValues(typeof(BE.TipoDescuento));
                cmbTipoDescuento.FormattingEnabled = true;
                cmbTipoDescuento.Format -= FormatearTipo;
                cmbTipoDescuento.Format += FormatearTipo;
            }
            catch (Exception ex) { MostrarError(ex); }
            CargarSugerencias();
            try { _precarga?.Invoke(); }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnAnalizar_Click(object sender, EventArgs e)
        {
            BE.ReporteMetricas reporte;
            int dias = (cmbPeriodo.SelectedItem as PeriodoItem)?.Dias ?? BLL.AnalisisPromociones.DiasPeriodoPorDefecto;
            try { reporte = analisisBLL.AnalizarMetricas(this.Text, DateTime.Today.AddDays(-dias), DateTime.Today); }
            catch (Exception ex) { MostrarError(ex); return; }

            var elegida = MostrarReporte(reporte, analisisBLL.HayOportunidad(reporte));
            if (!analisisBLL.HayOportunidad(reporte))
            {
                MostrarOk(Tr("msg.sugerencia.sinanalisis",
                    "El reporte de abandono no detecta planes para sugerir por ahora."));
                return;
            }
            if (elegida == null) return;

            cmbPlan.SelectedValue = elegida.IdPlan;
            cmbTipoDescuento.SelectedItem = elegida.TipoSugerido;
            numIngresoEnRiesgo.Value = Math.Min(numIngresoEnRiesgo.Maximum, elegida.IngresoMensualEnRiesgo);
            numTasaRetencion.Value = Math.Min(numTasaRetencion.Maximum, Math.Max(numTasaRetencion.Minimum, elegida.TasaRetencion));
            txtMotivo.Text = elegida.ClaveMotivo != null
                ? Tr(elegida.ClaveMotivo, elegida.Motivo, elegida.ArgsMotivo)
                : elegida.Motivo;
            _origen = elegida.Origen;
            MostrarOrigen();
        }

        private BE.CandidataSugerencia MostrarReporte(BE.ReporteMetricas reporte, bool hayOportunidad)
        {
            using (var dlg = new ReporteMetricasDialog())
            {
                dlg.Configurar(Tr("doc.promo.reporte.titulo", "Reporte de métricas"), Docs.ReporteMetricas(reporte).TextoPlano,
                               reporte.Oportunidades, hayOportunidad,
                               c => $"[{Docs.Origen(c.Origen)}] {Docs.AplicaA(c.IdPlan, c.NombrePlan)}: {c.BeneficioEstimado:C2}",
                               Tr("promocion.desdeanalisis.usar", "Usar esta idea"),
                               Tr("promocion.btn.imprimirreporte", "Imprimir reporte"), Tr("btn.cerrar", "Cerrar"));
                dlg.Imprimir += (s, ev) =>
                {
                    try { Docs.Imprimir(Docs.ReporteMetricas(reporte), dlg); }
                    catch (Exception ex) { MostrarError(ex); }
                };
                return dlg.ShowDialog(this) == DialogResult.OK ? dlg.OportunidadElegida : null;
            }
        }

        private void BtnEnviar_Click(object sender, EventArgs e)
        {
            int id;
            try
            {
                int idPlan = cmbPlan.SelectedValue is int elegido ? elegido : 0;
                var tipo = (BE.TipoDescuento)cmbTipoDescuento.SelectedItem;

                id = sugerenciaBLL.RegistrarSugerencia(this.Text, _origen, idPlan, txtMotivo.Text,
                                                      tipo, numIngresoEnRiesgo.Value, numTasaRetencion.Value);
                UltimaSugerenciaRegistrada = id;
                MostrarOk(Tr("msg.sugerencia.enviada", "Sugerencia #{0} enviada a Administración.", new object[] { id }));
                txtMotivo.Clear();
                _origen = BE.OrigenMetrica.Manual;
                MostrarOrigen();
                CargarSugerencias();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void CargarSugerencias()
        {
            try
            {
                _sugerencias = sugerenciaBLL.ObtenerTodas();
                var tabla = new DataTable();
                tabla.Columns.Add("ID", typeof(int));
                tabla.Columns.Add("Fecha", typeof(string));
                tabla.Columns.Add("Aplica a", typeof(string));
                tabla.Columns.Add("Origen", typeof(string));
                tabla.Columns.Add("Beneficio Est.", typeof(decimal));
                tabla.Columns.Add("Retención %", typeof(decimal));
                tabla.Columns.Add("Estado", typeof(string));
                foreach (var s in _sugerencias)
                    tabla.Rows.Add(s.IdSugerencia, s.FechaAlta.ToString("d"),
                        Docs.AplicaA(s.IdPlan, s.NombrePlan), Docs.Origen(s.OrigenMetrica),
                        s.BeneficioEstimado, s.TasaRetencion, Docs.EstadoSugerencia(s.Estado));
                dgvSugerencias.DataSource = tabla;
                if (dgvSugerencias.Columns.Contains("ID")) dgvSugerencias.Columns["ID"].Width = 44;
                TraducirHeaders();
                dgvSugerencias.ClearSelection();
                btnImprimirSugerencia.Enabled = false;
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private BE.SugerenciaPromocion ObtenerSugerenciaSeleccionada()
        {
            if (dgvSugerencias.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(dgvSugerencias.SelectedRows[0].Cells["ID"].Value);
            return _sugerencias.Find(s => s.IdSugerencia == id);
        }

        private void DgvSugerencias_SelectionChanged(object sender, EventArgs e)
            => btnImprimirSugerencia.Enabled = ObtenerSugerenciaSeleccionada() != null;

        private void BtnImprimirSugerencia_Click(object sender, EventArgs e)
        {
            var s = ObtenerSugerenciaSeleccionada();
            if (s != null) Imprimir(s);
        }

        private void Imprimir(BE.SugerenciaPromocion s)
        {
            try { Docs.Imprimir(s.EstaDescartada() ? Docs.ConstanciaDescarteSugerencia(s) : Docs.Sugerencia(s), this); }
            catch (Exception ex) { MostrarError(ex); }
        }

        private static void FormatearTipo(object sender, ListControlConvertEventArgs e)
        {
            if (e.ListItem is BE.TipoDescuento t) e.Value = Exportacion.DocumentosPromocion.Tipo(t);
        }
    }
}
