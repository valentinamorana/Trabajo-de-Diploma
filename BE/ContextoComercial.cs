using System;
using System.Collections.Generic;

namespace BE
{
    public class ClienteComercial
    {
        public int IdCliente { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Email { get; set; }
        public int? IdPlan { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public DateTime? FechaPausaHasta { get; set; }
        public DateTime? FechaLimiteGracia { get; set; }
        public int PrendasEnUso { get; set; }
        public string NombreCompleto => $"{Apellido}, {Nombre}".Trim(' ', ',');

        public bool PagaAl(DateTime dia) =>
            IdPlan.HasValue
            && !Cliente.PausaVigente(FechaPausaHasta, dia)
            && !Cliente.VencimientoExpiradoAl(FechaVencimiento, dia)
            && !Cliente.SuspendidoPorPagoAl(FechaLimiteGracia, dia);
    }

    public class MovimientoSuscripcion
    {
        public int IdCliente { get; set; }
        public int? IdPlanAnterior { get; set; }
        public int? IdPlanNuevo { get; set; }
        public DateTime Fecha { get; set; }
        public EstadoRenovacion Resultado { get; set; }
    }

    public class AltaSuscripcion
    {
        public int IdCliente { get; set; }
        public int? IdPlan { get; set; }
        public DateTime Fecha { get; set; }
    }

    public class CobroComercial
    {
        public DateTime Fecha { get; set; }
        public decimal Importe { get; set; }
        public decimal Descuento { get; set; }
        public int? IdPromocion { get; set; }
        public int? IdPlan { get; set; }
    }

    public class PrendaComercial
    {
        public int IdPrenda { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; }
        public string Talle { get; set; }
        public EstadoPrenda Estado { get; set; }
        public DateTime FechaAlta { get; set; }
        public decimal? PrecioReposicion { get; set; }
        public int PedidosPeriodo { get; set; }
        public int EnListaEspera { get; set; }
    }

    public class MetricaPlanComercial
    {
        public int IdPlan { get; set; }
        public string Nombre { get; set; }
        public decimal Precio { get; set; }
        public int LimitePrendas { get; set; }
        public int ClientesActivos { get; set; }
        public int ClientesFinPeriodo { get; set; }
        public int ClientesInicio { get; set; }
        public int Bajas { get; set; }
        public int ClientesInicioAnterior { get; set; }
        public int BajasAnterior { get; set; }
        public decimal? Churn { get; set; }
        public decimal? ChurnAnterior { get; set; }
        public int ClientesEnRiesgo { get; set; }
        public decimal IngresoEnRiesgo => ClientesEnRiesgo * Precio;
        public decimal? RetencionHistorica { get; set; }
        public int PromocionesMedidas { get; set; }
        public bool TienePromocionVigente { get; set; }
    }

    public class ClienteVencimiento
    {
        public int IdCliente { get; set; }
        public string Nombre { get; set; }
        public string Email { get; set; }
        public int? IdPlan { get; set; }
        public string NombrePlan { get; set; }
        public decimal Precio { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public int DiasRestantes { get; set; }
        public bool Vencida => DiasRestantes < 0;
    }

    public class ContextoComercial
    {
        public DateTime Hoy { get; set; }
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public int DiasPeriodo => Math.Max(1, (int)(Hasta.Date - Desde.Date).TotalDays + 1);

        public Dictionary<string, decimal> Umbrales { get; set; } = new Dictionary<string, decimal>();

        public List<MetricaPlanComercial> Planes { get; set; } = new List<MetricaPlanComercial>();
        public List<ClienteComercial> Clientes { get; set; } = new List<ClienteComercial>();
        public List<ClienteVencimiento> Vencimientos { get; set; } = new List<ClienteVencimiento>();
        public List<PrendaComercial> Prendas { get; set; } = new List<PrendaComercial>();
        public List<TiempoMantenimientoPrenda> Mantenimientos { get; set; } = new List<TiempoMantenimientoPrenda>();
        public List<MedicionPromocion> Promociones { get; set; } = new List<MedicionPromocion>();

        public decimal TicketPromedio { get; set; }
        public decimal OcupacionPorcentaje { get; set; }

        public decimal Umbral(string clave, decimal porDefecto)
            => Umbrales != null && Umbrales.TryGetValue(clave, out var v) ? v : porDefecto;
    }
}
