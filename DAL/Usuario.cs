using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public class Usuario : BaseDAL<BE.Usuario>, Interfaces.IUsuarioDAL
    {
        public (bool Activo, string Perfil, string Rol)? ObtenerVigencia(int idUsuario)
        {
            DataTable t = acceso.Leer(
                "SELECT Activo, Perfil, Rol FROM Usuario WHERE IdUsuario = @id",
                new SqlParameter[] { new SqlParameter("@id", idUsuario) });
            if (t == null || t.Rows.Count == 0) return null;
            var r = t.Rows[0];
            return (Convert.ToBoolean(r["Activo"]),
                    r["Perfil"] != DBNull.Value ? r["Perfil"].ToString() : null,
                    r["Rol"]    != DBNull.Value ? r["Rol"].ToString()    : null);
        }

        public void Alta(string username, string clave, string perfil)
        {
            try
            {
                EscribirConDV((cn, tx) =>
                {
                    var dt = DigitoVerificador.LeerEnTx(cn, tx,
                        "INSERT INTO Usuario (Username, Clave, Rol, Estado, Perfil, IntentosFallidos, RequiereCambioClave) " +
                        "OUTPUT inserted.IdUsuario " +
                        "VALUES (@username, @clave, @rol, 1, @perfil, 0, 1)",
                        new SqlParameter("@username", username),
                        new SqlParameter("@clave",    clave),
                        new SqlParameter("@perfil",   perfil),
                        new SqlParameter("@rol",      perfil));
                    return IdsDe(dt);
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al dar de alta al usuario '{username}'.", ex);
            }
        }

        private BE.Usuario LeerUsuarioPorQuery(string sql, SqlParameter[] parametros, string idiomaDefault = null)
        {
            DataTable tabla = acceso.Leer(sql, parametros);
            if (tabla == null || tabla.Rows.Count == 0) return null;

            DataRow row = tabla.Rows[0];
            bool tieneIdIdioma = tabla.Columns.Contains("IdIdioma");
            return new BE.Usuario
            {
                Id               = Convert.ToInt32(row["Id"]),
                Username         = row["Username"].ToString(),
                Contraseña       = row["Contraseña"].ToString(),
                Rol              = row["Rol"] != DBNull.Value ? row["Rol"].ToString() : null,
                Perfil           = row["Perfil"] != DBNull.Value ? row["Perfil"].ToString() : null,
                Bloqueado        = row["Estado"] != DBNull.Value && Convert.ToInt32(row["Estado"]) == 0,
                IntentosFallidos = row["IntentosFallidos"] != DBNull.Value
                                       ? Convert.ToInt32(row["IntentosFallidos"]) : 0,
                IdIdioma         = tieneIdIdioma && row["IdIdioma"] != DBNull.Value
                                       ? row["IdIdioma"].ToString()
                                       : (idiomaDefault ?? "ES"),
                CantidadBloqueos = tabla.Columns.Contains("CantidadBloqueos") && row["CantidadBloqueos"] != DBNull.Value
                                       ? Convert.ToInt32(row["CantidadBloqueos"]) : 0,
                FechaBloqueo     = tabla.Columns.Contains("FechaBloqueo") && row["FechaBloqueo"] != DBNull.Value
                                       ? (DateTime?)Convert.ToDateTime(row["FechaBloqueo"]) : null,
                RequiereCambioClave = tabla.Columns.Contains("RequiereCambioClave") && row["RequiereCambioClave"] != DBNull.Value
                                       && Convert.ToInt32(row["RequiereCambioClave"]) == 1,
                Nombre          = tabla.Columns.Contains("Nombre")   && row["Nombre"]   != DBNull.Value ? row["Nombre"].ToString()   : null,
                Apellido        = tabla.Columns.Contains("Apellido") && row["Apellido"] != DBNull.Value ? row["Apellido"].ToString() : null,
                Email           = tabla.Columns.Contains("Email")    && row["Email"]    != DBNull.Value ? row["Email"].ToString()    : null,
                FechaNacimiento = tabla.Columns.Contains("FechaNacimiento") && row["FechaNacimiento"] != DBNull.Value
                                       ? (DateTime?)Convert.ToDateTime(row["FechaNacimiento"]) : null
            };
        }

        public BE.Usuario ObtenerPorUsername(string username)
        {
            SqlParameter[] parametros = new SqlParameter[]
            {
                new SqlParameter("@Username", username)
            };

            try
            {
                return LeerUsuarioPorQuery(
                    "SELECT IdUsuario AS Id, Username, Clave AS Contraseña, Rol, Perfil, " +
                    "       Estado, IntentosFallidos, ISNULL(IdIdioma, 'ES') AS IdIdioma, " +
                    "       CantidadBloqueos, FechaBloqueo, RequiereCambioClave, " +
                    "       Nombre, Apellido, Email, FechaNacimiento " +
                    "FROM Usuario WHERE Username = @Username AND Activo = 1",
                    parametros);
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener el usuario desde la base de datos.", ex);
            }
        }

        public void BloquearConTiempo(int idUsuario)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Estado = 0, FechaBloqueo = GETDATE(), " +
                    "       CantidadBloqueos = ISNULL(CantidadBloqueos, 0) + 1 " +
                    "WHERE IdUsuario = @id");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al bloquear (progresivo) el usuario ID {idUsuario}.", ex);
            }
        }

        public void AutoDesbloquear(int idUsuario)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Estado = 1, IntentosFallidos = 0, FechaBloqueo = NULL " +
                    "WHERE IdUsuario = @id");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al auto-desbloquear el usuario ID {idUsuario}.", ex);
            }
        }

        public void Desbloquear(int idUsuario)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Estado = 1, IntentosFallidos = 0, " +
                    "       CantidadBloqueos = 0, FechaBloqueo = NULL WHERE IdUsuario = @id");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al desbloquear el usuario ID {idUsuario}.", ex);
            }
        }

        public void EjecutarTransaccion(Action<SqlConnection, SqlTransaction> accion)
            => acceso.EjecutarTransaccion(accion);

        public void EliminarEnTx(SqlConnection conexion, SqlTransaction tx, int idUsuario)
        {
            using (var cmd = new SqlCommand("DELETE FROM Usuario WHERE IdUsuario = @id", conexion, tx))
            {
                cmd.Parameters.AddWithValue("@id", idUsuario);
                cmd.ExecuteNonQuery();
            }
        }

        public void RevertirDesdeEspejoEnTx(SqlConnection conexion, SqlTransaction tx, BE.FilaUsuarioDV valoresEspejo)
        {
            using (var cmd = new SqlCommand(
                "UPDATE Usuario SET Username=@u, Clave=@c, Rol=@r, Perfil=@p, Estado=@e, " +
                "IntentosFallidos=@i, Activo=@a, RequiereCambioClave=@rc, CantidadBloqueos=@cb, " +
                "FechaBloqueo=@fb WHERE IdUsuario=@id", conexion, tx))
            {
                cmd.Parameters.AddRange(EspejoUsuario.ParametrosFila(valoresEspejo));
                cmd.ExecuteNonQuery();
            }
        }

        public int? IncrementarIntentosFallidos(string username)
        {
            int? intentos = null;
            EscribirConDV((cn, tx) =>
            {
                var t = DigitoVerificador.LeerEnTx(cn, tx,
                    "UPDATE Usuario SET IntentosFallidos = ISNULL(IntentosFallidos, 0) + 1 " +
                    "OUTPUT inserted.IdUsuario, inserted.IntentosFallidos " +
                    "WHERE Username = @username AND Activo = 1",
                    new SqlParameter("@username", username ?? string.Empty));
                if (t.Rows.Count > 0) intentos = Convert.ToInt32(t.Rows[0]["IntentosFallidos"]);
                return IdsDe(t);
            });
            return intentos;
        }

        public void ResetearIntentosFallidos(string username)
        {
            try
            {
                EscribirConDV((cn, tx) => IdsDe(DigitoVerificador.LeerEnTx(cn, tx,
                    "UPDATE Usuario SET IntentosFallidos = 0, CantidadBloqueos = 0 OUTPUT inserted.IdUsuario " +
                    "WHERE Username = @username AND Activo = 1 " +
                    "  AND (ISNULL(IntentosFallidos, 0) <> 0 OR ISNULL(CantidadBloqueos, 0) <> 0)",
                    new SqlParameter("@username", username ?? string.Empty))));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError($"[DAL.Usuario.ResetearIntentosFallidos] {ex.Message}");
            }
        }

        public void RestaurarVersion(BE.VersionUsuario v)
        {
            try
            {
                EscribirConDV(v.IdUsuario,
                    "UPDATE Usuario SET Username = @Username, Nombre = @Nombre, Apellido = @Apellido, " +
                    "       FechaNacimiento = @FechaNac, Email = @Email WHERE IdUsuario = @id",
                    new SqlParameter("@Username", (object)v.UsernameSnapshot ?? DBNull.Value),
                    new SqlParameter("@Nombre",   (object)v.NombreSnapshot   ?? DBNull.Value),
                    new SqlParameter("@Apellido", (object)v.ApellidoSnapshot ?? DBNull.Value),
                    new SqlParameter("@FechaNac", (object)v.FechaNacSnapshot ?? DBNull.Value),
                    new SqlParameter("@Email",    (object)v.EmailSnapshot    ?? DBNull.Value));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al restaurar la versión del usuario ID {v.IdUsuario}.", ex);
            }
        }

        public void ResetearClave(int idUsuario, string claveHasheada)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Clave = @clave, RequiereCambioClave = 1 WHERE IdUsuario = @id",
                    new SqlParameter("@clave", claveHasheada));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al resetear la clave del usuario ID {idUsuario}.", ex);
            }
        }

        public void CambiarClave(int idUsuario, string claveHasheada)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Clave = @clave, RequiereCambioClave = 0 WHERE IdUsuario = @id",
                    new SqlParameter("@clave", claveHasheada));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al cambiar la clave del usuario ID {idUsuario}.", ex);
            }
        }

        public void Modificar(int idUsuario, string nombre, string apellido, string username,
                              DateTime? fechaNacimiento, string email)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Username = @username, Nombre = @nombre, Apellido = @apellido, " +
                    "       FechaNacimiento = @fechaNac, Email = @email WHERE IdUsuario = @id",
                    new SqlParameter("@username", (object)username ?? DBNull.Value),
                    new SqlParameter("@nombre",   (object)nombre   ?? DBNull.Value),
                    new SqlParameter("@apellido", (object)apellido ?? DBNull.Value),
                    new SqlParameter("@fechaNac", (object)fechaNacimiento ?? DBNull.Value),
                    new SqlParameter("@email",    (object)email    ?? DBNull.Value));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al modificar el usuario ID {idUsuario}.", ex);
            }
        }

        public void CambiarRol(int idUsuario, string rol)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Rol = @rol, Perfil = @rol WHERE IdUsuario = @id",
                    new SqlParameter("@rol", (object)rol ?? DBNull.Value));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al cambiar el rol del usuario ID {idUsuario}.", ex);
            }
        }

        public override BE.Usuario ObtenerPorId(int idUsuario)
        {
            SqlParameter[] parametros = new SqlParameter[]
            {
                new SqlParameter("@IdUsuario", idUsuario)
            };
            try
            {
                return LeerUsuarioPorQuery(
                    "SELECT IdUsuario AS Id, Username, Clave AS Contraseña, Rol, Perfil, " +
                    "       Estado, IntentosFallidos, ISNULL(IdIdioma, 'ES') AS IdIdioma, " +
                    "       Nombre, Apellido, Email, FechaNacimiento " +
                    "FROM Usuario WHERE IdUsuario = @IdUsuario",
                    parametros);
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener el usuario por ID.", ex);
            }
        }

        public void GuardarIdioma(int idUsuario, string idIdioma)
        {
            try
            {
                acceso.Escribir(
                    "UPDATE Usuario SET IdIdioma = @idIdioma WHERE IdUsuario = @idUsuario",
                    new SqlParameter[]
                    {
                        new SqlParameter("@idUsuario", idUsuario),
                        new SqlParameter("@idIdioma",  idIdioma ?? "ES")
                    });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning(
                    $"[DAL.Usuario.GuardarIdioma] Error al guardar idioma para usuario ID {idUsuario}: {ex.Message}");
            }
        }

        private void EscribirConDV(Func<SqlConnection, SqlTransaction, IEnumerable<int>> escritura)
        {
            acceso.EjecutarTransaccion((cn, tx) =>
            {
                DigitoVerificador.Bloquear(cn, tx, "Usuario");
                ActualizarDVEnTx(cn, tx, escritura(cn, tx));
            });
        }

        private void EscribirConDV(int idUsuario, string sql, params SqlParameter[] parametros)
        {
            EscribirConDV((cn, tx) =>
            {
                using (var cmd = new SqlCommand(sql, cn, tx))
                {
                    cmd.Parameters.AddRange(parametros);
                    cmd.Parameters.AddWithValue("@id", idUsuario);
                    cmd.ExecuteNonQuery();
                }
                return new[] { idUsuario };
            });
        }

        private static List<int> IdsDe(DataTable dt)
        {
            var ids = new List<int>();
            foreach (DataRow r in dt.Rows) ids.Add(Convert.ToInt32(r["IdUsuario"]));
            return ids;
        }

        private static void ActualizarDVEnTx(SqlConnection cn, SqlTransaction tx, IEnumerable<int> ids)
        {
            bool alguna = false;
            var svc = Seguridad.CalculadorDV.Crear();
            foreach (int id in new HashSet<int>(ids ?? new int[0]))
            {
                alguna = true;
                var dt = DigitoVerificador.LeerEnTx(cn, tx,
                    DigitoVerificador.SelectFilasUsuario + " WHERE IdUsuario = @id",
                    new SqlParameter("@id", id));
                if (dt.Rows.Count == 0)
                {
                    EspejoUsuario.EliminarEnTx(cn, tx, id);
                    continue;
                }
                var fila = DigitoVerificador.MapearFilaUsuario(dt.Rows[0]);
                int dvh = svc.CalcularDVH(fila.CamposParaDVH());
                using (var cmd = new SqlCommand("UPDATE Usuario SET DVH = @dvh WHERE IdUsuario = @id", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@dvh", dvh);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
                fila.DVHAlmacenado = dvh;
                EspejoUsuario.UpsertEnTx(cn, tx, fila);
            }
            if (alguna)
                DigitoVerificador.GuardarDVVDesdeAlmacenadosEnTx(cn, tx, "Usuario", "IdUsuario");
        }

        public override List<BE.Usuario> ObtenerTodos()
        {
            return LeerListaUsuarios(soloActivos: true);
        }

        public List<BE.Usuario> ObtenerArchivados()
        {
            return LeerListaUsuarios(soloActivos: false);
        }

        private List<BE.Usuario> LeerListaUsuarios(bool soloActivos)
        {
            var lista = new List<BE.Usuario>();
            string filtro = soloActivos ? "Activo = 1" : "Activo = 0";
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT IdUsuario AS Id, Username, Perfil, Estado, IntentosFallidos, " +
                    "       Activo, FechaBaja, " +
                    "       Nombre, Apellido, Email, FechaNacimiento " +
                    "FROM Usuario WHERE " + filtro + " ORDER BY Username",
                    null);

                bool tieneActivo    = tabla.Columns.Contains("Activo");
                bool tieneFechaBaja = tabla.Columns.Contains("FechaBaja");
                bool tieneNombre    = tabla.Columns.Contains("Nombre");
                bool tieneApellido  = tabla.Columns.Contains("Apellido");
                bool tieneEmail     = tabla.Columns.Contains("Email");
                bool tieneFechaNac  = tabla.Columns.Contains("FechaNacimiento");
                foreach (DataRow row in tabla.Rows)
                {
                    lista.Add(new BE.Usuario
                    {
                        Id = Convert.ToInt32(row["Id"]),
                        Username = row["Username"].ToString(),
                        Perfil = row["Perfil"] != DBNull.Value ? row["Perfil"].ToString() : null,
                        Bloqueado = row["Estado"] != DBNull.Value && Convert.ToInt32(row["Estado"]) == 0,
                        IntentosFallidos = row["IntentosFallidos"] != DBNull.Value
                                              ? Convert.ToInt32(row["IntentosFallidos"]) : 0,
                        Activo = !tieneActivo || row["Activo"] == DBNull.Value || Convert.ToInt32(row["Activo"]) == 1,
                        FechaBaja = tieneFechaBaja && row["FechaBaja"] != DBNull.Value
                                        ? (DateTime?)Convert.ToDateTime(row["FechaBaja"]) : null,
                        Nombre   = tieneNombre   && row["Nombre"]   != DBNull.Value ? row["Nombre"].ToString()   : null,
                        Apellido = tieneApellido && row["Apellido"] != DBNull.Value ? row["Apellido"].ToString() : null,
                        Email    = tieneEmail    && row["Email"]    != DBNull.Value ? row["Email"].ToString()    : null,
                        FechaNacimiento = tieneFechaNac && row["FechaNacimiento"] != DBNull.Value
                                        ? (DateTime?)Convert.ToDateTime(row["FechaNacimiento"]) : null
                    });
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener la lista de usuarios.", ex);
            }
            return lista;
        }

        public void BajaLogica(int idUsuario)
        {
            try
            {
                EscribirConDV(idUsuario,
                    "UPDATE Usuario SET Activo = 0, FechaBaja = GETDATE(), Estado = 0 " +
                    "WHERE IdUsuario = @id");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al archivar (baja lógica) el usuario ID {idUsuario}.", ex);
            }
        }

        public void EliminarFisico(int idUsuario)
        {
            try
            {
                var empleadosDesvinculados = new List<int>();
                acceso.EjecutarTransaccion((conn, tx) =>
                {
                    DigitoVerificador.Bloquear(conn, tx, "Usuario");
                    DigitoVerificador.Bloquear(conn, tx, Empleado.DV_Tabla);
                    using (var cmd = new SqlCommand("SELECT IdEmpleado FROM Empleado WHERE IdUsuario = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", idUsuario);
                        using (var rd = cmd.ExecuteReader())
                            while (rd.Read()) empleadosDesvinculados.Add(rd.GetInt32(0));
                    }
                    void Exec(string sql)
                    {
                        using (var cmd = new SqlCommand(sql, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@id", idUsuario);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    Exec("UPDATE Bitacora        SET usuario   = NULL WHERE usuario   = @id");
                    Exec("UPDATE BitacoraNegocio SET IdUsuario = NULL WHERE IdUsuario = @id");
                    Exec("UPDATE PedidoHistorial SET IdUsuario = NULL WHERE IdUsuario = @id");
                    Exec("UPDATE Empleado        SET IdUsuario = NULL WHERE IdUsuario = @id");
                    Exec("DELETE FROM HistorialUsuario WHERE IdUsuario = @id");
                    Exec("DELETE FROM Usuario WHERE IdUsuario = @id");

                    ActualizarDVEnTx(conn, tx, new[] { idUsuario });
                    DigitoVerificador.ActualizarFilasYDVVEnTx(conn, tx, Empleado.DV_Tabla, Empleado.DV_Pk,
                                                              Empleado.DV_Columnas, empleadosDesvinculados);
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al eliminar definitivamente el usuario ID {idUsuario}.", ex);
            }
        }

        public bool TieneRegistrosDeNegocio(int idUsuario)
        {
            DataTable t = acceso.Leer(
                "SELECT CASE WHEN " +
                "  EXISTS (SELECT 1 FROM DictamenContable WHERE IdUsuario = @id) OR " +
                "  EXISTS (SELECT 1 FROM SolicitudBajaPromocion WHERE IdUsuarioSolicita = @id OR IdUsuarioResuelve = @id) OR " +
                "  EXISTS (SELECT 1 FROM Promocion WHERE IdUsuarioAlta = @id) OR " +
                "  EXISTS (SELECT 1 FROM PromocionHistorial WHERE IdUsuario = @id) OR " +
                "  EXISTS (SELECT 1 FROM SugerenciaPromocion WHERE IdUsuarioAlta = @id) OR " +
                "  EXISTS (SELECT 1 FROM DecisionComercial WHERE IdUsuario = @id) OR " +
                "  EXISTS (SELECT 1 FROM MetaComercial WHERE IdUsuario = @id) " +
                "THEN 1 ELSE 0 END AS Tiene",
                new[] { new SqlParameter("@id", idUsuario) });
            return t != null && t.Rows.Count > 0 && Convert.ToInt32(t.Rows[0]["Tiene"]) == 1;
        }

        public int ContarAdministradoresActivos()
        {
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT COUNT(*) AS Total FROM Usuario " +
                    "WHERE Perfil = @perfil AND Activo = 1",
                    new SqlParameter[] { new SqlParameter("@perfil", BE.Roles.Administrador) });
                return tabla.Rows.Count == 0 ? 0 : Convert.ToInt32(tabla.Rows[0]["Total"]);
            }
            catch (Exception ex)
            {
                throw new Exception("Error al contar administradores activos.", ex);
            }
        }

        public List<BE.Usuario> ObtenerArchivadosParaPurga(int diasRetencion)
        {
            var lista = new List<BE.Usuario>();
            try
            {
                DataTable tabla = acceso.Leer(
                    "SELECT IdUsuario AS Id, Username, Perfil, FechaBaja " +
                    "FROM Usuario " +
                    "WHERE Activo = 0 AND FechaBaja IS NOT NULL " +
                    "  AND FechaBaja <= DATEADD(day, -@dias, GETDATE()) " +
                    "ORDER BY FechaBaja",
                    new SqlParameter[] { new SqlParameter("@dias", diasRetencion) });

                foreach (DataRow row in tabla.Rows)
                {
                    lista.Add(new BE.Usuario
                    {
                        Id        = Convert.ToInt32(row["Id"]),
                        Username  = row["Username"].ToString(),
                        Perfil    = row["Perfil"] != DBNull.Value ? row["Perfil"].ToString() : null,
                        Activo    = false,
                        FechaBaja = row["FechaBaja"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(row["FechaBaja"]) : null
                    });
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error al obtener usuarios archivados para purga.", ex);
            }
            return lista;
        }
    }
}
