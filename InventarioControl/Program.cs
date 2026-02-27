using System;
using System.Windows.Forms;
using InventorySystem.Data;
using InventorySystem.Forms;
using InventorySystem.Services;

namespace InventorySystem
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Inicializar BD SQLite (crea archivo y tablas si no existen)
            try
            {
                using var db = new AppDbContext();
                db.Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al inicializar la base de datos:\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK && AuthService.IsLoggedIn)
                Application.Run(new MainForm());
        }
    }
}
