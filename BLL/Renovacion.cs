using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Renovacion : Interfaces.IRenovacionService
    {
        private readonly DAL.Interfaces.IRenovacionDAL dalRenovacion;
        private readonly Servicios.IRegistroBitacora bitacora = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();
        private readonly Manejadores.ManejadorRenovacion cadena;

        public Renovacion() : this(new DAL.Cliente(), new DAL.Renovacion(), new DAL.PlanSuscripcion(), new DAL.Prenda(), new DAL.Pedido()) { }

        private readonly DAL.Interfaces.IClienteDAL dalCliente;

        public Renovacion(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.IRenovacionDAL dalRenovacion,
                           DAL.Interfaces.IPlanSuscripcionDAL dalPlan, DAL.Interfaces.IPrendaDAL dalPrenda,
                           DAL.Interfaces.IPedidoDAL dalPedido = null)
        {
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalRenovacion = dalRenovacion ?? throw new ArgumentNullException(nameof(dalRenovacion));

            var verificar = new Manejadores.VerificarVencimientoHandler();
            var renovar   = new Manejadores.IntentarRenovarHandler(dalCliente, dalRenovacion);
            var cambio    = new Manejadores.CambioPlanHandler(dalCliente, dalPlan, dalRenovacion);
            var pausar    = new Manejadores.PausarSuscripcionHandler(dalCliente, dalRenovacion, dalPrenda, dalPedido);
            var baja      = new Manejadores.BajaSuscripcionHandler(dalCliente, dalRenovacion, dalPrenda, dalPedido);

            pausar.AgregarSiguiente(baja);
            cambio.AgregarSiguiente(pausar);
            renovar.AgregarSiguiente(cambio);
            verificar.AgregarSiguiente(renovar);
            cadena = verificar;
        }

        public Manejadores.ResultadoRenovacion Procesar(
            string modulo, BE.Cliente cliente, Manejadores.DecisionRenovacion decision,
            int? idPlanNuevo, BE.Builders.ModalidadCobro modalidad,
            DateTime? fechaPausaHasta = null)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));

            if (decision == Manejadores.DecisionRenovacion.Renovar || decision == Manejadores.DecisionRenovacion.CambiarPlan)
                BLLHelper.ExigirAdministrador("err.bll.renovacion.solo_admin",
                    "Renovar o cambiar el plan extiende la suscripción y tiene que pasar por Caja: " +
                    "registre una Nueva Contratación. Desde Renovación solo puede hacerlo un Administrador.");

            if (!cliente.TienePlan())
                throw new BE.AppException("err.bll.renovacion.sin_plan",
                    "{0} no tiene un plan de suscripción asignado. No corresponde procesar una renovación.",
                    cliente.NombreCompleto);

            if (dalCliente.TieneContratacionPendiente(cliente.IdCliente))
                throw new BE.AppException("err.bll.renovacion.contratacion_pendiente",
                    "{0} tiene una contratación pendiente de pago: la suscripción se define cuando Caja la cobre o la cancele.",
                    cliente.NombreCompleto);

            var contexto = new Manejadores.ContextoRenovacion
            {
                Cliente = cliente,
                Decision = decision,
                IdPlanNuevo = idPlanNuevo,
                FechaPausaHasta = fechaPausaHasta,
                Modalidad = modalidad,
                Actor = Sesion.Actor,
                Modulo = modulo
            };

            var resultado = cadena.Procesar(contexto);

            bitacora.Registrar(modulo,
                $"Renovación Cliente ID {cliente.IdCliente} ({cliente.NombreCompleto}): {resultado.Estado}, {resultado.Mensaje}",
                resultado.Estado == BE.EstadoRenovacion.Pendiente ? BE.Criticidad.Baja : BE.Criticidad.Media);

            if (resultado.Estado != BE.EstadoRenovacion.Pendiente)
                bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionCliente,
                    $"Renovación de suscripción: {cliente.NombreCompleto}, {resultado.Estado}, {resultado.Mensaje}",
                    idCliente: cliente.IdCliente);

            return resultado;
        }

        public List<BE.Cliente> ObtenerElegibles(Manejadores.DecisionRenovacion decision)
        {
            var pendientes = dalCliente.ObtenerIdsConContratacionPendiente();
            var conPlan = dalCliente.ObtenerTodos()
                .Where(c => c.TienePlan() && !pendientes.Contains(c.IdCliente))
                .ToList();

            var porDecision = decision == Manejadores.DecisionRenovacion.Pausar
                ? conPlan.Where(c => !c.EstaPausada)
                : conPlan.Where(c => c.RequiereGestionDeVencimiento());

            return porDecision.Union(conPlan.Where(c => c.EstaPausada)).ToList();
        }
    }
}
