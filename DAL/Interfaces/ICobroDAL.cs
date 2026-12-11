using System.Collections.Generic;
using System.Data.SqlClient;

namespace DAL.Interfaces
{
    public interface ICobroDAL
    {
        int Alta(BE.Cobro cobro);

        int AltaEnTx(SqlConnection conexion, SqlTransaction tx, BE.Cobro cobro);

        List<BE.Cobro> ObtenerPorCliente(int idCliente);
        List<BE.Cobro> ObtenerTodos();
        BE.Cobro ObtenerPorId(int id);

        void AsignarComprobanteEnTx(SqlConnection conexion, SqlTransaction tx, int idCobro, string numeroComprobante);

        List<BE.MedioPago> ObtenerMediosPago();
    }
}
