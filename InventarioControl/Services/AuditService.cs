using System;
using InventorySystem.Data;
using InventorySystem.Models;

namespace InventorySystem.Services
{
    public static class AuditService
    {
        public static void Log(string action, string tableName, int? recordId, string details)
        {
            try
            {
                using var db = new AppDbContext();
                db.AuditLogs.Add(new AuditLog
                {
                    Action    = action,
                    TableName = tableName,
                    RecordId  = recordId,
                    Details   = details,
                    UserId    = AuthService.CurrentUser?.UserId,
                    Username  = AuthService.CurrentUser?.Username ?? "system",
                    CreatedAt = DateTime.Now
                });
                db.SaveChanges();
            }
            catch { /* No interrumpir flujo por error de auditoría */ }
        }
    }
}
