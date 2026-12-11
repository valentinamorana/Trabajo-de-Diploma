using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    /// <summary>
    /// Reglas de BLL que cambiaron con el recorrido del 10/12/2026 (BUGS-RECORRIDO.md):
    ///  6. El historial de integridad registra qué disparó cada verificación (Arranque / Operación).
    ///  8. La búsqueda de usuarios no distingue tildes ni mayúsculas.
    /// La de integridad corre contra la base de pruebas WardrobeFlowDB_Tests (Inconclusive si no existe).
    /// </summary>
    [TestClass]
    public class CorreccionesRecorridoTests
    {
        [TestInitialize] public void Setup()   { SessionManager.Logout(); ConfiguracionTests.InstalarUsuarioVigentePorDefecto(); }
        [TestCleanup]    public void Cleanup() { SessionManager.Logout(); ConfiguracionTests.InstalarUsuarioVigentePorDefecto(); }

        // ── 8. Búsqueda sin tildes ─────────────────────────────────────────────

        private static BLL.Usuario ConUsuarios()
        {
            var dal = new FakeUsuarioDAL();
            dal.Usuarios.Add(new BE.Usuario { Id = 1, Username = "auditor",  Nombre = "Lucía",  Apellido = "Díaz",   Email = "auditor@wf.com" });
            dal.Usuarios.Add(new BE.Usuario { Id = 2, Username = "vendedor", Nombre = "Martín", Apellido = "Núñez",  Email = "vendedor@wf.com" });
            dal.Usuarios.Add(new BE.Usuario { Id = 3, Username = "caja",     Nombre = "Ana",    Apellido = "Gómez",  Email = "caja@wf.com" });
            return new BLL.Usuario(dal);
        }

        [TestMethod]
        public void Buscar_SinTilde_EncuentraElNombreConTilde()
        {
            var r = ConUsuarios().Buscar("diaz");
            Assert.AreEqual(1, r.Count);
            Assert.AreEqual("auditor", r[0].Username);
        }

        [TestMethod]
        public void Buscar_ConTildeYMayusculas_EncuentraIgual()
        {
            Assert.AreEqual("auditor", ConUsuarios().Buscar("DÍAZ").Single().Username);
            Assert.AreEqual("vendedor", ConUsuarios().Buscar("nunez").Single().Username);
            Assert.AreEqual("vendedor", ConUsuarios().Buscar("martin").Single().Username);
        }

        [TestMethod]
        public void Buscar_NoCambiaElRestoDeLaBusqueda()
        {
            var bll = ConUsuarios();
            Assert.AreEqual(3, bll.Buscar("").Count, "Sin filtro devuelve todos.");
            Assert.AreEqual("caja", bll.Buscar("caja@").Single().Username, "Sigue buscando por email.");
            Assert.AreEqual(0, bll.Buscar("xyz").Count);
        }

        [TestMethod]
        public void SinTildes_QuitaMarcasYPasaAMinusculas()
        {
            Assert.AreEqual("diaz nunez agueero", BLL.Usuario.SinTildes("Díaz Núñez Agüeero"));
            Assert.AreEqual(string.Empty, BLL.Usuario.SinTildes(null));
        }

        // ── 13. Las guías de inicio nombran menús que existen ──────────────────
        // Sin abrir formularios: la jerarquía sale de GUI/Menu.Designer.cs (Tag y DropDownItems) y el
        // texto de cada ítem, del corpus de traducciones del idioma. Cada «A → B» de una guía
        // (ux.guia.*) tiene que ser un menú A con un ítem B, en los 4 idiomas.

        private static string RaizRepo()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "WardrobeFlow.slnx"))) return dir.FullName;
            return null;
        }

        [TestMethod]
        public void GuiasDeInicio_CadaRutaDeMenuExiste()
        {
            string raiz = RaizRepo();
            if (raiz == null) Assert.Inconclusive("No se encontró WardrobeFlow.slnx junto a la salida de los tests.");
            string src = File.ReadAllText(Path.Combine(raiz, "GUI", "Menu.Designer.cs"));
            var tags = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(src, @"this\.(\w+)\.Tag\s*=\s*""([^""]*)"""))
                tags[m.Groups[1].Value] = m.Groups[2].Value;
            var hijos = new Dictionary<string, List<string>>();
            foreach (Match m in Regex.Matches(src,
                @"this\.(\w+)\.(?:DropDownItems|Items)\.AddRange\(new System\.Windows\.Forms\.ToolStripItem\[\]\s*\{(.*?)\}\);",
                RegexOptions.Singleline))
                hijos[m.Groups[1].Value] = Regex.Matches(m.Groups[2].Value, @"this\.(\w+)").Cast<Match>().Select(x => x.Groups[1].Value).ToList();
            Assert.IsTrue(hijos.ContainsKey("menuStrip1"), "No se encontró el menú principal en Menu.Designer.cs.");

            var errores = new List<string>();
            int revisadas = 0;
            foreach (var idioma in Servicios.Multiidioma.Traductor.ObtenerIdiomasHardcode())
            {
                var t = Servicios.Multiidioma.Traductor.ObtenerTraduccionesHardcode(idioma);
                string Texto(string item) => t.TryGetValue(tags[item], out var tr) ? tr.Texto.Replace("&", "") : null;

                var rutas = new List<(string Menu, string Item)>();
                void Recorrer(string nodo, string padre)
                {
                    if (!tags.ContainsKey(nodo)) return;
                    string texto = Texto(nodo);
                    if (padre != null && texto != null) rutas.Add((padre, texto));
                    if (hijos.TryGetValue(nodo, out var hs)) foreach (var h in hs) Recorrer(h, texto);
                }
                foreach (var top in hijos["menuStrip1"]) Recorrer(top, null);

                foreach (var kv in t.Where(x => x.Key.StartsWith("ux.guia.")))
                {
                    string v = kv.Value.Texto;
                    foreach (Match m in Regex.Matches(v, " → "))
                    {
                        revisadas++;
                        string izq = v.Substring(0, m.Index), der = v.Substring(m.Index + m.Length);
                        if (!rutas.Any(r => izq.EndsWith(r.Menu) && der.StartsWith(r.Item)))
                            errores.Add($"{idioma.Id} {kv.Key}: …{izq.Substring(Math.Max(0, izq.Length - 25))} → {der.Substring(0, Math.Min(30, der.Length))}…");
                    }
                }
            }
            Assert.IsTrue(revisadas > 20, "Las guías tendrían que nombrar rutas del menú.");
            Assert.AreEqual(0, errores.Count, "Rutas que no existen en el menú:\n" + string.Join("\n", errores));
        }

        // ── 9. Cantidad de prendas en los listados de pedidos ──────────────────

        [TestMethod]
        public void Pedido_DeListado_UsaLaCantidadDeLaConsulta()
        {
            var p = new BE.Pedido { IdPedido = 3, CantidadPrendasEnLista = 2 };   // listado: sin prendas cargadas
            Assert.AreEqual(2, p.CantidadPrendas);
            Assert.IsFalse(p.TodasConfirmadas, "Un pedido de listado no tiene las líneas para confirmarlas.");
        }

        [TestMethod]
        public void Pedido_ConPrendasCargadas_CuentaLasPrendas()
        {
            var p = new BE.Pedido { IdPedido = 3 };
            p.Prendas.Add(new BE.Prenda { IdPrenda = 7 });
            Assert.AreEqual(1, p.CantidadPrendas);
            p.PrendasConfirmadas.Add(7);
            Assert.IsTrue(p.TodasConfirmadas);
            Assert.AreEqual(0, new BE.Pedido().CantidadPrendas, "Un pedido nuevo sin prendas tiene 0.");
        }

        [TestMethod]
        public void DalPedido_ListadoYDetalle_TienenLaMismaCantidadDePrendas()
        {
            var cadena = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"]?.ConnectionString;
            if (cadena == null || !cadena.Contains("_Tests"))
                Assert.Inconclusive("La cadena de conexión de las pruebas no apunta a una base _Tests.");
            try { using (var cn = new SqlConnection(cadena)) cn.Open(); }
            catch (Exception ex) { Assert.Inconclusive("Sin base de pruebas WardrobeFlowDB_Tests: " + ex.Message); }

            var dal = new DAL.Pedido();
            var lista = dal.ObtenerTodos();
            if (lista.Count == 0) Assert.Inconclusive("La base de pruebas no tiene pedidos.");
            Assert.IsTrue(lista.Any(p => p.CantidadPrendas > 0), "Los pedidos de demo tienen prendas: el listado no puede dar 0 en todos.");
            foreach (var resumen in lista.Take(20))
            {
                var completo = dal.ObtenerPorId(resumen.IdPedido);
                Assert.IsNull(completo.CantidadPrendasEnLista, "El detalle cuenta sus prendas cargadas.");
                Assert.AreEqual(completo.Prendas.Count, resumen.CantidadPrendas, $"Pedido #{resumen.IdPedido}");
            }
        }

        // ── 6. Origen de la verificación de integridad ─────────────────────────

        [TestMethod]
        public void VerificarIntegridad_PorDefectoEsArranque()
        {
            var p = typeof(BLL.Configuracion).GetMethod("VerificarIntegridadDV").GetParameters().Single(x => x.Name == "origen");
            Assert.AreEqual(BLL.OrigenVerificacion.Arranque, p.DefaultValue);
        }

        [TestMethod]
        public void AsegurarIntegridadUsuarios_RegistraOrigenOperacion()
        {
            var cadena = System.Configuration.ConfigurationManager.ConnectionStrings["WardrobeFlowDB"]?.ConnectionString;
            if (cadena == null || !cadena.Contains("_Tests"))
                Assert.Inconclusive("La cadena de conexión de las pruebas no apunta a una base _Tests.");
            try { using (var cn = new SqlConnection(cadena)) cn.Open(); }
            catch (Exception ex) { Assert.Inconclusive("Sin base de pruebas WardrobeFlowDB_Tests: " + ex.Message); }

            int ultimoId = BLL.Configuracion.ObtenerHistorialIntegridad(1).Select(h => h.Id).DefaultIfEmpty(0).Max();

            // Si la base de pruebas no estuviera íntegra lanza, pero la verificación igual queda registrada.
            try { BLL.Configuracion.AsegurarIntegridadUsuarios(); }
            catch (BE.AppException) { }

            var nuevas = BLL.Configuracion.ObtenerHistorialIntegridad(200).Where(h => h.Id > ultimoId).ToList();
            if (nuevas.Count == 0) Assert.Inconclusive("La base de pruebas no tiene la tabla HistorialIntegridad.");
            Assert.IsTrue(nuevas.Any(h => h.DisparadoPor == BLL.OrigenVerificacion.Operacion),
                "La verificación previa a una operación debe quedar como «Operación».");
            Assert.IsFalse(nuevas.Any(h => h.DisparadoPor == BLL.OrigenVerificacion.Arranque),
                "Una verificación previa a una operación no es el arranque.");
        }
    }
}
