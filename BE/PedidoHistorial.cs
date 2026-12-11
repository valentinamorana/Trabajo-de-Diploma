using System;

namespace BE
{
    public class PedidoHistorial
    {
        public int      IdHistorial   { get; set; }
        public int      IdPedido      { get; set; }

        public int      IdOperacion   { get; set; }

        public DateTime Fecha         { get; set; }
        public int?     IdUsuario     { get; set; }
        public string   NombreUsuario { get; set; }

        public string   Accion        { get; set; }

        public string   Campo         { get; set; }

        public string   ValorAnterior { get; set; }
        public string   ValorNuevo    { get; set; }
    }
}
