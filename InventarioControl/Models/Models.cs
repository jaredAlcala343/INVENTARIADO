using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystem.Models
{
    // ── Entidades EF Core ─────────────────────────────────────────

    public class Role
    {
        [Key] public int RoleId { get; set; }
        [Required] public string RoleName { get; set; }
        public ICollection<User> Users { get; set; }
    }

    public class User
    {
        [Key] public int UserId { get; set; }
        [Required] public string Username { get; set; }
        [Required] public string PasswordHash { get; set; }
        [Required] public string FullName { get; set; }
        public string Email { get; set; }
        public int RoleId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastLogin { get; set; }

        public Role Role { get; set; }

        [NotMapped] public string RoleName => Role?.RoleName ?? "";
        [NotMapped] public bool IsAdmin => RoleId == 1;
        [NotMapped] public bool IsSupervisor => RoleId == 2;
        [NotMapped] public bool IsNormalUser => RoleId == 3;
    }

    public class Category
    {
        [Key] public int CategoryId { get; set; }
        [Required] public string CategoryName { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<Product> Products { get; set; }
    }

    public class Supplier
    {
        [Key] public int SupplierId { get; set; }
        public string SupplierCode { get; set; }
        [Required] public string CompanyName { get; set; }
        public string ContactName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string RFC { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Customer
    {
        [Key] public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        [Required] public string CompanyName { get; set; }
        public string ContactName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string RFC { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Warehouse
    {
        [Key] public int WarehouseId { get; set; }
        public string WarehouseCode { get; set; }
        [Required] public string WarehouseName { get; set; }
        public string Location { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Product
    {
        [Key] public int ProductId { get; set; }
        [Required] public string ProductCode { get; set; }
        public string Barcode { get; set; }
        [Required] public string ProductName { get; set; }
        public string Description { get; set; }
        public int? CategoryId { get; set; }
        public int? SupplierId { get; set; }
        public string Unit { get; set; } = "PZA";
        public int MinStock { get; set; }
        public int MaxStock { get; set; }
        public int ReorderPoint { get; set; }
        public decimal CostPrice { get; set; }
        public decimal SalePrice { get; set; }
        public bool IsActive { get; set; } = true;

        public Category Category { get; set; }
        public Supplier Supplier { get; set; }
        public ICollection<InventoryStock> StockEntries { get; set; }

        [NotMapped] public string CategoryName => Category?.CategoryName ?? "";
        [NotMapped] public string SupplierName => Supplier?.CompanyName ?? "";
        [NotMapped] public decimal CurrentStock { get; set; }
    }

    public class InventoryStock
    {
        [Key] public int StockId { get; set; }
        public int ProductId { get; set; }
        public int WarehouseId { get; set; }
        public decimal Quantity { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        public Product Product { get; set; }
        public Warehouse Warehouse { get; set; }
    }

    public class Invoice
    {
        [Key] public int InvoiceId { get; set; }
        [Required] public string InvoiceNumber { get; set; }
        public string InvoiceType { get; set; }
        public int? SupplierId { get; set; }
        public int? CustomerId { get; set; }
        public DateTime InvoiceDate { get; set; } = DateTime.Now;
        public decimal TotalAmount { get; set; }
        public string Notes { get; set; }

        public Supplier Supplier { get; set; }
        public Customer Customer { get; set; }
        [NotMapped] public string SupplierName => Supplier?.CompanyName ?? "";
        [NotMapped] public string CustomerName => Customer?.CompanyName ?? "";
    }

    public class InventoryMovement
    {
        [Key] public int MovementId { get; set; }
        [Required] public string MovementType { get; set; }
        public DateTime MovementDate { get; set; } = DateTime.Now;
        public string ReferenceNumber { get; set; }
        public int? InvoiceId { get; set; }
        public int? SourceWarehouseId { get; set; }
        public int? DestWarehouseId { get; set; }
        public int? CustomerId { get; set; }
        public int? SupplierId { get; set; }
        public string Notes { get; set; }
        public string Status { get; set; } = "PENDIENTE";
        public int CreatedBy { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int? CompletedBy { get; set; }
        public DateTime? CompletedAt { get; set; }

        public Invoice Invoice { get; set; }
        public Warehouse SourceWarehouse { get; set; }
        public Warehouse DestWarehouse { get; set; }
        public Customer Customer { get; set; }
        public Supplier Supplier { get; set; }
        public User CreatedByUser { get; set; }
        public User ApprovedByUser { get; set; }
        public ICollection<MovementDetail> Details { get; set; } = new List<MovementDetail>();

        [NotMapped] public string SourceWarehouseName => SourceWarehouse?.WarehouseName ?? "";
        [NotMapped] public string DestWarehouseName => DestWarehouse?.WarehouseName ?? "";
        [NotMapped] public string CreatedByName => CreatedByUser?.FullName ?? "";
        [NotMapped] public string ApprovedByName => ApprovedByUser?.FullName ?? "";
        [NotMapped] public string InvoiceNumber => Invoice?.InvoiceNumber ?? "";
        [NotMapped] public string CustomerName => Customer?.CompanyName ?? "";
        [NotMapped] public string SupplierName => Supplier?.CompanyName ?? "";
    }

    public class MovementDetail
    {
        [Key] public int DetailId { get; set; }
        public int MovementId { get; set; }
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public string ScannedBarcode { get; set; }
        public bool Verified { get; set; }

        public InventoryMovement Movement { get; set; }
        public Product Product { get; set; }

        [NotMapped] public string ProductCode => Product?.ProductCode ?? "";
        [NotMapped] public string ProductName => Product?.ProductName ?? "";
        [NotMapped] public string Barcode => Product?.Barcode ?? "";
    }

    public class WorkOrder
    {
        [Key] public int OrderId { get; set; }
        [Required] public string OrderNumber { get; set; }
        public string OrderType { get; set; }
        public int AssignedTo { get; set; }
        public int? WarehouseId { get; set; }
        public int? CustomerId { get; set; }
        public string Priority { get; set; } = "MEDIA";
        public DateTime? DueDate { get; set; }
        public string Status { get; set; } = "PENDIENTE";
        public string Notes { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public User AssignedToUser { get; set; }
        public User CreatedByUser { get; set; }
        public Warehouse Warehouse { get; set; }
        public Customer Customer { get; set; }
        public ICollection<WorkOrderDetail> Details { get; set; } = new List<WorkOrderDetail>();

        [NotMapped] public string AssignedToName => AssignedToUser?.FullName ?? "";
        [NotMapped] public string CreatedByName => CreatedByUser?.FullName ?? "";
        [NotMapped] public string WarehouseName => Warehouse?.WarehouseName ?? "";
        [NotMapped] public string CustomerName => Customer?.CompanyName ?? "";
    }

    public class WorkOrderDetail
    {
        [Key] public int DetailId { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public decimal QuantityRequired { get; set; }
        public decimal QuantitySurted { get; set; }
        public bool Verified { get; set; }

        public WorkOrder Order { get; set; }
        public Product Product { get; set; }

        [NotMapped] public string ProductCode => Product?.ProductCode ?? "";
        [NotMapped] public string ProductName => Product?.ProductName ?? "";
        [NotMapped] public string Barcode => Product?.Barcode ?? "";
    }

    public class AuditLog
    {
        [Key] public int LogId { get; set; }
        public string Action { get; set; }
        public string TableName { get; set; }
        public int? RecordId { get; set; }
        public string Details { get; set; }
        public int? UserId { get; set; }
        public string Username { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
