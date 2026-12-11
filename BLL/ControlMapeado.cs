using System;
using System.Collections.Generic;
using System.Linq;

namespace BLL
{
    public class ControlMapeado
    {
        public const string FormularioMenu = "Menu";

        private readonly DAL.Interfaces.IControlMapeadoDAL _dal;

        public ControlMapeado() : this(new DAL.ControlMapeado()) { }
        public ControlMapeado(DAL.Interfaces.IControlMapeadoDAL dal) { _dal = dal; }

        public List<BE.ControlMapeado> ObtenerTodos() => _dal.ObtenerTodos();

        public static List<BE.ControlMapeado> AplicablesA(IEnumerable<BE.ControlMapeado> todos, string formulario)
        {
            if (todos == null || string.IsNullOrEmpty(formulario)
                || string.Equals(formulario, FormularioMenu, StringComparison.OrdinalIgnoreCase))
                return new List<BE.ControlMapeado>();
            return todos.Where(c => c != null
                                    && string.Equals(c.Formulario, formulario, StringComparison.OrdinalIgnoreCase))
                        .ToList();
        }

        public static HashSet<int> PatentesDe(BE.Usuario usuario)
        {
            var patentes = new HashSet<int>();
            if (usuario?.Permisos != null)
                foreach (var p in usuario.Permisos) patentes.Add(p.Id);
            return patentes;
        }

        public static bool TieneAcceso(BE.ControlMapeado mapeo, bool esAdmin, ICollection<int> patentesUsuario)
            => esAdmin || (mapeo != null && patentesUsuario != null && patentesUsuario.Contains(mapeo.IdPermiso));
    }
}
