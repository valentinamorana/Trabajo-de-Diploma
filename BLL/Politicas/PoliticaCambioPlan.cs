using System;

namespace BLL.Politicas
{
    public static class PoliticaCambioPlan
    {
        public const int DiasPorMes = 30;

        public static DateTime? VencimientoPagado(BE.Cliente cliente, DateTime hoy)
        {
            if (cliente?.FechaVencimiento == null) return null;
            var vence = cliente.FechaVencimiento.Value.Date;
            if (cliente.FechaPausaHasta.HasValue)
            {
                int diasPausaSinUsar = (cliente.FechaPausaHasta.Value.Date - hoy.Date).Days;
                if (diasPausaSinUsar > 0) vence = vence.AddDays(-diasPausaSinUsar);
            }
            return vence;
        }

        public static int DiasRestantes(BE.Cliente cliente, DateTime hoy)
        {
            var vence = VencimientoPagado(cliente, hoy);
            return vence.HasValue ? Math.Max(0, (vence.Value - hoy.Date).Days) : 0;
        }

        public static bool EsUpgrade(BE.Cliente cliente, BE.PlanSuscripcion planActual, int idPlanNuevo,
                                     decimal precioMensualNuevo, DateTime hoy)
        {
            return cliente?.IdPlan != null
                && planActual != null
                && cliente.IdPlan.Value == planActual.IdPlan
                && planActual.IdPlan != idPlanNuevo
                && precioMensualNuevo > planActual.Precio
                && DiasRestantes(cliente, hoy) > 0;
        }

        public static bool EsCambioProgramado(BE.Cliente cliente, BE.PlanSuscripcion planActual,
                                                                int idPlanNuevo, decimal precioMensualNuevo, DateTime hoy)
        {
            return cliente?.IdPlan != null
                && planActual != null
                && cliente.IdPlan.Value == planActual.IdPlan
                && planActual.IdPlan != idPlanNuevo
                && precioMensualNuevo <= planActual.Precio
                && DiasRestantes(cliente, hoy) > 0;
        }

        public static decimal Credito(BE.Cliente cliente, BE.PlanSuscripcion planActual, int idPlanNuevo,
                                      decimal precioMensualNuevo, DateTime hoy, decimal tope)
        {
            if (tope <= 0 || !EsUpgrade(cliente, planActual, idPlanNuevo, precioMensualNuevo, hoy)) return 0m;
            decimal credito = Math.Round(planActual.Precio * DiasRestantes(cliente, hoy) / DiasPorMes, 2,
                                         MidpointRounding.AwayFromZero);
            return Math.Min(credito, tope);
        }
    }
}
