using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IDecisionComercialDAL
    {
        int Alta(BE.DecisionComercial decision);

        bool CambiarEstado(BE.DecisionComercial decision, BE.EstadoDecision estadoEsperado);

        bool RegistrarResultado(int idDecision, decimal resultadoReal, DateTime fechaEvaluacion);

        BE.DecisionComercial ObtenerPorId(int idDecision);

        List<BE.DecisionComercial> Obtener(DateTime? desde, DateTime? hastaExcl);

        bool EjecutarConDetalle(BE.DecisionComercial decision, BE.EstadoDecision estadoEsperado, string tipo, IEnumerable<int> ids);

        Dictionary<int, List<int>> ObtenerDetalle(IEnumerable<int> idsDecision, string tipo);

        bool GuardarConstancia(int idDecision, string constanciaXml);

        string ObtenerConstancia(int idDecision);
    }
}
