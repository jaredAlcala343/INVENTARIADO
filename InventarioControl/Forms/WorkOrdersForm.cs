using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using InventorySystem.Data;
using InventorySystem.Models;
using InventorySystem.Services;

namespace InventorySystem.Forms
{
    public class WorkOrdersForm : Form
    {
        private DataGridView dgvOrders, dgvDetails;
        private TextBox txtBarcode;
        private Button btnScan, btnComplete, btnRefresh;
        private Label lblStatus;

        public WorkOrdersForm() { InitializeComponent(); LoadOrders(); }

        private void InitializeComponent()
        {
            this.Size = new Size(900, 600); this.Text = "Mis Órdenes de Trabajo";
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(245, 247, 250);

            var header = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.FromArgb(30, 58, 138) };
            header.Controls.Add(new Label { Text = "📋  Mis Órdenes de Trabajo",
                Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.White,
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft });

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White,
                FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 8, 8, 8) };
            btnRefresh = Btn("🔄 Actualizar", Color.FromArgb(107,114,128)); btnRefresh.Click += (s,e) => LoadOrders();
            btnComplete = Btn("✅ Completar Orden", Color.FromArgb(16,185,129)); btnComplete.Enabled = false; btnComplete.Click += BtnComplete_Click;
            toolbar.Controls.AddRange(new System.Windows.Forms.Control[] { btnRefresh, btnComplete });

            var scanPanel = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.FromArgb(239,246,255), Padding = new Padding(8,8,8,0) };
            scanPanel.Controls.Add(new Label { Text = "📷 Escanear:", Location = new Point(8,16), AutoSize = true, Font = new Font("Segoe UI", 9) });
            txtBarcode = new TextBox { Location = new Point(90, 12), Size = new Size(300, 26), Font = new Font("Segoe UI", 10), PlaceholderText = "Escanee o escriba el código de barras..." };
            txtBarcode.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { btnScan.PerformClick(); e.SuppressKeyPress = true; } };
            btnScan = new Button { Text = "Verificar", Location = new Point(400, 12), Size = new Size(80, 26),
                BackColor = Color.FromArgb(59, 130, 246), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnScan.Click += BtnScan_Click;
            lblStatus = new Label { Location = new Point(490, 16), AutoSize = true, Font = new Font("Segoe UI", 9) };
            scanPanel.Controls.AddRange(new System.Windows.Forms.Control[] { txtBarcode, btnScan, lblStatus });

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 200 };
            dgvOrders = Grid(); dgvOrders.SelectionChanged += DgvOrders_SelectionChanged;
            split.Panel1.Controls.Add(dgvOrders);
            dgvDetails = Grid();
            split.Panel2.Controls.Add(dgvDetails);

            this.Controls.AddRange(new System.Windows.Forms.Control[] { split, scanPanel, toolbar, header });
        }

        private Button Btn(string t, Color c) { var b = new Button { Text=t, Size=new Size(140,30), BackColor=c, ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Margin=new Padding(0,0,6,0) }; b.FlatAppearance.BorderSize=0; return b; }
        private DataGridView Grid() { var g = new DataGridView { Dock=DockStyle.Fill, ReadOnly=true, AllowUserToAddRows=false, SelectionMode=DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor=Color.White, BorderStyle=BorderStyle.None, RowHeadersVisible=false }; g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138); g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White; g.EnableHeadersVisualStyles=false; return g; }

        private void LoadOrders()
        {
            dgvOrders.DataSource = InventoryService.GetWorkOrders(
                AuthService.CurrentUser.IsNormalUser ? AuthService.CurrentUser.UserId : (int?)null, "PENDIENTE");
            dgvDetails.DataSource = null;
            btnComplete.Enabled = false;
        }

        private void DgvOrders_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvOrders.CurrentRow == null) return;
            int orderId = Convert.ToInt32(dgvOrders.CurrentRow.Cells["OrderId"].Value);
            var details = InventoryService.GetWorkOrderDetails(orderId);
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("DetailId",typeof(int)), new DataColumn("Producto"), new DataColumn("Código"), new DataColumn("Código Barras"), new DataColumn("Requerido",typeof(decimal)), new DataColumn("Surtido",typeof(decimal)), new DataColumn("Verificado",typeof(bool)) });
            foreach (var d in details) dt.Rows.Add(d.DetailId, d.ProductName, d.ProductCode, d.Barcode, d.QuantityRequired, d.QuantitySurted, d.Verified);
            dgvDetails.DataSource = dt;
            ColorRows();
            btnComplete.Enabled = true;
            txtBarcode.Focus();
        }

        private void ColorRows()
        {
            foreach (DataGridViewRow row in dgvDetails.Rows)
            {
                bool verified = Convert.ToBoolean(row.Cells["Verificado"].Value);
                row.DefaultCellStyle.BackColor = verified ? Color.FromArgb(209,250,229) : Color.White;
            }
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBarcode.Text)) return;
            if (dgvOrders.CurrentRow == null) { lblStatus.Text = "⚠ Seleccione una orden"; lblStatus.ForeColor = Color.Orange; return; }

            int orderId = Convert.ToInt32(dgvOrders.CurrentRow.Cells["OrderId"].Value);
            string barcode = txtBarcode.Text.Trim();
            var details = InventoryService.GetWorkOrderDetails(orderId);
            var detail = details.FirstOrDefault(d => d.Barcode == barcode || d.ProductCode == barcode);

            if (detail == null)
            {
                lblStatus.Text = "✗ Producto no encontrado en esta orden"; lblStatus.ForeColor = Color.Red;
            }
            else if (detail.Verified)
            {
                lblStatus.Text = "⚠ Producto ya verificado"; lblStatus.ForeColor = Color.Orange;
            }
            else
            {
                InventoryService.UpdateWorkOrderDetail(detail.DetailId, true, detail.QuantityRequired);
                lblStatus.Text = $"✓ {detail.ProductName} verificado"; lblStatus.ForeColor = Color.Green;
                DgvOrders_SelectionChanged(null, null);
            }
            txtBarcode.Clear(); txtBarcode.Focus();
        }

        private void BtnComplete_Click(object sender, EventArgs e)
        {
            if (dgvOrders.CurrentRow == null) return;
            int orderId = Convert.ToInt32(dgvOrders.CurrentRow.Cells["OrderId"].Value);
            var details = InventoryService.GetWorkOrderDetails(orderId);
            int pending = details.Count(d => !d.Verified);
            if (pending > 0 && MessageBox.Show($"Hay {pending} productos sin verificar. ¿Completar de todas formas?",
                "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            InventoryService.CompleteWorkOrder(orderId);
            MessageBox.Show("Orden completada.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadOrders();
        }
    }
}
