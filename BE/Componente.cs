using System.Collections.Generic;

namespace BE
{
    public abstract class Componente
    {
        public int Id { get; set; }
        public string Nombre { get; set; }

        public abstract IList<Componente> Hijos { get; }
        public abstract void AgregarHijo(Componente c);
        public abstract void QuitarHijo(Componente c);
        public abstract void VaciarHijos();

        public IList<Patente> ObtenerPatentesEfectivas()
        {
            var acumulador = new Dictionary<int, Patente>();
            RecolectarPatentes(acumulador, new HashSet<int>());
            return new List<Patente>(acumulador.Values);
        }

        internal abstract void RecolectarPatentes(IDictionary<int, Patente> acumulador, HashSet<int> visitados);

        public abstract string ObtenerDescripcion(int nivel = 0);

        public override string ToString()
        {
            return Nombre;
        }
    }
}
