using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class ListaEspera : Interfaces.IListaEsperaService
    {
        public const int HORAS_RESERVA = 48;

        private readonly DAL.Interfaces.IListaEsperaDAL dalListaEspera;
        private readonly DAL.Interfaces.IPrendaDAL dalPrenda;
        private readonly DAL.Interfaces.IClienteDAL dalCliente;
        private readonly Servicios.IRegistroBitacora bitacora = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();

        public ListaEspera() : this(new DAL.ListaEspera(), new DAL.Prenda(), new DAL.Cliente()) { }

        public ListaEspera(DAL.Interfaces.IListaEsperaDAL dalListaEspera, DAL.Interfaces.IPrendaDAL dalPrenda,
                            DAL.Interfaces.IClienteDAL dalCliente)
        {
            this.dalListaEspera = dalListaEspera ?? throw new ArgumentNullException(nameof(dalListaEspera));
            this.dalPrenda = dalPrenda ?? throw new ArgumentNullException(nameof(dalPrenda));
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
        }

        public void Anotar(string modulo, int idPrenda, int idCliente)
        {
            PermisosAccion.Exigir(BE.Patentes.ListaEsperaEditar, BE.Patentes.ListaEspera);

            var prenda = dalPrenda.ObtenerPorId(idPrenda);
            if (prenda == null)
                throw new BE.AppException("err.bll.listaespera.prenda_inexistente",
                    "La prenda no existe.");
            if (!prenda.PuedeAnotarseEnEspera())
                throw new BE.AppException("err.bll.listaespera.prenda_no_enuso",
                    "'{0}' está {1}: no hace falta anotarse, ya se puede pedir directamente.",
                    prenda.Nombre, prenda.Estado);

            var cliente = dalCliente.ObtenerPorId(idCliente);
            if (cliente == null)
                throw new BE.AppException("err.bll.listaespera.cliente_inexistente",
                    "El cliente no existe.");
            if (!cliente.SuscripcionVigente())
                throw new BE.AppException("err.bll.listaespera.suscripcion_vencida",
                    "{0} no tiene una suscripción vigente.", cliente.NombreCompleto);

            bool yaAnotado = dalListaEspera.ObtenerPorPrenda(idPrenda).Any(le =>
                le.IdCliente == idCliente &&
                (le.Estado == BE.EstadoListaEspera.Pendiente || le.Estado == BE.EstadoListaEspera.Reservada));
            if (yaAnotado)
                throw new BE.AppException("err.bll.listaespera.ya_anotado",
                    "{0} ya está anotado en la lista de espera de '{1}'.",
                    cliente.NombreCompleto, prenda.Nombre);

            dalListaEspera.Alta(new BE.ListaEspera
            {
                IdPrenda  = idPrenda,
                IdCliente = idCliente,
                FechaAlta = DateTime.Now,
                Estado    = BE.EstadoListaEspera.Pendiente
            });

            bitacora.Registrar(modulo,
                $"Anotar en Lista de Espera: Prenda '{prenda.Nombre}' (ID {idPrenda}); Cliente: {cliente.NombreCompleto}",
                BE.Criticidad.Baja);

            bitacoraNeg.Registrar(BE.TipoEventoNegocio.ListaEspera,
                $"{cliente.NombreCompleto} se anotó en la lista de espera de '{prenda.Nombre}'",
                idPrenda: idPrenda, idCliente: idCliente);
        }

        public void Cancelar(string modulo, int idListaEspera)
        {
            PermisosAccion.Exigir(BE.Patentes.ListaEsperaEditar, BE.Patentes.ListaEspera);
            string actor = Sesion.Actor;

            var fila = dalListaEspera.ObtenerPorId(idListaEspera);
            if (fila == null)
                throw new BE.AppException("err.bll.listaespera.inexistente",
                    "La anotación no existe.");
            if (!fila.PuedeCancelarse())
                throw new BE.AppException("err.bll.listaespera.ya_resuelta",
                    "Esta anotación ya está {0} y no se puede cancelar.", fila.Estado);

            var estadoPrevio = fila.Estado;
            if (!dalListaEspera.CambiarEstado(idListaEspera, BE.EstadoListaEspera.Cancelada, fila.FechaLimiteReserva, actor, estadoPrevio))
                throw new BE.AppException("err.bll.listaespera.estado_cambiado",
                    "La anotación cambió en otra sesión. Actualice la lista y vuelva a intentarlo.");

            bitacora.Registrar(modulo,
                $"Cancelar Lista de Espera #{idListaEspera}: Prenda '{fila.NombrePrenda}'; Cliente: {fila.NombreCliente}",
                BE.Criticidad.Baja);

            if (estadoPrevio == BE.EstadoListaEspera.Reservada)
                ReservarSiguienteSiDisponible(fila.IdPrenda, actor);
        }

        private void ReservarSiguienteSiDisponible(int idPrenda, string actor)
        {
            var prenda = dalPrenda.ObtenerPorId(idPrenda);
            if (prenda != null && prenda.Estado == BE.EstadoPrenda.Disponible)
                ReservarSiguiente(idPrenda, actor);
        }

        public int LiberarReservasVencidas()
        {
            const string actor = Sesion.ActorSistema;
            int liberadas = 0;
            foreach (var fila in dalListaEspera.ObtenerActivas().Where(f => f.ReservaExpirada).ToList())
            {
                if (!dalListaEspera.CambiarEstado(fila.IdListaEspera, BE.EstadoListaEspera.Cancelada,
                                                  fila.FechaLimiteReserva, actor, BE.EstadoListaEspera.Reservada))
                    continue;
                liberadas++;
                bitacoraNeg.Registrar(BE.TipoEventoNegocio.ListaEspera,
                    $"Venció la reserva de '{fila.NombrePrenda}' para {fila.NombreCliente}: pasa al siguiente de la lista",
                    idPrenda: fila.IdPrenda, idCliente: fila.IdCliente);
                ReservarSiguienteSiDisponible(fila.IdPrenda, actor);
            }
            return liberadas;
        }

        public void NotificarSiCorresponde(int idPrenda)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            ReservarSiguiente(idPrenda, Sesion.Actor);
        }

        private void ReservarSiguiente(int idPrenda, string actor)
        {
            var fila = dalListaEspera.ObtenerPendienteMasAntigua(idPrenda);
            if (fila == null) return;

            var limite = DateTime.Now.AddHours(HORAS_RESERVA);
            if (!dalListaEspera.CambiarEstado(fila.IdListaEspera, BE.EstadoListaEspera.Reservada, limite, actor,
                                              BE.EstadoListaEspera.Pendiente))
                return;

            bitacora.Registrar("Prendas",
                $"Lista de Espera #{fila.IdListaEspera}: '{fila.NombrePrenda}' reservada para " +
                $"{fila.NombreCliente} hasta {limite:dd/MM HH:mm}",
                BE.Criticidad.Media);

            bitacoraNeg.Registrar(BE.TipoEventoNegocio.ListaEspera,
                $"'{fila.NombrePrenda}' reservada para {fila.NombreCliente} (Lista de Espera) hasta {limite:dd/MM/yyyy HH:mm}",
                idPrenda: idPrenda, idCliente: fila.IdCliente);
        }

        public bool EstaReservadaParaOtro(int idPrenda, int idClienteSolicitante)
            => dalListaEspera.ObtenerReservaVigenteDeOtro(idPrenda, idClienteSolicitante) != null;

        public void CerrarSiReservada(string modulo, int idPrenda, int idCliente)
        {
            PermisosAccion.Exigir(BE.Patentes.ControlStockEditar, BE.Patentes.ControlStock);
            string actor = Sesion.Actor;
            var fila = dalListaEspera.ObtenerReservaVigenteDeCliente(idPrenda, idCliente);
            if (fila == null) return;

            if (!dalListaEspera.CambiarEstado(fila.IdListaEspera, BE.EstadoListaEspera.Convertida, fila.FechaLimiteReserva,
                                              actor, BE.EstadoListaEspera.Reservada))
                return;

            bitacora.Registrar(modulo,
                $"Lista de Espera #{fila.IdListaEspera} cerrada: {fila.NombreCliente} retiró '{fila.NombrePrenda}'.",
                BE.Criticidad.Baja);
        }

        public List<int> ObtenerIdsReservadosParaOtro(int? idClienteSolicitante)
        {
            try
            {
                LiberarVencidasBestEffort();
                return dalListaEspera.ObtenerActivas()
                    .Where(le => le.ReservaVigente &&
                                 (!idClienteSolicitante.HasValue || le.IdCliente != idClienteSolicitante.Value))
                    .Select(le => le.IdPrenda)
                    .Distinct()
                    .ToList();
            }
            catch { return new List<int>(); }
        }

        public List<BE.ListaEspera> ObtenerActivas()
        {
            LiberarVencidasBestEffort();
            return dalListaEspera.ObtenerActivas();
        }

        private void LiberarVencidasBestEffort()
        {
            try { LiberarReservasVencidas(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.ListaEspera] Reservas vencidas: " + ex.Message); }
        }

        public int ContarReservadasVigentes()
        {
            try { return dalListaEspera.ContarReservadasVigentes(); }
            catch { return 0; }
        }
    }
}
