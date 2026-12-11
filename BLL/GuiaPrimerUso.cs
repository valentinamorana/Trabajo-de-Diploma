using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace BLL
{
    public class GuiaPrimerUso
    {
        public sealed class Paso
        {
            public string Clave   { get; }
            public string TextoEs { get; }
            public Paso(string clave, string textoEs) { Clave = clave; TextoEs = textoEs; }
        }

        public const string NombreArchivo = "guia_primer_uso.txt";

        public static string CarpetaPorDefecto => Servicios.Serializacion.GestorArchivos.CarpetaRaizPorDefecto;

        private readonly string _ruta;
        private static readonly object Candado = new object();

        public GuiaPrimerUso() : this(CarpetaPorDefecto) { }

        public GuiaPrimerUso(string carpeta)
        {
            _ruta = Path.Combine(string.IsNullOrWhiteSpace(carpeta) ? CarpetaPorDefecto : carpeta, NombreArchivo);
        }

        public string RutaArchivo => _ruta;

        public bool DebeMostrarse(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            return !LeerMarcas(out HashSet<string> marcas) || !marcas.Contains(Huella(username));
        }

        public void NoVolverAMostrar(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            Modificar(marcas => marcas.Add(Huella(username)));
        }

        public void VolverAMostrar(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            Modificar(marcas => marcas.Remove(Huella(username)));
        }

        private void Modificar(Func<HashSet<string>, bool> cambio)
        {
            lock (Candado)
            {
                FileStream candadoArchivo = null;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_ruta));
                    candadoArchivo = AbrirCandado();
                    if (candadoArchivo == null)
                    {
                        System.Diagnostics.Trace.TraceWarning("[GuiaPrimerUso] Archivo en uso por otro proceso; no se guardó la preferencia.");
                        return;
                    }
                    if (!LeerMarcas(out HashSet<string> marcas)) return;
                    if (cambio(marcas)) EscribirAtomico(marcas);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("[GuiaPrimerUso] No se pudo guardar " + _ruta + ": " + ex.Message);
                }
                finally
                {
                    candadoArchivo?.Dispose();
                }
            }
        }

        private FileStream AbrirCandado()
        {
            string rutaCandado = _ruta + ".lock";
            for (int intento = 0; intento < 10; intento++)
            {
                try
                {
                    return new FileStream(rutaCandado, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None,
                        1, FileOptions.None);
                }
                catch (IOException) { System.Threading.Thread.Sleep(50); }
                catch (UnauthorizedAccessException) { return null; }
            }
            return null;
        }

        private bool LeerMarcas(out HashSet<string> marcas)
        {
            marcas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (Directory.Exists(_ruta)) return false;
                if (!File.Exists(_ruta)) return true;
                using (var fs = new FileStream(_ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var sr = new StreamReader(fs, Encoding.UTF8))
                {
                    string linea;
                    while ((linea = sr.ReadLine()) != null)
                        if (!string.IsNullOrWhiteSpace(linea)) marcas.Add(linea.Trim());
                }
                return true;
            }
            catch (FileNotFoundException) { return true; }
            catch (DirectoryNotFoundException) { return true; }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[GuiaPrimerUso] No se pudo leer " + _ruta + ": " + ex.Message);
                marcas.Clear();
                return false;
            }
        }

        private void EscribirAtomico(HashSet<string> marcas)
        {
            string temporal = _ruta + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temporal, marcas.OrderBy(m => m, StringComparer.Ordinal), Encoding.UTF8);
                if (File.Exists(_ruta)) File.Replace(temporal, _ruta, null);
                else File.Move(temporal, _ruta);
            }
            finally
            {
                try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
            }
        }

        internal static string Huella(string username)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(username.Trim().ToLowerInvariant()));
                return string.Concat(h.Select(b => b.ToString("x2")));
            }
        }

        public static bool SuprimidaPorEntorno(IEnumerable<string> argumentos, string variableEntorno)
        {
            if (string.Equals((variableEntorno ?? "").Trim(), "1", StringComparison.Ordinal)) return true;
            return (argumentos ?? Enumerable.Empty<string>()).Any(a =>
            {
                string s = (a ?? "").Trim().TrimStart('/', '-').ToLowerInvariant();
                return s == "silent" || s == "singuia";
            });
        }

        public static string ClaveRol(string perfil, bool esAdministrador)
        {
            if (esAdministrador) return "administrador";
            string clave = SinTildes((perfil ?? "").ToLowerInvariant())
                .Replace(" ", "").Replace("(", "").Replace(")", "");
            return PasosPorRol.ContainsKey(clave) ? clave : "generico";
        }

        private static string SinTildes(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static IEnumerable<string> RolesConGuia => PasosPorRol.Keys;

        public static IList<Paso> PasosPara(string perfil, bool esAdministrador)
        {
            string rol = ClaveRol(perfil, esAdministrador);
            var pasos = new List<Paso>();
            string[] textos = PasosPorRol[rol];
            for (int i = 0; i < textos.Length; i++)
                pasos.Add(new Paso("ux.guia." + rol + "." + (i + 1), textos[i]));
            pasos.Add(new Paso("ux.guia.comun.barra", PasoBarraEs));
            pasos.Add(new Paso("ux.guia.comun.f1", PasoF1Es));
            return pasos;
        }

        public const string PasoBarraEs =
            "La barra inferior de la ventana le indica en todo momento dónde está (por ejemplo, Ventas → Pedidos de Venta) y qué puede hacer en esa pantalla. Si apoya el mouse sobre un botón, verá para qué sirve.";

        public const string PasoF1Es =
            "Presione F1 en cualquier pantalla para ver su ayuda. Puede volver a abrir esta guía cuando quiera desde Sesión → Ver guía de inicio.";

        private static readonly Dictionary<string, string[]> PasosPorRol = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["administrador"] = new[]
            {
                "Como Administrador, usted ve todo el menú: gestiona usuarios, roles y permisos, idiomas, copias de seguridad e integridad de los datos, y puede operar cualquier proceso.",
                "Empiece por Administrar → Usuarios para crear las cuentas del equipo y asignarles su rol. Administrar → Sistema reúne Backup y Diagnóstico de Integridad.",
                "El Panel de Control muestra las prendas disponibles, los clientes, los pedidos pendientes, los días sin backup y la actividad reciente del sistema.",
            },
            ["vendedor"] = new[]
            {
                "Como Vendedor, usted atiende a los clientes: los registra, les contrata un plan y arma sus pedidos de prendas.",
                "Empiece por Ventas → Pedidos de Venta para armar un pedido, o por Suscriptores → Nueva Contratación si el cliente todavía no tiene plan.",
                "Su Panel de Ventas muestra los pedidos para atender: los que están en control de stock, los que tienen faltantes y los separados listos para formalizar.",
            },
            ["caja"] = new[]
            {
                "Como Caja, usted registra los cobros: las contrataciones nuevas que cargó Ventas y las renovaciones de las suscripciones.",
                "Empiece por Caja → Cobro de Contrataciones. Las suscripciones vencidas o por vencer se cobran en Caja → Cobro de Renovaciones.",
                "El Panel de Control muestra cuántas contrataciones y renovaciones esperan su cobro, junto con sus tareas pendientes.",
            },
            ["deposito"] = new[]
            {
                "Como Depósito, usted controla el stock de cada pedido, separa las prendas e inspecciona las que devuelven los clientes.",
                "Empiece por Inventario → Control de Stock. Las prendas devueltas se revisan en Inventario → Inspección de Devolución.",
                "Su Panel de Depósito muestra los pedidos a controlar, las prendas en mantenimiento según su antigüedad y la ocupación del stock.",
            },
            ["operadorlogistico"] = new[]
            {
                "Como Operador Logístico, usted despacha los pedidos formalizados y registra su entrega y la devolución de las prendas.",
                "Empiece por Ventas → Pedidos Realizados: elija un pedido y avance su circuito.",
                "Su Panel de Logística muestra, como un tablero, los pedidos pendientes, despachados y entregados.",
            },
            ["gerentecomercial"] = new[]
            {
                "Como Gerente Comercial, usted analiza el negocio y decide las promociones para retener clientes, además de las tareas de Ventas.",
                "Empiece por Promociones → Centro de decisiones comerciales. Los reportes de abandono y de ventas por vendedor están en Ventas → Análisis de Abandono y Ventas → Ventas por Vendedor.",
                "El Panel de Control muestra los indicadores generales y sus tareas pendientes; haga clic en una tarea para resolverla.",
            },
            ["gerenteinventario"] = new[]
            {
                "Como Gerente de Inventario, usted supervisa el stock, el depósito y la logística, y analiza la rotación, el mantenimiento y la escasez de prendas.",
                "Empiece por Inventario: ahí están sus reportes Rotación de Prendas, Tiempos de Mantenimiento y Escasez de Stock. La operación diaria está en Inventario y en Ventas → Pedidos Realizados.",
                "El Panel de Control muestra las prendas disponibles, la ocupación del stock, los pedidos pendientes y sus tareas.",
            },
            ["administracioncomercial"] = new[]
            {
                "Como Administración Comercial, usted crea las promociones a partir de las sugerencias de Gerencia y atiende las solicitudes de baja de Ventas.",
                "Empiece por Promociones → Gestión de Promociones.",
                "El Panel de Control muestra cuántas sugerencias y solicitudes de baja esperan su respuesta.",
            },
            ["contabilidad"] = new[]
            {
                "Como Contabilidad, usted revisa las promociones antes de que entren en vigencia: las aprueba o las rechaza con una observación.",
                "Empiece por Promociones → Revisión Contable.",
                "El Panel de Control muestra cuántas promociones esperan su revisión.",
            },
            ["auditor"] = new[]
            {
                "Como Auditor, usted consulta, sin modificar nada, lo que ocurrió en el sistema: eventos de seguridad, de negocio y el resumen de cada jornada.",
                "Empiece por Auditoría → Bitácora del Sistema o Bitácora de Negocio. El Reporte de Jornada resume un día completo.",
                "El Panel de Control muestra la actividad reciente y el resumen de eventos.",
            },
            ["generico"] = new[]
            {
                "WardrobeFlow gestiona el alquiler de prendas por suscripción. El menú muestra solo las opciones que su rol tiene permitidas.",
                "Empiece por las opciones habilitadas en el menú superior. Alertas reúne los avisos que requieren su atención.",
                "El Panel de Control muestra sus indicadores y sus tareas pendientes.",
            },
        };
    }

    public sealed class SecuenciaDespuesDeLaGuia
    {
        private readonly List<Action> _pendientes = new List<Action>();
        private readonly object _candado = new object();
        private readonly Action<Action> _despachar;

        public SecuenciaDespuesDeLaGuia(Action<Action> despachar)
        {
            _despachar = despachar ?? (a => a());
        }

        public bool Resuelta { get; private set; }

        public void Agregar(Action accion)
        {
            if (accion == null) return;
            lock (_candado)
            {
                if (!Resuelta) { _pendientes.Add(accion); return; }
            }
            Despachar(accion);
        }

        public void Resolver()
        {
            List<Action> aDespachar;
            lock (_candado)
            {
                if (Resuelta) return;
                Resuelta = true;
                aDespachar = new List<Action>(_pendientes);
                _pendientes.Clear();
            }
            foreach (var accion in aDespachar) Despachar(accion);
        }

        private void Despachar(Action accion)
        {
            try { _despachar(() => Ejecutar(accion)); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[SecuenciaDespuesDeLaGuia] " + ex.Message); }
        }

        private static void Ejecutar(Action accion)
        {
            try { accion(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[SecuenciaDespuesDeLaGuia] Acción posterior a la guía: " + ex.Message); }
        }
    }

    public sealed class ColaHastaVentanaLibre
    {
        private readonly Queue<Action> _pendientes = new Queue<Action>();
        private readonly Func<bool> _ventanaLibre;

        public ColaHastaVentanaLibre(Func<bool> ventanaLibre)
        {
            _ventanaLibre = ventanaLibre ?? (() => true);
        }

        public int Pendientes => _pendientes.Count;

        public void Agregar(Action accion)
        {
            if (accion != null) _pendientes.Enqueue(accion);
        }

        public bool Procesar()
        {
            while (_pendientes.Count > 0)
            {
                if (!EstaLibre()) return false;
                var accion = _pendientes.Dequeue();
                try { accion(); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[ColaHastaVentanaLibre] " + ex.Message); }
            }
            return true;
        }

        private bool EstaLibre()
        {
            try { return _ventanaLibre(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("[ColaHastaVentanaLibre] No se pudo ver si hay un diálogo abierto: " + ex.Message);
                return true;
            }
        }
    }
}
