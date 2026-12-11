using System;
using System.Collections.Generic;

namespace BE
{
    public class Pedido
    {
        public int IdPedido { get; set; }

        public int IdCliente { get; set; }

        public int IdEmpleado { get; set; }

        public EstadoPedido Estado { get; set; } = EstadoPedido.Pendiente;

        public DateTime FechaPedido { get; set; }
        public DateTime? FechaDespacho { get; set; }

        public DateTime? FechaEntrega { get; set; }

        public DateTime? FechaDevolucion { get; set; }

        public bool CerradoPorPerdida { get; set; }

        public string MotivoCancelacion { get; set; }

        public DateTime? FechaEnvioControl { get; set; }

        public DateTime? FechaControl { get; set; }
        public int? IdEmpleadoControl { get; set; }
        public string NombreEmpleadoControl { get; set; }

        public DateTime? FechaSeparacion { get; set; }

        public DateTime? FechaFormalizacion { get; set; }

        public string MotivoDesistimiento { get; set; }
        public EtapaDesistimiento? EtapaDesistimiento { get; set; }

        public string NombreCliente { get; set; }

        public string NombreEmpleado { get; set; }

        public List<Prenda> Prendas { get; set; } = new List<Prenda>();

        public List<int> PrendasConfirmadas { get; set; } = new List<int>();

        public int? CantidadPrendasEnLista { get; set; }

        public int CantidadPrendas => CantidadPrendasEnLista ?? Prendas?.Count ?? 0;

        public bool TodasConfirmadas =>
            Prendas != null && Prendas.Count > 0 && Prendas.TrueForAll(p => PrendasConfirmadas.Contains(p.IdPrenda));

        public int DiasDesdeAlta => (int)(DateTime.Today - FechaPedido.Date).TotalDays;

        public bool EsUrgentePorAntiguedad => DiasDesdeAlta >= 2;

        public bool PuedeCancelarse() => Estado == EstadoPedido.Pendiente || Estado == EstadoPedido.Separado
                                      || Estado == EstadoPedido.EnControlStock;

        public bool PuedeDespachar() => Estado == EstadoPedido.Pendiente;

        public bool PuedeEntregarse() => Estado == EstadoPedido.Despachado;

        public bool PuedeDesCancelarse() => Estado == EstadoPedido.Cancelado;

        public bool PuedeDevolverse() => Estado == EstadoPedido.Entregado && !FechaDevolucion.HasValue;

        public bool FueDevuelto => FechaDevolucion.HasValue;

        public bool EnPoderDelCliente => Estado == EstadoPedido.Entregado && !FechaDevolucion.HasValue;

        public int? DiasEnPoderDelCliente(DateTime hoy) =>
            EnPoderDelCliente && FechaEntrega.HasValue
                ? (int?)Math.Max(0, (int)(hoy.Date - FechaEntrega.Value.Date).TotalDays)
                : null;

        public bool TieneNotificacionEnvio() => Estado == EstadoPedido.Despachado || Estado == EstadoPedido.Entregado;

        public bool EsDelCicloLogistico() =>
            Estado == EstadoPedido.Pendiente || Estado == EstadoPedido.Despachado ||
            Estado == EstadoPedido.Entregado || Estado == EstadoPedido.Cancelado;

        public bool PuedeControlarse() => Estado == EstadoPedido.EnControlStock;

        public bool PuedeSepararse() => Estado == EstadoPedido.EnControlStock && TodasConfirmadas;

        public bool TieneFaltantesInformados() => Estado == EstadoPedido.ConFaltantes;

        public bool TodaviaSinPrendasSeparadas() =>
            Estado == EstadoPedido.EnControlStock || Estado == EstadoPedido.ConFaltantes;

        public bool PuedeAjustarse() => Estado == EstadoPedido.ConFaltantes;

        public bool PuedeDesistirse() => Estado == EstadoPedido.ConFaltantes;

        public bool PuedeFormalizarse() => Estado == EstadoPedido.Separado;

        public bool EstaFormalizado() =>
            FechaFormalizacion.HasValue &&
            (Estado == EstadoPedido.Pendiente || Estado == EstadoPedido.Despachado ||
             Estado == EstadoPedido.Entregado);

        public bool EsActivo() =>
            Estado == EstadoPedido.EnControlStock || Estado == EstadoPedido.ConFaltantes ||
            Estado == EstadoPedido.Separado       || Estado == EstadoPedido.Pendiente    ||
            Estado == EstadoPedido.Despachado;

        public bool TransicionValida(EstadoPedido destino)
        {
            switch (Estado)
            {
                case EstadoPedido.EnControlStock:
                    return destino == EstadoPedido.ConFaltantes
                        || destino == EstadoPedido.Separado
                        || destino == EstadoPedido.Cancelado;

                case EstadoPedido.ConFaltantes:
                    return destino == EstadoPedido.EnControlStock
                        || destino == EstadoPedido.Desistido;

                case EstadoPedido.Separado:
                    return destino == EstadoPedido.Pendiente
                        || destino == EstadoPedido.Cancelado;

                case EstadoPedido.Pendiente:
                    return destino == EstadoPedido.Despachado
                        || destino == EstadoPedido.Cancelado;

                case EstadoPedido.Despachado:
                    return destino == EstadoPedido.Entregado;

                case EstadoPedido.Cancelado:
                    return destino == EstadoPedido.EnControlStock;

                case EstadoPedido.Entregado:
                case EstadoPedido.Desistido:
                    return false;

                default:
                    return false;
            }
        }
    }
}
