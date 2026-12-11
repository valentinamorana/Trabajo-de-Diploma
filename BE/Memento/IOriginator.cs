namespace BE.Memento
{
    public interface IOriginator
    {
        IMemento CrearMemento(string actor, string detalle);

        void RestaurarDesde(IMemento memento);
    }
}
