using System;

namespace BE
{
    public class Prenda
    {
        public int          IdPrenda        { get; set; }
        public DateTime     FechaAlta       { get; set; }
        public string       Nombre          { get; set; }
        public string       Descripcion     { get; set; }
        public string       Talle           { get; set; }
        public string       Color           { get; set; }
        public string       Categoria       { get; set; }
        public EstadoPrenda Estado          { get; set; } = EstadoPrenda.Disponible;

        public int?         IdClienteActual { get; set; }

        public string       NombreCliente   { get; set; }

        public int?         IdUltimoCliente { get; set; }

        public string       NombreUltimoCliente { get; set; }

        public decimal?     PrecioReposicion { get; set; }

        public bool EstaDisponible() => Estado == EstadoPrenda.Disponible;

        public bool PuedeReportarsePerdida() => Estado == EstadoPrenda.EnUso;

        public bool PuedeAnotarseEnEspera() => Estado == EstadoPrenda.EnUso;

        public bool TransicionPermitida(EstadoPrenda nuevo) => ResolverEstado().EsTransicionValida(nuevo);

        public bool ControlarEstado(EstadoPrenda destino) => ResolverEstado().ControlarEstado(this, destino);

        private Estados.Estado ResolverEstado()
        {
            switch (Estado)
            {
                case EstadoPrenda.Disponible: return new Estados.EstadoDisponible();
                case EstadoPrenda.EnLimpieza: return new Estados.EstadoEnLimpieza();
                case EstadoPrenda.EnUso:      return new Estados.EstadoEnUso();
                case EstadoPrenda.Baja:       return new Estados.EstadoBaja();
                default:
                    throw new InvalidOperationException($"Estado de prenda desconocido: {Estado}");
            }
        }
    }
}
