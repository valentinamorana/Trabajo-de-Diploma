using System;
using System.Collections.Generic;
using System.Data;

namespace DAL.Interfaces
{
    public interface IPedidoHistorialDAL
    {
        int ObtenerUltimaIdOperacion(int idPedido);
        DataTable ObtenerPorPedido(int idPedido, string accion = null, DateTime? desde = null, DateTime? hasta = null);
        List<BE.PedidoHistorial> ObtenerPorOperacion(int idPedido, int idOperacion);
    }
}
