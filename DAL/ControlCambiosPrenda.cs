using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public class ControlCambiosPrenda : Interfaces.IControlCambiosPrendaDAL
    {
        private readonly Acceso acceso = Acceso.GetInstance();

        private const string Select =
            "SELECT pc.IdPrendaC, pc.IdPrenda, pc.Nombre, pc.Descripcion, pc.Talle, pc.Color, pc.Categoria, " +
            "       pc.PrecioReposicion, pc.Estado, pc.FechaCambio, pc.IdUsuario, u.Username, pc.Operacion, pc.Activo " +
            "FROM Prenda_C pc LEFT JOIN Usuario u ON u.IdUsuario = pc.IdUsuario ";

        public List<BE.VersionPrenda> ObtenerPorPrenda(int idPrenda)
        {
            var lista = new List<BE.VersionPrenda>();
            DataTable t = acceso.Leer(Select + "WHERE pc.IdPrenda = @IdPrenda ORDER BY pc.FechaCambio DESC, pc.IdPrendaC DESC",
                new[] { new SqlParameter("@IdPrenda", idPrenda) });
            foreach (DataRow r in t.Rows) lista.Add(Mapear(r));
            return lista;
        }

        public BE.VersionPrenda ObtenerPorId(int idPrendaC)
        {
            DataTable t = acceso.Leer(Select + "WHERE pc.IdPrendaC = @IdPrendaC",
                new[] { new SqlParameter("@IdPrendaC", idPrendaC) });
            return t.Rows.Count > 0 ? Mapear(t.Rows[0]) : null;
        }

        public bool Reactivar(int idPrendaC)
        {
            int afectadas = 0;
            acceso.EjecutarTransaccion((cn, tx) =>
            {
                Acceso.EstablecerContexto(cn, tx, Acceso.OperacionReactivacion);
                using (var cmd = new SqlCommand(
                    "UPDATE p SET Nombre = pc.Nombre, Descripcion = pc.Descripcion, Talle = pc.Talle, Color = pc.Color, " +
                    "             Categoria = pc.Categoria, PrecioReposicion = pc.PrecioReposicion " +
                    "FROM Prenda p JOIN Prenda_C pc ON pc.IdPrenda = p.IdPrenda " +
                    "WHERE pc.IdPrendaC = @IdPrendaC AND pc.Activo = 0 AND p.Estado <> @Baja", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@IdPrendaC", idPrendaC);
                    cmd.Parameters.AddWithValue("@Baja", (int)BE.EstadoPrenda.Baja);
                    afectadas = cmd.ExecuteNonQuery();
                }
                Acceso.EstablecerContexto(cn, tx);
            });
            return afectadas > 0;
        }

        private static BE.VersionPrenda Mapear(DataRow r) => new BE.VersionPrenda
        {
            IdPrendaC        = Convert.ToInt32(r["IdPrendaC"]),
            IdPrenda         = Convert.ToInt32(r["IdPrenda"]),
            Nombre           = r["Nombre"].ToString(),
            Descripcion      = r["Descripcion"] == DBNull.Value ? null : r["Descripcion"].ToString(),
            Talle            = r["Talle"] == DBNull.Value ? null : r["Talle"].ToString(),
            Color            = r["Color"] == DBNull.Value ? null : r["Color"].ToString(),
            Categoria        = r["Categoria"] == DBNull.Value ? null : r["Categoria"].ToString(),
            PrecioReposicion = r["PrecioReposicion"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["PrecioReposicion"]),
            Estado           = (BE.EstadoPrenda)Convert.ToInt32(r["Estado"]),
            FechaCambio      = Convert.ToDateTime(r["FechaCambio"]),
            IdUsuario        = r["IdUsuario"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["IdUsuario"]),
            Usuario          = r["Username"] == DBNull.Value ? null : r["Username"].ToString(),
            Operacion        = r["Operacion"].ToString()[0],
            Activo           = Convert.ToBoolean(r["Activo"])
        };
    }
}
