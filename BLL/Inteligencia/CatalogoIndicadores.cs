using System;
using System.Collections.Generic;
using System.Linq;
using BLL.Inteligencia.Reglas;

namespace BLL.Inteligencia
{
    public static class CatalogoIndicadores
    {
        public sealed class Definicion
        {
            public BE.IndicadorMeta Indicador { get; internal set; }
            public string Clave { get; internal set; }
            public string Nombre { get; internal set; }
            public BE.UnidadKpi Unidad { get; internal set; }
            public BE.SentidoMeta Sentido { get; internal set; }
            public decimal Minimo { get; internal set; }
            public decimal Maximo { get; internal set; }
            public bool EsAcumulativo { get; internal set; }
            public bool TieneHistoria { get; internal set; }
            public IReadOnlyList<string> Reglas { get; internal set; }

            public BE.TextoTraducible NombreTraducible => new BE.TextoTraducible("cdc.meta.ind." + Clave, Nombre);
        }

        private static readonly List<Definicion> Definiciones = new List<Definicion>
        {
            new Definicion
            {
                Indicador = BE.IndicadorMeta.Mrr, Clave = "mrr", Nombre = "Ingreso recurrente mensual (MRR)",
                Unidad = BE.UnidadKpi.Moneda, Sentido = BE.SentidoMeta.MayorEsMejor, Minimo = 1m, Maximo = 1000000000m,
                EsAcumulativo = false, TieneHistoria = true,
                Reglas = new[] { ReglaChurnPlan.Codigo, ReglaRenovaciones.Codigo, ReglaUpgradePlan.Codigo, ReglaRendimientoPromocion.Codigo }
            },
            new Definicion
            {
                Indicador = BE.IndicadorMeta.PorcentajeBajas, Clave = "churn", Nombre = "% de bajas",
                Unidad = BE.UnidadKpi.Porcentaje, Sentido = BE.SentidoMeta.MenorEsMejor, Minimo = 0m, Maximo = 100m,
                EsAcumulativo = true, TieneHistoria = true,
                Reglas = new[] { ReglaChurnPlan.Codigo, ReglaRenovaciones.Codigo, ReglaRendimientoPromocion.Codigo }
            },
            new Definicion
            {
                Indicador = BE.IndicadorMeta.OcupacionStock, Clave = "ocupacion", Nombre = "Ocupación del stock",
                Unidad = BE.UnidadKpi.Porcentaje, Sentido = BE.SentidoMeta.MayorEsMejor, Minimo = 1m, Maximo = 100m,
                EsAcumulativo = false, TieneHistoria = false,
                Reglas = new[] { ReglaBajaRotacion.Codigo, ReglaUpgradePlan.Codigo, ReglaMantenimiento.Codigo }
            }
        };

        public static IReadOnlyList<Definicion> Todas => Definiciones;

        public static Definicion De(BE.IndicadorMeta indicador) =>
            Definiciones.FirstOrDefault(d => d.Indicador == indicador)
            ?? throw new BE.AppException("err.bll.meta.indicador", "El indicador de la meta no existe.");

        public static bool Existe(BE.IndicadorMeta indicador) => Definiciones.Any(d => d.Indicador == indicador);

        public static IEnumerable<BE.IndicadorMeta> MovidosPor(string tipoRegla) =>
            Definiciones.Where(d => d.Reglas.Contains(tipoRegla, StringComparer.OrdinalIgnoreCase)).Select(d => d.Indicador);
    }
}
