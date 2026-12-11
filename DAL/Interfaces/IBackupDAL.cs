using System;
using System.Collections.Generic;

namespace DAL.Interfaces
{
    public interface IBackupDAL
    {
        void RealizarBackup(string rutaDestino);

        void RestaurarBackup(string rutaOrigen);

        DateTime? ObtenerFechaBackup(string rutaArchivo);

        List<BE.CambioPosterior> ContarCambiosPosterioresA(DateTime fecha);
    }
}
