Imports System.Data.SQLite

Module XReportModule
    Public Class XReport
        Public Sub InsertXReport(userid As String, totals As ReceiptTotals, totalPayments As Decimal, amountLaxeia As Decimal, amountVisa As Decimal, finalLaxeia As Decimal, descr As String)
            Dim WhoAmI As String = "XReportModule.InsertXReport"
            Dim sql As String = ""
            Try
                sql =
                        "INSERT INTO X_REPORT
                    (
                        UUID,
                        USER_ID,
                        FROM_DATE,
                        TO_DATE,
                        TOTAL_RECEIPTS,
                        TOTAL_AMT,
                        TOTAL0PERCENT,
                        TOTAL3PERCENT,
                        TOTAL5PERCENT,
                        TOTAL19PERCENT,
                        INITIAL_AMT,
                        FINAL_AMT,
                        PAYMENTS,
                        CREATED_ON,
                        DESCRIPTION,
                        AMOUNT_LAXEIA,
                        INITIALAMTLAXEIA,
                        AMOUNTVISA,
                        FINALAMTLAXEIA,
                        KIOSKID,
                        UPDATED_AT,
                        SYNC_STATUS
                    )
                    VALUES
                    (
                        @UUID,
                        @USER_ID,
                        (SELECT MAX(LOGIN_WHEN)
                           FROM SESSIONS
                          WHERE USER_ID=@USER_ID
                            AND KIOSKID=@KIOSKID),
                        @TO_DATE,
                        @TOTAL_RECEIPTS,
                        @TOTAL_AMT,
                        @TOTAL0,
                        @TOTAL3,
                        @TOTAL5,
                        @TOTAL19,
                        (SELECT PARAMVALUE
                           FROM GLOBAL_PARAMS
                          WHERE PARAMKEY='init.fiscal.amt'),
                        @FINAL_AMT,
                        @PAYMENTS,
                        @CREATED_ON,
                        @DESCRIPTION,
                        @AMOUNT_LAXEIA,
                        (SELECT AMOUNTLAXEIAONLOGIN
                           FROM SESSIONS
                          WHERE USER_ID=@USER_ID
                            AND KIOSKID=@KIOSKID
                          ORDER BY LOGIN_WHEN DESC
                          LIMIT 1),
                        @AMOUNT_VISA,
                        @FINAL_LAXEIA,
                        @KIOSKID,
                        @UPDATED_AT,
                        1
                    )"

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@UUID", Guid.NewGuid().ToString("N").ToUpper())
                        cmd.Parameters.AddWithValue("@USER_ID", userid)
                        cmd.Parameters.AddWithValue("@TOTAL_RECEIPTS", totals.TotalReceipts)
                        cmd.Parameters.AddWithValue("@TOTAL_AMT", totals.TotalAmt)
                        cmd.Parameters.AddWithValue("@TOTAL0", totals.TotalVat0)
                        cmd.Parameters.AddWithValue("@TOTAL3", totals.TotalVat3)
                        cmd.Parameters.AddWithValue("@TOTAL5", totals.TotalVat5)
                        cmd.Parameters.AddWithValue("@TOTAL19", totals.TotalVat19)
                        cmd.Parameters.AddWithValue("@FINAL_AMT", totals.TotalAmt)
                        cmd.Parameters.AddWithValue("@PAYMENTS", totalPayments)
                        cmd.Parameters.AddWithValue("@AMOUNT_LAXEIA", amountLaxeia)
                        cmd.Parameters.AddWithValue("@AMOUNT_VISA", amountVisa)
                        cmd.Parameters.AddWithValue("@FINAL_LAXEIA", finalLaxeia)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        cmd.Parameters.AddWithValue("@TO_DATE", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        cmd.Parameters.AddWithValue("@UPDATED_AT", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        cmd.Parameters.AddWithValue("@DESCRIPTION", descr)
                        cmd.Parameters.AddWithValue("@CREATED_ON", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        cmd.ExecuteNonQuery()
                    End Using
                End Using

                If IsOracleReachable(dbHostName, 1521, 300) Then
                    Try
                        Dim sync As New SyncTables()
                        sync.UploadXReport()
                        sync.SyncXReport()
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                    End Try
                End If
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
                MessageBox.Show(ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub
    End Class
End Module
