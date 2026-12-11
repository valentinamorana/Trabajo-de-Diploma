using System;

namespace BLL.Manejadores
{
    public class ContextoRenovacion
    {
        public BE.Cliente Cliente { get; set; }
        public DecisionRenovacion Decision { get; set; }

        public int? IdPlanNuevo { get; set; }

        public DateTime? FechaPausaHasta { get; set; }

        public BE.Builders.ModalidadCobro Modalidad { get; set; }
        public string Actor { get; set; }
        public string Modulo { get; set; }
    }
}
