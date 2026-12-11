using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface ISugerenciaPromocionDAL
    {
        List<BE.SugerenciaPromocion> ObtenerPendientes();
        List<BE.SugerenciaPromocion> ObtenerTodas();
        BE.SugerenciaPromocion ObtenerPorId(int idSugerencia);
        int Alta(BE.SugerenciaPromocion sugerencia);

        bool MarcarEvaluada(int idSugerencia, DateTime fecha);

        void ReabrirEvaluacion(int idSugerencia);

        bool Descartar(int idSugerencia, string motivo, DateTime fecha);
    }
}
