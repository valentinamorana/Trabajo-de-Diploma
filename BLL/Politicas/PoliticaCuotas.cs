using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL.Politicas
{
    public static class PoliticaCuotas
    {
        public static bool PermiteModalidad(BE.PlanCuotas plan, BE.Builders.ModalidadCobro modalidad)
            => plan != null && plan.Activo && plan.CantidadCuotas >= 1
               && plan.CantidadCuotas <= BE.Builders.ModalidadCobroExtensiones.Meses(modalidad);

        public static List<BE.PlanCuotas> Disponibles(IEnumerable<BE.PlanCuotas> planes, BE.Builders.ModalidadCobro modalidad)
            => (planes ?? Enumerable.Empty<BE.PlanCuotas>())
               .Where(p => PermiteModalidad(p, modalidad))
               .OrderBy(p => p.CantidadCuotas)
               .ToList();

        public static BE.FinanciacionCuotas Financiar(decimal total, BE.PlanCuotas plan)
        {
            if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
            int cuotas = plan?.CantidadCuotas ?? 1;
            if (cuotas < 1) throw new ArgumentOutOfRangeException(nameof(plan));
            decimal porcentaje = plan?.RecargoPorcentaje ?? 0m;
            decimal recargo = Math.Round(total * porcentaje / 100m, 2, MidpointRounding.AwayFromZero);
            decimal financiado = total + recargo;
            return new BE.FinanciacionCuotas
            {
                CantidadCuotas = cuotas,
                RecargoPorcentaje = porcentaje,
                Recargo = recargo,
                TotalFinanciado = financiado,
                ValorCuota = Math.Round(financiado / cuotas, 2, MidpointRounding.AwayFromZero)
            };
        }
    }
}
