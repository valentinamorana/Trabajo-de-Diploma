using System;
using System.Collections.Generic;

namespace BLL
{
    public class SugerenciaPromocion : Interfaces.ISugerenciaPromocionService
    {
        private readonly DAL.Interfaces.ISugerenciaPromocionDAL dalSugerencia;
        private readonly DAL.Interfaces.IPlanSuscripcionDAL     dalPlan;
        private readonly Servicios.IRegistroBitacora        bitacora    = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();

        public SugerenciaPromocion() : this(new DAL.SugerenciaPromocion(), new DAL.PlanSuscripcion()) { }

        public SugerenciaPromocion(DAL.Interfaces.ISugerenciaPromocionDAL dalSugerencia,
                                    DAL.Interfaces.IPlanSuscripcionDAL dalPlan)
        {
            this.dalSugerencia = dalSugerencia ?? throw new ArgumentNullException(nameof(dalSugerencia));
            this.dalPlan       = dalPlan       ?? throw new ArgumentNullException(nameof(dalPlan));
        }

        public List<BE.SugerenciaPromocion> ObtenerPendientes() => dalSugerencia.ObtenerPendientes();
        public List<BE.SugerenciaPromocion> ObtenerTodas() => dalSugerencia.ObtenerTodas();
        public BE.SugerenciaPromocion ObtenerPorId(int idSugerencia) => dalSugerencia.ObtenerPorId(idSugerencia);

        public int RegistrarSugerencia(string modulo, BE.OrigenMetrica origen, int idPlan,
                                       string motivo, BE.TipoDescuento tipoSugerido, decimal ingresoMensualEnRiesgo,
                                       decimal tasaRetencion)
        {
            PermisosAccion.Exigir(BE.Patentes.SugerenciaPromocion, BE.Patentes.SugerenciaPromocion);

            if (idPlan <= 0)
                throw new BE.AppException("err.bll.sugerenciapromocion.plan_requerido",
                    "Elija el plan al que apunta la sugerencia.");

            if (dalPlan.ObtenerPorId(idPlan) == null)
                throw new BE.AppException("err.bll.sugerenciapromocion.plan_inexistente",
                    "El plan seleccionado no existe.");

            if (string.IsNullOrWhiteSpace(motivo))
                throw new BE.AppException("err.bll.sugerenciapromocion.motivo_requerido",
                    "Debe indicar el motivo de la sugerencia.");
            ValidarLargoMotivo(motivo, "err.bll.sugerenciapromocion.motivo_largo",
                "El motivo de la sugerencia no puede superar los {0} caracteres.");

            tasaRetencion = Math.Round(tasaRetencion, 2, MidpointRounding.AwayFromZero);
            if (tasaRetencion <= 0 || tasaRetencion > 100)
                throw new BE.AppException("err.bll.sugerenciapromocion.tasa_invalida",
                    "La tasa de retención esperada debe ser mayor a 0 y hasta 100 %.");

            ingresoMensualEnRiesgo = Math.Round(ingresoMensualEnRiesgo, 2, MidpointRounding.AwayFromZero);
            decimal beneficioEstimado = BE.SugerenciaPromocion.CalcularBeneficio(ingresoMensualEnRiesgo, tasaRetencion);
            if (beneficioEstimado <= 0)
                throw new BE.AppException("err.bll.sugerenciapromocion.beneficio_invalido",
                    "El beneficio estimado debe ser mayor a cero.");

            var sugerencia = new BE.SugerenciaPromocion
            {
                IdPlan = idPlan,
                Motivo = motivo.Trim(),
                TipoDescuentoSugerido = tipoSugerido,
                BeneficioEstimado = beneficioEstimado,
                TasaRetencion = tasaRetencion,
                IngresoMensualEnRiesgo = ingresoMensualEnRiesgo,
                Estado = BE.EstadoSugerencia.Pendiente,
                OrigenMetrica = origen,
                IdUsuarioAlta = BLLHelper.ResolverUsuarioActivo(),
                FechaAlta = DateTime.Now
            };

            int idNuevo = dalSugerencia.Alta(sugerencia);

            string destino = $"plan ID {idPlan}";
            bitacora.Registrar(modulo,
                $"Sugerencia de promoción #{idNuevo} ({origen}): {destino}; Motivo: {sugerencia.Motivo}",
                BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Sugerencia de promoción #{idNuevo} para {destino}: beneficio estimado ${beneficioEstimado} " +
                $"(ingreso en riesgo ${ingresoMensualEnRiesgo} × retención {tasaRetencion} %)");

            return idNuevo;
        }

        public void DescartarSugerencia(string modulo, int idSugerencia, string motivo)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesAdminEditar, BE.Patentes.PromocionesAdmin);

            var sugerencia = dalSugerencia.ObtenerPorId(idSugerencia)
                ?? throw new BE.AppException("err.bll.promocion.sugerencia_inexistente",
                    "La sugerencia seleccionada no existe.");

            if (!sugerencia.PuedeEvaluarse() || !sugerencia.TransicionValida(BE.EstadoSugerencia.Descartada))
                throw new BE.AppException("err.bll.promocion.sugerencia_evaluada",
                    "La sugerencia seleccionada ya fue evaluada. Actualice la lista de sugerencias.");

            if (string.IsNullOrWhiteSpace(motivo))
                throw new BE.AppException("err.bll.sugerenciapromocion.motivodescarte_requerido",
                    "Debe indicar el motivo por el que se descarta la sugerencia.");
            ValidarLargoMotivo(motivo, "err.bll.sugerenciapromocion.motivodescarte_largo",
                "El motivo del descarte no puede superar los {0} caracteres.");

            if (!dalSugerencia.Descartar(idSugerencia, motivo.Trim(), DateTime.Now))
                throw new BE.AppException("err.bll.promocion.sugerencia_evaluada",
                    "La sugerencia seleccionada ya fue evaluada. Actualice la lista de sugerencias.");

            bitacora.Registrar(modulo, $"Descartar sugerencia de promoción #{idSugerencia}; Motivo: {motivo.Trim()}",
                BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Cancelacion,
                $"Administración descartó la sugerencia de promoción #{idSugerencia}: {motivo.Trim()}");
        }

        public const int LargoMaximoMotivo = 500;

        private static void ValidarLargoMotivo(string motivo, string clave, string mensaje)
        {
            if (motivo != null && motivo.Trim().Length > LargoMaximoMotivo)
                throw new BE.AppException(clave, mensaje, LargoMaximoMotivo);
        }
    }
}
