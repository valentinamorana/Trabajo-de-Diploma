using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class Prendas : FormBase, IIdiomaObserver
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Interfaces.IPrendaService prendaBLL = new BLL.Prenda();

        private readonly BLL.Interfaces.IListaEsperaService listaEsperaBLL = new BLL.ListaEspera();
        private readonly BLL.Interfaces.IClienteService clienteBLL = new BLL.Cliente();

        private readonly bool _tieneStock;

        private Idioma _idioma = GestorIdioma.IdiomaActual;

        private List<BE.Prenda> _prendas = new List<BE.Prenda>();

        public Prendas()
        {
            InitializeComponent();
            Estilos.EstiloFormulario.Grilla(dgvPrendas);
            dgvPrendas.CellFormatting += DgvPrendas_CellFormatting;

            var bllUsuario = new BLL.Usuario();
            var usuario    = bllUsuario.ObtenerUsuarioActivo();
            _tieneStock = usuario?.Permisos?.Exists(p => p.NombreMenu == "mnuStock") == true;

            btnNueva.Visible        = _tieneStock;
            btnEditar.Visible       = _tieneStock;
            btnCambiarEstado.Visible = _tieneStock;
            btnControlCambios.Visible = _tieneStock;
        }

        public override (string Clave, string TextoEs)? PistaPropia => _tieneStock
            ? ((string, string)?)null
            : ("ux.hint.Prendas.consulta",
               "Consulte el catálogo: filtre las prendas y elija una para ver su historial con Mantenimiento.");

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir(GestorIdioma.IdiomaActual);
        }

        public void UpdateLanguage(Idioma idioma)
        {
            Traducir(idioma);
            AplicarFiltro();
        }

        private void Traducir(Idioma idioma)
        {
            _idioma = idioma;
            var t = Traductor.ObtenerTraducciones(idioma);
            if (this.Tag != null && t.ContainsKey(this.Tag.ToString()))
                this.Text = t[this.Tag.ToString()].Texto;
            Aplicar(lblEstado,        t);
            Aplicar(lblBuscar,        t);
            Aplicar(btnNueva,          t);
            Aplicar(btnEditar,         t);
            Aplicar(btnCambiarEstado,  t);
            Aplicar(btnMantenimiento,  t);
            Aplicar(btnControlCambios, t);
            Aplicar(btnAnotarEspera,   t);
            Aplicar(lblDetalleTitulo,  t);
            RellenarComboEstado();
            TraducirHeadersGrilla();
        }

        private void RellenarComboEstado()
        {
            int prevIdx = cmbEstadoFiltro.SelectedIndex < 0 ? 0 : cmbEstadoFiltro.SelectedIndex;
            cmbEstadoFiltro.SelectedIndexChanged -= CmbEstadoFiltro_SelectedIndexChanged;
            cmbEstadoFiltro.Items.Clear();
            cmbEstadoFiltro.Items.Add(Tr("combo.prenda.todos",  "Todos"));
            cmbEstadoFiltro.Items.Add(Tr("prenda.disponible",   "Disponible"));
            cmbEstadoFiltro.Items.Add(Tr("prenda.enuso",        "En Uso"));
            cmbEstadoFiltro.Items.Add(Tr("prenda.enlimpieza",   "En Limpieza"));
            cmbEstadoFiltro.Items.Add(Tr("prenda.baja",         "Baja"));
            cmbEstadoFiltro.SelectedIndex = prevIdx < cmbEstadoFiltro.Items.Count ? prevIdx : 0;
            cmbEstadoFiltro.SelectedIndexChanged += CmbEstadoFiltro_SelectedIndexChanged;
        }

        private void TraducirHeadersGrilla()
        {
            var t = Traductor.ObtenerTraducciones(_idioma);
            void RH(string col, string key, string fallback)
            {
                if (dgvPrendas.Columns.Contains(col) && t.ContainsKey(key))
                    dgvPrendas.Columns[col].HeaderText = t[key].Texto;
                else if (dgvPrendas.Columns.Contains(col))
                    dgvPrendas.Columns[col].HeaderText = fallback;
            }
            RH("Nombre",    "col.prenda.nombre",    "Nombre");
            RH("Categoría", "col.prenda.categoria",  "Categoría");
            RH("Talle",     "col.prenda.talle",      "Talle");
            RH("Color",     "col.prenda.color",      "Color");
            RH("Estado",    "col.prenda.estado",     "Estado");
            RH("Cliente",   "col.prenda.cliente",    "Cliente");
            RH("Alta",      "col.prenda.alta",       "Alta");
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void Prendas_Load(object sender, EventArgs e)
        {
            CargarPrendas();
        }

        private void CmbEstadoFiltro_SelectedIndexChanged(object sender, EventArgs e)
        {
            AplicarFiltro();
        }

        private void TxtFiltro_TextChanged(object sender, EventArgs e)
        {
            AplicarFiltro();
        }

        private void BtnRefrescar_Click(object sender, EventArgs e)
        {
            CargarPrendas();
        }

        private void DgvPrendas_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_tieneStock) BtnEditar_Click(sender, e);
        }

        private void CargarPrendas()
        {
            try
            {
                _prendas = prendaBLL.ObtenerTodos();
                AplicarFiltro();
                MostrarCarga(Tr("msg.prenda.cargadas", "{0} prenda(s) en el catálogo.", new object[] { _prendas.Count }));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        private void AplicarFiltro()
        {
            string texto = txtFiltro.Text.Trim().ToLower();
            int    idx   = cmbEstadoFiltro.SelectedIndex;

            var lista = _prendas.FindAll(p =>
            {
                bool pasaEstado = idx == 0
                    || (idx == 1 && p.Estado == BE.EstadoPrenda.Disponible)
                    || (idx == 2 && p.Estado == BE.EstadoPrenda.EnUso)
                    || (idx == 3 && p.Estado == BE.EstadoPrenda.EnLimpieza)
                    || (idx == 4 && p.Estado == BE.EstadoPrenda.Baja);

                bool pasaTexto = string.IsNullOrEmpty(texto)
                    || p.Nombre.ToLower().Contains(texto)
                    || (p.Categoria ?? "").ToLower().Contains(texto)
                    || (p.Color ?? "").ToLower().Contains(texto)
                    || (p.Talle ?? "").ToLower().Contains(texto);

                return pasaEstado && pasaTexto;
            });

            var tabla = new DataTable();
            tabla.Columns.Add("ID",        typeof(int));
            tabla.Columns.Add("Nombre",    typeof(string));
            tabla.Columns.Add("Categoría", typeof(string));
            tabla.Columns.Add("Talle",     typeof(string));
            tabla.Columns.Add("Color",     typeof(string));
            tabla.Columns.Add("Estado",    typeof(string));
            tabla.Columns.Add("Cliente",   typeof(string));
            tabla.Columns.Add("Alta",      typeof(string));
            tabla.Columns.Add("_EstadoKey", typeof(int));

            foreach (var p in lista)
            {
                tabla.Rows.Add(
                    p.IdPrenda,
                    p.Nombre,
                    p.Categoria ?? "-",
                    p.Talle ?? "-",
                    p.Color ?? "-",
                    EstadoLabel(p.Estado),
                    p.NombreCliente ?? "-",
                    p.FechaAlta.ToString("d"),
                    (int)p.Estado);
            }

            dgvPrendas.DataSource = tabla;

            if (dgvPrendas.Columns.Contains("_EstadoKey"))
                dgvPrendas.Columns["_EstadoKey"].Visible = false;

            ColorearFilas();
            TraducirHeadersGrilla();

            if (dgvPrendas.Columns.Contains("ID"))
                dgvPrendas.Columns["ID"].Width = 40;

            var t = Traductor.ObtenerTraducciones(_idioma);
            string fmt = t.ContainsKey("msg.prenda.conteo") ? t["msg.prenda.conteo"].Texto : "Mostrando {0} de {1}";
            lblConteo.Text = string.Format(fmt, lista.Count, _prendas.Count);
            panelDetalle.Visible = false;
            btnAnotarEspera.Visible = false;
        }

        private void ColorearFilas() => dgvPrendas.Invalidate();

        private static Color ColorDeEstado(int key) => key switch
        {
            (int)BE.EstadoPrenda.EnUso       => Tema.Info,
            (int)BE.EstadoPrenda.EnLimpieza  => Tema.Alerta,
            (int)BE.EstadoPrenda.Baja        => Tema.Error,
            _                                => Color.Black
        };

        private void DgvPrendas_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !dgvPrendas.Columns.Contains("_EstadoKey")) return;
            object v = dgvPrendas.Rows[e.RowIndex].Cells["_EstadoKey"].Value;
            if (v != null && int.TryParse(v.ToString(), out int key))
                e.CellStyle.ForeColor = ColorDeEstado(key);
        }

        private void BtnControlCambios_Click(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaSeleccionada();
            if (prenda == null || !_tieneStock) return;
            using (var frm = new PrendaControlCambiosForm(prenda))
            {
                frm.ShowDialog(this);
                if (frm.HuboReactivacion)
                {
                    CargarPrendas();
                    MostrarOk(Tr("msg.prendac.reactivada.grilla", "Versión reactivada: la prenda «{0}» volvió a los datos de esa versión.",
                        new object[] { frm.NombreActual }));
                }
            }
        }

        private void DgvPrendas_SelectionChanged(object sender, EventArgs e)
        {
            bool hay = dgvPrendas.SelectedRows.Count > 0;
            if (_tieneStock)
            {
                btnEditar.Enabled        = hay;
                btnCambiarEstado.Enabled = hay;
            }
            btnMantenimiento.Enabled = hay;
            btnControlCambios.Enabled = hay && _tieneStock;

            panelDetalle.Visible = false;
            btnAnotarEspera.Visible = false;
            if (!hay) return;

            var prenda = ObtenerPrendaSeleccionada();
            if (prenda == null) return;

            if (prenda.Estado == BE.EstadoPrenda.EnUso && !string.IsNullOrEmpty(prenda.NombreCliente))
            {
                lblDetalleContenido.Text =
                    $"{prenda.NombreCliente}   |   " +
                    $"Prenda: {prenda.Nombre}, {prenda.Talle}, {prenda.Color}";
                panelDetalle.Visible = true;
                btnAnotarEspera.Visible = _tieneStock && prenda.PuedeAnotarseEnEspera();
            }
        }

        private void BtnNueva_Click(object sender, EventArgs e)
        {
            using (var form = new PrendaForm())
            {
                form.Guardar = p => prendaBLL.Alta(this.Text, p);
                if (form.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var tAlt = Traductor.ObtenerTraducciones(_idioma);
                    string fmtAlt = tAlt.ContainsKey("msg.prenda.agregada") ? tAlt["msg.prenda.agregada"].Texto : "Prenda '{0}' agregada al catálogo.";
                    MostrarOk(string.Format(fmtAlt, form.PrendaEditada.Nombre));
                    CargarPrendas();
                }
                catch (Exception ex) { MostrarError(ex); }
            }
        }

        private void BtnEditar_Click(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaSeleccionada();
            if (prenda == null) return;

            using (var form = new PrendaForm(prenda))
            {
                form.Guardar = p => prendaBLL.Modificar(this.Text, p);
                if (form.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var tMod = Traductor.ObtenerTraducciones(_idioma);
                    string fmtMod = tMod.ContainsKey("msg.prenda.actualizada") ? tMod["msg.prenda.actualizada"].Texto : "Prenda '{0}' actualizada.";
                    MostrarOk(string.Format(fmtMod, form.PrendaEditada.Nombre));
                    CargarPrendas();
                }
                catch (Exception ex) { MostrarError(ex); }
            }
        }

        private void BtnCambiarEstado_Click(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaSeleccionada();
            if (prenda == null) return;

            var opciones = new List<(string texto, BE.EstadoPrenda estado)>();
            foreach (var destino in prendaBLL.ObtenerTransicionesManuales(prenda))
                opciones.Add((TextoOpcionEstado(destino), destino));

            if (opciones.Count == 0)
            {
                if (prenda.Estado == BE.EstadoPrenda.EnUso)
                    MostrarError(Tr("err.prenda.enuso", "No se puede cambiar el estado: la prenda está en uso por un cliente."));
                else if (prenda.Estado == BE.EstadoPrenda.EnLimpieza)
                    MostrarError(Tr("err.prenda.eninspeccion",
                        "La prenda volvió de un cliente: se resuelve desde la Inspección de Devolución (reingreso o baja con cargo)."));
                else
                    MostrarError(Tr("err.prenda.baja", "La prenda está dada de baja y no puede ser reactivada."));
                return;
            }

            string estadoTraducido = EstadoLabel(prenda.Estado);
            using (var dlg = new CambioEstadoDialog(prenda, opciones, estadoTraducido))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    prendaBLL.CambiarEstado(this.Text, prenda, dlg.EstadoSeleccionado);
                    string fmtEstAct = Tr("msg.prenda.estadoact", "Estado de '{0}' actualizado a {1}.");
                    MostrarOk(string.Format(fmtEstAct, prenda.Nombre, EstadoLabel(dlg.EstadoSeleccionado)));

                    CargarPrendas();
                }
                catch (Exception ex) { MostrarError(ex); }
            }
        }

        private void BtnAnotarEspera_Click(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaSeleccionada();
            if (prenda == null) return;

            var cliente = SeleccionarClienteDialog(
                Tr("frm.listaespera.anotar", "Anotar en Lista de Espera"),
                Tr("lbl.listaespera.elegircliente", "Cliente que espera '{0}':", new object[] { prenda.Nombre }));
            if (cliente == null) return;

            try
            {
                listaEsperaBLL.Anotar(this.Text, prenda.IdPrenda, cliente.IdCliente);
                MostrarOk(Tr("msg.listaespera.anotado", "{0} anotado en la lista de espera de '{1}'.",
                    new object[] { cliente.NombreCompleto, prenda.Nombre }));
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private BE.Cliente SeleccionarClienteDialog(string titulo, string prompt)
        {
            List<BE.Cliente> clientes;
            try { clientes = clienteBLL.ObtenerTodos(); }
            catch (Exception ex) { MostrarError(ex); return null; }

            using (var dlg = new SeleccionClienteDialog())
            {
                dlg.Configurar(titulo, prompt, Tr("btn.aceptar", "Aceptar"), Tr("btn.cancelar", "Cancelar"), clientes);
                if (dlg.ShowDialog(this) != DialogResult.OK) return null;
                return dlg.ClienteSeleccionado;
            }
        }

        private void BtnMantenimiento_Click(object sender, EventArgs e)
        {
            var prenda = ObtenerPrendaSeleccionada();
            if (prenda == null) return;

            using (var form = new MantenimientoHistorialForm(prenda, prendaBLL))
                form.ShowDialog(this);
        }

        private BE.Prenda ObtenerPrendaSeleccionada()
        {
            if (dgvPrendas.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(dgvPrendas.SelectedRows[0].Cells["ID"].Value);
            return _prendas.Find(p => p.IdPrenda == id);
        }

        private string EstadoLabel(BE.EstadoPrenda estado)
        {
            switch (estado)
            {
                case BE.EstadoPrenda.Disponible:  return Tr("prenda.disponible",  "Disponible");
                case BE.EstadoPrenda.EnUso:       return Tr("prenda.enuso",       "En Uso");
                case BE.EstadoPrenda.EnLimpieza:  return Tr("prenda.enlimpieza",  "En Limpieza");
                case BE.EstadoPrenda.Baja:        return Tr("prenda.baja",        "Baja");
                default:                          return estado.ToString();
            }
        }

        private string TextoOpcionEstado(BE.EstadoPrenda destino)
        {
            switch (destino)
            {
                case BE.EstadoPrenda.Disponible: return Tr("opt.marcardisp",     "Marcar Disponible");
                case BE.EstadoPrenda.EnLimpieza: return Tr("opt.enviarlimpieza", "Enviar a Limpieza");
                case BE.EstadoPrenda.Baja:       return Tr("opt.darbaja",        "Dar de Baja");
                default:                         return EstadoLabel(destino);
            }
        }
    }
}
