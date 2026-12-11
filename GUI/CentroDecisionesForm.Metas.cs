using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GUI.Inteligencia;

namespace GUI
{
    public partial class CentroDecisionesForm
    {
        private void AgregarPestanaMetas()
        {
            panelMetas.Inicializar(bll, Modulo);
            panelMetas.MetasCambiaron += (s, e) => BtnAnalizar_Click(this, EventArgs.Empty);
            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (tabs.SelectedTab == tabMetas) panelMetas.CargarSiHaceFalta();
            };
        }

        private List<BE.SeguimientoMeta> MetasParaInforme()
        {
            if (panelMetas != null && panelMetas.Cargado) return panelMetas.Seguimiento;
            try { return bll.SeguirMetas(DateTime.Today); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("[CentroDecisiones] Metas para el informe: " + ex.Message);
                return new List<BE.SeguimientoMeta>();
            }
        }

        private void AgregarGraficoMetas(InformeEjecutivo.Datos datos)
        {
            datos.GraficoMetas = panelMetas != null && panelMetas.Cargado ? panelMetas.GraficoPng() : null;
        }
    }
}
