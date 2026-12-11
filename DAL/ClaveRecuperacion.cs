using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace DAL
{
    public class ClaveRecuperacion : BaseDAL, Interfaces.IClaveRecuperacionDAL
    {
        public void Insertar(string claveHash)
        {
            acceso.Escribir(
                "INSERT INTO ClaveRecuperacion (ClaveHash, Usada, FechaCreacion) VALUES (@h, 0, GETDATE())",
                new SqlParameter[] { new SqlParameter("@h", claveHash) });
        }

        public int ContarTotal()
        {
            DataTable t = acceso.Leer("SELECT COUNT(*) AS N FROM ClaveRecuperacion", null);
            return t.Rows.Count == 0 ? 0 : Convert.ToInt32(t.Rows[0]["N"]);
        }

        public int ContarDisponibles()
        {
            DataTable t = acceso.Leer("SELECT COUNT(*) AS N FROM ClaveRecuperacion WHERE Usada = 0", null);
            return t.Rows.Count == 0 ? 0 : Convert.ToInt32(t.Rows[0]["N"]);
        }

        public List<KeyValuePair<int, string>> ObtenerDisponibles()
        {
            var lista = new List<KeyValuePair<int, string>>();
            DataTable t = acceso.Leer(
                "SELECT IdClave, ClaveHash FROM ClaveRecuperacion WHERE Usada = 0 ORDER BY IdClave", null);
            foreach (DataRow row in t.Rows)
                lista.Add(new KeyValuePair<int, string>(
                    Convert.ToInt32(row["IdClave"]), row["ClaveHash"].ToString()));
            return lista;
        }

        public bool MarcarUsada(int idClave, string username)
        {
            int filas = acceso.Escribir(
                "UPDATE ClaveRecuperacion SET Usada = 1, UsadaPor = @u, FechaUso = GETDATE() " +
                "WHERE IdClave = @id AND Usada = 0",
                new SqlParameter[]
                {
                    new SqlParameter("@id", idClave),
                    new SqlParameter("@u",  (object)username ?? DBNull.Value)
                });
            return filas > 0;
        }
    }
}
