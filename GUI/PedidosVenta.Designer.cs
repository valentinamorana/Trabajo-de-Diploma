namespace GUI
{
    partial class PedidosVenta
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            this.panelTop = new System.Windows.Forms.Panel();
            this.flowAcciones = new System.Windows.Forms.FlowLayoutPanel();
            this.panelBuscar = new System.Windows.Forms.Panel();
            this.btnNuevoPedido = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.btnDesCancelar = new System.Windows.Forms.Button();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.btnHistorial = new System.Windows.Forms.Button();
            this.btnVerFaltantes = new System.Windows.Forms.Button();
            this.btnAjustar = new System.Windows.Forms.Button();
            this.btnDesistirPedido = new System.Windows.Forms.Button();
            this.btnFormalizar = new System.Windows.Forms.Button();
            this.btnConfirmacion = new System.Windows.Forms.Button();
            this.txtBuscar = new System.Windows.Forms.TextBox();
            this.lblConteo = new System.Windows.Forms.Label();
            this.panelDetalle = new System.Windows.Forms.Panel();
            this.dgvDetallePrendas = new System.Windows.Forms.DataGridView();
            this.lblDetalleTitulo = new System.Windows.Forms.Label();
            this.panelStatus = new System.Windows.Forms.Panel();
            this.lblMensaje = new System.Windows.Forms.Label();
            this.dgvPedidos = new System.Windows.Forms.DataGridView();
            this.panelTop.SuspendLayout();
            this.flowAcciones.SuspendLayout();
            this.panelBuscar.SuspendLayout();
            this.panelDetalle.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDetallePrendas)).BeginInit();
            this.panelStatus.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPedidos)).BeginInit();
            this.SuspendLayout();
            this.panelTop.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))), ((int)(((byte)(230)))), ((int)(((byte)(240)))));
            this.panelTop.Controls.Add(this.flowAcciones);
            this.panelTop.Controls.Add(this.panelBuscar);
            this.flowAcciones.Controls.AddRange(new System.Windows.Forms.Control[] {
            this.btnNuevoPedido,
            this.btnCancelar,
            this.btnDesCancelar,
            this.btnVerFaltantes,
            this.btnAjustar,
            this.btnDesistirPedido,
            this.btnFormalizar,
            this.btnHistorial,
            this.btnConfirmacion,
            this.btnRefrescar});
            this.flowAcciones.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowAcciones.WrapContents = false;
            this.flowAcciones.AutoSize = true;
            this.flowAcciones.Name = "flowAcciones";
            this.flowAcciones.Padding = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.panelBuscar.Controls.Add(this.lblConteo);
            this.panelBuscar.Controls.Add(this.txtBuscar);
            this.panelBuscar.Dock = System.Windows.Forms.DockStyle.Right;
            this.panelBuscar.Name = "panelBuscar";
            this.panelBuscar.Size = new System.Drawing.Size(320, 40);
            this.txtBuscar.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.txtBuscar.Location = new System.Drawing.Point(116, 6);
            this.txtBuscar.Name = "txtBuscar";
            this.txtBuscar.Size = new System.Drawing.Size(200, 23);
            this.txtBuscar.TabIndex = 11;
            this.txtBuscar.TextChanged += new System.EventHandler(this.TxtBuscar_TextChanged);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Padding = new System.Windows.Forms.Padding(8, 8, 8, 4);
            this.panelTop.Size = new System.Drawing.Size(1000, 50);
            this.panelTop.TabIndex = 0;
            this.btnNuevoPedido.Name = "btnNuevoPedido";
            this.btnNuevoPedido.TabIndex = 0;
            this.btnNuevoPedido.Tag  = "btn.nuevopedido";
            this.btnNuevoPedido.Text = "+ Nuevo Pedido";
            this.btnNuevoPedido.Click += new System.EventHandler(this.BtnNuevoPedido_Click);
            this.btnCancelar.Enabled = false;
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.TabIndex = 1;
            this.btnCancelar.Tag  = "btn.cancelarpedido";
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.Click += new System.EventHandler(this.BtnCancelarPedido_Click);
            this.btnDesCancelar.Enabled = false;
            this.btnDesCancelar.Name = "btnDesCancelar";
            this.btnDesCancelar.TabIndex = 2;
            this.btnDesCancelar.Tag  = "btn.ped.reactivar";
            this.btnDesCancelar.Text = "Reactivar";
            this.btnDesCancelar.Click += new System.EventHandler(this.BtnDesCancelarPedido_Click);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.TabIndex = 3;
            this.btnRefrescar.Text = "Actualizar";
            this.btnRefrescar.Click += new System.EventHandler(this.BtnRefrescar_Click);
            this.btnHistorial.Enabled = false;
            this.btnHistorial.Name = "btnHistorial";
            this.btnHistorial.TabIndex = 4;
            this.btnHistorial.Tag  = "btn.historial";
            this.btnHistorial.Text = "Historial";
            this.btnHistorial.Click += new System.EventHandler(this.BtnHistorial_Click);
            this.btnVerFaltantes.Enabled = false;
            this.btnVerFaltantes.Name = "btnVerFaltantes";
            this.btnVerFaltantes.TabIndex = 6;
            this.btnVerFaltantes.Tag  = "btn.ped.verfaltantes";
            this.btnVerFaltantes.Text = "Ver faltantes";
            this.btnVerFaltantes.Click += new System.EventHandler(this.BtnVerFaltantes_Click);
            this.btnAjustar.Enabled = false;
            this.btnAjustar.Name = "btnAjustar";
            this.btnAjustar.TabIndex = 7;
            this.btnAjustar.Tag  = "btn.ped.ajustar";
            this.btnAjustar.Text = "Ajustar selección";
            this.btnAjustar.Click += new System.EventHandler(this.BtnAjustar_Click);
            this.btnDesistirPedido.Enabled = false;
            this.btnDesistirPedido.Name = "btnDesistirPedido";
            this.btnDesistirPedido.TabIndex = 8;
            this.btnDesistirPedido.Tag  = "btn.ped.desistir";
            this.btnDesistirPedido.Text = "Registrar desistimiento";
            this.btnDesistirPedido.Click += new System.EventHandler(this.BtnDesistirPedido_Click);
            this.btnFormalizar.Enabled = false;
            this.btnFormalizar.Name = "btnFormalizar";
            this.btnFormalizar.TabIndex = 9;
            this.btnFormalizar.Tag  = "btn.ped.formalizar";
            this.btnFormalizar.Text = "Formalizar pedido";
            this.btnFormalizar.Click += new System.EventHandler(this.BtnFormalizar_Click);
            this.btnConfirmacion.Enabled = false;
            this.btnConfirmacion.Name = "btnConfirmacion";
            this.btnConfirmacion.TabIndex = 10;
            this.btnConfirmacion.Tag  = "btn.documentos";
            this.btnConfirmacion.Text = "Documentos ▾";
            this.btnConfirmacion.Click += new System.EventHandler(this.BtnConfirmacion_Click);
            this.lblConteo.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblConteo.ForeColor = System.Drawing.Color.DimGray;
            this.lblConteo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.lblConteo.Location = new System.Drawing.Point(0, 10);
            this.lblConteo.Name = "lblConteo";
            this.lblConteo.Size = new System.Drawing.Size(110, 23);
            this.lblConteo.TextAlign = System.Drawing.ContentAlignment.TopRight;
            this.lblConteo.TabIndex = 5;
            this.panelDetalle.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(250)))));
            this.panelDetalle.Controls.Add(this.dgvDetallePrendas);
            this.panelDetalle.Controls.Add(this.lblDetalleTitulo);
            this.panelDetalle.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelDetalle.Location = new System.Drawing.Point(0, 394);
            this.panelDetalle.Name = "panelDetalle";
            this.panelDetalle.Padding = new System.Windows.Forms.Padding(8);
            this.panelDetalle.Size = new System.Drawing.Size(1000, 180);
            this.panelDetalle.TabIndex = 3;
            this.dgvDetallePrendas.AllowUserToAddRows = false;
            this.dgvDetallePrendas.AllowUserToDeleteRows = false;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(248)))), ((int)(((byte)(252)))));
            this.dgvDetallePrendas.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            this.dgvDetallePrendas.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvDetallePrendas.BackgroundColor = System.Drawing.Color.White;
            this.dgvDetallePrendas.BorderStyle = System.Windows.Forms.BorderStyle.None;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(182)))), ((int)(((byte)(193)))));
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.Black;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dgvDetallePrendas.DefaultCellStyle = dataGridViewCellStyle2;
            this.dgvDetallePrendas.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDetallePrendas.Location = new System.Drawing.Point(8, 30);
            this.dgvDetallePrendas.Name = "dgvDetallePrendas";
            this.dgvDetallePrendas.ReadOnly = true;
            this.dgvDetallePrendas.RowHeadersVisible = false;
            this.dgvDetallePrendas.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDetallePrendas.Size = new System.Drawing.Size(984, 142);
            this.dgvDetallePrendas.TabIndex = 1;
            this.lblDetalleTitulo.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(224)))), ((int)(((byte)(224)))));
            this.lblDetalleTitulo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblDetalleTitulo.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblDetalleTitulo.Location = new System.Drawing.Point(8, 8);
            this.lblDetalleTitulo.Name = "lblDetalleTitulo";
            this.lblDetalleTitulo.Padding = new System.Windows.Forms.Padding(4, 2, 0, 0);
            this.lblDetalleTitulo.Size = new System.Drawing.Size(984, 22);
            this.lblDetalleTitulo.TabIndex = 0;
            this.lblDetalleTitulo.Tag  = "lbl.prendaspedido";
            this.lblDetalleTitulo.Text = "Prendas del pedido seleccionado";
            this.panelStatus.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(230)))), ((int)(((byte)(230)))), ((int)(((byte)(240)))));
            this.panelStatus.Controls.Add(this.lblMensaje);
            this.panelStatus.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelStatus.Location = new System.Drawing.Point(0, 574);
            this.panelStatus.Name = "panelStatus";
            this.panelStatus.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
            this.panelStatus.Size = new System.Drawing.Size(1000, 26);
            this.panelStatus.TabIndex = 2;
            this.lblMensaje.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblMensaje.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblMensaje.Location = new System.Drawing.Point(8, 4);
            this.lblMensaje.Name = "lblMensaje";
            this.lblMensaje.Size = new System.Drawing.Size(984, 18);
            this.lblMensaje.TabIndex = 0;
            this.dgvPedidos.AllowUserToAddRows = false;
            this.dgvPedidos.AllowUserToDeleteRows = false;
            dataGridViewCellStyle3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(248)))), ((int)(((byte)(252)))));
            this.dgvPedidos.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle3;
            this.dgvPedidos.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvPedidos.BackgroundColor = System.Drawing.Color.White;
            this.dgvPedidos.BorderStyle = System.Windows.Forms.BorderStyle.None;
            dataGridViewCellStyle4.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle4.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle4.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle4.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle4.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(182)))), ((int)(((byte)(193)))));
            dataGridViewCellStyle4.SelectionForeColor = System.Drawing.Color.Black;
            dataGridViewCellStyle4.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dgvPedidos.DefaultCellStyle = dataGridViewCellStyle4;
            this.dgvPedidos.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPedidos.Location = new System.Drawing.Point(0, 52);
            this.dgvPedidos.Name = "dgvPedidos";
            this.dgvPedidos.ReadOnly = true;
            this.dgvPedidos.RowHeadersVisible = false;
            this.dgvPedidos.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPedidos.MultiSelect = false;
            this.dgvPedidos.Size = new System.Drawing.Size(1000, 342);
            this.dgvPedidos.TabIndex = 1;
            this.dgvPedidos.SelectionChanged += new System.EventHandler(this.DgvPedidos_SelectionChanged);
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1000, 600);
            this.Controls.Add(this.dgvPedidos);
            this.Controls.Add(this.panelDetalle);
            this.Controls.Add(this.panelStatus);
            this.Controls.Add(this.panelTop);
            this.MinimumSize = new System.Drawing.Size(820, 480);
            this.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.Name = "PedidosVenta";
            this.Tag  = "frm.pedidosventa";
            this.Text = "Pedidos de Venta";
            this.Load += new System.EventHandler(this.PedidosVenta_Load);
            this.flowAcciones.ResumeLayout(false);
            this.panelBuscar.ResumeLayout(false);
            this.panelBuscar.PerformLayout();
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            this.panelDetalle.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvDetallePrendas)).EndInit();
            this.panelStatus.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPedidos)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel        panelTop;
        private System.Windows.Forms.FlowLayoutPanel flowAcciones;
        private System.Windows.Forms.Panel        panelBuscar;
        private System.Windows.Forms.Button       btnNuevoPedido;
        private System.Windows.Forms.Button       btnCancelar;
        private System.Windows.Forms.Button       btnDesCancelar;
        private System.Windows.Forms.Button       btnRefrescar;
        private System.Windows.Forms.Button       btnHistorial;
        private System.Windows.Forms.Button       btnVerFaltantes;
        private System.Windows.Forms.Button       btnAjustar;
        private System.Windows.Forms.Button       btnDesistirPedido;
        private System.Windows.Forms.Button       btnFormalizar;
        private System.Windows.Forms.Button       btnConfirmacion;
        private System.Windows.Forms.TextBox      txtBuscar;
        private System.Windows.Forms.Label        lblConteo;
        private System.Windows.Forms.Panel        panelDetalle;
        private System.Windows.Forms.Label        lblDetalleTitulo;
        private System.Windows.Forms.DataGridView dgvDetallePrendas;
        private System.Windows.Forms.Panel        panelStatus;
        private System.Windows.Forms.Label        lblMensaje;
        private System.Windows.Forms.DataGridView dgvPedidos;
    }
}
