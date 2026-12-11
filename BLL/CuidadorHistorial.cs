using System;
using System.Collections.Generic;
using BE.Memento;

namespace BLL
{
    internal class CuidadorHistorial
    {
        private readonly DAL.VersionUsuario _dalVersion = new DAL.VersionUsuario();

        public void Guardar(int idUsuario, IMemento memento)
        {
            try
            {
                var snapshot = (BE.VersionUsuario)memento;
                snapshot.IdUsuario = idUsuario;
                _dalVersion.Insertar(snapshot);
            }
            catch (BE.AppException) { throw; }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    $"[CuidadorHistorial.Guardar] No se pudo guardar el memento del usuario {idUsuario}: {ex.Message}");
                throw new BE.AppException("err.bll.snapshot_fallido",
                    "No se pudo guardar el estado previo del usuario (control de cambios); " +
                    "la operación se canceló para no perder el historial.");
            }
        }

        public IMemento Obtener(int idVersion)
        {
            return _dalVersion.ObtenerPorId(idVersion);
        }
    }
}
