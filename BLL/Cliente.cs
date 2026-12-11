using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Cliente : Interfaces.IClienteService
    {
        private readonly DAL.Interfaces.IClienteDAL        dalCliente;
        private readonly DAL.Interfaces.IPlanSuscripcionDAL dalPlan;
        private readonly DAL.Interfaces.IPedidoDAL          dalPedido;
        private readonly Servicios.IRegistroBitacora        bitacora    = Servicios.FabricaBitacora.CrearSistema();
        private readonly Servicios.IRegistroBitacoraNegocio bitacoraNeg = Servicios.FabricaBitacora.CrearNegocio();

        private const decimal MontoBeneficioReferido = 1000m;

        internal DAL.Interfaces.ICargoPrendaDAL DalCargos { get; set; }

        public Cliente() : this(new DAL.Cliente(), new DAL.PlanSuscripcion(), new DAL.Pedido()) { DalCargos = new DAL.CargoPrenda(); }
        public Cliente(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.IPlanSuscripcionDAL dalPlan = null,
                       DAL.Interfaces.IPedidoDAL dalPedido = null)
        {
            this.dalCliente = dalCliente;
            this.dalPlan    = dalPlan ?? new DAL.PlanSuscripcion();
            this.dalPedido  = dalPedido;
        }

        public List<BE.Cliente> ObtenerTodos()
        {
            return dalCliente.ObtenerTodos();
        }

        public List<BE.Cliente> BuscarPorIdentificacion(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return new List<BE.Cliente>();
            string t = texto.Trim();

            var todos = ObtenerTodos();
            var porDni = todos.FindAll(c => string.Equals((c.DNI ?? "").Trim(), t, StringComparison.OrdinalIgnoreCase));
            if (porDni.Count > 0) return porDni;

            return todos.FindAll(c =>
                (c.Nombre ?? "").IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (c.Apellido ?? "").IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (c.NombreCompleto ?? "").IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public List<BE.Cliente> Filtrar(IEnumerable<BE.Cliente> clientes, string texto)
        {
            var lista = new List<BE.Cliente>(clientes ?? new List<BE.Cliente>());
            if (string.IsNullOrWhiteSpace(texto)) return lista;
            string t = texto.Trim();

            bool Contiene(string campo) => (campo ?? "").IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0;
            return lista.FindAll(c => Contiene(c.NombreCompleto) || Contiene(c.DNI) || Contiene(c.Email));
        }

        public List<BE.MedioPago> ObtenerMetodosPago(int? idMedioActual = null)
        {
            var catalogo = dalCliente.ObtenerMediosPago() ?? new List<BE.MedioPago>();
            var metodos = catalogo.Where(m => m.Activo).ToList();

            if (idMedioActual.HasValue && !metodos.Exists(m => m.IdMedioPago == idMedioActual.Value))
            {
                var actual = catalogo.Find(m => m.IdMedioPago == idMedioActual.Value);
                if (actual != null) metodos.Add(actual);
            }
            return metodos;
        }

        private void ValidarMedioPago(BE.Cliente cliente, int? idMedioActual)
        {
            if (!cliente.IdMedioPagoPreferido.HasValue)
                throw new BE.AppException("err.bll.cliente.medio_requerido",
                    "Elija el medio de pago preferido del cliente.");

            var medio = (dalCliente.ObtenerMediosPago() ?? new List<BE.MedioPago>())
                .Find(m => m.IdMedioPago == cliente.IdMedioPagoPreferido.Value);
            if (medio == null || (!medio.Activo && medio.IdMedioPago != idMedioActual))
                throw new BE.AppException("err.bll.cliente.medio_invalido",
                    "El medio de pago elegido no está disponible. Elija otro del catálogo.");
        }

        public BE.Cliente ObtenerPorId(int idCliente)
        {
            return dalCliente.ObtenerPorId(idCliente);
        }

        public void Alta(string modulo, BE.Cliente cliente)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            Validar(cliente);
            ValidarMedioPago(cliente, null);

            if (dalCliente.ExisteDNI(cliente.DNI))
                throw new BE.AppException("err.bll.cliente.dni_duplicado",
                    "Ya existe un cliente con DNI {0}.", cliente.DNI);

            cliente.FechaAlta = DateTime.Now;
            int idNuevo = dalCliente.Alta(cliente);
            cliente.IdCliente = idNuevo;

            bitacora.Registrar(modulo, $"Alta Cliente ID {cliente.IdCliente}: {cliente.NombreCompleto}", BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.AltaCliente,
                $"Nuevo cliente: {cliente.NombreCompleto}; Plan: {cliente.NombrePlan ?? "Sin plan"}",
                idCliente: cliente.IdCliente);
        }

        public void Modificar(string modulo, BE.Cliente cliente)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            Validar(cliente);

            if (dalCliente.ExisteDNIParaOtro(cliente.DNI, cliente.IdCliente))
                throw new BE.AppException("err.bll.cliente.dni_duplicado_otro",
                    "El DNI {0} ya está registrado para otro cliente.", cliente.DNI);

            var actual = dalCliente.ObtenerPorId(cliente.IdCliente);
            ValidarMedioPago(cliente, actual?.IdMedioPagoPreferido);

            if (actual != null)
            {
                cliente.FechaLimiteGracia         = actual.FechaLimiteGracia;
                cliente.FechaPausaHasta           = actual.FechaPausaHasta;
                cliente.BeneficioReferidoOtorgado = actual.BeneficioReferidoOtorgado;
            }

            if (actual != null && (cliente.IdPlan != actual.IdPlan || cliente.FechaVencimiento != actual.FechaVencimiento))
                BLLHelper.ExigirAdministrador("err.bll.cliente.plan_solo_admin",
                    "Solo un Administrador puede modificar el plan o el vencimiento de un cliente directamente. " +
                    "Para activar una suscripción nueva, use el módulo de Contratación.");

            if (actual != null && cliente.IdPlan.HasValue && cliente.IdPlan != actual.IdPlan)
            {
                var nuevoPlan = dalPlan.ObtenerPorId(cliente.IdPlan.Value);
                if (nuevoPlan != null && actual.StockUtilizado > nuevoPlan.LimitePrendas)
                    throw new BE.AppException("err.bll.cliente.plan_insuficiente",
                        "No se puede asignar el plan '{0}': el cliente tiene {1} prenda(s) en uso " +
                        "y ese plan solo permite {2}. Registre las devoluciones primero.",
                        nuevoPlan.Nombre, actual.StockUtilizado, nuevoPlan.LimitePrendas);
            }

            string detalle = $"Modificación cliente: {cliente.NombreCompleto}";
            if (actual != null && cliente.IdPlan != actual.IdPlan)
            {
                string planAnterior = actual.NombrePlan ?? (actual.IdPlan.HasValue ? $"ID {actual.IdPlan}" : "Sin plan");
                string planNuevo    = cliente.NombrePlan ?? (cliente.IdPlan.HasValue ? $"ID {cliente.IdPlan}" : "Sin plan");
                detalle += $" | Plan: {planAnterior} → {planNuevo}";
            }

            dalCliente.Modificar(cliente);
            bitacora.Registrar(modulo, $"Modificar Cliente ID {cliente.IdCliente}: {cliente.NombreCompleto}", BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionCliente, detalle, idCliente: cliente.IdCliente);
        }

        public void Baja(string modulo, BE.Cliente cliente)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            if (cliente.StockUtilizado > 0)
                throw new BE.AppException("err.bll.cliente.baja_prendas",
                    "No se puede dar de baja a {0}: tiene {1} prenda(s) en uso. Registre la devolución primero.",
                    cliente.NombreCompleto, cliente.StockUtilizado);

            if (dalCliente.TieneContratacionPendiente(cliente.IdCliente))
                throw new BE.AppException("err.bll.cliente.baja_contratacion",
                    "No se puede dar de baja a {0}: tiene una contratación pendiente de pago. Caja tiene que cobrarla o cancelarla primero.",
                    cliente.NombreCompleto);

            if (dalPedido != null && dalPedido.TienePedidoActivo(cliente.IdCliente))
                throw new BE.AppException("err.bll.cliente.baja_pedido",
                    "No se puede dar de baja a {0}: tiene un pedido en curso. Espere a que termine su ciclo o cancélelo primero.",
                    cliente.NombreCompleto);

            var cargos = DalCargos?.ObtenerPendientesPorCliente(cliente.IdCliente);
            if (cargos != null && cargos.Count > 0)
                throw new BE.AppException("err.bll.cliente.baja_cargos",
                    "No se puede dar de baja a {0}: tiene {1} cargo(s) por daño o pérdida pendientes ({2:C2}). Se cobran con la próxima renovación o contratación.",
                    cliente.NombreCompleto, cargos.Count, cargos.Sum(c => c.Monto));

            dalCliente.Baja(cliente.IdCliente);
            bitacora.Registrar(modulo, $"Baja Cliente ID {cliente.IdCliente}: {cliente.NombreCompleto}", BE.Criticidad.Media);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.BajaCliente,
                $"Baja cliente: {cliente.NombreCompleto}",
                idCliente: cliente.IdCliente);
        }

        public BE.Builders.Suscripcion ActivarSuscripcion(
            string modulo, BE.Cliente cliente, int idPlan, BE.Builders.ModalidadCobro modalidad)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            BLLHelper.ExigirAdministrador("err.bll.cliente.plan_solo_admin",
                "Solo un Administrador puede modificar el plan o el vencimiento de un cliente directamente. " +
                "Para activar una suscripción nueva, use el módulo de Contratación.");
            return ActivarSuscripcionInterna(modulo, cliente, idPlan, modalidad);
        }

        public bool PuedeCorregirPlanDirectamente() =>
            Seguridad.SessionManager.IsLoggedIn && Seguridad.SessionManager.GetInstance().Usuario.EsAdministrador;

        public BE.Builders.Suscripcion ActivarSuscripcionDesdeContratacion(
            string modulo, BE.Cliente cliente, int idPlan, BE.Builders.ModalidadCobro modalidad, decimal consumoCredito = 0m,
            bool iniciarHoy = false)
        {
            PermisosAccion.Exigir(BE.Patentes.CajaEditar, BE.Patentes.Caja);
            return ActivarSuscripcionInterna(modulo, cliente, idPlan, modalidad, consumoCredito, iniciarHoy);
        }

        private BE.Builders.Suscripcion ActivarSuscripcionInterna(
            string modulo, BE.Cliente cliente, int idPlan, BE.Builders.ModalidadCobro modalidad, decimal consumoCredito = 0m,
            bool iniciarHoy = false)
        {
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));

            var plan = dalPlan.ObtenerPorId(idPlan);
            if (plan == null)
                throw new BE.AppException("err.bll.cliente.plan_inexistente",
                    "No se encontró el plan de suscripción indicado.");

            DescontarPausaNoUsada(cliente);

            DateTime? rigeDesde = null;
            if (!iniciarHoy && cliente.IdPlan.HasValue && cliente.IdPlan.Value != plan.IdPlan
                && cliente.FechaVencimiento.HasValue && cliente.FechaVencimiento.Value.Date > DateTime.Today)
                rigeDesde = cliente.FechaVencimiento.Value.Date;

            var builder = BE.Builders.SuscripcionBuilderFactory.Crear(modalidad);
            var suscripcion = BE.Builders.DirectorSuscripcion.Construir(builder, cliente, plan, iniciarHoy);

            if (rigeDesde.HasValue)
            {
                cliente.IdPlanSiguiente     = plan.IdPlan;
                cliente.NombrePlanSiguiente = plan.Nombre;
                cliente.FechaCambioPlan     = rigeDesde;
            }
            else
            {
                cliente.IdPlan              = plan.IdPlan;
                cliente.NombrePlan          = plan.Nombre;
                cliente.LimitePrendas       = plan.LimitePrendas;
                cliente.IdPlanSiguiente     = null;
                cliente.NombrePlanSiguiente = null;
                cliente.FechaCambioPlan     = null;
            }
            cliente.FechaVencimiento = suscripcion.FechaVencimiento;
            cliente.FechaLimiteGracia = null;
            cliente.FechaPausaHasta = null;

            BE.Cliente referente = null;
            if (cliente.IdClienteReferente.HasValue && !cliente.BeneficioReferidoOtorgado)
            {
                referente = dalCliente.ObtenerPorId(cliente.IdClienteReferente.Value);
                if (referente != null)
                {
                    cliente.BeneficioReferidoOtorgado = true;
                }
            }

            dalCliente.EjecutarTransaccion((conexion, tx) =>
            {
                dalCliente.ModificarEnTx(conexion, tx, cliente);
                if (consumoCredito > 0)
                    dalCliente.ConsumirCreditoEnTx(conexion, tx, cliente.IdCliente, consumoCredito);
                if (referente != null)
                    dalCliente.SumarCreditoEnTx(conexion, tx, referente.IdCliente, MontoBeneficioReferido);
            });
            try
            {
                bitacora.Registrar(modulo,
                    $"Activar Suscripción Cliente ID {cliente.IdCliente}: plan '{plan.Nombre}', " +
                    $"modalidad {modalidad}, vence {suscripcion.FechaVencimiento:d}" +
                    (rigeDesde.HasValue ? $"; el plan rige desde el {rigeDesde:d} (cambio programado)" : ""),
                    BE.Criticidad.Media);
                bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionCliente,
                    $"Activación de suscripción: {cliente.NombreCompleto}, Plan {plan.Nombre}; " +
                    $"Modalidad {modalidad}; Vence {suscripcion.FechaVencimiento:d}",
                    idCliente: cliente.IdCliente);

                if (referente != null)
                    bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionCliente,
                        $"Beneficio por referido acreditado: {referente.NombreCompleto} recibe ${MontoBeneficioReferido} " +
                        $"de descuento en su próximo cobro por referir a {cliente.NombreCompleto}",
                        idCliente: referente.IdCliente);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    $"[BLL.Cliente] Suscripción activada, pero falló el registro posterior: {ex.Message}");
            }

            return suscripcion;
        }

        public int AplicarCambiosDePlanProgramados(DateTime hoy)
        {
            int aplicados = 0;
            foreach (var c in dalCliente.ObtenerTodos().Where(x => x.TieneCambioDePlanProgramado && x.FechaCambioPlan.Value.Date <= hoy.Date))
            {
                string anterior = c.NombrePlan;
                c.IdPlan          = c.IdPlanSiguiente;
                c.IdPlanSiguiente = null;
                c.FechaCambioPlan = null;
                dalCliente.Modificar(c);
                aplicados++;
                try
                {
                    bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionCliente,
                        $"Cambio de plan programado aplicado: {c.NombreCompleto} pasa de '{anterior}' a '{c.NombrePlanSiguiente}'",
                        idCliente: c.IdCliente);
                }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.Cliente] Bitácora: " + ex.Message); }
            }
            if (aplicados > 0)
                try { bitacora.Registrar("Suscripciones", $"{aplicados} cambio(s) de plan programado(s) aplicado(s)", BE.Criticidad.Baja); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.Cliente] Bitácora: " + ex.Message); }
            return aplicados;
        }

        internal static void DescontarPausaNoUsada(BE.Cliente cliente)
        {
            if (!cliente.FechaPausaHasta.HasValue) return;
            int diasSinUsar = (cliente.FechaPausaHasta.Value.Date - DateTime.Today).Days;
            if (diasSinUsar > 0 && cliente.FechaVencimiento.HasValue)
                cliente.FechaVencimiento = cliente.FechaVencimiento.Value.AddDays(-diasSinUsar);
        }

        public void ReanudarPausa(string modulo, BE.Cliente cliente)
        {
            PermisosAccion.Exigir(BE.Patentes.ClientesEditar, BE.Patentes.Clientes);
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));

            if (!cliente.FechaPausaHasta.HasValue)
                throw new BE.AppException("err.bll.cliente.no_pausada",
                    "{0} no tiene la suscripción pausada.", cliente.NombreCompleto);

            DescontarPausaNoUsada(cliente);

            cliente.FechaPausaHasta = null;
            dalCliente.Modificar(cliente);

            bitacora.Registrar(modulo, $"Reanudar Suscripción Cliente ID {cliente.IdCliente}: {cliente.NombreCompleto}", BE.Criticidad.Baja);
            bitacoraNeg.Registrar(BE.TipoEventoNegocio.ModificacionCliente,
                $"Suscripción reanudada: {cliente.NombreCompleto}", idCliente: cliente.IdCliente);
        }

        public BE.EstadoComercialCliente ObtenerEstadoComercial(BE.Cliente cliente, int prendasSolicitadas)
        {
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));

            if (!cliente.TienePlan())
                return new BE.EstadoComercialCliente
                {
                    PuedeProceder  = false,
                    MotivoBloqueo  = "SIN_PLAN",
                    ExcedeCupo     = ExcedeCupo(0, prendasSolicitadas, false),
                    MetodoPago     = cliente.MetodoPago,
                    FechaAlta      = cliente.FechaAlta
                };

            if (!cliente.SuscripcionVigente())
                return new BE.EstadoComercialCliente
                {
                    PuedeProceder    = false,
                    MotivoBloqueo    = "SUSCRIPCION_VENCIDA",
                    ExcedeCupo       = ExcedeCupo(0, prendasSolicitadas, false),
                    NombrePlan       = cliente.NombrePlan,
                    FechaVencimiento = cliente.FechaVencimiento,
                    MetodoPago       = cliente.MetodoPago,
                    FechaAlta        = cliente.FechaAlta
                };

            bool superaLimite    = !cliente.PuedeSolicitarPrendas(prendasSolicitadas);
            int  disponibles     = cliente.PrendasDisponiblesEnPlan();
            int  exceso          = superaLimite
                ? (cliente.StockUtilizado + prendasSolicitadas) - cliente.LimitePrendas
                : 0;

            return new BE.EstadoComercialCliente
            {
                PuedeProceder    = true,
                NombrePlan       = cliente.NombrePlan,
                StockUtilizado   = cliente.StockUtilizado,
                LimitePrendas    = cliente.LimitePrendas,
                MetodoPago       = cliente.MetodoPago,
                FechaAlta        = cliente.FechaAlta,
                FechaVencimiento = cliente.FechaVencimiento,
                SuperaLimite     = superaLimite,
                PrendasDisponibles = disponibles,
                Exceso           = exceso,
                ExcedeCupo       = ExcedeCupo(cliente.LimitePrendas, prendasSolicitadas, superaLimite),
                SuscripcionProximaAVencer = cliente.SuscripcionProximaAVencer(),
                DiasHastaVencimiento      = cliente.DiasHastaVencimiento()
            };
        }

        private static bool ExcedeCupo(int limitePrendas, int prendasSolicitadas, bool superaLimite)
            => limitePrendas > 0 ? superaLimite : prendasSolicitadas > 0;

        private void Validar(BE.Cliente cliente)
        {
            if (cliente == null)
                throw new ArgumentNullException(nameof(cliente));

            if (string.IsNullOrWhiteSpace(cliente.Nombre))
                throw new BE.AppException("err.bll.cliente.nombre_requerido",
                    "El nombre del cliente es obligatorio.");

            if (string.IsNullOrWhiteSpace(cliente.Apellido))
                throw new BE.AppException("err.bll.cliente.apellido_requerido",
                    "El apellido del cliente es obligatorio.");

            if (string.IsNullOrWhiteSpace(cliente.DNI))
                throw new BE.AppException("err.bll.cliente.dni_requerido",
                    "El DNI del cliente es obligatorio.");

            if (cliente.DNI.Length < 7 || cliente.DNI.Length > 8)
                throw new BE.AppException("err.bll.cliente.dni_formato",
                    "El DNI debe tener entre 7 y 8 dígitos.");

            foreach (char c in cliente.DNI)
                if (!char.IsDigit(c))
                    throw new BE.AppException("err.bll.cliente.dni_numeros",
                        "El DNI solo puede contener números.");

            if (!cliente.FechaNacimiento.HasValue)
                throw new BE.AppException("err.bll.cliente.fechanac_requerida",
                    "La fecha de nacimiento es obligatoria.");

            if (cliente.FechaNacimiento.Value.Date > DateTime.Today.AddYears(-18))
                throw new BE.AppException("err.bll.cliente.menor_edad",
                    "El cliente debe ser mayor de 18 años.");

            if (cliente.Email != null && !Seguridad.CifradorCampos.EstaCifrado(cliente.Email)
                && System.Text.Encoding.UTF8.GetByteCount(cliente.Email) > LargoMaximoEmail)
                throw new BE.AppException("err.bll.cliente.email_largo",
                    "El email es demasiado largo (máximo {0} caracteres).", LargoMaximoEmail);
        }

        public static bool EmailNoDisponible(string email) => Seguridad.CifradorCampos.EstaCifrado(email);

        public const int LargoMaximoEmail = 200;

        public static int CifrarEmailsEnClaro()
        {
            var bit = Servicios.FabricaBitacora.CrearSistema();
            try
            {
                int n = new DAL.Cliente().CifrarEmailsEnClaro();
                if (n > 0)
                    bit.RegistrarSinSesion("Arranque", BE.ActividadesBitacora.CifradoEmailsClientes, BE.Criticidad.Media,
                        detalle: $"Se cifraron {n} emails de clientes que estaban en claro (formato ENC1, AES-256 + HMAC-SHA256) " +
                                 "y se recalcularon los dígitos verificadores de Cliente.");
                return n;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[Cliente.CifrarEmailsEnClaro] " + ex.Message);
                try
                {
                    bit.RegistrarSinSesion("Arranque", BE.ActividadesBitacora.CifradoEmailsClientes, BE.Criticidad.Alta,
                        detalle: "No se pudieron cifrar los emails de clientes en claro: " + ex.Message);
                }
                catch { }
                return -1;
            }
        }

        public static string PrepararCarpetaClientes() =>
            Servicios.Serializacion.GestorArchivos.Instancia.PrepararCarpeta(Servicios.Serializacion.GestorArchivos.SubcarpetaClientes);

        public string Exportar(string modulo, List<BE.Cliente> clientes, string ruta)
        {
            PermisosAccion.Exigir(BE.Patentes.Clientes, BE.Patentes.Clientes);
            if (clientes == null || clientes.Count == 0)
                throw new BE.AppException("err.bll.cliente.exportar.sin_datos", "No hay clientes para exportar.");
            if (string.IsNullOrWhiteSpace(ruta))
                throw new BE.AppException("err.bll.version.xml.sin_ruta", "Indique el archivo de destino.");
            var serializador = Servicios.Serializacion.FabricaSerializadores.Crear<BE.LibroClientes>(ruta);

            var libro = new BE.LibroClientes
            {
                Version          = BE.LibroClientes.FormatoActual,
                Equipo           = Environment.MachineName,
                FechaExportacion = DateTime.Now,
                ExportadoPor     = Seguridad.SessionManager.GetInstance().Usuario.Username,
                Clientes         = new List<BE.Cliente>(clientes)
            };
            try { serializador.GuardarArchivo(libro, ruta); }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                throw new BE.AppException("err.bll.version.xml.no_escribe",
                    "No se pudo guardar el archivo '{0}': {1}", System.IO.Path.GetFileName(ruta), ex.Message);
            }

            try
            {
                bitacora.Registrar(modulo,
                    $"Exportar clientes a {serializador.Formato}: {clientes.Count} cliente(s) a '{System.IO.Path.GetFileName(ruta)}'",
                    BE.Criticidad.Baja);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.Cliente.Exportar] " + ex.Message); }
            return serializador.Formato;
        }
    }
}
