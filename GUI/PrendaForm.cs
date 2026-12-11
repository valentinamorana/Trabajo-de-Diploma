using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class PrendaForm : FormBase
    {
        public BE.Prenda PrendaEditada { get; private set; }

        public Action<BE.Prenda> Guardar { get; set; }

        private readonly bool _esEdicion;
        private readonly BE.Prenda _original;

        protected override Label MensajeLabel => lblMensaje;

        public PrendaForm() : this(null) { }

        public PrendaForm(BE.Prenda prenda)
        {
            InitializeComponent();
            _esEdicion = prenda != null;
            _original  = prenda;

            AplicarIdioma(GestorIdioma.IdiomaActual);
            CargarCategorias();

            if (_esEdicion) CargarDatos();
        }

        private void CargarCategorias()
        {
            cmbCategoria.Items.Clear();
            try
            {
                foreach (string categoria in new BLL.Prenda().ObtenerCategoriasParaEditar(_original?.Categoria))
                    cmbCategoria.Items.Add(categoria);
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void AplicarIdioma(Idioma idioma)
        {
            var t = Traductor.ObtenerTraducciones(idioma);

            this.Text = _esEdicion
                ? Tr("frm.editarprenda", "Editar Prenda")
                : Tr("frm.nuevaprenda",  "Nueva Prenda");

            btnGuardar.Text = _esEdicion
                ? Tr("btn.guardar.cambios", "Guardar Cambios")
                : Tr("btn.agregar.prenda",  "Agregar Prenda");

            Aplicar(lblNombre,     t);
            Aplicar(lblDescripcion,t);
            Aplicar(lblTalle,      t);
            Aplicar(lblColor,      t);
            Aplicar(lblCategoria,  t);
            Aplicar(lblPrecioReposicion, t);
            Aplicar(btnCancelar,   t);
        }

        private static void Aplicar(Control c, IDictionary<string, Traduccion> t)
        {
            if (c?.Tag != null && t.ContainsKey(c.Tag.ToString()))
                c.Text = t[c.Tag.ToString()].Texto;
        }

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void CargarDatos()
        {
            txtNombre.Text = _original.Nombre;
            txtDescripcion.Text = _original.Descripcion ?? "";
            txtColor.Text = _original.Color ?? "";

            int idxTalle = cmbTalle.Items.IndexOf(_original.Talle ?? "");
            cmbTalle.SelectedIndex = idxTalle >= 0 ? idxTalle : 2;

            int idxCat = -1;
            for (int i = 0; i < cmbCategoria.Items.Count; i++)
                if (string.Equals(cmbCategoria.Items[i]?.ToString(), (_original.Categoria ?? "").Trim(), StringComparison.CurrentCultureIgnoreCase))
                { idxCat = i; break; }
            cmbCategoria.SelectedIndex = idxCat;

            numPrecioReposicion.Value = _original.PrecioReposicion.HasValue
                ? Math.Min(_original.PrecioReposicion.Value, numPrecioReposicion.Maximum)
                : 0;
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = string.Empty;
            try
            {
                PrendaEditada = new BE.Prenda
                {
                    IdPrenda = _esEdicion ? _original.IdPrenda : 0,
                    Nombre = txtNombre.Text.Trim(),
                    Descripcion = string.IsNullOrWhiteSpace(txtDescripcion.Text) ? null : txtDescripcion.Text.Trim(),
                    Talle = cmbTalle.SelectedItem?.ToString(),
                    Color = string.IsNullOrWhiteSpace(txtColor.Text) ? null : txtColor.Text.Trim(),
                    Categoria = cmbCategoria.SelectedItem?.ToString(),
                    Estado = _esEdicion ? _original.Estado : default(BE.EstadoPrenda),
                    FechaAlta = _esEdicion ? _original.FechaAlta : default(DateTime),
                    PrecioReposicion = numPrecioReposicion.Value > 0 ? numPrecioReposicion.Value : (decimal?)null
                };

                Guardar?.Invoke(PrendaEditada);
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
