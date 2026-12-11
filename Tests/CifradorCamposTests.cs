using System;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;

namespace Tests
{
    /// <summary>
    /// T03: cifrado reversible de Cliente.Email (Seguridad.CifradorCampos, formato ENC1: + Base64(IV ‖
    /// AES-256-CBC ‖ HMAC-SHA256)). Unitarias con una clave explícita y, contra WardrobeFlowDB_Tests, la
    /// migración de un email en claro con el DVH al día y estable.
    /// </summary>
    [TestClass]
    public class CifradorCamposTests
    {
        private static string _motivoSinBase;

        [ClassInitialize]
        public static void VerificarBase(TestContext _)
        {
            var cadena = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"]?.ConnectionString;
            if (cadena == null || !cadena.Contains("_Tests"))
            {
                _motivoSinBase = "La cadena de conexión de las pruebas no apunta a una base _Tests.";
                return;
            }
            try
            {
                using (var cn = new SqlConnection(cadena)) cn.Open();
            }
            catch (Exception ex) { _motivoSinBase = "Sin base de pruebas WardrobeFlowDB_Tests: " + ex.Message; }
        }

        private static void ExigirBase()
        {
            if (_motivoSinBase != null) Assert.Inconclusive(_motivoSinBase);
        }

        // MSTest v1 no trae Assert.ThrowsException: acepta T o un derivado y lo devuelve.
        private static T Lanza<T>(Action accion) where T : Exception
        {
            try { accion(); }
            catch (T ex) { return ex; }
            Assert.Fail("Se esperaba una excepción " + typeof(T).Name + ".");
            return null;
        }

        private static byte[] ClaveAlAzar()
        {
            var clave = new byte[CifradorCampos.LargoClave];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(clave);
            return clave;
        }

        [TestMethod]
        public void IdaYVuelta_DevuelveElMismoTexto()
        {
            var clave = ClaveAlAzar();
            foreach (var texto in new[] { "lucia.gomez@example.com", "", "ñandú+tilde@correo.com.ar" })
            {
                string cifrado = CifradorCampos.Cifrar(texto, clave);
                StringAssert.StartsWith(cifrado, CifradorCampos.Prefijo);
                Assert.IsFalse(cifrado.Contains(texto.Length > 0 ? texto : "\u0001"), "El valor guardado no contiene el texto.");
                Assert.AreEqual(texto, CifradorCampos.Descifrar(cifrado, clave));
            }
        }

        [TestMethod]
        public void MismoTexto_IvDistinto_CifradosDistintos()
        {
            var clave = ClaveAlAzar();
            string a = CifradorCampos.Cifrar("mismo@example.com", clave);
            string b = CifradorCampos.Cifrar("mismo@example.com", clave);
            Assert.AreNotEqual(a, b, "Cada valor lleva su propio IV.");
            byte[] ivA = Convert.FromBase64String(a.Substring(5)).Take(16).ToArray();
            byte[] ivB = Convert.FromBase64String(b.Substring(5)).Take(16).ToArray();
            CollectionAssert.AreNotEqual(ivA, ivB);
            Assert.AreEqual("mismo@example.com", CifradorCampos.Descifrar(b, clave));
        }

        [TestMethod]
        public void HmacAlterado_SeRechaza()
        {
            var clave = ClaveAlAzar();
            byte[] datos = Convert.FromBase64String(CifradorCampos.Cifrar("alguien@example.com", clave).Substring(5));
            datos[20] ^= 0x01;   // un bit del texto cifrado
            string alterado = CifradorCampos.Prefijo + Convert.ToBase64String(datos);

            Lanza<CryptographicException>(() => CifradorCampos.Descifrar(alterado, clave));
            Lanza<CryptographicException>(() => CifradorCampos.Descifrar(CifradorCampos.Cifrar("x@y.z", clave), ClaveAlAzar()));
        }

        [TestMethod]
        public void ValorEnClaro_SeDevuelveTalCual_YNullQuedaNull()
        {
            Assert.AreEqual("viejo@example.com", CifradorCampos.Descifrar("viejo@example.com"));
            Assert.IsNull(CifradorCampos.Descifrar(null));
            Assert.IsNull(CifradorCampos.Cifrar(null));
            Assert.IsFalse(CifradorCampos.EstaCifrado("viejo@example.com"));
        }

        [TestMethod]
        public void ValorQueNoSePuedeDescifrar_ElDalLoConserva()
        {
            // Base restaurada de otro equipo: el DAL no se cae y deja el valor como está (la GUI muestra
            // «(no disponible)» y, si se vuelve a grabar, no se pierde).
            string deOtroEquipo = CifradorCampos.Cifrar("otro@example.com", ClaveAlAzar());
            Assert.AreEqual(deOtroEquipo, DAL.Cliente.EmailLeido(deOtroEquipo));
            Assert.AreEqual(deOtroEquipo, DAL.Cliente.EmailParaGuardar(deOtroEquipo), "No se cifra dos veces.");
        }

        // ── Integración: migración del arranque y DVH ────────────────────────────────────

        private static bool DvhCoincide(int id)
        {
            var fila = new DAL.DigitoVerificador().ObtenerFilas(DAL.Cliente.DV_Tabla, DAL.Cliente.DV_Pk, DAL.Cliente.DV_Columnas)
                                                  .Single(f => f.Id == id);
            return fila.DVHAlmacenado == CalculadorDV.Crear().CalcularDVH(fila.Campos);
        }

        private static (string Email, string Dvh) Guardado(int id)
        {
            var cadena = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"].ConnectionString;
            using (var cn = new SqlConnection(cadena))
            using (var cmd = new SqlCommand("SELECT Email, DVH FROM Cliente WHERE IdCliente = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    r.Read();
                    return (r.IsDBNull(0) ? null : r.GetString(0), r.IsDBNull(1) ? null : r.GetValue(1).ToString());
                }
            }
        }

        private static void EscribirEnClaro(int id, string email)
        {
            var cadena = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"].ConnectionString;
            using (var cn = new SqlConnection(cadena))
            using (var cmd = new SqlCommand("UPDATE Cliente SET Email = @e WHERE IdCliente = @id", cn))
            {
                cmd.Parameters.AddWithValue("@e", email);
                cmd.Parameters.AddWithValue("@id", id);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        [TestMethod]
        public void Migracion_CifraElEmailEnClaro_ConDvhAlDia_YEsEstable()
        {
            ExigirBase();
            var dal = new DAL.Cliente();
            var cliente = dal.ObtenerTodos().First();
            string original = cliente.Email;
            try
            {
                // Un email en claro, como lo carga el instalador o RestablecerDatosDemo.
                EscribirEnClaro(cliente.IdCliente, "migracion.t03@example.com");

                int cifrados = dal.CifrarEmailsEnClaro();

                Assert.IsTrue(cifrados >= 1);
                var guardado = Guardado(cliente.IdCliente);
                StringAssert.StartsWith(guardado.Email, CifradorCampos.Prefijo, "Quedó cifrado en la base.");
                Assert.AreEqual("migracion.t03@example.com", dal.ObtenerPorId(cliente.IdCliente).Email, "El DAL lo devuelve en claro.");
                Assert.IsTrue(DvhCoincide(cliente.IdCliente), "El DVH se calculó sobre el valor guardado (cifrado).");

                // Estable: volver a correr la migración y leer no cambian ni el valor guardado ni el DVH.
                Assert.AreEqual(0, dal.CifrarEmailsEnClaro());
                dal.ObtenerTodos();
                Assert.AreEqual(guardado, Guardado(cliente.IdCliente));
                Assert.IsTrue(DvhCoincide(cliente.IdCliente));

                // La búsqueda por email sigue andando (en memoria, después de descifrar).
                var bll = new BLL.Cliente();
                Assert.IsTrue(bll.Filtrar(dal.ObtenerTodos(), "migracion.t03").Any(c => c.IdCliente == cliente.IdCliente));
            }
            finally
            {
                cliente.Email = original;
                dal.Modificar(cliente);   // vuelve a su email, cifrado, con el DVH recalculado
            }
        }
    }
}
