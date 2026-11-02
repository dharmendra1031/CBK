using System.Data;
using System.Data.SqlClient;
using POS.Models;

namespace POS.Services
{
    public static class InvoiceReprintAudit
    {
        // Records successful PDF generation; browser printer delivery cannot be confirmed.
        public static void Record(int invoiceNo, string userName, string store)
        {
            // Use the application connection so audit and invoice data stay in the same database.
            using (var db = new POSDBMEntities())
            {
                db.Database.ExecuteSqlCommand(
                    @"INSERT dbo.POS_InvoiceReprintLog(ReprintDate, InvoiceNo, UserName, Store_Code)
                      VALUES(SYSUTCDATETIME(), @Invoice, @User, @Store)",
                    new SqlParameter("@Invoice", SqlDbType.Int) { Value = invoiceNo },
                    new SqlParameter("@User", SqlDbType.NVarChar, 100) { Value = userName },
                    new SqlParameter("@Store", SqlDbType.NVarChar, 50) { Value = store });
            }
        }
    }
}
