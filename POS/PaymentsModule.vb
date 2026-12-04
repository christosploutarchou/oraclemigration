Imports System.Data.SQLite

Module PaymentsModule
    Public Class Payment

        Public Sub CreatePayment(ByVal totalAmt As Double, ByVal totalVATamt As Double, ByVal vatType As String, ByVal supplierId As String, ByVal invNumber As String)
            Dim WhoAmI As String = "Payment.CreatePayment"

            Dim sql As String = "INSERT INTO payments (UUID, created_by, created_on, amount, vat, amountVAT, kioskid, sync_status, updated_at)
                                 VALUES (@UUID, @CREATED_BY, @CREATED_ON, @AMOUNT, @VAT, @AMOUNTVAT, @KIOSKID, 1, @UPDATED_AT)"

            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@UUID", Guid.NewGuid().ToString("N").ToUpper())
                        cmd.Parameters.AddWithValue("@CREATED_BY", whois)
                        cmd.Parameters.AddWithValue("@CREATED_ON", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        cmd.Parameters.AddWithValue("@AMOUNT", totalAmt)
                        cmd.Parameters.AddWithValue("@VAT", vatType)
                        cmd.Parameters.AddWithValue("@AMOUNTVAT", totalVATamt)
                        cmd.Parameters.AddWithValue("@SUPPLIER_ID", supplierId)
                        cmd.Parameters.AddWithValue("@INV_NUMBER", invNumber)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        cmd.Parameters.AddWithValue("@UPDATED_AT", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        cmd.ExecuteNonQuery()
                    End Using
                End Using

                Try
                    Dim sync As New SyncTables()
                    sync.UploadPayments()
                    sync.SyncPayments()
                Catch ex As Exception
                End Try
            Catch ex As Exception
                CreateExceptionFile(WhoAmI, ex.Message & " ")
            End Try
        End Sub
    End Class
End Module
