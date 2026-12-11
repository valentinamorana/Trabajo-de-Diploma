using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public class DatosDemo : BaseDAL
    {
        public const string Procedimiento = "dbo.RestablecerDatosDemo";

        public const string Confirmacion = "RESTABLECER";

        public bool ProcedimientoDisponible()
        {
            DataTable t = acceso.Leer("SELECT OBJECT_ID(@Nombre, 'P') AS Id",
                new[] { new SqlParameter("@Nombre", Procedimiento) });
            return t.Rows.Count > 0 && t.Rows[0]["Id"] != System.DBNull.Value;
        }

        public void Restablecer()
        {
            var entrada = ConfigurationManager.ConnectionStrings["WardrobeFlowDB"];
            using (var conexion = new SqlConnection(entrada.ConnectionString))
            using (var cmd = new SqlCommand(Procedimiento, conexion))
            {
                cmd.CommandType    = CommandType.StoredProcedure;
                cmd.CommandTimeout = 300;
                cmd.Parameters.AddWithValue("@Confirmacion", Confirmacion);
                conexion.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
