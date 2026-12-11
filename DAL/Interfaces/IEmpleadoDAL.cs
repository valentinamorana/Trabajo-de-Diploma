using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IEmpleadoDAL
    {
        List<BE.Empleado> ObtenerTodos();
        BE.Empleado ObtenerPorId(int idEmpleado);
        BE.Empleado ObtenerPorUsuario(int idUsuario);

        int CrearParaUsuario(int idUsuario, string nombre, string apellido, string email, string puesto);

        int SincronizarDatosPersonales(int idUsuario, string nombre, string apellido, string email);
    }
}
