using Seguridad;
using Servicios.Serializacion;
using System.Collections.Generic;

namespace BLL
{
    public class VersionUsuario
    {
        private readonly DAL.VersionUsuario  _dalVersion = new DAL.VersionUsuario();
        private readonly DAL.Interfaces.IUsuarioDAL _dalUsuario;
        private readonly Servicios.IRegistroBitacora  _bitacora   = Servicios.FabricaBitacora.CrearSistema();

        private readonly System.Func<int, BE.Memento.IMemento>   _obtenerVersion;
        private readonly System.Action<int, BE.Memento.IMemento> _guardarVersion;
        private readonly System.Func<int, List<BE.VersionUsuario>> _obtenerHistorial;
        private readonly System.Action _asegurarIntegridad;

        public VersionUsuario()
        {
            var caretaker     = new CuidadorHistorial();
            _dalUsuario       = new DAL.Usuario();
            _obtenerVersion   = caretaker.Obtener;
            _guardarVersion   = caretaker.Guardar;
            _obtenerHistorial = _dalVersion.ObtenerPorUsuario;
            _asegurarIntegridad = Configuracion.AsegurarIntegridadUsuarios;
        }

        internal VersionUsuario(DAL.Interfaces.IUsuarioDAL dalUsuario,
                                System.Func<int, BE.Memento.IMemento> obtenerVersion,
                                System.Action<int, BE.Memento.IMemento> guardarVersion)
            : this(dalUsuario, obtenerVersion, guardarVersion, null) { }

        internal VersionUsuario(DAL.Interfaces.IUsuarioDAL dalUsuario,
                                System.Func<int, BE.Memento.IMemento> obtenerVersion,
                                System.Action<int, BE.Memento.IMemento> guardarVersion,
                                System.Func<int, List<BE.VersionUsuario>> obtenerHistorial)
            : this(dalUsuario, obtenerVersion, guardarVersion, obtenerHistorial, null) { }

        internal VersionUsuario(DAL.Interfaces.IUsuarioDAL dalUsuario,
                                System.Func<int, BE.Memento.IMemento> obtenerVersion,
                                System.Action<int, BE.Memento.IMemento> guardarVersion,
                                System.Func<int, List<BE.VersionUsuario>> obtenerHistorial,
                                System.Action asegurarIntegridad)
        {
            _dalUsuario       = dalUsuario;
            _obtenerVersion   = obtenerVersion;
            _guardarVersion   = guardarVersion;
            _obtenerHistorial = obtenerHistorial
                ?? new System.Func<int, List<BE.VersionUsuario>>(_dalVersion.ObtenerPorUsuario);
            _asegurarIntegridad = asegurarIntegridad ?? (() => { });
        }

        internal void GrabarVersion(int idUsuario, string actor, string detalle)
        {
            BE.Usuario originator = _dalUsuario.ObtenerPorId(idUsuario);
            if (originator == null) return;

            BE.Memento.IMemento memento = originator.CrearMemento(actor, detalle);
            _guardarVersion(idUsuario, memento);
        }

        public List<BE.VersionUsuario> ObtenerPorUsuario(int idUsuario)
        {
            return _obtenerHistorial(idUsuario);
        }

        public void RestaurarVersion(string modulo, int idVersion)
        {
            BLLHelper.ExigirAdministrador("err.bll.version.sin_permiso",
                "Solo un Administrador puede restaurar una versión histórica de un usuario.");

            _asegurarIntegridad();

            var memento = _obtenerVersion(idVersion) as BE.VersionUsuario;
            if (memento == null)
                throw new BE.AppException("err.bll.version.no_existe",
                    "La versión seleccionada no existe.");

            Restaurar(modulo, memento, $"ID {idVersion}");
        }

        private void Restaurar(string modulo, BE.VersionUsuario memento, string etiqueta)
        {
            string actor = SessionManager.GetInstance().Usuario.Username;

            BE.Usuario originator = _dalUsuario.ObtenerPorId(memento.IdUsuario);
            if (originator == null)
                throw new BE.AppException("err.bll.usuario.no_existe",
                    "El usuario de la versión ya no existe.");

            if (UsernameUsadoPorOtro(memento.UsernameSnapshot, memento.IdUsuario))
                throw new BE.AppException("err.bll.version.username_en_uso",
                    "No se puede restaurar esta versión: el nombre de usuario '{0}' ya lo usa otro usuario.",
                    memento.UsernameSnapshot);

            string diff    = DescribirRestauracion(originator, memento);
            string detalle = diff == null
                ? $"Restauración a versión {etiqueta}: sin cambios de datos."
                : $"Restauración a versión {etiqueta}: {diff}";

            originator.RestaurarDesde(memento);
            _dalUsuario.RestaurarVersion(memento);

            _guardarVersion(memento.IdUsuario, originator.CrearMemento(actor, detalle));

            _bitacora.Registrar(modulo,
                $"{BE.ActividadesBitacora.RestauracionAVersionPrefijo}{etiqueta}, usuario ID {memento.IdUsuario} ({memento.UsernameSnapshot})",
                BE.Criticidad.Alta);
        }

        public const long TamanoMaximoArchivo = 5L * 1024 * 1024;

        private const int LargoMaxUsername = 100, LargoMaxNombre = 100, LargoMaxApellido = 100, LargoMaxEmail = 200;

        public static string CarpetaVersiones =>
            GestorArchivos.Instancia.Carpeta(GestorArchivos.SubcarpetaVersiones);

        public static string PrepararCarpetaVersiones() =>
            GestorArchivos.Instancia.PrepararCarpeta(GestorArchivos.SubcarpetaVersiones);

        public static string NombreArchivoSugerido(string username, System.DateTime fecha,
                                                   string extension = FabricaSerializadores.ExtensionXml)
        {
            string nombre = string.IsNullOrWhiteSpace(username) ? "usuario" : username.Trim();
            return GestorArchivos.Instancia.NombreArchivoSugerido("versiones", nombre, fecha, extension);
        }

        public BE.HistorialUsuarioXml Exportar(string modulo, int idUsuario, string ruta)
        {
            ExigirAdministradorSerializacion();
            if (string.IsNullOrWhiteSpace(ruta))
                throw new BE.AppException("err.bll.version.xml.sin_ruta", "Indique el archivo de destino.");
            var serializador = FabricaSerializadores.Crear<BE.HistorialUsuarioXml>(ruta);

            BE.Usuario usuario = _dalUsuario.ObtenerPorId(idUsuario);
            if (usuario == null)
                throw new BE.AppException("err.bll.usuario.no_existe", "El usuario de la versión ya no existe.");

            var versiones = _obtenerHistorial(idUsuario) ?? new List<BE.VersionUsuario>();
            if (versiones.Count == 0)
                throw new BE.AppException("err.bll.version.xml.sin_versiones",
                    "El usuario '{0}' no tiene versiones guardadas para exportar.", usuario.Username);

            var archivo = new BE.HistorialUsuarioXml
            {
                Version          = BE.HistorialUsuarioXml.FormatoActual,
                Equipo           = System.Environment.MachineName,
                FechaExportacion = System.DateTime.Now,
                ExportadoPor     = SessionManager.GetInstance().Usuario.Username,
                IdUsuario        = usuario.Id,
                Username         = usuario.Username,
                Versiones        = versiones
            };
            try { serializador.GuardarArchivo(archivo, ruta); }
            catch (System.Exception ex) when (ex is System.IO.IOException || ex is System.UnauthorizedAccessException)
            {
                throw new BE.AppException("err.bll.version.xml.no_escribe",
                    "No se pudo guardar el archivo '{0}': {1}", System.IO.Path.GetFileName(ruta), ex.Message);
            }
            archivo.FormatoArchivo = serializador.Formato;

            RegistrarSerializacion(modulo,
                $"Exportación de versiones a {serializador.Formato}: {versiones.Count} versión(es) del usuario ID {usuario.Id} ({usuario.Username}) a '{System.IO.Path.GetFileName(ruta)}'");
            return archivo;
        }

        public BE.HistorialUsuarioXml Importar(string modulo, string ruta)
        {
            ExigirAdministradorSerializacion();
            if (string.IsNullOrWhiteSpace(ruta) || !System.IO.File.Exists(ruta))
                throw new BE.AppException("err.serial.no_existe", "No se encontró el archivo '{0}'.", ruta ?? "");
            if (new System.IO.FileInfo(ruta).Length > TamanoMaximoArchivo)
                throw new BE.AppException("err.bll.version.xml.muy_grande",
                    "El archivo supera el tamaño máximo admitido ({0} MB); no parece un historial de versiones.",
                    TamanoMaximoArchivo / (1024 * 1024));

            var serializador = FabricaSerializadores.Crear<BE.HistorialUsuarioXml>(ruta);
            BE.HistorialUsuarioXml archivo;
            try { archivo = serializador.LeerArchivo(ruta); }
            catch (System.Exception ex) when (ex is System.IO.IOException || ex is System.UnauthorizedAccessException)
            {
                throw new BE.AppException("err.bll.version.xml.no_lee",
                    "No se pudo leer el archivo '{0}': {1}", System.IO.Path.GetFileName(ruta), ex.Message);
            }
            ValidarArchivo(archivo);
            ValidarPertenencia(archivo);
            archivo.FormatoArchivo = serializador.Formato;

            RegistrarSerializacion(modulo,
                $"Importación de versiones desde {serializador.Formato}: {archivo.Versiones.Count} versión(es) del usuario ID {archivo.IdUsuario} ({archivo.Username}) desde '{System.IO.Path.GetFileName(ruta)}'");
            return archivo;
        }

        public void RestaurarVersionImportada(string modulo, BE.HistorialUsuarioXml archivo, int idVersion)
        {
            BLLHelper.ExigirAdministrador("err.bll.version.sin_permiso",
                "Solo un Administrador puede restaurar una versión histórica de un usuario.");

            _asegurarIntegridad();

            ValidarArchivo(archivo);
            ValidarPertenencia(archivo);

            var memento = archivo.Versiones.Find(v => v.Id == idVersion);
            if (memento == null)
                throw new BE.AppException("err.bll.version.no_existe",
                    "La versión seleccionada no existe.");

            Restaurar(modulo, memento,
                $"importada ID {idVersion} (archivo {archivo.FormatoArchivo ?? FabricaSerializadores.FormatoXml} del {archivo.FechaExportacion:dd/MM/yyyy HH:mm}, equipo {archivo.Equipo})");
        }

        internal static void ValidarArchivo(BE.HistorialUsuarioXml archivo)
        {
            if (archivo == null)
                throw new BE.AppException("err.serial.vacio", "El archivo está vacío.");
            SerializadorAbstracto.ExigirVersionFormato(archivo.Version, BE.HistorialUsuarioXml.FormatoActual);

            if (archivo.IdUsuario <= 0 || string.IsNullOrWhiteSpace(archivo.Username))
                throw new BE.AppException("err.bll.version.xml.incompleto",
                    "El archivo no indica a qué usuario pertenece (faltan el Id o el nombre de usuario).");
            if (archivo.Versiones == null || archivo.Versiones.Count == 0)
                throw new BE.AppException("err.bll.version.xml.vacio",
                    "El archivo no contiene versiones.");

            var ids = new HashSet<int>();
            foreach (var v in archivo.Versiones)
            {
                if (v == null || v.IdUsuario != archivo.IdUsuario || !ids.Add(v.Id))
                    throw new BE.AppException("err.bll.version.xml.inconsistente",
                        "El archivo es inconsistente: contiene versiones repetidas o de otro usuario.");
                if (string.IsNullOrWhiteSpace(v.UsernameSnapshot)
                    || v.UsernameSnapshot.Length > LargoMaxUsername
                    || (v.NombreSnapshot   ?? "").Length > LargoMaxNombre
                    || (v.ApellidoSnapshot ?? "").Length > LargoMaxApellido
                    || (v.EmailSnapshot    ?? "").Length > LargoMaxEmail)
                    throw new BE.AppException("err.bll.version.xml.dato_invalido",
                        "La versión ID {0} del archivo tiene datos inválidos (nombre de usuario vacío o valores demasiado largos).", v.Id);
            }
        }

        private void ValidarPertenencia(BE.HistorialUsuarioXml archivo)
        {
            BE.Usuario actual = _dalUsuario.ObtenerPorId(archivo.IdUsuario);
            if (actual == null)
                throw new BE.AppException("err.bll.version.xml.usuario_inexistente",
                    "El archivo pertenece al usuario '{0}' (ID {1}), que no existe en este sistema. No se puede importar.",
                    archivo.Username, archivo.IdUsuario);

            if (MismoNombre(actual.Username, archivo.Username)) return;

            var historial = _obtenerHistorial(actual.Id) ?? new List<BE.VersionUsuario>();
            if (historial.Exists(v => MismoNombre(v.UsernameSnapshot, archivo.Username))) return;

            throw new BE.AppException("err.bll.version.xml.otro_usuario",
                "El archivo pertenece al usuario '{0}' (ID {1}), pero en este sistema el ID {1} corresponde a '{2}' y su historial no registra el nombre '{0}'. Por seguridad no se importa: probablemente el archivo proviene de otra base de datos.",
                archivo.Username, archivo.IdUsuario, actual.Username);
        }

        private static bool MismoNombre(string a, string b) =>
            string.Equals((a ?? "").Trim(), (b ?? "").Trim(), System.StringComparison.OrdinalIgnoreCase);

        private static void ExigirAdministradorSerializacion() =>
            BLLHelper.ExigirAdministrador("err.bll.version.xml.sin_permiso",
                "Solo un Administrador puede exportar o importar las versiones de un usuario.");

        private void RegistrarSerializacion(string modulo, string actividad)
        {
            try { _bitacora.Registrar(modulo, actividad, BE.Criticidad.Media); }
            catch (System.Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.VersionUsuario] " + ex.Message); }
        }

        private bool UsernameUsadoPorOtro(string username, int idUsuario)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            var otros = new List<BE.Usuario>(_dalUsuario.ObtenerTodos());
            otros.AddRange(_dalUsuario.ObtenerArchivados());
            return otros.Exists(u => u.Id != idUsuario &&
                string.Equals((u.Username ?? "").Trim(), username.Trim(), System.StringComparison.OrdinalIgnoreCase));
        }

        private static string DescribirRestauracion(BE.Usuario actual, BE.VersionUsuario destino)
        {
            var partes = new System.Collections.Generic.List<string>();
            void Cmp(string campo, string viejo, string nuevo)
            {
                if (!string.Equals(viejo ?? "", nuevo ?? "", System.StringComparison.Ordinal))
                    partes.Add($"{campo}: '{viejo ?? ""}' → '{nuevo ?? ""}'");
            }
            Cmp("Usuario",  actual.Username, destino.UsernameSnapshot);
            Cmp("Nombre",   actual.Nombre,   destino.NombreSnapshot);
            Cmp("Apellido", actual.Apellido, destino.ApellidoSnapshot);
            Cmp("Email",    actual.Email,    destino.EmailSnapshot);

            string fechaVieja = actual.FechaNacimiento?.ToString("yyyy-MM-dd") ?? "";
            string fechaNueva = destino.FechaNacSnapshot?.ToString("yyyy-MM-dd") ?? "";
            if (!string.Equals(fechaVieja, fechaNueva, System.StringComparison.Ordinal))
                partes.Add($"Fecha nac.: '{fechaVieja}' → '{fechaNueva}'");

            return partes.Count == 0 ? null : string.Join("; ", partes);
        }
    }
}
