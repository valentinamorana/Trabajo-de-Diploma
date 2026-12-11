using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IContratacionService
    {
        List<BE.Cliente> IdentificarCliente(string identificacion);
        List<BE.PlanSuscripcion> PresentarPlanes();
        int AsentarDesistimiento(string modulo, int idCliente, int? idPlan, BE.Builders.ModalidadCobro? modalidad, string motivo);
        BE.PlanSuscripcion ValidarContratacion(int idCliente, int idPlan);
        int RegistrarContratacion(string modulo, int idCliente, int idPlan, BE.Builders.ModalidadCobro modalidad);
        BE.LiquidacionContratacion EstimarImporte(int idCliente, int idPlan, BE.Builders.ModalidadCobro modalidad);

        List<BE.Contratacion> ObtenerPendientesDePago();
        List<BE.Contratacion> ObtenerResueltas();
        BE.Contratacion ObtenerPorId(int idContratacion);
        List<BE.MedioPago> ObtenerMediosPago();
        List<BE.PlanCuotas> ObtenerPlanesCuotas(BE.Builders.ModalidadCobro modalidad);
        List<BE.IntentoPago> ObtenerIntentos(int idContratacion);
        BE.DesistimientoContratacion ObtenerDesistimiento(int idDesistimiento);
        BE.LiquidacionContratacion CalcularImporte(BE.Contratacion contratacion, int? idMedioPago = null, int? idPlanCuotas = null);
        Dictionary<int, BE.LiquidacionContratacion> CalcularImportes(List<BE.Contratacion> contrataciones);
        BE.LiquidacionContratacion ConfirmarCobro(string modulo, BE.Contratacion contratacion, int idMedioPago,
                                                  decimal? importeConfirmado = null, int? idPlanCuotas = null);
        int ContarPendientesDePago();
        BE.ResultadoIntentoPago RegistrarIntentoFallido(string modulo, BE.Contratacion contratacion, int? idMedioPago, string motivo);
        void Anular(string modulo, BE.Contratacion contratacion, string motivo);
    }
}
