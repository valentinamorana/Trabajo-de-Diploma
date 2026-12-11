using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Prenda : Interfaces.IPrendaService
    {
        private readonly DAL.Interfaces.IPrendaDAL              dalPrenda;
        private readonly DAL.Interfaces.IMantenimientoPrendaDAL dalMantenimiento;
        private readonly Servicios.IRegistroBitacora          bitacora         = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio   bitacoraNeg      = Servicios.FabricaBitacora.CrearNegocio();

        private Interfaces.IListaEsperaService _listaEsperaLazy;
        private Interfaces.IListaEsperaService listaEsperaBLL => _listaEsperaLazy ?? (_listaEsperaLazy = new ListaEspera());

        public Prenda() : this(new DAL.Prenda(), new DAL.MantenimientoPrenda()) { }

        public Prenda(DAL.Interfaces.IPrendaDAL dalPrenda, DAL.Interfaces.IMantenimientoPrendaDAL dalMantenimiento)
        {
            this.dalPrenda        = dalPrenda ?? throw new ArgumentNullException(nameof(dalPrenda));
            this.dalMantenimiento = dalMantenimiento ?? throw new ArgumentNullException(nameof(dalMantenimiento));
        }

        public Prenda(DAL.Interfaces.IPrendaDAL dalPrenda, DAL.Interfaces.IMantenimientoPrendaDAL dalMantenimiento,
                      Interfaces.IListaEsperaService listaEsperaBLL)
            : this(dalPrenda, dalMantenimiento)
        {
            _listaEsperaLazy = listaEsperaBLL ?? throw new ArgumentNullException(nameof(listaEsperaBLL));
        }

        public List<BE.Prenda> ObtenerTodos()                   => dalPrenda.ObtenerTodos();

        private DAL.Interfaces.IControlCambiosPrendaDAL _dalVersiones;
        internal DAL.Interfaces.IControlCambiosPrendaDAL DalVersiones
        {
            get => _dalVersiones ?? (_dalVersiones = new DAL.ControlCambiosPrenda());
            set => _dalVersiones = value;
        }

        public List<BE.VersionPrenda> ObtenerVersiones(int idPrenda)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            return DalVersiones.ObtenerPorPrenda(idPrenda);
        }

        public void ReactivarVersion(string modulo, int idPrendaC)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);

            var version = DalVersiones.ObtenerPorId(idPrendaC)
                ?? throw new BE.AppException("err.bll.prendac.inexistente", "La versión elegida ya no existe.");
            var prenda = dalPrenda.ObtenerPorId(version.IdPrenda)
                ?? throw new BE.AppException("err.bll.prenda.inexistente", "La prenda no existe.");

            if (prenda.Estado == BE.EstadoPrenda.Baja)
                throw new BE.AppException("err.bll.prendac.baja",
                    "La prenda está dada de baja: no se puede reactivar una versión anterior.");
            if (version.Activo)
                throw new BE.AppException("err.bll.prendac.activa",
                    "Esa versión ya es la activa: no hay nada que reactivar.");
            if (!string.IsNullOrEmpty(version.Categoria)
                && !ObtenerCategorias().Exists(c => string.Equals(c, version.Categoria, StringComparison.CurrentCultureIgnoreCase)))
                throw new BE.AppException("err.bll.prendac.categoria",
                    "La categoría «{0}» de esa versión ya no está en el catálogo: no se puede reactivar.", version.Categoria);

            if (!DalVersiones.Reactivar(idPrendaC))
                throw new BE.AppException("err.bll.prendac.concurrencia",
                    "La prenda cambió mientras tanto (otra sesión la modificó o la dio de baja). Vuelva a abrir el control de cambios.");

            bitacora.Registrar(modulo, BE.ActividadesBitacora.ReactivacionVersionPrenda, BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionPrenda,
                $"Reactivación de la versión {idPrendaC} de '{version.Nombre}' (ID {version.IdPrenda}, versión del {version.FechaCambio:g})",
                idPrenda: version.IdPrenda);
        }

        public List<string> ObtenerCategorias() =>
            (dalPrenda.ObtenerCategorias() ?? new List<string>())
                .OrderBy(c => c, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        public List<string> ObtenerCategoriasParaEditar(string categoriaActual)
        {
            var lista = ObtenerCategorias();
            if (!string.IsNullOrWhiteSpace(categoriaActual)
                && !lista.Exists(c => string.Equals(c, categoriaActual.Trim(), StringComparison.CurrentCultureIgnoreCase)))
                lista.Add(categoriaActual.Trim());
            return lista;
        }
        public List<BE.Prenda> ObtenerPorCliente(int id)       => dalPrenda.ObtenerPorCliente(id);

        public List<BE.Prenda> ObtenerDisponibles(int? idClienteSolicitante = null)
        {
            var disponibles = dalPrenda.ObtenerDisponibles(idClienteSolicitante);
            var reservadasParaOtro = listaEsperaBLL.ObtenerIdsReservadosParaOtro(idClienteSolicitante);
            return reservadasParaOtro.Count == 0
                ? disponibles
                : disponibles.FindAll(p => !reservadasParaOtro.Contains(p.IdPrenda));
        }

        public void Alta(string modulo, BE.Prenda prenda)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            Validar(prenda);
            prenda.Estado    = BE.EstadoPrenda.Disponible;
            prenda.FechaAlta = DateTime.Now;

            int idNuevo = dalPrenda.Alta(prenda);
            prenda.IdPrenda = idNuevo;

            bitacora.Registrar(modulo,
                $"Alta Prenda: {prenda.Nombre} (Talle {prenda.Talle}, {prenda.Color})",
                BE.Criticidad.Baja);

            bitacoraNeg.Registrar(
                BE.TipoEventoNegocio.AltaPrenda,
                $"Nueva prenda: {prenda.Nombre}, Talle {prenda.Talle}, {prenda.Color}, {prenda.Categoria}",
                idPrenda: idNuevo);
        }

        public void Modificar(string modulo, BE.Prenda prenda)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            Validar(prenda);
            dalPrenda.Modificar(prenda);

            bitacora.Registrar(modulo,
                $"Modificar Prenda ID {prenda.IdPrenda}: {prenda.Nombre}",
                BE.Criticidad.Baja);

            bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionPrenda,
                $"Modificación prenda: '{prenda.Nombre}' (ID {prenda.IdPrenda}), Talle {prenda.Talle}, {prenda.Color}",
                idPrenda: prenda.IdPrenda);
        }

        public void CambiarEstado(string modulo, BE.Prenda prenda, BE.EstadoPrenda nuevoEstado)
            => CambiarEstado(modulo, prenda, nuevoEstado, porInspeccion: false);

        public void ReingresarInspeccionada(string modulo, BE.Prenda prenda)
        {
            if (prenda == null) throw new ArgumentNullException(nameof(prenda));
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            if (!EstaPendienteDeInspeccion(prenda))
                throw new BE.AppException("err.bll.insp.reingreso_fuera_de_cola",
                    "La prenda '{0}' no está pendiente de inspección: no viene de una devolución o ya se resolvió.",
                    prenda.Nombre);
            CambiarEstado(modulo, prenda, BE.EstadoPrenda.Disponible, porInspeccion: true);
        }

        private void CambiarEstado(string modulo, BE.Prenda prenda, BE.EstadoPrenda nuevoEstado, bool porInspeccion)
        {
            PermisosAccion.Exigir(BE.Patentes.StockEditar, BE.Patentes.Stock);
            string actor = Sesion.Actor;

            BE.EstadoPrenda estadoAnterior = prenda.Estado;

            if (RequiereFlujoPerdida(estadoAnterior, nuevoEstado))
                throw new BE.AppException("err.bll.prenda.baja_requiere_flujoperdida",
                    "Una prenda en uso solo puede darse de baja a través de 'Reportar Prenda Perdida' " +
                    "(con cargo de reposición al cliente), no directamente.");

            if (!porInspeccion && nuevoEstado == BE.EstadoPrenda.Disponible && RequiereInspeccion(prenda, nuevoEstado))
                throw new BE.AppException("err.bll.prenda.reingreso_requiere_inspeccion",
                    "Una prenda devuelta por un cliente solo vuelve a Disponible desde la Inspección de Devolución, " +
                    "no directamente.");
            if (nuevoEstado == BE.EstadoPrenda.Baja && RequiereInspeccion(prenda, nuevoEstado))
                throw new BE.AppException("err.bll.prenda.baja_requiere_inspeccion",
                    "Una prenda En Limpieza solo puede darse de baja desde la Inspección de Devolución " +
                    "(que registra el cargo por el daño), no directamente.");

            if (!prenda.ControlarEstado(nuevoEstado))
            {
                if (estadoAnterior == BE.EstadoPrenda.Baja)
                    throw new BE.AppException("err.bll.prenda.transicion_baja",
                        "Una prenda dada de baja no puede cambiar de estado.");
                if (estadoAnterior == BE.EstadoPrenda.EnUso)
                    throw new BE.AppException("err.bll.prenda.transicion_enuso",
                        "El estado de una prenda en uso se actualiza automáticamente al procesar pedidos.\n" +
                        "La única excepción manual es reportarla como perdida (PN04, módulo de Pedidos Realizados).");
                throw new BE.AppException("err.bll.prenda.transicion_generica",
                    "La transición de '{0}' a '{1}' no está permitida.",
                    estadoAnterior.ToString(), nuevoEstado.ToString());
            }

            int? idCliente = nuevoEstado == BE.EstadoPrenda.EnUso
                ? prenda.IdClienteActual
                : null;

            var mantenimiento = nuevoEstado == BE.EstadoPrenda.EnLimpieza
                ? DAL.Interfaces.MovimientoMantenimiento.Abrir
                : estadoAnterior == BE.EstadoPrenda.EnLimpieza && SaleDeLimpieza(nuevoEstado)
                    ? DAL.Interfaces.MovimientoMantenimiento.Cerrar
                    : DAL.Interfaces.MovimientoMantenimiento.Ninguno;

            try
            {
                dalPrenda.CambiarEstado(prenda.IdPrenda, estadoAnterior, nuevoEstado, idCliente, mantenimiento, actor);
            }
            catch
            {
                prenda.Estado = estadoAnterior;
                throw;
            }

            if (estadoAnterior == BE.EstadoPrenda.EnLimpieza && nuevoEstado == BE.EstadoPrenda.Disponible)
            {
                try { listaEsperaBLL.NotificarSiCorresponde(prenda.IdPrenda); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError($"[BLL.Prenda] Lista de Espera: {ex.Message}"); }
            }

            bitacora.Registrar(modulo,
                $"Estado Prenda ID {prenda.IdPrenda} '{prenda.Nombre}': {estadoAnterior} → {nuevoEstado}",
                BE.Criticidad.Media);

            bitacoraNeg.Registrar(
                BE.TipoEventoNegocio.CambioEstadoPrenda,
                $"Prenda '{prenda.Nombre}' (ID {prenda.IdPrenda}): {estadoAnterior} → {nuevoEstado}",
                idPrenda: prenda.IdPrenda);
        }

        private static bool RequiereFlujoPerdida(BE.EstadoPrenda desde, BE.EstadoPrenda hacia) =>
            desde == BE.EstadoPrenda.EnUso && hacia == BE.EstadoPrenda.Baja;

        private bool RequiereInspeccion(BE.Prenda prenda, BE.EstadoPrenda hacia) =>
            SaleDeLimpieza(hacia) && EstaEnColaSegun(prenda);

        private static bool SaleDeLimpieza(BE.EstadoPrenda hacia) =>
            hacia == BE.EstadoPrenda.Baja || hacia == BE.EstadoPrenda.Disponible;

        private bool EstaEnColaSegun(BE.Prenda prenda) =>
            prenda != null && prenda.Estado == BE.EstadoPrenda.EnLimpieza && VieneDeDevolucion(prenda.IdPrenda);

        public bool EstaPendienteDeInspeccion(BE.Prenda prenda) =>
            prenda != null && EstaEnColaSegun(dalPrenda.ObtenerPorId(prenda.IdPrenda));

        private bool VieneDeDevolucion(int idPrenda) =>
            dalMantenimiento.ObtenerPorPrenda(idPrenda).Any(m => m.EstaAbierto && m.VieneDeDevolucion);

        public List<BE.EstadoPrenda> ObtenerTransicionesManuales(BE.Prenda prenda)
        {
            if (prenda == null) throw new ArgumentNullException(nameof(prenda));

            bool pendienteDeInspeccion = EstaEnColaSegun(prenda);
            var candidatos = new[] { BE.EstadoPrenda.Disponible, BE.EstadoPrenda.EnLimpieza, BE.EstadoPrenda.Baja };
            return candidatos
                .Where(destino => destino != prenda.Estado
                               && !RequiereFlujoPerdida(prenda.Estado, destino)
                               && !(pendienteDeInspeccion && SaleDeLimpieza(destino))
                               && prenda.TransicionPermitida(destino))
                .ToList();
        }

        public (bool Disponible, List<BE.Prenda> NoDisponibles) VerificarDisponibilidad(List<BE.Prenda> seleccion)
        {
            var actuales = dalPrenda.ObtenerPorIds(seleccion.Select(p => p.IdPrenda).ToList())
                .ToDictionary(p => p.IdPrenda);

            var noDisponibles = new List<BE.Prenda>();
            foreach (var p in seleccion)
            {
                actuales.TryGetValue(p.IdPrenda, out var actual);
                if (actual == null || !actual.EstaDisponible())
                    noDisponibles.Add(actual ?? p);
            }
            return (noDisponibles.Count == 0, noDisponibles);
        }

        public List<BE.Prenda> ObtenerEnLimpieza()
        {
            var devueltas = new HashSet<int>(dalMantenimiento.ObtenerTodos()
                .Where(m => m.EstaAbierto && m.VieneDeDevolucion).Select(m => m.IdPrenda));
            return dalPrenda.ObtenerTodos().FindAll(p => p.Estado == BE.EstadoPrenda.EnLimpieza && devueltas.Contains(p.IdPrenda));
        }

        public List<BE.MantenimientoPrenda> ObtenerHistorialMantenimiento(int idPrenda)
            => dalMantenimiento.ObtenerPorPrenda(idPrenda);

        public List<BE.MantenimientoPrenda> ObtenerEnMantenimiento()
        {
            var todos    = dalMantenimiento.ObtenerTodos();
            var abiertos = new List<BE.MantenimientoPrenda>();
            foreach (var m in todos)
                if (m.EstaAbierto) abiertos.Add(m);
            return abiertos;
        }

        public BE.OcupacionStock ObtenerOcupacion()
        {
            var todas = dalPrenda.ObtenerTodos();
            int enUso      = 0, enLimpieza = 0, disponibles = 0;
            foreach (var p in todas)
            {
                if      (p.Estado == BE.EstadoPrenda.EnUso)      enUso++;
                else if (p.Estado == BE.EstadoPrenda.EnLimpieza) enLimpieza++;
                else if (p.Estado == BE.EstadoPrenda.Disponible) disponibles++;
            }
            return new BE.OcupacionStock
            {
                Total       = todas.Count,
                EnUso       = enUso,
                EnLimpieza  = enLimpieza,
                Disponibles = disponibles
            };
        }

        private void Validar(BE.Prenda prenda)
        {
            if (prenda == null)
                throw new ArgumentNullException(nameof(prenda));

            if (string.IsNullOrWhiteSpace(prenda.Nombre))
                throw new BE.AppException("err.bll.prenda.nombre_requerido",
                    "El nombre de la prenda es obligatorio.");

            if (string.IsNullOrWhiteSpace(prenda.Talle))
                throw new BE.AppException("err.bll.prenda.talle_requerido",
                    "El talle es obligatorio.");

            if (string.IsNullOrWhiteSpace(prenda.Categoria))
                throw new BE.AppException("err.bll.prenda.categoria_requerida",
                    "La categoría es obligatoria.");

            prenda.Categoria = prenda.Categoria.Trim();
            bool enCatalogo = ObtenerCategorias().Exists(c => string.Equals(c, prenda.Categoria, StringComparison.CurrentCultureIgnoreCase));
            if (!enCatalogo)
            {
                string actual = prenda.IdPrenda > 0 ? dalPrenda.ObtenerPorId(prenda.IdPrenda)?.Categoria : null;
                if (!string.Equals(actual?.Trim(), prenda.Categoria, StringComparison.CurrentCultureIgnoreCase))
                    throw new BE.AppException("err.bll.prenda.categoria_invalida",
                        "La categoría '{0}' no está en el catálogo de categorías.", prenda.Categoria);
            }
        }
    }
}
