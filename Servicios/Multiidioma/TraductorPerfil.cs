namespace Servicios.Multiidioma
{
    public static class TraductorPerfil
    {
        public static string Nombre(string perfil)
        {
            if (string.IsNullOrEmpty(perfil)) return "-";

            var t = Traductor.ObtenerTraducciones(GestorIdioma.IdiomaActual);
            string Key(string k) => t.ContainsKey(k) ? t[k].Texto : null;

            switch (perfil)
            {
                case "Administrador":        return Key("perfil.administrador")     ?? perfil;
                case "Auditor":              return Key("perfil.auditor")           ?? perfil;
                case "GerenteComercial":     return Key("perfil.gerentecomercial")  ?? perfil;
                case "Vendedor":             return Key("perfil.vendedor")          ?? perfil;
                case "GerenteInventario":    return Key("perfil.gerenteinventario") ?? perfil;
                case "OperadorLogistico":    return Key("perfil.operadorlogistico") ?? perfil;
                case "Deposito":             return Key("perfil.deposito")          ?? perfil;
                case "Caja":                 return Key("perfil.caja")              ?? perfil;
                case "AdministracionComercial": return Key("perfil.administracioncomercial") ?? perfil;
                case "Contabilidad":            return Key("perfil.contabilidad")            ?? perfil;
                default:                     return perfil;
            }
        }
    }
}
