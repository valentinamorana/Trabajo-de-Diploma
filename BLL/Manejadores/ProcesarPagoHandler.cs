using System;
using System.Linq;

namespace BLL.Manejadores
{
    public sealed class ProcesarPagoHandler : ManejadorCobro
    {
        private readonly DAL.Interfaces.IClienteDAL dalCliente;
        private readonly DAL.Interfaces.ICobroDAL dalCobro;
        private readonly DAL.Interfaces.ICargoPrendaDAL dalCargoPrenda;
        private readonly DAL.Interfaces.IPromocionDAL dalPromocion;

        public ProcesarPagoHandler(DAL.Interfaces.IClienteDAL dalCliente, DAL.Interfaces.ICobroDAL dalCobro,
                                    DAL.Interfaces.ICargoPrendaDAL dalCargoPrenda,
                                    DAL.Interfaces.IPromocionDAL dalPromocion = null)
        {
            this.dalPromocion = dalPromocion;
            this.dalCliente = dalCliente ?? throw new ArgumentNullException(nameof(dalCliente));
            this.dalCobro = dalCobro ?? throw new ArgumentNullException(nameof(dalCobro));
            this.dalCargoPrenda = dalCargoPrenda ?? throw new ArgumentNullException(nameof(dalCargoPrenda));
        }

        public override ResultadoCobro Procesar(ContextoCobro contexto)
        {
            if (contexto.Decision != DecisionCobro.Cobrado)
                return DelegarASucesor(contexto);

            var cliente = contexto.Cliente;
            DateTime? vencimientoLeido = cliente.FechaVencimiento;

            var plan = new BE.PlanSuscripcion
            {
                IdPlan = cliente.IdPlan ?? 0,
                Nombre = cliente.NombrePlan,
                LimitePrendas = cliente.LimitePrendas,
                Precio = cliente.PrecioPlan
            };
            var builder = BE.Builders.SuscripcionBuilderFactory.Crear(contexto.Modalidad);
            var suscripcion = BE.Builders.DirectorSuscripcion.Construir(builder, cliente, plan);

            cliente.FechaVencimiento = suscripcion.FechaVencimiento;
            cliente.FechaLimiteGracia = null;

            var resDescuento = CalcularDescuento(cliente, contexto.Modalidad, ObtenerPromocionesVigentes());
            decimal descuento = resDescuento.Descuento;
            var cargosPendientes = dalCargoPrenda.ObtenerPendientesPorCliente(cliente.IdCliente);
            decimal totalCargos = cargosPendientes.Sum(c => c.Monto);
            decimal importeFinal = resDescuento.Total + totalCargos;

            if (resDescuento.UsaCreditoReferido)
                cliente.DescuentoProximoCobro = Math.Max(0, cliente.DescuentoProximoCobro - resDescuento.Descuento);

            var ahora = DateTime.Now;
            int idCobro = 0;
            string numeroComprobante = null;
            dalCliente.EjecutarTransaccion((conexion, tx) =>
            {
                if (!dalCliente.RenovarVencimientoEnTx(conexion, tx, cliente.IdCliente, vencimientoLeido,
                                                       suscripcion.FechaVencimiento))
                    throw new BE.AppException("err.bll.cobro.concurrente",
                        "Otra sesión ya procesó el cobro de este cliente. Actualice la lista y verifique su vencimiento.");
                if (resDescuento.UsaCreditoReferido)
                    dalCliente.ConsumirCreditoEnTx(conexion, tx, cliente.IdCliente, resDescuento.Descuento);
                idCobro = dalCobro.AltaEnTx(conexion, tx, new BE.Cobro
                {
                    IdCliente = cliente.IdCliente,
                    Importe = importeFinal,
                    FechaDeteccion = ahora,
                    FechaResolucion = ahora,
                    Resultado = BE.EstadoCobro.Cobrado,
                    Actor = contexto.Actor,
                    IdMedioPago = contexto.IdMedioPago,
                    Modalidad = contexto.Modalidad,
                    DescuentoAplicado = resDescuento.Descuento > 0 ? resDescuento.Descuento : (decimal?)null,
                    IdPromocion = resDescuento.Promocion?.IdPromocion
                });
                numeroComprobante = $"CBR-{idCobro:D6}-{ahora:yyyyMMdd}";
                dalCobro.AsignarComprobanteEnTx(conexion, tx, idCobro, numeroComprobante);
                if (cargosPendientes.Count > 0 &&

                    !dalCargoPrenda.MarcarCobradosEnTx(conexion, tx,

                        cargosPendientes.Select(c => c.IdCargo).ToList(), ahora))

                    throw new BE.AppException("err.bll.cobro.cargo_concurrente",

                        "Los cargos pendientes del cliente ya fueron cobrados por otra sesión. Actualice y reintente.");
            });

            bool conDescuento = resDescuento.UsaCreditoReferido;
            bool conPromo = resDescuento.Promocion != null;
            bool conCargos = cargosPendientes.Count > 0;

            string clave;
            string mensaje;
            object[] args;

            if (conPromo && conCargos)
            {
                clave = "cobro.msg.cobrado.promoycargos";
                mensaje = $"Cobro registrado ({importeFinal:C2}). Renovación confirmada: nueva vigencia hasta {suscripcion.FechaVencimiento:d}. " +
                          $"Incluye la promoción '{resDescuento.Promocion.Nombre}' (-{descuento:C2}) y {cargosPendientes.Count} cargo(s) por daño/pérdida ({totalCargos:C2}).";
                args = new object[] { importeFinal, suscripcion.FechaVencimiento, resDescuento.Promocion.Nombre, descuento, cargosPendientes.Count, totalCargos };
            }
            else if (conPromo)
            {
                clave = "cobro.msg.cobrado.promo";
                mensaje = $"Cobro registrado ({importeFinal:C2}). Renovación confirmada: nueva vigencia hasta {suscripcion.FechaVencimiento:d}. " +
                          $"Incluye la promoción '{resDescuento.Promocion.Nombre}' (-{descuento:C2}).";
                args = new object[] { importeFinal, suscripcion.FechaVencimiento, resDescuento.Promocion.Nombre, descuento };
            }
            else if (conDescuento && conCargos)
            {
                clave = "cobro.msg.cobrado.descuentoycargos";
                mensaje = $"Cobro registrado ({importeFinal:C2}). Renovación confirmada: nueva vigencia hasta {suscripcion.FechaVencimiento:d}. " +
                          $"Incluye descuento por referido de {descuento:C2} y {cargosPendientes.Count} cargo(s) por daño/pérdida ({totalCargos:C2}).";
                args = new object[] { importeFinal, suscripcion.FechaVencimiento, descuento, cargosPendientes.Count, totalCargos };
            }
            else if (conDescuento)
            {
                clave = "cobro.msg.cobrado.descuento";
                mensaje = $"Cobro registrado ({importeFinal:C2}). Renovación confirmada: nueva vigencia hasta {suscripcion.FechaVencimiento:d}. " +
                          $"Incluye descuento por referido de {descuento:C2}.";
                args = new object[] { importeFinal, suscripcion.FechaVencimiento, descuento };
            }
            else if (conCargos)
            {
                clave = "cobro.msg.cobrado.cargos";
                mensaje = $"Cobro registrado ({importeFinal:C2}). Renovación confirmada: nueva vigencia hasta {suscripcion.FechaVencimiento:d}. " +
                          $"Incluye {cargosPendientes.Count} cargo(s) por daño/pérdida ({totalCargos:C2}).";
                args = new object[] { importeFinal, suscripcion.FechaVencimiento, cargosPendientes.Count, totalCargos };
            }
            else
            {
                clave = "cobro.msg.cobrado";
                mensaje = $"Cobro registrado ({importeFinal:C2}). Renovación confirmada: nueva vigencia hasta {suscripcion.FechaVencimiento:d}.";
                args = new object[] { importeFinal, suscripcion.FechaVencimiento };
            }

            return new ResultadoCobro
            {
                Resuelto = true,
                Estado = BE.EstadoCobro.Cobrado,
                IdCobro = idCobro,
                NumeroComprobante = numeroComprobante,
                Mensaje = mensaje,
                Clave = clave,
                Args = args
            };
        }

        internal static BE.ResultadoDescuento CalcularDescuento(BE.Cliente cliente, BE.Builders.ModalidadCobro modalidad,
                                                                System.Collections.Generic.List<BE.Promocion> promociones)
        {
            int meses = BE.Builders.ModalidadCobroExtensiones.Meses(modalidad);
            return Politicas.PoliticaDescuento.Resolver(cliente.PrecioPlan * meses, cliente.IdPlan, promociones,
                                                 cliente.DescuentoProximoCobro, meses);
        }

        private System.Collections.Generic.List<BE.Promocion> ObtenerPromocionesVigentes()
        {
            if (dalPromocion == null) return new System.Collections.Generic.List<BE.Promocion>();
            try { return dalPromocion.ObtenerVigentes(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[ProcesarPagoHandler] No se pudieron leer las promociones: {ex.Message}");
                try { Servicios.FabricaBitacora.CrearSistema().Registrar("Cobro", $"No se pudieron leer las promociones vigentes; se cobró sin descuento: {ex.Message}", BE.Criticidad.Media); }
                catch { }
                return new System.Collections.Generic.List<BE.Promocion>();
            }
        }
    }
}
