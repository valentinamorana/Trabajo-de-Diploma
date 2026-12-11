using System;

namespace BLL.Manejadores
{
    public sealed class SuspenderHandler : ManejadorCobro
    {
        private readonly DAL.Interfaces.ICobroDAL dalCobro;

        public SuspenderHandler(DAL.Interfaces.ICobroDAL dalCobro)
        {
            this.dalCobro = dalCobro ?? throw new ArgumentNullException(nameof(dalCobro));
        }

        public override ResultadoCobro Procesar(ContextoCobro contexto)
        {
            var cliente = contexto.Cliente;

            var ahora = DateTime.Now;
            int idCobro = dalCobro.Alta(new BE.Cobro
            {
                IdCliente = cliente.IdCliente,
                Importe = 0,
                FechaDeteccion = ahora,
                FechaResolucion = ahora,
                Resultado = BE.EstadoCobro.Suspendido,
                Actor = contexto.Actor
            });

            return new ResultadoCobro
            {
                Resuelto = true,
                Estado = BE.EstadoCobro.Suspendido,
                IdCobro = idCobro,
                Mensaje = "Venció el período de gracia sin regularizar el cobro. " +
                          "El cliente no podrá generar nuevos pedidos hasta registrar un cobro exitoso.",
                Clave = "cobro.msg.suspendido",
                Args = null
            };
        }
    }
}
