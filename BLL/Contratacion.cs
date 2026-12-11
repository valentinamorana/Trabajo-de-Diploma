using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Contratacion : Interfaces.IContratacionService
    {
        private const string ModuloContratacion = "Contratación";

        private readonly DAL.Interfaces.IContratacionDAL    dalContratacion;
        private readonly DAL.Interfaces.IClienteDAL         dalCliente;
        private readonly DAL.Interfaces.IEmpleadoDAL        dalEmpleado;
        private readonly DAL.Interfaces.IPlanSuscripcionDAL dalPlan;
        private DAL.Interfaces.IPromocionDAL dalPromocion;
        internal DAL.Interfaces.ICargoPrendaDAL DalCargos { get; set; }
        private readonly Servicios.IRegistroBitacora        bitacora    = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();

        private Interfaces.IClienteService _clienteBLLLazy;
        private Interfaces.IClienteService clienteBLL => _clienteBLLLazy ?? (_clienteBLLLazy = new Cliente());

        public Contratacion() : this(new DAL.Contratacion(), new DAL.Cliente(), new DAL.Empleado(), new DAL.PlanSuscripcion())
        {
            dalPromocion = new DAL.Promocion();
            DalCargos    = new DAL.CargoPrenda();
        }

        public Contratacion(DAL.Interfaces.IContratacionDAL dalContratacion, DAL.Interfaces.IClienteDAL dalCliente,
                             DAL.Interfaces.IEmpleadoDAL dalEmpleado, DAL.Interfaces.IPlanSuscripcionDAL dalPlan)
        {
            this.dalContratacion = dalContratacion ?? throw new ArgumentNullException(nameof(dalContratacion));
            this.dalCliente      = dalCliente      ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalEmpleado     = dalEmpleado     ?? throw new ArgumentNullException(nameof(dalEmpleado));
            this.dalPlan         = dalPlan         ?? throw new ArgumentNullException(nameof(dalPlan));
        }

        public Contratacion(DAL.Interfaces.IContratacionDAL dalContratacion, DAL.Interfaces.IClienteDAL dalCliente,
                             DAL.Interfaces.IEmpleadoDAL dalEmpleado, DAL.Interfaces.IPlanSuscripcionDAL dalPlan,
                             Interfaces.IClienteService clienteBLL)
            : this(dalContratacion, dalCliente, dalEmpleado, dalPlan)
        {
            _clienteBLLLazy = clienteBLL ?? throw new ArgumentNullException(nameof(clienteBLL));
        }

        public Contratacion(DAL.Interfaces.IContratacionDAL dalContratacion, DAL.Interfaces.IClienteDAL dalCliente,
                             DAL.Interfaces.IEmpleadoDAL dalEmpleado, DAL.Interfaces.IPlanSuscripcionDAL dalPlan,
                             Interfaces.IClienteService clienteBLL, DAL.Interfaces.IPromocionDAL dalPromocion)
            : this(dalContratacion, dalCliente, dalEmpleado, dalPlan, clienteBLL)
        {
            this.dalPromocion = dalPromocion;
        }

        public List<BE.Cliente> IdentificarCliente(string identificacion)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            return clienteBLL.BuscarPorIdentificacion(identificacion);
        }

        public List<BE.PlanSuscripcion> PresentarPlanes()
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            return dalPlan.ObtenerActivos();
        }

        public const int LargoMaximoMotivo = 200;

        private static void ValidarLargoMotivo(string motivo)
        {
            if (motivo != null && motivo.Trim().Length > LargoMaximoMotivo)
                throw new BE.AppException("err.bll.contratacion.motivo_largo",
                    "El motivo no puede superar los {0} caracteres.", LargoMaximoMotivo);
        }

        public int AsentarDesistimiento(string modulo, int idCliente, int? idPlan,
                                        BE.Builders.ModalidadCobro? modalidad, string motivo)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            if (string.IsNullOrWhiteSpace(motivo))
                throw new BE.AppException("err.bll.contratacion.desistir_sin_motivo",
                    "Es obligatorio indicar el motivo del desistimiento que comunicó el cliente.");
            ValidarLargoMotivo(motivo);

            var cliente = dalCliente.ObtenerPorId(idCliente)
                ?? throw new BE.AppException("err.bll.contratacion.cliente_inexistente", "El cliente seleccionado no existe.");
            BE.PlanSuscripcion plan = idPlan.HasValue ? dalPlan.ObtenerPorId(idPlan.Value) : null;

            var desistimiento = new BE.DesistimientoContratacion
            {
                IdCliente  = idCliente,
                IdPlan     = plan?.IdPlan,
                Modalidad  = plan != null ? modalidad : null,
                Motivo     = motivo.Trim(),
                Fecha      = DateTime.Now,
                IdVendedor = BLLHelper.ResolverEmpleadoActivo(dalEmpleado)
            };
            int id = dalContratacion.AltaDesistimiento(desistimiento);

            bitacora.Registrar(modulo,
                $"Desistimiento de contratación #{id}; Cliente: {cliente.NombreCompleto}; " +
                $"Plan: {plan?.Nombre ?? "-"}; Motivo: {desistimiento.Motivo}",
                BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Desistimiento,
                $"El cliente {cliente.NombreCompleto} no contrató; Plan considerado: {plan?.Nombre ?? "ninguno"}; {desistimiento.Motivo}",
                idCliente: idCliente);
            return id;
        }

        public BE.PlanSuscripcion ValidarContratacion(int idCliente, int idPlan)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            {
                var cliente = dalCliente.ObtenerPorId(idCliente);
                if (cliente == null)
                    throw new BE.AppException("err.bll.contratacion.cliente_inexistente",
                        "El cliente seleccionado no existe.");

                var plan = dalPlan.ObtenerPorId(idPlan);
                if (plan == null || !plan.Estado)
                    throw new BE.AppException("err.bll.contratacion.plan_inexistente",
                        "El plan seleccionado no existe o no está activo.");

                ValidarCupo(cliente, plan);

                if (dalContratacion.ObtenerPendientesDePago().Exists(c => c.IdCliente == idCliente))
                    throw new BE.AppException("err.bll.contratacion.pendiente_existente",
                        "Este cliente ya tiene una contratación pendiente de pago. " +
                        "Hay que resolverla (cobrarla o cancelarla) antes de registrar una nueva.");
                return plan;
            }
        }

        public int RegistrarContratacion(string modulo, int idCliente, int idPlan, BE.Builders.ModalidadCobro modalidad)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            BE.PlanSuscripcion plan;
            try { plan = ValidarContratacion(idCliente, idPlan); }
            catch (BE.AppException ex)
            {
                try
                {
                    bitacora.Registrar(modulo,
                        $"Contratación no válida: Cliente #{idCliente}, Plan #{idPlan}; {ex.Clave}: {ex.Message}",
                        BE.Criticidad.Baja);
                }
                catch (Exception e) { System.Diagnostics.Trace.TraceError($"[BLL.Contratacion] Aviso: {e.Message}"); }
                throw;
            }
            var cliente = dalCliente.ObtenerPorId(idCliente);

            var contratacion = new BE.Contratacion
            {
                IdCliente  = idCliente,
                IdPlan     = idPlan,
                IdVendedor = BLLHelper.ResolverEmpleadoActivo(dalEmpleado),
                Modalidad  = modalidad,
                Estado     = BE.EstadoContratacion.PendientePago,
                FechaAlta  = DateTime.Now,
                PrecioMensual = plan.Precio
            };
            int idNuevo = dalContratacion.Alta(contratacion);

            bitacora.Registrar(modulo,
                $"Nueva contratación #{idNuevo}; Cliente: {cliente?.NombreCompleto}; Plan: {plan.Nombre}; Modalidad: {modalidad}",
                BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Venta,
                $"Contratación #{idNuevo} pendiente de pago: {cliente?.NombreCompleto}, Plan {plan.Nombre}",
                idCliente: idCliente);
            return idNuevo;
        }

        public List<BE.Contratacion> ObtenerPendientesDePago()
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);
            var pendientes = dalContratacion.ObtenerPendientesDePago();
            int? idEmpleado = EmpleadoEnSesion();
            foreach (var c in pendientes)
                c.UsuarioPuedeCobrar = PuedeCobrar(c, idEmpleado);
            return pendientes;
        }

        private static bool PuedeCobrar(BE.Contratacion contratacion, int? idEmpleado)
        {
            if (contratacion == null || !Seguridad.SessionManager.IsLoggedIn) return false;
            if (Sesion.Usuario?.EsAdministrador ?? false) return true;
            return idEmpleado.HasValue && contratacion.PuedeResolverla(idEmpleado.Value);
        }

        private int? EmpleadoEnSesion()
        {
            if (!Seguridad.SessionManager.IsLoggedIn) return null;
            return dalEmpleado.ObtenerPorUsuario(Seguridad.SessionManager.GetInstance().Usuario.Id)?.IdEmpleado;
        }

        private static void ExigirQueNoLaRegistro(BE.Contratacion actual, int idCaja, string clave, string mensaje)
        {
            if (!actual.PuedeResolverla(idCaja) && !(Sesion.Usuario?.EsAdministrador ?? false))
                throw new BE.AppException(clave, mensaje);
        }

        public int ContarPendientesDePago() => dalContratacion.ObtenerPendientesDePago().Count;

        public List<BE.Contratacion> ObtenerResueltas()
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);
            return dalContratacion.ObtenerResueltas();
        }

        public BE.Contratacion ObtenerPorId(int idContratacion) => dalContratacion.ObtenerPorId(idContratacion);

        public List<BE.MedioPago> ObtenerMediosPago() => dalContratacion.ObtenerMediosPago().Where(m => m.Activo).ToList();

        public List<BE.PlanCuotas> ObtenerPlanesCuotas(BE.Builders.ModalidadCobro modalidad)
            => Politicas.PoliticaCuotas.Disponibles(dalContratacion.ObtenerPlanesCuotas(), modalidad);

        public List<BE.IntentoPago> ObtenerIntentos(int idContratacion)
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);
            return dalContratacion.ObtenerIntentos(idContratacion);
        }

        public BE.DesistimientoContratacion ObtenerDesistimiento(int idDesistimiento) => dalContratacion.ObtenerDesistimiento(idDesistimiento);

        public BE.LiquidacionContratacion CalcularImporte(BE.Contratacion contratacion, int? idMedioPago = null, int? idPlanCuotas = null)
        {
            var plan = dalPlan.ObtenerPorId(contratacion.IdPlan);
            var cliente = dalCliente.ObtenerPorId(contratacion.IdCliente);
            var r = ResolverDescuento(contratacion, plan, cliente, ObtenerPromocionesVigentes());
            var liq = new BE.LiquidacionContratacion
            {
                Bruto = r.Bruto, Descuento = r.Descuento, CreditoCambioPlan = r.CreditoCambioPlan,
                NombrePromocion = r.Promocion?.Nombre, UsaCreditoReferido = r.UsaCreditoReferido,
                CambioProgramadoDesde = r.CambioProgramadoDesde
            };
            SumarCargos(liq, CargosPendientes(contratacion.IdCliente));
            if (idMedioPago.HasValue)
            {
                var medio = ValidarMedioPago(idMedioPago, requerido: true);
                liq.AplicarFinanciacion(Politicas.PoliticaCuotas.Financiar(liq.Total, ResolverCuotas(medio, idPlanCuotas, contratacion.Modalidad)));
            }
            return liq;
        }

        public BE.LiquidacionContratacion EstimarImporte(int idCliente, int idPlan, BE.Builders.ModalidadCobro modalidad)
        {
            var plan = dalPlan.ObtenerPorId(idPlan);
            if (plan == null) return null;
            return CalcularImporte(new BE.Contratacion
            {
                IdCliente = idCliente, IdPlan = idPlan, Modalidad = modalidad, MontoPlan = plan.Precio
            });
        }

        public Dictionary<int, BE.LiquidacionContratacion> CalcularImportes(List<BE.Contratacion> contrataciones)
        {
            var resultado = new Dictionary<int, BE.LiquidacionContratacion>();
            if (contrataciones == null || contrataciones.Count == 0) return resultado;

            var promos = ObtenerPromocionesVigentes();
            foreach (var c in contrataciones)
            {
                var r = ResolverDescuento(c, dalPlan.ObtenerPorId(c.IdPlan), dalCliente.ObtenerPorId(c.IdCliente), promos);
                var liq = new BE.LiquidacionContratacion
                {
                    Bruto = r.Bruto, Descuento = r.Descuento, CreditoCambioPlan = r.CreditoCambioPlan,
                    NombrePromocion = r.Promocion?.Nombre, UsaCreditoReferido = r.UsaCreditoReferido,
                    CambioProgramadoDesde = r.CambioProgramadoDesde
                };
                SumarCargos(liq, CargosPendientes(c.IdCliente));
                resultado[c.IdContratacion] = liq;
            }
            return resultado;
        }

        public BE.LiquidacionContratacion ConfirmarCobro(string modulo, BE.Contratacion contratacion, int idMedioPago,
                                                         decimal? importeConfirmado = null, int? idPlanCuotas = null)
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);

            var actual = dalContratacion.ObtenerPorId(contratacion.IdContratacion);
            if (actual == null)
                throw new BE.AppException("err.bll.contratacion.inexistente", "La contratación ya no existe.");
            if (!actual.PuedeCobrarse() || !actual.TransicionValida(BE.EstadoContratacion.Pagada))
                throw new BE.AppException("err.bll.contratacion.cobrar_estado",
                    "Solo se pueden cobrar contrataciones Pendientes de pago. Esta contratación está '{0}'.",
                    actual.Estado);

            var medio = ValidarMedioPago(idMedioPago, requerido: true);
            var planCuotas = ResolverCuotas(medio, idPlanCuotas, actual.Modalidad);

            var plan = dalPlan.ObtenerPorId(actual.IdPlan);
            if (plan == null || !plan.Estado)
                throw new BE.AppException("err.bll.contratacion.plan_baja",
                    "El plan '{0}' fue dado de baja: no se puede formalizar la suscripción. " +
                    "La contratación queda pendiente de pago.",
                    actual.NombrePlan ?? plan?.Nombre ?? actual.IdPlan.ToString());

            var cliente = dalCliente.ObtenerPorId(actual.IdCliente)
                ?? throw new BE.AppException("err.bll.contratacion.cliente_inexistente", "El cliente seleccionado no existe.");
            ValidarCupo(cliente, plan);

            int idCaja = BLLHelper.ResolverEmpleadoActivo(dalEmpleado);
            ExigirQueNoLaRegistro(actual, idCaja, "err.bll.contratacion.cobra_el_vendedor",
                "Quien registró la contratación no puede cobrarla: el cobro lo confirma otra persona de Caja.");
            var descuento = ResolverDescuento(actual, plan, cliente, ObtenerPromocionesVigentes());
            var cargos = CargosPendientes(cliente.IdCliente);
            decimal totalCargos = cargos.Sum(x => x.Monto);
            decimal totalACobrar = descuento.Total + totalCargos;
            if (importeConfirmado.HasValue && totalACobrar != importeConfirmado.Value)
                throw new BE.AppException("err.bll.contratacion.importe_cambiado",
                    "El importe a cobrar cambió desde la liquidación ({0:C2} → {1:C2}). Vuelva a calcular el importe y confirme de nuevo.",
                    importeConfirmado.Value, totalACobrar);

            var financiacion = Politicas.PoliticaCuotas.Financiar(totalACobrar, planCuotas);
            var idsCargo = cargos.Select(x => x.IdCargo).ToList();

            string numeroComprobante = EmitirComprobante(actual.IdContratacion);

            if (!dalContratacion.ConfirmarCobro(actual.IdContratacion, idCaja, medio.IdMedioPago, numeroComprobante,
                    totalACobrar, descuento.Descuento, descuento.Promocion?.IdPromocion,
                    planCuotas?.IdPlanCuotas, planCuotas != null ? financiacion.Recargo : (decimal?)null,
                    descuento.CreditoCambioPlan > 0 ? descuento.CreditoCambioPlan : (decimal?)null, idsCargo))
                throw new BE.AppException("err.bll.contratacion.cobrar_concurrente",
                    "Otra sesión de Caja ya resolvió esta contratación. Actualice la cola de Caja.");

            BE.Cliente referente = null;
            if (cliente.IdClienteReferente.HasValue && !cliente.BeneficioReferidoOtorgado)
                referente = dalCliente.ObtenerPorId(cliente.IdClienteReferente.Value);

            BE.Builders.Suscripcion suscripcion;
            try
            {
                if (descuento.UsaCreditoReferido)
                    cliente.DescuentoProximoCobro = Math.Max(0, cliente.DescuentoProximoCobro - descuento.Descuento);
                suscripcion = clienteBLL.ActivarSuscripcionDesdeContratacion(modulo, cliente, actual.IdPlan, actual.Modalidad,
                    descuento.UsaCreditoReferido ? descuento.Descuento : 0m, iniciarHoy: descuento.EsUpgrade);
            }
            catch
            {
                Compensar(modulo, actual, idsCargo);
                throw;
            }

            DateTime? hasta = suscripcion?.FechaVencimiento;
            DateTime? desde = suscripcion?.InicioPeriodo;
            if (hasta.HasValue)
            {
                try { dalContratacion.RegistrarVigencia(actual.IdContratacion, desde.Value, hasta.Value, referente?.IdCliente); }
                catch (Exception ex)
                {
                    try
                    {
                        bitacora.Registrar(modulo,
                            $"Contratación #{actual.IdContratacion} cobrada y activada, pero no se pudo guardar la vigencia " +
                            $"({desde:d} - {hasta:d}): {ex.Message}", BE.Criticidad.Alta);
                    }
                    catch { }
                }
            }

            bitacora.Registrar(modulo,
                $"Cobro Contratación #{actual.IdContratacion}; Cliente: {actual.NombreCliente}; " +
                $"Medio: {medio.Nombre}" +
                (planCuotas != null ? $" en {financiacion.CantidadCuotas} cuota(s) de ${financiacion.ValorCuota} (recargo ${financiacion.Recargo})" : "") +
                $"; Comprobante: {numeroComprobante}",
                BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.CobroSuscripcion,
                $"Contratación #{actual.IdContratacion} cobrada y suscripción activada; " +
                $"{actual.NombreCliente}; Plan {actual.NombrePlan}; Comprobante {numeroComprobante}; " +
                $"Importe ${totalACobrar}" +
                (cargos.Count > 0 ? $" (incluye {cargos.Count} cargo(s) por daño o pérdida: ${totalCargos})" : "") +
                (planCuotas != null && financiacion.CantidadCuotas > 1
                    ? $" en {financiacion.CantidadCuotas} cuotas con tarjeta de crédito (recargo ${financiacion.Recargo})" : "") +
                (descuento.Descuento > 0
                    ? $" (descuento ${descuento.Descuento}: {(descuento.Promocion != null ? $"promoción '{descuento.Promocion.Nombre}'" : "crédito por referido")})"
                    : "") +
                (descuento.CreditoCambioPlan > 0
                    ? $" (cambio a un plan superior: crédito ${descuento.CreditoCambioPlan} por los días no usados del plan anterior)"
                    : ""),
                idCliente: actual.IdCliente);

            var resultado = new BE.LiquidacionContratacion
            {
                Bruto = descuento.Bruto,
                Descuento = descuento.Descuento,
                CreditoCambioPlan = descuento.CreditoCambioPlan,
                CambioProgramadoDesde = descuento.CambioProgramadoDesde,
                Cargos = totalCargos,
                CantidadCargos = cargos.Count,
                NombrePromocion = descuento.Promocion?.Nombre,
                UsaCreditoReferido = descuento.UsaCreditoReferido,
                NumeroComprobante = numeroComprobante,
                VigenciaDesde = desde,
                VigenciaHasta = hasta,
                ReferenteAcreditado = referente?.NombreCompleto
            };
            resultado.AplicarFinanciacion(financiacion);
            return resultado;
        }

        public BE.ResultadoIntentoPago RegistrarIntentoFallido(string modulo, BE.Contratacion contratacion,
                                                               int? idMedioPago, string motivo)
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);

            var actual = dalContratacion.ObtenerPorId(contratacion.IdContratacion);
            if (actual == null)
                throw new BE.AppException("err.bll.contratacion.inexistente", "La contratación ya no existe.");
            if (!actual.PuedeCobrarse() || !actual.TransicionValida(BE.EstadoContratacion.Cancelada))
                throw new BE.AppException("err.bll.contratacion.cobrar_estado",
                    "Solo se pueden registrar intentos sobre contrataciones Pendientes de pago. Esta contratación está '{0}'.",
                    actual.Estado);
            int idCaja = BLLHelper.ResolverEmpleadoActivo(dalEmpleado);
            ExigirQueNoLaRegistro(actual, idCaja, "err.bll.contratacion.resuelve_el_vendedor",
                "Quien registró la contratación no puede resolverla en Caja: lo hace otra persona de Caja.");
            if (string.IsNullOrWhiteSpace(motivo))
                throw new BE.AppException("err.bll.contratacion.intento_sin_motivo",
                    "Indique el motivo por el que no se concretó el pago.");
            ValidarLargoMotivo(motivo);
            ValidarMedioPago(idMedioPago, requerido: false);

            var resultado = dalContratacion.RegistrarIntentoFallido(actual.IdContratacion, idMedioPago, motivo.Trim(),
                idCaja, BE.Contratacion.MaxIntentosPago);
            if (resultado == null)
                throw new BE.AppException("err.bll.contratacion.cobrar_concurrente",
                    "Otra sesión de Caja ya resolvió esta contratación. Actualice la cola de Caja.");

            bitacora.Registrar(modulo,
                $"Intento de pago fallido en Contratación #{actual.IdContratacion}; Cliente: {actual.NombreCliente}; " +
                $"Intento {resultado.NroIntento} de {resultado.Maximo}; Motivo: {motivo.Trim()}",
                BE.Criticidad.Baja);

            if (resultado.Cancelada)
            {
                bitacora.Registrar(modulo,
                    $"Cancelar Contratación #{actual.IdContratacion}; Cliente: {actual.NombreCliente}; " +
                    "Máximo de intentos de pago agotado",
                    BE.Criticidad.Media);
                bitacoraNeg.Registrar(BE.TipoEventoNegocio.Cancelacion,
                    $"Contratación #{actual.IdContratacion} cancelada: {actual.NombreCliente}; " +
                    $"máximo de {resultado.Maximo} intentos de pago agotado sin concretarse",
                    idCliente: actual.IdCliente);
            }
            return resultado;
        }

        public void Anular(string modulo, BE.Contratacion contratacion, string motivo)
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);

            var actual = dalContratacion.ObtenerPorId(contratacion.IdContratacion);
            if (actual == null)
                throw new BE.AppException("err.bll.contratacion.inexistente", "La contratación ya no existe.");
            if (!actual.PuedeCobrarse() || !actual.TransicionValida(BE.EstadoContratacion.Cancelada))
                throw new BE.AppException("err.bll.contratacion.anular_estado",
                    "Solo se pueden anular contrataciones Pendientes de pago. Esta contratación está '{0}'.",
                    actual.Estado);
            int idCaja = BLLHelper.ResolverEmpleadoActivo(dalEmpleado);
            ExigirQueNoLaRegistro(actual, idCaja, "err.bll.contratacion.resuelve_el_vendedor",
                "Quien registró la contratación no puede resolverla en Caja: lo hace otra persona de Caja.");
            if (string.IsNullOrWhiteSpace(motivo))
                throw new BE.AppException("err.bll.contratacion.anular_sin_motivo",
                    "Indique el motivo por el que se anula la contratación.");
            ValidarLargoMotivo(motivo);

            if (!dalContratacion.Anular(actual.IdContratacion, motivo.Trim(), idCaja))
                throw new BE.AppException("err.bll.contratacion.cobrar_concurrente",
                    "Otra sesión de Caja ya resolvió esta contratación. Actualice la cola de Caja.");

            bitacora.Registrar(modulo,
                $"Anular Contratación #{actual.IdContratacion}; Cliente: {actual.NombreCliente}; Motivo: {motivo.Trim()}",
                BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.Cancelacion,
                $"Contratación #{actual.IdContratacion} anulada por Caja: {actual.NombreCliente}, {motivo.Trim()}",
                idCliente: actual.IdCliente);
        }

        private static string EmitirComprobante(int idContratacion)
            => $"CMP-{idContratacion:D6}-{DateTime.Now:yyyyMMdd}";

        private BE.MedioPago ValidarMedioPago(int? idMedioPago, bool requerido)
        {
            if (!idMedioPago.HasValue)
            {
                if (requerido)
                    throw new BE.AppException("err.bll.contratacion.medio_pago_requerido",
                        "Debe indicar el medio de pago (efectivo, tarjeta de débito, tarjeta de crédito o transferencia).");
                return null;
            }
            return ObtenerMediosPago().FirstOrDefault(m => m.IdMedioPago == idMedioPago.Value)
                ?? throw new BE.AppException("err.bll.contratacion.medio_invalido",
                    "El medio de pago indicado no existe.");
        }

        private BE.PlanCuotas ResolverCuotas(BE.MedioPago medio, int? idPlanCuotas, BE.Builders.ModalidadCobro modalidad)
        {
            var planes = dalContratacion.ObtenerPlanesCuotas() ?? new List<BE.PlanCuotas>();
            var plan = idPlanCuotas.HasValue
                ? planes.FirstOrDefault(p => p.IdPlanCuotas == idPlanCuotas.Value)
                : null;

            if (!medio.PermiteCuotas)
            {
                if (idPlanCuotas.HasValue && (plan == null || plan.CantidadCuotas > 1))
                    throw new BE.AppException("err.bll.contratacion.cuotas_medio",
                        "El medio de pago '{0}' no permite pagar en cuotas: las cuotas son solo con tarjeta de crédito.",
                        medio.Nombre);
                return null;
            }

            if (!idPlanCuotas.HasValue)
                plan = planes.Where(p => p.Activo && p.CantidadCuotas == 1).FirstOrDefault();
            if (plan == null || !plan.Activo)
                throw new BE.AppException("err.bll.contratacion.cuotas_invalidas",
                    "El plan de cuotas elegido no existe o no está disponible.");
            if (!Politicas.PoliticaCuotas.PermiteModalidad(plan, modalidad))
                throw new BE.AppException("err.bll.contratacion.cuotas_modalidad",
                    "Con la modalidad {0} se puede pagar en hasta {1} cuota(s); se eligieron {2}.",
                    modalidad, BE.Builders.ModalidadCobroExtensiones.Meses(modalidad), plan.CantidadCuotas);
            return plan;
        }

        private void Compensar(string modulo, BE.Contratacion actual, IList<int> idsCargo = null)
        {
            try
            {
                if (!dalContratacion.ReabrirPago(actual.IdContratacion, idsCargo))
                    throw new InvalidOperationException("La contratación ya no estaba Pagada.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    $"[BLL.Contratacion] No se pudo reabrir la contratación #{actual.IdContratacion}: {ex.Message}");
                try
                {
                    bitacora.Registrar(modulo,
                        $"CRÍTICO: Contratación #{actual.IdContratacion} cobrada pero la suscripción NO se activó " +
                        $"y no se pudo reabrir el cobro; Cliente: {actual.NombreCliente}. Requiere alta administrativa del plan.",
                        BE.Criticidad.Alta);
                }
                catch { }
                throw new BE.AppException("err.bll.contratacion.cobro_sin_activar",
                    "El cobro de la contratación #{0} quedó registrado pero la suscripción NO se activó. " +
                    "Avise al Administrador para completar el alta del plan.",
                    actual.IdContratacion);
            }
        }

        private static void ValidarCupo(BE.Cliente cliente, BE.PlanSuscripcion plan)
        {
            if (cliente != null && plan != null && cliente.StockUtilizado > plan.LimitePrendas)
                throw new BE.AppException("err.bll.cliente.plan_insuficiente",
                    "No se puede asignar el plan '{0}': el cliente tiene {1} prenda(s) en uso y ese plan solo permite {2}. Registre las devoluciones primero.",
                    plan.Nombre, cliente.StockUtilizado, plan.LimitePrendas);
        }

        private BE.ResultadoDescuento ResolverDescuento(BE.Contratacion c, BE.PlanSuscripcion plan,
                                                        BE.Cliente cliente, List<BE.Promocion> promos)
        {
            int meses = BE.Builders.ModalidadCobroExtensiones.Meses(c.Modalidad);
            decimal precio = c.PrecioMensual ?? (plan != null ? plan.Precio : c.MontoPlan);
            decimal bruto = precio * meses;
            var r = Politicas.PoliticaDescuento.Resolver(bruto, c.IdPlan, promos, cliente?.DescuentoProximoCobro ?? 0m, meses);

            var planActual = cliente?.IdPlan != null && cliente.IdPlan.Value != c.IdPlan
                ? dalPlan.ObtenerPorId(cliente.IdPlan.Value) : null;
            r.EsUpgrade         = Politicas.PoliticaCambioPlan.EsUpgrade(cliente, planActual, c.IdPlan, precio, DateTime.Today);
            if (Politicas.PoliticaCambioPlan.EsCambioProgramado(cliente, planActual, c.IdPlan, precio, DateTime.Today))
                r.CambioProgramadoDesde = Politicas.PoliticaCambioPlan.VencimientoPagado(cliente, DateTime.Today);
            r.CreditoCambioPlan = Politicas.PoliticaCambioPlan.Credito(cliente, planActual, c.IdPlan, precio, DateTime.Today, r.Total);
            return r;
        }

        private List<BE.CargoPrenda> CargosPendientes(int idCliente) =>
            DalCargos?.ObtenerPendientesPorCliente(idCliente) ?? new List<BE.CargoPrenda>();

        private static void SumarCargos(BE.LiquidacionContratacion liq, List<BE.CargoPrenda> cargos)
        {
            liq.Cargos         = cargos.Sum(x => x.Monto);
            liq.CantidadCargos = cargos.Count;
        }

        private List<BE.Promocion> ObtenerPromocionesVigentes()
        {
            if (dalPromocion == null) return new List<BE.Promocion>();
            try { return dalPromocion.ObtenerVigentes(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[BLL.Contratacion] No se pudieron leer las promociones: {ex.Message}");
                try { bitacora.Registrar(ModuloContratacion, $"No se pudieron leer las promociones vigentes; se cobró sin descuento: {ex.Message}", BE.Criticidad.Media); }
                catch { }
                return new List<BE.Promocion>();
            }
        }
    }
}
