using System;
using System.Data.SqlClient;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;

namespace Tests
{
    /// <summary>
    /// T06.2 / CU20-SIS, contra WardrobeFlowDB_Tests: el trigger TR_Prenda_C versiona cada alta y
    /// modificación de una prenda con el usuario de CONTEXT_INFO y deja una sola versión activa; reactivar
    /// una versión restaura los datos de catálogo (no el estado) y queda como versión 'R'; una prenda dada de
    /// baja no se reactiva. Cada prueba crea y borra su propia prenda.
    /// </summary>
    [TestClass]
    public class PrendaControlCambiosTests
    {
        private static string _motivoSinBase;
        private static string _cadena;

        [ClassInitialize]
        public static void VerificarBase(TestContext _)
        {
            _cadena = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"]?.ConnectionString;
            if (_cadena == null || !_cadena.Contains("_Tests"))
            {
                _motivoSinBase = "La cadena de conexión de las pruebas no apunta a una base _Tests.";
                return;
            }
            try
            {
                using (var cn = new SqlConnection(_cadena))
                using (var cmd = new SqlCommand("SELECT OBJECT_ID('dbo.TR_Prenda_C', 'TR')", cn))
                {
                    cn.Open();
                    if (cmd.ExecuteScalar() == DBNull.Value)
                        _motivoSinBase = "La base de pruebas no tiene el trigger TR_Prenda_C (migración 1.6.2 sin aplicar).";
                }
            }
            catch (Exception ex) { _motivoSinBase = "Sin base de pruebas WardrobeFlowDB_Tests: " + ex.Message; }
        }

        [TestInitialize]
        public void Iniciar()
        {
            if (_motivoSinBase != null) Assert.Inconclusive(_motivoSinBase);
            SessionManager.Login(new BE.Usuario { Id = 1, Username = "admin", Perfil = "Administrador", Rol = "Administrador" });
            ConfiguracionTests.InstalarUsuarioVigentePorDefecto();
        }

        [TestCleanup]
        public void Terminar()
        {
            SessionManager.Logout();
            BLL.PermisosAccion.LimpiarCacheVigencia();
        }

        // MSTest v1 no trae Assert.ThrowsException: acepta T o un derivado y lo devuelve.
        private static T Lanza<T>(Action accion) where T : Exception
        {
            try { accion(); }
            catch (T ex) { return ex; }
            Assert.Fail("Se esperaba una excepción " + typeof(T).Name + ".");
            return null;
        }

        private static int CrearPrenda()
        {
            string categoria = new DAL.Prenda().ObtenerCategorias().First();
            return new DAL.Prenda().Alta(new BE.Prenda
            {
                Nombre = "Prueba CU20 " + Guid.NewGuid().ToString("N").Substring(0, 6), Descripcion = "Original",
                Talle = "M", Color = "Rojo", Categoria = categoria, Estado = BE.EstadoPrenda.Disponible,
                FechaAlta = DateTime.Now, PrecioReposicion = 1000m
            });
        }

        private static void Ejecutar(string sql, int idPrenda)
        {
            using (var cn = new SqlConnection(_cadena))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@id", idPrenda);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private static void Borrar(int idPrenda) =>
            Ejecutar("DELETE FROM BitacoraNegocio WHERE IdPrenda = @id; DELETE FROM Prenda_C WHERE IdPrenda = @id; DELETE FROM Prenda WHERE IdPrenda = @id;", idPrenda);

        [TestMethod]
        public void Trigger_CreaUnaVersionPorCambio_ConElUsuario_YDejaUnaSolaActiva()
        {
            int id = CrearPrenda();
            try
            {
                var dal = new DAL.ControlCambiosPrenda();
                var v = dal.ObtenerPorPrenda(id);
                Assert.AreEqual(1, v.Count, "El alta deja una versión.");
                Assert.AreEqual(BE.VersionPrenda.OperacionAlta, v[0].Operacion);
                Assert.IsTrue(v[0].Activo);
                Assert.AreEqual(1, v[0].IdUsuario, "El usuario sale de CONTEXT_INFO (DAL.Acceso).");

                var prenda = new DAL.Prenda().ObtenerPorId(id);
                prenda.Color = "Azul";
                new DAL.Prenda().Modificar(prenda);
                // Un UPDATE que no cambia ningún dato versionado no crea una versión repetida.
                Ejecutar("UPDATE Prenda SET IdUltimoCliente = IdUltimoCliente WHERE IdPrenda = @id", id);

                v = dal.ObtenerPorPrenda(id);
                Assert.AreEqual(2, v.Count, "Alta + modificación.");
                Assert.AreEqual(1, v.Count(x => x.Activo), "Una sola versión activa.");
                Assert.AreEqual("Azul", v.Single(x => x.Activo).Color);
                Assert.AreEqual(BE.VersionPrenda.OperacionModificacion, v.Single(x => x.Activo).Operacion);
            }
            finally { Borrar(id); }
        }

        [TestMethod]
        public void Reactivar_RestauraLosDatosDeCatalogo_NoElEstado_YCreaUnaVersionR()
        {
            int id = CrearPrenda();
            try
            {
                var dalPrenda = new DAL.Prenda();
                var prenda = dalPrenda.ObtenerPorId(id);
                prenda.Color = "Verde"; prenda.Descripcion = "Cambiada"; prenda.PrecioReposicion = 2500m;
                dalPrenda.Modificar(prenda);
                dalPrenda.CambiarEstado(id, BE.EstadoPrenda.Disponible, BE.EstadoPrenda.EnLimpieza);

                var bll = new BLL.Prenda();
                var original = bll.ObtenerVersiones(id).Single(x => x.Operacion == BE.VersionPrenda.OperacionAlta);

                bll.ReactivarVersion("Prueba CU20", original.IdPrendaC);

                var ahora = dalPrenda.ObtenerPorId(id);
                Assert.AreEqual("Rojo", ahora.Color);
                Assert.AreEqual("Original", ahora.Descripcion);
                Assert.AreEqual(1000m, ahora.PrecioReposicion);
                Assert.AreEqual(BE.EstadoPrenda.EnLimpieza, ahora.Estado, "El estado no se restaura (patrón State).");

                var versiones = bll.ObtenerVersiones(id);
                var activa = versiones.Single(x => x.Activo);
                Assert.AreEqual(BE.VersionPrenda.OperacionReactivacion, activa.Operacion);
                Assert.AreEqual(4, versiones.Count, "Alta, modificación, cambio de estado y reactivación.");

                // La activa no se puede volver a reactivar.
                var ex = Lanza<BE.AppException>(() => bll.ReactivarVersion("Prueba CU20", activa.IdPrendaC));
                Assert.AreEqual("err.bll.prendac.activa", ex.Clave);

                // Después de la 'R' las escrituras normales vuelven a ser 'U' (la marca no queda pegada).
                ahora.Talle = "L";
                dalPrenda.Modificar(ahora);
                Assert.AreEqual(BE.VersionPrenda.OperacionModificacion, bll.ObtenerVersiones(id).Single(x => x.Activo).Operacion);
            }
            finally { Borrar(id); }
        }

        [TestMethod]
        public void Reactivar_PrendaDadaDeBaja_SeRechaza()
        {
            int id = CrearPrenda();
            try
            {
                var prenda = new DAL.Prenda().ObtenerPorId(id);
                prenda.Color = "Negro";
                new DAL.Prenda().Modificar(prenda);
                new DAL.Prenda().CambiarEstado(id, BE.EstadoPrenda.Disponible, BE.EstadoPrenda.Baja);

                var bll = new BLL.Prenda();
                var alta = bll.ObtenerVersiones(id).Single(x => x.Operacion == BE.VersionPrenda.OperacionAlta);
                var ex = Lanza<BE.AppException>(() => bll.ReactivarVersion("Prueba CU20", alta.IdPrendaC));

                Assert.AreEqual("err.bll.prendac.baja", ex.Clave);
                Assert.AreEqual("Negro", new DAL.Prenda().ObtenerPorId(id).Color, "No cambió nada.");
            }
            finally { Borrar(id); }
        }
    }
}
