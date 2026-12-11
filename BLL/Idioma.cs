using Servicios.Multiidioma;
using System;
using System.Collections.Generic;

namespace BLL
{
    public class IdiomaService
    {
        private readonly DAL.Idioma     dalIdioma     = new DAL.Idioma();
        private readonly DAL.Traduccion dalTraduccion = new DAL.Traduccion();
        private readonly DAL.Control    dalControl    = new DAL.Control();

        private static bool _seededThisSession = false;

        public List<Idioma> ObtenerIdiomasActivosComoIdioma()
        {
            var resultado = new List<Idioma>();
            foreach (var b in dalIdioma.ObtenerActivos())
                resultado.Add(new Idioma { Id = b.Codigo, Nombre = b.Nombre, EsDefault = b.EsDefault });
            return resultado;
        }

        public List<BE.Idioma> ObtenerTodosLosIdiomas()
        {
            return dalIdioma.ObtenerTodos();
        }

        public void CrearIdioma(string codigo, string nombre)
        {
            BLLHelper.ValidarPermiso(BE.Patentes.Usuarios);
            if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(nombre))
                throw new BE.AppException("err.bll.idioma.campos",
                    "El código y el nombre del idioma son obligatorios.");
            codigo = codigo.Trim().ToUpperInvariant();
            if (codigo.Length > 5)
                throw new BE.AppException("err.bll.idioma.codigo_largo",
                    "El código de idioma no puede superar los 5 caracteres.");
            if (dalIdioma.ExisteCodigo(codigo))
                throw new BE.AppException("err.bll.idioma.duplicado",
                    "Ya existe un idioma con el código '{0}'.", codigo);
            dalIdioma.Crear(codigo, nombre.Trim());
        }

        public void ModificarIdioma(int idIdioma, string nombre)
        {
            BLLHelper.ValidarPermiso(BE.Patentes.Usuarios);
            if (string.IsNullOrWhiteSpace(nombre))
                throw new BE.AppException("err.bll.idioma.nombre",
                    "El nombre del idioma es obligatorio.");
            dalIdioma.Modificar(idIdioma, nombre.Trim());
        }

        public void ActivarIdioma(int idIdioma)
        {
            BLLHelper.ValidarPermiso(BE.Patentes.Usuarios);
            dalIdioma.Activar(idIdioma);
        }

        public void DesactivarIdioma(int idIdioma)
        {
            BLLHelper.ValidarPermiso(BE.Patentes.Usuarios);
            dalIdioma.Desactivar(idIdioma);
        }

        public Dictionary<string, string> CargarTraducciones(string codigoIdioma)
        {
            try
            {
                if (!_seededThisSession)
                {
                    SeedearDesdeHardcode();
                    _seededThisSession = true;
                }

                return dalTraduccion.ObtenerDiccionario(codigoIdioma);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[BLL.Idioma.CargarTraducciones] {ex.Message}");
                return new Dictionary<string, string>();
            }
        }

        public List<BE.FilaTraduccion> ObtenerTraduccionesPorIdioma(int idIdioma)
        {
            return dalTraduccion.ObtenerPorIdioma(idIdioma);
        }

        public void GuardarTraduccion(int idControl, int idIdioma, string texto)
        {
            BLLHelper.ValidarPermiso(BE.Patentes.Usuarios);
            if (string.IsNullOrWhiteSpace(texto)) return;
            dalTraduccion.GuardarTraduccion(idControl, idIdioma, texto.Trim());
        }

        public List<BE.Control> ObtenerControles()
        {
            return dalControl.ObtenerTodos();
        }

        public int ContarTraduccionesFaltantes(int idIdioma)
        {
            int totalControles = dalControl.ObtenerTodos().Count;
            int conTexto = 0;
            foreach (var f in dalTraduccion.ObtenerPorIdioma(idIdioma))
                if (!string.IsNullOrWhiteSpace(f.Texto)) conTexto++;
            int faltantes = totalControles - conTexto;
            return faltantes < 0 ? 0 : faltantes;
        }

        public void SeedearDesdeHardcode()
        {
            try
            {
                var idiomas = Traductor.ObtenerIdiomas();

                foreach (var idioma in idiomas)
                {
                    var traducciones = Traductor.ObtenerTraduccionesHardcode(idioma);

                    var existentes = new HashSet<string>(
                        dalTraduccion.ObtenerDiccionario(idioma.Id).Keys, StringComparer.OrdinalIgnoreCase);

                    int? idIdioma = null;
                    foreach (var kv in traducciones)
                    {
                        if (existentes.Contains(kv.Key)) continue;
                        if (idIdioma == null)
                            idIdioma = dalIdioma.ObtenerOCrearPorCodigo(idioma.Id, idioma.Nombre);
                        string formulario = Traductor.InferirFormulario(kv.Key);
                        int idControl = dalTraduccion.ObtenerOCrearControl(kv.Key, formulario);
                        dalTraduccion.InsertarSiNoExiste(idControl, idIdioma.Value, kv.Value.Texto);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[BLL.Idioma.SeedearDesdeHardcode] {ex.Message}");
                throw;
            }
        }
    }
}
