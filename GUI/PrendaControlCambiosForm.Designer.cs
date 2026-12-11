namespace GUI
{
    partial class PrendaControlCambiosForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Código generado por el Diseñador de Windows Forms

        private void InitializeComponent()
        {
            this.panelTop       = new System.Windows.Forms.Panel();
            this.lblPrenda      = new System.Windows.Forms.Label();
            this.lblInfo        = new System.Windows.Forms.Label();
            this.dgvVersiones   = new System.Windows.Forms.DataGridView();
            this.panelBotones   = new System.Windows.Forms.Panel();
            this.btnReactivar   = new System.Windows.Forms.Button();
            this.btnCerrar      = new System.Windows.Forms.Button();
            this.lblMensaje     = new System.Windows.Forms.Label();
            this.panelTop.SuspendLayout();
            this.panelBotones.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvVersiones)).BeginInit();
            this.SuspendLayout();

            this.panelTop.BackColor = System.Drawing.Color.FromArgb(230, 230, 240);
            this.panelTop.Dock      = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Size      = new System.Drawing.Size(964, 58);
            this.panelTop.Controls.Add(this.lblPrenda);
            this.panelTop.Controls.Add(this.lblInfo);
            this.panelTop.Name      = "panelTop";

            this.lblPrenda.Location  = new System.Drawing.Point(12, 8);
            this.lblPrenda.Size      = new System.Drawing.Size(940, 22);
            this.lblPrenda.Font      = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblPrenda.Name      = "lblPrenda";
            this.lblPrenda.Text      = "Prenda";

            this.lblInfo.Location  = new System.Drawing.Point(12, 32);
            this.lblInfo.Size      = new System.Drawing.Size(940, 20);
            this.lblInfo.ForeColor = System.Drawing.Color.DimGray;
            this.lblInfo.Name      = "lblInfo";
            this.lblInfo.Tag       = "lbl.prendac.info";
            this.lblInfo.Text      = "Cada alta o modificación de la prenda deja una versión. Reactivar restaura los datos de catálogo; el estado no cambia.";

            this.dgvVersiones.Dock                  = System.Windows.Forms.DockStyle.Fill;
            this.dgvVersiones.AllowUserToAddRows    = false;
            this.dgvVersiones.AllowUserToDeleteRows = false;
            this.dgvVersiones.ReadOnly              = true;
            this.dgvVersiones.MultiSelect           = false;
            this.dgvVersiones.SelectionMode         = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvVersiones.RowHeadersVisible     = false;
            this.dgvVersiones.AutoSizeColumnsMode   = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvVersiones.Name                  = "dgvVersiones";
            this.dgvVersiones.TabIndex              = 0;
            this.dgvVersiones.SelectionChanged     += new System.EventHandler(this.DgvVersiones_SelectionChanged);

            this.panelBotones.Dock   = System.Windows.Forms.DockStyle.Bottom;
            this.panelBotones.Size   = new System.Drawing.Size(964, 48);
            this.panelBotones.Controls.Add(this.lblMensaje);
            this.panelBotones.Controls.Add(this.btnReactivar);
            this.panelBotones.Controls.Add(this.btnCerrar);
            this.panelBotones.Name   = "panelBotones";

            this.lblMensaje.Location = new System.Drawing.Point(12, 14);
            this.lblMensaje.Size     = new System.Drawing.Size(640, 20);
            this.lblMensaje.Anchor   = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.lblMensaje.Name     = "lblMensaje";

            this.btnReactivar.Tag       = "btn.prendac.reactivar";
            this.btnReactivar.Text      = "Reactivar versión";
            this.btnReactivar.Location  = new System.Drawing.Point(664, 9);
            this.btnReactivar.Size      = new System.Drawing.Size(150, 30);
            this.btnReactivar.Anchor    = System.Windows.Forms.AnchorStyles.Right;
            this.btnReactivar.BackColor = Tema.RosaPrimario;
            this.btnReactivar.ForeColor = System.Drawing.Color.White;
            this.btnReactivar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReactivar.FlatAppearance.BorderSize = 0;
            this.btnReactivar.Enabled   = false;
            this.btnReactivar.Name      = "btnReactivar";
            this.btnReactivar.TabIndex  = 1;
            this.btnReactivar.Click    += new System.EventHandler(this.BtnReactivar_Click);

            this.btnCerrar.Tag          = "btn.cerrar";
            this.btnCerrar.Text         = "Cerrar";
            this.btnCerrar.Location     = new System.Drawing.Point(822, 9);
            this.btnCerrar.Size         = new System.Drawing.Size(130, 30);
            this.btnCerrar.Anchor       = System.Windows.Forms.AnchorStyles.Right;
            this.btnCerrar.FlatStyle    = System.Windows.Forms.FlatStyle.Flat;
            this.btnCerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCerrar.Name         = "btnCerrar";
            this.btnCerrar.TabIndex     = 2;

            this.CancelButton    = this.btnCerrar;
            this.BackColor       = System.Drawing.Color.White;
            this.ClientSize      = new System.Drawing.Size(964, 430);
            this.Controls.Add(this.dgvVersiones);
            this.Controls.Add(this.panelBotones);
            this.Controls.Add(this.panelTop);
            this.Font            = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox     = false;
            this.MinimumSize     = new System.Drawing.Size(760, 360);
            this.Name            = "PrendaControlCambiosForm";
            this.ShowInTaskbar   = false;
            this.StartPosition   = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Tag             = "frm.prendac.titulo";
            this.Text            = "Control de cambios de la prenda";
            this.panelTop.ResumeLayout(false);
            this.panelBotones.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvVersiones)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel        panelTop;
        private System.Windows.Forms.Label        lblPrenda;
        private System.Windows.Forms.Label        lblInfo;
        private System.Windows.Forms.DataGridView dgvVersiones;
        private System.Windows.Forms.Panel        panelBotones;
        private System.Windows.Forms.Button       btnReactivar;
        private System.Windows.Forms.Button       btnCerrar;
        private System.Windows.Forms.Label        lblMensaje;
    }
}
