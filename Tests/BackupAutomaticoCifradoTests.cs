using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    /// <summary>
    /// T07, backups automáticos cifrados con la clave del equipo (Seguridad.ClaveEquipo, DPAPI
    /// LocalMachine): ida y vuelta sin contraseña, archivo alterado (HMAC inválido), falta de la clave
    /// y clave ilegible (no se regenera). La carpeta de las claves se redirige a una temporal para no
    /// tocar la del equipo. Sin SQL Server: el DAL de backup es <see cref="FakeBackupDAL"/>.
    /// </summary>
    [TestClass]
    public class BackupAutomaticoCifradoTests
    {
        // MSTest v1 no trae Assert.ThrowsException: acepta T o un derivado y lo devuelve.
        private static T Lanza<T>(System.Action accion) where T : System.Exception
        {
            try { accion(); }
            catch (T ex) { return ex; }
            Assert.Fail("Se esperaba una excepción " + typeof(T).Name + ".");
            return null;
        }

        private string _dir;
        private string _carpetaClaves;

        [TestInitialize]
        public void Preparar()
        {
            _dir = Path.Combine(Path.GetTempPath(), "WF_BackupAutoTests_" + Guid.NewGuid().ToString("N"));
            _carpetaClaves = Path.Combine(_dir, "claves");
            Directory.CreateDirectory(_dir);
            ClaveEquipo.Carpeta = _carpetaClaves;
            ClaveEquipo.LimpiarCache();
            SessionManager.Logout();
        }

        [TestCleanup]
        public void Limpiar()
        {
            SessionManager.Logout();
            BLL.PermisosAccion.LimpiarCacheVigencia();
            ClaveEquipo.Carpeta = ClaveEquipo.CarpetaPorDefecto;
            ClaveEquipo.LimpiarCache();
            try { Directory.Delete(_dir, true); } catch { }
        }

        private string Ruta(string nombre) => Path.Combine(_dir, nombre);

        private static void IniciarSesionAdmin()
        {
            SessionManager.Login(new BE.Usuario { Id = 1, Username = "admin", Perfil = "Administrador", Rol = "Administrador" });
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
        }

        private string CrearPlano(int largo = 100_000)
        {
            var datos = new byte[largo];
            new Random(7).NextBytes(datos);
            string ruta = Ruta("plano.bak");
            File.WriteAllBytes(ruta, datos);
            return ruta;
        }

        // Un auto_<día>.wfbak como el que deja BLL.Backup al iniciar sesión.
        private string CrearAutomatico(string plano)
        {
            string ruta = Ruta(BLL.Backup.NombreArchivoAutomatico(new DateTime(2026, 12, 7)));   // lunes
            CifradorArchivos.CifrarConClaveEquipo(plano, ruta, ClaveEquipo.Obtener(ClaveEquipo.BackupAutomatico));
            return ruta;
        }

        [TestMethod]
        public void NombreAutomatico_EsWfbak()
        {
            Assert.AreEqual("auto_lunes.wfbak", BLL.Backup.NombreArchivoAutomatico(new DateTime(2026, 12, 7)));
        }

        [TestMethod]
        public void IdaYVuelta_SeRestauraSinContrasena()
        {
            IniciarSesionAdmin();
            string plano = CrearPlano();
            string auto = CrearAutomatico(plano);

            Assert.IsTrue(CifradorArchivos.UsaClaveEquipo(auto), "Cabecera WFBK versión 3.");
            Assert.IsFalse(BLL.Backup.RequiereContrasena(auto), "El automático no pide contraseña.");
            CollectionAssert.AreNotEqual(File.ReadAllBytes(plano), File.ReadAllBytes(auto));

            var fake = new FakeBackupDAL();
            new BLL.Backup(fake).RestaurarBackup("Test", auto, null);

            Assert.AreEqual(1, fake.VecesRestaurado);
            CollectionAssert.AreEqual(File.ReadAllBytes(plano), fake.ContenidoRestaurado);
            Assert.IsTrue(File.Exists(ClaveEquipo.Ruta(ClaveEquipo.BackupAutomatico)), "La clave quedó en la carpeta del equipo.");
        }

        [TestMethod]
        public void BackupManual_SiguePidiendoContrasena()
        {
            string plano = CrearPlano(5_000);
            string manual = Ruta("WardrobeFlow_Backup_20261207120000_admin.wfbak");
            CifradorArchivos.Cifrar(plano, manual, "Clave-1!x");
            Assert.IsFalse(CifradorArchivos.UsaClaveEquipo(manual));
            Assert.IsTrue(BLL.Backup.RequiereContrasena(manual));
        }

        [TestMethod]
        public void ArchivoAlterado_HmacInvalido_NoSeRestaura()
        {
            IniciarSesionAdmin();
            string auto = CrearAutomatico(CrearPlano());
            byte[] bytes = File.ReadAllBytes(auto);
            bytes[53 + 500] ^= 0xFF;   // un byte del ciphertext, después de la cabecera de 53
            File.WriteAllBytes(auto, bytes);
            var fake = new FakeBackupDAL();

            var ex = Lanza<BE.AppException>(() => new BLL.Backup(fake).RestaurarBackup("Test", auto, null));

            Assert.AreEqual("err.bll.backup.alterado", ex.Clave);
            Assert.AreEqual(0, fake.VecesRestaurado, "Un automático alterado no llega al DAL.");
        }

        [TestMethod]
        public void FaltaLaClave_NoSeRestauraNiSeCreaOtra()
        {
            IniciarSesionAdmin();
            string auto = CrearAutomatico(CrearPlano());
            File.Delete(ClaveEquipo.Ruta(ClaveEquipo.BackupAutomatico));
            ClaveEquipo.LimpiarCache();
            var fake = new FakeBackupDAL();

            var ex = Lanza<BE.AppException>(() => new BLL.Backup(fake).RestaurarBackup("Test", auto, null));

            Assert.AreEqual("err.bll.backup.sin_clave_equipo", ex.Clave);
            Assert.AreEqual(0, fake.VecesRestaurado);
            Assert.IsFalse(ClaveEquipo.Existe(ClaveEquipo.BackupAutomatico), "Restaurar nunca crea una clave nueva.");
        }

        [TestMethod]
        public void ClaveDeOtroEquipo_DaMensajeClaro()
        {
            IniciarSesionAdmin();
            string plano = CrearPlano(5_000);
            string auto = Ruta("auto_martes.wfbak");
            var otra = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(otra);
            CifradorArchivos.CifrarConClaveEquipo(plano, auto, otra);
            ClaveEquipo.Obtener(ClaveEquipo.BackupAutomatico);   // la de "este" equipo es otra

            var ex = Lanza<BE.AppException>(() => new BLL.Backup(new FakeBackupDAL()).RestaurarBackup("Test", auto, null));
            Assert.AreEqual("err.bll.backup.otro_equipo", ex.Clave);
        }

        [TestMethod]
        public void ClaveIlegible_LanzaErrorClaro_YNoLaRegenera()
        {
            Directory.CreateDirectory(_carpetaClaves);
            string ruta = ClaveEquipo.Ruta(ClaveEquipo.BackupAutomatico);
            byte[] basura = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            File.WriteAllBytes(ruta, basura);

            var ex = Lanza<ClaveEquipoException>(() => ClaveEquipo.Obtener(ClaveEquipo.BackupAutomatico));
            StringAssert.Contains(ex.Message, "no se puede descifrar");
            CollectionAssert.AreEqual(basura, File.ReadAllBytes(ruta), "El archivo de la clave no se toca.");
        }

        [TestMethod]
        public void Obtener_DevuelveSiempreLaMismaClave_YElArchivoNoEsLaClaveEnClaro()
        {
            byte[] a = ClaveEquipo.Obtener(ClaveEquipo.BackupAutomatico);
            ClaveEquipo.LimpiarCache();
            byte[] b = ClaveEquipo.Obtener(ClaveEquipo.BackupAutomatico);
            Assert.AreEqual(32, a.Length);
            CollectionAssert.AreEqual(a, b, "Se lee la misma clave (no se regenera).");
            CollectionAssert.AreNotEqual(a, File.ReadAllBytes(ClaveEquipo.Ruta(ClaveEquipo.BackupAutomatico)), "Guardada con DPAPI.");
        }
    }
}
