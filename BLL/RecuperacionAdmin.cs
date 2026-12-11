using Seguridad;
using Servicios;
using System;
using System.Collections.Generic;

namespace BLL
{
    public class RecuperacionAdmin
    {
        private readonly DAL.Interfaces.IUsuarioDAL           usuarioDAL;
        private readonly DAL.Interfaces.IClaveRecuperacionDAL claveDAL;
        private readonly Servicios.IRegistroBitacora bitacora = Servicios.FabricaBitacora.CrearSistema();

        public RecuperacionAdmin() : this(new DAL.Usuario(), new DAL.ClaveRecuperacion()) { }
        public RecuperacionAdmin(DAL.Interfaces.IUsuarioDAL usuarioDAL,
                                 DAL.Interfaces.IClaveRecuperacionDAL claveDAL)
        {
            this.usuarioDAL = usuarioDAL;
            this.claveDAL   = claveDAL;
        }

        public static string GenerarClavesEmergencia(int cantidad)
        {
            var dal    = new DAL.ClaveRecuperacion();
            var planas = new List<string>();
            for (int i = 0; i < cantidad; i++)
            {
                string clave = GeneradorCredenciales.GenerarClaveRecuperacion();
                planas.Add(clave);
                dal.Insertar(Encriptador.Hash(clave));
            }
            return GeneradorCredenciales.ExportarClavesRecuperacion(planas);
        }

        public int ContarClavesDisponibles()
        {
            return claveDAL.ContarDisponibles();
        }

        public bool ValidarClaveMaestra(string clave)
        {
            if (string.IsNullOrEmpty(clave)) return false;
            string hashMaestra =
                System.Configuration.ConfigurationManager.AppSettings["MasterRecoveryKeyHash"];
            return !string.IsNullOrEmpty(hashMaestra) &&
                   Encriptador.VerificarContrasena(clave, hashMaestra);
        }

        public bool DesbloquearConClave(string modulo, string username, string clavePlana)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(clavePlana))
                throw new BE.AppException("err.bll.emergencia.campos",
                    "Ingrese su usuario y una clave de emergencia.");

            string user  = username.Trim();
            string clave = clavePlana.Trim().ToUpperInvariant();

            if (ContadorSesion.GetInstance().LimiteAlcanzado)
                throw new BE.AppException("err.bll.emergencia.limite",
                    "Demasiados intentos fallidos en esta sesión. Reinicie la aplicación para volver a intentarlo.");

            var disponibles = claveDAL.ObtenerDisponibles();
            if (disponibles.Count == 0)
                throw new BE.AppException("err.bll.emergencia.sin_claves",
                    "No quedan claves de emergencia. Pídale a otro Administrador que genere un nuevo set.");

            int idClave = -1;
            foreach (var kv in disponibles)
                if (Encriptador.VerificarContrasena(clave, kv.Value)) { idClave = kv.Key; break; }

            if (idClave < 0)
            {
                ContadorSesion.GetInstance().RegistrarIntento();
                bitacora.RegistrarSinSesion(
                    modulo:     modulo ?? "Login",
                    actividad:  "Clave de emergencia inválida",
                    criticidad: BE.Criticidad.Alta,
                    detalle:    $"Intento de desbloqueo con una clave de emergencia inválida (usuario: huella " +
                                $"{Usuario.HuellaUsuario(user)}) a las {DateTime.Now:HH:mm:ss}.");
                throw new BE.AppException("err.bll.emergencia.invalida",
                    "Usuario o clave de emergencia inválidos.");
            }

            var usuario = usuarioDAL.ObtenerPorUsername(user);
            if (usuario == null)
                throw new BE.AppException("err.bll.emergencia.invalida",
                    "Usuario o clave de emergencia inválidos.");

            if (!usuario.EsAdministrador)
                throw new BE.AppException("err.bll.emergencia.solo_admin",
                    "Las claves de emergencia solo desbloquean cuentas de Administrador.");

            if (!usuario.Bloqueado)
                throw new BE.AppException("err.bll.emergencia.no_bloqueada",
                    "La cuenta no está bloqueada: puede iniciar sesión normalmente.");

            if (!claveDAL.MarcarUsada(idClave, user))
                throw new BE.AppException("err.bll.emergencia.invalida",
                    "Usuario o clave de emergencia inválidos.");

            usuarioDAL.Desbloquear(usuario.Id);

            ContadorSesion.GetInstance().Resetear();

            bitacora.RegistrarSinSesion(
                modulo:     modulo ?? "Login",
                actividad:  BE.ActividadesBitacora.DesbloqueoConClaveDeEmergencia,
                criticidad: BE.Criticidad.Alta,
                idUsuario:  usuario.Id,
                detalle:    $"La cuenta '{user}' se autodesbloqueó con una clave de emergencia a las {DateTime.Now:HH:mm:ss}. Claves restantes: {claveDAL.ContarDisponibles()}.");
            return true;
        }
    }
}
