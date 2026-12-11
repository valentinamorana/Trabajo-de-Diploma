namespace BE
{
    public static class ActividadesBitacora
    {
        public const string InicioSesion                   = "Inicio Sesion";
        public const string CierreSesion                   = "Cierre Sesion";
        public const string CambioContrasenaPropia         = "Cambio de Contrasena Propia";
        public const string BloqueoDeCuenta                = "Bloqueo de Cuenta";
        public const string IntentoFallidoLogin            = "Intento Fallido Login";
        public const string BajaLogicaUsuario              = "Baja Logica Usuario";
        public const string CambioDeRolDeUsuario           = "Cambio de Rol de Usuario";
        public const string DesbloqueoConClaveDeEmergencia = "Desbloqueo con Clave de Emergencia";
        public const string ModificacionDeUsuario          = "Modificación de Usuario";
        public const string PurgaUsuariosArchivados        = "Purga Usuarios Archivados";
        public const string ResetContrasena                = "Reset Contrasena";
        public const string SolicitudRecuperacionClave     = "Solicitud Recuperacion Clave";
        public const string CifradoEmailsClientes          = "Cifrado de emails de clientes";
        public const string ReactivacionVersionPrenda      = "Reactivación de versión de prenda";

        public const string BackupInstalacionLimpiaPrefijo = "Backup de instalación limpia (cifrado) generado: ";
        public const string BackupCifradoGeneradoPrefijo   = "Backup cifrado generado: ";
        public const string BackupEliminadoPrefijo         = "Backup eliminado: ";
        public const string BackupAutomaticoGeneradoPrefijo = "Backup automático generado: ";
        public const string BackupAutomaticoFallidoPrefijo  = "Backup automático fallido: ";
        public static string SufijoOrigenBackup(string origen) => $"(origen: {origen})";
        public const string BaseDeDatosRestauradaPrefijo   = "Base de datos restaurada desde ";
        public const string RestauracionFallidaPrefijo     = "Restauración de backup fallida: ";
        public const string BackupPrevioDemoPrefijo        = "Backup previo a restablecer los datos de demo generado: ";
        public const string DatosDemoRestablecidosPrefijo  = "Datos de demo restablecidos; backup previo: ";
        public const string BackupSinVerificacionPrefijo   = "Backup restaurado sin verificación de integridad (formato v1, sin HMAC): ";
        public const string DesbloqueoDeCuentaPrefijo      = "Desbloqueo de Cuenta: ";
        public const string AltaUsuarioPrefijo             = "Alta Usuario: ";
        public const string RestauracionAVersionPrefijo    = "Restauración a versión ";
    }
}
