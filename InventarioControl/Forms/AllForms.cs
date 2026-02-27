using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using InventorySystem.Data;
using InventorySystem.Models;
using InventorySystem.Services;

namespace InventorySystem.Forms
{
    // ── Productos ────────────────────────────────────────────────────
    public class ProductsForm : Form
    {
        private DataGridView dgv; private TextBox txtSearch; private Button btnNew, btnEdit, btnBarcode, btnRefresh;
        public ProductsForm() { Init(); Load2(); }
        private void Init()
        {
            this.Size=new Size(950,550); this.Text="Productos"; this.StartPosition=FormStartPosition.CenterParent; this.BackColor=Color.FromArgb(245,247,250);
            var h=Hdr("📦  Catálogo de Productos");
            var tb=TB();
            txtSearch=Inp(tb,"Buscar producto...",0,7,220); txtSearch.TextChanged+=(s,e)=>Load2();
            btnNew=Btn(tb,"➕ Nuevo",Color.FromArgb(16,185,129));    btnNew.Click+=(s,e)=>{new ProductEditForm(0).ShowDialog();Load2();};
            btnEdit=Btn(tb,"✏ Editar",Color.FromArgb(59,130,246));   btnEdit.Click+=(s,e)=>EditSelected();
            btnBarcode=Btn(tb,"🖨 Etiquetas",Color.FromArgb(107,114,128)); btnBarcode.Click+=(s,e)=>PrintSelected();
            btnRefresh=Btn(tb,"🔄",Color.FromArgb(107,114,128));     btnRefresh.Click+=(s,e)=>Load2();
            dgv=Grid(); dgv.CellDoubleClick+=(s,e)=>EditSelected();
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Load2() { dgv.DataSource=InventoryService.GetProducts(txtSearch.Text); FormatGrid(); }
        private void EditSelected() { if(dgv.CurrentRow==null) return; int id=Convert.ToInt32(dgv.CurrentRow.Cells["ProductId"].Value); new ProductEditForm(id).ShowDialog(); Load2(); }
        private void PrintSelected()
        {
            if(dgv.CurrentRow==null) return;
            int id=Convert.ToInt32(dgv.CurrentRow.Cells["ProductId"].Value);
            using var db=new AppDbContext();
            var p=db.Products.Find(id);
            if(p!=null) BarcodeService.PrintBarcodes(new List<BarcodeLabel>{ new BarcodeLabel{Barcode=p.Barcode??p.ProductCode,ProductCode=p.ProductCode,ProductName=p.ProductName,Copies=1} });
        }
        private void FormatGrid()
        {
            foreach(DataGridViewRow r in dgv.Rows)
            {
                decimal qty=Convert.ToDecimal(r.Cells["TotalStock"].Value);
                int min=Convert.ToInt32(r.Cells["MinStock"].Value);
                int rp=Convert.ToInt32(r.Cells["ReorderPoint"].Value);
                r.DefaultCellStyle.BackColor = qty<=min ? Color.FromArgb(254,226,226) : qty<=rp ? Color.FromArgb(254,249,195) : Color.White;
            }
        }
        static Panel Hdr(string t){var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text=t,Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});return h;}
        static Panel TB(){return new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};}
        static TextBox Inp(Panel p,string ph,int x,int y,int w){var t=new TextBox{Location=new Point(x,y),Size=new Size(w,28),Font=new Font("Segoe UI",9),PlaceholderText=ph,BorderStyle=BorderStyle.FixedSingle};p.Controls.Add(t);return t;}
        static Button Btn(Panel p,string t,Color c){var b=new Button{Text=t,Dock=DockStyle.Right,Width=120,BackColor=c,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9),Margin=new Padding(4,0,0,0)};b.FlatAppearance.BorderSize=0;p.Controls.Add(b);return b;}
        static DataGridView Grid(){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.EnableHeadersVisualStyles=false;return g;}
    }

    public class ProductEditForm : Form
    {
        private readonly int _id;
        private TextBox txtCode,txtBarcode,txtName,txtDesc,txtUnit,txtMin,txtMax,txtReorder,txtCost,txtSale;
        private ComboBox cmbCat,cmbSup; private CheckBox chkActive; private Button btnSave;
        public ProductEditForm(int id){_id=id;InitForm();if(id>0)LoadProduct();}
        private void InitForm()
        {
            this.Size=new Size(480,520);this.Text=_id==0?"Nuevo Producto":"Editar Producto";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.White;this.FormBorderStyle=FormBorderStyle.FixedDialog;this.MaximizeBox=false;
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15),AutoSize=true};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Field(tl,"Código:",txtCode=T());Field(tl,"Código Barras:",txtBarcode=T());Field(tl,"Nombre:",txtName=T());Field(tl,"Descripción:",txtDesc=T());
            using var db=new AppDbContext();
            Field(tl,"Categoría:",cmbCat=Cmb(db.Categories.Where(c=>c.IsActive).Select(c=>new{c.CategoryId,c.CategoryName}).ToList(),"CategoryId","CategoryName"));
            Field(tl,"Proveedor:",cmbSup=Cmb(db.Suppliers.Where(s=>s.IsActive).Select(s=>new{s.SupplierId,s.CompanyName}).ToList(),"SupplierId","CompanyName"));
            Field(tl,"Unidad:",txtUnit=T());txtUnit.Text="PZA";
            Field(tl,"Stock Mínimo:",txtMin=T());txtMin.Text="0";
            Field(tl,"Stock Máximo:",txtMax=T());txtMax.Text="100";
            Field(tl,"Punto Reorden:",txtReorder=T());txtReorder.Text="10";
            Field(tl,"Precio Costo:",txtCost=T());txtCost.Text="0";
            Field(tl,"Precio Venta:",txtSale=T());txtSale.Text="0";
            Field(tl,"Activo:",chkActive=new CheckBox{Checked=true,Font=new Font("Segoe UI",9)});
            btnSave=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=40,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold)};
            btnSave.Click+=BtnSave_Click;
            this.Controls.AddRange(new System.Windows.Forms.Control[]{btnSave,tl});
        }
        static void Field(TableLayoutPanel tl,string lbl,System.Windows.Forms.Control ctrl){tl.Controls.Add(new Label{Text=lbl,Font=new Font("Segoe UI",9),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(ctrl);}
        static TextBox T(){return new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,3,0,3)};}
        static ComboBox Cmb<T>(List<T> src,string val,string disp){var c=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)};c.DataSource=src;c.ValueMember=val;c.DisplayMember=disp;return c;}
        private void LoadProduct()
        {
            using var db=new AppDbContext();
            var p=db.Products.Find(_id);if(p==null)return;
            txtCode.Text=p.ProductCode;txtBarcode.Text=p.Barcode??"";txtName.Text=p.ProductName;txtDesc.Text=p.Description??"";
            txtUnit.Text=p.Unit;txtMin.Text=p.MinStock.ToString();txtMax.Text=p.MaxStock.ToString();txtReorder.Text=p.ReorderPoint.ToString();
            txtCost.Text=p.CostPrice.ToString("F2");txtSale.Text=p.SalePrice.ToString("F2");chkActive.Checked=p.IsActive;
            if(p.CategoryId.HasValue) cmbCat.SelectedValue=p.CategoryId.Value;
            if(p.SupplierId.HasValue) cmbSup.SelectedValue=p.SupplierId.Value;
        }
        private void BtnSave_Click(object sender, EventArgs e)
        {
            if(string.IsNullOrWhiteSpace(txtCode.Text)||string.IsNullOrWhiteSpace(txtName.Text)){MessageBox.Show("Código y nombre son requeridos.");return;}
            var p=new Product{ProductId=_id,ProductCode=txtCode.Text.Trim(),Barcode=txtBarcode.Text.Trim(),ProductName=txtName.Text.Trim(),Description=txtDesc.Text,
                Unit=txtUnit.Text,MinStock=int.TryParse(txtMin.Text,out int mn)?mn:0,MaxStock=int.TryParse(txtMax.Text,out int mx)?mx:100,
                ReorderPoint=int.TryParse(txtReorder.Text,out int rp)?rp:10,CostPrice=decimal.TryParse(txtCost.Text,out decimal cp)?cp:0,
                SalePrice=decimal.TryParse(txtSale.Text,out decimal sp)?sp:0,IsActive=chkActive.Checked,
                CategoryId=cmbCat.SelectedValue is int cv?cv:(int?)null,SupplierId=cmbSup.SelectedValue is int sv?sv:(int?)null};
            try{InventoryService.SaveProduct(p,_id==0);MessageBox.Show("Producto guardado.","OK",MessageBoxButtons.OK,MessageBoxIcon.Information);this.DialogResult=DialogResult.OK;this.Close();}
            catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}
        }
    }

    // ── Stock ─────────────────────────────────────────────────────────
    public class StockForm : Form
    {
        private DataGridView dgv; private ComboBox cmbWh; private CheckBox chkLow;
        public StockForm(){Init();Load2();}
        private void Init()
        {
            this.Size=new Size(950,550);this.Text="Inventario por Almacén";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="📊  Inventario Actual",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            tb.Controls.Add(new Label{Text="Almacén:",Location=new Point(8,12),AutoSize=true,Font=new Font("Segoe UI",9)});
            using var db=new AppDbContext();
            var whs=db.Warehouses.Where(w=>w.IsActive).Select(w=>new{w.WarehouseId,w.WarehouseName}).ToList();
            whs.Insert(0,new{WarehouseId=0,WarehouseName="Todos"});
            cmbWh=new ComboBox{Location=new Point(70,8),Size=new Size(200,26),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)};
            cmbWh.DataSource=whs;cmbWh.DisplayMember="WarehouseName";cmbWh.ValueMember="WarehouseId";
            cmbWh.SelectedIndexChanged+=(s,e)=>Load2();
            chkLow=new CheckBox{Text="Solo stock bajo",Location=new Point(280,10),AutoSize=true,Font=new Font("Segoe UI",9)};chkLow.CheckedChanged+=(s,e)=>Load2();
            var btnR=new Button{Text="🔄",Location=new Point(420,8),Size=new Size(40,26),BackColor=Color.FromArgb(107,114,128),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnR.Click+=(s,e)=>Load2();
            tb.Controls.AddRange(new System.Windows.Forms.Control[]{cmbWh,chkLow,btnR});
            dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Load2()
        {
            int? whId=cmbWh.SelectedValue is int v&&v>0?v:(int?)null;
            dgv.DataSource=InventoryService.GetInventoryStock(whId,chkLow.Checked);
            foreach(DataGridViewRow r in dgv.Rows)
            {
                string st=r.Cells["StockStatus"].Value?.ToString();
                r.DefaultCellStyle.BackColor=st=="CRITICO"?Color.FromArgb(254,226,226):st=="BAJO"?Color.FromArgb(254,249,195):Color.White;
            }
        }
    }

    // ── Usuarios ──────────────────────────────────────────────────────
    public class UsersForm : Form
    {
        private DataGridView dgv; private Button btnNew,btnEdit;
        public UsersForm(){Init();Load2();}
        private void Init()
        {
            this.Size=new Size(780,480);this.Text="Usuarios del Sistema";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="👤  Usuarios",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            btnNew=new Button{Text="➕ Nuevo",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(16,185,129),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnNew.Click+=(s,e)=>{new UserEditForm(0).ShowDialog();Load2();};
            btnEdit=new Button{Text="✏ Editar",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(59,130,246),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Margin=new Padding(0,0,4,0)};btnEdit.Click+=(s,e)=>EditSelected();
            tb.Controls.AddRange(new System.Windows.Forms.Control[]{btnNew,btnEdit});
            dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            dgv.CellDoubleClick+=(s,e)=>EditSelected();
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Load2(){dgv.DataSource=InventoryService.GetUsers();}
        private void EditSelected(){if(dgv.CurrentRow==null)return;int id=Convert.ToInt32(dgv.CurrentRow.Cells["UserId"].Value);new UserEditForm(id).ShowDialog();Load2();}
    }

    public class UserEditForm : Form
    {
        private readonly int _id;
        private TextBox txtUser,txtName,txtEmail,txtPwd;
        private ComboBox cmbRole; private CheckBox chkActive; private Button btnSave;
        public UserEditForm(int id){_id=id;InitForm();if(id>0)Load2();}
        private void InitForm()
        {
            this.Size=new Size(380,340);this.Text=_id==0?"Nuevo Usuario":"Editar Usuario";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.White;this.FormBorderStyle=FormBorderStyle.FixedDialog;this.MaximizeBox=false;
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15),AutoSize=true};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            void F(string lbl,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=lbl,Font=new Font("Segoe UI",9),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            TextBox T(){return new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,3,0,3)};}
            F("Usuario:",txtUser=T()); F("Nombre:",txtName=T()); F("Email:",txtEmail=T());
            if(_id==0){txtPwd=T();txtPwd.UseSystemPasswordChar=true;F("Contraseña:",txtPwd);}
            using var db=new AppDbContext();
            cmbRole=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)};
            cmbRole.DataSource=db.Roles.ToList();cmbRole.DisplayMember="RoleName";cmbRole.ValueMember="RoleId";
            F("Rol:",cmbRole); F("Activo:",chkActive=new CheckBox{Checked=true,Font=new Font("Segoe UI",9)});
            btnSave=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=40,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold)};btnSave.Click+=Sv;
            this.Controls.AddRange(new System.Windows.Forms.Control[]{btnSave,tl});
        }
        private void Load2(){using var db=new AppDbContext();var u=db.Users.Find(_id);if(u==null)return;txtUser.Text=u.Username;txtName.Text=u.FullName;txtEmail.Text=u.Email??"";chkActive.Checked=u.IsActive;cmbRole.SelectedValue=u.RoleId;}
        private void Sv(object s,EventArgs e){if(string.IsNullOrWhiteSpace(txtUser.Text)||string.IsNullOrWhiteSpace(txtName.Text)){MessageBox.Show("Usuario y nombre requeridos.");return;}try{InventoryService.SaveUser(new User{UserId=_id,Username=txtUser.Text.Trim(),FullName=txtName.Text.Trim(),Email=txtEmail.Text.Trim(),RoleId=cmbRole.SelectedValue is int r?r:3,IsActive=chkActive.Checked,PasswordHash=_id==0&&txtPwd!=null?txtPwd.Text:""},_id==0);MessageBox.Show("Usuario guardado.");this.DialogResult=DialogResult.OK;this.Close();}catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}}
    }

    // ── Proveedores ───────────────────────────────────────────────────
    public class SuppliersForm : Form
    {
        private DataGridView dgv; private Button btnNew, btnEdit;
        public SuppliersForm(){Init2();Ld();}
        private void Init2()
        {
            this.Size=new Size(850,480);this.Text="Proveedores";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="🏭  Proveedores",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            btnNew=new Button{Text="➕ Nuevo",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(16,185,129),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnNew.Click+=(s,e)=>{EditSupplier(0);};
            btnEdit=new Button{Text="✏ Editar",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(59,130,246),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Margin=new Padding(0,0,4,0)};btnEdit.Click+=(s,e)=>EditSelected();
            tb.Controls.AddRange(new System.Windows.Forms.Control[]{btnNew,btnEdit});
            dgv=MkGrd();dgv.CellDoubleClick+=(s,e)=>EditSelected();
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld(){dgv.DataSource=InventoryService.GetSuppliers(false);}
        private void EditSelected(){if(dgv.CurrentRow==null)return;EditSupplier(Convert.ToInt32(dgv.CurrentRow.Cells["SupplierId"].Value));}
        private void EditSupplier(int id)
        {
            using var frm=new Form{Size=new Size(420,320),Text=id==0?"Nuevo Proveedor":"Editar Proveedor",StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15)};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            void F(string l,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=l,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            TextBox T(string v=""){var t=new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,3,0,3),Text=v};return t;}
            TextBox code=T(),name=T(),contact=T(),phone=T(),email=T(),rfc=T();
            var chk=new CheckBox{Checked=true,Font=new Font("Segoe UI",9)};
            F("Código:",code);F("Empresa:",name);F("Contacto:",contact);F("Teléfono:",phone);F("Email:",email);F("RFC:",rfc);F("Activo:",chk);
            if(id>0){using var db=new AppDbContext();var s=db.Suppliers.Find(id);if(s!=null){code.Text=s.SupplierCode??"";name.Text=s.CompanyName;contact.Text=s.ContactName??"";phone.Text=s.Phone??"";email.Text=s.Email??"";rfc.Text=s.RFC??"";chk.Checked=s.IsActive;}}
            var btn=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=38,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btn.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(name.Text)){MessageBox.Show("Nombre requerido.");return;}try{InventoryService.SaveSupplier(new Supplier{SupplierId=id,SupplierCode=code.Text,CompanyName=name.Text.Trim(),ContactName=contact.Text,Phone=phone.Text,Email=email.Text,RFC=rfc.Text,IsActive=chk.Checked},id==0);frm.DialogResult=DialogResult.OK;frm.Close();}catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}};
            frm.Controls.AddRange(new System.Windows.Forms.Control[]{btn,tl});
            if(frm.ShowDialog()==DialogResult.OK) Ld();
        }
        static DataGridView MkGrd(){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.EnableHeadersVisualStyles=false;return g;}
    }

    // ── Clientes ──────────────────────────────────────────────────────
    public class CustomersForm : Form
    {
        private DataGridView dgv; private Button btnNew;
        public CustomersForm(){Init2();Ld();}
        private void Init2()
        {
            this.Size=new Size(850,480);this.Text="Clientes";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="👥  Clientes",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            btnNew=new Button{Text="➕ Nuevo",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(16,185,129),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnNew.Click+=(s,e)=>Edit(0);
            tb.Controls.Add(btnNew);dgv=Grd();dgv.CellDoubleClick+=(s,e)=>{if(dgv.CurrentRow!=null)Edit(Convert.ToInt32(dgv.CurrentRow.Cells["CustomerId"].Value));};
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld(){dgv.DataSource=InventoryService.GetCustomers(false);}
        private void Edit(int id)
        {
            using var frm=new Form{Size=new Size(400,300),Text=id==0?"Nuevo Cliente":"Editar Cliente",StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15)};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            void F(string l,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=l,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            TextBox T(){return new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,3,0,3)};}
            TextBox code=T(),name=T(),contact=T(),phone=T(),email=T(),rfc=T();var chk=new CheckBox{Checked=true};
            F("Código:",code);F("Empresa:",name);F("Contacto:",contact);F("Teléfono:",phone);F("Email:",email);F("RFC:",rfc);F("Activo:",chk);
            if(id>0){using var db=new AppDbContext();var c=db.Customers.Find(id);if(c!=null){code.Text=c.CustomerCode??"";name.Text=c.CompanyName;contact.Text=c.ContactName??"";phone.Text=c.Phone??"";email.Text=c.Email??"";rfc.Text=c.RFC??"";chk.Checked=c.IsActive;}}
            var btn=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=38,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btn.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(name.Text)){MessageBox.Show("Nombre requerido.");return;}try{InventoryService.SaveCustomer(new Customer{CustomerId=id,CustomerCode=code.Text,CompanyName=name.Text.Trim(),ContactName=contact.Text,Phone=phone.Text,Email=email.Text,RFC=rfc.Text,IsActive=chk.Checked},id==0);frm.DialogResult=DialogResult.OK;frm.Close();}catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}};
            frm.Controls.AddRange(new System.Windows.Forms.Control[]{btn,tl});
            if(frm.ShowDialog()==DialogResult.OK) Ld();
        }
        static DataGridView Grd(){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.EnableHeadersVisualStyles=false;return g;}
    }

    // ── Almacenes ─────────────────────────────────────────────────────
    public class WarehousesForm : Form
    {
        private DataGridView dgv;
        public WarehousesForm(){Init2();Ld();}
        private void Init2()
        {
            this.Size=new Size(650,420);this.Text="Almacenes";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="🏪  Almacenes",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            var btnN=new Button{Text="➕ Nuevo",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(16,185,129),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnN.Click+=(s,e)=>Edit(0);
            tb.Controls.Add(btnN);dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            dgv.CellDoubleClick+=(s,e)=>{if(dgv.CurrentRow!=null)Edit(Convert.ToInt32(dgv.CurrentRow.Cells["WarehouseId"].Value));};
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld(){dgv.DataSource=InventoryService.GetWarehouses(false);}
        private void Edit(int id)
        {
            using var frm=new Form{Size=new Size(360,220),Text=id==0?"Nuevo Almacén":"Editar Almacén",StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15)};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            void F(string l,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=l,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            TextBox T(){return new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,3,0,3)};}
            TextBox code=T(),name=T(),loc=T();var chk=new CheckBox{Checked=true};
            F("Código:",code);F("Nombre:",name);F("Ubicación:",loc);F("Activo:",chk);
            if(id>0){using var db=new AppDbContext();var w=db.Warehouses.Find(id);if(w!=null){code.Text=w.WarehouseCode??"";name.Text=w.WarehouseName;loc.Text=w.Location??"";chk.Checked=w.IsActive;}}
            var btn=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=38,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btn.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(name.Text)){MessageBox.Show("Nombre requerido.");return;}try{InventoryService.SaveWarehouse(new Warehouse{WarehouseId=id,WarehouseCode=code.Text,WarehouseName=name.Text.Trim(),Location=loc.Text,IsActive=chk.Checked},id==0);frm.DialogResult=DialogResult.OK;frm.Close();}catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}};
            frm.Controls.AddRange(new System.Windows.Forms.Control[]{btn,tl});
            if(frm.ShowDialog()==DialogResult.OK) Ld();
        }
    }

    // ── Facturas ──────────────────────────────────────────────────────
    public class InvoicesForm : Form
    {
        private DataGridView dgv; private Button btnNew;
        public InvoicesForm(){Init2();Ld();}
        private void Init2()
        {
            this.Size=new Size(780,480);this.Text="Facturas";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="🧾  Facturas",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            btnNew=new Button{Text="➕ Nueva",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(16,185,129),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnNew.Click+=(s,e)=>Edit(0);
            tb.Controls.Add(btnNew);dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld(){dgv.DataSource=InventoryService.GetInvoices();}
        private void Edit(int id)
        {
            using var frm=new Form{Size=new Size(420,280),Text=id==0?"Nueva Factura":"Editar Factura",StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15)};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            void F(string l,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=l,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            TextBox T(){return new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,3,0,3)};}
            var txtNum=T();var cmbType=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};cmbType.Items.AddRange(new object[]{"COMPRA","VENTA"});cmbType.SelectedIndex=0;
            using var db=new AppDbContext();
            var cmbSup=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)};cmbSup.DataSource=db.Suppliers.Where(s=>s.IsActive).Select(s=>new{s.SupplierId,s.CompanyName}).ToList();cmbSup.DisplayMember="CompanyName";cmbSup.ValueMember="SupplierId";
            var dtp=new DateTimePicker{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),Value=DateTime.Now};
            var txtTotal=T();txtTotal.Text="0";
            F("No. Factura:",txtNum);F("Tipo:",cmbType);F("Proveedor:",cmbSup);F("Fecha:",dtp);F("Total:",txtTotal);
            var btn=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=38,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btn.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(txtNum.Text)){MessageBox.Show("Número requerido.");return;}try{InventoryService.SaveInvoice(new Invoice{InvoiceId=id,InvoiceNumber=txtNum.Text.Trim(),InvoiceType=cmbType.SelectedItem?.ToString(),SupplierId=cmbSup.SelectedValue is int sv?sv:(int?)null,InvoiceDate=dtp.Value,TotalAmount=decimal.TryParse(txtTotal.Text,out decimal t)?t:0},id==0);frm.DialogResult=DialogResult.OK;frm.Close();}catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}};
            frm.Controls.AddRange(new System.Windows.Forms.Control[]{btn,tl});
            if(frm.ShowDialog()==DialogResult.OK) Ld();
        }
    }

    // ── Historial Movimientos ─────────────────────────────────────────
    public class MovementsListForm : Form
    {
        private DataGridView dgv; private ComboBox cmbType,cmbStatus;
        public MovementsListForm(){Init2();Ld();}
        private void Init2()
        {
            this.Size=new Size(1000,520);this.Text="Historial de Movimientos";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="📋  Historial de Movimientos",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            tb.Controls.Add(new Label{Text="Tipo:",Location=new Point(8,12),AutoSize=true,Font=new Font("Segoe UI",9)});
            cmbType=new ComboBox{Location=new Point(48,8),Size=new Size(100,26),DropDownStyle=ComboBoxStyle.DropDownList};cmbType.Items.AddRange(new object[]{"Todos","ENTRADA","SALIDA","TRASPASO"});cmbType.SelectedIndex=0;cmbType.SelectedIndexChanged+=(s,e)=>Ld();
            tb.Controls.Add(cmbType);
            tb.Controls.Add(new Label{Text="Estado:",Location=new Point(160,12),AutoSize=true,Font=new Font("Segoe UI",9)});
            cmbStatus=new ComboBox{Location=new Point(205,8),Size=new Size(110,26),DropDownStyle=ComboBoxStyle.DropDownList};cmbStatus.Items.AddRange(new object[]{"Todos","PENDIENTE","COMPLETADO","RECHAZADO"});cmbStatus.SelectedIndex=0;cmbStatus.SelectedIndexChanged+=(s,e)=>Ld();
            tb.Controls.Add(cmbStatus);
            dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld(){
            string t=cmbType.SelectedIndex>0?cmbType.SelectedItem.ToString():"";
            string s=cmbStatus.SelectedIndex>0?cmbStatus.SelectedItem.ToString():"";
            dgv.DataSource=InventoryService.GetMovements(t,s);
        }
    }

    // ── Bitácora ──────────────────────────────────────────────────────
    public class AuditLogForm : Form
    {
        private DataGridView dgv;
        public AuditLogForm(){Init2();Ld();}
        private void Init2()
        {
            this.Size=new Size(900,520);this.Text="Bitácora de Auditoría";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="🔍  Bitácora del Sistema",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,h});
        }
        private void Ld(){dgv.DataSource=InventoryService.GetAuditLog();}
    }

    // ── Crear Orden de Trabajo ────────────────────────────────────────
    public class CreateWorkOrderForm : Form
    {
        private ComboBox cmbUser,cmbWh,cmbPriority; private DataGridView dgv; private Button btnAddProd,btnSave;
        private List<WorkOrderDetail> _items=new();
        public CreateWorkOrderForm(){Init2();}
        private void Init2()
        {
            this.Size=new Size(700,520);this.Text="Nueva Orden de Trabajo";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};h.Controls.Add(new Label{Text="📋  Nueva Orden de Trabajo",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var pnl=new Panel{Dock=DockStyle.Top,Height=80,BackColor=Color.White,Padding=new Padding(12,8,12,8)};
            pnl.Controls.Add(new Label{Text="Asignar a:",Location=new Point(8,14),AutoSize=true,Font=new Font("Segoe UI",9)});
            using var db=new AppDbContext();
            cmbUser=new ComboBox{Location=new Point(90,10),Size=new Size(200,26),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)};
            cmbUser.DataSource=db.Users.Where(u=>u.IsActive).Select(u=>new{u.UserId,u.FullName}).ToList();cmbUser.DisplayMember="FullName";cmbUser.ValueMember="UserId";
            pnl.Controls.Add(cmbUser);
            pnl.Controls.Add(new Label{Text="Almacén:",Location=new Point(300,14),AutoSize=true,Font=new Font("Segoe UI",9)});
            cmbWh=new ComboBox{Location=new Point(365,10),Size=new Size(180,26),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",9)};
            cmbWh.DataSource=db.Warehouses.Where(w=>w.IsActive).Select(w=>new{w.WarehouseId,w.WarehouseName}).ToList();cmbWh.DisplayMember="WarehouseName";cmbWh.ValueMember="WarehouseId";
            pnl.Controls.Add(cmbWh);
            pnl.Controls.Add(new Label{Text="Prioridad:",Location=new Point(8,46),AutoSize=true,Font=new Font("Segoe UI",9)});
            cmbPriority=new ComboBox{Location=new Point(80,42),Size=new Size(100,26),DropDownStyle=ComboBoxStyle.DropDownList};cmbPriority.Items.AddRange(new object[]{"BAJA","MEDIA","ALTA","URGENTE"});cmbPriority.SelectedIndex=1;
            pnl.Controls.Add(cmbPriority);
            var tb=new Panel{Dock=DockStyle.Top,Height=40,BackColor=Color.FromArgb(239,246,255),Padding=new Padding(8,6,8,6)};
            btnAddProd=new Button{Text="➕ Agregar Producto",Dock=DockStyle.Left,Width=150,BackColor=Color.FromArgb(59,130,246),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btnAddProd.Click+=AddProduct;
            tb.Controls.Add(btnAddProd);
            dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            dgv.Columns.AddRange(new DataGridViewColumn[]{
                new DataGridViewTextBoxColumn{HeaderText="ProductId",Name="PID",Visible=false},
                new DataGridViewTextBoxColumn{HeaderText="Producto",Name="PName"},
                new DataGridViewTextBoxColumn{HeaderText="Cantidad",Name="Qty",Width=80},
                new DataGridViewButtonColumn{HeaderText="",Name="Del",Text="✕",UseColumnTextForButtonValue=true,Width=40}});
            dgv.CellClick+=(s,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==dgv.Columns["Del"].Index){_items.RemoveAt(e.RowIndex);RefreshGrid();}};
            var bot=new Panel{Dock=DockStyle.Bottom,Height=42,BackColor=Color.White,Padding=new Padding(8,6,8,6)};
            btnSave=new Button{Text="💾 Crear Orden",Dock=DockStyle.Right,Width=150,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold)};btnSave.Click+=Save;
            bot.Controls.Add(btnSave);
            this.Controls.AddRange(new System.Windows.Forms.Control[]{bot,dgv,tb,pnl,h});
        }
        private void AddProduct(object s,EventArgs e)
        {
            string barcode=Microsoft.VisualBasic.Interaction.InputBox("Código o barras del producto:","Agregar Producto");
            if(string.IsNullOrWhiteSpace(barcode)) return;
            var p=InventoryService.GetProductByBarcode(barcode);
            if(p==null){MessageBox.Show("Producto no encontrado.");return;}
            if(_items.Any(i=>i.ProductId==p.ProductId)){MessageBox.Show("Ya agregado.");return;}
            _items.Add(new WorkOrderDetail{ProductId=p.ProductId,QuantityRequired=1,Product=p});
            RefreshGrid();
        }
        private void RefreshGrid(){dgv.Rows.Clear();foreach(var d in _items)dgv.Rows.Add(d.ProductId,d.ProductName,d.QuantityRequired,"✕");}
        private void Save(object s,EventArgs e)
        {
            if(!_items.Any()){MessageBox.Show("Agregue productos.");return;}
            for(int i=0;i<_items.Count;i++){if(decimal.TryParse(dgv.Rows[i].Cells["Qty"].Value?.ToString(),out decimal q))_items[i].QuantityRequired=q;_items[i].Product=null;}
            try{
                var order=new WorkOrder{AssignedTo=cmbUser.SelectedValue is int uid?uid:0,WarehouseId=cmbWh.SelectedValue is int wid?wid:(int?)null,Priority=cmbPriority.SelectedItem?.ToString()??"MEDIA",Status="PENDIENTE"};
                InventoryService.CreateWorkOrder(order,_items);
                MessageBox.Show("Orden creada correctamente.","OK",MessageBoxButtons.OK,MessageBoxIcon.Information);this.DialogResult=DialogResult.OK;this.Close();
            }catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}
        }
    }

    // ── Cambiar Contraseña ────────────────────────────────────────────
    public class ChangePasswordForm : Form
    {
        public ChangePasswordForm()
        {
            this.Size=new Size(360,240);this.Text="Cambiar Contraseña";this.StartPosition=FormStartPosition.CenterParent;this.BackColor=Color.White;this.FormBorderStyle=FormBorderStyle.FixedDialog;this.MaximizeBox=false;
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(20)};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            TextBox T(bool pwd=false){var t=new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,4,0,4),UseSystemPasswordChar=pwd};return t;}
            void F(string l,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=l,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            var cur=T(true);var nw=T(true);var conf=T(true);
            F("Contraseña actual:",cur);F("Nueva contraseña:",nw);F("Confirmar:",conf);
            var btn=new Button{Text="Cambiar",Dock=DockStyle.Bottom,Height=40,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold)};
            btn.Click+=(s,e)=>{
                if(nw.Text!=conf.Text){MessageBox.Show("Las contraseñas no coinciden.");return;}
                if(nw.Text.Length<6){MessageBox.Show("Mínimo 6 caracteres.");return;}
                if(AuthService.ChangePassword(AuthService.CurrentUser.UserId,cur.Text,nw.Text)){MessageBox.Show("Contraseña actualizada.");this.DialogResult=DialogResult.OK;this.Close();}
                else MessageBox.Show("Contraseña actual incorrecta.");
            };
            this.Controls.AddRange(new System.Windows.Forms.Control[]{btn,tl});
        }
    }

    // ── Categorías ────────────────────────────────────────────────────
    public class CategoriesForm : Form
    {
        private DataGridView dgv;
        public CategoriesForm() { Init2(); Ld(); }
        private void Init2()
        {
            this.Size=new Size(620,420); this.Text="Categorías"; this.StartPosition=FormStartPosition.CenterParent; this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};
            h.Controls.Add(new Label{Text="🏷  Categorías",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            var btnN=new Button{Text="➕ Nueva",Dock=DockStyle.Right,Width=100,BackColor=Color.FromArgb(16,185,129),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btnN.Click+=(s,e)=>Edit(0); tb.Controls.Add(btnN);
            dgv=Grd(); dgv.CellDoubleClick+=(s,e)=>{if(dgv.CurrentRow!=null)Edit(Convert.ToInt32(dgv.CurrentRow.Cells["CategoryId"].Value));};
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld() { dgv.DataSource=InventoryService.GetCategories(); }
        private void Edit(int id)
        {
            using var frm=new Form{Size=new Size(360,180),Text=id==0?"Nueva Categoría":"Editar Categoría",StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
            var tl=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(15)};
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90)); tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            void F(string l,System.Windows.Forms.Control c){tl.Controls.Add(new Label{Text=l,Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),TextAlign=ContentAlignment.MiddleRight});tl.Controls.Add(c);}
            TextBox T(){return new TextBox{Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(0,4,0,4)};}
            var name=T(); var desc=T(); var chk=new CheckBox{Checked=true,Font=new Font("Segoe UI",9)};
            F("Nombre:",name); F("Descripción:",desc); F("Activa:",chk);
            if(id>0){using var db=new AppDbContext();var c=db.Categories.Find(id);if(c!=null){name.Text=c.CategoryName;desc.Text=c.Description??"";chk.Checked=c.IsActive;}}
            var btn=new Button{Text="💾 Guardar",Dock=DockStyle.Bottom,Height=38,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btn.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(name.Text)){MessageBox.Show("Nombre requerido.");return;}try{InventoryService.SaveCategory(new Category{CategoryId=id,CategoryName=name.Text.Trim(),Description=desc.Text,IsActive=chk.Checked},id==0);frm.DialogResult=DialogResult.OK;frm.Close();}catch(Exception ex){MessageBox.Show("Error: "+ex.Message);}};
            frm.Controls.AddRange(new System.Windows.Forms.Control[]{btn,tl});
            if(frm.ShowDialog()==DialogResult.OK) Ld();
        }
        static DataGridView Grd(){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.EnableHeadersVisualStyles=false;return g;}
    }

    // ── Reporte Existencias ───────────────────────────────────────────
    public class StockReportForm : Form
    {
        public StockReportForm()
        {
            this.Size=new Size(950,540); this.Text="Reporte de Existencias"; this.StartPosition=FormStartPosition.CenterParent; this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};
            h.Controls.Add(new Label{Text="📊  Reporte de Existencias por Almacén",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            dgv.DataSource=InventoryService.GetInventoryStock();
            foreach(DataGridViewRow r in dgv.Rows){string st=r.Cells["StockStatus"].Value?.ToString();r.DefaultCellStyle.BackColor=st=="CRITICO"?Color.FromArgb(254,226,226):st=="BAJO"?Color.FromArgb(254,249,195):Color.White;}
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,h});
        }
    }

    // ── Reporte Movimientos ───────────────────────────────────────────
    public class MovementsReportForm : Form
    {
        public MovementsReportForm()
        {
            this.Size=new Size(1000,540); this.Text="Reporte de Movimientos"; this.StartPosition=FormStartPosition.CenterParent; this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};
            h.Controls.Add(new Label{Text="📋  Reporte de Movimientos",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            var dtpFrom=new DateTimePicker{Location=new Point(8,10),Size=new Size(140,26),Font=new Font("Segoe UI",9),Value=DateTime.Today.AddMonths(-1)};
            var dtpTo=new DateTimePicker{Location=new Point(160,10),Size=new Size(140,26),Font=new Font("Segoe UI",9),Value=DateTime.Today};
            tb.Controls.Add(new Label{Text="Del:",Location=new Point(8,13),AutoSize=true,Font=new Font("Segoe UI",9)});
            tb.Controls.Add(dtpFrom); tb.Controls.Add(new Label{Text="Al:",Location=new Point(158,13),AutoSize=true,Font=new Font("Segoe UI",9)});
            tb.Controls.Add(dtpTo);
            var dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            var btnFilter=new Button{Text="🔍 Filtrar",Location=new Point(310,8),Size=new Size(90,28),BackColor=Color.FromArgb(59,130,246),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btnFilter.Click+=(s,e)=>dgv.DataSource=InventoryService.GetMovements("","",dtpFrom.Value,dtpTo.Value);
            tb.Controls.Add(btnFilter);
            dgv.DataSource=InventoryService.GetMovements("","",DateTime.Today.AddMonths(-1),DateTime.Today);
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
    }

    // ── Reporte Stock Bajo ────────────────────────────────────────────
    public class LowStockForm : Form
    {
        public LowStockForm()
        {
            this.Size=new Size(900,500); this.Text="Productos Bajo Mínimo"; this.StartPosition=FormStartPosition.CenterParent; this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(220,38,38)};
            h.Controls.Add(new Label{Text="⚠  Productos con Stock Bajo Mínimo",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(220,38,38);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            dgv.DataSource=InventoryService.GetInventoryStock(null,true);
            foreach(DataGridViewRow r in dgv.Rows) r.DefaultCellStyle.BackColor=Color.FromArgb(254,226,226);
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,h});
        }
    }

    // ── Impresión masiva de códigos de barras ─────────────────────────
    public class BarcodesForm : Form
    {
        private DataGridView dgv; private TextBox txtSearch; private Button btnPrint;
        public BarcodesForm() { Init2(); Ld(); }
        private void Init2()
        {
            this.Size=new Size(720,480); this.Text="Imprimir Códigos de Barras"; this.StartPosition=FormStartPosition.CenterParent; this.BackColor=Color.FromArgb(245,247,250);
            var h=new Panel{Dock=DockStyle.Top,Height=50,BackColor=Color.FromArgb(30,58,138)};
            h.Controls.Add(new Label{Text="🖨  Impresión de Códigos de Barras",Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=Color.White,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(15,0,0,0)});
            var tb=new Panel{Dock=DockStyle.Top,Height=46,BackColor=Color.White,Padding=new Padding(8,8,8,8)};
            txtSearch=new TextBox{Location=new Point(8,9),Size=new Size(220,26),Font=new Font("Segoe UI",9),PlaceholderText="Buscar producto..."};
            txtSearch.TextChanged+=(s,e)=>Ld();
            btnPrint=new Button{Text="🖨 Imprimir Seleccionados",Dock=DockStyle.Right,Width=180,BackColor=Color.FromArgb(30,58,138),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold)};
            btnPrint.Click+=DoPrint; tb.Controls.AddRange(new System.Windows.Forms.Control[]{txtSearch,btnPrint});
            dgv=new DataGridView{Dock=DockStyle.Fill,ReadOnly=false,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false};
            dgv.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(30,58,138);dgv.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;dgv.EnableHeadersVisualStyles=false;
            dgv.Columns.AddRange(new DataGridViewColumn[]{
                new DataGridViewCheckBoxColumn{HeaderText="",Name="Sel",Width=40},
                new DataGridViewTextBoxColumn{HeaderText="Código",Name="Code",ReadOnly=true,Width=100},
                new DataGridViewTextBoxColumn{HeaderText="Producto",Name="Name",ReadOnly=true},
                new DataGridViewTextBoxColumn{HeaderText="Cód.Barras",Name="Bar",ReadOnly=true,Width=130},
                new DataGridViewTextBoxColumn{HeaderText="Copias",Name="Copies",Width=60}});
            this.Controls.AddRange(new System.Windows.Forms.Control[]{dgv,tb,h});
        }
        private void Ld()
        {
            dgv.Rows.Clear();
            using var db=new AppDbContext();
            var prods=db.Products.Where(p=>p.IsActive&&(txtSearch.Text==""||p.ProductName.Contains(txtSearch.Text)||p.ProductCode.Contains(txtSearch.Text))).OrderBy(p=>p.ProductName).ToList();
            foreach(var p in prods) dgv.Rows.Add(false,p.ProductCode,p.ProductName,p.Barcode??"",1);
        }
        private void DoPrint(object s,EventArgs e)
        {
            var labels=new List<BarcodeLabel>();
            foreach(DataGridViewRow r in dgv.Rows)
            {
                if(Convert.ToBoolean(r.Cells["Sel"].Value))
                {
                    int copies=int.TryParse(r.Cells["Copies"].Value?.ToString(),out int c)?c:1;
                    labels.Add(new BarcodeLabel{Barcode=r.Cells["Bar"].Value?.ToString()??"",ProductCode=r.Cells["Code"].Value?.ToString()??"",ProductName=r.Cells["Name"].Value?.ToString()??"",Copies=copies});
                }
            }
            if(!labels.Any()){MessageBox.Show("Seleccione al menos un producto.","Aviso");return;}
            BarcodeService.PrintBarcodes(labels);
        }
    }
}
