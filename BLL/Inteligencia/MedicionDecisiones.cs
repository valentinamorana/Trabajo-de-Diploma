using System.Collections.Generic;
using System.Linq;

namespace BLL.Inteligencia
{
    public static class MedicionDecisiones
    {
        public static BE.ResumenMediciones Resumir(IEnumerable<BE.DecisionComercial> lista, IDictionary<int, BE.MedicionDecision> medidos)
        {
            var todas = (lista ?? Enumerable.Empty<BE.DecisionComercial>()).Where(d => d != null).ToList();
            var aceptadas = todas.Where(d => d.AdmiteResultado()).ToList();
            var conReal = aceptadas.Where(d => d.ResultadoReal.HasValue).ToList();
            BE.MedicionDecision Medicion(BE.DecisionComercial d) =>
                medidos != null && medidos.TryGetValue(d.IdDecision, out var m) ? m : null;
            var medidas = aceptadas.Where(d => Medicion(d)?.Estado == BE.EstadoMedicion.Medido && Medicion(d).Valor.HasValue).ToList();
            return new BE.ResumenMediciones
            {
                Decisiones = todas.Count,
                Aceptadas = aceptadas.Count,
                EstimadoAceptadas = aceptadas.Sum(d => d.ImpactoEstimado),
                ConReal = conReal.Count,
                EstimadoConReal = conReal.Sum(d => d.ImpactoEstimado),
                Real = conReal.Sum(d => d.ResultadoReal.Value),
                Medidas = medidas.Count,
                EstimadoMedidas = medidas.Sum(d => d.ImpactoEstimado),
                Medido = medidas.Sum(d => Medicion(d).Valor.Value),
                EnMedicion = aceptadas.Count(d => Medicion(d)?.Estado == BE.EstadoMedicion.EnMedicion)
            };
        }
    }
}
