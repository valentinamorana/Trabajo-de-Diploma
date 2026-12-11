using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Servicios.Serializacion;
using Tests.Fakes;

namespace Tests
{
    /// <summary>
    /// A03 Serialización de una entidad de negocio (CU19-SIS Exportar clientes a XML): BLL.Cliente.Exportar
    /// arma BE.LibroClientes y lo guarda con FabricaSerializadores (XML o JSON según la extensión).
    /// Cubre la ida y vuelta en los dos formatos, que no viajen los datos de JOIN ni los calculados,
    /// el rechazo de un archivo con una versión de formato mayor y los errores de entrada.
    /// Sin base de datos: FakeClienteDAL y carpeta temporal.
    /// </summary>
    [TestClass]
    public class ClienteSerializacionTests
    {
        private string _carpeta;

        [TestInitialize]
        public void Setup()
        {
            SessionManager.Logout();
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
            _carpeta = Path.Combine(Path.GetTempPath(), "wf_clientes_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_carpeta);
        }

        [TestCleanup]
        public void Cleanup()
        {
            SessionManager.Logout();
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
            try { Directory.Delete(_carpeta, true); } catch { }
        }

        private static void LoginComoAdministrador()
            => SessionManager.Login(new BE.Usuario { Id = 1, Username = "admin", Perfil = "Administrador", Rol = "Administrador" });

        private static BLL.Cliente Crear() => new BLL.Cliente(new FakeClienteDAL());

        private string Ruta(string nombre) => Path.Combine(_carpeta, nombre);

        private static BE.Cliente Cliente(int id, string nombre) => new BE.Cliente
        {
            // Datos propios y persistidos: viajan.
            IdCliente        = id,
            Nombre           = nombre,
            Apellido         = "Gómez",
            DNI              = "3011122" + id,
            Email            = nombre.ToLowerInvariant() + "@mail.com",
            FechaAlta        = new DateTime(2026, 3, 1, 10, 30, 0),
            FechaNacimiento  = new DateTime(1990, 5, 20),
            IdPlan           = 2,
            FechaVencimiento = new DateTime(2026, 12, 31),
            FechaPausaHasta  = new DateTime(2026, 11, 15),
            // De JOIN o internos de la cuenta: NO viajan.
            NombrePlan               = "PLAN-DE-JOIN",
            MetodoPago               = "MEDIO-DE-JOIN",
            ClaveTraduccionMedioPago = "CLAVE-DE-JOIN",
            NombrePlanSiguiente      = "SIGUIENTE-DE-JOIN",
            StockUtilizado           = 7,
            LimitePrendas            = 9,
            PrecioPlan               = 12345.67m,
            DescuentoProximoCobro    = 999m,
            IdClienteReferente       = 77,
            BeneficioReferidoOtorgado = true
        };

        private static readonly string[] Excluidos =
        {
            "NombrePlan", "MetodoPago", "ClaveTraduccionMedioPago", "NombrePlanSiguiente", "StockUtilizado",
            "LimitePrendas", "PrecioPlan", "DescuentoProximoCobro", "IdClienteReferente", "BeneficioReferidoOtorgado",
            "NombreCompleto", "SuscripcionVigente", "EstaPausada",
            "PLAN-DE-JOIN", "MEDIO-DE-JOIN", "CLAVE-DE-JOIN", "SIGUIENTE-DE-JOIN", "12345"
        };

        private void IdaYVuelta(string archivo, string formatoEsperado)
        {
            LoginComoAdministrador();
            string ruta = Ruta(archivo);
            var originales = new List<BE.Cliente> { Cliente(1, "Ana"), Cliente(2, "Bruno") };

            string formato = Crear().Exportar("Clientes", originales, ruta);

            Assert.AreEqual(formatoEsperado, formato);
            BE.LibroClientes leido = FabricaSerializadores.Crear<BE.LibroClientes>(ruta).LeerArchivo(ruta);
            Assert.AreEqual(BE.LibroClientes.FormatoActual, leido.Version);
            Assert.AreEqual("admin", leido.ExportadoPor);
            Assert.AreEqual(Environment.MachineName, leido.Equipo);
            Assert.AreEqual(2, leido.Clientes.Count);
            for (int i = 0; i < originales.Count; i++)
            {
                BE.Cliente o = originales[i], l = leido.Clientes[i];
                Assert.AreEqual(o.IdCliente, l.IdCliente);
                Assert.AreEqual(o.Nombre, l.Nombre);
                Assert.AreEqual(o.Apellido, l.Apellido);
                Assert.AreEqual(o.DNI, l.DNI);
                Assert.AreEqual(o.Email, l.Email);
                Assert.AreEqual(o.FechaAlta, l.FechaAlta);
                Assert.AreEqual(o.FechaNacimiento, l.FechaNacimiento);
                Assert.AreEqual(o.IdPlan, l.IdPlan);
                Assert.AreEqual(o.FechaVencimiento, l.FechaVencimiento);
                Assert.AreEqual(o.FechaPausaHasta, l.FechaPausaHasta);
                // Lo excluido vuelve vacío.
                Assert.IsNull(l.NombrePlan);
                Assert.IsNull(l.MetodoPago);
                Assert.AreEqual(0, l.StockUtilizado);
                Assert.AreEqual(0m, l.PrecioPlan);
                Assert.IsNull(l.IdClienteReferente);
            }
            string texto = File.ReadAllText(ruta);
            foreach (string x in Excluidos)
                Assert.IsFalse(texto.Contains(x), $"El archivo {formatoEsperado} no debería contener '{x}'.");
        }

        [TestMethod]
        public void Exportar_Xml_IdaYVuelta_SoloDatosPropios() => IdaYVuelta("clientes.xml", FabricaSerializadores.FormatoXml);

        [TestMethod]
        public void Exportar_Json_IdaYVuelta_SoloDatosPropios() => IdaYVuelta("clientes.json", FabricaSerializadores.FormatoJson);

        [TestMethod]
        public void Exportar_Xml_RaizYAtributoDeVersion()
        {
            LoginComoAdministrador();
            string ruta = Ruta("clientes.xml");
            Crear().Exportar("Clientes", new List<BE.Cliente> { Cliente(1, "Ana") }, ruta);
            string texto = File.ReadAllText(ruta);
            StringAssert.Contains(texto, "<ClientesWardrobeFlow");
            StringAssert.Contains(texto, "version=\"1\"");
            StringAssert.Contains(texto, "<Cliente>");
        }

        [TestMethod]
        public void ArchivoConVersionMayor_SeRechaza()
        {
            foreach (string archivo in new[] { "nuevo.xml", "nuevo.json" })
            {
                string ruta = Ruta(archivo);
                var serializador = FabricaSerializadores.Crear<BE.LibroClientes>(ruta);
                serializador.GuardarArchivo(new BE.LibroClientes
                {
                    Version = BE.LibroClientes.FormatoActual + 1,
                    Equipo = "OTRA-PC",
                    FechaExportacion = DateTime.Now,
                    ExportadoPor = "admin",
                    Clientes = { Cliente(1, "Ana") }
                }, ruta);

                BE.LibroClientes leido = serializador.LeerArchivo(ruta);
                var ex = Capturar(() => SerializadorAbstracto.ExigirVersionFormato(leido.Version, BE.LibroClientes.FormatoActual));
                Assert.IsNotNull(ex, archivo);
                Assert.AreEqual("err.serial.version_nueva", ex.Clave, archivo);
            }
        }

        [TestMethod]
        public void Exportar_SinClientes_Rechaza()
        {
            LoginComoAdministrador();
            var ex = Capturar(() => Crear().Exportar("Clientes", new List<BE.Cliente>(), Ruta("vacio.xml")));
            Assert.AreEqual("err.bll.cliente.exportar.sin_datos", ex?.Clave);
            Assert.IsFalse(File.Exists(Ruta("vacio.xml")));
        }

        [TestMethod]
        public void Exportar_ExtensionNoAdmitida_Rechaza()
        {
            LoginComoAdministrador();
            var ex = Capturar(() => Crear().Exportar("Clientes", new List<BE.Cliente> { Cliente(1, "Ana") }, Ruta("clientes.txt")));
            Assert.AreEqual("err.serial.extension", ex?.Clave);
        }

        [TestMethod]
        public void Exportar_SinSesion_Rechaza()
        {
            var ex = Capturar(() => Crear().Exportar("Clientes", new List<BE.Cliente> { Cliente(1, "Ana") }, Ruta("clientes.xml")));
            Assert.AreEqual("err.bll.sesion_expirada", ex?.Clave);
        }

        [TestMethod]
        public void Exportar_RegistraEnBitacora()
        {
            LoginComoAdministrador();
            int antes = ConfiguracionTests.Bitacora.Registros.Count;
            Crear().Exportar("Clientes", new List<BE.Cliente> { Cliente(1, "Ana"), Cliente(2, "Bruno") }, Ruta("clientes.xml"));
            var nuevos = ConfiguracionTests.Bitacora.Registros.Skip(antes).ToList();
            Assert.IsTrue(nuevos.Any(r => r.Actividad.StartsWith("Exportar clientes a XML: 2 cliente(s)")
                                       && r.Criticidad == BE.Criticidad.Baja),
                "No se registró «Exportar clientes» en la bitácora.");
        }

        private static BE.AppException Capturar(Action accion)
        {
            try { accion(); return null; }
            catch (BE.AppException ex) { return ex; }
        }
    }
}
