using System.Collections.Generic;
using System.Linq;

namespace BLL.Inteligencia.Reglas
{
    public interface IReglaRecomendacion
    {
        string Tipo { get; }

        IEnumerable<BE.Recomendacion> Evaluar(BE.ContextoComercial ctx);
    }

    public abstract class ReglaBase : IReglaRecomendacion
    {
        public abstract string Tipo { get; }
        public abstract IEnumerable<BE.Recomendacion> Evaluar(BE.ContextoComercial ctx);

        protected static decimal U(BE.ContextoComercial ctx, string clave) => CatalogoUmbrales.Valor(ctx, clave);

        protected static BE.TextoTraducible T(string clave, string fallback, params object[] args)
            => new BE.TextoTraducible(clave, fallback, args);

        protected static BE.TextoTraducible SinDato() => T("rec.sindato", "sin datos");

        protected static void ElegirMejorOpcion(BE.Recomendacion rec, params BE.OpcionRecomendacion[] opciones)
        {
            var ordenadas = opciones.Where(o => o != null).OrderByDescending(o => o.ImpactoEstimado).ToList();
            rec.Principal = ordenadas.FirstOrDefault();
            rec.Alternativas = ordenadas.Skip(1).ToList();
        }

        protected static BE.OpcionRecomendacion Opcion(BE.TextoTraducible descripcion, decimal impacto, BE.TextoTraducible formula,
                                                       BE.AccionRecomendacion accion, BE.ParametrosAccion parametros = null)
            => new BE.OpcionRecomendacion
            {
                Descripcion = descripcion,
                ImpactoEstimado = System.Math.Round(impacto, 2),
                Formula = formula,
                Accion = accion,
                Parametros = parametros ?? new BE.ParametrosAccion()
            };

        protected static decimal RedondearA5(decimal valor, decimal minimo, decimal maximo)
        {
            decimal r = System.Math.Round(valor / 5m, System.MidpointRounding.AwayFromZero) * 5m;
            return System.Math.Min(maximo, System.Math.Max(minimo, r));
        }

        protected static decimal PrecioReposicionPromedio(BE.ContextoComercial ctx)
        {
            var conPrecio = ctx.Prendas.Where(p => p.PrecioReposicion.HasValue && p.PrecioReposicion.Value > 0).ToList();
            return conPrecio.Count > 0 ? System.Math.Round(conPrecio.Average(p => p.PrecioReposicion.Value), 2) : 0m;
        }
    }
}
