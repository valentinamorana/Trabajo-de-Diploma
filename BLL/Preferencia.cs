namespace BLL
{
    public class Preferencia
    {
        private readonly DAL.Interfaces.IPreferenciaDAL _dal;

        public Preferencia() : this(new DAL.Preferencia()) { }
        public Preferencia(DAL.Interfaces.IPreferenciaDAL dal) { _dal = dal; }

        public BE.Preferencia Obtener(int idUsuario)
        {
            return _dal.Obtener(idUsuario) ?? new BE.Preferencia { IdUsuario = idUsuario };
        }

        public void Guardar(BE.Preferencia pref)
        {
            if (pref == null)
                throw new BE.AppException("err.bll.pref.nula", "No hay preferencias para guardar.");
            if (!Seguridad.SessionManager.IsLoggedIn)
                throw new BE.AppException("err.bll.sesion_expirada", "La sesión expiró. Vuelva a iniciar sesión.");
            if (Seguridad.SessionManager.GetInstance().Usuario.Id != pref.IdUsuario)
                throw new BE.AppException("err.bll.usuario.preferencia_ajena",
                    "Solo puede cambiar su propia preferencia de idioma.");
            _dal.Guardar(pref);
        }
    }
}
