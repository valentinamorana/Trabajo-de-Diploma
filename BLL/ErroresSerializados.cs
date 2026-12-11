using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Servicios.Serializacion;

namespace BLL
{
    public class ErroresSerializados
    {
        public const long TamanoMaximoArchivo = VersionUsuario.TamanoMaximoArchivo;

        private readonly Servicios.IRegistroBitacora _bitacora;

        public ErroresSerializados() : this(Servicios.FabricaBitacora.CrearSistema()) { }
        internal ErroresSerializados(Servicios.IRegistroBitacora bitacora) { _bitacora = bitacora; }

        public List<BE.RegistroError> ObtenerRegistrados()
        {
            PermisosAccion.Exigir(BE.Patentes.Auditoria, BE.Patentes.Auditoria);
            return RegistroErrores.ObtenerTodos();
        }

        public List<BE.RegistroError> Importar(string modulo, string ruta)
        {
            PermisosAccion.Exigir(BE.Patentes.Auditoria, BE.Patentes.Auditoria);
            string formato = FabricaSerializadores.Formato(ruta);
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                throw new BE.AppException("err.serial.no_existe", "No se encontró el archivo '{0}'.", ruta ?? "");
            if (new FileInfo(ruta).Length > TamanoMaximoArchivo)
                throw new BE.AppException("err.bll.errores.muy_grande",
                    "El archivo supera el tamaño máximo admitido ({0} MB); no parece un archivo de errores de WardrobeFlow.",
                    TamanoMaximoArchivo / (1024 * 1024));

            BE.LibroErrores libro;
            try { libro = RegistroErrores.LeerArchivo(ruta); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new BE.AppException("err.bll.version.xml.no_lee",
                    "No se pudo leer el archivo '{0}': {1}", Path.GetFileName(ruta), ex.Message);
            }
            if (libro.Errores.Any(e => e == null))
                throw new BE.AppException("err.bll.errores.inconsistente",
                    "El archivo es inconsistente: contiene registros de error vacíos.");

            var errores = libro.Errores.OrderByDescending(e => e.Fecha).ToList();
            Registrar(modulo, $"Importación de errores serializados desde {formato}: {errores.Count} registro(s) desde '{Path.GetFileName(ruta)}'");
            return errores;
        }

        public string Exportar(string modulo, List<BE.RegistroError> errores, string ruta)
        {
            PermisosAccion.Exigir(BE.Patentes.Auditoria, BE.Patentes.Auditoria);
            if (errores == null || errores.Count == 0)
                throw new BE.AppException("err.serial.sin_datos", "No hay errores para exportar.");
            if (string.IsNullOrWhiteSpace(ruta))
                throw new BE.AppException("err.bll.version.xml.sin_ruta", "Indique el archivo de destino.");

            string formato;
            try { formato = RegistroErrores.Exportar(errores, ruta); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new BE.AppException("err.bll.version.xml.no_escribe",
                    "No se pudo guardar el archivo '{0}': {1}", Path.GetFileName(ruta), ex.Message);
            }
            Registrar(modulo, $"Exportación de errores serializados a {formato}: {errores.Count} registro(s) a '{Path.GetFileName(ruta)}'");
            return formato;
        }

        private void Registrar(string modulo, string actividad)
        {
            try { _bitacora.Registrar(modulo, actividad, BE.Criticidad.Baja); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.ErroresSerializados] " + ex.Message); }
        }
    }
}
