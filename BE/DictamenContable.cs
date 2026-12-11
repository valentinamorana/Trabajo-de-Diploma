using System;

namespace BE
{
    public class DictamenContable
    {
        public int IdDictamen { get; set; }
        public int IdPromocion { get; set; }
        public int IdUsuario { get; set; }
        public bool Aprobada { get; set; }
        public string Observacion { get; set; }
        public DateTime Fecha { get; set; }

        public string NombreUsuario { get; set; }
    }
}
