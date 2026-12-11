using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IPromocionDAL
    {
        List<BE.Promocion> ObtenerTodas();
        List<BE.Promocion> ObtenerVigentes();
        List<BE.MetricaImpactoPromocion> ObtenerImpacto(System.DateTime desde, System.DateTime hasta);
        List<BE.DecisionRenovacion> ObtenerDecisionesDelPlan(int idPlan, System.DateTime desde, System.DateTime hastaExcl);
        List<BE.Promocion> ObtenerPendientesRevisionContable();
        BE.Promocion ObtenerPorId(int idPromocion);

        int Alta(BE.Promocion promocion, BE.PromocionHistorial historial);

        bool Reformular(BE.Promocion promocion, BE.PromocionHistorial historial);

        bool CambiarEstado(int idPromocion, BE.EstadoPromocion estadoEsperado, BE.PromocionHistorial historial);

        int Dictaminar(BE.DictamenContable dictamen, BE.PromocionHistorial historial);

        bool DarDeBaja(int idPromocion, BE.EstadoPromocion estadoEsperado, BE.PromocionHistorial historial, string respuestaSolicitudes);

        int SolicitarBaja(BE.SolicitudBajaPromocion solicitud);

        bool AtenderSolicitud(BE.SolicitudBajaPromocion atendida);

        List<BE.SolicitudBajaPromocion> ObtenerSolicitudesBajaPendientes();

        List<BE.PromocionHistorial> ObtenerHistorial(int idPromocion);
        List<BE.DictamenContable> ObtenerDictamenes(int idPromocion);
        List<BE.SolicitudBajaPromocion> ObtenerSolicitudesBaja(int idPromocion);
    }
}
