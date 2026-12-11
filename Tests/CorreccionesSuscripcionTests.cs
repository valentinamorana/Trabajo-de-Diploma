using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    [TestClass]
    public class CorreccionesSuscripcionTests
    {
        private const string MensajePausada =
            "La suscripción de {0} está pausada: reanúdela desde Suscriptores → Renovación de Suscripción antes de cobrar.";

        [TestInitialize] public void Setup()   => SessionManager.Logout();
        [TestCleanup]    public void Cleanup() => SessionManager.Logout();

        private static void LoginComoAdministrador()
        {
            SessionManager.Login(new BE.Usuario
            {
                Id = 1,
                Username = "admin",
                Perfil = "Administrador",
                Contraseña = Encriptador.Hash("Admin1!")
            });
        }

        private static BE.Cliente ClienteVencido() => new BE.Cliente
        {
            IdCliente = 1,
            Nombre = "Ana",
            Apellido = "Gómez",
            IdPlan = 1,
            NombrePlan = "Básico",
            LimitePrendas = 3,
            PrecioPlan = 5000m,
            FechaVencimiento = DateTime.Today.AddDays(-1)
        };

        private static BE.Cliente ClientePausadoYVencido() => new BE.Cliente
        {
            IdCliente = 40,
            Nombre = "Pau",
            Apellido = "Sada",
            IdPlan = 1,
            NombrePlan = "Básico",
            LimitePrendas = 3,
            PrecioPlan = 5000m,
            FechaVencimiento = DateTime.Today.AddDays(-5),
            FechaPausaHasta = DateTime.Today.AddDays(10)
        };

        private static BLL.Cobro CobroCon(FakeClienteDAL dalCliente, FakeCobroDAL dalCobro) =>
            new BLL.Cobro(dalCliente, dalCobro, new FakeCargoPrendaDAL());

        [TestMethod]
        public void Cobro_ObtenerElegibles_ExcluyeClientePausadoYVencido()
        {
            var dalCliente = new FakeClienteDAL();
            var vencido = ClienteVencido();
            var pausado = ClientePausadoYVencido();
            dalCliente.ClientesDevueltos.AddRange(new[] { vencido, pausado });

            var elegibles = CobroCon(dalCliente, new FakeCobroDAL()).ObtenerElegibles();

            CollectionAssert.AreEqual(new[] { vencido }, elegibles);
            Assert.IsFalse(elegibles.Any(c => c.IdCliente == pausado.IdCliente));
        }

        [TestMethod]
        public void Cobro_ProcesarCobrado_ClientePausado_Rechaza()
        {
            LoginComoAdministrador();
            var dalCliente = new FakeClienteDAL();
            var dalCobro = new FakeCobroDAL();
            var cliente = ClientePausadoYVencido();
            var vencimientoAntes = cliente.FechaVencimiento;

            try
            {
                CobroCon(dalCliente, dalCobro).Procesar("Test", cliente, BLL.Manejadores.DecisionCobro.Cobrado,
                    BE.Builders.ModalidadCobro.Mensual, 1);
                Assert.Fail("Debía rechazar el cobro de un cliente con la suscripción pausada.");
            }
            catch (BE.AppException ex)
            {
                Assert.AreEqual("err.bll.cobro.suscripcion_pausada", ex.Clave);
                Assert.AreEqual(string.Format(MensajePausada, cliente.NombreCompleto), ex.Message);
            }

            Assert.AreEqual(0, dalCobro.AltaVeces);
            Assert.AreEqual(0, dalCliente.RenovarVencimientoVeces);
            Assert.AreEqual(vencimientoAntes, cliente.FechaVencimiento);
        }

        [TestMethod]
        public void Cobro_ProcesarPagoFallido_ClientePausado_Rechaza()
        {
            LoginComoAdministrador();
            var dalCliente = new FakeClienteDAL();
            var dalCobro = new FakeCobroDAL();
            var cliente = ClientePausadoYVencido();

            try
            {
                CobroCon(dalCliente, dalCobro).Procesar("Test", cliente, BLL.Manejadores.DecisionCobro.PagoFallido,
                    BE.Builders.ModalidadCobro.Mensual);
                Assert.Fail("Debía rechazar el pago fallido de un cliente con la suscripción pausada.");
            }
            catch (BE.AppException ex)
            {
                Assert.AreEqual("err.bll.cobro.suscripcion_pausada", ex.Clave);
                Assert.AreEqual(string.Format(MensajePausada, cliente.NombreCompleto), ex.Message);
            }

            Assert.AreEqual(0, dalCobro.AltaVeces);
            Assert.AreEqual(0, dalCliente.ModificarVeces);
            Assert.IsNull(cliente.FechaLimiteGracia);
        }

        [TestMethod]
        public void Baja_LimpiaPlanVencimientoPausaYGracia()
        {
            var dalCliente = new FakeClienteDAL();
            var dalRenovacion = new FakeRenovacionDAL();
            var handler = new BLL.Manejadores.BajaSuscripcionHandler(dalCliente, dalRenovacion, new FakePrendaDAL());
            var cliente = ClientePausadoYVencido();
            cliente.FechaLimiteGracia = DateTime.Today.AddDays(2);

            var resultado = handler.Procesar(new BLL.Manejadores.ContextoRenovacion
            {
                Cliente = cliente,
                Decision = BLL.Manejadores.DecisionRenovacion.Baja,
                Actor = "vendedor1"
            });

            Assert.AreEqual(BE.EstadoRenovacion.Baja, resultado.Estado);
            Assert.AreEqual(1, dalCliente.ModificarVeces);
            var guardado = dalCliente.UltimoModificado;
            Assert.AreSame(cliente, guardado);
            Assert.IsNull(guardado.IdPlan);
            Assert.IsNull(guardado.NombrePlan);
            Assert.IsNull(guardado.FechaVencimiento);
            Assert.IsNull(guardado.FechaPausaHasta);
            Assert.IsNull(guardado.FechaLimiteGracia);
            Assert.IsFalse(guardado.EstaPausada);
            Assert.IsFalse(guardado.EstaEnGracia);
            Assert.AreEqual(1, dalRenovacion.AltaVeces);
        }
    }
}
