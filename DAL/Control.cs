using System;
using System.Collections.Generic;
using System.Data;

namespace DAL
{
    public class Control : BaseDAL
    {
        public List<BE.Control> ObtenerTodos()
        {
            var lista = new List<BE.Control>();
            DataTable dt = acceso.Leer(
                "SELECT IdControl, Clave, Formulario FROM Control ORDER BY Formulario, Clave", null);
            if (dt == null) return lista;
            foreach (DataRow row in dt.Rows)
                lista.Add(new BE.Control
                {
                    IdControl  = Convert.ToInt32(row["IdControl"]),
                    Clave      = row["Clave"].ToString(),
                    Formulario = row["Formulario"].ToString()
                });
            return lista;
        }
    }
}
