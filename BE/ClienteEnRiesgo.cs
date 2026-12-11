using System;

namespace BE
{
    public class ClienteEnRiesgo
    {
        public int IdCliente { get; set; }
        public string NombreCliente { get; set; }
        public int? IdPlan { get; set; }
        public string NombrePlan { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public DateTime? FechaUltimoPedido { get; set; }

        public string Estrategia { get; set; }

        public string Motivo { get; set; }

        public string Clave { get; set; }

        public object[] Args { get; set; }
    }
}
