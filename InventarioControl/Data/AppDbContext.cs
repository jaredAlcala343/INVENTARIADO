using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventorySystem.Models;

namespace InventorySystem.Data
{
    public class AppDbContext : DbContext
    {
        public static string DbPath { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "InventarioControl", "inventario.db");

        public AppDbContext() { }
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
                optionsBuilder.UseSqlite($"Data Source={DbPath}");
            }
        }

        public DbSet<Role>              Roles              { get; set; }
        public DbSet<User>              Users              { get; set; }
        public DbSet<Category>          Categories         { get; set; }
        public DbSet<Supplier>          Suppliers          { get; set; }
        public DbSet<Customer>          Customers          { get; set; }
        public DbSet<Warehouse>         Warehouses         { get; set; }
        public DbSet<Product>           Products           { get; set; }
        public DbSet<InventoryStock>    InventoryStocks    { get; set; }
        public DbSet<Invoice>           Invoices           { get; set; }
        public DbSet<InventoryMovement> InventoryMovements { get; set; }
        public DbSet<MovementDetail>    MovementDetails    { get; set; }
        public DbSet<WorkOrder>         WorkOrders         { get; set; }
        public DbSet<WorkOrderDetail>   WorkOrderDetails   { get; set; }
        public DbSet<AuditLog>          AuditLogs          { get; set; }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            // Decimales
            mb.Entity<Product>(e => {
                e.Property(p => p.CostPrice).HasColumnType("decimal(18,2)");
                e.Property(p => p.SalePrice).HasColumnType("decimal(18,2)");
                e.HasIndex(p => p.ProductCode).IsUnique();
                e.HasIndex(p => p.Barcode).IsUnique();
            });
            mb.Entity<InventoryStock>(e =>
                e.HasIndex(s => new { s.ProductId, s.WarehouseId }).IsUnique());

            // Relaciones InventoryMovement — evitar ciclos
            mb.Entity<InventoryMovement>(e => {
                e.HasOne(m => m.CreatedByUser).WithMany().HasForeignKey(m => m.CreatedBy).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(m => m.ApprovedByUser).WithMany().HasForeignKey(m => m.ApprovedBy).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(m => m.SourceWarehouse).WithMany().HasForeignKey(m => m.SourceWarehouseId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(m => m.DestWarehouse).WithMany().HasForeignKey(m => m.DestWarehouseId).OnDelete(DeleteBehavior.Restrict);
            });

            // Relaciones WorkOrder
            mb.Entity<WorkOrder>(e => {
                e.HasOne(w => w.AssignedToUser).WithMany().HasForeignKey(w => w.AssignedTo).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(w => w.CreatedByUser).WithMany().HasForeignKey(w => w.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            });
        }

        // Crear BD y sembrar datos iniciales
        public void Initialize()
        {
            Database.EnsureCreated();
            SeedData();
        }

        private void SeedData()
        {
            // Roles
            if (!Roles.Any())
            {
                Roles.AddRange(
                    new Role { RoleId = 1, RoleName = "Administrador" },
                    new Role { RoleId = 2, RoleName = "Supervisor" },
                    new Role { RoleId = 3, RoleName = "Usuario" });
            }

            // Admin por defecto
            if (!Users.Any())
            {
                string hash = Services.AuthService.HashPassword("Admin123!");
                Users.Add(new User {
                    Username = "admin", PasswordHash = hash,
                    FullName = "Administrador", Email = "admin@empresa.com",
                    RoleId = 1, IsActive = true });
            }

            // Categorías
            if (!Categories.Any())
            {
                Categories.AddRange(
                    new Category { CategoryName = "General",    Description = "Categoría general" },
                    new Category { CategoryName = "Materiales", Description = "Materias primas y materiales" },
                    new Category { CategoryName = "Herramientas", Description = "Herramientas y equipos" },
                    new Category { CategoryName = "Consumibles", Description = "Consumibles y suministros" });
            }

            // Almacén por defecto
            if (!Warehouses.Any())
            {
                Warehouses.Add(new Warehouse {
                    WarehouseCode = "ALM-01",
                    WarehouseName = "Almacén Principal",
                    Location = "Planta Baja", IsActive = true });
            }

            SaveChanges();
        }
    }
}
