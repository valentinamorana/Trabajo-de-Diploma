using System;

namespace BE
{
    public class CargoPrenda
    {
        public int IdCargo { get; set; }
        public int IdPrenda { get; set; }
        public string NombrePrenda { get; set; }
        public int IdCliente { get; set; }
        public string NombreCliente { get; set; }
        public string Motivo { get; set; }
        public decimal Monto { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaCobro { get; set; }
        public string Actor { get; set; }
        public EstadoCargo Estado { get; set; }
    }
}
