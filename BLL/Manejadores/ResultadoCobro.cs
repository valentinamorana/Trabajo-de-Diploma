namespace BLL.Manejadores
{
    public class ResultadoCobro
    {
        public bool Resuelto { get; set; }

        public BE.EstadoCobro Estado { get; set; }

        public string Mensaje { get; set; }

        public string Clave { get; set; }

        public object[] Args { get; set; }

        public int IdCobro { get; set; }

        public string NumeroComprobante { get; set; }
    }
}
