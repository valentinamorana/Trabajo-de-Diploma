using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace DAL
{
    public class EspejoUsuario : BaseDAL
    {
        private const string Columnas =
            "IdUsuario, Username, Clave, Rol, Perfil, Estado, IntentosFallidos, " +
            "Activo, RequiereCambioClave, CantidadBloqueos, FechaBloqueo, DVH";

        public bool Existe()
        {
            DataTable dt = acceso.Leer(
                "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Usuario_Seguridad'", null);
            return dt != null && dt.Rows.Count > 0;
        }

        public List<BE.FilaUsuarioDV> ObtenerFilas()
        {
            var lista = new List<BE.FilaUsuarioDV>();
            DataTable dt = acceso.Leer("SELECT " + Columnas + " FROM Usuario_Seguridad ORDER BY IdUsuario", null);
            if (dt == null) return lista;
            foreach (DataRow r in dt.Rows) lista.Add(DigitoVerificador.MapearFilaUsuario(r));
            return lista;
        }

        public BE.FilaUsuarioDV ObtenerPorUsername(string username)
        {
            DataTable dt = acceso.Leer(
                "SELECT " + Columnas + " FROM Usuario_Seguridad WHERE Username = @u",
                new SqlParameter[] { new SqlParameter("@u", username ?? string.Empty) });
            return dt == null || dt.Rows.Count == 0 ? null : DigitoVerificador.MapearFilaUsuario(dt.Rows[0]);
        }

        internal static void UpsertEnTx(SqlConnection cn, SqlTransaction tx, BE.FilaUsuarioDV fila)
        {
            if (fila == null) return;
            using (var cmd = new SqlCommand(
                "IF EXISTS (SELECT 1 FROM Usuario_Seguridad WHERE IdUsuario = @id) " +
                "    UPDATE Usuario_Seguridad SET Username=@u, Clave=@c, Rol=@r, Perfil=@p, " +
                "        Estado=@e, IntentosFallidos=@i, Activo=@a, RequiereCambioClave=@rc, " +
                "        CantidadBloqueos=@cb, FechaBloqueo=@fb, DVH=@dvh, FechaActualizacion=GETDATE() " +
                "    WHERE IdUsuario=@id " +
                "ELSE " +
                "    INSERT INTO Usuario_Seguridad (" + Columnas + ", FechaActualizacion) " +
                "    VALUES (@id, @u, @c, @r, @p, @e, @i, @a, @rc, @cb, @fb, @dvh, GETDATE())",
                cn, tx))
            {
                cmd.Parameters.AddRange(ParametrosFila(fila));
                cmd.ExecuteNonQuery();
            }
        }

        internal static void EliminarEnTx(SqlConnection cn, SqlTransaction tx, int idUsuario)
        {
            using (var cmd = new SqlCommand("DELETE FROM Usuario_Seguridad WHERE IdUsuario = @id", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", idUsuario);
                cmd.ExecuteNonQuery();
            }
        }

        public void Reconstruir(List<BE.FilaUsuarioDV> filas)
        {
            if (filas == null) return;
            acceso.EjecutarTransaccion((conn, tx) =>
            {
                using (var del = new SqlCommand("DELETE FROM Usuario_Seguridad", conn, tx))
                    del.ExecuteNonQuery();

                foreach (var f in filas)
                {
                    using (var cmd = new SqlCommand(
                        "INSERT INTO Usuario_Seguridad (" + Columnas + ", FechaActualizacion) " +
                        "VALUES (@id, @u, @c, @r, @p, @e, @i, @a, @rc, @cb, @fb, @dvh, GETDATE())", conn, tx))
                    {
                        cmd.Parameters.AddRange(ParametrosFila(f));
                        cmd.ExecuteNonQuery();
                    }
                }
            });
        }

        public static object FechaDesdeTexto(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return DBNull.Value;
            return DateTime.ParseExact(texto, DigitoVerificador.FormatoFecha, CultureInfo.InvariantCulture);
        }

        internal static SqlParameter[] ParametrosFila(BE.FilaUsuarioDV f)
        {
            return new SqlParameter[]
            {
                new SqlParameter("@id",  f.Id),
                new SqlParameter("@u",   (object)f.Username ?? string.Empty),
                new SqlParameter("@c",   (object)f.Clave    ?? string.Empty),
                new SqlParameter("@r",   (object)f.Rol      ?? DBNull.Value),
                new SqlParameter("@p",   (object)f.Perfil   ?? DBNull.Value),
                new SqlParameter("@e",   SqlDbType.Bit) { Value = ParseEntero(f.Estado, 1) != 0 },
                new SqlParameter("@i",   SqlDbType.Int) { Value = ParseEntero(f.IntentosFallidos, 0) },
                new SqlParameter("@a",   SqlDbType.Bit) { Value = ParseEntero(f.Activo, 1) != 0 },
                new SqlParameter("@rc",  SqlDbType.Bit) { Value = ParseEntero(f.RequiereCambioClave, 0) != 0 },
                new SqlParameter("@cb",  SqlDbType.Int) { Value = ParseEntero(f.CantidadBloqueos, 0) },
                new SqlParameter("@fb",  SqlDbType.DateTime) { Value = FechaDesdeTexto(f.FechaBloqueo) },
                new SqlParameter("@dvh", SqlDbType.Int) { Value = f.DVHAlmacenado ?? 0 }
            };
        }

        internal static int ParseEntero(string valor, int porDefecto)
        {
            return int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : porDefecto;
        }
    }
}
