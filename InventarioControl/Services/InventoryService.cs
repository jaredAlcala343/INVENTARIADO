using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventorySystem.Data;
using InventorySystem.Models;

namespace InventorySystem.Services
{
    public static class InventoryService
    {
        // ─── HELPERS ─────────────────────────────────────────────────
        private static AppDbContext NewDb() => new AppDbContext();

        // ─── PRODUCTOS ───────────────────────────────────────────────
        public static DataTable GetProducts(string search = "", bool activeOnly = true)
        {
            using var db = NewDb();
            var q = db.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .Include(p => p.StockEntries)
                .Where(p => (!activeOnly || p.IsActive)
                    && (search == "" || p.ProductName.Contains(search)
                        || p.ProductCode.Contains(search)
                        || (p.Barcode != null && p.Barcode.Contains(search))))
                .OrderBy(p => p.ProductName)
                .ToList();

            var dt = new DataTable();
            dt.Columns.AddRange(new[] {
                new DataColumn("ProductId",   typeof(int)),
                new DataColumn("ProductCode", typeof(string)),
                new DataColumn("Barcode",     typeof(string)),
                new DataColumn("ProductName", typeof(string)),
                new DataColumn("Unit",        typeof(string)),
                new DataColumn("CategoryName",typeof(string)),
                new DataColumn("SupplierName",typeof(string)),
                new DataColumn("MinStock",    typeof(int)),
                new DataColumn("ReorderPoint",typeof(int)),
                new DataColumn("CostPrice",   typeof(decimal)),
                new DataColumn("SalePrice",   typeof(decimal)),
                new DataColumn("TotalStock",  typeof(decimal)),
                new DataColumn("IsActive",    typeof(bool))
            });

            foreach (var p in q)
            {
                decimal stock = p.StockEntries?.Sum(s => s.Quantity) ?? 0;
                dt.Rows.Add(p.ProductId, p.ProductCode, p.Barcode ?? "", p.ProductName,
                    p.Unit, p.CategoryName, p.SupplierName, p.MinStock, p.ReorderPoint,
                    p.CostPrice, p.SalePrice, stock, p.IsActive);
            }
            return dt;
        }

        public static Product GetProductByBarcode(string barcode)
        {
            using var db = NewDb();
            var p = db.Products
                .Include(x => x.Category)
                .Include(x => x.Supplier)
                .Include(x => x.StockEntries)
                .FirstOrDefault(x => x.Barcode == barcode || x.ProductCode == barcode);
            if (p == null) return null;
            p.CurrentStock = p.StockEntries?.Sum(s => s.Quantity) ?? 0;
            return p;
        }

        public static int SaveProduct(Product p, bool isNew)
        {
            using var db = NewDb();
            if (isNew)
            {
                if (string.IsNullOrEmpty(p.Barcode))
                    p.Barcode = GenerateBarcode(p.ProductCode);
                db.Products.Add(p);
                db.SaveChanges();
                AuditService.Log("CREATE_PRODUCT", "Products", p.ProductId, $"Producto creado: {p.ProductName}");
                return p.ProductId;
            }
            else
            {
                var existing = db.Products.Find(p.ProductId);
                if (existing == null) return -1;
                existing.ProductCode  = p.ProductCode;
                existing.Barcode      = p.Barcode;
                existing.ProductName  = p.ProductName;
                existing.Description  = p.Description;
                existing.CategoryId   = p.CategoryId;
                existing.SupplierId   = p.SupplierId;
                existing.Unit         = p.Unit;
                existing.MinStock     = p.MinStock;
                existing.MaxStock     = p.MaxStock;
                existing.ReorderPoint = p.ReorderPoint;
                existing.CostPrice    = p.CostPrice;
                existing.SalePrice    = p.SalePrice;
                existing.IsActive     = p.IsActive;
                db.SaveChanges();
                AuditService.Log("UPDATE_PRODUCT", "Products", p.ProductId, $"Producto actualizado: {p.ProductName}");
                return p.ProductId;
            }
        }

        // ─── MOVIMIENTOS ─────────────────────────────────────────────
        public static int CreateMovement(InventoryMovement movement, List<MovementDetail> details)
        {
            using var db = NewDb();
            movement.ReferenceNumber ??= GenerateReference(movement.MovementType);
            movement.Status    = "PENDIENTE";
            movement.CreatedBy = AuthService.CurrentUser.UserId;
            movement.Details   = details;
            db.InventoryMovements.Add(movement);
            db.SaveChanges();
            AuditService.Log("CREATE_MOVEMENT", "InventoryMovements", movement.MovementId,
                $"{movement.MovementType} creada con {details.Count} productos");
            return movement.MovementId;
        }

        public static bool ApproveMovement(int movementId, bool approve, string notes = "")
        {
            if (!AuthService.HasPermission(2))
                throw new UnauthorizedAccessException("Se requiere nivel Supervisor o superior.");

            using var db = NewDb();
            using var tx = db.Database.BeginTransaction();
            try
            {
                var mov = db.InventoryMovements
                    .Include(m => m.Details)
                    .FirstOrDefault(m => m.MovementId == movementId && m.Status == "PENDIENTE");
                if (mov == null) return false;

                if (approve)
                {
                    // Actualizar inventario
                    foreach (var d in mov.Details)
                    {
                        if (mov.MovementType == "ENTRADA" && mov.DestWarehouseId.HasValue)
                            UpsertStock(db, d.ProductId, mov.DestWarehouseId.Value, d.Quantity);
                        else if (mov.MovementType == "SALIDA" && mov.SourceWarehouseId.HasValue)
                            UpsertStock(db, d.ProductId, mov.SourceWarehouseId.Value, -d.Quantity);
                        else if (mov.MovementType == "TRASPASO")
                        {
                            if (mov.SourceWarehouseId.HasValue) UpsertStock(db, d.ProductId, mov.SourceWarehouseId.Value, -d.Quantity);
                            if (mov.DestWarehouseId.HasValue)   UpsertStock(db, d.ProductId, mov.DestWarehouseId.Value,    d.Quantity);
                        }
                    }
                    mov.Status      = "COMPLETADO";
                    mov.CompletedBy = AuthService.CurrentUser.UserId;
                    mov.CompletedAt = DateTime.Now;
                }
                else
                {
                    mov.Status = "RECHAZADO";
                }

                mov.ApprovedBy = AuthService.CurrentUser.UserId;
                mov.ApprovedAt = DateTime.Now;
                if (!string.IsNullOrEmpty(notes))
                    mov.Notes = (mov.Notes ?? "") + " | Revisión: " + notes;

                db.SaveChanges();
                tx.Commit();
                AuditService.Log($"MOVEMENT_{mov.Status}", "InventoryMovements", movementId,
                    $"Movimiento {mov.Status} por {AuthService.CurrentUser.FullName}");
                return true;
            }
            catch { tx.Rollback(); throw; }
        }

        private static void UpsertStock(AppDbContext db, int productId, int warehouseId, decimal delta)
        {
            var stock = db.InventoryStocks
                .FirstOrDefault(s => s.ProductId == productId && s.WarehouseId == warehouseId);
            if (stock == null)
                db.InventoryStocks.Add(new InventoryStock { ProductId = productId, WarehouseId = warehouseId, Quantity = delta, LastUpdated = DateTime.Now });
            else
            {
                stock.Quantity   += delta;
                stock.LastUpdated = DateTime.Now;
            }
        }

        public static DataTable GetMovements(string type = "", string status = "", DateTime? from = null, DateTime? to = null)
        {
            using var db = NewDb();
            var q = db.InventoryMovements
                .Include(m => m.Invoice)
                .Include(m => m.SourceWarehouse)
                .Include(m => m.DestWarehouse)
                .Include(m => m.Customer)
                .Include(m => m.Supplier)
                .Include(m => m.CreatedByUser)
                .Include(m => m.ApprovedByUser)
                .Where(m => (type   == "" || m.MovementType == type)
                         && (status == "" || m.Status       == status)
                         && (!from.HasValue || m.MovementDate.Date >= from.Value.Date)
                         && (!to.HasValue   || m.MovementDate.Date <= to.Value.Date))
                .OrderByDescending(m => m.MovementDate)
                .ToList();

            var dt = new DataTable();
            dt.Columns.AddRange(new[] {
                new DataColumn("MovementId",      typeof(int)),
                new DataColumn("MovementType",    typeof(string)),
                new DataColumn("MovementDate",    typeof(DateTime)),
                new DataColumn("ReferenceNumber", typeof(string)),
                new DataColumn("InvoiceNumber",   typeof(string)),
                new DataColumn("SourceWarehouse", typeof(string)),
                new DataColumn("DestWarehouse",   typeof(string)),
                new DataColumn("Customer",        typeof(string)),
                new DataColumn("Supplier",        typeof(string)),
                new DataColumn("Status",          typeof(string)),
                new DataColumn("CreatedBy",       typeof(string)),
                new DataColumn("ApprovedBy",      typeof(string))
            });
            foreach (var m in q)
                dt.Rows.Add(m.MovementId, m.MovementType, m.MovementDate,
                    m.ReferenceNumber ?? "", m.InvoiceNumber, m.SourceWarehouseName,
                    m.DestWarehouseName, m.CustomerName, m.SupplierName,
                    m.Status, m.CreatedByName, m.ApprovedByName);
            return dt;
        }

        public static List<MovementDetail> GetMovementDetails(int movementId)
        {
            using var db = NewDb();
            return db.MovementDetails
                .Include(d => d.Product)
                .Where(d => d.MovementId == movementId)
                .ToList();
        }

        public static DataTable GetPendingMovements()
            => GetMovements(status: "PENDIENTE");

        public static DataTable GetInventoryStock(int? warehouseId = null, bool belowMinOnly = false)
        {
            using var db = NewDb();
            var stocks = db.InventoryStocks
                .Include(s => s.Product).ThenInclude(p => p.Category)
                .Include(s => s.Warehouse)
                .Where(s => s.Product.IsActive && s.Warehouse.IsActive
                    && (!warehouseId.HasValue || s.WarehouseId == warehouseId)
                    && (!belowMinOnly || s.Quantity <= s.Product.MinStock))
                .ToList();

            var dt = new DataTable();
            dt.Columns.AddRange(new[] {
                new DataColumn("ProductId",    typeof(int)),
                new DataColumn("ProductCode",  typeof(string)),
                new DataColumn("Barcode",      typeof(string)),
                new DataColumn("ProductName",  typeof(string)),
                new DataColumn("Unit",         typeof(string)),
                new DataColumn("CategoryName", typeof(string)),
                new DataColumn("WarehouseName",typeof(string)),
                new DataColumn("Quantity",     typeof(decimal)),
                new DataColumn("MinStock",     typeof(int)),
                new DataColumn("ReorderPoint", typeof(int)),
                new DataColumn("StockStatus",  typeof(string))
            });
            foreach (var s in stocks)
            {
                string status = s.Quantity <= s.Product.MinStock ? "CRITICO"
                              : s.Quantity <= s.Product.ReorderPoint ? "BAJO" : "OK";
                dt.Rows.Add(s.ProductId, s.Product.ProductCode, s.Product.Barcode ?? "",
                    s.Product.ProductName, s.Product.Unit,
                    s.Product?.Category?.CategoryName ?? "",
                    s.Warehouse.WarehouseName,
                    s.Quantity, s.Product.MinStock, s.Product.ReorderPoint, status);
            }
            return dt;
        }

        // ─── CATÁLOGOS (DataTable helpers para grids) ─────────────────
        public static DataTable GetCategories()
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("CategoryId",typeof(int)), new DataColumn("CategoryName",typeof(string)), new DataColumn("Description",typeof(string)), new DataColumn("IsActive",typeof(bool)) });
            foreach (var c in db.Categories.OrderBy(c => c.CategoryName).ToList())
                dt.Rows.Add(c.CategoryId, c.CategoryName, c.Description ?? "", c.IsActive);
            return dt;
        }
        public static DataTable GetSuppliers(bool activeOnly = true)
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("SupplierId",typeof(int)), new DataColumn("SupplierCode",typeof(string)), new DataColumn("CompanyName",typeof(string)), new DataColumn("ContactName",typeof(string)), new DataColumn("Phone",typeof(string)), new DataColumn("Email",typeof(string)), new DataColumn("RFC",typeof(string)), new DataColumn("IsActive",typeof(bool)) });
            foreach (var s in db.Suppliers.Where(s => !activeOnly || s.IsActive).OrderBy(s => s.CompanyName).ToList())
                dt.Rows.Add(s.SupplierId, s.SupplierCode ?? "", s.CompanyName, s.ContactName ?? "", s.Phone ?? "", s.Email ?? "", s.RFC ?? "", s.IsActive);
            return dt;
        }
        public static DataTable GetCustomers(bool activeOnly = true)
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("CustomerId",typeof(int)), new DataColumn("CustomerCode",typeof(string)), new DataColumn("CompanyName",typeof(string)), new DataColumn("ContactName",typeof(string)), new DataColumn("Phone",typeof(string)), new DataColumn("Email",typeof(string)), new DataColumn("RFC",typeof(string)), new DataColumn("IsActive",typeof(bool)) });
            foreach (var c in db.Customers.Where(c => !activeOnly || c.IsActive).OrderBy(c => c.CompanyName).ToList())
                dt.Rows.Add(c.CustomerId, c.CustomerCode ?? "", c.CompanyName, c.ContactName ?? "", c.Phone ?? "", c.Email ?? "", c.RFC ?? "", c.IsActive);
            return dt;
        }
        public static DataTable GetWarehouses(bool activeOnly = true)
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("WarehouseId",typeof(int)), new DataColumn("WarehouseCode",typeof(string)), new DataColumn("WarehouseName",typeof(string)), new DataColumn("Location",typeof(string)), new DataColumn("IsActive",typeof(bool)) });
            foreach (var w in db.Warehouses.Where(w => !activeOnly || w.IsActive).OrderBy(w => w.WarehouseName).ToList())
                dt.Rows.Add(w.WarehouseId, w.WarehouseCode ?? "", w.WarehouseName, w.Location ?? "", w.IsActive);
            return dt;
        }
        public static DataTable GetInvoices(string type = "")
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("InvoiceId",typeof(int)), new DataColumn("InvoiceNumber",typeof(string)), new DataColumn("InvoiceType",typeof(string)), new DataColumn("SupplierName",typeof(string)), new DataColumn("CustomerName",typeof(string)), new DataColumn("InvoiceDate",typeof(DateTime)), new DataColumn("TotalAmount",typeof(decimal)) });
            var q = db.Invoices.Include(i => i.Supplier).Include(i => i.Customer)
                .Where(i => type == "" || i.InvoiceType == type).OrderByDescending(i => i.InvoiceDate).ToList();
            foreach (var i in q)
                dt.Rows.Add(i.InvoiceId, i.InvoiceNumber, i.InvoiceType ?? "", i.SupplierName, i.CustomerName, i.InvoiceDate, i.TotalAmount);
            return dt;
        }
        public static DataTable GetUsers()
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("UserId",typeof(int)), new DataColumn("Username",typeof(string)), new DataColumn("FullName",typeof(string)), new DataColumn("Email",typeof(string)), new DataColumn("RoleName",typeof(string)), new DataColumn("IsActive",typeof(bool)), new DataColumn("LastLogin",typeof(string)) });
            foreach (var u in db.Users.Include(u => u.Role).OrderBy(u => u.FullName).ToList())
                dt.Rows.Add(u.UserId, u.Username, u.FullName, u.Email ?? "", u.RoleName, u.IsActive, u.LastLogin?.ToString("g") ?? "Nunca");
            return dt;
        }
        public static DataTable GetAuditLog()
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("LogId",typeof(int)), new DataColumn("CreatedAt",typeof(DateTime)), new DataColumn("Username",typeof(string)), new DataColumn("Action",typeof(string)), new DataColumn("TableName",typeof(string)), new DataColumn("Details",typeof(string)) });
            foreach (var a in db.AuditLogs.OrderByDescending(a => a.CreatedAt).Take(1000).ToList())
                dt.Rows.Add(a.LogId, a.CreatedAt, a.Username ?? "", a.Action ?? "", a.TableName ?? "", a.Details ?? "");
            return dt;
        }
        public static DataTable GetWorkOrders(int? userId = null, string status = "")
        {
            using var db = NewDb();
            var dt = new DataTable();
            dt.Columns.AddRange(new[] { new DataColumn("OrderId",typeof(int)), new DataColumn("OrderNumber",typeof(string)), new DataColumn("OrderType",typeof(string)), new DataColumn("AssignedToName",typeof(string)), new DataColumn("Priority",typeof(string)), new DataColumn("Status",typeof(string)), new DataColumn("DueDate",typeof(string)), new DataColumn("CreatedAt",typeof(DateTime)) });
            var q = db.WorkOrders.Include(w => w.AssignedToUser).Include(w => w.CreatedByUser)
                .Where(w => (!userId.HasValue || w.AssignedTo == userId)
                         && (status == "" || w.Status == status))
                .OrderByDescending(w => w.CreatedAt).ToList();
            foreach (var w in q)
                dt.Rows.Add(w.OrderId, w.OrderNumber, w.OrderType ?? "", w.AssignedToName, w.Priority, w.Status, w.DueDate?.ToString("d") ?? "", w.CreatedAt);
            return dt;
        }
        public static List<WorkOrderDetail> GetWorkOrderDetails(int orderId)
        {
            using var db = NewDb();
            return db.WorkOrderDetails.Include(d => d.Product).Where(d => d.OrderId == orderId).ToList();
        }

        // CRUD catálogos simples
        public static void SaveCategory(Category c, bool isNew) { using var db=NewDb(); if(isNew) db.Categories.Add(c); else { var e=db.Categories.Find(c.CategoryId); e.CategoryName=c.CategoryName; e.Description=c.Description; e.IsActive=c.IsActive; } db.SaveChanges(); }
        public static void SaveSupplier(Supplier s, bool isNew) { using var db=NewDb(); if(isNew) db.Suppliers.Add(s); else { var e=db.Suppliers.Find(s.SupplierId); e.SupplierCode=s.SupplierCode; e.CompanyName=s.CompanyName; e.ContactName=s.ContactName; e.Phone=s.Phone; e.Email=s.Email; e.Address=s.Address; e.RFC=s.RFC; e.IsActive=s.IsActive; } db.SaveChanges(); }
        public static void SaveCustomer(Customer c, bool isNew) { using var db=NewDb(); if(isNew) db.Customers.Add(c); else { var e=db.Customers.Find(c.CustomerId); e.CustomerCode=c.CustomerCode; e.CompanyName=c.CompanyName; e.ContactName=c.ContactName; e.Phone=c.Phone; e.Email=c.Email; e.Address=c.Address; e.RFC=c.RFC; e.IsActive=c.IsActive; } db.SaveChanges(); }
        public static void SaveWarehouse(Warehouse w, bool isNew) { using var db=NewDb(); if(isNew) db.Warehouses.Add(w); else { var e=db.Warehouses.Find(w.WarehouseId); e.WarehouseCode=w.WarehouseCode; e.WarehouseName=w.WarehouseName; e.Location=w.Location; e.IsActive=w.IsActive; } db.SaveChanges(); }
        public static void SaveInvoice(Invoice i, bool isNew) { using var db=NewDb(); if(isNew) db.Invoices.Add(i); else { var e=db.Invoices.Find(i.InvoiceId); e.InvoiceNumber=i.InvoiceNumber; e.InvoiceType=i.InvoiceType; e.SupplierId=i.SupplierId; e.CustomerId=i.CustomerId; e.InvoiceDate=i.InvoiceDate; e.TotalAmount=i.TotalAmount; e.Notes=i.Notes; } db.SaveChanges(); }
        public static void SaveUser(User u, bool isNew) { using var db=NewDb(); if(isNew){ if(!string.IsNullOrEmpty(u.PasswordHash)) u.PasswordHash=AuthService.HashPassword(u.PasswordHash); db.Users.Add(u); } else { var e=db.Users.Find(u.UserId); e.FullName=u.FullName; e.Email=u.Email; e.RoleId=u.RoleId; e.IsActive=u.IsActive; e.Username=u.Username; } db.SaveChanges(); }
        public static int CreateWorkOrder(WorkOrder order, List<WorkOrderDetail> details) { using var db=NewDb(); order.CreatedBy=AuthService.CurrentUser.UserId; order.OrderNumber??=GenerateOrderNumber(); order.Details=details; db.WorkOrders.Add(order); db.SaveChanges(); AuditService.Log("CREATE_WORKORDER","WorkOrders",order.OrderId,$"Orden {order.OrderNumber} creada"); return order.OrderId; }
        public static void UpdateWorkOrderDetail(int detailId, bool verified, decimal qtySurted) { using var db=NewDb(); var d=db.WorkOrderDetails.Find(detailId); if(d==null) return; d.Verified=verified; d.QuantitySurted=qtySurted; db.SaveChanges(); }
        public static void CompleteWorkOrder(int orderId) { using var db=NewDb(); var o=db.WorkOrders.Find(orderId); if(o==null) return; o.Status="COMPLETADO"; db.SaveChanges(); AuditService.Log("COMPLETE_WORKORDER","WorkOrders",orderId,"Orden completada"); }

        // ─── UTILIDADES ──────────────────────────────────────────────
        public static string GenerateBarcode(string productCode)
        {
            string digits = System.Text.RegularExpressions.Regex.Replace(productCode, @"\D", "");
            if (digits.Length < 6) digits = digits.PadRight(6, '0');
            string base12 = ("200" + digits.PadLeft(9, '0')).Substring(0, 12);
            int sum = 0;
            for (int i = 0; i < 12; i++) sum += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
            return base12 + ((10 - (sum % 10)) % 10);
        }

        public static string GenerateReference(string type) =>
            (type switch { "ENTRADA"=>"ENT","SALIDA"=>"SAL","TRASPASO"=>"TRP",_=>"MOV" })
            + $"-{DateTime.Now:yyyyMMdd-HHmmss}";

        public static string GenerateOrderNumber() => $"OT-{DateTime.Now:yyyyMMdd-HHmmss}";
    }
}
