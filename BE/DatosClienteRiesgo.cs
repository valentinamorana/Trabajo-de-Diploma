using System;

namespace BE
{
    public class DatosClienteRiesgo
    {
        public Cliente Cliente { get; set; }

        public DateTime? FechaUltimoPedido { get; set; }

        public int? DiasSinActividad =>
            FechaUltimoPedido.HasValue
                ? (int)(DateTime.Today - FechaUltimoPedido.Value.Date).TotalDays
                : (int?)null;

        public int DiasDesdeAlta => (int)(DateTime.Today - Cliente.FechaAlta.Date).TotalDays;
    }
}
