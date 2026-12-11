using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IContratacionDAL
    {
        List<BE.Contratacion> ObtenerPendientesDePago();

        List<BE.Contratacion> ObtenerResueltas();

        BE.Contratacion ObtenerPorId(int idContratacion);

        int Alta(BE.Contratacion contratacion);

        bool ConfirmarCobro(int idContratacion, int idCaja, int idMedioPago, string numeroComprobante,
                            decimal importe, decimal descuento, int? idPromocion,
                            int? idPlanCuotas = null, decimal? recargoCuotas = null,
                            decimal? creditoCambioPlan = null, IList<int> idsCargo = null);

        void RegistrarVigencia(int idContratacion, DateTime desde, DateTime hasta, int? idReferenteAcreditado = null);

        bool ReabrirPago(int idContratacion, IList<int> idsCargo = null);

        bool Anular(int idContratacion, string motivo, int idCaja);

        BE.ResultadoIntentoPago RegistrarIntentoFallido(int idContratacion, int? idMedioPago, string motivo, int idCaja, int maximo);

        List<BE.IntentoPago> ObtenerIntentos(int idContratacion);

        List<BE.MedioPago> ObtenerMediosPago();

        List<BE.PlanCuotas> ObtenerPlanesCuotas();

        int AltaDesistimiento(BE.DesistimientoContratacion desistimiento);

        BE.DesistimientoContratacion ObtenerDesistimiento(int idDesistimiento);
    }
}
