using System;

namespace BLL.Manejadores
{
    public sealed class PausarSuscripcionHandler : ManejadorRenovacion
    {
        private readonly DAL.Interfaces.IClienteDAL dalCliente;
        private readonly DAL.Interfaces.IRenovacionDAL dalRenovacion;
        private readonly DAL.Interfaces.IPrendaDAL dalPrenda;
        private readonly DAL.Interfaces.IPedidoDAL dalPedido;

        public const int MaxMesesPausa = 3;

        public PausarSuscripcionHandler(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.IRenovacionDAL dalRenovacion,
                                        DAL.Interfaces.IPrendaDAL dalPrenda = null,
                                        DAL.Interfaces.IPedidoDAL dalPedido = null)
        {
            this.dalPedido = dalPedido;
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalRenovacion = dalRenovacion ?? throw new ArgumentNullException(nameof(dalRenovacion));
            this.dalPrenda = dalPrenda;
        }

        public override ResultadoRenovacion Procesar(ContextoRenovacion contexto)
        {
            if (contexto.Decision != DecisionRenovacion.Pausar)
                return DelegarASucesor(contexto);

            if (!contexto.FechaPausaHasta.HasValue)
                throw new BE.AppException("err.bll.renovacion.pausa_sin_fecha",
                    "Debe indicar hasta cuándo queda pausada la suscripción.");

            if (contexto.FechaPausaHasta.Value.Date < DateTime.Today)
                throw new BE.AppException("err.bll.renovacion.pausa_fecha_pasada",
                    "La fecha de reanudación no puede ser anterior a hoy.");

            if (contexto.Cliente.EstaPausada)
                throw new BE.AppException("err.bll.renovacion.ya_pausada",
                    "La suscripción ya está pausada. Reanúdela antes de pedir una nueva pausa.");

            if (contexto.FechaPausaHasta.Value.Date > DateTime.Today.AddMonths(MaxMesesPausa))
                throw new BE.AppException("err.bll.renovacion.pausa_excede_tope",
                    "La pausa no puede superar los {0} meses (hasta el {1:d}).",
                    new object[] { MaxMesesPausa, DateTime.Today.AddMonths(MaxMesesPausa) });

            if (dalPrenda != null && dalPrenda.ObtenerPorCliente(contexto.Cliente.IdCliente).Count > 0)
                throw new BE.AppException("err.bll.renovacion.pausa_con_prendas",
                    "No se puede pausar: el cliente tiene prendas en uso pendientes de devolución.");

            if (dalPedido != null && dalPedido.TienePedidoActivo(contexto.Cliente.IdCliente))
                throw new BE.AppException("err.bll.renovacion.pedido_activo",
                    "No se puede pausar ni dar de baja la suscripción: el cliente tiene un pedido en curso. " +
                    "Espere a que termine su ciclo o cancélelo.");

            var cliente = contexto.Cliente;
            cliente.FechaPausaHasta = contexto.FechaPausaHasta;

            int diasPausa = (contexto.FechaPausaHasta.Value.Date - DateTime.Today).Days;
            if (cliente.FechaVencimiento.HasValue && cliente.FechaVencimiento.Value.Date > DateTime.Today)
                cliente.FechaVencimiento = cliente.FechaVencimiento.Value.AddDays(diasPausa);

            var ahora = DateTime.Now;
            int idRenovacion = 0;
            dalCliente.EjecutarTransaccion((conexion, tx) =>
            {
                dalCliente.ModificarEnTx(conexion, tx, cliente);
                idRenovacion = dalRenovacion.AltaEnTx(conexion, tx, new BE.Renovacion
                {
                    IdCliente = cliente.IdCliente,
                    IdPlanAnterior = cliente.IdPlan,
                    IdPlanNuevo = cliente.IdPlan,
                    FechaDeteccion = ahora,
                    FechaResolucion = ahora,
                    Resultado = BE.EstadoRenovacion.Pausada,
                    Actor = contexto.Actor
                });
            });

            return new ResultadoRenovacion
            {
                Resuelto = true,
                Estado = BE.EstadoRenovacion.Pausada,
                IdRenovacion = idRenovacion,
                Mensaje = $"Suscripción pausada hasta {contexto.FechaPausaHasta.Value:d}. El cliente no podrá generar nuevos pedidos hasta reanudarla.",
                Clave = "renov.msg.pausada",
                Args = new object[] { contexto.FechaPausaHasta.Value }
            };
        }
    }
}
