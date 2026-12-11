namespace DAL.Interfaces
{
    public interface IPreferenciaDAL
    {
        BE.Preferencia Obtener(int idUsuario);
        void           Guardar(BE.Preferencia pref);
    }
}
