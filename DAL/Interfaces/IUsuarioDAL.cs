using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace DAL.Interfaces
{
    public interface IUsuarioDAL
    {
        List<BE.Usuario> ObtenerTodos();
        List<BE.Usuario> ObtenerArchivados();
        BE.Usuario       ObtenerPorUsername(string username);
        BE.Usuario       ObtenerPorId(int idUsuario);
        void             Alta(string username, string clave, string perfil);
        void             Modificar(int idUsuario, string nombre, string apellido, string username, DateTime? fechaNacimiento, string email);
        void             CambiarRol(int idUsuario, string rol);
        void             BloquearConTiempo(int idUsuario);
        void             AutoDesbloquear(int idUsuario);
        void             Desbloquear(int idUsuario);
        int?             IncrementarIntentosFallidos(string username);
        void             ResetearIntentosFallidos(string username);
        void             ResetearClave(int idUsuario, string claveHasheada);
        void             CambiarClave(int idUsuario, string claveHasheada);
        void             GuardarIdioma(int idUsuario, string idIdioma);
        void             BajaLogica(int idUsuario);
        void             EliminarFisico(int idUsuario);
        bool             TieneRegistrosDeNegocio(int idUsuario);
        int              ContarAdministradoresActivos();
        List<BE.Usuario> ObtenerArchivadosParaPurga(int diasRetencion);

        void EjecutarTransaccion(Action<SqlConnection, SqlTransaction> accion);
        void EliminarEnTx(SqlConnection conexion, SqlTransaction tx, int idUsuario);
        void RevertirDesdeEspejoEnTx(SqlConnection conexion, SqlTransaction tx, BE.FilaUsuarioDV valoresEspejo);

        void RestaurarVersion(BE.VersionUsuario v);
    }
}
