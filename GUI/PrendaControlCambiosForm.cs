using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class PrendaControlCambiosForm : FormBase
    {
        protected override Label MensajeLabel => lblMensaje;

        private readonly BLL.Prenda _bll = new BLL.Prenda();
        private readonly BE.Prenda _prenda;
        private List<BE.VersionPrenda> _versiones = new List<BE.VersionPrenda>();

        public bool HuboReactivacion { get; private set; }

        public string NombreActual { get; private set; }

        public PrendaControlCambiosForm() : this(new BE.Prenda { Nombre = "" }) { }

        public PrendaControlCambiosForm(BE.Prenda prenda)
        {
            InitializeComponent();
            _prenda = prenda ?? throw new ArgumentNullException(nameof(prenda));
            NombreActual = prenda.Nombre;
            Estilos.EstiloFormulario.Grilla(dgvVersiones);
            dgvVersiones.CellFormatting += DgvVersiones_CellFormatting;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir();
            CargarVersiones();
        }

        private void Traducir()
        {
            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            Text              = Tr("frm.prendac.titulo", "Control de cambios de la prenda");
            lblInfo.Text      = Tr("lbl.prendac.info", lblInfo.Text);
            btnReactivar.Text = Tr("btn.prendac.reactivar", "Reactivar versión");
            btnCerrar.Text    = Tr("btn.cerrar", "Cerrar");
            lblPrenda.Text    = Tr("lbl.prendac.prenda", "Prenda #{0}: {1}", new object[] { _prenda.IdPrenda, NombreActual });
        }

        private void CargarVersiones()
        {
            try
            {
                _versiones = _bll.ObtenerVersiones(_prenda.IdPrenda);
                var activa = _versiones.Find(v => v.Activo);
                if (activa != null) NombreActual = activa.Nombre;
                lblPrenda.Text = Tr("lbl.prendac.prenda", "Prenda #{0}: {1}", new object[] { _prenda.IdPrenda, NombreActual });

                var tabla = new DataTable();
                tabla.Columns.Add("IdPrendaC",   typeof(int));
                tabla.Columns.Add("Fecha",       typeof(string));
                tabla.Columns.Add("Usuario",     typeof(string));
                tabla.Columns.Add("Operacion",   typeof(string));
                tabla.Columns.Add("Nombre",      typeof(string));
                tabla.Columns.Add("Descripcion", typeof(string));
                tabla.Columns.Add("Talle",       typeof(string));
                tabla.Columns.Add("Color",       typeof(string));
                tabla.Columns.Add("Categoria",   typeof(string));
                tabla.Columns.Add("Precio",      typeof(string));
                tabla.Columns.Add("Estado",      typeof(string));
                tabla.Columns.Add("Activa",      typeof(string));
                foreach (var v in _versiones)
                    tabla.Rows.Add(v.IdPrendaC, v.FechaCambio.ToString("g"), v.Usuario ?? Tr("prendac.usuario.sistema", "(sistema)"),
                        TextoOperacion(v.Operacion), v.Nombre, v.Descripcion ?? "", v.Talle ?? "", v.Color ?? "", v.Categoria ?? "",
                        v.PrecioReposicion.HasValue ? v.PrecioReposicion.Value.ToString("N2") : "-",
                        TextoEstado(v.Estado), v.Activo ? Tr("prendac.activa.si", "Sí") : "");

                dgvVersiones.DataSource = tabla;
                dgvVersiones.Columns["IdPrendaC"].Visible = false;
                TraducirEncabezados();
                if (dgvVersiones.Rows.Count > 0) dgvVersiones.Rows[0].Selected = true;
                ActualizarBoton();
                MostrarCarga(Tr("msg.prendac.conteo", "{0} versiones.", new object[] { _versiones.Count }));
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void TraducirEncabezados()
        {
            void H(string col, string clave, string fb)
            {
                if (dgvVersiones.Columns.Contains(col)) dgvVersiones.Columns[col].HeaderText = Tr(clave, fb);
            }
            H("Fecha",       "col.prendac.fecha",     "Fecha");
            H("Usuario",     "col.prendac.usuario",   "Usuario");
            H("Operacion",   "col.prendac.operacion", "Operación");
            H("Nombre",      "col.prendac.nombre",    "Nombre");
            H("Descripcion", "col.prendac.descripcion", "Descripción");
            H("Talle",       "col.prendac.talle",     "Talle");
            H("Color",       "col.prendac.color",     "Color");
            H("Categoria",   "col.prendac.categoria", "Categoría");
            H("Precio",      "col.prendac.precio",    "Precio de reposición");
            H("Estado",      "col.prendac.estado",    "Estado");
            H("Activa",      "col.prendac.activa",    "Activa");
            if (dgvVersiones.Columns.Contains("Activa")) dgvVersiones.Columns["Activa"].FillWeight = 50;
            if (dgvVersiones.Columns.Contains("Talle")) dgvVersiones.Columns["Talle"].FillWeight = 50;
        }

        private string TextoOperacion(char op)
        {
            switch (op)
            {
                case BE.VersionPrenda.OperacionAlta:         return Tr("prendac.op.alta",         "Alta");
                case BE.VersionPrenda.OperacionReactivacion: return Tr("prendac.op.reactivacion", "Reactivación");
                default:                                     return Tr("prendac.op.modificacion", "Modificación");
            }
        }

        private string TextoEstado(BE.EstadoPrenda estado)
        {
            switch (estado)
            {
                case BE.EstadoPrenda.Disponible: return Tr("prenda.disponible", "Disponible");
                case BE.EstadoPrenda.EnUso:      return Tr("prenda.enuso",      "En Uso");
                case BE.EstadoPrenda.EnLimpieza: return Tr("prenda.enlimpieza", "En Limpieza");
                case BE.EstadoPrenda.Baja:       return Tr("prenda.baja",       "Baja");
                default:                         return estado.ToString();
            }
        }

        private void DgvVersiones_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _versiones.Count) return;
            if (VersionDeFila(e.RowIndex)?.Activo == true)
            {
                if (_negrita == null)
                {
                    _negrita = new System.Drawing.Font(dgvVersiones.Font, System.Drawing.FontStyle.Bold);
                    Disposed += (s, a) => _negrita.Dispose();
                }
                e.CellStyle.Font = _negrita;
            }
        }
        private System.Drawing.Font _negrita;

        private BE.VersionPrenda VersionDeFila(int fila)
        {
            if (fila < 0 || fila >= dgvVersiones.Rows.Count) return null;
            object id = dgvVersiones.Rows[fila].Cells["IdPrendaC"].Value;
            return id == null ? null : _versiones.Find(v => v.IdPrendaC == Convert.ToInt32(id));
        }

        private BE.VersionPrenda VersionSeleccionada() =>
            dgvVersiones.SelectedRows.Count > 0 ? VersionDeFila(dgvVersiones.SelectedRows[0].Index) : null;

        private void DgvVersiones_SelectionChanged(object sender, EventArgs e) => ActualizarBoton();

        private void ActualizarBoton()
        {
            var v = VersionSeleccionada();
            var activa = _versiones.Find(x => x.Activo);
            bool baja = activa != null && activa.Estado == BE.EstadoPrenda.Baja;
            btnReactivar.Enabled = v != null && !v.Activo && !baja;
        }

        private void BtnReactivar_Click(object sender, EventArgs e)
        {
            var v = VersionSeleccionada();
            if (v == null || v.Activo) return;

            string pregunta = Tr("conf.prendac.reactivar",
                "¿Reactivar la versión del {0} de «{1}»? La prenda vuelve a esos datos de catálogo (nombre, descripción, talle, color, categoría y precio de reposición); el estado no cambia.",
                new object[] { v.FechaCambio.ToString("g"), v.Nombre });
            if (!ConfirmarSiNo(pregunta, Tr("conf.prendac.reactivar.tit", "Reactivar versión"), porDefectoNo: true))
                return;

            try
            {
                _bll.ReactivarVersion(this.Text, v.IdPrendaC);
                HuboReactivacion = true;
                CargarVersiones();
                MostrarOk(Tr("msg.prendac.reactivada", "Versión del {0} reactivada: se registró como una versión nueva.",
                    new object[] { v.FechaCambio.ToString("g") }));
            }
            catch (Exception ex)
            {
                MostrarError(ex);
                CargarVersiones();
            }
        }
    }
}
