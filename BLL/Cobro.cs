using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Cobro : Interfaces.ICobroService
    {
        private readonly DAL.Interfaces.ICobroDAL dalCobro;
        private readonly DAL.Interfaces.IClienteDAL dalCliente;
        private readonly DAL.Interfaces.ICargoPrendaDAL dalCargoPrenda;
        private readonly DAL.Interfaces.IPromocionDAL dalPromocion;
        private readonly Servicios.IRegistroBitacora bitacora = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();
        private readonly Manejadores.ManejadorCobro cadena;

        public Cobro() : this(new DAL.Cliente(), new DAL.Cobro(), new DAL.CargoPrenda(), new DAL.Promocion()) { }

        public Cobro(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.ICobroDAL dalCobro,
                      DAL.Interfaces.ICargoPrendaDAL dalCargoPrenda,
                      DAL.Interfaces.IPromocionDAL dalPromocion = null)
        {
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalCobro = dalCobro ?? throw new ArgumentNullException(nameof(dalCobro));
            this.dalCargoPrenda = dalCargoPrenda ?? throw new ArgumentNullException(nameof(dalCargoPrenda));
            this.dalPromocion = dalPromocion;

            var detectar  = new Manejadores.DetectarCobroHandler();
            var procesar  = new Manejadores.ProcesarPagoHandler(dalCliente, dalCobro, dalCargoPrenda, dalPromocion);
            var gracia    = new Manejadores.AplicarGraciaHandler(dalCliente, dalCobro);
            var suspender = new Manejadores.SuspenderHandler(dalCobro);

            gracia.AgregarSiguiente(suspender);
            procesar.AgregarSiguiente(gracia);
            detectar.AgregarSiguiente(procesar);
            cadena = detectar;
        }

        public Manejadores.ResultadoCobro Procesar(
            string modulo, BE.Cliente cliente, Manejadores.DecisionCobro decision,
            BE.Builders.ModalidadCobro modalidad, int? idMedioPago = null)
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));

            if (!cliente.TienePlan())
                throw new BE.AppException("err.bll.cobro.sin_plan",
                    "{0} no tiene un plan de suscripción asignado. No corresponde procesar un cobro.",
                    cliente.NombreCompleto);

            if (cliente.EstaPausada)
                throw new BE.AppException("err.bll.cobro.suscripcion_pausada",
                    "La suscripción de {0} está pausada: reanúdela desde Suscriptores → Renovación de Suscripción antes de cobrar.",
                    cliente.NombreCompleto);

            if (dalCliente.TieneContratacionPendiente(cliente.IdCliente))
                throw new BE.AppException("err.bll.cobro.contratacion_pendiente",
                    "{0} tiene una contratación pendiente de pago: la suscripción se define cuando Caja la cobre o la cancele.",
                    cliente.NombreCompleto);

            if (decision == Manejadores.DecisionCobro.Cobrado)
            {
                if (!idMedioPago.HasValue)
                    throw new BE.AppException("err.bll.cobro.medio_requerido",
                        "Indique el medio de pago con el que abonó el cliente.");
                if (!ObtenerMediosPago().Exists(m => m.IdMedioPago == idMedioPago.Value))
                    throw new BE.AppException("err.bll.contratacion.medio_invalido",
                        "El medio de pago indicado no existe.");
            }

            var contexto = new Manejadores.ContextoCobro
            {
                Cliente = cliente,
                Decision = decision,
                Modalidad = modalidad,
                Actor = Sesion.Actor,
                Modulo = modulo,
                IdMedioPago = decision == Manejadores.DecisionCobro.Cobrado ? idMedioPago : null
            };

            var resultado = cadena.Procesar(contexto);

            bitacora.Registrar(modulo,
                $"Cobro Cliente ID {cliente.IdCliente} ({cliente.NombreCompleto}): {resultado.Estado}, {resultado.Mensaje}",
                resultado.Estado == BE.EstadoCobro.Pendiente ? BE.Criticidad.Baja : BE.Criticidad.Media);

            if (resultado.Estado != BE.EstadoCobro.Pendiente)
                bitacoraNeg.Registrar(BE.TipoEventoNegocio.CobroSuscripcion,
                    $"Cobro de suscripción: {cliente.NombreCompleto}, {resultado.Estado}, {resultado.Mensaje}",
                    idCliente: cliente.IdCliente);

            return resultado;
        }

        public BE.Cobro ObtenerCobro(int idCobro) => dalCobro.ObtenerPorId(idCobro);

        public List<BE.MedioPago> ObtenerMediosPago() =>
            (dalCobro.ObtenerMediosPago() ?? new List<BE.MedioPago>()).Where(m => m.Activo).ToList();

        public List<BE.Cliente> ObtenerElegibles()
        {
            var pendientes = dalCliente.ObtenerIdsConContratacionPendiente();
            return dalCliente.ObtenerTodos()
                .Where(c => c.TienePlan() && !c.EstaPausada && c.RequiereGestionDeVencimiento() && !pendientes.Contains(c.IdCliente))
                .ToList();
        }

        public BE.PrevisualizacionCobro PrevisualizarCobro(int idCliente,
            BE.Builders.ModalidadCobro modalidad = BE.Builders.ModalidadCobro.Mensual)
        {
            var pendientes = dalCargoPrenda.ObtenerPendientesPorCliente(idCliente) ?? new List<BE.CargoPrenda>();
            var previa = new BE.PrevisualizacionCobro
            {
                CantidadCargosPendientes = pendientes.Count,
                TotalCargosPendientes    = pendientes.Sum(c => c.Monto)
            };

            var cliente = dalCliente.ObtenerPorId(idCliente);
            if (cliente != null && cliente.TienePlan())
            {
                var r = Manejadores.ProcesarPagoHandler.CalcularDescuento(cliente, modalidad, ObtenerPromocionesVigentes());
                previa.Bruto = r.Bruto;
                previa.Descuento = r.Descuento;
                previa.NombrePromocion = r.Promocion?.Nombre;
                previa.UsaCreditoReferido = r.UsaCreditoReferido;
            }
            return previa;
        }

        private List<BE.Promocion> ObtenerPromocionesVigentes()
        {
            if (dalPromocion == null) return new List<BE.Promocion>();
            try { return dalPromocion.ObtenerVigentes(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[BLL.Cobro] Promociones no disponibles: " + ex.Message);
                return new List<BE.Promocion>();
            }
        }
    }
}
