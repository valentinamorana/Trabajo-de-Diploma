using System;

namespace BLL.Manejadores
{
    public sealed class AplicarGraciaHandler : ManejadorCobro
    {
        public const int DiasDeGracia = 5;

        private readonly DAL.Interfaces.IClienteDAL dalCliente;
        private readonly DAL.Interfaces.ICobroDAL dalCobro;

        public AplicarGraciaHandler(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.ICobroDAL dalCobro)
        {
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalCobro = dalCobro ?? throw new ArgumentNullException(nameof(dalCobro));
        }

        public override ResultadoCobro Procesar(ContextoCobro contexto)
        {
            if (contexto.Decision != DecisionCobro.PagoFallido)
                return DelegarASucesor(contexto);

            var cliente = contexto.Cliente;

            if (cliente.EstaSuspendidoPorPago)
                return DelegarASucesor(contexto);

            bool abreGracia = !cliente.EstaEnGracia;
            if (abreGracia)
                cliente.FechaLimiteGracia = DateTime.Today.AddDays(DiasDeGracia);

            var ahora = DateTime.Now;
            var cobro = new BE.Cobro
            {
                IdCliente = cliente.IdCliente,
                Importe = 0,
                FechaDeteccion = ahora,
                FechaResolucion = ahora,
                Resultado = BE.EstadoCobro.Gracia,
                Actor = contexto.Actor
            };

            int idCobro = 0;
            if (abreGracia)
            {
                dalCliente.EjecutarTransaccion((conexion, tx) =>
                {
                    dalCliente.ModificarEnTx(conexion, tx, cliente);
                    idCobro = dalCobro.AltaEnTx(conexion, tx, cobro);
                });
            }
            else
            {
                idCobro = dalCobro.Alta(cobro);
            }

            return new ResultadoCobro
            {
                Resuelto = true,
                Estado = BE.EstadoCobro.Gracia,
                IdCobro = idCobro,
                Mensaje = $"Cobro fallido. Período de gracia hasta {cliente.FechaLimiteGracia:d} " +
                          "para regularizar antes de suspender nuevos pedidos.",
                Clave = "cobro.msg.gracia",
                Args = new object[] { cliente.FechaLimiteGracia }
            };
        }
    }
}
