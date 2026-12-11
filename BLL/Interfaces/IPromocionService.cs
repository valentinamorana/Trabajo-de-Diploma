using System;
using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IPromocionService
    {
        List<BE.Promocion> ObtenerTodas();
        List<BE.Promocion> ObtenerParaVentas();
        List<BE.Promocion> ObtenerPendientesRevisionContable();
        List<BE.PromocionHistorial> ObtenerHistorial(int idPromocion);
        BE.DictamenContable ObtenerUltimoDictamen(int idPromocion);
        BE.SolicitudBajaPromocion ObtenerUltimaSolicitudBaja(int idPromocion);
        BE.PromocionHistorial ObtenerBaja(int idPromocion);
        List<BE.SolicitudBajaPromocion> ObtenerSolicitudesBajaPendientes();

        int CrearDesdeSugerencia(string modulo, int idSugerencia, string nombre, string descripcion,
                                  BE.TipoDescuento tipo, decimal valor, DateTime fechaInicio, DateTime fechaFin,
                                  decimal margenEstimado, string impactoEconomico);

        int CrearManual(string modulo, string nombre, string descripcion, BE.TipoDescuento tipo, decimal valor,
                         DateTime fechaInicio, DateTime fechaFin, int idPlan,
                         decimal margenEstimado, string impactoEconomico);

        void ValidarPromocion(BE.Promocion promocion);

        BE.AnalisisImpactoPromocion AnalizarMargenEImpacto(int idPromocion);
        bool PuedeDictaminar(BE.Promocion promocion);
        int AprobarContable(string modulo, BE.Promocion promocion, string observacion);
        int RechazarContable(string modulo, BE.Promocion promocion, string observacion);

        void Reformular(string modulo, BE.Promocion promocion);
        void DarDeBaja(string modulo, BE.Promocion promocion, string motivo);

        int SolicitarBaja(string modulo, BE.Promocion promocion, string motivo);
        void AtenderSolicitud(string modulo, BE.SolicitudBajaPromocion solicitud, string respuesta, bool darDeBaja);
        int CerrarVencidas();
    }
}
