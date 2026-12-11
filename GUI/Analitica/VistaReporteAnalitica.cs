using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Servicios.Multiidioma;

namespace GUI.Analitica
{
    internal abstract class VistaReporteAnalitica
    {
        private Control _filtros;
        private bool _filtrosCreados;

        public abstract BE.ReporteAnalitica Tipo { get; }

        public abstract string Titulo { get; }

        public abstract string NombreArchivo { get; }

        public abstract string[] Encabezados { get; }

        public abstract Exportacion.GeneradorReporte CrearGenerador();

        public abstract ResultadoVistaReporte Generar();

        public Control Filtros
        {
            get
            {
                if (!_filtrosCreados)
                {
                    _filtros = CrearFiltros();
                    _filtrosCreados = true;
                    Traducir();
                }
                return _filtros;
            }
        }

        protected virtual Control CrearFiltros() => null;

        public bool FiltrosCreados => _filtrosCreados;

        public bool Cargada { get; private set; }

        public bool AsegurarCargada()
        {
            if (Cargada) return false;
            _ = Filtros;
            Cargar();
            Cargada = true;
            return true;
        }

        public virtual void Traducir() { }

        public virtual void Cargar() { }

        public override string ToString() => Titulo;

        protected static string Tr(string clave, string fallback, object[] args = null)
            => Traductor.Resolver(clave, fallback, args, GestorIdioma.IdiomaActual);

        protected DataTable NuevaTabla()
        {
            var tabla = new DataTable();
            foreach (var h in Encabezados) tabla.Columns.Add(h);
            return tabla;
        }

        protected static Panel FilaFiltro(Label etiqueta, Control control)
        {
            var panel = new Panel { Height = 30, Width = 840, Margin = Padding.Empty };
            etiqueta.AutoSize = true;
            etiqueta.Location = new Point(0, 3);
            control.Location = new Point(135, 0);
            panel.Controls.Add(etiqueta);
            panel.Controls.Add(control);
            return panel;
        }
    }

    internal sealed class ResultadoVistaReporte
    {
        public DataTable Tabla { get; set; }
        public int Cantidad { get; set; }
        public string Mensaje { get; set; }
        public Color ColorMensaje { get; set; }
    }
}
