using System;
using System.Collections.Generic;
using System.Linq;
using BLL.Inteligencia.Reglas;

namespace BLL.Inteligencia
{
    public sealed class ResultadoCampania
    {
        public decimal? Valor { get; set; }
        public bool EnMedicion { get; set; }
        public int Contactados { get; set; }
        public int Respondieron { get; set; }
        public int Comparables { get; set; }
        public decimal TasaBase { get; set; }
        public decimal ValorPorRespuesta { get; set; }
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }

        public BE.MedicionDecision ComoMedicion() => EnMedicion || !Valor.HasValue
            ? BE.MedicionDecision.EnCurso(Respondieron, Contactados, Hasta)
            : BE.MedicionDecision.Medida(Valor.Value);
    }

    public static class MedicionCampanias
    {
        public const int DiasVentana = 30;

        public static Dictionary<int, List<int>> Atribuir(IEnumerable<BE.DecisionComercial> decisiones, IDictionary<int, List<int>> contactos)
        {
            var resultado = new Dictionary<int, List<int>>();
            if (contactos == null) return resultado;
            var asignados = new HashSet<int>();
            foreach (var d in (decisiones ?? Enumerable.Empty<BE.DecisionComercial>())
                         .Where(x => x != null && contactos.ContainsKey(x.IdDecision))
                         .OrderBy(x => x.FechaVigencia).ThenBy(x => x.IdDecision))
                resultado[d.IdDecision] = contactos[d.IdDecision].Distinct().Where(c => asignados.Add(c)).ToList();
            return resultado;
        }

        private static bool Resuelta(BE.MovimientoSuscripcion m) =>
            m.Resultado == BE.EstadoRenovacion.Renovada || m.Resultado == BE.EstadoRenovacion.CambioPlan || m.Resultado == BE.EstadoRenovacion.Baja;

        public static ResultadoCampania Medir(BE.DecisionComercial decision, IEnumerable<int> contactados,
                                              IEnumerable<BE.MovimientoSuscripcion> movimientos, IDictionary<int, decimal> precios,
                                              IDictionary<int, int?> planDeCliente, decimal horizonteMeses, DateTime hoy)
        {
            if (decision == null || !decision.AdmiteResultado()) return null;
            var ids = new HashSet<int>(contactados ?? Enumerable.Empty<int>());
            if (ids.Count == 0) return null;
            var movs = (movimientos ?? Enumerable.Empty<BE.MovimientoSuscripcion>()).ToList();
            decimal Precio(int? id) => id.HasValue && precios != null && precios.TryGetValue(id.Value, out var v) ? v : 0m;
            decimal horizonte = Math.Max(1m, horizonteMeses);
            bool upgrade = decision.TipoRegla == ReglaUpgradePlan.Codigo;
            bool porHorizonte = upgrade || decision.TipoRegla == ReglaChurnPlan.Codigo;
            bool Responde(BE.MovimientoSuscripcion m) => upgrade
                ? m.Resultado == BE.EstadoRenovacion.CambioPlan && Precio(m.IdPlanNuevo) > Precio(m.IdPlanAnterior)
                : m.Resultado == BE.EstadoRenovacion.Renovada || m.Resultado == BE.EstadoRenovacion.CambioPlan;
            decimal Valor(BE.MovimientoSuscripcion m) => upgrade
                ? (Precio(m.IdPlanNuevo) - Precio(m.IdPlanAnterior)) * horizonte
                : Precio(m.IdPlanNuevo ?? m.IdPlanAnterior) * (porHorizonte ? horizonte : 1m);

            DateTime desde = decision.FechaVigencia, hasta = desde.Date.AddDays(DiasVentana);
            var r = new ResultadoCampania { Contactados = ids.Count, Desde = desde, Hasta = hasta, EnMedicion = hoy.Date < hasta };

            int? PlanDe(int id) => planDeCliente != null && planDeCliente.TryGetValue(id, out var p) && p.HasValue ? p
                : movs.Where(m => m.IdCliente == id).OrderBy(m => m.Fecha).Select(m => m.IdPlanAnterior).FirstOrDefault(x => x.HasValue);
            var planes = new HashSet<int>(ids.Select(PlanDe).Where(p => p.HasValue).Select(p => p.Value));

            List<(BE.MovimientoSuscripcion Primero, BE.MovimientoSuscripcion Respuesta)> Poblacion(IEnumerable<BE.MovimientoSuscripcion> ventana) =>
                ventana.GroupBy(m => m.IdCliente)
                       .Where(g => g.Any(Resuelta))
                       .Select(g =>
                       {
                           var orden = g.OrderBy(m => m.Fecha).ToList();
                           var primero = orden.First(Resuelta);
                           var respuesta = upgrade ? orden.FirstOrDefault(Responde) : (Responde(primero) ? primero : null);
                           return (primero, respuesta);
                       }).ToList();

            var comparables = Poblacion(movs.Where(m => ids.Contains(m.IdCliente) && m.Fecha >= desde && m.Fecha < hasta));
            var respuestas = comparables.Where(c => c.Respuesta != null).Select(c => c.Respuesta).ToList();
            r.Comparables = comparables.Count;
            r.Respondieron = respuestas.Count;

            var previos = Poblacion(movs.Where(m => m.Fecha >= desde.AddDays(-DiasVentana) && m.Fecha < desde))
                .Where(c => c.Primero.IdPlanAnterior.HasValue && planes.Contains(c.Primero.IdPlanAnterior.Value)).ToList();
            r.TasaBase = previos.Count > 0 ? Math.Round((decimal)previos.Count(c => c.Respuesta != null) / previos.Count, 4) : 0m;

            r.ValorPorRespuesta = respuestas.Count > 0
                ? respuestas.Average(Valor)
                : upgrade || planes.Count == 0 ? 0m : planes.Average(p => Precio(p)) * (porHorizonte ? horizonte : 1m);
            if (!r.EnMedicion)
                r.Valor = Math.Round((r.Respondieron - r.TasaBase * r.Comparables) * r.ValorPorRespuesta, 2);
            r.ValorPorRespuesta = Math.Round(r.ValorPorRespuesta, 2);
            return r;
        }
    }
}
