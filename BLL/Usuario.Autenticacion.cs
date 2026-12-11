using Seguridad;
using Servicios;
using System;

namespace BLL
{
    public partial class Usuario
    {
        private const int MaxIntentosFallidos = 3;

        private static readonly int[] _minutosBloqueo = { 1, 5, 15, 60 };

        internal static Func<string, BE.FilaUsuarioDV> LectorEspejo =
            u => new DAL.EspejoUsuario().ObtenerPorUsername(u);

        private static (bool expirado, bool permanente, int minutosRestantes) EvaluarBloqueo(BE.Usuario u)
        {
            if (!u.FechaBloqueo.HasValue) return (false, true, 0);
            if (u.CantidadBloqueos <= 0 || u.CantidadBloqueos > _minutosBloqueo.Length)
                return (false, true, 0);

            int minutos = _minutosBloqueo[u.CantidadBloqueos - 1];
            double transcurridos = (DateTime.Now - u.FechaBloqueo.Value).TotalMinutes;
            if (transcurridos >= minutos) return (true, false, 0);
            return (false, false, (int)Math.Ceiling(minutos - transcurridos));
        }

        internal static string HuellaUsuario(string username)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] h = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes((username ?? "").Trim().ToLowerInvariant()));
                return BitConverter.ToString(h, 0, 4).Replace("-", "");
            }
        }

        private BE.LoginException CredencialesInvalidas() =>
            new BE.LoginException(BE.LoginException.TipoError.CredencialesInvalidas,
                "Usuario o contraseña incorrectos.",
                intentosRestantes: ContadorSesion.GetInstance().IntentosRestantes);

        public bool Login(string modulo, string username, string contraseña)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(contraseña))
                throw new BE.LoginException(BE.LoginException.TipoError.CamposVacios,
                    "Usuario y contraseña son obligatorios.");

            if (ContadorSesion.GetInstance().LimiteAlcanzado)
                throw new BE.LoginException(BE.LoginException.TipoError.LimiteAlcanzado,
                    "Demasiados intentos fallidos en esta sesión.\n" +
                    "Reinicie la aplicación para volver a intentarlo.");

            if (Configuracion.IntegridadComprometida)
                return LoginConIntegridadComprometida(modulo, username, contraseña);

            BE.Usuario usuario = usuarioDAL.ObtenerPorUsername(username);
            if (usuario == null)
            {
                Encriptador.VerificacionSenuelo(contraseña);
                ContadorSesion.GetInstance().RegistrarIntento();
                bitacora.RegistrarSinSesion(
                    modulo:     modulo ?? "Login",
                    actividad:  BE.ActividadesBitacora.IntentoFallidoLogin,
                    criticidad: BE.Criticidad.IntentosLogin,
                    detalle:    $"Intento de login para un usuario inexistente (huella {HuellaUsuario(username)}) " +
                                $"a las {DateTime.Now:HH:mm:ss}.");
                throw CredencialesInvalidas();
            }

            bool esValido = Encriptador.VerificarContrasena(contraseña, usuario.Contraseña);

            if (usuario.Bloqueado)
            {
                var (expirado, permanente, minutos) = EvaluarBloqueo(usuario);
                if (!expirado)
                {
                    ContadorSesion.GetInstance().RegistrarIntento();
                    if (!esValido)
                    {
                        RegistrarIntentoFallidoInterno(modulo, username, usuario.IntentosFallidos, usuario.Id);
                        throw CredencialesInvalidas();
                    }
                    if (permanente)
                        throw new BE.LoginException(BE.LoginException.TipoError.CuentaBloqueada,
                            $"La cuenta '{username}' está bloqueada.\n" +
                            "Contacte al Administrador (o use una clave de emergencia) para reactivarla.");
                    throw new BE.LoginException(BE.LoginException.TipoError.CuentaBloqueada,
                        $"La cuenta '{username}' está bloqueada temporalmente.\n" +
                        $"Reintente en {minutos} minuto(s) o use una clave de emergencia.");
                }

                usuarioDAL.AutoDesbloquear(usuario.Id);
                usuario.Bloqueado        = false;
                usuario.IntentosFallidos = 0;
            }

            if (esValido)
            {
                ContadorSesion.GetInstance().Resetear();
                usuarioDAL.ResetearIntentosFallidos(username);
                AbrirSesion(modulo, usuario);
                return true;
            }

            ContadorSesion.GetInstance().RegistrarIntento();
            int intentos = usuarioDAL.IncrementarIntentosFallidos(username) ?? (usuario.IntentosFallidos + 1);

            RegistrarIntentoFallidoInterno(modulo, username, intentos, usuario.Id);

            if (intentos >= MaxIntentosFallidos)
            {
                usuarioDAL.BloquearConTiempo(usuario.Id);
                RegistrarBloqueo(modulo, username, usuario.Id);
            }

            throw CredencialesInvalidas();
        }

        private void AbrirSesion(string modulo, BE.Usuario usuario)
        {
            usuario.Permisos = perfilesBLL.ObtenerPermisosEfectivos(usuario.Rol ?? usuario.Perfil);
            PermisosAccion.LimpiarCacheVigencia();
            SessionManager.Login(usuario);
            bitacora.Registrar(modulo, BE.ActividadesBitacora.InicioSesion, BE.Criticidad.None);
        }

        private bool LoginConIntegridadComprometida(string modulo, string username, string contraseña)
        {
            BE.FilaUsuarioDV fila = null;
            try { fila = LectorEspejo(username); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("[BLL.Usuario] Espejo: " + ex.Message); }

            bool filaIntegra = fila != null && fila.DVHAlmacenado.HasValue
                && Seguridad.CalculadorDV.Crear().CalcularDVH(fila.CamposParaDVH()) == fila.DVHAlmacenado.Value;

            bool esValido = filaIntegra
                ? Encriptador.VerificarContrasena(contraseña, fila.Clave)
                : Encriptador.VerificacionSenuelo(contraseña) && false;

            bool activo = filaIntegra && fila.Activo == "1" && fila.Estado == "1";
            if (!esValido || !activo)
            {
                ContadorSesion.GetInstance().RegistrarIntento();
                bitacora.RegistrarSinSesion(
                    modulo:     modulo ?? "Login",
                    actividad:  BE.ActividadesBitacora.IntentoFallidoLogin,
                    criticidad: BE.Criticidad.Alta,
                    idUsuario:  filaIntegra ? (int?)fila.Id : null,
                    detalle:    "Login rechazado con la integridad de datos comprometida " +
                                $"(huella {HuellaUsuario(username)}): " +
                                (filaIntegra ? "credenciales inválidas o cuenta inactiva en el espejo."
                                             : "el usuario no tiene una fila íntegra en el espejo de integridad.") +
                                $" {DateTime.Now:HH:mm:ss}.");
                throw CredencialesInvalidas();
            }

            ContadorSesion.GetInstance().Resetear();
            var usuario = new BE.Usuario
            {
                Id         = fila.Id,
                Username   = fila.Username,
                Contraseña = fila.Clave,
                Rol        = string.IsNullOrEmpty(fila.Rol) ? null : fila.Rol,
                Perfil     = string.IsNullOrEmpty(fila.Perfil) ? null : fila.Perfil,
                IdIdioma   = "ES"
            };
            usuario.Permisos = new System.Collections.Generic.List<BE.Permiso>();
            PermisosAccion.LimpiarCacheVigencia();
            SessionManager.Login(usuario);
            bitacora.RegistrarSinSesion(
                modulo:     modulo ?? "Login",
                actividad:  BE.ActividadesBitacora.InicioSesion,
                criticidad: BE.Criticidad.Alta,
                idUsuario:  usuario.Id,
                detalle:    $"Inicio de sesión de '{usuario.Username}' validado contra el espejo de integridad " +
                            $"(integridad comprometida) a las {DateTime.Now:HH:mm:ss}.");
            return true;
        }

        public void Logout(string modulo)
        {
            bitacora.Registrar(modulo, BE.ActividadesBitacora.CierreSesion, BE.Criticidad.None);
            SessionManager.Logout();
            PermisosAccion.LimpiarCacheVigencia();
        }

        public BE.Usuario ObtenerUsuarioActivo()
        {
            if (!SessionManager.IsLoggedIn) return null;
            return SessionManager.GetInstance().Usuario;
        }

        public DateTime? ObtenerFechaInicioSesion()
        {
            if (!SessionManager.IsLoggedIn) return null;
            return SessionManager.GetInstance().FechaInicio;
        }

        public void GuardarPreferenciaIdioma(int idUsuario, string idIdioma)
        {
            if (!SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada", "La sesión expiró. Vuelva a iniciar sesión.");
            var u = SessionManager.GetInstance().Usuario;
            if (u.Id != idUsuario)
                throw new BE.AppException("err.bll.usuario.preferencia_ajena",
                    "Solo puede cambiar su propia preferencia de idioma.");

            usuarioDAL.GuardarIdioma(idUsuario, idIdioma);
            u.IdIdioma = idIdioma;
        }

        private void RegistrarIntentoFallidoInterno(string modulo, string username,
                                                     int numeroIntento, int? idUsuario = null)
        {
            bitacora.RegistrarSinSesion(
                modulo:      modulo ?? "Login",
                actividad:   BE.ActividadesBitacora.IntentoFallidoLogin,
                criticidad:  BE.Criticidad.IntentosLogin,
                idUsuario:   idUsuario,
                detalle:     $"Intento fallido #{numeroIntento}/{MaxIntentosFallidos} " +
                             $"para '{username}' (ID: {idUsuario?.ToString() ?? "?"}) " +
                             $"a las {DateTime.Now:HH:mm:ss}.");
        }

        private void RegistrarBloqueo(string modulo, string username, int? idUsuario = null)
        {
            bitacora.RegistrarSinSesion(
                modulo:      modulo ?? "Login",
                actividad:   BE.ActividadesBitacora.BloqueoDeCuenta,
                criticidad:  BE.Criticidad.BloqueosCuenta,
                idUsuario:   idUsuario,
                detalle:     $"Cuenta '{username}' (ID: {idUsuario?.ToString() ?? "?"}) " +
                             $"bloqueada automáticamente tras {MaxIntentosFallidos} " +
                             $"intentos fallidos consecutivos a las {DateTime.Now:HH:mm:ss}.");
        }
    }
}
