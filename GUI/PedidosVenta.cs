using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class PedidosVenta : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.IPedidoService pedidoBLL = new BLL.Pedido();
        private readonly BLL.Comandos.InvocadorPedido _invocador = new BLL.Comandos.InvocadorPedido();

        private List<BE.Pedido> _pedidos = new List<BE.Pedido>();

        private Idioma _idioma = GestorIdioma.IdiomaActual;

        private readonly MenuDocumentosPedido menuDocumentos;

        public PedidosVenta()
        {
            InitializeComponent();
            menuDocumentos = new MenuDocumentosPedido(pedidoBLL, new BLL.Cliente(), ObtenerPedidoSeleccionado,
                () => this.Text, this, ex => MostrarError(ex), (k, f) => Tr(k, f));
            Estilos.EstiloFormulario.Grilla(dgvPedidos);
            Estilos.EstiloFormulario.Grilla(dgvDetallePrendas);
            Estilos.EstiloFormulario.BarraDeBotones(btnNuevoPedido, btnCancelar, btnDesCancelar, btnVerFaltantes, btnAjustar,
                btnDesistirPedido, btnFormalizar, btnHistorial, btnConfirmacion, btnRefrescar);
            Estilos.EstiloFormulario.BotonPrimario(btnNuevoPedido);
            Estilos.EstiloFormulario.BotonPrimario(btnFormalizar);
            Estilos.EstiloFormulario.BotonPrimario(btnAjustar);
            Estilos.EstiloFormulario.BotonPeligro(btnCancelar);
            Estilos.EstiloFormulario.BotonPeligro(btnDesistirPedido);
            Estilos.EstiloFormulario.BotonNeutro(btnDesCancelar, btnVerFaltantes, btnHistorial, btnConfirmacion, btnRefrescar);
            HabilitarAcciones(null);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            CargarPedidos();
        }

        private void Traducir(Idioma idioma)
        {
            _idioma = idioma;
            var t = Traductor.ObtenerTraducciones(idioma);
            btnRefrescar.Text = Tr("tip.actualizar", "Actualizar");
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(btnNuevoPedido,   t);
            Aplicar(btnCancelar,      t);
            Aplicar(btnDesCancelar,   t);
            Aplicar(lblDetalleTitulo, t);
            Aplicar(btnHistorial,     t);
            Aplicar(btnVerFaltantes,  t);
            Aplicar(btnAjustar,       t);
            Aplicar(btnDesistirPedido, t);
            Aplicar(btnFormalizar,    t);
            Aplicar(btnConfirmacion,  t);
            EstablecerAyuda(txtBuscar, Tr("ped.buscar.ayuda", "Buscar pedido, cliente o estado…"));
            menuDocumentos.Traducir();
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void PedidosVenta_Load(object sender, EventArgs e)
        {
            CargarPedidos();
        }

        private void BtnRefrescar_Click(object sender, EventArgs e)
        {
            CargarPedidos();
        }

        private void CargarPedidos()
        {
            try
            {
                _pedidos = pedidoBLL.ObtenerTodos();
                var tabla = new DataTable();
                tabla.Columns.Add("ID",         typeof(int));
                tabla.Columns.Add("Fecha",      typeof(string));
                tabla.Columns.Add("Cliente",    typeof(string));
                tabla.Columns.Add("Vendedor",   typeof(string));
                tabla.Columns.Add("Prendas",    typeof(int));
                tabla.Columns.Add("Estado",     typeof(string));
                tabla.Columns.Add("Despacho",   typeof(string));
                tabla.Columns.Add("Entrega",    typeof(string));
                tabla.Columns.Add("Motivo",     typeof(string));
                tabla.Columns.Add("_EstadoKey", typeof(int));

                foreach (var p in _pedidos)
                {
                    tabla.Rows.Add(
                        p.IdPedido,
                        p.FechaPedido.ToString("g"),
                        p.NombreCliente,
                        p.NombreEmpleado,
                        p.CantidadPrendas,
                        EstadoLabel(p.Estado),
                        p.FechaDespacho.HasValue ? p.FechaDespacho.Value.ToString("d") : "-",
                        p.FechaEntrega.HasValue  ? p.FechaEntrega.Value.ToString("d")  : "-",
                        p.MotivoCancelacion ?? p.MotivoDesistimiento ?? "",
                        (int)p.Estado);
                }

                dgvPedidos.DataSource = tabla;
                AplicarFiltro();

                if (dgvPedidos.Columns.Contains("ID"))
                    dgvPedidos.Columns["ID"].Width = 44;

                if (dgvPedidos.Columns.Contains("_EstadoKey"))
                    dgvPedidos.Columns["_EstadoKey"].Visible = false;
                TraducirHeadersGrilla();

                lblConteo.Text = Tr("msg.ped.conteo", "{0} pedido(s)", new object[] { _pedidos.Count });
                dgvDetallePrendas.DataSource = null;
                Aplicar(lblDetalleTitulo, Traductor.ObtenerTraducciones(_idioma));

                MostrarCarga(Tr("msg.ped.cargados", "{0} pedido(s) cargado(s).", new object[] { _pedidos.Count }));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void TxtBuscar_TextChanged(object sender, EventArgs e) => AplicarFiltro();

        private void AplicarFiltro()
        {
            if (dgvPedidos.DataSource is DataTable tabla)
            {
                string texto = (txtBuscar.Text ?? "").Trim();
                string v = texto.Replace("'", "''").Replace("[", "[[]").Replace("*", "[*]").Replace("%", "[%]");
                tabla.DefaultView.RowFilter = texto.Length == 0 ? "" :
                    $"Convert(ID, 'System.String') LIKE '%{v}%' OR Cliente LIKE '%{v}%' " +
                    $"OR Vendedor LIKE '%{v}%' OR Estado LIKE '%{v}%'";
            }
            ColorearFilasPedidos();
        }

        private void ColorearFilasPedidos()
        {
            foreach (DataGridViewRow row in dgvPedidos.Rows)
            {
                if (!dgvPedidos.Columns.Contains("_EstadoKey")) continue;
                if (!int.TryParse(row.Cells["_EstadoKey"].Value?.ToString(), out int estadoKey)) continue;
                row.DefaultCellStyle.ForeColor = EstadosPedido.Color((BE.EstadoPedido)estadoKey);
            }
        }

        private void TraducirHeadersGrilla()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);

            void RH(string col, string clave)
            {
                if (dgvPedidos.Columns.Contains(col) && t.ContainsKey(clave))
                    dgvPedidos.Columns[col].HeaderText = t[clave].Texto;
            }

            RH("Fecha",    "col.ped.fecha");
            RH("Cliente",  "col.ped.cliente");
            RH("Vendedor", "col.ped.vendedor");
            RH("Prendas",  "col.ped.prendas");
            RH("Estado",   "col.ped.estado");
            RH("Despacho", "col.ped.despacho");
            RH("Entrega",  "col.ped.entrega");
            RH("Motivo",   "col.ped.motivo");
        }

        private void DgvPedidos_SelectionChanged(object sender, EventArgs e)
        {
            bool hay = dgvPedidos.SelectedRows.Count > 0;
            dgvDetallePrendas.DataSource = null;

            var pedido = hay ? ObtenerPedidoSeleccionado() : null;
            HabilitarAcciones(pedido);
            if (pedido == null) return;

            CargarDetallePrendas(pedido.IdPedido);

            string motivoLabel = Tr("lbl.motivo", "Motivo:");
            lblDetalleTitulo.Text = Tr("lbl.ped.seleccionado", "Pedido #{0}: {1}, {2}",
                new object[] { pedido.IdPedido, pedido.NombreCliente, EstadoLabel(pedido.Estado) }) +
                (!string.IsNullOrEmpty(pedido.MotivoCancelacion ?? pedido.MotivoDesistimiento)
                    ? $"  |  {motivoLabel} {pedido.MotivoCancelacion ?? pedido.MotivoDesistimiento}" : "");
        }

        private void HabilitarAcciones(BE.Pedido pedido)
        {
            btnCancelar.Enabled       = pedido != null && pedido.PuedeCancelarse();
            btnCancelar.Visible       = btnCancelar.Enabled;
            btnDesCancelar.Enabled    = pedido != null && pedido.PuedeDesCancelarse();
            btnDesCancelar.Visible    = btnDesCancelar.Enabled;
            btnHistorial.Enabled      = pedido != null;
            btnVerFaltantes.Enabled   = pedido != null && pedido.TieneFaltantesInformados();
            btnVerFaltantes.Visible   = btnVerFaltantes.Enabled;
            btnAjustar.Enabled        = pedido != null && pedido.PuedeAjustarse();
            btnAjustar.Visible        = btnAjustar.Enabled;
            btnDesistirPedido.Enabled = pedido != null && pedido.PuedeDesistirse();
            btnDesistirPedido.Visible = btnDesistirPedido.Enabled;
            btnFormalizar.Enabled     = pedido != null && pedido.PuedeFormalizarse();
            btnFormalizar.Visible     = btnFormalizar.Enabled;
            btnConfirmacion.Enabled   = pedido != null;
        }

        private void CargarDetallePrendas(int idPedido)
        {
            try
            {
                var pedidoCompleto = pedidoBLL.ObtenerPorId(idPedido);
                if (pedidoCompleto == null) return;

                var tabla = new DataTable();
                tabla.Columns.Add(Tr("col.prenda.nombre",    "Prenda"),    typeof(string));
                tabla.Columns.Add(Tr("col.prenda.categoria", "Categoría"), typeof(string));
                tabla.Columns.Add(Tr("col.prenda.talle",     "Talle"),     typeof(string));
                tabla.Columns.Add(Tr("col.prenda.color",     "Color"),     typeof(string));
                tabla.Columns.Add(Tr("col.prenda.estado",    "Estado"),    typeof(string));

                foreach (var p in pedidoCompleto.Prendas)
                    tabla.Rows.Add(p.Nombre, p.Categoria ?? "-",
                        p.Talle ?? "-", p.Color ?? "-", EstadoPrendaLabel(p.Estado));

                dgvDetallePrendas.DataSource = tabla;
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private string EstadoPrendaLabel(BE.EstadoPrenda estado)
        {
            switch (estado)
            {
                case BE.EstadoPrenda.Disponible:  return Tr("prenda.disponible",  "Disponible");
                case BE.EstadoPrenda.EnUso:       return Tr("prenda.enuso",       "En Uso");
                case BE.EstadoPrenda.EnLimpieza:  return Tr("prenda.enlimpieza",  "En Limpieza");
                case BE.EstadoPrenda.Baja:        return Tr("prenda.baja",        "Baja");
                default: return estado.ToString();
            }
        }

        private void BtnNuevoPedido_Click(object sender, EventArgs e)
        {
            using (var form = new NuevoPedidoForm())
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;

                MostrarOk(form.FueDesistimiento
                    ? Tr("msg.ped.desistido", "Pedido #{0}: desistimiento asentado.", new object[] { form.IdPedidoCreado })
                    : Tr("msg.ped.encontrol", "Pedido #{0} enviado a control de stock. Depósito revisará la disponibilidad.",
                         new object[] { form.IdPedidoCreado }));
                CargarPedidos();
            }
        }

        private void BtnCancelarPedido_Click(object sender, EventArgs e)
        {
            var seleccionado = ObtenerPedidoSeleccionado();
            if (seleccionado == null) return;

            var pedido = pedidoBLL.ObtenerPorId(seleccionado.IdPedido);
            if (pedido == null)
            {
                MostrarError(Tr("msg.ped.yanoexiste", "Este pedido ya no existe. Actualice la grilla."));
                CargarPedidos();
                return;
            }

            string motivo = PedirTexto(
                $"{Tr("dlg.cancelped.titulo", "Motivo de Cancelación")}: Pedido #{pedido.IdPedido} ({pedido.NombreCliente}):",
                Tr("dlg.cancelped.titulo", "Motivo de Cancelación"));

            if (string.IsNullOrWhiteSpace(motivo))
            {
                MostrarError(Tr("msg.cancelped.req", "La cancelación requiere un motivo."));
                return;
            }

            bool sinReserva = pedido.TodaviaSinPrendasSeparadas();
            string bodyCanc = string.Format(sinReserva
                    ? Tr("conf.cancelped.body.sinreserva", "¿Cancelar el Pedido #{0} de {1}?\n\nMotivo: {2}\n\nTodavía no tiene prendas separadas.")
                    : Tr("conf.cancelped.body", "¿Cancelar el Pedido #{0} de {1}?\n\nMotivo: {2}\n\nLas prendas volverán a estado Disponible."),
                pedido.IdPedido, pedido.NombreCliente, motivo);

            if (!ConfirmarSiNo(bodyCanc, Tr("conf.cancelped.titulo", "Confirmar Cancelación"), porDefectoNo: true)) return;

            try
            {
                _invocador.TomarOrden(new BLL.Comandos.CancelacionCommand(pedidoBLL, pedido, this.Text, motivo));
                _invocador.ProcesarOrdenes();

                MostrarOk(sinReserva
                    ? Tr("msg.ped.cancelado.sinreserva", "Pedido #{0} cancelado.", new object[] { pedido.IdPedido })
                    : Tr("msg.ped.cancelado", "Pedido #{0} cancelado. Prendas liberadas.", new object[] { pedido.IdPedido }));
                CargarPedidos();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void BtnDesCancelarPedido_Click(object sender, EventArgs e)
        {
            var seleccionado = ObtenerPedidoSeleccionado();
            if (seleccionado == null) return;

            var pedido = pedidoBLL.ObtenerPorId(seleccionado.IdPedido);
            if (pedido == null)
            {
                MostrarError(Tr("msg.ped.yanoexiste", "Este pedido ya no existe. Actualice la grilla."));
                CargarPedidos();
                return;
            }

            string bodyDesc = string.Format(
                Tr("conf.ped.reactivar", "¿Reactivar el Pedido #{0} de {1}?\n\nVuelve a control de stock: Depósito revisa otra vez la disponibilidad y separa las prendas."),
                pedido.IdPedido, pedido.NombreCliente);

            if (!ConfirmarSiNo(bodyDesc, Tr("conf.ped.reactivar.titulo", "Reactivar pedido"))) return;

            try
            {
                if (_invocador.PuedeDeshacer(pedido.IdPedido))
                    _invocador.DeshacerUltima(pedido.IdPedido);
                else
                    pedidoBLL.DesCancelar(this.Text, pedido);
                string fmtReact = Tr("msg.ped.reactivadocontrol", "Pedido #{0} reactivado: volvió a control de stock.");
                MostrarOk(string.Format(fmtReact, pedido.IdPedido));
                CargarPedidos();
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private BE.Pedido ObtenerPedidoSeleccionado()
        {
            if (dgvPedidos.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(dgvPedidos.SelectedRows[0].Cells["ID"].Value);
            return _pedidos.Find(p => p.IdPedido == id);
        }

        private string EstadoLabel(BE.EstadoPedido estado) => EstadosPedido.Etiqueta(estado);

        private BE.Pedido PedidoActual()
        {
            var seleccionado = ObtenerPedidoSeleccionado();
            if (seleccionado == null) return null;
            BE.Pedido pedido;
            try { pedido = pedidoBLL.ObtenerPorId(seleccionado.IdPedido); }
            catch (Exception ex) { MostrarError(ex); return null; }
            if (pedido == null)
            {
                MostrarError(Tr("msg.ped.yanoexiste", "Este pedido ya no existe. Actualice la grilla."));
                CargarPedidos();
            }
            return pedido;
        }

        private void BtnVerFaltantes_Click(object sender, EventArgs e)
        {
            var pedido = PedidoActual();
            if (pedido == null) return;
            try
            {
                var faltantes = pedidoBLL.ObtenerInformeFaltantes(pedido.IdPedido);
                Exportacion.DocumentosPedido.Imprimir(Exportacion.DocumentosPedido.InformeFaltantes(pedido, faltantes), this);
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnAjustar_Click(object sender, EventArgs e)
        {
            var pedido = PedidoActual();
            if (pedido == null) return;
            try
            {
                pedidoBLL.VerificarVigencia(pedido.IdCliente);
                var faltantes = pedidoBLL.ObtenerInformeFaltantes(pedido.IdPedido);
                using (var form = new NuevoPedidoForm(pedido, faltantes))
                {
                    if (form.ShowDialog(this) != DialogResult.OK) return;
                    MostrarOk(form.FueDesistimiento
                        ? Tr("msg.ped.desistido", "Pedido #{0}: desistimiento asentado.", new object[] { pedido.IdPedido })
                        : Tr("msg.ped.reenviado", "Pedido #{0}: selección ajustada y reenviada a control de stock.",
                             new object[] { pedido.IdPedido }));
                }
                CargarPedidos();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnDesistirPedido_Click(object sender, EventArgs e)
        {
            var pedido = PedidoActual();
            if (pedido == null) return;

            string motivo = PedirTexto(
                string.Format(Tr("dlg.desistir.pedido", "Motivo del desistimiento del pedido #{0} ({1}):"),
                    pedido.IdPedido, pedido.NombreCliente),
                Tr("dlg.desistir.titulo", "Asentar desistimiento"));
            if (string.IsNullOrWhiteSpace(motivo))
            {
                MostrarError(Tr("msg.desistir.req", "El desistimiento requiere un motivo."));
                return;
            }

            try
            {
                pedidoBLL.AsentarDesistimiento(this.Text, pedido, motivo, BE.EtapaDesistimiento.Disponibilidad);
                MostrarOk(Tr("msg.ped.desistido", "Pedido #{0}: desistimiento asentado.", new object[] { pedido.IdPedido }));
                CargarPedidos();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnFormalizar_Click(object sender, EventArgs e)
        {
            var pedido = PedidoActual();
            if (pedido == null) return;

            if (!ConfirmarSiNo(
                string.Format(Tr("conf.ped.formalizar",
                    "¿Formalizar el Pedido #{0} de {1}?\n\nDepósito ya separó las {2} prenda(s). Desde aquí la " +
                    "selección queda cerrada y no admite modificaciones."),
                    pedido.IdPedido, pedido.NombreCliente, pedido.CantidadPrendas),
                Tr("conf.ped.formalizar.titulo", "Formalizar pedido"))) return;

            try
            {
                pedidoBLL.FormalizarPedido(this.Text, pedido);
                MostrarOk(Tr("msg.ped.formalizado.doc",
                    "Pedido #{0} formalizado. Queda pendiente de despacho. La confirmación para el cliente está en \"Documentos\".",
                    new object[] { pedido.IdPedido }));
                CargarPedidos();
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void BtnConfirmacion_Click(object sender, EventArgs e) => menuDocumentos.Mostrar(btnConfirmacion);

        private string PedirTexto(string prompt, string titulo)
        {
            using (var dlg = new InputDialog(titulo, prompt, false))
                return dlg.ShowDialog(this) == DialogResult.OK ? dlg.InputText.Trim() : null;
        }

        private void BtnHistorial_Click(object sender, EventArgs e)
        {
            var pedido = ObtenerPedidoSeleccionado();
            if (pedido == null) return;

            using (var frm = new PedidoHistorialForm(pedido.IdPedido))
                frm.ShowDialog(this);
        }
    }
}
