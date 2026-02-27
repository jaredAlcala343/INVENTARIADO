using System;
using System.Drawing;
using System.Windows.Forms;
using InventorySystem.Services;

namespace InventorySystem.Forms
{
    public class MainForm : Form
    {
        private MenuStrip menuStrip;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblUser, lblRole, lblTime;
        private System.Windows.Forms.Timer clockTimer;
        private Panel pnlDashboard;

        public MainForm()
        {
            InitializeComponent();
            BuildMenu();
            BuildDashboard();
            UpdateStatus();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(1200, 750);
            this.Text = $"Control de Inventarios - {AuthService.CurrentUser.FullName}";
            this.IsMdiContainer = true;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.FromArgb(240, 244, 248);

            // Menu
            menuStrip = new MenuStrip { BackColor = Color.FromArgb(30, 58, 138), ForeColor = Color.White };
            menuStrip.Renderer = new DarkMenuRenderer();

            // Status bar
            statusStrip = new StatusStrip { BackColor = Color.FromArgb(30, 58, 138) };
            lblUser = new ToolStripStatusLabel { ForeColor = Color.White };
            lblRole = new ToolStripStatusLabel { ForeColor = Color.LightYellow };
            lblTime = new ToolStripStatusLabel { ForeColor = Color.White, Spring = true, TextAlign = ContentAlignment.MiddleRight };
            statusStrip.Items.AddRange(new ToolStripItem[] { lblUser, new ToolStripSeparator(), lblRole, lblTime });

            // Clock timer
            clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            clockTimer.Tick += (s, e) => lblTime.Text = DateTime.Now.ToString("dd/MM/yyyy  HH:mm:ss");
            clockTimer.Start();

            this.Controls.Add(menuStrip);
            this.Controls.Add(statusStrip);
            this.MainMenuStrip = menuStrip;
            this.FormClosed += (s, e) => { AuthService.Logout(); Application.Exit(); };
        }

        private void BuildMenu()
        {
            var user = AuthService.CurrentUser;

            // INICIO
            var mnuInicio = CreateMenu("🏠 Inicio");
            mnuInicio.DropDownItems.Add("Dashboard", null, (s, e) => BuildDashboard());
            mnuInicio.DropDownItems.Add(new ToolStripSeparator());
            mnuInicio.DropDownItems.Add("Cambiar Contrasena", null, (s, e) => ShowChangePassword());
            mnuInicio.DropDownItems.Add("Cerrar Sesion", null, (s, e) => {
                AuthService.Logout();
                this.Close();
                Application.Restart();
            });

            menuStrip.Items.Add(mnuInicio);

            // Solo usuarios no-normales ven inventario y movimientos completos
            if (!user.IsNormalUser)
            {
                // INVENTARIO
                var mnuInv = CreateMenu("📦 Inventario");
                mnuInv.DropDownItems.Add("Ver Existencias", null, (s, e) => OpenForm(new StockForm()));
                mnuInv.DropDownItems.Add("Productos", null, (s, e) => OpenForm(new ProductsForm()));
                mnuInv.DropDownItems.Add("Ajuste de Inventario", null, (s, e) => MessageBox.Show("Modulo en desarrollo"));
                menuStrip.Items.Add(mnuInv);

                // MOVIMIENTOS
                var mnuMov = CreateMenu("🔄 Movimientos");
                mnuMov.DropDownItems.Add("Nueva Entrada", null, (s, e) => OpenForm(new MovementForm("ENTRADA")));
                mnuMov.DropDownItems.Add("Nueva Salida", null, (s, e) => OpenForm(new MovementForm("SALIDA")));
                mnuMov.DropDownItems.Add("Nuevo Traspaso", null, (s, e) => OpenForm(new MovementForm("TRASPASO")));
                mnuMov.DropDownItems.Add(new ToolStripSeparator());
                mnuMov.DropDownItems.Add("Historial de Movimientos", null, (s, e) => OpenForm(new MovementsListForm()));
                if (user.IsSupervisor || user.IsAdmin)
                    mnuMov.DropDownItems.Add("🔔 Pendientes de Aprobacion", null, (s, e) => OpenForm(new ApprovalForm()));
                menuStrip.Items.Add(mnuMov);

                // CATALOGOS
                var mnuCat = CreateMenu("📋 Catalogos");
                mnuCat.DropDownItems.Add("Proveedores", null, (s, e) => OpenForm(new SuppliersForm()));
                mnuCat.DropDownItems.Add("Clientes", null, (s, e) => OpenForm(new CustomersForm()));
                mnuCat.DropDownItems.Add("Almacenes", null, (s, e) => OpenForm(new WarehousesForm()));
                mnuCat.DropDownItems.Add("Categorias", null, (s, e) => OpenForm(new CategoriesForm()));
                mnuCat.DropDownItems.Add("Facturas", null, (s, e) => OpenForm(new InvoicesForm()));
                menuStrip.Items.Add(mnuCat);

                // REPORTES
                var mnuRpt = CreateMenu("📊 Reportes");
                mnuRpt.DropDownItems.Add("Existencias por Almacen", null, (s, e) => OpenForm(new StockReportForm()));
                mnuRpt.DropDownItems.Add("Movimientos por Periodo", null, (s, e) => OpenForm(new MovementsReportForm()));
                mnuRpt.DropDownItems.Add("Productos bajo minimo", null, (s, e) => OpenForm(new LowStockForm()));
                menuStrip.Items.Add(mnuRpt);
            }

            // ORDENES - todos los roles
            var mnuOrdenes = CreateMenu("📝 Mis Ordenes");
            mnuOrdenes.DropDownItems.Add("Ordenes Asignadas", null, (s, e) => OpenForm(new WorkOrdersForm()));
            if (!user.IsNormalUser)
                mnuOrdenes.DropDownItems.Add("Crear Orden de Trabajo", null, (s, e) => OpenForm(new CreateWorkOrderForm()));
            menuStrip.Items.Add(mnuOrdenes);

            // ADMINISTRACION - solo admin
            if (user.IsAdmin)
            {
                var mnuAdmin = CreateMenu("⚙️ Administracion");
                mnuAdmin.DropDownItems.Add("Usuarios y Permisos", null, (s, e) => OpenForm(new UsersForm()));
                mnuAdmin.DropDownItems.Add("Log de Auditoria", null, (s, e) => OpenForm(new AuditLogForm()));
                mnuAdmin.DropDownItems.Add("Codigos de Barras", null, (s, e) => OpenForm(new BarcodesForm()));
                menuStrip.Items.Add(mnuAdmin);
            }

            // CODIGOS DE BARRAS disponible para todos (para imprimir)
            if (!user.IsAdmin)
            {
                var mnuBarcode = CreateMenu("🏷️ Etiquetas");
                mnuBarcode.DropDownItems.Add("Imprimir Codigos de Barras", null, (s, e) => OpenForm(new BarcodesForm()));
                menuStrip.Items.Add(mnuBarcode);
            }
        }

        private ToolStripMenuItem CreateMenu(string text)
        {
            return new ToolStripMenuItem(text)
            {
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9),
                BackColor = Color.FromArgb(30, 58, 138)
            };
        }

        private void BuildDashboard()
        {
            foreach (Form f in this.MdiChildren) f.Close();

            if (pnlDashboard != null) { pnlDashboard.Dispose(); pnlDashboard = null; }

            pnlDashboard = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 244, 248) };

            // Bienvenida
            var lblWelcome = new Label
            {
                Text = $"Bienvenido, {AuthService.CurrentUser.FullName}",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 58, 138),
                Location = new Point(30, 30), AutoSize = true
            };
            var lblRole = new Label
            {
                Text = $"Rol: {AuthService.CurrentUser.RoleName}  |  {DateTime.Now:dddd, dd MMMM yyyy}",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.Gray, Location = new Point(30, 65), AutoSize = true
            };

            pnlDashboard.Controls.AddRange(new Control[] { lblWelcome, lblRole });

            // Tarjetas de acceso rapido
            AddDashboardCard(pnlDashboard, "📦\nExistencias", Color.FromArgb(59, 130, 246), 30, 110,
                !AuthService.CurrentUser.IsNormalUser
                    ? (Action)(() => OpenForm(new StockForm()))
                    : () => MessageBox.Show("Sin permisos"));

            AddDashboardCard(pnlDashboard, "🔄\nNueva Entrada", Color.FromArgb(16, 185, 129), 210, 110,
                !AuthService.CurrentUser.IsNormalUser
                    ? () => OpenForm(new MovementForm("ENTRADA"))
                    : () => MessageBox.Show("Sin permisos"));

            AddDashboardCard(pnlDashboard, "📤\nNueva Salida", Color.FromArgb(239, 68, 68), 390, 110,
                !AuthService.CurrentUser.IsNormalUser
                    ? () => OpenForm(new MovementForm("SALIDA"))
                    : () => MessageBox.Show("Sin permisos"));

            AddDashboardCard(pnlDashboard, "📝\nMis Ordenes", Color.FromArgb(245, 158, 11), 570, 110,
                () => OpenForm(new WorkOrdersForm()));

            if (!AuthService.CurrentUser.IsNormalUser)
            {
                AddDashboardCard(pnlDashboard, "🔔\nPendientes", Color.FromArgb(139, 92, 246), 750, 110,
                    () => OpenForm(new ApprovalForm()));
                AddDashboardCard(pnlDashboard, "🏷️\nEtiquetas", Color.FromArgb(20, 184, 166), 30, 290,
                    () => OpenForm(new BarcodesForm()));
            }

            this.Controls.Add(pnlDashboard);
            pnlDashboard.BringToFront();
        }

        private void AddDashboardCard(Panel parent, string text, Color color, int x, int y, Action onClick)
        {
            var card = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(160, 120),
                BackColor = color, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand
            };
            card.FlatAppearance.BorderSize = 0;
            card.Click += (s, e) => onClick?.Invoke();
            card.MouseEnter += (s, e) => card.BackColor = ControlPaint.Dark(color, 0.1f);
            card.MouseLeave += (s, e) => card.BackColor = color;
            parent.Controls.Add(card);
        }

        private void OpenForm(Form form)
        {
            if (pnlDashboard != null) { pnlDashboard.Hide(); }
            form.MdiParent = this;
            form.Show();
        }

        private void UpdateStatus()
        {
            lblUser.Text = $" 👤 {AuthService.CurrentUser.FullName}";
            lblRole.Text = $"| {AuthService.CurrentUser.RoleName} |";
        }

        private void ShowChangePassword()
        {
            var form = new ChangePasswordForm();
            form.ShowDialog(this);
        }
    }

    // Renderer oscuro para menus
    public class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected)
                e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb(59, 130, 246)), e.Item.Bounds);
            else
                e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb(30, 58, 138)), e.Item.Bounds);
        }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb(30, 58, 138)), e.AffectedBounds);
        }
    }
}
