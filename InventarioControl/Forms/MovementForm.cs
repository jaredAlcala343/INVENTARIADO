using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using InventorySystem.Data;
using InventorySystem.Models;
using InventorySystem.Services;

namespace InventorySystem.Forms
{
    public class MovementForm : Form
    {
        private readonly string _movementType;
        private ComboBox cmbSourceWh, cmbDestWh, cmbSupplier, cmbCustomer, cmbInvoice;
        private TextBox txtBarcode, txtNotes;
        private DataGridView dgvDetails;
        private Button btnScan, btnSave, btnPrintBarcodes;
        private List<MovementDetail> _details = new();

        public MovementForm(string movementType)
        {
            _movementType = movementType;
            InitializeComponent();
            LoadCombos();
        }

        private void InitializeComponent()
        {
            string title = _movementType switch { "ENTRADA"=>"📥 Nueva Entrada","SALIDA"=>"📤 Nueva Salida","TRASPASO"=>"🔄 Nuevo Traspaso",_=>"Movimiento" };
            this.Size = new Size(820, 620); this.Text = title;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(245,247,250);

            var header = new Panel { Dock=DockStyle.Top, Height=50, BackColor=Color.FromArgb(30,58,138) };
            header.Controls.Add(new Label { Text=title, Font=new Font("Segoe UI",11,FontStyle.Bold), ForeColor=Color.White, Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleLeft, Padding=new Padding(15,0,0,0) });

            var pnlTop = new Panel { Dock=DockStyle.Top, Height=100, BackColor=Color.White, Padding=new Padding(12,8,12,8) };

            int y = 10;
            if (_movementType == "ENTRADA" || _movementType == "TRASPASO")
            {
                Add(pnlTop, "Almacén Destino:", 10, y); cmbDestWh = AddCombo(pnlTop, 120, y, 200);
            }
            if (_movementType == "SALIDA" || _movementType == "TRASPASO")
            {
                Add(pnlTop, "Almacén Origen:", 340, y); cmbSourceWh = AddCombo(pnlTop, 450, y, 200);
            }
            y = 42;
            if (_movementType == "ENTRADA")
            {
                Add(pnlTop, "Proveedor:", 10, y); cmbSupplier = AddCombo(pnlTop, 100, y, 220);
                Add(pnlTop, "Factura:", 340, y); cmbInvoice = AddCombo(pnlTop, 410, y, 220);
            }
            if (_movementType == "SALIDA")
            {
                Add(pnlTop, "Almacén:", 10, y); cmbSourceWh ??= AddCombo(pnlTop, 100, y, 200);
                Add(pnlTop, "Cliente:", 320, y); cmbCustomer = AddCombo(pnlTop, 390, y, 240);
            }
            Add(pnlTop, "Notas:", 10, y+32); txtNotes = new TextBox { Location=new Point(65,y+30), Size=new Size(560,22), Font=new Font("Segoe UI",9), BorderStyle=BorderStyle.FixedSingle }; pnlTop.Controls.Add(txtNotes);

            var pnlScan = new Panel { Dock=DockStyle.Top, Height=44, BackColor=Color.FromArgb(239,246,255), Padding=new Padding(12,8,12,0) };
            Add(pnlScan, "🔍 Código:", 0, 10);
            txtBarcode = new TextBox { Location=new Point(80,8), Size=new Size(340,26), Font=new Font("Segoe UI",10), PlaceholderText="Escanee o escriba código/barras..." }; pnlScan.Controls.Add(txtBarcode);
            txtBarcode.KeyDown += (s,e) => { if(e.KeyCode==Keys.Enter){btnScan.PerformClick();e.SuppressKeyPress=true;} };
            btnScan = new Button { Text="Agregar", Location=new Point(428,8), Size=new Size(80,26), BackColor=Color.FromArgb(59,130,246), ForeColor=Color.White, FlatStyle=FlatStyle.Flat }; pnlScan.Controls.Add(btnScan);
            btnScan.Click += BtnScan_Click;

            dgvDetails = new DataGridView { Dock=DockStyle.Fill, ReadOnly=false, AllowUserToAddRows=false,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor=Color.White, BorderStyle=BorderStyle.None, RowHeadersVisible=false };
            dgvDetails.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);
            dgvDetails.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
            dgvDetails.EnableHeadersVisualStyles=false;
            dgvDetails.Columns.AddRange(new DataGridViewColumn[] {
                new DataGridViewTextBoxColumn { HeaderText="ProductId", Name="ProductId", Visible=false },
                new DataGridViewTextBoxColumn { HeaderText="Código", Name="Codigo", Width=90, ReadOnly=true },
                new DataGridViewTextBoxColumn { HeaderText="Producto", Name="Producto", ReadOnly=true },
                new DataGridViewTextBoxColumn { HeaderText="Cód. Barras", Name="Barcode", Width=110, ReadOnly=true },
                new DataGridViewTextBoxColumn { HeaderText="Cantidad", Name="Cantidad", Width=80 },
                new DataGridViewTextBoxColumn { HeaderText="Costo", Name="Costo", Width=80 },
                new DataGridViewButtonColumn   { HeaderText="", Name="Eliminar", Text="✕", UseColumnTextForButtonValue=true, Width=40 }
            });
            dgvDetails.CellClick += (s,e) => { if(e.RowIndex>=0 && e.ColumnIndex==dgvDetails.Columns["Eliminar"].Index){ _details.RemoveAt(e.RowIndex); RefreshGrid(); }};

            var pnlBottom = new Panel { Dock=DockStyle.Bottom, Height=46, BackColor=Color.White, Padding=new Padding(12,8,12,8) };
            btnSave = new Button { Text="💾 Guardar Movimiento", Dock=DockStyle.Right, Width=200, BackColor=Color.FromArgb(30,58,138), ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI",9,FontStyle.Bold) };
            btnSave.Click += BtnSave_Click;
            if (_movementType == "ENTRADA")
            {
                btnPrintBarcodes = new Button { Text="🖨 Imprimir Etiquetas", Dock=DockStyle.Right, Width=160, BackColor=Color.FromArgb(107,114,128), ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Margin=new Padding(0,0,6,0) };
                btnPrintBarcodes.Click += (s,e) => { if(_details.Any()) BarcodeService.PrintBarcodes(_details.Select(d => new BarcodeLabel { Barcode=d.Barcode??d.ProductCode, ProductCode=d.ProductCode, ProductName=d.ProductName, Copies=1 }).ToList()); };
                pnlBottom.Controls.Add(btnPrintBarcodes);
            }
            pnlBottom.Controls.Add(btnSave);

            this.Controls.AddRange(new System.Windows.Forms.Control[] { dgvDetails, pnlBottom, pnlScan, pnlTop, header });
        }

        private Label Add(Panel p, string text, int x, int y) { var l=new Label{Text=text,Location=new Point(x,y),AutoSize=true,Font=new Font("Segoe UI",8)}; p.Controls.Add(l); return l; }
        private ComboBox AddCombo(Panel p, int x, int y, int w) { var c=new ComboBox{Location=new Point(x,y),Size=new Size(w,24),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)}; p.Controls.Add(c); return c; }

        private void LoadCombos()
        {
            using var db = new AppDbContext();
            void FillWh(ComboBox cb) { if(cb==null) return; cb.DataSource=db.Warehouses.Where(w=>w.IsActive).OrderBy(w=>w.WarehouseName).Select(w=>new{w.WarehouseId,w.WarehouseName}).ToList(); cb.DisplayMember="WarehouseName"; cb.ValueMember="WarehouseId"; }
            FillWh(cmbDestWh); FillWh(cmbSourceWh);
            if (cmbSupplier!=null) { cmbSupplier.DataSource=db.Suppliers.Where(s=>s.IsActive).OrderBy(s=>s.CompanyName).Select(s=>new{s.SupplierId,s.CompanyName}).ToList(); cmbSupplier.DisplayMember="CompanyName"; cmbSupplier.ValueMember="SupplierId"; }
            if (cmbCustomer!=null) { cmbCustomer.DataSource=db.Customers.Where(c=>c.IsActive).OrderBy(c=>c.CompanyName).Select(c=>new{c.CustomerId,c.CompanyName}).ToList(); cmbCustomer.DisplayMember="CompanyName"; cmbCustomer.ValueMember="CustomerId"; }
            if (cmbInvoice!=null) { cmbInvoice.DataSource=db.Invoices.Where(i=>i.InvoiceType=="COMPRA").OrderByDescending(i=>i.InvoiceDate).Select(i=>new{i.InvoiceId,i.InvoiceNumber}).ToList(); cmbInvoice.DisplayMember="InvoiceNumber"; cmbInvoice.ValueMember="InvoiceId"; }
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBarcode.Text)) return;
            var p = InventoryService.GetProductByBarcode(txtBarcode.Text.Trim());
            if (p == null) { MessageBox.Show("Producto no encontrado.", "Aviso"); return; }
            if (_details.Any(d => d.ProductId == p.ProductId)) { MessageBox.Show("Producto ya agregado.", "Aviso"); return; }
            _details.Add(new MovementDetail { ProductId=p.ProductId, ScannedBarcode=txtBarcode.Text.Trim(), Quantity=1, UnitCost=p.CostPrice, Verified=true, Product=p });
            RefreshGrid();
            txtBarcode.Clear(); txtBarcode.Focus();
        }

        private void RefreshGrid()
        {
            dgvDetails.Rows.Clear();
            foreach (var d in _details)
                dgvDetails.Rows.Add(d.ProductId, d.ProductCode, d.ProductName, d.Barcode, d.Quantity, d.UnitCost, "✕");
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!_details.Any()) { MessageBox.Show("Agregue al menos un producto.", "Aviso"); return; }
            // Leer cantidades/costos del grid
            for (int i = 0; i < _details.Count; i++)
            {
                if (decimal.TryParse(dgvDetails.Rows[i].Cells["Cantidad"].Value?.ToString(), out decimal q)) _details[i].Quantity = q;
                if (decimal.TryParse(dgvDetails.Rows[i].Cells["Costo"].Value?.ToString(), out decimal c)) _details[i].UnitCost = c;
            }
            try
            {
                var mov = new InventoryMovement
                {
                    MovementType     = _movementType,
                    SourceWarehouseId = cmbSourceWh?.SelectedValue is int sw ? sw : (int?)null,
                    DestWarehouseId  = cmbDestWh?.SelectedValue is int dw ? dw : (int?)null,
                    SupplierId       = cmbSupplier?.SelectedValue is int su ? su : (int?)null,
                    CustomerId       = cmbCustomer?.SelectedValue is int cu ? cu : (int?)null,
                    InvoiceId        = cmbInvoice?.SelectedValue is int inv ? inv : (int?)null,
                    Notes            = txtNotes.Text
                };
                // Limpiar referencias de navegación para EF
                _details.ForEach(d => d.Product = null);
                int movId = InventoryService.CreateMovement(mov, _details);
                MessageBox.Show($"Movimiento creado (#{movId}).\nQueda PENDIENTE de aprobación.", "Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
