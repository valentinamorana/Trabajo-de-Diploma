namespace BLL.Manejadores
{
    public class ResultadoRenovacion
    {
        public bool Resuelto { get; set; }

        public BE.EstadoRenovacion Estado { get; set; }

        public string Mensaje { get; set; }

        public string Clave { get; set; }

        public object[] Args { get; set; }

        public int IdRenovacion { get; set; }
    }
}
