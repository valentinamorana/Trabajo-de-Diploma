namespace BE
{
    public class TiempoMantenimientoPrenda
    {
        public int IdPrenda { get; set; }
        public string NombrePrenda { get; set; }
        public int CantidadMantenimientos { get; set; }
        public double? DuracionPromedioDias { get; set; }
        public int? DuracionMaximaDias { get; set; }

        public string Motivo { get; set; }

        public string Clave { get; set; }

        public object[] Args { get; set; }
    }
}
