using System;
using System.Collections.Generic;
using System.Linq;
using BLL.Inteligencia.Reglas;

namespace BLL.Inteligencia
{
    public class MotorRecomendaciones
    {
        private readonly List<IReglaRecomendacion> reglas;

        public MotorRecomendaciones() : this(ReglasPorDefecto()) { }

        public MotorRecomendaciones(IEnumerable<IReglaRecomendacion> reglas)
        {
            this.reglas = (reglas ?? throw new ArgumentNullException(nameof(reglas))).Where(r => r != null).ToList();
        }

        public static List<IReglaRecomendacion> ReglasPorDefecto() => new List<IReglaRecomendacion>
        {
            new ReglaChurnPlan(),
            new ReglaRenovaciones(),
            new ReglaEscasez(),
            new ReglaBajaRotacion(),
            new ReglaMantenimiento(),
            new ReglaRendimientoPromocion(),
            new ReglaUpgradePlan()
        };

        public IReadOnlyList<IReglaRecomendacion> Reglas => reglas;

        public ResultadoMotor Evaluar(BE.ContextoComercial ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            var resultado = new ResultadoMotor();
            foreach (var regla in reglas)
            {
                try
                {
                    var recs = (regla.Evaluar(ctx) ?? Enumerable.Empty<BE.Recomendacion>()).Where(r => r != null && r.Principal != null).ToList();
                    foreach (var r in recs)
                        if (string.IsNullOrEmpty(r.TipoRegla)) r.TipoRegla = regla.Tipo;
                    resultado.Recomendaciones.AddRange(recs);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError($"[BLL.MotorRecomendaciones] Regla {regla.Tipo}: {ex.Message}");
                    resultado.ReglasConError.Add(regla.Tipo);
                }
            }
            resultado.Recomendaciones = Ordenar(resultado.Recomendaciones);
            return resultado;
        }

        public static List<BE.Recomendacion> Ordenar(IEnumerable<BE.Recomendacion> recomendaciones) =>
            recomendaciones.OrderBy(r => r.Prioridad).ThenByDescending(r => r.ImpactoEstimado).ThenBy(r => r.Clave).ToList();
    }

    public class ResultadoMotor
    {
        public List<BE.Recomendacion> Recomendaciones { get; set; } = new List<BE.Recomendacion>();
        public List<string> ReglasConError { get; } = new List<string>();
        public List<BE.SeguimientoMeta> Metas { get; set; } = new List<BE.SeguimientoMeta>();
    }
}
