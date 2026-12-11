using System;
using System.Collections.Generic;

namespace BE
{
    public enum IndicadorMeta
    {
        Mrr = 0,
        PorcentajeBajas = 1,
        OcupacionStock = 2
    }

    public enum SentidoMeta
    {
        MayorEsMejor = 0,
        MenorEsMejor = 1
    }

    public enum EstadoMeta
    {
        Cumplida = 0,
        EnCamino = 1,
        EnRiesgo = 2,
        NoCumplida = 3,
        SinDatos = 4,
        Pendiente = 5
    }

    public class MetaComercial
    {
        public int IdMeta { get; set; }
        public DateTime Periodo { get; set; }
        public IndicadorMeta Indicador { get; set; }
        public decimal ValorObjetivo { get; set; }
        public SentidoMeta Sentido { get; set; }
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public DateTime Fecha { get; set; }

        public static DateTime InicioDeMes(DateTime dia) => new DateTime(dia.Year, dia.Month, 1);
    }

    public class PuntoMeta
    {
        public DateTime Mes { get; set; }
        public decimal? Real { get; set; }
        public decimal? Objetivo { get; set; }
        public decimal? Proyeccion { get; set; }
        public bool EsMesEnCurso { get; set; }
    }

    public class SeguimientoMeta
    {
        public MetaComercial Meta { get; set; }
        public TextoTraducible NombreIndicador { get; set; }
        public UnidadKpi Unidad { get; set; }
        public decimal? ValorActual { get; set; }
        public decimal? Proyeccion { get; set; }
        public decimal? AvancePorcentaje { get; set; }
        public EstadoMeta Estado { get; set; }
        public bool EsMesEnCurso { get; set; }
        public int DiasTranscurridos { get; set; }
        public int DiasDelMes { get; set; }
        public TextoTraducible Explicacion { get; set; }
        public List<PuntoMeta> Serie { get; set; } = new List<PuntoMeta>();

        public bool RequiereAccion => Estado == EstadoMeta.EnRiesgo
            || (Estado == EstadoMeta.NoCumplida && EsMesEnCurso);
    }

    public class ResumenAvisosComerciales
    {
        public int RecomendacionesAlta { get; set; }
        public int PospuestasVencidas { get; set; }
        public int MetasEnRiesgo { get; set; }
        public List<TextoTraducible> Destacados { get; set; } = new List<TextoTraducible>();

        public bool HayAlgo => RecomendacionesAlta > 0 || PospuestasVencidas > 0 || MetasEnRiesgo > 0;
    }
}
