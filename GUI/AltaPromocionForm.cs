using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class AltaPromocionForm : FormBase, IIdiomaObserver
    {
        protected override System.Windows.Forms.Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.IPromocionService promocionBLL = new BLL.Promocion();
        private readonly BLL.Interfaces.IPlanSuscripcionService planBLL = new BLL.PlanSuscripcion();

        private readonly BE.SugerenciaPromocion _sugerenciaOrigen;
        private readonly BE.Promocion _reformular;
        private List<BE.PlanSuscripcion> _planes = new List<BE.PlanSuscripcion>();

        public int IdPromocionCreada { get; private set; }

        public AltaPromocionForm(BE.SugerenciaPromocion sugerenciaOrigen = null, BE.Promocion promocionAReformular = null)
        {
            InitializeComponent();
            _sugerenciaOrigen = sugerenciaOrigen;
            _reformular = promocionAReformular;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
        }

        private void Traducir(Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(lblNombre,           t);
            Aplicar(lblDescripcion,      t);
            Aplicar(lblPlan,             t);
            Aplicar(lblTipoDescuento,    t);
            Aplicar(lblValor,            t);
            Aplicar(lblInicio,           t);
            Aplicar(lblFin,              t);
            Aplicar(lblMargenEstimado,   t);
            Aplicar(lblImpactoEconomico, t);
            Aplicar(btnConfirmar,        t);
            Aplicar(btnCancelar,         t);
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void SeleccionarPlan(int idPlan, string nombrePlan)
        {
            if (!_planes.Exists(p => p.IdPlan == idPlan))
            {
                _planes.Add(new BE.PlanSuscripcion { IdPlan = idPlan, Nombre = nombrePlan ?? "#" + idPlan });
                cmbPlan.DataSource = null;
                cmbPlan.DataSource = _planes;
                cmbPlan.DisplayMember = nameof(BE.PlanSuscripcion.Nombre);
                cmbPlan.ValueMember = nameof(BE.PlanSuscripcion.IdPlan);
            }
            cmbPlan.SelectedValue = idPlan;
        }

        private void AltaPromocionForm_Load(object sender, EventArgs e)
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
                dtpInicio.Value = DateTime.Today;
                dtpFin.Value = DateTime.Today.AddMonths(1);

                if (_reformular != null)
                {
                    lblSugerencia.Text = Tr("promo.reformular", "Reformulando la promoción #{0}. Observación de Contabilidad: {1}",
                        new object[] { _reformular.IdPromocion, _reformular.Observacion ?? "-" });
                    SeleccionarPlan(_reformular.IdPlan, _reformular.NombrePlan);
                    cmbPlan.Enabled = false;
                    txtNombre.Text = _reformular.Nombre;
                    txtDescripcion.Text = _reformular.Descripcion;
                    cmbTipoDescuento.SelectedItem = _reformular.TipoDescuento;
                    numValor.Value = Math.Min(numValor.Maximum, _reformular.Valor);
                    dtpInicio.Value = _reformular.FechaInicio < dtpInicio.MinDate ? dtpInicio.MinDate : _reformular.FechaInicio;
                    dtpFin.Value = _reformular.FechaFin < dtpFin.MinDate ? dtpFin.MinDate : _reformular.FechaFin;
                    numMargenEstimado.Value = Math.Min(numMargenEstimado.Maximum, Math.Max(numMargenEstimado.Minimum, _reformular.MargenEstimado));
                    txtImpactoEconomico.Text = _reformular.ImpactoEconomico;
                }
                else if (_sugerenciaOrigen != null)
                {
                    lblSugerencia.Text = Tr("promo.sugerenciaorigen", "A partir de la sugerencia #{0}: {1}",
                        new object[] { _sugerenciaOrigen.IdSugerencia, _sugerenciaOrigen.Motivo });
                    if (_sugerenciaOrigen.AplicaAPlan())
                        SeleccionarPlan(_sugerenciaOrigen.IdPlan.Value, _sugerenciaOrigen.NombrePlan);
                    cmbPlan.Enabled = false;
                    cmbTipoDescuento.SelectedItem = _sugerenciaOrigen.TipoDescuentoSugerido;
                    decimal? precioPlan = _sugerenciaOrigen.AplicaAPlan()
                        ? _planes.Find(p => p.IdPlan == _sugerenciaOrigen.IdPlan.Value)?.Precio
                        : null;
                    numValor.Value = Math.Max(numValor.Minimum,
                        Math.Min(numValor.Maximum, _sugerenciaOrigen.ValorInicialPromocion(precioPlan)));
                }
                else
                {
                    lblSugerencia.Text = Tr("promo.altamanual", "Alta manual (sin sugerencia de Gerencia).");
                }
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnConfirmar_Click(object sender, EventArgs e)
        {
            var tipo = (BE.TipoDescuento)cmbTipoDescuento.SelectedItem;

            try
            {
                if (_reformular != null)
                {
                    _reformular.Nombre = txtNombre.Text;
                    _reformular.Descripcion = txtDescripcion.Text;
                    _reformular.TipoDescuento = tipo;
                    _reformular.Valor = numValor.Value;
                    _reformular.FechaInicio = dtpInicio.Value;
                    _reformular.FechaFin = dtpFin.Value;
                    _reformular.MargenEstimado = numMargenEstimado.Value;
                    _reformular.ImpactoEconomico = txtImpactoEconomico.Text;
                    promocionBLL.Reformular(this.Text, _reformular);
                    IdPromocionCreada = _reformular.IdPromocion;
                }
                else if (_sugerenciaOrigen != null)
                {
                    IdPromocionCreada = promocionBLL.CrearDesdeSugerencia(this.Text, _sugerenciaOrigen.IdSugerencia,
                        txtNombre.Text, txtDescripcion.Text, tipo, numValor.Value,
                        dtpInicio.Value, dtpFin.Value, numMargenEstimado.Value, txtImpactoEconomico.Text);
                }
                else
                {
                    IdPromocionCreada = promocionBLL.CrearManual(this.Text, txtNombre.Text, txtDescripcion.Text,
                        tipo, numValor.Value, dtpInicio.Value, dtpFin.Value, PlanElegido(),
                        numMargenEstimado.Value, txtImpactoEconomico.Text);
                }

                var tOk = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
                MostrarOk(string.Format(
                    tOk.ContainsKey("msg.promo.creada") ? tOk["msg.promo.creada"].Texto : "Promoción #{0} registrada, pendiente de revisión contable.",
                    IdPromocionCreada));
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private int PlanElegido() => cmbPlan.SelectedValue is int id ? id : 0;

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private static void FormatearTipo(object sender, ListControlConvertEventArgs e)
        {
            if (e.ListItem is BE.TipoDescuento t) e.Value = Exportacion.DocumentosPromocion.Tipo(t);
        }
    }
}
