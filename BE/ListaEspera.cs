using System;

namespace BE
{
    public class ListaEspera
    {
        public int IdListaEspera { get; set; }
        public int IdPrenda { get; set; }
        public int IdCliente { get; set; }

        public string NombrePrenda { get; set; }

        public string NombreCliente { get; set; }

        public DateTime FechaAlta { get; set; }
        public EstadoListaEspera Estado { get; set; }
        public DateTime? FechaLimiteReserva { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public string Actor { get; set; }

        public bool ReservaVigente =>
            Estado == EstadoListaEspera.Reservada &&
            FechaLimiteReserva.HasValue && FechaLimiteReserva.Value > DateTime.Now;

        public bool PuedeCancelarse() =>
            Estado == EstadoListaEspera.Pendiente || Estado == EstadoListaEspera.Reservada;

        public bool ReservaExpirada =>
            Estado == EstadoListaEspera.Reservada &&
            FechaLimiteReserva.HasValue && FechaLimiteReserva.Value <= DateTime.Now;
    }
}
