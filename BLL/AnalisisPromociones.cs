using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class AnalisisPromociones
    {
        public const int MinimoPrendasPorCategoria = 2;

        public const int DiasPeriodoPorDefecto = 90;

        private static bool EsBajaDemanda(BE.RotacionPrenda r) =>
            r.Clave != null && r.Clave.StartsWith("rotacion.motivo.bajademanda", StringComparison.Ordinal);

        private readonly Interfaces.IAnalisisRotacionService rotacion;
        private readonly Interfaces.IAnalisisAbandonoService abandono;
        private readonly DAL.Interfaces.IPlanSuscripcionDAL dalPlan;
        private readonly DAL.Interfaces.IPromocionDAL dalPromocion;
        private readonly DAL.Interfaces.ISugerenciaPromocionDAL dalSugerencia;
        private readonly Func<DateTime> hoy;
        private readonly Servicios.IRegistroBitacora bitacora = Servicios.FabricaBitacora.CrearSistema();

        public AnalisisPromociones()
            : this(new AnalisisRotacion(), new AnalisisAbandono(), new DAL.PlanSuscripcion(), new DAL.Promocion(),
                   new DAL.SugerenciaPromocion()) { }

        public AnalisisPromociones(Interfaces.IAnalisisRotacionService rotacion,
                                   Interfaces.IAnalisisAbandonoService abandono,
                                   DAL.Interfaces.IPlanSuscripcionDAL dalPlan,
                                   DAL.Interfaces.IPromocionDAL dalPromocion = null,
                                   DAL.Interfaces.ISugerenciaPromocionDAL dalSugerencia = null,
                                   Func<DateTime> hoy = null)
        {
            this.dalPromocion = dalPromocion;
            this.dalSugerencia = dalSugerencia;
            this.hoy = hoy ?? (() => DateTime.Today);
            this.rotacion = rotacion ?? throw new ArgumentNullException(nameof(rotacion));
            this.abandono = abandono ?? throw new ArgumentNullException(nameof(abandono));
            this.dalPlan  = dalPlan  ?? throw new ArgumentNullException(nameof(dalPlan));
        }

        public BE.ReporteMetricas AnalizarMetricas(string modulo, DateTime? desde = null, DateTime? hasta = null)
        {
            PermisosAccion.Exigir(BE.Patentes.SugerenciaPromocion, BE.Patentes.SugerenciaPromocion);
            DateTime fin = (hasta ?? DateTime.Today).Date;
            DateTime inicio = (desde ?? fin.AddDays(-DiasPeriodoPorDefecto)).Date;
            if (inicio > fin)
                throw new BE.AppException("err.bll.promocion.rango_fechas_invalido",
                    "La fecha de fin no puede ser anterior a la fecha de inicio.");

            var rot = rotacion.Detectar(inicio);
            var ab = abandono.Detectar();
            var planes = dalPlan.ObtenerTodos();

            var resultados = ResultadoPromociones(inicio, fin);
            var reporte = new BE.ReporteMetricas
            {
                ResultadoNoDisponible = resultados == null,
                Fecha = DateTime.Now,
                Desde = inicio,
                Hasta = fin,
                ImpactoPromociones = ImpactoPromociones(inicio, fin),
                ResultadoPromociones = resultados ?? new List<BE.ResultadoPromocion>(),
                AbandonoPorPlan = AbandonoPorPlan(ab, planes),
                RotacionPorCategoria = RotacionPorCategoria(rot),
                Oportunidades = Oportunidades(ab, planes)
            };

            try
            {
                bitacora.Registrar(modulo, HayOportunidad(reporte)
                        ? $"Analizar métricas: {reporte.Oportunidades.Count} oportunidad(es) de promoción detectada(s)"
                        : "Analizar métricas: sin oportunidad de promoción (fin sin promoción)",
                    BE.Criticidad.Baja);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError($"[BLL.AnalisisPromociones] {ex.Message}"); }
            return reporte;
        }

        private List<BE.MetricaImpactoPromocion> ImpactoPromociones(DateTime desde, DateTime hasta)
        {
            if (dalPromocion == null) return new List<BE.MetricaImpactoPromocion>();
            try { return dalPromocion.ObtenerImpacto(desde, hasta) ?? new List<BE.MetricaImpactoPromocion>(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[BLL.AnalisisPromociones] Impacto de promociones: {ex.Message}");
                return new List<BE.MetricaImpactoPromocion>();
            }
        }

        public List<BE.ResultadoPromocion> ResultadoPromociones(DateTime desde, DateTime hasta)
        {
            var lista = new List<BE.ResultadoPromocion>();
            if (dalPromocion == null) return lista;
            List<BE.Promocion> promociones;
            try { promociones = dalPromocion.ObtenerTodas(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[BLL.AnalisisPromociones] Resultado de promociones: {ex.Message}");
                return null;
            }
            DateTime hastaExcl = hasta.Date.AddDays(1);
            foreach (var p in promociones.Where(p => EsEvaluable(p) && p.FechaInicio.Date < hastaExcl && p.FechaFin.Date >= desde.Date))
            {
                try
                {
                    var (inicio, fin) = VigenciaReal(p);
                    if (fin <= inicio || inicio >= hastaExcl || fin <= desde.Date) continue;

                    var r = new BE.ResultadoPromocion
                    {
                        IdPromocion = p.IdPromocion, Nombre = p.Nombre, Estado = p.Estado,
                        IdPlan = p.IdPlan, NombrePlan = p.NombrePlan, Desde = inicio, Hasta = fin,
                        TasaRetencionEsperada = TasaEsperada(p)
                    };
                    var durante = dalPromocion.ObtenerDecisionesDelPlan(p.IdPlan, r.Desde, r.Hasta);
                    var antes   = dalPromocion.ObtenerDecisionesDelPlan(p.IdPlan, r.AnteriorDesde, r.Desde);
                    r.Durante = BE.ResultadoPromocion.Contar(durante);
                    r.Antes   = BE.ResultadoPromocion.Contar(antes);
                    r.CalcularRetencion(durante, antes);
                    lista.Add(r);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError($"[BLL.AnalisisPromociones] Resultado de la promoción #{p.IdPromocion}: {ex.Message}");
                    lista.Add(new BE.ResultadoPromocion
                    {
                        IdPromocion = p.IdPromocion, Nombre = p.Nombre, Estado = p.Estado,
                        IdPlan = p.IdPlan, NombrePlan = p.NombrePlan, NoSePudoCalcular = true
                    });
                }
            }
            return lista;
        }

        private static bool EsEvaluable(BE.Promocion p) =>
            p.Estado == BE.EstadoPromocion.Vigente || p.Estado == BE.EstadoPromocion.DadaDeBaja
            || p.Estado == BE.EstadoPromocion.Vencida;

        private (DateTime inicio, DateTime fin) VigenciaReal(BE.Promocion p)
        {
            var historial = dalPromocion.ObtenerHistorial(p.IdPromocion) ?? new List<BE.PromocionHistorial>();
            var aprobada = historial.Where(h => h.EstadoNuevo == BE.EstadoPromocion.Vigente).Select(h => (DateTime?)h.Fecha.Date).Min();
            DateTime inicio = aprobada.HasValue && aprobada.Value > p.FechaInicio.Date ? aprobada.Value : p.FechaInicio.Date;

            DateTime finPlanificado = p.FechaFin.Date.AddDays(1);
            DateTime fin = finPlanificado;
            if (p.Estado == BE.EstadoPromocion.DadaDeBaja)
            {
                var baja = historial.Where(h => h.EstadoNuevo == BE.EstadoPromocion.DadaDeBaja).Select(h => (DateTime?)h.Fecha.Date).Max();
                if (baja.HasValue) fin = baja.Value.AddDays(1);
            }
            DateTime manana = hoy().Date.AddDays(1);
            if (fin > manana) fin = manana;
            if (fin > finPlanificado) fin = finPlanificado;
            return (inicio, fin);
        }

        private decimal? TasaEsperada(BE.Promocion p)
        {
            if (dalSugerencia == null || !p.IdSugerenciaOrigen.HasValue) return null;
            return dalSugerencia.ObtenerPorId(p.IdSugerenciaOrigen.Value)?.TasaRetencion;
        }

        public bool HayOportunidad(BE.ReporteMetricas reporte) => reporte != null && reporte.HayOportunidad();

        public List<BE.CandidataSugerencia> Detectar()
            => Oportunidades(abandono.Detectar(), dalPlan.ObtenerTodos());

        public List<BE.MetricaRotacionCategoria> RotacionPorCategoria()
            => RotacionPorCategoria(rotacion.Detectar());

        private static List<BE.MetricaRotacionCategoria> RotacionPorCategoria(List<BE.RotacionPrenda> rot) =>
            rot.Where(r => !string.IsNullOrWhiteSpace(r.Categoria))
               .GroupBy(r => r.Categoria.Trim(), StringComparer.OrdinalIgnoreCase)
               .Select(g => new BE.MetricaRotacionCategoria
               {
                   Categoria = g.Key,
                   PrendasBajaDemanda = g.Count(EsBajaDemanda),
                   PrendasAltaDemanda = g.Count(r => !EsBajaDemanda(r)),
                   EjemplosBajaDemanda = string.Join(", ", g.Where(EsBajaDemanda).Select(r => r.NombrePrenda).Take(3)),
                   EsOportunidad = g.Count(EsBajaDemanda) >= MinimoPrendasPorCategoria
               })
               .OrderByDescending(m => m.PrendasBajaDemanda).ToList();

        private static List<BE.MetricaAbandonoPlan> AbandonoPorPlan(List<BE.ClienteEnRiesgo> enRiesgo, List<BE.PlanSuscripcion> planes)
        {
            var lista = new List<BE.MetricaAbandonoPlan>();
            foreach (var g in enRiesgo.Where(c => c.IdPlan.HasValue).GroupBy(c => c.IdPlan.Value))
            {
                var plan = planes.Find(p => p.Estado && p.IdPlan == g.Key);
                if (plan == null) continue;
                lista.Add(new BE.MetricaAbandonoPlan
                {
                    IdPlan = plan.IdPlan,
                    NombrePlan = plan.Nombre,
                    ClientesEnRiesgo = g.Count(),
                    IngresoMensualEnRiesgo = g.Count() * plan.Precio
                });
            }
            return lista.OrderByDescending(m => m.IngresoMensualEnRiesgo).ToList();
        }

        private static List<BE.CandidataSugerencia> Oportunidades(List<BE.ClienteEnRiesgo> ab, List<BE.PlanSuscripcion> planes)
        {
            var candidatas = new List<BE.CandidataSugerencia>();

            foreach (var m in AbandonoPorPlan(ab, planes))
            {
                candidatas.Add(new BE.CandidataSugerencia
                {
                    Origen = BE.OrigenMetrica.Abandono,
                    IdPlan = m.IdPlan,
                    NombrePlan = m.NombrePlan,
                    TipoSugerido = BE.TipoDescuento.Porcentaje,
                    ClientesEnRiesgo = m.ClientesEnRiesgo,
                    IngresoMensualEnRiesgo = m.IngresoMensualEnRiesgo,
                    Motivo = $"Análisis de abandono: {m.ClientesEnRiesgo} cliente(s) del plan {m.NombrePlan} en riesgo de abandono " +
                             $"({m.IngresoMensualEnRiesgo:C2} de ingreso mensual en riesgo).",
                    ClaveMotivo = "promo.cand.abandono",
                    ArgsMotivo = new object[] { m.ClientesEnRiesgo, m.NombrePlan, m.IngresoMensualEnRiesgo }
                });
            }

            return candidatas.OrderByDescending(c => c.BeneficioEstimado).ToList();
        }
    }
}
