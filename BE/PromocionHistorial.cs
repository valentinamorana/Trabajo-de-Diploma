using System;

namespace BE
{
    public class PromocionHistorial
    {
        public int IdHistorial { get; set; }
        public int IdPromocion { get; set; }
        public EstadoPromocion? EstadoAnterior { get; set; }
        public EstadoPromocion EstadoNuevo { get; set; }
        public int? IdUsuario { get; set; }
        public DateTime Fecha { get; set; }
        public string Observacion { get; set; }

        public string NombreUsuario { get; set; }
    }
}
