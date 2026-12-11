using System;
using System.Collections.Generic;

namespace BE
{
    public class Usuario : Memento.IOriginator
    {
        public int Id { get; set; }

        public string Username { get; set; }

        public string Contraseña { get; set; }

        public string Perfil { get; set; }

        public string Rol { get; set; }

        public string Nombre { get; set; }

        public string Apellido { get; set; }

        public DateTime? FechaNacimiento { get; set; }

        public string Email { get; set; }

        public bool EsAdministrador =>
            Roles.EsAdministrador(Perfil) || Roles.EsAdministrador(Rol);

        public List<Permiso> Permisos { get; set; } = new List<Permiso>();

        public bool Bloqueado { get; set; }

        public int IntentosFallidos { get; set; }

        public int CantidadBloqueos { get; set; }

        public DateTime? FechaBloqueo { get; set; }

        public string IdIdioma { get; set; } = "ES";

        public bool Activo { get; set; } = true;

        public DateTime? FechaBaja { get; set; }

        public bool RequiereCambioClave { get; set; }

        public Memento.IMemento CrearMemento(string actor, string detalle)
        {
            return new VersionUsuario
            {
                IdUsuario        = this.Id,
                Fecha            = DateTime.Now,
                Actor            = actor,
                Detalle          = detalle,
                UsernameSnapshot = this.Username,
                NombreSnapshot   = this.Nombre,
                ApellidoSnapshot = this.Apellido,
                FechaNacSnapshot = this.FechaNacimiento,
                EmailSnapshot    = this.Email,
                ClaveSnapshot    = string.Empty,
                EstadoSnapshot   = !this.Bloqueado,
                IntentosSnapshot = this.IntentosFallidos
            };
        }

        public void RestaurarDesde(Memento.IMemento memento)
        {
            var v = memento as VersionUsuario;
            if (v == null)
                throw new InvalidOperationException(
                    "El memento recibido no corresponde a un Usuario.");

            this.Username        = v.UsernameSnapshot;
            this.Nombre          = v.NombreSnapshot;
            this.Apellido        = v.ApellidoSnapshot;
            this.FechaNacimiento = v.FechaNacSnapshot;
            this.Email           = v.EmailSnapshot;
        }
    }
}
