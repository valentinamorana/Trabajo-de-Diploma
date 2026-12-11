using System;

namespace BE
{
    public class Cobro
    {
        public int IdCobro { get; set; }
        public int IdCliente { get; set; }

        public string NombreCliente { get; set; }

        public decimal Importe { get; set; }
        public DateTime FechaDeteccion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public EstadoCobro Resultado { get; set; }
        public string Actor { get; set; }

        public int? IdMedioPago { get; set; }
        public string NombreMedioPago { get; set; }
        public string NumeroComprobante { get; set; }
        public Builders.ModalidadCobro? Modalidad { get; set; }
        public decimal? DescuentoAplicado { get; set; }
        public int? IdPromocion { get; set; }
    }
}
