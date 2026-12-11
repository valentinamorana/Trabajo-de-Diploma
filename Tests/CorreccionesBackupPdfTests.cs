using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GUI.Exportacion;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    [TestClass]
    public class CorreccionesBackupPdfTests
    {
        private const string Clave = "Clave-de-backup-7!";
        private string _dir;

        [TestInitialize]
        public void Preparar()
        {
            _dir = Path.Combine(Path.GetTempPath(), "WF_CorreccionesBackupPdf_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            SessionManager.Logout();
        }

        [TestCleanup]
        public void Limpiar()
        {
            SessionManager.Logout();
            BLL.PermisosAccion.LimpiarCacheVigencia();
            try { Directory.Delete(_dir, true); } catch { }
        }

        private string Ruta(string nombre) => Path.Combine(_dir, nombre);

        private string CrearArchivo(string nombre, DateTime ultimaEscritura)
        {
            string ruta = Ruta(nombre);
            File.WriteAllBytes(ruta, new byte[] { (byte)'W', (byte)'F', (byte)'B', (byte)'K', 2, 0, 0, 0 });
            File.SetLastWriteTime(ruta, ultimaEscritura);
            return ruta;
        }

        private string CrearCifrado(string nombre)
        {
            string plano = Ruta("plano_" + Guid.NewGuid().ToString("N") + ".bak");
            var datos = new byte[5000];
            new Random(7).NextBytes(datos);
            File.WriteAllBytes(plano, datos);
            string cifrado = Ruta(nombre);
            CifradorArchivos.Cifrar(plano, cifrado, Clave);
            return cifrado;
        }

        private static void IniciarSesionAdmin()
        {
            SessionManager.Login(new BE.Usuario { Id = 1, Username = "admin", Perfil = "Administrador", Rol = "Administrador" });
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
        }

        private static T Lanza<T>(Action accion) where T : Exception
        {
            try { accion(); }
            catch (T ex) { return ex; }
            Assert.Fail("Se esperaba una excepción " + typeof(T).Name + ".");
            return null;
        }

        [TestMethod]
        public void FechaBackup_CifradoManual_SeTomaDelNombre()
        {
            string ruta = CrearArchivo("WardrobeFlow_Backup_20261201093000_admin.wfbak", new DateTime(2026, 12, 10, 18, 0, 0));
            var fake = new FakeBackupDAL { FechaBackupConfig = null };

            DateTime? fecha = new BLL.Backup(fake).ObtenerFechaBackup(ruta);

            Assert.AreEqual(new DateTime(2026, 12, 1, 9, 30, 0), fecha);
        }

        [TestMethod]
        public void FechaBackup_CifradoInicial_SeTomaDelNombre()
        {
            string ruta = CrearArchivo("WardrobeFlow_Inicial_20260315080510_valen_m.wfbak", new DateTime(2026, 12, 10, 18, 0, 0));

            Assert.AreEqual(new DateTime(2026, 3, 15, 8, 5, 10),
                BLL.Backup.FechaBackupCifrado(ruta, new DateTime(2026, 12, 11, 10, 0, 0)));
        }

        [TestMethod]
        public void FechaBackup_AutomaticoEscritoEseDia_UsaLaUltimaEscritura()
        {
            var escritura = new DateTime(2026, 12, 4, 21, 15, 30);
            Assert.AreEqual(DayOfWeek.Friday, escritura.DayOfWeek);
            string ruta = CrearArchivo("auto_viernes.wfbak", escritura);

            Assert.AreEqual(escritura, BLL.Backup.FechaBackupCifrado(ruta, new DateTime(2026, 12, 9, 15, 0, 0)));
        }

        [TestMethod]
        public void FechaBackup_AutomaticoConEscrituraDeOtroDia_UsaElUltimoDiaDelNombre()
        {
            var escritura = new DateTime(2026, 12, 7, 10, 0, 0);
            Assert.AreEqual(DayOfWeek.Monday, escritura.DayOfWeek);
            string ruta = CrearArchivo("auto_viernes.wfbak", escritura);

            var miercoles = new DateTime(2026, 12, 9, 15, 0, 0);
            Assert.AreEqual(DayOfWeek.Wednesday, miercoles.DayOfWeek);
            Assert.AreEqual(new DateTime(2026, 12, 4), BLL.Backup.FechaBackupCifrado(ruta, miercoles));

            var viernes = new DateTime(2026, 12, 11, 8, 0, 0);
            Assert.AreEqual(DayOfWeek.Friday, viernes.DayOfWeek);
            Assert.AreEqual(new DateTime(2026, 12, 4), BLL.Backup.FechaBackupCifrado(ruta, viernes),
                "El día del nombre se toma a partir de la escritura del archivo, no de hoy.");
        }

        [TestMethod]
        public void FechaBackup_AutomaticoQueTerminaPasadaLaMedianoche_UsaLaUltimaEscritura()
        {
            var escritura = new DateTime(2026, 12, 8, 0, 0, 30);
            Assert.AreEqual(DayOfWeek.Tuesday, escritura.DayOfWeek);
            string ruta = CrearArchivo("auto_lunes.wfbak", escritura);

            var lunesSiguiente = new DateTime(2026, 12, 14, 9, 0, 0);
            Assert.AreEqual(escritura, BLL.Backup.FechaBackupCifrado(ruta, lunesSiguiente));
        }

        [TestMethod]
        public void RestauracionFallida_EnElPanel_SeTraduceComoLasDemasActividadesDeBackup()
        {
            Assert.AreEqual(BE.ActividadesBitacora.RestauracionFallidaPrefijo, BLL.Backup.RestauracionFallidaPrefijo);
        }

        [TestMethod]
        public void RestaurarFallido_ContrasenaCorta_SoloSeOcultaEnElMotivoYLaEntradaQuedaLegible()
        {
            IniciarSesionAdmin();
            string ruta = CrearCifrado("WardrobeFlow_Backup_20261201093000_" + Guid.NewGuid().ToString("N") + ".wfbak");
            var fake = new FakeBackupDAL();
            int antes = ConfiguracionTests.Bitacora.Registros.Count;

            Lanza<BE.AppException>(() => new BLL.Backup(fake).RestaurarBackup("Test", ruta, "a"));

            var fallos = FallosRegistrados(antes, ruta);
            Assert.AreEqual(1, fallos.Count, "El prefijo y el nombre del archivo no se tocan al ocultar la contraseña.");
            StringAssert.StartsWith(fallos[0].Actividad, BLL.Backup.RestauracionFallidaPrefijo + "'" + Path.GetFileName(ruta) + "'");
        }

        [TestMethod]
        public void FechaBackup_AutomaticoEnMayusculas_SeReconoceElDia()
        {
            var escritura = new DateTime(2026, 12, 5, 7, 45, 0);
            Assert.AreEqual(DayOfWeek.Saturday, escritura.DayOfWeek);
            string ruta = CrearArchivo("AUTO_SABADO.wfbak", escritura);

            Assert.AreEqual(escritura, BLL.Backup.FechaBackupCifrado(ruta, new DateTime(2026, 12, 9, 15, 0, 0)));
        }

        [TestMethod]
        public void FechaBackup_CifradoSinFechaEnElNombre_UsaLaUltimaEscritura()
        {
            var escritura = new DateTime(2026, 11, 20, 8, 0, 0);
            string ruta = CrearArchivo("copia_externa.wfbak", escritura);
            var fake = new FakeBackupDAL { FechaBackupConfig = null };

            Assert.AreEqual(escritura, new BLL.Backup(fake).ObtenerFechaBackup(ruta));
        }

        [TestMethod]
        public void FechaBackup_BakPlano_SigueDelegandoEnElDAL()
        {
            string ruta = CrearArchivo("WardrobeFlow_PrevioDemo_20261201093000_admin.bak", new DateTime(2026, 12, 10, 18, 0, 0));
            var delDal = new DateTime(2026, 11, 30, 12, 0, 0);

            Assert.AreEqual(delDal, new BLL.Backup(new FakeBackupDAL { FechaBackupConfig = delDal }).ObtenerFechaBackup(ruta));
            Assert.IsNull(new BLL.Backup(new FakeBackupDAL { FechaBackupConfig = null }).ObtenerFechaBackup(ruta));
        }

        [TestMethod]
        public void DetallePerdida_BackupCifrado_SeArmaConLaFechaDelBackup()
        {
            string ruta = CrearCifrado("WardrobeFlow_Backup_20261201093000_admin.wfbak");
            var fake = new FakeBackupDAL
            {
                FechaBackupConfig = null,
                CambiosConfig = new List<BE.CambioPosterior>
                {
                    new BE.CambioPosterior { Entidad = "Pedidos", Cantidad = 4 },
                    new BE.CambioPosterior { Entidad = "Clientes nuevos", Cantidad = 2 }
                }
            };
            var bll = new BLL.Backup(fake);

            DateTime? fecha = bll.ObtenerFechaBackup(ruta);
            var cambios = bll.ObtenerCambiosDesde(fecha);

            Assert.AreEqual(new DateTime(2026, 12, 1, 9, 30, 0), fecha);
            Assert.AreEqual(1, fake.VecesContado, "Con un .wfbak también debe consultarse lo que se perdería.");
            Assert.AreEqual(fecha, fake.FechaRecibidaEnConteo);
            Assert.AreEqual(2, cambios.Count);
            Assert.AreEqual("Pedidos", cambios[0].Entidad);
            Assert.AreEqual(4, cambios[0].Cantidad);
        }

        private static List<(string Modulo, string Actividad, BE.Criticidad Criticidad)> FallosRegistrados(int desde, string ruta)
        {
            string nombre = Path.GetFileName(ruta);
            lock (ConfiguracionTests.Bitacora.Registros)
                return ConfiguracionTests.Bitacora.Registros.Skip(desde)
                    .Where(r => r.Actividad.StartsWith(BLL.Backup.RestauracionFallidaPrefijo) && r.Actividad.Contains(nombre))
                    .ToList();
        }

        [TestMethod]
        public void RestaurarFallido_ContrasenaIncorrecta_RegistraUnaEntradaAltaSinLaContrasena()
        {
            IniciarSesionAdmin();
            string ruta = CrearCifrado("WardrobeFlow_Backup_20261201093000_" + Guid.NewGuid().ToString("N") + ".wfbak");
            const string incorrecta = "Otra-Clave-Secreta-9!";
            var fake = new FakeBackupDAL();
            int antes = ConfiguracionTests.Bitacora.Registros.Count;

            var ex = Lanza<BE.AppException>(() => new BLL.Backup(fake).RestaurarBackup("Test", ruta, incorrecta));

            Assert.AreEqual("err.bll.backup.clave_invalida", ex.Clave);
            var fallos = FallosRegistrados(antes, ruta);
            Assert.AreEqual(1, fallos.Count, "La restauración fallida debe quedar en la bitácora una sola vez.");
            Assert.AreEqual(BE.Criticidad.Alta, fallos[0].Criticidad);
            Assert.IsFalse(fallos[0].Actividad.Contains(incorrecta), "La bitácora no debe guardar la contraseña.");
            Assert.IsFalse(fallos[0].Actividad.Contains(Clave), "La bitácora no debe guardar la contraseña.");
            Assert.AreEqual(0, fake.VecesRestaurado);
        }

        [TestMethod]
        public void RestaurarFallido_ErrorDelDAL_RegistraAltaSinContrasena_YPropagaLaExcepcion()
        {
            IniciarSesionAdmin();
            string ruta = CrearCifrado("WardrobeFlow_Backup_20261201093000_" + Guid.NewGuid().ToString("N") + ".wfbak");
            var error = new InvalidOperationException("Falló el RESTORE (" + Clave + ")");
            var fake = new FakeBackupDAL { ErrorAlRestaurar = error };
            int antes = ConfiguracionTests.Bitacora.Registros.Count;

            var ex = Lanza<InvalidOperationException>(() => new BLL.Backup(fake).RestaurarBackup("Test", ruta, Clave));

            Assert.AreSame(error, ex);
            var fallos = FallosRegistrados(antes, ruta);
            Assert.AreEqual(1, fallos.Count);
            Assert.AreEqual(BE.Criticidad.Alta, fallos[0].Criticidad);
            Assert.AreEqual("Test", fallos[0].Modulo);
            Assert.IsFalse(fallos[0].Actividad.Contains(Clave), "La bitácora no debe guardar la contraseña.");
            Assert.IsTrue(fallos[0].Actividad.Contains("Falló el RESTORE"), "Debe constar el motivo del fallo.");
            lock (ConfiguracionTests.Bitacora.Registros)
                Assert.IsFalse(ConfiguracionTests.Bitacora.Registros.Skip(antes).Any(r =>
                        r.Actividad.StartsWith(BE.ActividadesBitacora.BaseDeDatosRestauradaPrefijo) &&
                        r.Actividad.Contains(Path.GetFileName(ruta))),
                    "Una restauración fallida no debe asentarse como exitosa.");
        }

        private static string T(string clave, string fallback) => fallback;

        private static string VersionGui()
        {
            var v = typeof(ExportadorPdf).Assembly.GetName().Version;
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }

        private static string[] TextoPorPagina(string ruta)
        {
            Assembly itext = typeof(ExportadorPdf).Assembly.GetReferencedAssemblies()
                .Where(a => a.Name.Equals("itextsharp", StringComparison.OrdinalIgnoreCase))
                .Select(a => Assembly.Load(a)).Single();
            Type tipoLector = itext.GetType("iTextSharp.text.pdf.PdfReader", true);
            Type tipoExtractor = itext.GetType("iTextSharp.text.pdf.parser.PdfTextExtractor", true);
            object lector = tipoLector.GetConstructor(new[] { typeof(byte[]) }).Invoke(new object[] { File.ReadAllBytes(ruta) });
            try
            {
                int paginas = (int)tipoLector.GetProperty("NumberOfPages").GetValue(lector);
                MethodInfo extraer = tipoExtractor.GetMethod("GetTextFromPage", new[] { tipoLector, typeof(int) });
                var textos = new string[paginas];
                for (int i = 1; i <= paginas; i++)
                    textos[i - 1] = Regex.Replace((string)extraer.Invoke(null, new object[] { lector, i }), @"\s+", " ");
                return textos;
            }
            finally
            {
                tipoLector.GetMethod("Close", Type.EmptyTypes).Invoke(lector, null);
            }
        }

        private static ReporteExportable TablaLarga(int filas)
        {
            var t = new DataTable();
            t.Columns.Add("Id"); t.Columns.Add("Texto");
            for (int i = 1; i <= filas; i++) t.Rows.Add(i.ToString(), "Fila de prueba " + i);
            return new ReporteExportable { Titulo = "Tabla larga", Encabezados = new[] { "Id", "Texto" }, Datos = t };
        }

        [TestMethod]
        public void Pdf_PieDePagina_MuestraVersionDelEnsambladoYPaginaDeTotal()
        {
            string ruta = Ruta("paginas.pdf");
            ExportadorPdf.Generar(TablaLarga(150), ruta, T, "Prueba");

            string[] paginas = TextoPorPagina(ruta);
            int total = paginas.Length;
            Assert.IsTrue(total > 1, "La prueba necesita un PDF de varias páginas; salieron " + total + ".");
            string version = VersionGui();
            for (int i = 1; i <= total; i++)
            {
                string esperado = $"WardrobeFlow {version} · Página {i} de {total}";
                Assert.IsTrue(paginas[i - 1].Contains(esperado),
                    $"La página {i} debía decir «{esperado}». Texto: {paginas[i - 1]}");
                Assert.IsFalse(paginas[i - 1].Contains("WardrobeFlow: Página"), "Quedó el pie viejo.");
            }
        }

        [TestMethod]
        public void Pdf_PieDePagina_UnaSolaPagina_DiceDeUno()
        {
            string ruta = Ruta("una.pdf");
            ExportadorPdf.Generar(TablaLarga(3), ruta, T, "Prueba");

            string[] paginas = TextoPorPagina(ruta);
            Assert.AreEqual(1, paginas.Length);
            StringAssert.Contains(paginas[0], $"WardrobeFlow {VersionGui()} · Página 1 de 1");
        }

        [TestMethod]
        public void Pdf_PieDePagina_UsaLaClaveTraducida()
        {
            string ruta = Ruta("traducido.pdf");
            ExportadorPdf.Generar(TablaLarga(3), ruta,
                (clave, fallback) => clave == "bit.pdf.pagina.total" ? "WardrobeFlow {0} · Page {1} of {2}" : fallback, "Prueba");

            StringAssert.Contains(TextoPorPagina(ruta)[0], $"WardrobeFlow {VersionGui()} · Page 1 of 1");
        }
    }
}
