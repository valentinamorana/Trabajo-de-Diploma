namespace BE
{
    public static class Roles
    {
        public const string Administrador = "Administrador";

        public static bool EsAdministrador(string rolOPerfil) =>
            string.Equals(rolOPerfil, Administrador, System.StringComparison.OrdinalIgnoreCase);
    }
}
