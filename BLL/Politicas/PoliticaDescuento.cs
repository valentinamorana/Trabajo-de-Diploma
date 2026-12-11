using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL.Politicas
{
    public static class PoliticaDescuento
    {
        public static decimal DescuentoDe(BE.Promocion promocion, decimal bruto, int meses = 1)
        {
            if (promocion == null) throw new ArgumentNullException(nameof(promocion));
            if (bruto <= 0) return 0;

            decimal d;
            switch (promocion.TipoDescuento)
            {
                case BE.TipoDescuento.Porcentaje:
                    d = Math.Round(bruto * promocion.Valor / 100m, 2);
                    break;
                case BE.TipoDescuento.MontoFijo:
                    d = promocion.Valor;
                    break;
                case BE.TipoDescuento.PrecioPromocional:
                    d = bruto - promocion.Valor * Math.Max(1, meses);
                    break;
                default:
                    d = 0;
                    break;
            }
            return Math.Min(Math.Max(0, d), bruto);
        }

        public static BE.ResultadoDescuento Resolver(
            decimal bruto, int? idPlan, IEnumerable<BE.Promocion> promocionesDelPlan, decimal creditoReferido, int meses = 1)
        {
            var resultado = new BE.ResultadoDescuento { Bruto = bruto };
            if (bruto <= 0) return resultado;

            BE.Promocion mejor = null;
            decimal descuentoMejor = 0;
            if (idPlan.HasValue && promocionesDelPlan != null)
            {
                foreach (var p in promocionesDelPlan.Where(x => x != null && x.IdPlan == idPlan && !x.EstaVencida()
                                                                && x.EstaVigente()))
                {
                    decimal d = DescuentoDe(p, bruto, meses);
                    if (d > descuentoMejor) { descuentoMejor = d; mejor = p; }
                }
            }

            decimal credito = Math.Min(Math.Max(0, creditoReferido), bruto);

            if (mejor != null && descuentoMejor >= credito)
            {
                resultado.Promocion = mejor;
                resultado.Descuento = descuentoMejor;
            }
            else if (credito > 0)
            {
                resultado.UsaCreditoReferido = true;
                resultado.Descuento = credito;
            }
            return resultado;
        }
    }
}
