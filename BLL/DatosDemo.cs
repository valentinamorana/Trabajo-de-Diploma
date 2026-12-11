using System;

namespace BLL
{
    public class DatosDemo
    {
        private readonly DAL.DatosDemo _dal = new DAL.DatosDemo();

        public const string TextoConfirmacion = DAL.DatosDemo.Confirmacion;

        public string Restablecer(string modulo, string confirmacion)
        {
            BLLHelper.ExigirAdministrador("err.bll.demo.sin_permiso",
                "Solo un Administrador puede restablecer los datos de demo.");
            if (!string.Equals(confirmacion?.Trim(), TextoConfirmacion, StringComparison.Ordinal))
                throw new BE.AppException("err.bll.demo.confirmacion",
                    "El texto de confirmación no coincide: no se restableció nada.");
            if (!_dal.ProcedimientoDisponible())
                throw new BE.AppException("err.bll.demo.sin_procedimiento",
                    "La base no tiene el procedimiento de datos de demo. Ejecute el instalador (script de la base) de esta versión.");

            string backup = new Backup().RestablecerDemoConResguardo(modulo, _dal.Restablecer);

            Servicios.FabricaBitacora.CrearSistema().Registrar(modulo,
                $"{BE.ActividadesBitacora.DatosDemoRestablecidosPrefijo}'{backup}'", BE.Criticidad.Alta);
            return backup;
        }
    }
}
