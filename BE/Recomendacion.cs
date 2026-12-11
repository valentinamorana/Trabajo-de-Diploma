using System.Collections.Generic;
using System.Linq;

namespace BE
{
    public enum PrioridadRecomendacion
    {
        Alta = 0,
        Media = 1,
        Baja = 2
    }

    public enum NivelConfianza
    {
        Alta = 0,
        Media = 1,
        Baja = 2
    }

    public enum AccionRecomendacion
    {
        SugerirPromocion = 1,
        ExportarContactos = 3,
        OrdenCompra = 4,
        SolicitarBajaPromocion = 7,
        ExtenderPromocion = 8,
        DarDeBajaPrendas = 9,
        EnviarAMantenimiento = 10
    }

    public class LineaOrdenCompra
    {
        public string Categoria { get; set; }
        public string Talle { get; set; }
        public int Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal Subtotal => Cantidad * CostoUnitario;
    }

    public class ParametrosAccion
    {
        public int? IdPlan { get; set; }
        public decimal DescuentoPorcentaje { get; set; }
        public int DuracionDias { get; set; }
        public decimal TasaRetencion { get; set; }
        public decimal IngresoEnRiesgo { get; set; }
        public int ClientesObjetivo { get; set; }
        public int? IdPromocion { get; set; }
        public List<int> Ids { get; set; } = new List<int>();
        public List<ClienteVencimiento> Contactos { get; set; } = new List<ClienteVencimiento>();
        public List<LineaOrdenCompra> Lineas { get; set; } = new List<LineaOrdenCompra>();
    }

    public class OpcionRecomendacion
    {
        public TextoTraducible Descripcion { get; set; }
        public decimal ImpactoEstimado { get; set; }
        public TextoTraducible Formula { get; set; }
        public AccionRecomendacion Accion { get; set; }
        public ParametrosAccion Parametros { get; set; } = new ParametrosAccion();
    }

    public class Recomendacion
    {
        public string TipoRegla { get; set; }
        public string Clave { get; set; }
        public PrioridadRecomendacion Prioridad { get; set; }
        public NivelConfianza Confianza { get; set; }
        public TextoTraducible Titulo { get; set; }
        public TextoTraducible Diagnostico { get; set; }
        public TextoTraducible Motivo { get; set; }
        public OpcionRecomendacion Principal { get; set; }
        public List<OpcionRecomendacion> Alternativas { get; set; } = new List<OpcionRecomendacion>();
        public List<string> Detalle { get; set; } = new List<string>();

        public DecisionComercial UltimaDecision { get; set; }

        public TextoTraducible PrioridadElevada { get; set; }

        public decimal ImpactoEstimado => Principal?.ImpactoEstimado ?? 0m;

        public List<OpcionRecomendacion> Opciones()
        {
            var lista = new List<OpcionRecomendacion>();
            if (Principal != null) lista.Add(Principal);
            if (Alternativas != null) lista.AddRange(Alternativas.Where(a => a != null));
            return lista;
        }
    }
}
