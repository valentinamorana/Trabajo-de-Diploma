using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class CobroSuscripcionForm : FormBase, IIdiomaObserver
    {
        private readonly BLL.Interfaces.IClienteService _bllCliente = new BLL.Cliente();
        private readonly BLL.Interfaces.ICobroService    _bllCobro  = new BLL.Cobro();

        protected override Label MensajeLabel => lblResultado;

        public CobroSuscripcionForm()
        {
            InitializeComponent();
            cmbModalidad.Items.AddRange(Enum.GetValues(typeof(BE.Builders.ModalidadCobro)).Cast<object>().ToArray());
            cmbModalidad.FormattingEnabled = true;
            cmbModalidad.Format += (s, e) =>
            {
                if (e.ListItem is BE.Builders.ModalidadCobro m) e.Value = Exportacion.DocumentosContratacion.Modalidad(m);
            };
            cmbModalidad.SelectedIndex = 0;
            Estilos.EstiloFormulario.BotonPrimario(btnProcesar);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
            CargarMediosPago();
            CargarClientes();
        }

        private void CargarMediosPago()
        {
            try
            {
                cmbMedioPago.Items.Clear();
                foreach (var m in _bllCobro.ObtenerMediosPago()) cmbMedioPago.Items.Add(m);
                cmbMedioPago.SelectedIndex = -1;
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        public void UpdateLanguage(Idioma idioma) => Traducir(idioma);

        private void Traducir(Idioma idioma)
        {
            this.Text          = Tr("cobro.titulo", "Cobro de Suscripción");
            lblTitulo.Text     = Tr("cobro.titulo", "Cobro de Suscripción");
            lblCliente.Text    = Tr("cobro.cliente", "Cliente:");
            grpDecision.Text   = Tr("cobro.decision", "Resultado del cobro");
            rbCobrado.Text     = Tr("cobro.cobrado", "Cobrado");
            rbPagoFallido.Text = Tr("cobro.pagofallido", "Pago fallido");
            lblModalidad.Text  = Tr("cobro.modalidad", "Modalidad de cobro:");
            lblMedioPago.Text  = Tr("contratacion.mediopago", "Medio de pago:");
            btnProcesar.Text   = Tr("cobro.procesar", "Procesar");
            Estilos.EstiloFormulario.AlinearFilas((lblCliente, cmbCliente), (lblModalidad, cmbModalidad), (lblMedioPago, cmbMedioPago));
        }

        private void CmbCliente_SelectedIndexChanged(object sender, EventArgs e) => MostrarEstadoActual();

        private void RbCobrado_CheckedChanged(object sender, EventArgs e) =>
            cmbModalidad.Enabled = cmbMedioPago.Enabled = rbCobrado.Checked;

        private void CargarClientes()
        {
            try
            {
                cmbCliente.Items.Clear();
                foreach (var c in _bllCobro.ObtenerElegibles())
                    cmbCliente.Items.Add(new ClienteItem(c));
                btnProcesar.Enabled = cmbCliente.Items.Count > 0;
                if (cmbCliente.Items.Count > 0) cmbCliente.SelectedIndex = 0;
                else lblEstadoActual.Text = Tr("cobro.sinelegibles", "No hay clientes con un cobro pendiente de procesar.");
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void MostrarEstadoActual()
        {
            if (!(cmbCliente.SelectedItem is ClienteItem item)) { lblEstadoActual.Text = string.Empty; return; }
            var c = item.Cliente;

            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string Tr(string clave, string fallback, object[] args = null) => Traductor.Resolver(clave, fallback, args, t);

            string vencimiento = c.FechaVencimiento.HasValue ? c.FechaVencimiento.Value.ToString("d") : Tr("susc.sinfecha", "sin fecha");
            string estadoPago = c.EstaSuspendidoPorPago ? Tr("cobro.estado.suspendido", "SUSPENDIDO por falta de pago")
                               : c.EstaEnGracia          ? Tr("cobro.estado.engracia", "en gracia hasta {0:d}", new object[] { c.FechaLimiteGracia })
                                                          : Tr("cobro.estado.aldia", "al día");
            lblEstadoActual.Text = Tr("cobro.estado.resumen", "Plan: {0}; Vencimiento: {1}\nEstado de pago: {2}",
                new object[] { c.NombrePlan ?? Tr("susc.sinplan", "sin plan"), vencimiento, estadoPago });

            MostrarTotal();
        }

        private void CmbModalidad_SelectedIndexChanged(object sender, EventArgs e) => MostrarTotal();

        private void MostrarTotal()
        {
            lblTotal.Text = string.Empty;
            if (!(cmbCliente.SelectedItem is ClienteItem item) || !(cmbModalidad.SelectedItem is BE.Builders.ModalidadCobro modalidad))
                return;
            try
            {
                var previa = _bllCobro.PrevisualizarCobro(item.Cliente.IdCliente, modalidad);
                string detalle = string.Format(Tr("cobro.total.periodo", "período {0:C2}"), previa.Bruto);
                if (previa.Descuento > 0)
                    detalle += " − " + string.Format(Tr("cobro.total.descuento", "descuento {0:C2} ({1})"), previa.Descuento,
                        previa.NombrePromocion ?? Tr("lbl.contratacion.creditoreferido", "crédito por referido"));
                if (previa.TieneCargosPendientes)
                    detalle += " + " + string.Format(Tr("cobro.total.cargos", "{0} cargo(s) por daño/pérdida {1:C2}"),
                        previa.CantidadCargosPendientes, previa.TotalCargosPendientes);
                lblTotal.Text = string.Format(Tr("cobro.total", "Total a cobrar: {0:C2}\n({1})"), previa.Total, detalle);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning($"[CobroSuscripcionForm] No se pudo calcular el total: {ex.Message}");
            }
        }

        private string PreguntaPagoFallido(BE.Cliente c)
        {
            if (c.EstaSuspendidoPorPago)
                return Tr("conf.cobro.fallido.suspende",
                    "¿Registrar el pago fallido de {0}? El período de gracia ya venció: la suscripción queda suspendida y no podrá hacer pedidos hasta que se registre un cobro.",
                    new object[] { c.NombreCompleto });
            if (c.EstaEnGracia && c.FechaLimiteGracia.HasValue)
                return Tr("conf.cobro.fallido.engracia",
                    "¿Registrar otro pago fallido de {0}? Sigue en período de gracia hasta el {1} (la fecha no se extiende).",
                    new object[] { c.NombreCompleto, c.FechaLimiteGracia.Value.ToString("d") });
            return Tr("conf.cobro.fallido.gracia",
                "¿Registrar el pago fallido de {0}? Pasa al período de gracia hasta el {1}.",
                new object[] { c.NombreCompleto, DateTime.Today.AddDays(BLL.Manejadores.AplicarGraciaHandler.DiasDeGracia).ToString("d") });
        }

        private void BtnProcesar_Click(object sender, EventArgs e)
        {
            lblResultado.ForeColor = Color.DarkGreen;
            lblResultado.Text = string.Empty;

            if (!(cmbCliente.SelectedItem is ClienteItem item))
                return;

            var decision = rbCobrado.Checked
                ? BLL.Manejadores.DecisionCobro.Cobrado
                : BLL.Manejadores.DecisionCobro.PagoFallido;

            var modalidad = (BE.Builders.ModalidadCobro)cmbModalidad.SelectedItem;
            int? idMedioPago = (cmbMedioPago.SelectedItem as BE.MedioPago)?.IdMedioPago;
            if (decision == BLL.Manejadores.DecisionCobro.Cobrado && !idMedioPago.HasValue)
            {
                MostrarError(Tr("err.bll.cobro.medio_requerido", "Indique el medio de pago con el que abonó el cliente."));
                return;
            }

            string pregunta, titulo;
            if (decision == BLL.Manejadores.DecisionCobro.Cobrado)
            {
                pregunta = Tr("conf.cobro.procesar.msg", "¿Procesar este cobro para {0}?", new object[] { item.Cliente.NombreCompleto });
                if (!string.IsNullOrEmpty(lblTotal.Text))
                    pregunta += "\n\n" + lblTotal.Text;
                titulo = Tr("conf.cobro.procesar.tit", "Confirmar Cobro");
            }
            else
            {
                pregunta = PreguntaPagoFallido(item.Cliente);
                titulo = Tr("conf.cobro.fallido.tit", "Confirmar Pago Fallido");
            }
            var confirmar = (FormBase.MostrarConfirmacionSiNo(this,
                pregunta, titulo, porDefectoNo: false) ? DialogResult.Yes : DialogResult.No);
            if (confirmar != DialogResult.Yes) return;

            try
            {
                var cliente = _bllCliente.ObtenerPorId(item.Cliente.IdCliente);
                var resultado = _bllCobro.Procesar(this.Text, cliente, decision, modalidad, idMedioPago);

                lblResultado.ForeColor = resultado.Estado == BE.EstadoCobro.Pendiente ? Color.DarkOrange
                                         : resultado.Estado == BE.EstadoCobro.Suspendido ? Color.DarkRed
                                         : resultado.Estado == BE.EstadoCobro.Gracia ? Color.DarkOrange
                                         : Color.DarkGreen;
                lblResultado.Text = item.Cliente.NombreCompleto + ": " + Tr(resultado.Clave, resultado.Mensaje, resultado.Args);
                if (resultado.NumeroComprobante != null)
                    lblResultado.Text += " " + Tr("cobro.comprobante", "Comprobante {0}.", new object[] { resultado.NumeroComprobante });

                CargarClientes();

                if (resultado.Estado == BE.EstadoCobro.Cobrado && resultado.IdCobro > 0 &&
                    ConfirmarSiNo(Tr("conf.contr.imprimircomprobante", "¿Imprimir el comprobante para el cliente?"), this.Text, porDefectoNo: true))
                {
                    try
                    {
                        Exportacion.DocumentosContratacion.Imprimir(
                            Exportacion.DocumentosContratacion.ComprobanteCobro(_bllCobro.ObtenerCobro(resultado.IdCobro), cliente), this);
                    }
                    catch (Exception ex) { MostrarError(ex); }
                }
            }
            catch (Exception ex)
            {
                MostrarError(ex);
                CargarClientes();
            }
        }
    }
}
