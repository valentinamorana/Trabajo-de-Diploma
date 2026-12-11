namespace BE
{
    public class UmbralComercial
    {
        public string Clave { get; set; }
        public decimal Valor { get; set; }
        public decimal PorDefecto { get; set; }
        public decimal Minimo { get; set; }
        public decimal Maximo { get; set; }
        public int Decimales { get; set; }
        public TextoTraducible Nombre { get; set; }
        public TextoTraducible Explicacion { get; set; }
    }
}
