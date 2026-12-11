using System;

namespace BE
{
    public class DesistimientoContratacion
    {
        public int      IdDesistimiento { get; set; }
        public int      IdCliente       { get; set; }
        public int?     IdPlan          { get; set; }
        public Builders.ModalidadCobro? Modalidad { get; set; }
        public string   Motivo          { get; set; }
        public DateTime Fecha           { get; set; }
        public int      IdVendedor      { get; set; }

        public string NombreCliente  { get; set; }
        public string NombrePlan     { get; set; }
        public string NombreVendedor { get; set; }
    }
}
