using System.Collections.Generic;

namespace DAL
{
    public abstract class BaseDAL
    {
        protected readonly Acceso acceso = Acceso.GetInstance();
    }

    public abstract class BaseDAL<T> : BaseDAL where T : class
    {
        public abstract List<T> ObtenerTodos();
        public abstract T ObtenerPorId(int id);
    }
}
