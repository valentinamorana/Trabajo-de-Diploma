using System;
using System.Threading;

namespace BLL
{
    public static class BackupProgramado
    {
        private static readonly TimeSpan PrimeraRevision = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan Periodo         = TimeSpan.FromHours(1);
        private static readonly TimeSpan Frecuencia      = TimeSpan.FromHours(24);

        private static readonly object _lock = new object();
        private static Timer _timer;
        private static int _enCurso;
        private static DateTime? _ultimoErrorRegistrado;

        public static void Iniciar()
        {
            lock (_lock)
            {
                if (_timer != null) return;
                _timer = new Timer(_ => Revisar(), null, PrimeraRevision, Periodo);
            }
        }

        private static readonly TimeSpan EsperaAlDetener = TimeSpan.FromMinutes(2);

        public static void Detener()
        {
            lock (_lock)
            {
                if (_timer == null) return;
                var terminado = new ManualResetEvent(false);
                if (!_timer.Dispose(terminado) || terminado.WaitOne(EsperaAlDetener))
                    terminado.Dispose();
                _timer = null;
            }
        }

        public static ResultadoBackupAutomatico Revisar()
        {
            if (Interlocked.CompareExchange(ref _enCurso, 1, 0) != 0)
                return ResultadoBackupAutomatico.Salteado("Hay una revisión en curso.");
            try
            {
                if (Configuracion.IntegridadComprometida)
                    return ResultadoBackupAutomatico.Salteado("La integridad de la base está comprometida.");

                DateTime ahora = DateTime.Now;
                if (ahora < Backup.ProximoBackupProgramado(ahora))
                    return ResultadoBackupAutomatico.Salteado("Todavía no pasaron 24 h desde el último backup.");

                var bll = new Backup();
                var r = bll.HacerBackupAutomatico(OrigenBackup.Programado);
                if (r.Estado == EstadoBackupAutomatico.Fallido &&
                    (!_ultimoErrorRegistrado.HasValue || ahora - _ultimoErrorRegistrado.Value >= Frecuencia))
                {
                    bll.RegistrarFalloAutomatico(OrigenBackup.Programado, r);
                    _ultimoErrorRegistrado = ahora;
                }
                return r;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[BackupProgramado.Revisar] " + ex.Message);
                return ResultadoBackupAutomatico.Fallido(Backup.CarpetaBackups, ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _enCurso, 0);
            }
        }
    }
}
