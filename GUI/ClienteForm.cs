using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;
using System.Linq;

namespace GUI
{
    public partial class ClienteForm : FormBase
    {
        public BE.Cliente ClienteEditado { get; private set; }

        public Action<BE.Cliente> Guardar { get; set; }

        private readonly bool _esEdicion;
        private readonly BE.Cliente _clienteOriginal;
        private bool _emailNoDisponible;

        private List<BE.PlanSuscripcion> _planes;
        private List<BE.Cliente> _clientesParaReferente;

        protected override Label MensajeLabel => lblMensaje;

        public ClienteForm() : this(null) { }

        public ClienteForm(BE.Cliente cliente)
        {
            InitializeComponent();

            _esEdicion       = cliente != null;
            _clienteOriginal = cliente;

            CargarPlanes();
            CargarReferentes();
            AplicarIdioma(GestorIdioma.IdiomaActual);

            bool correccionAdmin = _esEdicion && new BLL.Cliente().PuedeCorregirPlanDirectamente();
            lblPlan.Visible = correccionAdmin;
            cmbPlan.Visible = correccionAdmin;
            chkVencimiento.Visible = correccionAdmin;
            dtpVencimiento.Visible = correccionAdmin;

            lblReferente.Visible = !_esEdicion;
            cmbReferente.Visible = !_esEdicion;

            if (_esEdicion) CargarDatosExistentes();
        }

        private void AplicarIdioma(Idioma idioma)
        {
            this.Text       = _esEdicion ? Tr("frm.editarcliente", "Editar Cliente")
                                         : Tr("frm.nuevocliente",  "Nuevo Cliente");
            btnGuardar.Text = _esEdicion ? Tr("btn.guardar.cambios",  "Guardar Cambios")
                                         : Tr("btn.registrar.cliente","Registrar Cliente");
            btnCancelar.Text  = Tr("btn.cancelar",        "Cancelar");
            lblNombre.Text          = Tr("lbl.cli.nombre",      "Nombre *");
            lblApellido.Text        = Tr("lbl.cli.apellido",    "Apellido *");
            lblDNI.Text             = Tr("lbl.cli.dni",         "DNI * (7-8 dígitos)");
            lblEmail.Text           = Tr("lbl.cli.email",       "Email");
            lblFechaNacimiento.Text = Tr("lbl.cli.fechanac",    "Fecha de Nacimiento *");
            lblMetodoPago.Text      = Tr("lbl.cli.metodopago",  "Método de Pago *");
            lblPlan.Text            = Tr("lbl.cli.plan",        "Plan de Suscripción");
            lblReferente.Text       = Tr("lbl.cli.referente",   "Referido por");
            chkVencimiento.Text     = Tr("lbl.cli.vencimiento", "Fecha de Vencimiento");

            if (cmbPlan.Items.Count > 0)
                cmbPlan.Items[0] = Tr("combo.cli.sinplan", "(Sin plan)");

            if (cmbReferente.Items.Count > 0)
                cmbReferente.Items[0] = Tr("combo.cli.sinreferente", "(Ninguno)");

            RellenarComboMetodoPago();
        }

        private void RellenarComboMetodoPago()
        {
            int? prevValue = (cmbMetodoPago.SelectedItem as MetodoItem)?.Value ?? _clienteOriginal?.IdMedioPagoPreferido;

            MetodoItem[] items;
            try
            {
                items = new BLL.Cliente().ObtenerMetodosPago(_clienteOriginal?.IdMedioPagoPreferido)
                    .Select(m => new MetodoItem(m.IdMedioPago, Tr(m.ClaveTraduccion, m.Nombre)))
                    .ToArray();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
                items = new MetodoItem[0];
            }

            cmbMetodoPago.DataSource    = null;
            cmbMetodoPago.DisplayMember = "Label";
            cmbMetodoPago.ValueMember   = "Value";
            cmbMetodoPago.DataSource    = items;

            int idx = Array.FindIndex(items, m => m.Value == prevValue);
            cmbMetodoPago.SelectedIndex = idx >= 0 ? idx : (items.Length > 0 ? 0 : -1);
        }

        private class MetodoItem
        {
            public int    Value { get; }
            public string Label { get; }
            public MetodoItem(int value, string label) { Value = value; Label = label; }
            public override string ToString() => Label;
        }

        private void ChkVencimiento_CheckedChanged(object sender, EventArgs e)
        {
            dtpVencimiento.Enabled = chkVencimiento.Checked;
        }

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void CargarPlanes()
        {
            try
            {
                var bllPlan = new BLL.PlanSuscripcion();
                _planes = bllPlan.ObtenerActivos();

                string sinPlan = Tr("combo.cli.sinplan", "(Sin plan)");
                cmbPlan.Items.Clear();
                cmbPlan.Items.Add(sinPlan);
                foreach (var p in _planes)
                    cmbPlan.Items.Add($"{p.Nombre}  ({p.LimitePrendas} prendas, ${p.Precio:N2})");

                cmbPlan.SelectedIndex = 0;
            }
            catch
            {
                string errPlanes = Tr("err.cli.errorplanes", "(Error al cargar planes)");
                cmbPlan.Items.Add(errPlanes);
                cmbPlan.SelectedIndex = 0;
            }
        }

        private void CargarReferentes()
        {
            try
            {
                var bllCliente = new BLL.Cliente();
                _clientesParaReferente = bllCliente.ObtenerTodos();

                string ninguno = Tr("combo.cli.sinreferente", "(Ninguno)");
                cmbReferente.Items.Clear();
                cmbReferente.Items.Add(ninguno);
                foreach (var c in _clientesParaReferente)
                    cmbReferente.Items.Add($"{c.Nombre} {c.Apellido} (DNI {c.DNI})");

                cmbReferente.SelectedIndex = 0;
            }
            catch
            {
                cmbReferente.Items.Clear();
                cmbReferente.Items.Add(Tr("combo.cli.sinreferente", "(Ninguno)"));
                cmbReferente.SelectedIndex = 0;
            }
        }

        private void CargarDatosExistentes()
        {
            txtNombre.Text   = _clienteOriginal.Nombre;
            txtApellido.Text = _clienteOriginal.Apellido;
            txtDNI.Text      = _clienteOriginal.DNI;
            _emailNoDisponible = BLL.Cliente.EmailNoDisponible(_clienteOriginal.Email);
            txtEmail.Text    = _emailNoDisponible ? "" : (_clienteOriginal.Email ?? "");
            if (_emailNoDisponible)
                lblEmail.Text = Tr("lbl.cli.email", "Email") + " " + Tr("cli.email.nodisponible", "(no disponible)");

            int idxPago = -1;
            for (int pi = 0; pi < cmbMetodoPago.Items.Count; pi++)
                if ((cmbMetodoPago.Items[pi] as MetodoItem)?.Value == _clienteOriginal.IdMedioPagoPreferido) { idxPago = pi; break; }
            if (idxPago >= 0 || cmbMetodoPago.Items.Count > 0)
                cmbMetodoPago.SelectedIndex = idxPago >= 0 ? idxPago : 0;

            if (_clienteOriginal.IdPlan.HasValue && _planes != null)
            {
                int planIdx = _planes.FindIndex(p => p.IdPlan == _clienteOriginal.IdPlan.Value);
                cmbPlan.SelectedIndex = planIdx >= 0 ? planIdx + 1 : 0;
            }

            dtpFechaNacimiento.Value = _clienteOriginal.FechaNacimiento.HasValue
                ? _clienteOriginal.FechaNacimiento.Value
                : DateTime.Today.AddYears(-18);

            if (_clienteOriginal.FechaVencimiento.HasValue)
            {
                chkVencimiento.Checked = true;
                dtpVencimiento.Enabled = true;
                dtpVencimiento.Value   = _clienteOriginal.FechaVencimiento.Value;
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = string.Empty;

            try
            {
                int? idPlan = null;
                if (cmbPlan.SelectedIndex > 0 && _planes != null && _planes.Count >= cmbPlan.SelectedIndex)
                    idPlan = _planes[cmbPlan.SelectedIndex - 1].IdPlan;

                int? idReferente = (!_esEdicion && cmbReferente.SelectedIndex > 0
                                     && _clientesParaReferente != null && _clientesParaReferente.Count >= cmbReferente.SelectedIndex)
                    ? _clientesParaReferente[cmbReferente.SelectedIndex - 1].IdCliente
                    : (int?)null;

                ClienteEditado = new BE.Cliente
                {
                    IdCliente        = _esEdicion ? _clienteOriginal.IdCliente : 0,
                    Nombre           = txtNombre.Text.Trim(),
                    Apellido         = txtApellido.Text.Trim(),
                    DNI              = txtDNI.Text.Trim(),
                    Email            = string.IsNullOrWhiteSpace(txtEmail.Text)
                                           ? (_emailNoDisponible ? _clienteOriginal.Email : null)
                                           : txtEmail.Text.Trim(),
                    IdMedioPagoPreferido = (cmbMetodoPago.SelectedItem as MetodoItem)?.Value,
                    IdPlan           = idPlan,
                    FechaNacimiento  = dtpFechaNacimiento.Value.Date,
                    FechaAlta        = _esEdicion ? _clienteOriginal.FechaAlta : default(DateTime),
                    FechaVencimiento = chkVencimiento.Checked ? dtpVencimiento.Value.Date : (DateTime?)null,
                    IdClienteReferente = idReferente
                };

                Guardar?.Invoke(ClienteEditado);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }
    }
}
