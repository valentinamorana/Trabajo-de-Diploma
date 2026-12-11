using System;

namespace BLL
{
    public class InspeccionDevolucion
    {
        private readonly DAL.Interfaces.IInspeccionDevolucionDAL _dal;
        private readonly Interfaces.IPrendaService _prenda;
        private readonly CargoPrenda _cargo;
        private readonly Func<DateTime> _hoy;

        private Servicios.IRegistroBitacora        _bitacoraLazy;
        private Servicios.IRegistroBitacoraNegocio _bitacoraNegLazy;
        private Servicios.IRegistroBitacora        Bitacora    => _bitacoraLazy    ?? (_bitacoraLazy    = Servicios.FabricaBitacora.CrearSistema());
        private Servicios.IRegistroBitacoraNegocio BitacoraNeg => _bitacoraNegLazy ?? (_bitacoraNegLazy = Servicios.FabricaBitacora.CrearNegocio());

        public InspeccionDevolucion() : this(new DAL.InspeccionDevolucion(), new Prenda()) { }

        public InspeccionDevolucion(DAL.Interfaces.IInspeccionDevolucionDAL dal, Interfaces.IPrendaService prenda,
                                    Func<DateTime> hoy = null)
        {
            _hoy    = hoy ?? (() => DateTime.Today);
            _dal    = dal    ?? throw new ArgumentNullException(nameof(dal));
            _prenda = prenda ?? throw new ArgumentNullException(nameof(prenda));
            _cargo  = new CargoPrenda(new DAL.CargoPrenda());
        }

        public void AprobarReingreso(string modulo, BE.Prenda prenda)
        {
            if (prenda == null) throw new ArgumentNullException(nameof(prenda));
            _prenda.ReingresarInspeccionada(modulo, prenda);
        }

        public int DarDeBajaConCargo(string modulo, BE.Prenda prenda, string motivo, decimal monto)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            if (prenda != null && prenda.Estado == BE.EstadoPrenda.EnLimpieza &&
                !_prenda.EstaPendienteDeInspeccion(prenda))
                throw new BE.AppException("err.bll.insp.no_devuelta",
                    "La prenda '{0}' no viene de una devolución: no se le puede cobrar al último cliente. Si no sirve más, dela de baja desde Prendas.",
                    prenda.Nombre);
            return BajaConCargo(modulo, prenda, motivo, monto, BE.EstadoPrenda.EnLimpieza,
                            "err.bll.insp.no_en_limpieza",
                            "Solo se puede dar de baja con cargo una prenda En Limpieza pendiente de inspección.");
        }

        public int ReportarPerdida(string modulo, BE.Prenda prenda, string motivo, decimal monto)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            if (prenda == null) throw new ArgumentNullException(nameof(prenda));
            if (prenda.Estado != BE.EstadoPrenda.EnUso)
                throw new BE.AppException("err.bll.insp.no_en_uso", "Solo se puede reportar como perdida una prenda En Uso.");

            var pedido = _dal.ObtenerPedidoEnCurso(prenda.IdPrenda);
            Politicas.PoliticaCompraTacita.Exigir(pedido, _hoy());

            return BajaConCargo(modulo, prenda, motivo, monto, BE.EstadoPrenda.EnUso,
                                "err.bll.insp.no_en_uso",
                                "Solo se puede reportar como perdida una prenda En Uso.", pedido?.IdPedido);
        }

        public bool PuedeReportarPerdida(BE.Prenda prenda, BE.Pedido pedido) =>
            prenda != null && PermisosAccion.Puede(BE.Patentes.StockEditar) && prenda.PuedeReportarsePerdida() &&
            Politicas.PoliticaCompraTacita.PlazoVencido(pedido, _hoy());

        private int BajaConCargo(string modulo, BE.Prenda prenda, string motivo, decimal monto,
                                 BE.EstadoPrenda estadoEsperado, string claveEstado, string fallbackEstado,
                                 int? idPedidoACerrar = null)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            if (prenda == null) throw new ArgumentNullException(nameof(prenda));

            if (prenda.Estado != estadoEsperado || !prenda.TransicionPermitida(BE.EstadoPrenda.Baja))
                throw new BE.AppException(claveEstado, fallbackEstado);

            if (!prenda.IdUltimoCliente.HasValue)
                throw new BE.AppException("err.bll.cargoprenda.sin_cliente",
                    "La prenda '{0}' no tiene un último cliente registrado; no se le puede cargar el costo a nadie.",
                    prenda.Nombre);

            _cargo.ValidarDatos(motivo, monto);

            string quien = Sesion.Actor;
            var cargo = new BE.CargoPrenda
            {
                IdPrenda      = prenda.IdPrenda,
                IdCliente     = prenda.IdUltimoCliente.Value,
                Motivo        = motivo,
                Monto         = monto,
                FechaRegistro = DateTime.Now,
                Actor         = quien,
                Estado        = BE.EstadoCargo.Pendiente
            };

            int idCargo = _dal.DarDeBajaConCargo(cargo, estadoEsperado, idPedidoACerrar);
            cargo.IdCargo = idCargo;

            prenda.ControlarEstado(BE.EstadoPrenda.Baja);
            prenda.IdClienteActual = null;

            try
            {
                Bitacora.Registrar(modulo,
                    $"Cargo por daño/pérdida: Prenda ID {prenda.IdPrenda} '{prenda.Nombre}'; ${monto} ({motivo})",
                    BE.Criticidad.Media);
                Bitacora.Registrar(modulo,
                    $"Estado Prenda ID {prenda.IdPrenda} '{prenda.Nombre}': {estadoEsperado} → {BE.EstadoPrenda.Baja}",
                    BE.Criticidad.Media);
                BitacoraNeg.Registrar(BE.TipoEventoNegocio.CambioEstadoPrenda,
                    $"Cargo por daño/pérdida: prenda '{prenda.Nombre}', ${monto}, {motivo}, se sumará al próximo cobro de " +
                    (prenda.NombreUltimoCliente ?? "cliente ID " + prenda.IdUltimoCliente),
                    idPrenda: prenda.IdPrenda, idCliente: prenda.IdUltimoCliente);
                BitacoraNeg.Registrar(BE.TipoEventoNegocio.CambioEstadoPrenda,
                    $"Prenda '{prenda.Nombre}' (ID {prenda.IdPrenda}): {estadoEsperado} → {BE.EstadoPrenda.Baja}",
                    idPrenda: prenda.IdPrenda);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[BLL.InspeccionDevolucion] Bitácora: " + ex.Message);
            }

            return idCargo;
        }
    }
}
