using System;

namespace BE
{
    public class VersionPrenda
    {
        public const char OperacionAlta = 'I';
        public const char OperacionModificacion = 'U';
        public const char OperacionReactivacion = 'R';

        public int          IdPrendaC        { get; set; }
        public int          IdPrenda         { get; set; }
        public string       Nombre           { get; set; }
        public string       Descripcion      { get; set; }
        public string       Talle            { get; set; }
        public string       Color            { get; set; }
        public string       Categoria        { get; set; }
        public decimal?     PrecioReposicion { get; set; }
        public EstadoPrenda Estado           { get; set; }
        public DateTime     FechaCambio      { get; set; }
        public int?         IdUsuario        { get; set; }
        public string       Usuario          { get; set; }
        public char         Operacion        { get; set; }
        public bool         Activo           { get; set; }

        public bool MismosDatosDeCatalogo(Prenda p) =>
            p != null && Nombre == p.Nombre && (Descripcion ?? "") == (p.Descripcion ?? "") && (Talle ?? "") == (p.Talle ?? "")
            && (Color ?? "") == (p.Color ?? "") && (Categoria ?? "") == (p.Categoria ?? "") && PrecioReposicion == p.PrecioReposicion;
    }
}
