using System;

namespace BE
{
    public class Renovacion
    {
        public int IdRenovacion { get; set; }
        public int IdCliente { get; set; }

        public string NombreCliente { get; set; }

        public int? IdPlanAnterior { get; set; }
        public int? IdPlanNuevo { get; set; }
        public DateTime FechaDeteccion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public EstadoRenovacion Resultado { get; set; }
        public string Actor { get; set; }
    }
}
