using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public class Permiso : BaseDAL, Interfaces.IPermisoDAL
    {
        public const string DV_TablaRelacion = "PermisoRelacion";
        private static readonly string OrdenRelacion = DigitoVerificador.OrdenPor("IdPadre", "IdHijo");

        private static BE.FilaDV MapearRelacion(DataRow r)
        {
            int padre = Convert.ToInt32(r["IdPadre"]), hijo = Convert.ToInt32(r["IdHijo"]);
            return new BE.FilaDV
            {
                Id            = padre,
                Campos        = new[] { DigitoVerificador.Formatear(padre), DigitoVerificador.Formatear(hijo) },
                DVHAlmacenado = r["DVH"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["DVH"]),
                Descripcion   = "PermisoRelacion " + padre + "→" + hijo
            };
        }

        public List<BE.FilaDV> ObtenerFilasDVRelacion()
        {
            var lista = new List<BE.FilaDV>();
            DataTable dt = acceso.Leer("SELECT IdPadre, IdHijo, DVH FROM PermisoRelacion ORDER BY " + OrdenRelacion, null);
            foreach (DataRow r in dt.Rows) lista.Add(MapearRelacion(r));
            return lista;
        }

        private static void ActualizarDVRelacionEnTx(SqlConnection cn, SqlTransaction tx, int idPadre, int idHijo)
        {
            using (var cmd = new SqlCommand(
                "UPDATE PermisoRelacion SET DVH = @dvh WHERE IdPadre = @p AND IdHijo = @h", cn, tx))
            {
                cmd.Parameters.AddWithValue("@dvh", Seguridad.CalculadorDV.Crear().CalcularDVH(
                    DigitoVerificador.Formatear(idPadre), DigitoVerificador.Formatear(idHijo)));
                cmd.Parameters.AddWithValue("@p", idPadre);
                cmd.Parameters.AddWithValue("@h", idHijo);
                cmd.ExecuteNonQuery();
            }
            DigitoVerificador.GuardarDVVDesdeAlmacenadosEnTx(cn, tx, DV_TablaRelacion, OrdenRelacion);
        }

        public void RecalcularDVRelaciones()
        {
            new DigitoVerificador().EjecutarConBloqueo(DV_TablaRelacion, (cn, tx) =>
            {
                var svc = Seguridad.CalculadorDV.Crear();
                var dt = DigitoVerificador.LeerEnTx(cn, tx, "SELECT IdPadre, IdHijo, DVH FROM PermisoRelacion ORDER BY " + OrdenRelacion);
                var dvhs = new List<int>();
                foreach (DataRow r in dt.Rows)
                {
                    var fila = MapearRelacion(r);
                    int dvh = svc.CalcularDVH(fila.Campos);
                    using (var cmd = new SqlCommand(
                        "UPDATE PermisoRelacion SET DVH = @dvh WHERE IdPadre = @p AND IdHijo = @h", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@dvh", dvh);
                        cmd.Parameters.AddWithValue("@p", Convert.ToInt32(r["IdPadre"]));
                        cmd.Parameters.AddWithValue("@h", Convert.ToInt32(r["IdHijo"]));
                        cmd.ExecuteNonQuery();
                    }
                    dvhs.Add(dvh);
                }
                DigitoVerificador.GuardarDVVEnTx(cn, tx, DV_TablaRelacion, svc.CalcularDVV(dvhs));
            });
        }

        public List<BE.Componente> ObtenerArbol()
        {
            DataTable dt = acceso.Leer(
                "SELECT IdPermiso, Nombre, NombreMenu, EsFamilia, " +
                "ISNULL(EsRol,0) AS EsRol " +
                "FROM Permiso WHERE Estado = 1 ORDER BY EsFamilia DESC, Nombre",
                null);

            var nodos = new Dictionary<int, BE.Componente>();

            foreach (DataRow row in dt.Rows)
            {
                int  id        = Convert.ToInt32(row["IdPermiso"]);
                bool esFamilia = row["EsFamilia"] != DBNull.Value && Convert.ToBoolean(row["EsFamilia"]);
                bool esRol     = row["EsRol"] != DBNull.Value && Convert.ToBoolean(row["EsRol"]);

                if (esRol)
                {
                    nodos[id] = new BE.Rol { Id = id, Nombre = row["Nombre"].ToString(), EsFijo = true };
                }
                else if (esFamilia)
                {
                    nodos[id] = new BE.Familia { Id = id, Nombre = row["Nombre"].ToString() };
                }
                else
                {
                    nodos[id] = new BE.Patente
                    {
                        Id         = id,
                        Nombre     = row["Nombre"].ToString(),
                        NombreMenu = row["NombreMenu"] != DBNull.Value ? row["NombreMenu"].ToString() : string.Empty
                    };
                }
            }

            DataTable rels = acceso.Leer("SELECT IdPadre, IdHijo FROM PermisoRelacion", null);
            var conPadre = new HashSet<int>();

            foreach (DataRow row in rels.Rows)
            {
                int idPadre = Convert.ToInt32(row["IdPadre"]);
                int idHijo  = Convert.ToInt32(row["IdHijo"]);

                if (nodos.TryGetValue(idPadre, out BE.Componente nodoPadre) &&
                    nodos.TryGetValue(idHijo,  out BE.Componente nodoHijo)  &&
                    nodoPadre is BE.Familia familia)
                {
                    familia.AgregarHijo(nodoHijo);
                    conPadre.Add(idHijo);
                }
            }

            var raices = new List<BE.Componente>();
            foreach (var kvp in nodos)
                if (!conPadre.Contains(kvp.Key))
                    raices.Add(kvp.Value);

            return raices;
        }

        public List<string> ObtenerRoles()
        {
            var lista = new List<string>();
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT Nombre FROM Permiso WHERE ISNULL(EsRol,0) = 1 AND Estado = 1 " +
                    "ORDER BY Nombre", null);
                if (tabla == null) return lista;
                foreach (DataRow row in tabla.Rows)
                    lista.Add(row["Nombre"].ToString());
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener roles.", ex);
            }
            return lista;
        }

        public int ObtenerIdRol(string rolNombre)
        {
            if (string.IsNullOrWhiteSpace(rolNombre)) return 0;
            DataTable t = acceso.Leer(
                "SELECT TOP 1 IdPermiso FROM Permiso WHERE Nombre = @n AND ISNULL(EsRol,0) = 1",
                new[] { new SqlParameter("@n", rolNombre) });
            if (t == null || t.Rows.Count == 0) return 0;
            return Convert.ToInt32(t.Rows[0]["IdPermiso"]);
        }

        public int AltaComponente(string nombre, string nombreMenu, bool esFamilia, bool esRol, string tipoComponente)
        {
            try
            {
                DataTable t = acceso.Leer(
                    "INSERT INTO Permiso (Nombre, NombreMenu, TipoComponente, Estado, EsFamilia, EsRol) " +
                    "VALUES (@nom, @menu, @tipo, 1, @fam, @rol); " +
                    "SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id",
                    new[]
                    {
                        new SqlParameter("@nom",  nombre),
                        new SqlParameter("@menu", (object)(string.IsNullOrEmpty(nombreMenu) ? nombre : nombreMenu)),
                        new SqlParameter("@tipo", (object)(string.IsNullOrEmpty(tipoComponente) ? "General" : tipoComponente)),
                        new SqlParameter("@fam",  esFamilia || esRol),
                        new SqlParameter("@rol",  esRol)
                    });
                return (t != null && t.Rows.Count > 0) ? Convert.ToInt32(t.Rows[0]["Id"]) : 0;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al crear el componente '{nombre}'.", ex);
            }
        }

        public void ModificarComponente(int idPermiso, string nombre, string nombreMenu)
        {
            try
            {
                acceso.Escribir(
                    "UPDATE Permiso SET Nombre = @nom, NombreMenu = @menu WHERE IdPermiso = @id",
                    new[]
                    {
                        new SqlParameter("@nom",  nombre),
                        new SqlParameter("@menu", (object)nombreMenu ?? DBNull.Value),
                        new SqlParameter("@id",   idPermiso)
                    });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al modificar el componente {idPermiso}.", ex);
            }
        }

        public void BajaComponente(int idPermiso)
        {
            try
            {
                acceso.EjecutarTransaccion((conexion, tx) =>
                {
                    DigitoVerificador.Bloquear(conexion, tx, DV_TablaRelacion);
                    using (var cmd = new SqlCommand(
                        "DELETE FROM PermisoRelacion WHERE IdPadre = @id OR IdHijo = @id; " +
                        "UPDATE Permiso SET Estado = 0 WHERE IdPermiso = @id",
                        conexion, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", idPermiso);
                        cmd.ExecuteNonQuery();
                    }
                    DigitoVerificador.GuardarDVVDesdeAlmacenadosEnTx(conexion, tx, DV_TablaRelacion, OrdenRelacion);
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al dar de baja el componente {idPermiso}.", ex);
            }
        }

        public List<int> ObtenerIdsHijos(int idPadre)
        {
            var lista = new List<int>();
            DataTable t = acceso.Leer(
                "SELECT IdHijo FROM PermisoRelacion WHERE IdPadre = @p",
                new[] { new SqlParameter("@p", idPadre) });
            if (t == null) return lista;
            foreach (DataRow row in t.Rows)
                lista.Add(Convert.ToInt32(row["IdHijo"]));
            return lista;
        }

        public void AgregarRelacion(int idPadre, int idHijo)
        {
            try
            {
                acceso.EjecutarTransaccion((cn, tx) =>
                {
                    DigitoVerificador.Bloquear(cn, tx, DV_TablaRelacion);
                    using (var cmd = new SqlCommand(
                        "IF NOT EXISTS (SELECT 1 FROM PermisoRelacion WHERE IdPadre = @p AND IdHijo = @h) " +
                        "INSERT INTO PermisoRelacion (IdPadre, IdHijo, DVH) VALUES (@p, @h, 0)", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@p", idPadre);
                        cmd.Parameters.AddWithValue("@h", idHijo);
                        cmd.ExecuteNonQuery();
                    }
                    ActualizarDVRelacionEnTx(cn, tx, idPadre, idHijo);
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al relacionar componentes {idPadre}→{idHijo}.", ex);
            }
        }

        public void QuitarRelacion(int idPadre, int idHijo)
        {
            try
            {
                acceso.EjecutarTransaccion((cn, tx) =>
                {
                    DigitoVerificador.Bloquear(cn, tx, DV_TablaRelacion);
                    using (var cmd = new SqlCommand(
                        "DELETE FROM PermisoRelacion WHERE IdPadre = @p AND IdHijo = @h", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@p", idPadre);
                        cmd.Parameters.AddWithValue("@h", idHijo);
                        cmd.ExecuteNonQuery();
                    }
                    DigitoVerificador.GuardarDVVDesdeAlmacenadosEnTx(cn, tx, DV_TablaRelacion, OrdenRelacion);
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al quitar relación {idPadre}→{idHijo}.", ex);
            }
        }

        private const string FiltroUsuarioRol =
            "(Rol = @rol OR (Rol IS NULL AND Perfil = @rol))";

        public int ContarUsuariosPorRol(string rol)
        {
            DataTable t = acceso.Leer(
                "SELECT COUNT(*) AS Total FROM Usuario WHERE " + FiltroUsuarioRol,
                new[] { new SqlParameter("@rol", rol) });
            if (t == null || t.Rows.Count == 0) return 0;
            return Convert.ToInt32(t.Rows[0]["Total"]);
        }

        public List<string> ObtenerUsuariosPorRol(string rol)
        {
            var lista = new List<string>();
            DataTable t = acceso.Leer(
                "SELECT Username FROM Usuario WHERE " + FiltroUsuarioRol + " ORDER BY Username",
                new[] { new SqlParameter("@rol", rol) });
            if (t == null) return lista;
            foreach (DataRow row in t.Rows)
                lista.Add(row["Username"].ToString());
            return lista;
        }
    }
}
