using System.Collections.Generic;
using System.Data.SqlClient;

namespace DAL.Interfaces
{
    public interface IRenovacionDAL
    {
        int AltaEnTx(SqlConnection conexion, SqlTransaction tx, BE.Renovacion renovacion);

        List<BE.Renovacion> ObtenerPorCliente(int idCliente);
        List<BE.Renovacion> ObtenerTodos();
    }
}
