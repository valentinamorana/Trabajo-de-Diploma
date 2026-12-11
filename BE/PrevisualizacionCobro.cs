namespace BE
{
    public class PrevisualizacionCobro
    {
        public int     CantidadCargosPendientes { get; set; }
        public decimal TotalCargosPendientes    { get; set; }

        public bool TieneCargosPendientes => CantidadCargosPendientes > 0;

        public decimal Bruto { get; set; }
        public decimal Descuento { get; set; }
        public string NombrePromocion { get; set; }
        public bool UsaCreditoReferido { get; set; }

        public decimal Total => System.Math.Max(0, Bruto - Descuento) + TotalCargosPendientes;
    }
}
