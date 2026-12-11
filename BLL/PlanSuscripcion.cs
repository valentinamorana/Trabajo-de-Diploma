using System;
using System.Collections.Generic;

namespace BLL
{
    public class PlanSuscripcion : Interfaces.IPlanSuscripcionService
    {
        private readonly DAL.Interfaces.IPlanSuscripcionDAL dalPlan;
        private DAL.Cliente _dalCliente;
        private DAL.Cliente dalCliente => _dalCliente ?? (_dalCliente = new DAL.Cliente());
        private DAL.Interfaces.IContratacionDAL _dalContratacion;
        private DAL.Interfaces.IContratacionDAL dalContratacion => _dalContratacion ?? (_dalContratacion = new DAL.Contratacion());

        private readonly Servicios.IRegistroBitacora bitacora;
        private const string Modulo = "Planes de Suscripción";

        public PlanSuscripcion() : this(new DAL.PlanSuscripcion()) { }
        public PlanSuscripcion(DAL.Interfaces.IPlanSuscripcionDAL dalPlan, Servicios.IRegistroBitacora bitacora = null,
                               DAL.Interfaces.IContratacionDAL dalContratacion = null)
        {
            this.dalPlan = dalPlan ?? throw new ArgumentNullException(nameof(dalPlan));
            _dalContratacion = dalContratacion;
            this.bitacora = bitacora ?? Servicios.FabricaBitacora.CrearSistema();
        }

        public List<BE.PlanSuscripcion> ObtenerActivos()
        {
            return dalPlan.ObtenerActivos();
        }

        public List<BE.PlanSuscripcion> ObtenerTodos()
        {
            return dalPlan.ObtenerTodos();
        }

        public void Alta(BE.PlanSuscripcion plan)
        {
            PermisosAccion.Exigir(BE.Patentes.PlanSuscripcionesEditar, BE.Patentes.PlanSuscripciones);
            Validar(plan);
            plan.Estado = true;
            dalPlan.Alta(plan);
            bitacora.Registrar(Modulo,
                $"Alta de plan '{plan.Nombre}': {plan.LimitePrendas} prenda(s), precio {plan.Precio:N2}",
                BE.Criticidad.Media);
        }

        public void Modificar(BE.PlanSuscripcion plan)
        {
            PermisosAccion.Exigir(BE.Patentes.PlanSuscripcionesEditar, BE.Patentes.PlanSuscripciones);
            Validar(plan);

            var actual = dalPlan.ObtenerPorId(plan.IdPlan);
            if (actual != null) plan.Estado = actual.Estado;

            dalPlan.Modificar(plan);
            bitacora.Registrar(Modulo,
                $"Modificación del plan #{plan.IdPlan} '{plan.Nombre}': {plan.LimitePrendas} prenda(s), precio {plan.Precio:N2}" +
                (actual != null ? $" (antes: '{actual.Nombre}', {actual.LimitePrendas} prenda(s), precio {actual.Precio:N2})" : ""),
                BE.Criticidad.Media);
        }

        public void Desactivar(int idPlan)
        {
            PermisosAccion.Exigir(BE.Patentes.PlanSuscripcionesEditar, BE.Patentes.PlanSuscripciones);
            int pendientes = dalContratacion.ObtenerPendientesDePago().FindAll(c => c.IdPlan == idPlan).Count;
            if (pendientes > 0)
                throw new BE.AppException("err.bll.plan.tiene_contrataciones",
                    "No se puede desactivar el plan: tiene {0} contratación(es) pendiente(s) de pago. " +
                    "Caja tiene que cobrarlas o anularlas antes.",
                    pendientes);
            int clientesActivos = dalCliente.ContarClientesActivosPorPlan(idPlan);
            if (clientesActivos > 0)
                throw new BE.AppException("err.bll.plan.tiene_clientes",
                    "No se puede desactivar el plan: tiene {0} cliente(s) activo(s) asignado(s). " +
                    "Reasígnelos a otro plan antes de desactivarlo.",
                    clientesActivos);

            dalPlan.Desactivar(idPlan);
            bitacora.Registrar(Modulo, $"Desactivación del plan #{idPlan}", BE.Criticidad.Media);
        }

        public void Activar(int idPlan)
        {
            PermisosAccion.Exigir(BE.Patentes.PlanSuscripcionesEditar, BE.Patentes.PlanSuscripciones);
            dalPlan.Activar(idPlan);
            bitacora.Registrar(Modulo, $"Reactivación del plan #{idPlan}", BE.Criticidad.Media);
        }

        private void Validar(BE.PlanSuscripcion plan)
        {
            if (plan == null)
                throw new ArgumentNullException(nameof(plan));

            if (string.IsNullOrWhiteSpace(plan.Nombre))
                throw new BE.AppException("err.bll.plan.nombre_requerido",
                    "El nombre del plan es obligatorio.");

            if (plan.LimitePrendas <= 0)
                throw new BE.AppException("err.bll.plan.limite_invalido",
                    "El límite de prendas debe ser mayor que cero.");

            foreach (char c in plan.Nombre)
                if (!char.IsLetter(c) && c != ' ')
                    throw new BE.AppException("err.bll.plan.nombre_letras",
                        "El nombre del plan solo puede contener letras y espacios.");

            if (plan.Precio <= 0)
                throw new BE.AppException("err.bll.plan.precio_cero",
                    "El precio debe ser mayor a cero.");
        }
    }
}
