using System;
using System.Collections.Generic;
using System.Linq;

namespace BE
{
    public enum NivelRetencion { Alta, Media, Baja, Critica }

    public class CeldaCohorte
    {
        public int Desplazamiento { get; set; }
        public int Activos { get; set; }
        public decimal Retencion { get; set; }
        public bool EsParcial { get; set; }
    }

    public class FilaCohorte
    {
        public DateTime Mes { get; set; }
        public int Tamanio { get; set; }
        public List<CeldaCohorte> Celdas { get; set; } = new List<CeldaCohorte>();
        public Dictionary<int, int> AltasPorPlan { get; set; } = new Dictionary<int, int>();
        public Dictionary<int, int> BajasPorPlan { get; set; } = new Dictionary<int, int>();
        public bool Comparable { get; set; }
        public bool EsPeor { get; set; }

        public CeldaCohorte Celda(int desplazamiento) => Celdas.FirstOrDefault(c => c.Desplazamiento == desplazamiento);
    }

    public class PuntoCurvaRetencion
    {
        public int Desplazamiento { get; set; }
        public decimal? Retencion { get; set; }
        public int Cohortes { get; set; }
        public int Clientes { get; set; }
    }

    public class PeorCohorte
    {
        public DateTime Mes { get; set; }
        public int Tamanio { get; set; }
        public int Desplazamiento { get; set; }
        public decimal Retencion { get; set; }
        public decimal? RetencionPromedio { get; set; }
        public int Bajas { get; set; }
        public int? IdPlan { get; set; }
        public string NombrePlan { get; set; }
        public int BajasDelPlan { get; set; }
        public string ClaveRecomendacion { get; set; }
    }

    public class MatrizCohortes
    {
        public DateTime Corte { get; set; }
        public int? IdPlan { get; set; }
        public string NombrePlan { get; set; }
        public int MinimoClientes { get; set; }
        public int MesComparacion { get; set; }
        public int MaximoDesplazamiento { get; set; }
        public List<FilaCohorte> Cohortes { get; set; } = new List<FilaCohorte>();
        public List<PuntoCurvaRetencion> Curva { get; set; } = new List<PuntoCurvaRetencion>();
        public PeorCohorte Peor { get; set; }
        public TextoTraducible MotivoSinPeor { get; set; }
        public TextoTraducible Resumen { get; set; }
        public bool HayParciales => Cohortes.Any(c => c.Celdas.Any(x => x.EsParcial));
        public int TotalClientes => Cohortes.Sum(c => c.Tamanio);
        public bool SinDatos => Cohortes.Count == 0;
        public bool SinMesesCompletos => !SinDatos && !Curva.Any(p => p.Retencion.HasValue);
    }
}
