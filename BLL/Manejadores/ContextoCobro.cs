namespace BLL.Manejadores
{
    public class ContextoCobro
    {
        public BE.Cliente Cliente { get; set; }
        public DecisionCobro Decision { get; set; }

        public BE.Builders.ModalidadCobro Modalidad { get; set; }

        public string Actor { get; set; }
        public string Modulo { get; set; }

        public int? IdMedioPago { get; set; }
    }
}
