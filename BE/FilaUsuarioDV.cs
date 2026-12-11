namespace BE
{
    public class FilaUsuarioDV
    {
        public int    Id               { get; set; }
        public string Username         { get; set; }
        public string Clave            { get; set; }
        public string Rol              { get; set; }
        public string Perfil           { get; set; }
        public string Estado           { get; set; }
        public string IntentosFallidos { get; set; }
        public string Activo              { get; set; }
        public string RequiereCambioClave { get; set; }
        public string CantidadBloqueos    { get; set; }
        public string FechaBloqueo        { get; set; }
        public int?   DVHAlmacenado    { get; set; }

        public string[] CamposParaDVH()
        {
            return new[]
            {
                Id.ToString(System.Globalization.CultureInfo.InvariantCulture), Username, Clave, Rol ?? "", Perfil, Estado, IntentosFallidos,
                Activo ?? "", RequiereCambioClave ?? "", CantidadBloqueos ?? "", FechaBloqueo ?? ""
            };
        }
    }
}
