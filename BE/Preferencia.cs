namespace BE
{
    public class Preferencia
    {
        public int    IdUsuario      { get; set; }
        public string FuenteFamilia  { get; set; } = "Segoe UI";
        public string FuenteTamano   { get; set; } = "Normal";
        public string Tema           { get; set; } = "Claro";
        public string FormatoFecha   { get; set; } = "dd/MM/yyyy";
        public bool   Notificaciones { get; set; } = true;

        public float TamanoEnPuntos()
        {
            switch ((FuenteTamano ?? "Normal").Trim().ToLowerInvariant())
            {
                case "chico":  return 8f;
                case "grande": return 11f;
                default:       return 9f;
            }
        }

        public bool EsOscuro =>
            string.Equals(Tema, "Oscuro", System.StringComparison.OrdinalIgnoreCase);
    }
}
