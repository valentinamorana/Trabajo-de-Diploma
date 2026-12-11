using Seguridad;
using System.Collections.Generic;

namespace BLL
{
    public partial class Usuario
    {
        public const int DiasRetencionPurga = 365;

        public void Desbloquear(string modulo, int idUsuario, string usernameObjetivo)
        {
            ValidarEsAdministrador();

            Configuracion.AsegurarIntegridadUsuarios();

            new VersionUsuario().GrabarVersion(idUsuario,
                SessionManager.GetInstance().Usuario.Username,
                $"Snapshot antes de desbloqueo por '{SessionManager.GetInstance().Usuario.Username}'.");

            usuarioDAL.Desbloquear(idUsuario);

            bitacora.Registrar(modulo,
                $"{BE.ActividadesBitacora.DesbloqueoDeCuentaPrefijo}'{usernameObjetivo}'",
                BE.Criticidad.Alta);
        }

        public void Eliminar(string modulo, int idUsuario, string usernameObjetivo)
        {
            ValidarEsAdministrador();

            Configuracion.AsegurarIntegridadUsuarios();

            var admin = SessionManager.GetInstance().Usuario;

            var objetivo = usuarioDAL.ObtenerPorUsername(usernameObjetivo);
            string perfilObjetivo = objetivo?.Perfil ?? "";
            ValidarPuedeArchivar(perfilObjetivo, idUsuario, admin.Id,
                                 usuarioDAL.ContarAdministradoresActivos());

            new VersionUsuario().GrabarVersion(idUsuario, admin.Username,
                $"Snapshot antes de archivar (baja lógica) por '{admin.Username}'.");

            usuarioDAL.BajaLogica(idUsuario);

            bitacora.RegistrarSinSesion(
                modulo:     modulo,
                actividad:  BE.ActividadesBitacora.BajaLogicaUsuario,
                criticidad: BE.Criticidad.Alta,
                idUsuario:  admin.Id,
                detalle:    $"Admin '{admin.Username}' archivó al usuario '{usernameObjetivo}' (ID {idUsuario}) a las {System.DateTime.Now:HH:mm:ss}.");
        }

        public static void ValidarPuedeArchivar(string perfilObjetivo, int idObjetivo,
                                                 int idEnSesion, int adminsActivos)
        {
            if (idEnSesion == idObjetivo)
                throw new BE.AppException("err.bll.usuario.autobaja",
                    "No puede archivar su propio usuario mientras tiene la sesión abierta.");

            if (BE.Roles.EsAdministrador(perfilObjetivo)
                && adminsActivos <= 1)
                throw new BE.AppException("err.bll.usuario.ultimo_admin",
                    "No se puede archivar al último Administrador activo del sistema. " +
                    "Cree o active otro Administrador antes de archivar este.");
        }

        public List<BE.Usuario> ObtenerArchivados()
        {
            return usuarioDAL.ObtenerArchivados();
        }

        public List<BE.Usuario> ObtenerArchivadosParaPurga()
        {
            return usuarioDAL.ObtenerArchivadosParaPurga(DiasRetencionPurga);
        }

        public int PurgarArchivados(string modulo)
        {
            ValidarEsAdministrador();
            Configuracion.AsegurarIntegridadUsuarios();

            var purgables = usuarioDAL.ObtenerArchivadosParaPurga(DiasRetencionPurga);
            if (purgables.Count == 0) return 0;

            var admin = SessionManager.GetInstance().Usuario;
            int eliminados = 0;
            var conservados = new List<string>();
            var fallidos = new List<string>();
            foreach (var u in purgables)
            {
                try
                {
                    if (usuarioDAL.TieneRegistrosDeNegocio(u.Id)) { conservados.Add(u.Username); continue; }
                    usuarioDAL.EliminarFisico(u.Id);
                    eliminados++;
                }
                catch (System.Exception ex)
                {
                    fallidos.Add($"{u.Username} ({ex.Message})");
                }
            }

            string detalle = $"Admin '{admin.Username}' purgó definitivamente {eliminados} usuario(s) archivado(s) con más de {DiasRetencionPurga} días a las {System.DateTime.Now:HH:mm:ss}.";
            if (conservados.Count > 0)
                detalle += $" Se conservaron archivados {conservados.Count} por tener registros de promociones a su nombre: {string.Join(", ", conservados)}.";
            if (fallidos.Count > 0)
                detalle += $" No se pudieron eliminar: {string.Join("; ", fallidos)}.";
            bitacora.RegistrarSinSesion(
                modulo:     modulo,
                actividad:  BE.ActividadesBitacora.PurgaUsuariosArchivados,
                criticidad: BE.Criticidad.Alta,
                idUsuario:  admin.Id,
                detalle:    detalle);

            return eliminados;
        }
    }
}
