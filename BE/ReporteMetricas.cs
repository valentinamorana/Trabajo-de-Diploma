using System;
using System.Collections.Generic;

namespace BE
{
    public class ReporteMetricas
    {
        public DateTime Fecha { get; set; }
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public List<MetricaImpactoPromocion> ImpactoPromociones { get; set; } = new List<MetricaImpactoPromocion>();
        public List<MetricaAbandonoPlan> AbandonoPorPlan { get; set; } = new List<MetricaAbandonoPlan>();
        public List<MetricaRotacionCategoria> RotacionPorCategoria { get; set; } = new List<MetricaRotacionCategoria>();
        public List<CandidataSugerencia> Oportunidades { get; set; } = new List<CandidataSugerencia>();

        public List<ResultadoPromocion> ResultadoPromociones { get; set; } = new List<ResultadoPromocion>();

        public bool ResultadoNoDisponible { get; set; }

        public bool HayOportunidad() => Oportunidades != null && Oportunidades.Count > 0;
    }

    public class MetricaImpactoPromocion
    {
        public int IdPromocion { get; set; }
        public string Nombre { get; set; }
        public EstadoPromocion Estado { get; set; }
        public int Cobros { get; set; }
        public decimal TotalDescontado { get; set; }
        public decimal TotalCobrado { get; set; }
    }

    public class MetricaAbandonoPlan
    {
        public int IdPlan { get; set; }
        public string NombrePlan { get; set; }
        public int ClientesEnRiesgo { get; set; }
        public decimal IngresoMensualEnRiesgo { get; set; }
    }

    public class MetricaRotacionCategoria
    {
        public string Categoria { get; set; }
        public int PrendasBajaDemanda { get; set; }
        public int PrendasAltaDemanda { get; set; }

        public string EjemplosBajaDemanda { get; set; }

        public bool EsOportunidad { get; set; }
    }
}
