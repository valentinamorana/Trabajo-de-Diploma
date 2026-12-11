using System.Collections.Generic;

namespace BLL.Interfaces
{
    public interface IPlanSuscripcionService
    {
        List<BE.PlanSuscripcion> ObtenerActivos();
        List<BE.PlanSuscripcion> ObtenerTodos();
        void Alta(BE.PlanSuscripcion plan);
        void Modificar(BE.PlanSuscripcion plan);
        void Desactivar(int idPlan);
        void Activar(int idPlan);
    }
}
