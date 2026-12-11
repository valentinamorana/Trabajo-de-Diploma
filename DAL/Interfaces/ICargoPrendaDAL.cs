using System.Collections.Generic;
using System.Data.SqlClient;

namespace DAL.Interfaces
{
    public interface ICargoPrendaDAL
    {
        int Alta(BE.CargoPrenda cargo);

        List<BE.CargoPrenda> ObtenerPendientesPorCliente(int idCliente);

        bool MarcarCobradosEnTx(SqlConnection conexion, SqlTransaction tx, List<int> idsCargo, System.DateTime fechaCobro);

        List<BE.CargoPrenda> ObtenerTodos();
    }
}
