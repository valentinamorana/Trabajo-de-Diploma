using System;
using System.Collections.Generic;

namespace BE
{
    public enum UnidadKpi
    {
        Moneda = 0,
        Porcentaje = 1,
        Cantidad = 2
    }

    public enum TendenciaKpi
    {
        SinDato = 0,
        Sube = 1,
        Baja = 2,
        Estable = 3
    }

    public class KpiComercial
    {
        public string Clave { get; set; }
        public TextoTraducible Nombre { get; set; }
        public UnidadKpi Unidad { get; set; }
        public decimal Valor { get; set; }
        public decimal? ValorAnterior { get; set; }
        public bool SubirEsBueno { get; set; }

        public decimal? Variacion { get; set; }
        public decimal? VariacionPorcentual { get; set; }
        public TendenciaKpi Tendencia { get; set; }
        public bool? EsFavorable { get; set; }
        public TextoTraducible Interpretacion { get; set; }
    }

    public class PuntoMensual
    {
        public DateTime Mes { get; set; }
        public decimal Altas { get; set; }
        public decimal Bajas { get; set; }
        public decimal Ingresos { get; set; }
        public bool EsProyeccion { get; set; }
        public bool EsParcial { get; set; }
    }

    public class StockCategoria
    {
        public string Categoria { get; set; }
        public int Disponibles { get; set; }
        public int EnUso { get; set; }
        public int EnLimpieza { get; set; }
        public int Total => Disponibles + EnUso + EnLimpieza;
    }

    public class PanelComercial
    {
        public DateTime FechaGeneracion { get; set; }
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public DateTime AnteriorDesde { get; set; }
        public DateTime AnteriorHasta { get; set; }
        public int? IdPlan { get; set; }
        public string NombrePlan { get; set; }

        public List<KpiComercial> Kpis { get; set; } = new List<KpiComercial>();
        public List<PuntoMensual> Tendencia { get; set; } = new List<PuntoMensual>();
        public decimal? R2Ingresos { get; set; }
        public List<MetricaAbandonoPlan> RiesgoPorPlan { get; set; } = new List<MetricaAbandonoPlan>();
        public List<StockCategoria> StockPorCategoria { get; set; } = new List<StockCategoria>();
        public List<RotacionPrenda> MasPedidas { get; set; } = new List<RotacionPrenda>();
        public List<RotacionPrenda> MenosPedidas { get; set; } = new List<RotacionPrenda>();

        public ContextoComercial Contexto { get; set; }
        public List<TextoTraducible> Avisos { get; set; } = new List<TextoTraducible>();

        public KpiComercial Kpi(string clave) => Kpis.Find(k => k.Clave == clave);
    }
}
