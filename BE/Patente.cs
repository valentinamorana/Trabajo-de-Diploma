using System;
using System.Collections.Generic;

namespace BE
{
    public class Patente : Componente
    {
        public string NombreMenu { get; set; }

        public bool Asignado { get; set; }

        public override IList<Componente> Hijos => new List<Componente>(0);

        public override void AgregarHijo(Componente c)
        {
            throw new InvalidOperationException(
                "Un permiso simple (Patente) no puede contener hijos. Solo las Familias admiten hijos.");
        }

        public override void QuitarHijo(Componente c)
        {
            throw new InvalidOperationException(
                "Un permiso simple (Patente) no tiene hijos que quitar.");
        }

        public override void VaciarHijos() { }

        internal override void RecolectarPatentes(IDictionary<int, Patente> acumulador, HashSet<int> visitados)
        {
            if (!acumulador.ContainsKey(Id)) acumulador[Id] = this;
        }

        public override string ObtenerDescripcion(int nivel = 0)
        {
            string sangria = new string(' ', nivel * 2);
            string menu    = string.IsNullOrEmpty(NombreMenu) ? string.Empty : $" ({NombreMenu})";
            return $"{sangria}- [Patente] {Nombre}{menu}";
        }
    }
}
