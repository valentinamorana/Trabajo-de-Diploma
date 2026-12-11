using System;

namespace BE
{
    public class Contratacion
    {
        public const int MaxIntentosPago = 3;

        public int IdContratacion { get; set; }
        public int IdCliente { get; set; }
        public int IdPlan { get; set; }
        public int IdVendedor { get; set; }
        public int? IdCaja { get; set; }
        public Builders.ModalidadCobro Modalidad { get; set; }
        public EstadoContratacion Estado { get; set; } = EstadoContratacion.PendientePago;
        public DateTime FechaAlta { get; set; }
        public DateTime? FechaResolucion { get; set; }

        public int? IdMedioPago { get; set; }

        public string NumeroComprobante { get; set; }
        public DateTime? FechaComprobante { get; set; }

        public decimal? Importe { get; set; }

        public decimal? DescuentoAplicado { get; set; }

        public int? IdPromocion { get; set; }

        public decimal? CreditoCambioPlan { get; set; }

        public string MotivoAnulacion { get; set; }

        public int? IdPlanCuotas { get; set; }

        public decimal? RecargoCuotas { get; set; }

        public int? CantidadCuotas { get; set; }
        public decimal? RecargoPorcentaje { get; set; }

        public decimal? TotalAbonado => Importe.HasValue ? Importe.Value + (RecargoCuotas ?? 0m) : (decimal?)null;

        public decimal? ValorCuota => TotalAbonado.HasValue && (CantidadCuotas ?? 1) > 1
            ? Math.Round(TotalAbonado.Value / CantidadCuotas.Value, 2, MidpointRounding.AwayFromZero)
            : (decimal?)null;

        public DateTime? VigenciaDesde { get; set; }
        public DateTime? VigenciaHasta { get; set; }

        public int? IdReferenteAcreditado { get; set; }

        public int IntentosPago { get; set; }

        public string NombreCliente { get; set; }
        public string NombrePlan { get; set; }
        public string NombreMedioPago { get; set; }
        public string NombreVendedor { get; set; }
        public string NombreCaja { get; set; }
        public string NombreReferenteAcreditado { get; set; }

        public decimal? PrecioMensual { get; set; }

        public decimal MontoPlan { get; set; }

        public bool PuedeCobrarse() => Estado == EstadoContratacion.PendientePago;
        public bool EstaPagada()    => Estado == EstadoContratacion.Pagada;
        public bool EstaCancelada() => Estado == EstadoContratacion.Cancelada;
        public bool TieneIntentos() => IntentosPago > 0;

        public bool PuedeResolverla(int idEmpleado) => IdVendedor != idEmpleado;

        public bool UsuarioPuedeCobrar { get; set; }

        public bool TransicionValida(EstadoContratacion destino)
        {
            switch (Estado)
            {
                case EstadoContratacion.PendientePago:
                    return destino == EstadoContratacion.Pagada || destino == EstadoContratacion.Cancelada;
                case EstadoContratacion.Pagada:
                    return destino == EstadoContratacion.PendientePago;
                default:
                    return false;
            }
        }
    }
}
