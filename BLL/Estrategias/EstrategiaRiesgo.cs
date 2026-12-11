namespace BLL.Estrategias
{
    public abstract class EstrategiaRiesgo
    {
        public override string ToString() => GetType().Name;

        public abstract BE.ResultadoRiesgo Evaluar(BE.DatosClienteRiesgo datos);
    }
}
