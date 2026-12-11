using System;
using System.Linq;
using System.Windows.Forms;
using GUI.Inteligencia;
using BLLI = BLL.Inteligencia;

namespace GUI
{
    public partial class CentroDecisionesForm
    {
        private readonly BLLI.AnalisisCohortes cohortesBLL = new BLLI.AnalisisCohortes();
        private BE.MatrizCohortes _cohortes;

        private void InicializarCohortes()
        {
            panelCohortes.ActuarSobrePeorCohorte += PanelCohortes_ActuarSobrePeorCohorte;
        }

        private void TraducirCohortes()
        {
            tabCohortes.Text = Tr("cdc.cohorte.tab", "1b. Permanencia de clientes");
            panelCohortes.Traducir();
        }

        private BE.MatrizCohortes LeerCohortes(DateTime hasta, int? idPlan)
        {
            try { return cohortesBLL.Analizar(hasta, idPlan); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[CentroDecisiones] Cohortes: " + ex.Message);
                return new BE.MatrizCohortes
                {
                    Corte = hasta.Date,
                    Resumen = new BE.TextoTraducible("cdc.cohorte.error", "No se pudo calcular la permanencia de clientes: vuelva a analizar.")
                };
            }
        }

        private void MostrarCohortes() => panelCohortes.Mostrar(_cohortes);

        private void AgregarCohortesAlInforme(InformeEjecutivo.Datos datos)
        {
            datos.Cohortes = _cohortes;
            if (_cohortes != null && !_cohortes.SinDatos && !_cohortes.SinMesesCompletos)
                datos.GraficoCohortes = panelCohortes.GraficoPng();
        }

        private void PanelCohortes_ActuarSobrePeorCohorte(object sender, BE.PeorCohorte peor)
        {
            if (peor == null || _panel == null) return;

            var rec = BLLI.AnalisisCohortes.RecomendacionDeLaPeor(peor, _recs);
            if (rec != null)
            {
                tabs.SelectedTab = tabRecomendaciones;
                if (!_recsVisibles.Contains(rec)) chkMostrarOcultas.Checked = true;
                SeleccionarFuente(dgvRecomendaciones, _recsVisibles.IndexOf(rec));
                MostrarDetalle(RecomendacionSeleccionada());
                MostrarOk(Tr("cdc.cohorte.msg.recomendacion",
                    "Recomendación de bajas del plan {0}: es el plan que más explica las bajas de los clientes que se suscribieron en {1:yyyy-MM}.",
                    new object[] { peor.NombrePlan, peor.Mes }));
                return;
            }

            string motivo = TextosComerciales.R(BLLI.AnalisisCohortes.ExplicarSinRecomendacion(peor, _panel.Contexto, _reglasConError));
            var escenario = peor.IdPlan.HasValue ? BLLI.InteligenciaComercial.EscenarioBase(_panel, peor.IdPlan.Value) : null;
            var item = escenario == null ? null
                : cmbSimPlan.Items.Cast<Item<int?>>().FirstOrDefault(x => x.Valor == escenario.IdPlan);
            if (item == null)
            {
                MessageBox.Show(this, motivo, Tr("cdc.cohorte.btn.actuar", "Actuar sobre el grupo con menor permanencia"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ConfirmarSiNo(motivo + Environment.NewLine + Environment.NewLine +
                    Tr("cdc.cohorte.msg.simular", "¿Desea abrir el Simulador con el plan {0} para evaluar una promoción de retención?",
                       new object[] { escenario.NombrePlan }),
                    Tr("cdc.cohorte.btn.actuar", "Actuar sobre el grupo con menor permanencia")))
                return;
            if (ReferenceEquals(cmbSimPlan.SelectedItem, item))
                CmbSimPlan_SelectedIndexChanged(cmbSimPlan, EventArgs.Empty);
            else
                cmbSimPlan.SelectedItem = item;
            tabs.SelectedTab = tabSimulador;
            MostrarOk(Tr("cdc.cohorte.msg.simulador",
                "Simulador cargado con el plan {0} (menor permanencia: los suscriptos en {1:yyyy-MM}): ajuste los supuestos para evaluar la retención.",
                new object[] { escenario.NombrePlan, peor.Mes }));
        }
    }
}
