using System;

namespace BE.Memento
{
    public interface IMemento
    {
        DateTime Fecha { get; }

        string Actor { get; }

        string Detalle { get; }
    }
}
