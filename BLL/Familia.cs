using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class Familia
    {
        private readonly DAL.Interfaces.IPermisoDAL permisoDAL;
        private Servicios.IRegistroBitacora _bitacoraLazy;
        private Servicios.IRegistroBitacora _bitacora => _bitacoraLazy ?? (_bitacoraLazy = Servicios.FabricaBitacora.CrearSistema());

        public Familia() : this(new DAL.Permiso()) { }
        public Familia(DAL.Interfaces.IPermisoDAL permisoDAL)
        {
            this.permisoDAL = permisoDAL;
        }

        private const string MenuGestion = "mnuUsuarios";

        private static bool EsAdminEnSesion()
        {
            return Seguridad.SessionManager.IsLoggedIn &&
                   Seguridad.SessionManager.GetInstance().Usuario.EsAdministrador;
        }

        private static void VerificarPuedeGestionar()
        {
            BLLHelper.ExigirGestionUsuarios();
        }

        private bool ConservaGestion(IEnumerable<int> ids)
        {
            var arbol = permisoDAL.ObtenerArbol();
            foreach (int id in ids)
            {
                var nodo = BuscarPorId(arbol, id, new HashSet<int>());
                if (nodo == null) continue;
                foreach (var pat in nodo.ObtenerPatentesEfectivas())
                    if (pat.NombreMenu == MenuGestion) return true;
            }
            return false;
        }

        private void ExigirSistemaConservaGestion(Action<List<BE.Componente>> mutarArbolSimulado)
        {
            List<BE.Componente> arbol;
            try { arbol = permisoDAL.ObtenerArbol(); }
            catch (Exception ex)
            {
                RegistrarGuardSaltado("ObtenerArbol", ex);
                return;
            }
            try { mutarArbolSimulado(arbol); }
            catch { }

            List<BE.Usuario> usuarios;
            try { usuarios = new Usuario().ObtenerTodos(); }
            catch (Exception ex)
            {
                RegistrarGuardSaltado("ObtenerTodos", ex);
                return;
            }

            if (!SistemaConservaGestion(arbol, usuarios))
                throw new BE.AppException("err.bll.familia.sistema_sin_gestion",
                    "Esta acción dejaría al sistema SIN NINGÚN usuario con acceso de Gestión de Usuarios. " +
                    "Asigne la gestión a otro rol o usuario antes de continuar.");
        }

        private void RegistrarGuardSaltado(string paso, Exception ex)
        {
            try
            {
                _bitacora.Registrar("Gestión de Perfiles",
                    $"Guard anti-lockout de administradores NO se pudo verificar (falló '{paso}'): {ex.Message}. " +
                    "La operación continuó sin este chequeo.",
                    BE.Criticidad.Alta);
            }
            catch { }
        }

        public static bool SistemaConservaGestion(IList<BE.Componente> arbol, IEnumerable<BE.Usuario> usuarios)
        {
            if (usuarios == null) return true;
            var raices = arbol ?? new List<BE.Componente>();

            bool hayUsuarios = false;
            foreach (var u in usuarios)
            {
                if (u == null) continue;
                hayUsuarios = true;
                if (u.EsAdministrador) return true;
                string rol = u.Rol ?? u.Perfil;
                if (string.IsNullOrWhiteSpace(rol)) continue;
                var nodo = BuscarRol(raices, rol, new HashSet<int>());
                if (nodo == null) continue;
                foreach (var pat in nodo.ObtenerPatentesEfectivas())
                    if (pat.NombreMenu == MenuGestion) return true;
            }
            return !hayUsuarios;
        }

        private static IEnumerable<BE.Familia> TodasLasFamilias(IList<BE.Componente> nodos)
        {
            var acc = new List<BE.Familia>();
            var vis = new HashSet<int>();
            void Rec(IList<BE.Componente> ns)
            {
                foreach (var n in ns)
                {
                    if (n.Id != 0 && !vis.Add(n.Id)) continue;
                    if (n is BE.Familia f) { acc.Add(f); Rec(f.Hijos); }
                }
            }
            Rec(nodos);
            return acc;
        }

        public List<string> ObtenerRoles()
        {
            return permisoDAL.ObtenerRoles();
        }

        public List<BE.Componente> ObtenerArbol()
        {
            return permisoDAL.ObtenerArbol();
        }

        public List<BE.Permiso> ObtenerPermisosEfectivos(string rol)
        {
            var resultado = new Dictionary<int, BE.Permiso>();
            if (string.IsNullOrWhiteSpace(rol)) return new List<BE.Permiso>();

            List<BE.Componente> arbol = permisoDAL.ObtenerArbol();
            BE.Componente nodoRol = BuscarRol(arbol, rol, new HashSet<int>());

            if (nodoRol != null)
            {
                foreach (var pat in nodoRol.ObtenerPatentesEfectivas())
                    if (!resultado.ContainsKey(pat.Id))
                        resultado[pat.Id] = new BE.Permiso
                        {
                            Id = pat.Id, Nombre = pat.Nombre, NombreMenu = pat.NombreMenu, Estado = true
                        };
            }
            return new List<BE.Permiso>(resultado.Values);
        }

        public List<BE.Familia> ObtenerFamiliasDisponibles()
        {
            var lista = new List<BE.Familia>();
            RecolectarPorTipo(permisoDAL.ObtenerArbol(), lista, null, new HashSet<int>());
            return lista;
        }

        public List<BE.Patente> ObtenerPatentesDisponibles()
        {
            var lista = new List<BE.Patente>();
            RecolectarPorTipo(permisoDAL.ObtenerArbol(), null, lista, new HashSet<int>());
            return lista;
        }

        public HashSet<int> ObtenerIdsDirectosDelRol(string rol)
        {
            int idRol = permisoDAL.ObtenerIdRol(rol);
            var set = new HashSet<int>();
            if (idRol == 0) return set;
            foreach (int id in permisoDAL.ObtenerIdsHijos(idRol)) set.Add(id);
            return set;
        }

        public (int Agregados, int Quitados) GuardarAsignacionRol(string rol, IEnumerable<int> idsSeleccionados)
        {
            VerificarPuedeGestionar();
            int idRol = permisoDAL.ObtenerIdRol(rol);
            if (idRol == 0)
                throw new BE.AppException("err.bll.rol_inexistente",
                    "El rol '{0}' no existe como nodo del árbol de permisos. Vuelva a abrir la pantalla.", rol);

            var seleccion = new HashSet<int>(idsSeleccionados ?? new List<int>());
            var actuales  = ObtenerIdsDirectosDelRol(rol);

            if (!EsAdminEnSesion())
            {
                var u = Seguridad.SessionManager.GetInstance().Usuario;
                string rolPropio = u.Rol ?? u.Perfil;
                if (string.Equals(rol, rolPropio, StringComparison.OrdinalIgnoreCase))
                {
                    if (!ConservaGestion(seleccion))
                        throw new BE.AppException("err.bll.familia.autobloqueo",
                            "No puede quitarse a sí mismo el acceso de Gestión de Usuarios de su propio rol.");

                    var arbolActual = permisoDAL.ObtenerArbol();
                    if (!NoEscalaPrivilegios(PatentesDeConjunto(arbolActual, actuales),
                                             PatentesDeConjunto(arbolActual, seleccion)))
                        throw new BE.AppException("err.bll.familia.autoescalacion",
                            "No puede agregarse a sí mismo permisos que su rol no tiene hoy, editando " +
                            "su propio rol. Pídale a otro administrador que lo haga.");
                }
            }

            ExigirSistemaConservaGestion(arbol =>
            {
                var rolNodo = BuscarPorId(arbol, idRol, new HashSet<int>()) as BE.Familia;
                if (rolNodo == null) return;
                rolNodo.VaciarHijos();
                foreach (int id in seleccion)
                {
                    var h = BuscarPorId(arbol, id, new HashSet<int>());
                    if (h != null) { try { rolNodo.AgregarHijo(h); } catch { } }
                }
            });

            var aAgregar = new List<int>();
            foreach (int idHijo in seleccion)
                if (!actuales.Contains(idHijo)) aAgregar.Add(idHijo);
            foreach (int idHijo in aAgregar)
                ValidarSinCiclo(idRol, idHijo);

            int agregados = 0, quitados = 0;

            foreach (int idHijo in aAgregar)
            {
                permisoDAL.AgregarRelacion(idRol, idHijo);
                agregados++;
            }
            foreach (int idHijo in actuales)
            {
                if (seleccion.Contains(idHijo)) continue;
                permisoDAL.QuitarRelacion(idRol, idHijo);
                quitados++;
            }

            _bitacora.Registrar("Gestión de Perfiles",
                $"Asignación del rol '{rol}' actualizada: +{agregados} / -{quitados}",
                BE.Criticidad.Alta);

            if (agregados > 0 || quitados > 0)
                GrabarVersionesUsuariosConRol(rol,
                    Seguridad.SessionManager.GetInstance().Usuario.Username,
                    $"Permisos del rol '{rol}' modificados: +{agregados} / -{quitados}");

            return (agregados, quitados);
        }

        public int CrearRol(string nombre)
        {
            VerificarPuedeGestionar();
            ValidarNombre(nombre);
            if (permisoDAL.ObtenerIdRol(nombre) != 0)
                throw new BE.AppException("err.bll.rol_duplicado", "Ya existe un rol llamado '{0}'.", nombre);
            int id = permisoDAL.AltaComponente(nombre, null, esFamilia: true, esRol: true, tipoComponente: "Rol");
            _bitacora.Registrar("Gestión de Perfiles", $"Rol creado: '{nombre}'", BE.Criticidad.Alta);
            return id;
        }

        public void RenombrarComponente(int idPermiso, string nombre, string nombreMenu)
        {
            VerificarPuedeGestionar();
            ValidarNombre(nombre);
            var nodo = BuscarPorId(permisoDAL.ObtenerArbol(), idPermiso, new HashSet<int>());
            if (nodo is BE.Patente pat &&
                !string.Equals(pat.NombreMenu ?? "", nombreMenu ?? "", StringComparison.Ordinal))
                throw new BE.AppException("err.bll.familia.patente_nombremenu",
                    "No se puede cambiar el identificador de menú de una patente: define qué permiso otorga.");
            if (nodo is BE.Patente p2) nombreMenu = p2.NombreMenu;

            bool esRol = nodo != null && !(nodo is BE.Patente) && permisoDAL.ObtenerIdRol(nodo.Nombre) == idPermiso;
            if (esRol && !string.Equals(nodo.Nombre, nombre, StringComparison.Ordinal))
            {
                if (!string.Equals(nodo.Nombre, nombre, StringComparison.OrdinalIgnoreCase) && permisoDAL.ObtenerIdRol(nombre) != 0)
                    throw new BE.AppException("err.bll.rol_duplicado", "Ya existe un rol llamado '{0}'.", nombre);
                int usuarios = permisoDAL.ContarUsuariosPorRol(nodo.Nombre);
                if (usuarios > 0)
                    throw new BE.AppException("err.bll.rol_renombrar_en_uso",
                        "No se puede renombrar el rol '{0}': está asignado a {1} usuario(s) ({2}). " +
                        "Reasigne esos usuarios a otro rol antes de renombrarlo.",
                        nodo.Nombre, usuarios, string.Join(", ", permisoDAL.ObtenerUsuariosPorRol(nodo.Nombre)));
            }

            permisoDAL.ModificarComponente(idPermiso, nombre, nombreMenu);
            _bitacora.Registrar("Gestión de Perfiles", $"Componente {idPermiso} modificado a '{nombre}'", BE.Criticidad.Media);
        }

        public void AgregarComponente(int idPadre, int idHijo)
        {
            VerificarPuedeGestionar();
            if (idPadre == idHijo)
                throw new BE.AppException("err.bll.ciclo", "Un componente no puede contenerse a sí mismo.");
            ExigirNoAutoescalar(idPadre, idHijo);
            ValidarSinCiclo(idPadre, idHijo);
            permisoDAL.AgregarRelacion(idPadre, idHijo);
            _bitacora.Registrar("Gestión de Perfiles", $"Relación creada {idPadre}→{idHijo}", BE.Criticidad.Alta);
        }

        public void QuitarComponente(int idPadre, int idHijo)
        {
            VerificarPuedeGestionar();
            ExigirSistemaConservaGestion(arbol =>
            {
                var padre = BuscarPorId(arbol, idPadre, new HashSet<int>()) as BE.Familia;
                var hijo  = BuscarPorId(arbol, idHijo,  new HashSet<int>());
                if (padre != null && hijo != null) padre.QuitarHijo(hijo);
            });
            permisoDAL.QuitarRelacion(idPadre, idHijo);
            _bitacora.Registrar("Gestión de Perfiles", $"Relación quitada {idPadre}→{idHijo}", BE.Criticidad.Alta);
        }

        public void EliminarRol(string rol)
        {
            VerificarPuedeGestionar();
            int idRol = permisoDAL.ObtenerIdRol(rol);
            if (idRol == 0)
                throw new BE.AppException("err.bll.rol_inexistente", "El rol '{0}' no existe.", rol);

            int usuarios = permisoDAL.ContarUsuariosPorRol(rol);
            if (usuarios > 0)
            {
                var nombres = permisoDAL.ObtenerUsuariosPorRol(rol);
                throw new BE.AppException("err.bll.rol_en_uso",
                    "No se puede eliminar el rol '{0}': está asignado a {1} usuario(s) ({2}). " +
                    "Reasigne esos usuarios a otro rol antes de eliminarlo.",
                    rol, usuarios, string.Join(", ", nombres));
            }

            ExigirSistemaConservaGestion(arbol =>
            {
                var objetivo = BuscarPorId(arbol, idRol, new HashSet<int>());
                if (objetivo == null) return;
                foreach (var fam in TodasLasFamilias(arbol)) fam.QuitarHijo(objetivo);
                for (int i = arbol.Count - 1; i >= 0; i--)
                    if (arbol[i].Id == idRol) arbol.RemoveAt(i);
            });

            permisoDAL.BajaComponente(idRol);
            _bitacora.Registrar("Gestión de Perfiles", $"Rol eliminado: '{rol}'", BE.Criticidad.Alta);
        }

        public void EliminarComponente(int idPermiso)
        {
            VerificarPuedeGestionar();
            permisoDAL.BajaComponente(idPermiso);
            _bitacora.Registrar("Gestión de Perfiles", $"Componente {idPermiso} eliminado", BE.Criticidad.Alta);
        }

        private void GrabarVersionesUsuariosConRol(string rol, string actor, string detalle)
        {
            try
            {
                var bllUsr = new Usuario();
                var bllVer = new VersionUsuario();
                foreach (var u in bllUsr.ObtenerTodos())
                    if (string.Equals(u.Perfil, rol, StringComparison.OrdinalIgnoreCase))
                        bllVer.GrabarVersion(u.Id, actor, detalle);
            }
            catch (Exception ex)
            {
                _bitacora.Registrar("Gestión de Perfiles",
                    $"Error al grabar snapshots de usuarios con rol '{rol}': {ex.Message}",
                    BE.Criticidad.Alta);
            }
        }

        private void ExigirNoAutoescalar(int idPadre, int idHijo)
        {
            if (EsAdminEnSesion()) return;
            var u = Seguridad.SessionManager.GetInstance().Usuario;
            string rolPropio = u.Rol ?? u.Perfil;
            var arbol = permisoDAL.ObtenerArbol();
            var nodoRol = BuscarRol(arbol, rolPropio, new HashSet<int>());
            if (nodoRol == null) return;

            var subarbol = new HashSet<int>();
            RecolectarIds(nodoRol, subarbol);
            if (!subarbol.Contains(idPadre)) return;

            var antes   = new HashSet<int>(nodoRol.ObtenerPatentesEfectivas().Select(p => p.Id));
            var despues = new HashSet<int>(antes);
            var hijo = BuscarPorId(arbol, idHijo, new HashSet<int>());
            if (hijo != null) foreach (var p in hijo.ObtenerPatentesEfectivas()) despues.Add(p.Id);

            if (!NoEscalaPrivilegios(antes, despues))
                throw new BE.AppException("err.bll.familia.autoescalacion",
                    "No puede agregarse a sí mismo permisos que su rol no tiene hoy, editando " +
                    "su propio rol. Pídale a otro administrador que lo haga.");
        }

        private static void RecolectarIds(BE.Componente nodo, HashSet<int> ids)
        {
            if (nodo == null || !ids.Add(nodo.Id)) return;
            foreach (var h in nodo.Hijos ?? new List<BE.Componente>()) RecolectarIds(h, ids);
        }

        public static bool NoEscalaPrivilegios(IEnumerable<int> patentesAntes, IEnumerable<int> patentesDespues)
        {
            var antes = new HashSet<int>(patentesAntes);
            foreach (int id in patentesDespues)
                if (!antes.Contains(id)) return false;
            return true;
        }

        private static HashSet<int> PatentesDeConjunto(List<BE.Componente> arbol, IEnumerable<int> ids)
        {
            var resultado = new HashSet<int>();
            foreach (int id in ids)
            {
                var nodo = BuscarPorId(arbol, id, new HashSet<int>());
                if (nodo == null) continue;
                foreach (var pat in nodo.ObtenerPatentesEfectivas())
                    resultado.Add(pat.Id);
            }
            return resultado;
        }

        private static void ValidarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new BE.AppException("err.bll.nombre_vacio", "El nombre no puede estar vacío.");
        }

        private void ValidarSinCiclo(int idPadre, int idHijo)
        {
            List<BE.Componente> arbol = permisoDAL.ObtenerArbol();
            var padre = BuscarPorId(arbol, idPadre, new HashSet<int>()) as BE.Familia;
            var hijo  = BuscarPorId(arbol, idHijo,  new HashSet<int>());
            if (padre == null)
                throw new BE.AppException("err.bll.padre_invalido",
                    "El nodo padre no admite hijos (no es Familia ni Rol).");
            if (hijo == null) return;
            try { padre.AgregarHijo(hijo); }
            catch (InvalidOperationException ex)
            {
                throw new BE.AppException("err.bll.ciclo", ex.Message);
            }
        }

        private static BE.Rol BuscarRol(IList<BE.Componente> nodos, string nombre, HashSet<int> visit)
        {
            foreach (var nodo in nodos)
            {
                if (nodo.Id != 0 && !visit.Add(nodo.Id)) continue;
                if (nodo is BE.Rol rol &&
                    string.Equals(rol.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
                    return rol;
                if (nodo is BE.Familia fam)
                {
                    var encontrado = BuscarRol(fam.Hijos, nombre, visit);
                    if (encontrado != null) return encontrado;
                }
            }
            return null;
        }

        private static BE.Componente BuscarPorId(IList<BE.Componente> nodos, int id, HashSet<int> visit)
        {
            foreach (var nodo in nodos)
            {
                if (nodo.Id == id) return nodo;
                if (nodo.Id != 0 && !visit.Add(nodo.Id)) continue;
                if (nodo is BE.Familia fam)
                {
                    var encontrado = BuscarPorId(fam.Hijos, id, visit);
                    if (encontrado != null) return encontrado;
                }
            }
            return null;
        }

        private static void RecolectarPorTipo(IList<BE.Componente> nodos,
            List<BE.Familia> familias, List<BE.Patente> patentes, HashSet<int> visit)
        {
            foreach (var nodo in nodos)
            {
                if (nodo.Id != 0 && !visit.Add(nodo.Id)) continue;
                if (nodo is BE.Patente pat)
                {
                    if (patentes != null && !patentes.Exists(x => x.Id == pat.Id)) patentes.Add(pat);
                }
                else if (nodo is BE.Familia fam)
                {
                    if (!(nodo is BE.Rol) && familias != null && !familias.Exists(x => x.Id == fam.Id))
                        familias.Add(fam);
                    RecolectarPorTipo(fam.Hijos, familias, patentes, visit);
                }
            }
        }

        private static void MarcarTodasAsignadas(BE.Familia fam, HashSet<int> visit)
        {
            if (fam.Id != 0 && !visit.Add(fam.Id)) return;
            foreach (var hijo in fam.Hijos)
            {
                if (hijo is BE.Patente pat) pat.Asignado = true;
                else if (hijo is BE.Familia sub) MarcarTodasAsignadas(sub, visit);
            }
        }
    }
}
