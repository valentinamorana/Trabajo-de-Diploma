using System;

namespace BE
{
    public class BitacoraNegocio
    {
        public int IdEvento { get; set; }
        public DateTime Fecha { get; set; }
        public TipoEventoNegocio Tipo { get; set; }

        public int? IdUsuario { get; set; }

        public int? IdPedido { get; set; }

        public int? IdPrenda { get; set; }

        public int? IdCliente { get; set; }

        public string Descripcion { get; set; }

        public string UsernameUsuario { get; set; }

        public string NombreCliente { get; set; }
    }
}
