using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Promocion : Interfaces.IPromocionService
    {
        private readonly DAL.Interfaces.IPromocionDAL           dalPromocion;
        private readonly DAL.Interfaces.ISugerenciaPromocionDAL dalSugerencia;
        private readonly DAL.Interfaces.IPlanSuscripcionDAL     dalPlan;
        private readonly Servicios.IRegistroBitacora        bitacora    = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();

        private readonly Func<int, int> contarClientesActivosPorPlan;

        private const string ModuloPromociones = "Promociones";

        public Promocion() : this(new DAL.Promocion(), new DAL.SugerenciaPromocion(), new DAL.PlanSuscripcion()) { }

        public Promocion(DAL.Interfaces.IPromocionDAL dalPromocion, DAL.Interfaces.ISugerenciaPromocionDAL dalSugerencia,
                          DAL.Interfaces.IPlanSuscripcionDAL dalPlan, Func<int, int> contarClientesActivosPorPlan = null)
        {
            this.dalPromocion  = dalPromocion  ?? throw new ArgumentNullException(nameof(dalPromocion));
            this.dalSugerencia = dalSugerencia ?? throw new ArgumentNullException(nameof(dalSugerencia));
            this.dalPlan       = dalPlan       ?? throw new ArgumentNullException(nameof(dalPlan));
            this.contarClientesActivosPorPlan = contarClientesActivosPorPlan
                ?? (idPlan => new DAL.Cliente().ContarClientesActivosPorPlan(idPlan));
        }

        public List<BE.Promocion> ObtenerTodas()
        {
            CerrarVencidasSinFallar();
            return dalPromocion.ObtenerTodas();
        }

        public List<BE.Promocion> ObtenerParaVentas()
        {
            CerrarVencidasSinFallar();
            return dalPromocion.ObtenerTodas()
                .Where(p => p.Estado == BE.EstadoPromocion.Vigente)
                .OrderBy(p => p.FechaFin).ToList();
        }

        public List<BE.Promocion> ObtenerPendientesRevisionContable() => dalPromocion.ObtenerPendientesRevisionContable();
        public List<BE.PromocionHistorial> ObtenerHistorial(int idPromocion) => dalPromocion.ObtenerHistorial(idPromocion);

        public List<BE.SolicitudBajaPromocion> ObtenerSolicitudesBajaPendientes() => dalPromocion.ObtenerSolicitudesBajaPendientes();

        public BE.DictamenContable ObtenerUltimoDictamen(int idPromocion) =>
            dalPromocion.ObtenerDictamenes(idPromocion).OrderBy(d => d.Fecha).ThenBy(d => d.IdDictamen).LastOrDefault();

        public BE.SolicitudBajaPromocion ObtenerUltimaSolicitudBaja(int idPromocion) =>
            dalPromocion.ObtenerSolicitudesBaja(idPromocion).OrderBy(s => s.FechaSolicitud).ThenBy(s => s.IdSolicitud).LastOrDefault();

        public BE.PromocionHistorial ObtenerBaja(int idPromocion) =>
            dalPromocion.ObtenerHistorial(idPromocion).LastOrDefault(h => h.EstadoNuevo == BE.EstadoPromocion.DadaDeBaja);

        public int CrearDesdeSugerencia(string modulo, int idSugerencia, string nombre, string descripcion,
                                         BE.TipoDescuento tipo, decimal valor, DateTime fechaInicio, DateTime fechaFin,
                                         decimal margenEstimado, string impactoEconomico)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesAdminEditar, BE.Patentes.PromocionesAdmin);

            var sugerencia = dalSugerencia.ObtenerPorId(idSugerencia)
                ?? throw new BE.AppException("err.bll.promocion.sugerencia_inexistente",
                    "La sugerencia seleccionada no existe.");

            if (!sugerencia.PuedeEvaluarse() || !sugerencia.TransicionValida(BE.EstadoSugerencia.Evaluada))
                throw new BE.AppException("err.bll.promocion.sugerencia_evaluada",
                    "La sugerencia seleccionada ya fue evaluada. Actualice la lista de sugerencias.");

            if (!sugerencia.AplicaAPlan())
                throw new BE.AppException("err.bll.promocion.sugerencia_sin_plan",
                    "La sugerencia no indica un plan: las promociones se crean siempre para un plan.");

            var promocion = Armar(nombre, descripcion, tipo, valor, fechaInicio, fechaFin,
                sugerencia.IdPlan.Value, margenEstimado, impactoEconomico);
            promocion.IdSugerenciaOrigen = idSugerencia;
            ValidarPromocion(promocion);

            if (!dalSugerencia.MarcarEvaluada(idSugerencia, DateTime.Now))
                throw new BE.AppException("err.bll.promocion.sugerencia_evaluada",
                    "La sugerencia seleccionada ya fue evaluada. Actualice la lista de sugerencias.");
            try
            {
                return Registrar(modulo, promocion, $"Alta desde la sugerencia #{idSugerencia}");
            }
            catch
            {
                try { dalSugerencia.ReabrirEvaluacion(idSugerencia); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError($"[BLL.Promocion] No se pudo reabrir la sugerencia #{idSugerencia}: {ex.Message}"); }
                throw;
            }
        }

        public int CrearManual(string modulo, string nombre, string descripcion, BE.TipoDescuento tipo, decimal valor,
                                DateTime fechaInicio, DateTime fechaFin, int idPlan,
                                decimal margenEstimado, string impactoEconomico)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesAdminEditar, BE.Patentes.PromocionesAdmin);
            var promocion = Armar(nombre, descripcion, tipo, valor, fechaInicio, fechaFin,
                idPlan, margenEstimado, impactoEconomico);
            ValidarPromocion(promocion);
            return Registrar(modulo, promocion, "Alta manual");
        }

        public void ValidarPromocion(BE.Promocion promocion)
        {
            if (promocion == null) throw new ArgumentNullException(nameof(promocion));

            if (string.IsNullOrWhiteSpace(promocion.Nombre))
                throw new BE.AppException("err.bll.promocion.nombre_requerido",
                    "El nombre de la promoción es obligatorio.");

            if (promocion.IdPlan <= 0)
                throw new BE.AppException("err.bll.promocion.plan_requerido",
                    "Elija el plan al que aplica la promoción.");

            if (dalPlan.ObtenerPorId(promocion.IdPlan) == null)
                throw new BE.AppException("err.bll.promocion.plan_inexistente",
                    "El plan seleccionado no existe.");

            if (promocion.Valor <= 0)
                throw new BE.AppException("err.bll.promocion.valor_invalido",
                    "El beneficio de la promoción debe ser mayor a cero.");

            if (promocion.TipoDescuento == BE.TipoDescuento.Porcentaje && promocion.Valor > 100)
                throw new BE.AppException("err.bll.promocion.porcentaje_invalido",
                    "Un descuento por porcentaje no puede superar el 100%.");

            if (promocion.FechaFin.Date < promocion.FechaInicio.Date)
                throw new BE.AppException("err.bll.promocion.rango_fechas_invalido",
                    "La fecha de fin no puede ser anterior a la fecha de inicio.");

            if (promocion.FechaFin.Date < DateTime.Today)
                throw new BE.AppException("err.bll.promocion.fecha_fin_pasada",
                    "La fecha de fin ({0:dd/MM/yyyy}) ya pasó. Elija una fecha de hoy en adelante.",
                    promocion.FechaFin);
        }

        private static BE.Promocion Armar(string nombre, string descripcion, BE.TipoDescuento tipo, decimal valor,
                                          DateTime fechaInicio, DateTime fechaFin, int idPlan,
                                          decimal margenEstimado, string impactoEconomico)
        {
            return new BE.Promocion
            {
                Nombre = nombre?.Trim(),
                Descripcion = descripcion?.Trim(),
                TipoDescuento = tipo,
                Valor = valor,
                FechaInicio = fechaInicio.Date,
                FechaFin = fechaFin.Date,
                Estado = BE.EstadoPromocion.EnRevisionContable,
                IdPlan = idPlan,
                MargenEstimado = margenEstimado,
                ImpactoEconomico = impactoEconomico?.Trim()
            };
        }

        private int Registrar(string modulo, BE.Promocion promocion, string observacion)
        {
            int idUsuario = BLLHelper.ResolverUsuarioActivo();
            promocion.IdUsuarioAlta = idUsuario;
            promocion.FechaAlta = DateTime.Now;
            int idNuevo = dalPromocion.Alta(promocion,
                Historial(0, null, BE.EstadoPromocion.EnRevisionContable, idUsuario, observacion));
            promocion.IdPromocion = idNuevo;

            bitacora.Registrar(modulo, $"Alta Promoción #{idNuevo}: {promocion.Nombre}, {observacion}", BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Promoción #{idNuevo} '{promocion.Nombre}' registrada, pendiente de revisión contable");
            return idNuevo;
        }

        public BE.AnalisisImpactoPromocion AnalizarMargenEImpacto(int idPromocion)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesContable, BE.Patentes.PromocionesContable);

            var promocion = dalPromocion.ObtenerPorId(idPromocion)
                ?? throw new BE.AppException("err.bll.promocion.inexistente", "La promoción ya no existe.");

            var analisis = new BE.AnalisisImpactoPromocion
            {
                Promocion = promocion,
                UsuarioPuedeDictaminar = PuedeDictaminar(promocion),
                Superpuestas = dalPromocion.ObtenerTodas().Where(promocion.SeSuperponeCon).ToList()
            };
            if (promocion.IdSugerenciaOrigen.HasValue)
            {
                var sugerencia = dalSugerencia.ObtenerPorId(promocion.IdSugerenciaOrigen.Value);
                analisis.BeneficioEstimadoSugerencia = sugerencia?.BeneficioEstimado;
                analisis.OrigenSugerencia = sugerencia?.OrigenMetrica;
                analisis.TasaRetencionSugerencia = sugerencia?.TasaRetencion;
                analisis.IngresoEnRiesgoSugerencia = sugerencia?.IngresoEnRiesgo() ?? 0m;
            }
            ProyectarCostoDelDescuento(analisis);
            return analisis;
        }

        private void ProyectarCostoDelDescuento(BE.AnalisisImpactoPromocion analisis)
        {
            var promocion = analisis.Promocion;
            var plan = dalPlan.ObtenerPorId(promocion.IdPlan);
            if (plan == null) return;

            analisis.PrecioPlan = plan.Precio;
            analisis.DescuentoPorCliente = Politicas.PoliticaDescuento.DescuentoDe(promocion, plan.Precio);
            analisis.ClientesActivosPlan = Math.Max(0, contarClientesActivosPorPlan(plan.IdPlan));
        }

        public bool PuedeDictaminar(BE.Promocion promocion)
        {
            if (promocion == null || !Seguridad.SessionManager.IsLoggedIn) return false;
            var usuario = Seguridad.SessionManager.GetInstance().Usuario;
            return usuario.EsAdministrador || promocion.PuedeDictaminarla(usuario.Id);
        }

        public int AprobarContable(string modulo, BE.Promocion promocion, string observacion)
        {
            int id = Dictaminar(promocion, observacion, aprobada: true);
            bitacora.Registrar(modulo, $"Aprobar Promoción #{promocion.IdPromocion}: {promocion.Nombre}", BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Promoción #{promocion.IdPromocion} '{promocion.Nombre}' aprobada por Contabilidad y ya está Vigente");
            return id;
        }

        public int RechazarContable(string modulo, BE.Promocion promocion, string observacion)
        {
            int id = Dictaminar(promocion, observacion, aprobada: false);
            bitacora.Registrar(modulo, $"Rechazar Promoción #{promocion.IdPromocion}: {promocion.Nombre}", BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Cancelacion,
                $"Promoción #{promocion.IdPromocion} '{promocion.Nombre}' rechazada por Contabilidad: {observacion}");
            return id;
        }

        private int Dictaminar(BE.Promocion promocion, string observacion, bool aprobada)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesContableEditar, BE.Patentes.PromocionesContable);
            var destino = aprobada ? BE.EstadoPromocion.Vigente : BE.EstadoPromocion.RechazadaContabilidad;

            if (!promocion.PuedeAprobarseORechazarseContable() || !promocion.TransicionValida(destino))
                throw new BE.AppException("err.bll.promocion.revisioncontable_estado",
                    "Solo se pueden aprobar o rechazar promociones En Revisión Contable. Esta promoción está '{0}'.",
                    promocion.Estado);
            if (aprobada && promocion.FechaFin.Date < DateTime.Today)
                throw new BE.AppException("err.bll.promocion.aprobar_vencida",
                    "La promoción terminó el {0:dd/MM/yyyy}: no se puede aprobar. Recházela para que Administración la reformule con fechas nuevas.",
                    promocion.FechaFin);
            if (!PuedeDictaminar(promocion))
                throw new BE.AppException("err.bll.promocion.creador_no_dictamina",
                    "Quien creó la promoción no puede dictaminarla: la tiene que analizar otro usuario de Contabilidad.");
            ExigirTexto(observacion, "err.bll.promocion.observacion_requerida",
                "Debe ingresar una observación para esta decisión.");

            int idUsuario = BLLHelper.ResolverUsuarioActivo();
            var dictamen = new BE.DictamenContable
            {
                IdPromocion = promocion.IdPromocion,
                IdUsuario = idUsuario,
                Aprobada = aprobada,
                Observacion = observacion.Trim(),
                Fecha = DateTime.Now
            };
            int idDictamen = dalPromocion.Dictaminar(dictamen,
                Historial(promocion.IdPromocion, BE.EstadoPromocion.EnRevisionContable, destino, idUsuario, dictamen.Observacion));
            if (idDictamen <= 0) throw EstadoConcurrente();
            promocion.Estado = destino;
            return idDictamen;
        }

        public void Reformular(string modulo, BE.Promocion promocion)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesAdminEditar, BE.Patentes.PromocionesAdmin);

            if (!promocion.PuedeReformularse() || !promocion.TransicionValida(BE.EstadoPromocion.EnRevisionContable))
                throw new BE.AppException("err.bll.promocion.reformular_estado",
                    "Solo se puede reformular una promoción Rechazada por Contabilidad. Esta promoción está '{0}'.",
                    promocion.Estado);

            promocion.Nombre = promocion.Nombre?.Trim();
            promocion.FechaInicio = promocion.FechaInicio.Date;
            promocion.FechaFin = promocion.FechaFin.Date;
            ValidarPromocion(promocion);

            int idUsuario = BLLHelper.ResolverUsuarioActivo();
            if (!dalPromocion.Reformular(promocion, Historial(promocion.IdPromocion, BE.EstadoPromocion.RechazadaContabilidad,
                    BE.EstadoPromocion.EnRevisionContable, idUsuario, "Reformulada tras el rechazo contable")))
                throw EstadoConcurrente();
            promocion.Estado = BE.EstadoPromocion.EnRevisionContable;

            bitacora.Registrar(modulo, $"Reformular Promoción #{promocion.IdPromocion}: {promocion.Nombre}", BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Promoción #{promocion.IdPromocion} '{promocion.Nombre}' reformulada por Administración: vuelve a revisión contable");
        }

        public void DarDeBaja(string modulo, BE.Promocion promocion, string motivo)
        {
            ExigirTexto(motivo, "err.bll.promocion.motivobaja_admin_requerido",
                "Debe indicar el motivo por el que se da de baja la promoción.");
            ExigirLargoMaximo(motivo, LargoMaximoMotivo, "err.bll.promocion.motivobaja_admin_largo",
                "El motivo de la baja no puede superar los {0} caracteres.");
            DarDeBaja(modulo, promocion, motivo.Trim(), motivo.Trim());
        }

        private void DarDeBaja(string modulo, BE.Promocion promocion, string motivo, string respuestaSolicitudes)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesAdminEditar, BE.Patentes.PromocionesAdmin);
            if (promocion == null) throw new ArgumentNullException(nameof(promocion));

            if (!promocion.PuedeDarseDeBaja() || !promocion.TransicionValida(BE.EstadoPromocion.DadaDeBaja))
                throw new BE.AppException("err.bll.promocion.darbaja_estado",
                    "Solo se pueden dar de baja promociones Vigentes o Rechazadas por Contabilidad. Esta promoción está '{0}'.",
                    promocion.Estado);

            var anterior = promocion.Estado;
            int idUsuario = BLLHelper.ResolverUsuarioActivo();
            if (!dalPromocion.DarDeBaja(promocion.IdPromocion, anterior,
                    Historial(promocion.IdPromocion, anterior, BE.EstadoPromocion.DadaDeBaja, idUsuario, motivo),
                    respuestaSolicitudes))
                throw EstadoConcurrente();
            promocion.Estado = BE.EstadoPromocion.DadaDeBaja;
            promocion.MotivoBaja = null;

            bitacora.Registrar(modulo, $"Dar de baja Promoción #{promocion.IdPromocion}: {promocion.Nombre}; Motivo: {motivo}",
                BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Cancelacion,
                $"Promoción #{promocion.IdPromocion} '{promocion.Nombre}' dada de baja por Administración: {motivo}");
        }

        public int SolicitarBaja(string modulo, BE.Promocion promocion, string motivo)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesVigentesEditar, BE.Patentes.PromocionesVigentes);

            if (promocion.Estado != BE.EstadoPromocion.Vigente)
                throw new BE.AppException("err.bll.promocion.sugerirbaja_estado",
                    "Solo se puede sugerir la baja de promociones Vigentes. Esta promoción está '{0}'.", promocion.Estado);
            if (promocion.TieneSolicitudBajaPendiente())
                throw new BE.AppException("err.bll.promocion.solicitud_ya_pendiente",
                    "La promoción ya tiene una solicitud de baja pendiente: Administración todavía no la atendió.");
            ExigirTexto(motivo, "err.bll.promocion.motivobaja_requerido", "Debe indicar el motivo de la baja sugerida.");
            ExigirLargoMaximo(motivo, LargoMaximoMotivo, "err.bll.promocion.motivobaja_largo",
                "El motivo de la baja sugerida no puede superar los {0} caracteres.");

            var solicitud = new BE.SolicitudBajaPromocion
            {
                IdPromocion = promocion.IdPromocion,
                IdUsuarioSolicita = BLLHelper.ResolverUsuarioActivo(),
                Motivo = motivo.Trim(),
                FechaSolicitud = DateTime.Now,
                Estado = BE.EstadoSolicitudBaja.Pendiente
            };
            int idSolicitud = dalPromocion.SolicitarBaja(solicitud);
            if (idSolicitud <= 0)
                throw new BE.AppException("err.bll.promocion.solicitud_concurrente",
                    "La promoción cambió desde otra sesión (ya no está Vigente o ya tiene una solicitud de baja pendiente). Actualice la lista.");
            promocion.MotivoBaja = solicitud.Motivo;

            bitacora.Registrar(modulo, $"Solicitar baja Promoción #{promocion.IdPromocion}: {promocion.Nombre}", BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Vendedor solicita dar de baja la Promoción #{promocion.IdPromocion} '{promocion.Nombre}': {solicitud.Motivo}");
            return idSolicitud;
        }

        public void AtenderSolicitud(string modulo, BE.SolicitudBajaPromocion solicitud, string respuesta, bool darDeBaja)
        {
            PermisosAccion.Exigir(BE.Patentes.PromocionesAdminEditar, BE.Patentes.PromocionesAdmin);
            if (solicitud == null) throw new ArgumentNullException(nameof(solicitud));

            if (!solicitud.EstaPendiente())
                throw new BE.AppException("err.bll.promocion.solicitud_atendida",
                    "La solicitud de baja ya fue atendida. Actualice la lista de solicitudes.");
            ExigirTexto(respuesta, "err.bll.promocion.respuesta_requerida",
                "Debe escribir la respuesta a la solicitud de baja.");
            string texto = respuesta.Trim();
            ExigirLargoMaximo(texto, LargoMaximoRespuesta(solicitud.IdSolicitud, darDeBaja), "err.bll.promocion.respuesta_larga",
                "La respuesta a la solicitud de baja no puede superar los {0} caracteres.");

            if (darDeBaja)
            {
                var promocion = dalPromocion.ObtenerPorId(solicitud.IdPromocion)
                    ?? throw new BE.AppException("err.bll.promocion.inexistente", "La promoción ya no existe.");
                DarDeBaja(modulo, promocion, PrefijoBajaPorSolicitud(solicitud.IdSolicitud) + texto, texto);
                solicitud.Estado = BE.EstadoSolicitudBaja.Atendida;
                solicitud.DioDeBaja = true;
                solicitud.Respuesta = texto;
                return;
            }

            var atendida = new BE.SolicitudBajaPromocion
            {
                IdSolicitud = solicitud.IdSolicitud,
                IdPromocion = solicitud.IdPromocion,
                Estado = BE.EstadoSolicitudBaja.Atendida,
                DioDeBaja = false,
                Respuesta = texto,
                IdUsuarioResuelve = BLLHelper.ResolverUsuarioActivo(),
                FechaResolucion = DateTime.Now
            };
            if (!dalPromocion.AtenderSolicitud(atendida))
                throw new BE.AppException("err.bll.promocion.solicitud_atendida",
                    "La solicitud de baja ya fue atendida. Actualice la lista de solicitudes.");
            solicitud.Estado = atendida.Estado;
            solicitud.DioDeBaja = false;
            solicitud.Respuesta = texto;
            solicitud.IdUsuarioResuelve = atendida.IdUsuarioResuelve;
            solicitud.FechaResolucion = atendida.FechaResolucion;

            bitacora.Registrar(modulo, $"Atender solicitud de baja #{solicitud.IdSolicitud} (Promoción #{solicitud.IdPromocion}): sigue vigente, {texto}",
                BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Administración atendió la solicitud de baja #{solicitud.IdSolicitud}: la Promoción #{solicitud.IdPromocion} sigue Vigente. {texto}");
        }

        public int CerrarVencidas()
        {
            int? idUsuario = null;
            DateTime hoy = DateTime.Today;
            int cerradas = 0;
            foreach (var p in dalPromocion.ObtenerTodas().Where(x => x.DebeVencer(hoy)))
            {
                if (!dalPromocion.CambiarEstado(p.IdPromocion, BE.EstadoPromocion.Vigente,
                        Historial(p.IdPromocion, BE.EstadoPromocion.Vigente, BE.EstadoPromocion.Vencida, idUsuario,
                                  $"Llegó la fecha de fin ({p.FechaFin:dd/MM/yyyy})")))
                    continue;
                cerradas++;
                bitacoraNeg.Registrar(BE.TipoEventoNegocio.Cancelacion,
                    $"Promoción #{p.IdPromocion} '{p.Nombre}' vencida: terminó el {p.FechaFin:dd/MM/yyyy}");
            }
            if (cerradas > 0)
                bitacora.Registrar(ModuloPromociones, $"{cerradas} promoción(es) pasaron a Vencida por fecha de fin", BE.Criticidad.Baja);
            return cerradas;
        }

        private void CerrarVencidasSinFallar()
        {
            try { CerrarVencidas(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError($"[BLL.Promocion] CerrarVencidas: {ex.Message}"); }
        }

        private static BE.PromocionHistorial Historial(int idPromocion, BE.EstadoPromocion? anterior, BE.EstadoPromocion nuevo,
                                                       int? idUsuario, string observacion) =>
            new BE.PromocionHistorial
            {
                IdPromocion = idPromocion,
                EstadoAnterior = anterior,
                EstadoNuevo = nuevo,
                IdUsuario = idUsuario,
                Fecha = DateTime.Now,
                Observacion = observacion
            };

        private static BE.AppException EstadoConcurrente()
            => new BE.AppException("err.bll.promocion.estado_concurrente",
                "La promoción cambió de estado desde otra sesión. Actualice la lista e intente de nuevo.");

        private static void ExigirTexto(string texto, string clave, string mensaje)
        {
            if (string.IsNullOrWhiteSpace(texto)) throw new BE.AppException(clave, mensaje);
        }

        public const int LargoMaximoMotivo = 500;

        public static int LargoMaximoRespuesta(int idSolicitud, bool darDeBaja) =>
            darDeBaja ? LargoMaximoMotivo - PrefijoBajaPorSolicitud(idSolicitud).Length : LargoMaximoMotivo;

        private static string PrefijoBajaPorSolicitud(int idSolicitud) => $"Solicitud de baja #{idSolicitud} atendida: ";

        private static void ExigirLargoMaximo(string texto, int largoMaximo, string clave, string mensaje)
        {
            if (texto != null && texto.Trim().Length > largoMaximo)
                throw new BE.AppException(clave, mensaje, largoMaximo);
        }
    }
}
