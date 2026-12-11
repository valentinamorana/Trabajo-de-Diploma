using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    [TestClass]
    public class CorreccionesUsuariosTests
    {
        private Func<bool> _verificadorOriginal;

        [TestInitialize]
        public void Setup()
        {
            SessionManager.Logout();
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
            _verificadorOriginal = BLL.Configuracion.VerificadorIntegridadUsuarios;
        }

        [TestCleanup]
        public void Cleanup()
        {
            BLL.Configuracion.VerificadorIntegridadUsuarios = _verificadorOriginal;
            SessionManager.Logout();
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
        }

        private static BE.AppException Capturar(Action accion)
        {
            try { accion(); return null; }
            catch (BE.AppException ex) { return ex; }
        }

        [TestMethod]
        public void GuardarUsuario_SoloDatosAdministrativos_GuardaSinPreguntarRol()
        {
            bool rolDistinto = GUI.Usuarios.RolDistinto("Vendedor", "Vendedor");
            Assert.IsFalse(rolDistinto, "Mismo rol: no hay cambio de rol que confirmar.");
            Assert.IsFalse(GUI.Usuarios.DebeCambiarRol(rolDistinto, false));

            var r = GUI.Usuarios.ResolverGuardado(true, rolDistinto, false);
            Assert.AreEqual("msg.adminusr.guardado", r.Clave);
            Assert.IsFalse(r.EsError);
            Assert.IsTrue(r.Recargar);
        }

        [TestMethod]
        public void GuardarUsuario_SoloRolConfirmado_CambiaElRol()
        {
            bool rolDistinto = GUI.Usuarios.RolDistinto("Cajero", "Vendedor");
            Assert.IsTrue(rolDistinto);
            Assert.IsTrue(GUI.Usuarios.DebeCambiarRol(rolDistinto, true));

            var r = GUI.Usuarios.ResolverGuardado(false, rolDistinto, true);
            Assert.AreEqual("msg.adminusr.guardado", r.Clave);
            Assert.IsFalse(r.EsError);
            Assert.IsTrue(r.Recargar);
        }

        [TestMethod]
        public void GuardarUsuario_SoloRolNoConfirmado_NoCambiaNadaYAvisaQueElRolNoCambio()
        {
            Assert.IsFalse(GUI.Usuarios.DebeCambiarRol(true, false), "Sin confirmación no se cambia el rol.");

            var r = GUI.Usuarios.ResolverGuardado(false, true, false);
            Assert.AreEqual("msg.adminusr.rolnocambiado", r.Clave);
            StringAssert.Contains(r.TextoEs, "el rol no se cambió");
            Assert.IsTrue(r.EsError, "No se guardó nada: se informa como la falta de cambios.");
            Assert.IsTrue(r.Recargar, "Se recarga para que el combo vuelva a mostrar el rol vigente.");
        }

        [TestMethod]
        public void GuardarUsuario_DatosYRolConfirmado_GuardaAmbos()
        {
            Assert.IsTrue(GUI.Usuarios.DebeCambiarRol(true, true));

            var r = GUI.Usuarios.ResolverGuardado(true, true, true);
            Assert.AreEqual("msg.adminusr.guardado", r.Clave);
            Assert.IsFalse(r.EsError);
            Assert.IsTrue(r.Recargar);
        }

        [TestMethod]
        public void GuardarUsuario_DatosYRolNoConfirmado_GuardaSoloLosDatosYAvisaQueElRolNoCambio()
        {
            Assert.IsFalse(GUI.Usuarios.DebeCambiarRol(true, false));

            var r = GUI.Usuarios.ResolverGuardado(true, true, false);
            Assert.AreEqual("msg.adminusr.guardado_rolnocambiado", r.Clave);
            StringAssert.Contains(r.TextoEs, "Datos del usuario actualizados");
            StringAssert.Contains(r.TextoEs, "El rol no se cambió");
            Assert.IsFalse(r.EsError, "Los datos administrativos sí se guardaron.");
            Assert.IsTrue(r.Recargar, "Se recarga para que el combo vuelva a mostrar el rol vigente.");
        }

        [TestMethod]
        public void GuardarUsuario_SinCambios_InformaQueNoHayCambiosSinRecargar()
        {
            Assert.IsFalse(GUI.Usuarios.DebeCambiarRol(false, false));

            var r = GUI.Usuarios.ResolverGuardado(false, false, false);
            Assert.AreEqual("err.bll.usuario.sin_cambios", r.Clave);
            Assert.IsTrue(r.EsError);
            Assert.IsFalse(r.Recargar);
        }

        [TestMethod]
        public void GuardarUsuario_ComboVacioMismoRolOUsuarioDesconocido_NoEsCambioDeRol()
        {
            Assert.IsFalse(GUI.Usuarios.RolDistinto(null, "Vendedor"));
            Assert.IsFalse(GUI.Usuarios.RolDistinto("  ", "Vendedor"));
            Assert.IsFalse(GUI.Usuarios.RolDistinto("vendedor", "Vendedor"), "La comparación ignora mayúsculas.");
            Assert.IsFalse(GUI.Usuarios.RolDistinto("Cajero", null));
        }

        private static void LoginObligatorio(string claveActualPlano)
        {
            SessionManager.Login(new BE.Usuario
            {
                Id                  = 5,
                Username            = "tester",
                Perfil              = "Auditor",
                Contraseña          = Encriptador.Hash(claveActualPlano),
                RequiereCambioClave = true
            });
        }

        private static (BLL.Usuario Bll, FakeUsuarioDAL Dal, List<BE.VersionUsuario> Versiones) UsuarioConHistorial(string claveActualPlano)
        {
            var dal = new FakeUsuarioDAL();
            dal.Usuarios.Add(new BE.Usuario
            {
                Id = 5, Username = "tester", Perfil = "Auditor", Nombre = "Tes", Apellido = "Ter",
                Email = "tester@x.com", Contraseña = Encriptador.Hash(claveActualPlano), RequiereCambioClave = true
            });
            var versiones = new List<BE.VersionUsuario>();
            var bll = new BLL.Usuario(dal);
            bll.versionUsuario = new BLL.VersionUsuario(dal,
                id => null,
                (id, m) => versiones.Add((BE.VersionUsuario)m),
                id => new List<BE.VersionUsuario>(versiones));
            return (bll, dal, versiones);
        }

        [TestMethod]
        public void CambioClaveObligatorio_GrabaUnaVersionSinLaClave()
        {
            LoginObligatorio("Actual1!");
            var (bll, dal, versiones) = UsuarioConHistorial("Actual1!");
            string hashAnterior = dal.Usuarios[0].Contraseña;

            bll.CambiarClavePropia("Test", "NuevaClave1!");

            Assert.AreEqual(1, dal.CambiarClaveVeces, "La clave se cambió.");
            Assert.AreEqual(1, versiones.Count, "El cambio obligatorio deja una versión en el historial.");
            var v = versiones[0];
            Assert.AreEqual(5, v.IdUsuario);
            Assert.AreEqual("tester", v.Actor);
            Assert.AreEqual(BLL.Usuario.DetalleCambioClavePropia, v.Detalle);
            Assert.IsTrue(string.IsNullOrEmpty(v.ClaveSnapshot), "La versión no guarda la clave.");

            var textos = typeof(BE.VersionUsuario).GetProperties()
                .Where(p => p.PropertyType == typeof(string) && p.CanRead)
                .Select(p => (string)p.GetValue(v) ?? "")
                .ToList();
            foreach (var t in textos)
            {
                Assert.IsFalse(t.Contains("NuevaClave1!"), "La versión no contiene la clave nueva en texto plano.");
                Assert.IsFalse(t.Contains("Actual1!"), "La versión no contiene la clave anterior en texto plano.");
                Assert.IsFalse(t.Contains(dal.CambiarClaveHash), "La versión no contiene el hash nuevo.");
                Assert.IsFalse(t.Contains(hashAnterior), "La versión no contiene el hash anterior.");
            }
        }

        [TestMethod]
        public void CambioClaveObligatorio_Rechazado_NoGrabaVersion()
        {
            LoginObligatorio("Actual1!");
            var (bll, dal, versiones) = UsuarioConHistorial("Actual1!");

            var ex = Capturar(() => bll.CambiarClavePropia("Test", "Actual1!"));

            Assert.AreEqual("err.bll.usuario.clave_igual_actual", ex?.Clave);
            Assert.AreEqual(0, versiones.Count);
            Assert.AreEqual(0, dal.CambiarClaveVeces);
        }

        private static void LoginComo(string perfil)
            => SessionManager.Login(new BE.Usuario { Id = 1, Username = "admin", Perfil = perfil, Rol = perfil });

        private static FakeUsuarioDAL DalConUsuario()
        {
            var dal = new FakeUsuarioDAL();
            dal.Usuarios.Add(new BE.Usuario { Id = 5, Username = "ana.nueva", Nombre = "Ana", Apellido = "Pérez", Email = "nueva@x.com" });
            return dal;
        }

        private static BE.VersionUsuario Version10() => new BE.VersionUsuario
        {
            Id = 10, IdUsuario = 5, UsernameSnapshot = "ana",
            NombreSnapshot = "Ana", ApellidoSnapshot = "Pérez", EmailSnapshot = "vieja@x.com"
        };

        private static BLL.VersionUsuario VersionesCon(FakeUsuarioDAL dal, List<BE.VersionUsuario> guardadas)
        {
            var v10 = Version10();
            return new BLL.VersionUsuario(dal,
                id => id == 10 ? v10 : null,
                (id, m) => guardadas.Add((BE.VersionUsuario)m),
                id => new List<BE.VersionUsuario> { v10 },
                BLL.Configuracion.AsegurarIntegridadUsuarios);
        }

        [TestMethod]
        public void RestaurarVersion_IntegridadDeUsuariosRota_SeRechazaSinRestaurar()
        {
            LoginComo("Administrador");
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => false;
            var dal = DalConUsuario();
            var guardadas = new List<BE.VersionUsuario>();

            var ex = Capturar(() => VersionesCon(dal, guardadas).RestaurarVersion("Test", 10));

            Assert.AreEqual("err.bll.integridad.revisar", ex?.Clave);
            Assert.AreEqual(0, dal.RestaurarVersionVeces, "Con la integridad rota no se restaura.");
            Assert.AreEqual(0, guardadas.Count, "Tampoco se graba una versión nueva.");
            Assert.AreEqual("ana.nueva", dal.Usuarios[0].Username);
        }

        [TestMethod]
        public void RestaurarVersionImportada_IntegridadDeUsuariosRota_SeRechazaSinRestaurar()
        {
            LoginComo("Administrador");
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => false;
            var dal = DalConUsuario();
            var guardadas = new List<BE.VersionUsuario>();
            var archivo = new BE.HistorialUsuarioXml
            {
                Version          = BE.HistorialUsuarioXml.FormatoActual,
                Equipo           = "PC",
                FechaExportacion = DateTime.Now,
                ExportadoPor     = "admin",
                IdUsuario        = 5,
                Username         = "ana.nueva",
                Versiones        = new List<BE.VersionUsuario> { Version10() }
            };

            var ex = Capturar(() => VersionesCon(dal, guardadas).RestaurarVersionImportada("Test", archivo, 10));

            Assert.AreEqual("err.bll.integridad.revisar", ex?.Clave);
            Assert.AreEqual(0, dal.RestaurarVersionVeces);
            Assert.AreEqual(0, guardadas.Count);
        }

        [TestMethod]
        public void RestaurarVersion_IntegridadDeUsuariosOk_VerificaYRestaura()
        {
            LoginComo("Administrador");
            int verificaciones = 0;
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => { verificaciones++; return true; };
            var dal = DalConUsuario();
            var guardadas = new List<BE.VersionUsuario>();

            VersionesCon(dal, guardadas).RestaurarVersion("Test", 10);

            Assert.AreEqual(1, verificaciones, "La restauración verifica la integridad de usuarios.");
            Assert.AreEqual(1, dal.RestaurarVersionVeces);
            Assert.AreEqual("ana", dal.Usuarios[0].Username);
        }

        [TestMethod]
        public void RestaurarVersion_NoAdministrador_RechazaAntesDeVerificarIntegridad()
        {
            LoginComo("Vendedor");
            int verificaciones = 0;
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => { verificaciones++; return false; };
            var dal = DalConUsuario();

            var ex = Capturar(() => VersionesCon(dal, new List<BE.VersionUsuario>()).RestaurarVersion("Test", 10));

            Assert.AreEqual("err.bll.version.sin_permiso", ex?.Clave);
            Assert.AreEqual(0, verificaciones);
        }

        [TestMethod]
        public void RestaurarVersion_ConstructorDeLaAplicacion_VerificaIntegridadDeUsuarios()
        {
            LoginComo("Administrador");
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => false;

            var ex = Capturar(() => new BLL.VersionUsuario().RestaurarVersion("Test", 10));

            Assert.AreEqual("err.bll.integridad.revisar", ex?.Clave,
                "La instancia que usa la aplicación verifica la integridad antes de leer la versión.");
        }

        [TestMethod]
        public void AsegurarIntegridadUsuarios_IntegridadRota_IndicaElDiagnosticoDeIntegridad()
        {
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => false;

            var ex = Capturar(BLL.Configuracion.AsegurarIntegridadUsuarios);

            Assert.IsNotNull(ex);
            Assert.AreEqual("err.bll.integridad.revisar", ex.Clave);
            StringAssert.Contains(ex.Message, "Use Administrar → Sistema → Diagnóstico de Integridad para revisarla y repararla antes de continuar.");
            Assert.IsFalse(ex.Message.Contains("Reinicie el sistema"), "Ya no indica reiniciar el sistema.");
        }

        [TestMethod]
        public void AsegurarIntegridadUsuarios_IntegridadOk_NoLanza()
        {
            BLL.Configuracion.VerificadorIntegridadUsuarios = () => true;
            Assert.IsNull(Capturar(BLL.Configuracion.AsegurarIntegridadUsuarios));
        }

        [TestMethod]
        public void ResumenDeEventos_LasFilasTienenAnchoPropio_YSeVenEnElPanel()
        {
            using (var panel = new System.Windows.Forms.FlowLayoutPanel { FlowDirection = System.Windows.Forms.FlowDirection.TopDown, Width = 400, Height = 200 })
            {
                var fila = GUI.DashboardForm.CrearMiniStatRow("Sistema (30d)", "12", System.Drawing.Color.Black);
                panel.Controls.Add(fila);
                panel.PerformLayout();
                Assert.AreEqual(System.Windows.Forms.DockStyle.None, fila.Dock);
                Assert.IsTrue(fila.Width >= 200, "La fila tiene que conservar su ancho para que se vea.");
            }
        }

        [TestMethod]
        public void SelectoresDeFecha_UsanSiempreDiaMesAnio_SinDependerDeWindows()
        {
            string raiz = AppDomain.CurrentDomain.BaseDirectory;
            while (raiz != null && !System.IO.File.Exists(System.IO.Path.Combine(raiz, "WardrobeFlow.slnx")))
                raiz = System.IO.Path.GetDirectoryName(raiz);
            if (raiz == null) Assert.Inconclusive("No se encontró la carpeta de la solución.");
            var cortos = new List<string>();
            foreach (var archivo in System.IO.Directory.GetFiles(System.IO.Path.Combine(raiz, "GUI"), "*.Designer.cs", System.IO.SearchOption.AllDirectories))
                foreach (var linea in System.IO.File.ReadAllLines(archivo))
                    if (linea.Contains("DateTimePickerFormat.Short") || linea.Contains("DateTimePickerFormat.Long"))
                        cortos.Add(System.IO.Path.GetFileName(archivo) + ": " + linea.Trim());
            Assert.AreEqual(0, cortos.Count, "Estos selectores toman el formato de Windows: " + string.Join(" | ", cortos));
        }
    }
}
