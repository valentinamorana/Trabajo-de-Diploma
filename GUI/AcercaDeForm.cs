using System;
using System.IO;
using System.Reflection;
using Servicios.Multiidioma;

namespace GUI
{
    public partial class AcercaDeForm : FormBase, IIdiomaObserver
    {
        private const string Autora = "Valentina Morana";

        public AcercaDeForm()
        {
            InitializeComponent();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Traducir();
            ActiveControl = btnCerrar;
        }

        public void UpdateLanguage(Idioma idioma) => Traducir();

        private void Traducir()
        {
            Text                     = Tr("ux.acercade.titulo", "Acerca de WardrobeFlow");
            lblProducto.Text         = NombreDelProducto();
            lblDescripcion.Text      = Tr("ux.acercade.descripcion", "Gestión de suscripciones de alquiler de indumentaria.");

            lblVersion.Text          = Tr("ux.acercade.version", "Versión");
            lblCompilacion.Text      = Tr("ux.acercade.compilacion", "Compilación");
            lblServidor.Text         = Tr("ux.acercade.servidor", "Servidor");
            lblBaseDatos.Text        = Tr("ux.acercade.basedatos", "Base de datos");
            lblAutora.Text           = Tr("ux.acercade.autora", "Autora");

            string noDisponible      = Tr("ux.acercade.nodisponible", "No disponible");
            DateTime? compilacion    = FechaDelEjecutable();
            lblVersionValor.Text     = VersionDelProducto();
            lblCompilacionValor.Text = compilacion.HasValue ? compilacion.Value.ToShortDateString() : noDisponible;
            lblServidorValor.Text    = ValorODefecto(BLL.Configuracion.ServidorConfigurado(), noDisponible);
            lblBaseDatosValor.Text   = ValorODefecto(BLL.Configuracion.BaseDeDatosConfigurada(), noDisponible);
            lblAutoraValor.Text      = Autora;

            lblTrabajo.Text          = Tr("ux.acercade.trabajo", "Trabajo de Diploma – Ingeniería en Sistemas – UAI – 2026");
            btnCerrar.Text           = Tr("btn.cerrar", "Cerrar");
        }

        private static string ValorODefecto(string valor, string porDefecto)
            => string.IsNullOrWhiteSpace(valor) || valor == "?" ? porDefecto : valor.Trim();

        private static string NombreDelProducto()
        {
            try
            {
                var producto = (AssemblyProductAttribute)Attribute.GetCustomAttribute(
                    typeof(AcercaDeForm).Assembly, typeof(AssemblyProductAttribute));
                if (producto != null && !string.IsNullOrWhiteSpace(producto.Product)) return producto.Product.Trim();
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[AcercaDeForm] Producto: " + ex.Message); }
            return "WardrobeFlow";
        }

        private static string VersionDelProducto()
        {
            try
            {
                Version version = typeof(AcercaDeForm).Assembly.GetName().Version;
                if (version != null) return version.ToString(3);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[AcercaDeForm] Versión: " + ex.Message); }
            return "?";
        }

        private static DateTime? FechaDelEjecutable()
        {
            try
            {
                string ruta = typeof(AcercaDeForm).Assembly.Location;
                if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta)) return File.GetLastWriteTime(ruta);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[AcercaDeForm] Fecha del ejecutable: " + ex.Message); }
            return null;
        }
    }
}
