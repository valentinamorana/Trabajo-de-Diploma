using System;
using System.Collections.Generic;
using System.Linq;

namespace BE
{
    public class ResultadoPromocion
    {
        public int IdPromocion { get; set; }
        public string Nombre { get; set; }
        public EstadoPromocion Estado { get; set; }
        public int IdPlan { get; set; }
        public string NombrePlan { get; set; }

        public bool NoSePudoCalcular { get; set; }

        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }

        public DateTime AnteriorDesde => Desde.AddDays(-Dias);
        public int Dias => Math.Max(1, (int)Math.Ceiling((Hasta - Desde).TotalDays));

        public ConteoMovimientos Durante { get; set; } = new ConteoMovimientos();
        public ConteoMovimientos Antes { get; set; } = new ConteoMovimientos();

        public int VariacionBajas => Durante.Bajas - Antes.Bajas;
        public int VariacionCambiosDePlan => Durante.CambiosDePlan - Antes.CambiosDePlan;
        public int VariacionPausas => Durante.Pausas - Antes.Pausas;
        public int VariacionRenovaciones => Durante.Renovaciones - Antes.Renovaciones;

        public int ClientesEnJuego { get; set; }
        public int ClientesRetenidos { get; set; }
        public int ClientesEnJuegoAntes { get; set; }
        public int ClientesRetenidosAntes { get; set; }

        public decimal? TasaRetencionReal => Porcentaje(ClientesRetenidos, ClientesEnJuego);

        public decimal? TasaRetencionAntes => Porcentaje(ClientesRetenidosAntes, ClientesEnJuegoAntes);

        public decimal? MejoraRetencion =>
            TasaRetencionReal.HasValue && TasaRetencionAntes.HasValue
                ? TasaRetencionReal.Value - TasaRetencionAntes.Value
                : (decimal?)null;

        public decimal? TasaRetencionEsperada { get; set; }

        public bool RetuvoClientes() => ClientesRetenidos > 0;

        public bool? CumplioRetencionEsperada() =>
            MejoraRetencion.HasValue && TasaRetencionEsperada.HasValue
                ? MejoraRetencion.Value >= TasaRetencionEsperada.Value
                : (bool?)null;

        private static decimal? Porcentaje(int parte, int total) =>
            total > 0 ? Math.Round(parte * 100m / total, 2) : (decimal?)null;

        public static ConteoMovimientos Contar(IEnumerable<DecisionRenovacion> decisiones) =>
            new ConteoMovimientos
            {
                Bajas        = decisiones.Count(d => d.Resultado == EstadoRenovacion.Baja),
                CambiosDePlan = decisiones.Count(d => d.Resultado == EstadoRenovacion.CambioPlan),
                Pausas       = decisiones.Count(d => d.Resultado == EstadoRenovacion.Pausada),
                Renovaciones = decisiones.Count(d => d.Resultado == EstadoRenovacion.Renovada)
            };

        public void CalcularRetencion(IEnumerable<DecisionRenovacion> decisionesDurante,
                                      IEnumerable<DecisionRenovacion> decisionesAntes = null)
        {
            (ClientesEnJuego, ClientesRetenidos) = Retencion(decisionesDurante);
            (ClientesEnJuegoAntes, ClientesRetenidosAntes) = Retencion(decisionesAntes ?? Enumerable.Empty<DecisionRenovacion>());
        }

        private static (int enJuego, int retenidos) Retencion(IEnumerable<DecisionRenovacion> decisiones)
        {
            var ultimaPorCliente = decisiones
                .GroupBy(d => d.IdCliente)
                .Select(g => g.OrderBy(d => d.Fecha).Last())
                .ToList();
            return (ultimaPorCliente.Count, ultimaPorCliente.Count(d => d.EsRetencion()));
        }
    }

    public class ConteoMovimientos
    {
        public int Bajas { get; set; }
        public int CambiosDePlan { get; set; }
        public int Pausas { get; set; }
        public int Renovaciones { get; set; }
    }

    public class DecisionRenovacion
    {
        public int IdCliente { get; set; }
        public DateTime Fecha { get; set; }
        public EstadoRenovacion Resultado { get; set; }

        public bool EsRetencion() => Resultado == EstadoRenovacion.Renovada || Resultado == EstadoRenovacion.Pausada;
    }
}
