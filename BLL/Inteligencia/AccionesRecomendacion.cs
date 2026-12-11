using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL.Inteligencia
{
    public static class AccionesRecomendacion
    {
        public static string PatenteRequerida(BE.AccionRecomendacion accion)
        {
            switch (accion)
            {
                case BE.AccionRecomendacion.SugerirPromocion:
                case BE.AccionRecomendacion.ExtenderPromocion:
                    return BE.Patentes.SugerenciaPromocion;
                case BE.AccionRecomendacion.SolicitarBajaPromocion:
                    return BE.Patentes.PromocionesVigentesEditar;
                case BE.AccionRecomendacion.DarDeBajaPrendas:
                case BE.AccionRecomendacion.EnviarAMantenimiento:
                    return BE.Patentes.StockEditar;
                default:
                    return null;
            }
        }

        public static bool PuedeEjecutar(BE.OpcionRecomendacion opcion, Func<string, bool> tienePermiso)
        {
            if (opcion == null) return false;
            string patente = PatenteRequerida(opcion.Accion);
            return patente == null || (tienePermiso != null && tienePermiso(patente));
        }

        public static BE.EstadoPrenda? EstadoDestino(BE.AccionRecomendacion accion)
        {
            switch (accion)
            {
                case BE.AccionRecomendacion.DarDeBajaPrendas: return BE.EstadoPrenda.Baja;
                case BE.AccionRecomendacion.EnviarAMantenimiento: return BE.EstadoPrenda.EnLimpieza;
                default: return null;
            }
        }

        public static bool TocaPrendas(BE.AccionRecomendacion accion) => EstadoDestino(accion).HasValue;

        public static List<BE.Recomendacion> FiltrarPorPermiso(IEnumerable<BE.Recomendacion> recomendaciones, Func<string, bool> tienePermiso)
        {
            var resultado = new List<BE.Recomendacion>();
            foreach (var r in recomendaciones ?? Enumerable.Empty<BE.Recomendacion>())
            {
                if (r == null) continue;
                var ejecutables = r.Opciones().Where(o => PuedeEjecutar(o, tienePermiso)).ToList();
                if (ejecutables.Count == 0) continue;
                if (ejecutables.Count != r.Opciones().Count)
                {
                    var principal = ejecutables.Contains(r.Principal) ? r.Principal : ejecutables.OrderByDescending(o => o.ImpactoEstimado).First();
                    r.Principal = principal;
                    r.Alternativas = ejecutables.Where(o => !ReferenceEquals(o, principal)).ToList();
                }
                resultado.Add(r);
            }
            return resultado;
        }
    }

    public sealed class PlanAccionPrendas
    {
        public BE.EstadoPrenda Destino { get; set; }
        public List<BE.Prenda> Aplicables { get; } = new List<BE.Prenda>();
        public List<BE.Prenda> NoAplicables { get; } = new List<BE.Prenda>();
        public List<int> NoEncontradas { get; } = new List<int>();
    }

    public sealed class ResultadoAccionPrendas
    {
        public List<int> Aplicadas { get; } = new List<int>();
        public List<(BE.Prenda Prenda, Exception Error)> Fallidas { get; } = new List<(BE.Prenda, Exception)>();
        public bool Registrada { get; internal set; }
        public Exception ErrorRegistro { get; internal set; }
        public Exception Interrupcion { get; internal set; }

        public string NotaFallidas()
        {
            if (Fallidas.Count == 0) return null;
            string texto = "No se cambiaron: " + string.Join("; ", Fallidas.Select(f =>
                $"#{f.Prenda?.IdPrenda} ({(f.Error is BE.AppException ? f.Error.Message : "error inesperado")})"));
            return texto.Length <= 480 ? texto : texto.Substring(0, 479) + "…";
        }
    }

    public class AccionesPrendas
    {
        private readonly Interfaces.IPrendaService prendas;

        public AccionesPrendas() : this(new Prenda()) { }

        public AccionesPrendas(Interfaces.IPrendaService prendas)
        {
            this.prendas = prendas ?? throw new ArgumentNullException(nameof(prendas));
        }

        public PlanAccionPrendas Planificar(BE.AccionRecomendacion accion, IEnumerable<int> ids)
        {
            var destino = AccionesRecomendacion.EstadoDestino(accion)
                ?? throw new BE.AppException("err.bll.accion.noprendas", "La acción elegida no cambia el estado de prendas.");
            var pedidas = (ids ?? Enumerable.Empty<int>()).Distinct().ToList();
            var catalogo = (prendas.ObtenerTodos() ?? new List<BE.Prenda>()).Where(p => pedidas.Contains(p.IdPrenda)).ToList();
            return Clasificar(destino, pedidas, catalogo, p => prendas.ObtenerTransicionesManuales(p));
        }

        public static PlanAccionPrendas Clasificar(BE.EstadoPrenda destino, IEnumerable<int> ids, IEnumerable<BE.Prenda> catalogo,
                                                   Func<BE.Prenda, List<BE.EstadoPrenda>> transiciones)
        {
            var plan = new PlanAccionPrendas { Destino = destino };
            var porId = (catalogo ?? Enumerable.Empty<BE.Prenda>()).GroupBy(p => p.IdPrenda).ToDictionary(g => g.Key, g => g.First());
            foreach (int id in (ids ?? Enumerable.Empty<int>()).Distinct())
            {
                if (!porId.TryGetValue(id, out var p)) { plan.NoEncontradas.Add(id); continue; }
                bool permitida = p.Estado != destino && (transiciones?.Invoke(p) ?? new List<BE.EstadoPrenda>()).Contains(destino);
                (permitida ? plan.Aplicables : plan.NoAplicables).Add(p);
            }
            return plan;
        }

        public ResultadoAccionPrendas Aplicar(string modulo, PlanAccionPrendas plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            var resultado = new ResultadoAccionPrendas();
            Recorrer(modulo, plan, resultado);
            return resultado;
        }

        private void Recorrer(string modulo, PlanAccionPrendas plan, ResultadoAccionPrendas resultado)
        {
            foreach (var p in plan.Aplicables)
            {
                try
                {
                    prendas.CambiarEstado(modulo, p, plan.Destino);
                    resultado.Aplicadas.Add(p.IdPrenda);
                }
                catch (Exception ex)
                {
                    if (!(ex is BE.AppException)) System.Diagnostics.Trace.TraceError("[BLL.AccionesPrendas] Prenda " + p.IdPrenda + ": " + ex);
                    resultado.Fallidas.Add((p, ex));
                }
            }
        }

        public ResultadoAccionPrendas EjecutarDecision(string modulo, PlanAccionPrendas plan, int idDecision, DecisionesComerciales decisiones)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (decisiones == null) throw new ArgumentNullException(nameof(decisiones));
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            var resultado = new ResultadoAccionPrendas();
            try { Recorrer(modulo, plan, resultado); }
            catch (Exception ex) { resultado.Interrupcion = ex; }
            finally
            {
                if (resultado.Aplicadas.Count > 0)
                {
                    try
                    {
                        decisiones.MarcarEjecutadaConDetalle(modulo, idDecision, BE.DecisionComercial.DetallePrenda,
                            resultado.Aplicadas, resultado.NotaFallidas());
                        resultado.Registrada = true;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceError($"[BLL.AccionesPrendas] Decisión #{idDecision}: prendas cambiadas {string.Join(", ", resultado.Aplicadas)} sin registrar: {ex.Message}");
                        resultado.ErrorRegistro = ex;
                    }
                }
            }
            return resultado;
        }
    }
}
