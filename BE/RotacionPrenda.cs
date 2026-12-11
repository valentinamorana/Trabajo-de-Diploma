namespace BE
{
    public class RotacionPrenda
    {
        public int IdPrenda { get; set; }
        public string NombrePrenda { get; set; }
        public string Categoria { get; set; }
        public int CantidadPedidos { get; set; }

        public string Motivo { get; set; }

        public string Clave { get; set; }

        public object[] Args { get; set; }
    }
}
