using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL.Inteligencia
{
    public sealed class AjusteLineal
    {
        public decimal Pendiente { get; internal set; }
        public decimal Ordenada { get; internal set; }
        public decimal? R2 { get; internal set; }
        public int Puntos { get; internal set; }

        public decimal Estimar(int x) => Ordenada + Pendiente * x;
    }

    public static class ProyeccionSerie
    {
        public static AjusteLineal RegresionLineal(IList<decimal> serie)
        {
            var ajuste = new AjusteLineal { Puntos = serie?.Count ?? 0 };
            if (serie == null || serie.Count == 0) return ajuste;
            if (serie.Count == 1)
            {
                ajuste.Ordenada = serie[0];
                return ajuste;
            }

            int n = serie.Count;
            decimal xMedia = (n - 1) / 2m;
            decimal yMedia = serie.Average();
            decimal sxx = 0, sxy = 0;
            for (int x = 0; x < n; x++)
            {
                sxx += (x - xMedia) * (x - xMedia);
                sxy += (x - xMedia) * (serie[x] - yMedia);
            }
            ajuste.Pendiente = sxx == 0 ? 0 : sxy / sxx;
            ajuste.Ordenada = yMedia - ajuste.Pendiente * xMedia;

            decimal ssTotal = 0, ssResidual = 0;
            for (int x = 0; x < n; x++)
            {
                ssTotal += (serie[x] - yMedia) * (serie[x] - yMedia);
                decimal error = serie[x] - ajuste.Estimar(x);
                ssResidual += error * error;
            }
            ajuste.R2 = ssTotal == 0 ? 1m : Math.Round(Math.Max(0m, 1m - ssResidual / ssTotal), 4);
            return ajuste;
        }

        public static List<decimal> Proyectar(IList<decimal> serie, int periodos) => Proyectar(serie, periodos, 0);

        public static List<decimal> Proyectar(IList<decimal> serie, int periodos, int saltear)
        {
            var resultado = new List<decimal>();
            if (periodos <= 0) return resultado;
            var ajuste = RegresionLineal(serie);
            int n = (serie?.Count ?? 0) + Math.Max(0, saltear);
            for (int i = 0; i < periodos; i++)
                resultado.Add(Math.Round(Math.Max(0m, ajuste.Estimar(n + i)), 2));
            return resultado;
        }

        public static List<decimal> PromedioMovil(IList<decimal> serie, int ventana, int periodos)
        {
            if (ventana < 1) throw new ArgumentOutOfRangeException(nameof(ventana));
            var resultado = new List<decimal>();
            if (periodos <= 0) return resultado;
            var valores = new List<decimal>(serie ?? new List<decimal>());
            for (int i = 0; i < periodos; i++)
            {
                decimal siguiente = valores.Count == 0 ? 0m
                    : Math.Round(valores.Skip(Math.Max(0, valores.Count - ventana)).Average(), 2);
                resultado.Add(siguiente);
                valores.Add(siguiente);
            }
            return resultado;
        }
    }
}
