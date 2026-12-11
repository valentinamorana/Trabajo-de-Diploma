using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BLL.Inteligencia
{
    public class AvisosComerciales
    {
        public const string PrefijoOculto = "AvisoComercial.Oculto.";
        public const int MaximoDestacados = 4;

        private readonly DAL.Interfaces.IInteligenciaComercialDAL dal;
        private readonly Func<DateTime> hoy;
        private readonly Servicios.IRegistroBitacora bitacora = Servicios.FabricaBitacora.CrearSistema();

        public AvisosComerciales() : this(new DAL.InteligenciaComercial()) { }

        public AvisosComerciales(DAL.Interfaces.IInteligenciaComercialDAL dal, Func<DateTime> hoy = null)
        {
            this.dal = dal ?? throw new ArgumentNullException(nameof(dal));
            this.hoy = hoy ?? (() => DateTime.Today);
        }

        public static bool Corresponde(Func<string, bool> tienePermiso) =>
            tienePermiso != null && tienePermiso(BE.Patentes.SugerenciaPromocion);

        public static BE.ResumenAvisosComerciales Resumir(IEnumerable<BE.Recomendacion> recomendaciones,
                                                          IEnumerable<BE.DecisionComercial> historial,
                                                          IEnumerable<BE.SeguimientoMeta> metas,
                                                          DateTime hoy, int diasSilencioDescarte, DateTime inicioAnalisis)
        {
            var r = new BE.ResumenAvisosComerciales();
            var recs = (recomendaciones ?? Enumerable.Empty<BE.Recomendacion>()).Where(x => x != null).ToList();
            var vigentes = new HashSet<string>(recs.Select(x => x.Clave ?? ""));

            var vencidas = (historial ?? Enumerable.Empty<BE.DecisionComercial>())
                .Where(d => d != null)
                .GroupBy(d => d.ClaveRecomendacion ?? "")
                .Select(g => g.OrderByDescending(d => d.Fecha).ThenByDescending(d => d.IdDecision).First())
                .Where(d => d.Estado == BE.EstadoDecision.Pospuesta && d.PospuestaHasta.HasValue && d.PospuestaHasta.Value.Date <= hoy.Date
                            && vigentes.Contains(d.ClaveRecomendacion ?? ""))
                .OrderBy(d => d.PospuestaHasta)
                .ToList();
            r.PospuestasVencidas = vencidas.Count;

            var claveVencidas = new HashSet<string>(vencidas.Select(d => d.ClaveRecomendacion ?? ""));
            var altas = recs
                .Where(x => x.Prioridad == BE.PrioridadRecomendacion.Alta && !claveVencidas.Contains(x.Clave ?? "")
                            && DecisionesComerciales.DebeMostrarse(x, hoy, diasSilencioDescarte)
                            && DecisionesComerciales.PuedeDecidirse(x, hoy, diasSilencioDescarte, inicioAnalisis))
                .ToList();
            r.RecomendacionesAlta = altas.Count;

            var enRiesgo = (metas ?? Enumerable.Empty<BE.SeguimientoMeta>())
                .Where(m => m?.Meta != null && m.EsMesEnCurso && m.RequiereAccion).ToList();
            r.MetasEnRiesgo = enRiesgo.Count;

            foreach (var m in enRiesgo)
                r.Destacados.Add(new BE.TextoTraducible("aviso.inicio.destacado.meta", "Meta en riesgo: {0}", m.NombreIndicador));
            foreach (var x in altas)
                r.Destacados.Add(x.Titulo);
            foreach (var d in vencidas)
                r.Destacados.Add(new BE.TextoTraducible("aviso.inicio.destacado.pospuesta", "Pospuesta hasta el {0:d}: {1}", d.PospuestaHasta.Value, d.Titulo));
            r.Destacados = r.Destacados.Where(t => t != null).Take(MaximoDestacados).ToList();
            return r;
        }

        private static string Clave(int idUsuario) => idUsuario.ToString(CultureInfo.InvariantCulture);
        private string Hoy() => hoy().Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public bool OcultoHoy(int idUsuario)
        {
            try
            {
                var valores = dal.ObtenerParametros(PrefijoOculto);
                return valores != null && valores.TryGetValue(Clave(idUsuario), out var v) && v == Hoy();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[BLL.AvisosComerciales] " + ex.Message);
                return false;
            }
        }

        public void OcultarHoy(string modulo, int idUsuario)
        {
            PermisosAccion.Exigir(BE.Patentes.SugerenciaPromocion, BE.Patentes.SugerenciaPromocion);
            dal.GuardarParametros(PrefijoOculto, new Dictionary<string, string> { [Clave(idUsuario)] = Hoy() });
            try { bitacora.Registrar(modulo, $"Avisos del Centro de decisiones ocultos por hoy ({Hoy()})", BE.Criticidad.Baja); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.AvisosComerciales] " + ex.Message); }
        }
    }
}
