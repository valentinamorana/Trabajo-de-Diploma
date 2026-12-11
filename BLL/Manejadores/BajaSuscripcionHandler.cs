using System;

namespace BLL.Manejadores
{
    public sealed class BajaSuscripcionHandler : ManejadorRenovacion
    {
        private readonly DAL.Interfaces.IClienteDAL dalCliente;
        private readonly DAL.Interfaces.IRenovacionDAL dalRenovacion;
        private readonly DAL.Interfaces.IPrendaDAL dalPrenda;
        private readonly DAL.Interfaces.IPedidoDAL dalPedido;

        public BajaSuscripcionHandler(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.IRenovacionDAL dalRenovacion,
                                       DAL.Interfaces.IPrendaDAL dalPrenda,
                                       DAL.Interfaces.IPedidoDAL dalPedido = null)
        {
            this.dalPedido = dalPedido;
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalRenovacion = dalRenovacion ?? throw new ArgumentNullException(nameof(dalRenovacion));
            this.dalPrenda = dalPrenda ?? throw new ArgumentNullException(nameof(dalPrenda));
        }

        public override ResultadoRenovacion Procesar(ContextoRenovacion contexto)
        {
            if (dalPedido != null && dalPedido.TienePedidoActivo(contexto.Cliente.IdCliente))
                throw new BE.AppException("err.bll.renovacion.pedido_activo",
                    "No se puede pausar ni dar de baja la suscripción: el cliente tiene un pedido en curso. " +
                    "Espere a que termine su ciclo o cancélelo.");

            var cliente = contexto.Cliente;
            int? idPlanAnterior = cliente.IdPlan;

            cliente.IdPlan            = null;
            cliente.NombrePlan        = null;
            cliente.FechaVencimiento  = null;
            cliente.FechaPausaHasta   = null;
            cliente.FechaLimiteGracia = null;

            var ahora = DateTime.Now;
            int idRenovacion = 0;
            dalCliente.EjecutarTransaccion((conexion, tx) =>
            {
                dalCliente.ModificarEnTx(conexion, tx, cliente);
                idRenovacion = dalRenovacion.AltaEnTx(conexion, tx, new BE.Renovacion
                {
                    IdCliente = cliente.IdCliente,
                    IdPlanAnterior = idPlanAnterior,
                    IdPlanNuevo = null,
                    FechaDeteccion = ahora,
                    FechaResolucion = ahora,
                    Resultado = BE.EstadoRenovacion.Baja,
                    Actor = contexto.Actor
                });
            });

            var prendasEnUso = dalPrenda.ObtenerPorCliente(cliente.IdCliente);
            bool conPrendas = prendasEnUso.Count > 0;

            string mensaje = "Suscripción dada de baja. El cliente no podrá generar nuevos pedidos.";
            if (conPrendas)
                mensaje += $" Tiene {prendasEnUso.Count} prenda(s) en uso; solicite su devolución.";

            return new ResultadoRenovacion
            {
                Resuelto = true,
                Estado = BE.EstadoRenovacion.Baja,
                IdRenovacion = idRenovacion,
                Mensaje = mensaje,
                Clave = conPrendas ? "renov.msg.baja_conprendas" : "renov.msg.baja",
                Args = conPrendas ? new object[] { prendasEnUso.Count } : null
            };
        }
    }
}
