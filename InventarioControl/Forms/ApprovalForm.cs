using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using InventorySystem.Data;
using InventorySystem.Services;

namespace InventorySystem.Forms
{
    public class ApprovalForm : Form
    {
        private DataGridView dgvMovements, dgvDetails;
        private Button btnApprove, btnReject, btnRefresh;
        private Label lblTitle;

        public ApprovalForm() { InitializeComponent(); LoadMovements(); }

        private void InitializeComponent()
        {
            this.Size = new Size(900, 600); this.Text = "Aprobación de Movimientos";
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(245, 247, 250);

            var header = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.FromArgb(30, 58, 138) };
            lblTitle = new Label { Text = "✅  Movimientos Pendientes de Aprobación",
                Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.White,
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            lblTitle.Location = new Point(15, 0);
            header.Controls.Add(lblTitle);

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 45, BackColor = Color.White, Padding = new Padding(8, 6, 8, 6) };
            btnRefresh = MakeBtn("🔄 Actualizar", Color.FromArgb(107, 114, 128));
            btnApprove = MakeBtn("✅ Aprobar", Color.FromArgb(16, 185, 129)); btnApprove.Enabled = false;
            btnReject  = MakeBtn("❌ Rechazar", Color.FromArgb(239, 68, 68));  btnReject.Enabled  = false;
            btnRefresh.Click += (s,e) => LoadMovements();
            btnApprove.Click += (s,e) => ProcessMovement(true);
            btnReject.Click  += (s,e) => ProcessMovement(false);
            toolbar.Controls.AddRange(new System.Windows.Forms.Control[] { btnRefresh, btnApprove, btnReject });

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 300 };

            dgvMovements = MakeGrid(); dgvMovements.SelectionChanged += DgvMovements_SelectionChanged;
            split.Panel1.Controls.Add(dgvMovements);
            split.Panel1.Controls.Add(new Label { Text = "Movimientos pendientes:", Dock = DockStyle.Top, Font = new Font("Segoe UI", 8, FontStyle.Bold), Height = 20, BackColor = Color.White });

            dgvDetails = MakeGrid();
            split.Panel2.Controls.Add(dgvDetails);
            split.Panel2.Controls.Add(new Label { Text = "Detalle del movimiento seleccionado:", Dock = DockStyle.Top, Font = new Font("Segoe UI", 8, FontStyle.Bold), Height = 20, BackColor = Color.White });

            this.Controls.AddRange(new System.Windows.Forms.Control[] { split, toolbar, header });
        }

        private Button MakeBtn(string text, Color color)
        {
            var b = new Button { Text = text, Size = new Size(130, 30), Dock = DockStyle.Left,
                BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9), Margin = new Padding(0, 0, 6, 0) };
            b.FlatAppearance.BorderSize = 0; return b;
        }

        private DataGridView MakeGrid()
        {
            var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
                RowHeadersVisible = false };
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 58, 138);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.EnableHeadersVisualStyles = false;
            return g;
        }

        private void LoadMovements()
        {
            dgvMovements.DataSource = InventoryService.GetPendingMovements();
            dgvDetails.DataSource = null;
            btnApprove.Enabled = btnReject.Enabled = false;
        }

        private void DgvMovements_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvMovements.CurrentRow == null) return;
            int movId = Convert.ToInt32(dgvMovements.CurrentRow.Cells["MovementId"].Value);
            var details = InventoryService.GetMovementDetails(movId);
            var dt = new System.Data.DataTable();
            dt.Columns.AddRange(new[] {
                new System.Data.DataColumn("Producto"), new System.Data.DataColumn("Código"),
                new System.Data.DataColumn("Código de Barras"),
                new System.Data.DataColumn("Cantidad", typeof(decimal)),
                new System.Data.DataColumn("Costo", typeof(decimal)) });
            foreach (var d in details)
                dt.Rows.Add(d.ProductName, d.ProductCode, d.Barcode, d.Quantity, d.UnitCost);
            dgvDetails.DataSource = dt;
            btnApprove.Enabled = btnReject.Enabled = true;
        }

        private void ProcessMovement(bool approve)
        {
            if (dgvMovements.CurrentRow == null) return;
            int movId = Convert.ToInt32(dgvMovements.CurrentRow.Cells["MovementId"].Value);
            string action = approve ? "aprobar" : "rechazar";
            if (MessageBox.Show($"¿Desea {action} este movimiento?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                InventoryService.ApproveMovement(movId, approve);
                MessageBox.Show($"Movimiento {(approve ? "aprobado" : "rechazado")} correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadMovements();
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
