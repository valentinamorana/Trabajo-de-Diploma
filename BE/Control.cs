namespace BE
{
    public class Control
    {
        public int    IdControl  { get; set; }
        public string Clave      { get; set; }
        public string Formulario { get; set; }

        public override string ToString() => Clave;
    }
}
