using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace DAL
{
    public class DigitoVerificador : BaseDAL
    {
        public const int    FormatoActual       = 2;
        public const string ClaveFormato        = "FormatoDV";
        public const string ClavePendiente      = "DVInicializacionPendiente";

        private const string PrefijoBloqueo = "WardrobeFlow.DV.";

        public const string FormatoFecha = "yyyy-MM-ddTHH:mm:ss.fff";

        public static string Formatear(object valor)
        {
            if (valor == null || valor == DBNull.Value) return "";
            switch (valor)
            {
                case DateTime d: return d.ToString(FormatoFecha, CultureInfo.InvariantCulture);
                case decimal m:  return m.ToString(CultureInfo.InvariantCulture);
                case double x:   return x.ToString("R", CultureInfo.InvariantCulture);
                case float x:    return x.ToString("R", CultureInfo.InvariantCulture);
                case bool b:     return b ? "1" : "0";
                default:         return Convert.ToString(valor, CultureInfo.InvariantCulture);
            }
        }

        public int? ObtenerDVV(string nombreTabla)
        {
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT DVV FROM DVVertical WHERE NombreTabla = @tabla",
                    new SqlParameter[] { new SqlParameter("@tabla", nombreTabla) });

                if (tabla == null || tabla.Rows.Count == 0) return null;
                return Convert.ToInt32(tabla.Rows[0]["DVV"]);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al obtener DVV de la tabla '{nombreTabla}'.", ex);
            }
        }

        internal static void GuardarDVVEnTx(SqlConnection cn, SqlTransaction tx, string nombreTabla, int dvv)
        {
            using (var cmd = new SqlCommand(
                "IF EXISTS (SELECT 1 FROM DVVertical WHERE NombreTabla = @tabla) " +
                "    UPDATE DVVertical SET DVV = @dvv, FechaCalculo = GETDATE() WHERE NombreTabla = @tabla " +
                "ELSE " +
                "    INSERT INTO DVVertical (NombreTabla, DVV, FechaCalculo) VALUES (@tabla, @dvv, GETDATE())",
                cn, tx))
            {
                cmd.Parameters.AddWithValue("@tabla", nombreTabla);
                cmd.Parameters.AddWithValue("@dvv", dvv);
                cmd.ExecuteNonQuery();
            }
        }

        public string ObtenerParametro(string clave)
        {
            DataTable dt = acceso.Leer(
                "SELECT Valor FROM ParametroSistema WHERE Clave = @c",
                new SqlParameter[] { new SqlParameter("@c", clave) });
            return dt == null || dt.Rows.Count == 0 || dt.Rows[0]["Valor"] == DBNull.Value
                ? null : dt.Rows[0]["Valor"].ToString();
        }

        public void GuardarParametro(string clave, string valor)
        {
            acceso.Escribir(
                "IF EXISTS (SELECT 1 FROM ParametroSistema WHERE Clave = @c) " +
                "    UPDATE ParametroSistema SET Valor = @v, Fecha = GETDATE() WHERE Clave = @c " +
                "ELSE " +
                "    INSERT INTO ParametroSistema (Clave, Valor, Fecha) VALUES (@c, @v, GETDATE())",
                new SqlParameter[]
                {
                    new SqlParameter("@c", clave),
                    new SqlParameter("@v", (object)valor ?? DBNull.Value)
                });
        }

        internal static void Bloquear(SqlConnection cn, SqlTransaction tx, string tabla)
        {
            using (var cmd = new SqlCommand("sp_getapplock", cn, tx))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Resource", PrefijoBloqueo + tabla);
                cmd.Parameters.AddWithValue("@LockMode", "Exclusive");
                cmd.Parameters.AddWithValue("@LockOwner", "Transaction");
                cmd.Parameters.AddWithValue("@LockTimeout", 15000);
                var ret = cmd.Parameters.Add("@ret", SqlDbType.Int);
                ret.Direction = ParameterDirection.ReturnValue;
                cmd.ExecuteNonQuery();
                if ((int)ret.Value < 0)
                    throw new Exception($"No se pudo obtener el bloqueo del dígito verificador de '{tabla}'.");
            }
        }

        public void EjecutarConBloqueo(string tabla, Action<SqlConnection, SqlTransaction> accion)
        {
            acceso.EjecutarTransaccion((cn, tx) =>
            {
                Bloquear(cn, tx, tabla);
                accion(cn, tx);
            });
        }

        internal static DataTable LeerEnTx(SqlConnection cn, SqlTransaction tx, string sql, params SqlParameter[] p)
        {
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                if (p != null) cmd.Parameters.AddRange(p);
                var dt = new DataTable();
                using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
                return dt;
            }
        }

        internal static void GuardarDVVDesdeAlmacenadosEnTx(SqlConnection cn, SqlTransaction tx,
                                                            string tabla, string ordenarPor)
        {
            var dt = LeerEnTx(cn, tx,
                "SELECT ISNULL(DVH, 0) AS DVH FROM " + SqlIdentificador.Validar(tabla) + " ORDER BY " + ordenarPor);
            var dvhs = new List<int>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows) dvhs.Add(Convert.ToInt32(r["DVH"]));
            GuardarDVVEnTx(cn, tx, tabla, Seguridad.CalculadorDV.Crear().CalcularDVV(dvhs));
        }

        internal static string OrdenPor(params string[] columnasClave)
        {
            var partes = new string[columnasClave.Length];
            for (int i = 0; i < columnasClave.Length; i++) partes[i] = SqlIdentificador.Validar(columnasClave[i]);
            return string.Join(", ", partes);
        }

        internal const string SelectFilasUsuario =
            "SELECT IdUsuario, Username, Clave, Rol, Perfil, Estado, IntentosFallidos, " +
            "       Activo, RequiereCambioClave, CantidadBloqueos, FechaBloqueo, DVH FROM Usuario";

        internal static BE.FilaUsuarioDV MapearFilaUsuario(DataRow row)
        {
            return new BE.FilaUsuarioDV
            {
                Id                  = Convert.ToInt32(row["IdUsuario"]),
                Username            = row["Username"].ToString(),
                Clave               = row["Clave"].ToString(),
                Rol                 = row["Rol"] != DBNull.Value ? row["Rol"].ToString() : "",
                Perfil              = row["Perfil"] != DBNull.Value ? row["Perfil"].ToString() : "",
                Estado              = row["Estado"] != DBNull.Value ? Convert.ToInt32(row["Estado"]).ToString() : "0",
                IntentosFallidos    = row["IntentosFallidos"] != DBNull.Value ? Convert.ToInt32(row["IntentosFallidos"]).ToString() : "0",
                Activo              = row["Activo"] != DBNull.Value ? Convert.ToInt32(row["Activo"]).ToString() : "0",
                RequiereCambioClave = row["RequiereCambioClave"] != DBNull.Value ? Convert.ToInt32(row["RequiereCambioClave"]).ToString() : "0",
                CantidadBloqueos    = row["CantidadBloqueos"] != DBNull.Value ? Convert.ToInt32(row["CantidadBloqueos"]).ToString() : "0",
                FechaBloqueo        = Formatear(row["FechaBloqueo"]),
                DVHAlmacenado       = row["DVH"] != DBNull.Value ? (int?)Convert.ToInt32(row["DVH"]) : null
            };
        }

        public List<BE.FilaUsuarioDV> ObtenerFilasUsuario()
        {
            var lista = new List<BE.FilaUsuarioDV>();
            try
            {
                DataTable tabla = acceso.Leer(SelectFilasUsuario + " ORDER BY IdUsuario", null);
                if (tabla == null) return lista;
                foreach (DataRow row in tabla.Rows) lista.Add(MapearFilaUsuario(row));
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener filas de Usuario para verificación DV.", ex);
            }
            return lista;
        }

        public List<BE.FilaUsuarioDV> RecalcularTablaUsuario()
        {
            var filas = new List<BE.FilaUsuarioDV>();
            EjecutarConBloqueo("Usuario", (cn, tx) =>
            {
                var svc = Seguridad.CalculadorDV.Crear();
                var dt = LeerEnTx(cn, tx, SelectFilasUsuario + " ORDER BY IdUsuario");
                var dvhs = new List<int>();
                foreach (DataRow r in dt.Rows)
                {
                    var fila = MapearFilaUsuario(r);
                    int dvh = svc.CalcularDVH(fila.CamposParaDVH());
                    using (var cmd = new SqlCommand("UPDATE Usuario SET DVH=@dvh WHERE IdUsuario=@id", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@dvh", dvh);
                        cmd.Parameters.AddWithValue("@id", fila.Id);
                        cmd.ExecuteNonQuery();
                    }
                    fila.DVHAlmacenado = dvh;
                    filas.Add(fila);
                    dvhs.Add(dvh);
                }
                GuardarDVVEnTx(cn, tx, "Usuario", svc.CalcularDVV(dvhs));
            });
            return filas;
        }

        private static string SelectGenerico(string tabla, string pkCol, string[] columnas)
        {
            var colsQuoted = new string[columnas.Length];
            for (int i = 0; i < columnas.Length; i++) colsQuoted[i] = SqlIdentificador.Validar(columnas[i]);
            return "SELECT " + SqlIdentificador.Validar(pkCol) + ", " + string.Join(", ", colsQuoted) +
                   ", DVH FROM " + SqlIdentificador.Validar(tabla);
        }

        private static BE.FilaDV MapearGenerico(DataRow row, string tabla, string pkCol, string[] columnas)
        {
            var campos = new string[columnas.Length + 1];
            campos[0] = Formatear(row[pkCol]);
            for (int i = 0; i < columnas.Length; i++) campos[i + 1] = Formatear(row[columnas[i]]);
            return new BE.FilaDV
            {
                Id            = Convert.ToInt32(row[pkCol]),
                Campos        = campos,
                DVHAlmacenado = row["DVH"] == DBNull.Value ? (int?)null : Convert.ToInt32(row["DVH"]),
                Descripcion   = tabla + " #" + row[pkCol]
            };
        }

        public List<BE.FilaDV> ObtenerFilas(string tabla, string pkCol, string[] columnas)
        {
            DataTable dt = acceso.Leer(
                SelectGenerico(tabla, pkCol, columnas) + " ORDER BY " + SqlIdentificador.Validar(pkCol), null);
            var lista = new List<BE.FilaDV>();
            if (dt == null) return lista;
            foreach (DataRow row in dt.Rows) lista.Add(MapearGenerico(row, tabla, pkCol, columnas));
            return lista;
        }

        public void ActualizarFila(string tabla, string pkCol, string[] columnas, int id)
        {
            EjecutarConBloqueo(tabla, (cn, tx) =>
            {
                ActualizarFilaEnTx(cn, tx, tabla, pkCol, columnas, id);
                GuardarDVVDesdeAlmacenadosEnTx(cn, tx, tabla, OrdenPor(pkCol));
            });
        }

        public T EscribirConDV<T>(string tabla, string pkCol, string[] columnas,
                                  Func<SqlConnection, SqlTransaction, T> escritura,
                                  Func<T, IEnumerable<int>> filasTocadas)
        {
            T resultado = default(T);
            EjecutarConBloqueo(tabla, (cn, tx) =>
            {
                resultado = escritura(cn, tx);
                ActualizarFilasYDVVEnTx(cn, tx, tabla, pkCol, columnas, filasTocadas(resultado));
            });
            return resultado;
        }

        internal static void ActualizarFilasYDVVEnTx(SqlConnection cn, SqlTransaction tx, string tabla,
                                                     string pkCol, string[] columnas, IEnumerable<int> ids)
        {
            bool alguna = false;
            if (ids != null)
                foreach (int id in new HashSet<int>(ids))
                {
                    ActualizarFilaEnTx(cn, tx, tabla, pkCol, columnas, id);
                    alguna = true;
                }
            if (alguna) GuardarDVVDesdeAlmacenadosEnTx(cn, tx, tabla, OrdenPor(pkCol));
        }

        internal static void ActualizarFilaEnTx(SqlConnection cn, SqlTransaction tx,
                                                string tabla, string pkCol, string[] columnas, int id)
        {
            var dt = LeerEnTx(cn, tx,
                SelectGenerico(tabla, pkCol, columnas) + " WHERE " + SqlIdentificador.Validar(pkCol) + " = @id",
                new SqlParameter("@id", id));
            if (dt.Rows.Count == 0) return;
            var fila = MapearGenerico(dt.Rows[0], tabla, pkCol, columnas);
            int dvh = Seguridad.CalculadorDV.Crear().CalcularDVH(fila.Campos);
            using (var cmd = new SqlCommand(
                "UPDATE " + SqlIdentificador.Validar(tabla) + " SET DVH = @dvh WHERE " + SqlIdentificador.Validar(pkCol) + " = @id",
                cn, tx))
            {
                cmd.Parameters.AddWithValue("@dvh", dvh);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public void RecalcularTabla(string tabla, string pkCol, string[] columnas)
        {
            EjecutarConBloqueo(tabla, (cn, tx) =>
            {
                var svc = Seguridad.CalculadorDV.Crear();
                var dt = LeerEnTx(cn, tx,
                    SelectGenerico(tabla, pkCol, columnas) + " ORDER BY " + SqlIdentificador.Validar(pkCol));
                var dvhs = new List<int>();
                foreach (DataRow row in dt.Rows)
                {
                    var f = MapearGenerico(row, tabla, pkCol, columnas);
                    int dvh = svc.CalcularDVH(f.Campos);
                    using (var cmd = new SqlCommand(
                        "UPDATE " + SqlIdentificador.Validar(tabla) + " SET DVH = @dvh WHERE " + SqlIdentificador.Validar(pkCol) + " = @id",
                        cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@dvh", dvh);
                        cmd.Parameters.AddWithValue("@id", f.Id);
                        cmd.ExecuteNonQuery();
                    }
                    dvhs.Add(dvh);
                }
                GuardarDVVEnTx(cn, tx, tabla, svc.CalcularDVV(dvhs));
            });
        }
    }
}
