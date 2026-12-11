using System;

namespace BE
{
    public class Empleado
    {
        public int IdEmpleado { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string DNI { get; set; }
        public string Email { get; set; }
        public DateTime FechaIngreso { get; set; }
        public string Puesto { get; set; }
        public string Legajo { get; set; }

        public int? IdUsuario { get; set; }
        public string Username { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellido}";
    }
}
