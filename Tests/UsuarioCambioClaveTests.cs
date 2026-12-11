using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    /// <summary>
    /// Cambio de clave OBLIGATORIO (#2 de la auditoría). Cubre las reglas de rechazo de
    /// BLL.Usuario.CambiarClavePropia, que se evalúan ANTES de tocar la BD (DAL/bitácora):
    /// requiere sesión, exige una clave que cumpla los requisitos y que difiera de la actual.
    /// El camino feliz (persiste + baja el flag + escribe bitácora) es integración con BD.
    /// </summary>
    [TestClass]
    public class UsuarioCambioClaveTests
    {
        // MSTest v1 no trae Assert.ThrowsException: acepta T o un derivado y lo devuelve.
        private static T Lanza<T>(System.Action accion) where T : System.Exception
        {
            try { accion(); }
            catch (T ex) { return ex; }
            Assert.Fail("Se esperaba una excepción " + typeof(T).Name + ".");
            return null;
        }

        [TestInitialize] public void Setup()   => SessionManager.Logout();
        [TestCleanup]    public void Cleanup() => SessionManager.Logout();

        private static void LoginCon(string claveActualPlano)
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

        [TestMethod]
        public void CambiarClavePropia_SinSesion_LanzaSesionException()
        {
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            try
            {
                bll.CambiarClavePropia("Test", "NuevaClave1!");
                Assert.Fail("Debía exigir sesión iniciada.");
            }
            catch (BE.SesionException ex)
            {
                Assert.AreEqual("err.seg.sesion_no_iniciada", ex.Clave);
            }
            Assert.AreEqual(0, fake.CambiarClaveVeces, "Sin sesión no debe tocar el DAL.");
        }

        [TestMethod]
        public void CambiarClavePropia_ClaveCorta_LanzaClaveCorta_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            try
            {
                bll.CambiarClavePropia("Test", "abc");   // menos de 8 caracteres
                Assert.Fail("Debía rechazar una clave débil.");
            }
            catch (BE.AppException ex)
            {
                // Encriptador.ValidarContrasena chequea longitud antes que número/especial:
                // con menos de 8 caracteres la clave devuelta es siempre clave_corta.
                Assert.AreEqual("err.bll.usuario.clave_corta", ex.Clave);
            }
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }

        [TestMethod]
        public void CambiarClavePropia_ClaveSinNumero_LanzaClaveSinNumero_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            try
            {
                bll.CambiarClavePropia("Test", "SinNumeroNiEspecial");   // 8+ caracteres, sin dígito ni especial
                Assert.Fail("Debía rechazar una clave sin número.");
            }
            catch (BE.AppException ex)
            {
                Assert.AreEqual("err.bll.usuario.clave_sinnumero", ex.Clave);
            }
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }

        [TestMethod]
        public void CambiarClavePropia_ClaveSinEspecial_LanzaClaveSinEspecial_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            try
            {
                bll.CambiarClavePropia("Test", "ConNumero123");   // 8+ caracteres y dígito, sin especial
                Assert.Fail("Debía rechazar una clave sin caracter especial.");
            }
            catch (BE.AppException ex)
            {
                Assert.AreEqual("err.bll.usuario.clave_sinespecial", ex.Clave);
            }
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }

        [TestMethod]
        public void CambiarClavePropia_IgualALaActual_LanzaClaveIgual_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            try
            {
                bll.CambiarClavePropia("Test", "Actual1!");  // misma que la actual
                Assert.Fail("Debía rechazar reutilizar la clave actual.");
            }
            catch (BE.AppException ex)
            {
                Assert.AreEqual("err.bll.usuario.clave_igual_actual", ex.Clave);
            }
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }

        // ── CU17-SIS: cambio VOLUNTARIO (pide la contraseña actual) ──────────────

        [TestMethod]
        public void CambioVoluntario_ClaveActualIncorrecta_Rechaza_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            var ex = Lanza<BE.AppException>(() => bll.CambiarClavePropia("Test", "Otra9!xx", "NuevaClave1!"));
            Assert.AreEqual("err.bll.usuario.clave_actual_incorrecta", ex.Clave);
            Assert.AreEqual("La contraseña actual no es correcta.", ex.Message);
            Assert.AreEqual(0, fake.CambiarClaveVeces, "Con la clave actual incorrecta no cambia nada.");
        }

        [TestMethod]
        public void CambioVoluntario_NuevaIgualALaActual_Rechaza_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            var ex = Lanza<BE.AppException>(() => bll.CambiarClavePropia("Test", "Actual1!", "Actual1!"));
            Assert.AreEqual("err.bll.usuario.clave_igual_actual", ex.Clave);
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }

        [TestMethod]
        public void CambioVoluntario_PoliticaNoCumplida_Rechaza_SinTocarDAL()
        {
            LoginCon("Actual1!");
            var fake = new FakeUsuarioDAL();
            var bll  = new BLL.Usuario(fake);
            var ex = Lanza<BE.AppException>(() => bll.CambiarClavePropia("Test", "Actual1!", "ConNumero123"));
            Assert.AreEqual("err.bll.usuario.clave_sinespecial", ex.Clave);
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }

        [TestMethod]
        public void CambioVoluntario_SinSesion_LanzaSesionException()
        {
            var fake = new FakeUsuarioDAL();
            Lanza<BE.SesionException>(() => new BLL.Usuario(fake).CambiarClavePropia("Test", "Actual1!", "NuevaClave1!"));
            Assert.AreEqual(0, fake.CambiarClaveVeces);
        }
    }
}
