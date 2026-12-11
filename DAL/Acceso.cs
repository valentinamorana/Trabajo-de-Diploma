using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public sealed class Acceso
    {
        private static volatile Acceso _instance;
        private static readonly object _lock = new object();

        private readonly string _cadenaConexion;

        private Acceso()
        {
            var entry = ConfigurationManager.ConnectionStrings["WardrobeFlowDB"]
                ?? throw new InvalidOperationException(
                    "No se encontró 'WardrobeFlowDB' en App.config. " +
                    "Verifique que la sección <connectionStrings> esté correctamente configurada.");
            _cadenaConexion = entry.ConnectionString;
        }

        public static Acceso GetInstance()
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                        _instance = new Acceso();
                }
            }
            return _instance;
        }

        public const byte OperacionReactivacion = 0x52;

        private const string ParametroContexto = "@__ContextoWF";
        private const string SetContexto = "SET CONTEXT_INFO " + ParametroContexto + ";\n";

        public static byte[] ContextoDeEscritura(byte operacion = 0)
        {
            int id = 0;
            try
            {
                if (Seguridad.SessionManager.IsLoggedIn)
                    id = Seguridad.SessionManager.GetInstance().Usuario?.Id ?? 0;
            }
            catch (Exception) { id = 0; }
            return new[] { (byte)(id >> 24), (byte)(id >> 16), (byte)(id >> 8), (byte)id, operacion };
        }

        private static SqlParameter NuevoParametroContexto(byte operacion = 0) =>
            new SqlParameter(ParametroContexto, SqlDbType.VarBinary, 128) { Value = ContextoDeEscritura(operacion) };

        public static void EstablecerContexto(SqlConnection cn, SqlTransaction tx, byte operacion = 0)
        {
            using (var cmd = new SqlCommand("SET CONTEXT_INFO " + ParametroContexto, cn, tx))
            {
                cmd.Parameters.Add(NuevoParametroContexto(operacion));
                cmd.ExecuteNonQuery();
            }
        }

        public DataTable Leer(string consulta, SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(_cadenaConexion))
            using (SqlCommand cmd = new SqlCommand(SetContexto + consulta, conexion))
            {
                if (parametros != null)
                    cmd.Parameters.AddRange(parametros);
                cmd.Parameters.Add(NuevoParametroContexto());

                conexion.Open();
                DataTable tabla = new DataTable();
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    adapter.Fill(tabla);
                return tabla;
            }
        }

        public int Escribir(string consulta, SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(_cadenaConexion))
            using (SqlCommand cmd = new SqlCommand(SetContexto + consulta, conexion))
            {
                if (parametros != null)
                    cmd.Parameters.AddRange(parametros);
                cmd.Parameters.Add(NuevoParametroContexto());

                conexion.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public bool VerificarConexion() => VerificarConexion(out _);

        public bool VerificarConexion(out Exception error)
        {
            error = null;
            try
            {
                using (var conexion = new SqlConnection(_cadenaConexion))
                {
                    conexion.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex;
                System.Diagnostics.Trace.TraceError($"[Acceso.VerificarConexion] {ex.GetType().Name}: {ex.Message}");
                return false;
            }
        }

        public void EjecutarTransaccion(Action<SqlConnection, SqlTransaction> accion)
        {
            using (var conexion = new SqlConnection(_cadenaConexion))
            {
                conexion.Open();
                using (var tx = conexion.BeginTransaction())
                {
                    try
                    {
                        EstablecerContexto(conexion, tx);
                        accion(conexion, tx);
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
