using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public class Empleado : BaseDAL<BE.Empleado>, Interfaces.IEmpleadoDAL
    {
        public const  string   DV_Tabla    = "Empleado";
        public const  string   DV_Pk       = "IdEmpleado";
        public static readonly string[] DV_Columnas = { "Nombre", "Apellido", "DNI", "Email", "Puesto", "Legajo", "IdUsuario" };

        public void ActualizarDV(int idEmpleado)
            => new DigitoVerificador().ActualizarFila(DV_Tabla, DV_Pk, DV_Columnas, idEmpleado);

        internal static void BloquearDVEnTx(SqlConnection cn, SqlTransaction tx)
            => DigitoVerificador.Bloquear(cn, tx, DV_Tabla);

        internal static void ActualizarDVEnTx(SqlConnection cn, SqlTransaction tx, IEnumerable<int> idsEmpleado)
            => DigitoVerificador.ActualizarFilasYDVVEnTx(cn, tx, DV_Tabla, DV_Pk, DV_Columnas, idsEmpleado);

        private static List<int> EscribirConDV(Func<SqlConnection, SqlTransaction, List<int>> escritura)
            => new DigitoVerificador().EscribirConDV(DV_Tabla, DV_Pk, DV_Columnas, escritura, ids => ids);

        public override List<BE.Empleado> ObtenerTodos()
        {
            var lista = new List<BE.Empleado>();
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT e.IdEmpleado, e.Nombre, e.Apellido, e.DNI, e.Email, " +
                    "       e.FechaIngreso, e.Puesto, e.Legajo, e.IdUsuario, " +
                    "       u.Username " +
                    "FROM Empleado e " +
                    "LEFT JOIN Usuario u ON u.IdUsuario = e.IdUsuario " +
                    "ORDER BY e.Apellido, e.Nombre",
                    null);

                foreach (DataRow row in tabla.Rows)
                    lista.Add(Mapear(row));
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener la lista de empleados.", ex);
            }
            return lista;
        }

        public override BE.Empleado ObtenerPorId(int idEmpleado)
        {
            SqlParameter[] p = { new SqlParameter("@IdEmpleado", idEmpleado) };
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT e.IdEmpleado, e.Nombre, e.Apellido, e.DNI, e.Email, " +
                    "       e.FechaIngreso, e.Puesto, e.Legajo, e.IdUsuario, " +
                    "       u.Username " +
                    "FROM Empleado e " +
                    "LEFT JOIN Usuario u ON u.IdUsuario = e.IdUsuario " +
                    "WHERE e.IdEmpleado = @IdEmpleado",
                    p);

                if (tabla == null || tabla.Rows.Count == 0) return null;
                return Mapear(tabla.Rows[0]);
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener el empleado.", ex);
            }
        }

        public int CrearParaUsuario(int idUsuario, string nombre, string apellido, string email, string puesto)
        {
            SqlParameter[] p =
            {
                new SqlParameter("@IdUsuario", idUsuario),
                new SqlParameter("@Nombre",    string.IsNullOrWhiteSpace(nombre)   ? "-" : nombre.Trim()),
                new SqlParameter("@Apellido",  string.IsNullOrWhiteSpace(apellido) ? "-" : apellido.Trim()),
                new SqlParameter("@Email",     string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email.Trim()),
                new SqlParameter("@Puesto",    string.IsNullOrWhiteSpace(puesto) ? (object)DBNull.Value : puesto.Trim()),
                new SqlParameter("@Legajo",    "U-" + idUsuario.ToString("0000"))
            };
            return EscribirConDV((cn, tx) =>
            {
                DataTable tabla = DigitoVerificador.LeerEnTx(cn, tx,
                    "IF NOT EXISTS (SELECT 1 FROM Empleado WHERE IdUsuario = @IdUsuario) " +
                    "    INSERT INTO Empleado (Nombre, Apellido, DNI, Email, FechaIngreso, Puesto, Legajo, IdUsuario, DVH) " +
                    "    VALUES (@Nombre, @Apellido, N'', @Email, GETDATE(), @Puesto, @Legajo, @IdUsuario, 0); " +
                    "SELECT TOP 1 IdEmpleado FROM Empleado WHERE IdUsuario = @IdUsuario ORDER BY IdEmpleado;",
                    p);
                return new List<int> { Convert.ToInt32(tabla.Rows[0]["IdEmpleado"]) };
            })[0];
        }

        public int SincronizarDatosPersonales(int idUsuario, string nombre, string apellido, string email)
        {
            if (string.IsNullOrWhiteSpace(nombre) && string.IsNullOrWhiteSpace(apellido)
                && string.IsNullOrWhiteSpace(email))
                return 0;

            SqlParameter[] p =
            {
                new SqlParameter("@IdUsuario", idUsuario),
                new SqlParameter("@Nombre",   SqlDbType.NVarChar, 100) { Value = string.IsNullOrWhiteSpace(nombre)   ? (object)DBNull.Value : nombre.Trim() },
                new SqlParameter("@Apellido", SqlDbType.NVarChar, 100) { Value = string.IsNullOrWhiteSpace(apellido) ? (object)DBNull.Value : apellido.Trim() },
                new SqlParameter("@Email",    SqlDbType.NVarChar, 200) { Value = string.IsNullOrWhiteSpace(email)    ? (object)DBNull.Value : email.Trim() }
            };
            var ids = EscribirConDV((cn, tx) =>
            {
                DataTable tabla = DigitoVerificador.LeerEnTx(cn, tx,
                    "UPDATE Empleado SET Nombre   = COALESCE(@Nombre, Nombre), " +
                    "                    Apellido = COALESCE(@Apellido, Apellido), " +
                    "                    Email    = COALESCE(@Email, Email) " +
                    "WHERE IdUsuario = @IdUsuario; " +
                    "SELECT IdEmpleado FROM Empleado WHERE IdUsuario = @IdUsuario ORDER BY IdEmpleado;",
                    p);
                var lista = new List<int>();
                foreach (DataRow row in tabla.Rows) lista.Add(Convert.ToInt32(row["IdEmpleado"]));
                return lista;
            });
            return ids.Count > 0 ? ids[0] : 0;
        }

        public BE.Empleado ObtenerPorUsuario(int idUsuario)
        {
            SqlParameter[] p = { new SqlParameter("@IdUsuario", idUsuario) };
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT e.IdEmpleado, e.Nombre, e.Apellido, e.DNI, e.Email, " +
                    "       e.FechaIngreso, e.Puesto, e.Legajo, e.IdUsuario, " +
                    "       u.Username " +
                    "FROM Empleado e " +
                    "LEFT JOIN Usuario u ON u.IdUsuario = e.IdUsuario " +
                    "WHERE e.IdUsuario = @IdUsuario",
                    p);

                if (tabla == null || tabla.Rows.Count == 0) return null;
                return Mapear(tabla.Rows[0]);
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener el empleado por usuario.", ex);
            }
        }

        private BE.Empleado Mapear(DataRow row)
        {
            return new BE.Empleado
            {
                IdEmpleado = Convert.ToInt32(row["IdEmpleado"]),
                Nombre = row["Nombre"].ToString(),
                Apellido = row["Apellido"].ToString(),
                DNI = row["DNI"].ToString(),
                Email = row["Email"] != DBNull.Value ? row["Email"].ToString() : null,
                FechaIngreso = Convert.ToDateTime(row["FechaIngreso"]),
                Puesto = row["Puesto"] != DBNull.Value ? row["Puesto"].ToString() : null,
                Legajo = row["Legajo"] != DBNull.Value ? row["Legajo"].ToString() : null,
                IdUsuario = row["IdUsuario"] != DBNull.Value ? (int?)Convert.ToInt32(row["IdUsuario"]) : null,
                Username = row["Username"] != DBNull.Value ? row["Username"].ToString() : null
            };
        }
    }
}
