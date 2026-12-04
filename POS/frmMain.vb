Imports Oracle.ManagedDataAccess.Client
Imports System.Data
Imports System.Diagnostics
Imports System.Threading
Imports System.Threading.Tasks


Public Class frmMain
    Private Sub BtnExit_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnExit.Click
        CloseLocalConn()
        CloseCloudConn()
        Me.Dispose()
    End Sub

    Private _receiptsDetCancellation As CancellationTokenSource
    Private _receiptsDetTask As Task

    Private Async Sub btnSyncReceiptsDet_Click(
    sender As Object,
    e As EventArgs
) Handles btnSyncReceiptsDet.Click

        If _receiptsDetTask IsNot Nothing AndAlso
       Not _receiptsDetTask.IsCompleted Then

            MessageBox.Show("Synchronization is already running.")
            Return

        End If

        Dim answer = MessageBox.Show(
        "Do you want to execute the ACTUAL RECEIPTS_DET migration?" &
        Environment.NewLine & Environment.NewLine &
        "This will modify the local and cloud databases." &
        Environment.NewLine &
        "Make sure you have a database backup.",
        "Confirm actual migration",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Warning
    )

        If answer <> DialogResult.Yes Then Return

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "Users Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        _receiptsDetCancellation = New CancellationTokenSource()

        btnSyncReceiptsDet.Enabled = False

        Try

            _receiptsDetTask = Task.Run(
            Sub()
                SyncReceiptsDetActual(
                    kioskID,
                    _receiptsDetCancellation.Token
                )
            End Sub
        )

            Await _receiptsDetTask

            MessageBox.Show(
            "RECEIPTS_DET migration finished. Check the log for the result."
        )

        Catch ex As Exception

            MessageBox.Show(
            "Migration error: " & ex.Message,
            "Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        )

        Finally

            btnSyncReceiptsDet.Enabled = True

            If _receiptsDetCancellation IsNot Nothing Then
                _receiptsDetCancellation.Dispose()
                _receiptsDetCancellation = Nothing
            End If

        End Try

    End Sub


    '    Private Sub SyncReceiptsDet(
    '    kioskID As String,
    '    isDryRun As Boolean,
    '    cancellationToken As CancellationToken
    ')

    '        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

    '        Dim receiptsProcessed As Long = 0
    '        Dim receiptsUploaded As Long = 0
    '        Dim detailsProcessed As Long = 0
    '        Dim receiptErrors As Long = 0

    '        Const batchSize As Integer = 500

    '        Dim lastUUID As String = Nothing

    '        Try

    '            LogProgress("========================================")
    '            LogProgress("RECEIPTS_DET SYNCHRONIZATION")
    '            LogProgress("KIOSKID: " & kioskID)
    '            LogProgress("MODE: " & If(isDryRun, "DRY RUN", "ACTUAL SYNC"))
    '            LogProgress("========================================")

    '            cancellationToken.ThrowIfCancellationRequested()

    '            '--------------------------------------------------
    '            ' 1. Open connections
    '            '--------------------------------------------------

    '            If Not OpenLocalConn() Then
    '                Throw New Exception("Unable to open local Oracle connection.")
    '            End If

    '            If Not OpenCloudConn() Then
    '                Throw New Exception("Unable to open cloud Oracle connection.")
    '            End If

    '            LogProgress("Local and cloud connections opened.")

    '            '--------------------------------------------------
    '            ' 2. Prepare schema ONLY during actual sync
    '            '--------------------------------------------------

    '            If isDryRun Then

    '                LogProgress("DRY RUN: Local schema preparation skipped.")

    '            Else

    '                LogProgress("Preparing local RECEIPTS_DET schema...")

    '                PrepareLocalReceiptsDetSchema()

    '            End If

    '            cancellationToken.ThrowIfCancellationRequested()

    '            '--------------------------------------------------
    '            ' 3. Process cloud receipts in batches
    '            '--------------------------------------------------

    '            Do

    '                cancellationToken.ThrowIfCancellationRequested()

    '                Dim receiptsBatch As List(Of CloudReceiptInfo) =
    '                GetNextCloudReceiptsDetBatch(
    '                    kioskID,
    '                    lastUUID,
    '                    batchSize
    '                )

    '                If receiptsBatch.Count = 0 Then
    '                    Exit Do
    '                End If

    '                LogProgress(
    '                "Retrieved receipt batch: " &
    '                receiptsBatch.Count.ToString()
    '            )

    '                '--------------------------------------------------
    '                ' 4. Process individual receipts
    '                '--------------------------------------------------

    '                For Each cloudReceipt As CloudReceiptInfo In receiptsBatch

    '                    cancellationToken.ThrowIfCancellationRequested()

    '                    If String.IsNullOrWhiteSpace(cloudReceipt.ReceiptUUID) Then
    '                        Throw New Exception(
    '                        "Cloud receipt has an empty UUID."
    '                    )
    '                    End If

    '                    ' Advance pagination.
    '                    lastUUID = cloudReceipt.ReceiptUUID

    '                    Try

    '                        receiptsProcessed += 1

    '                        ' IMPORTANT:
    '                        ' Use the existing CloudReceiptInfo object.
    '                        ' ProcessReceiptsDetReceipt returns the
    '                        ' number of detail records processed.

    '                        Dim receiptDetails As Long =
    '                        ProcessReceiptsDetReceipt(
    '                            kioskID,
    '                            cloudReceipt,
    '                            isDryRun,
    '                            cancellationToken
    '                        )

    '                        detailsProcessed += receiptDetails

    '                        If Not isDryRun Then
    '                            receiptsUploaded += 1
    '                        End If

    '                        If receiptsProcessed Mod 100 = 0 Then

    '                            LogProgress(
    '                            "Progress: " &
    '                            receiptsProcessed.ToString("N0") &
    '                            " receipts | " &
    '                            detailsProcessed.ToString("N0") &
    '                            " details"
    '                        )

    '                        End If

    '                    Catch ex As OperationCanceledException

    '                        Throw

    '                    Catch ex As Exception

    '                        receiptErrors += 1

    '                        LogProgress(
    '                        "ERROR processing receipt UUID " &
    '                        cloudReceipt.ReceiptUUID &
    '                        ": " & ex.Message
    '                    )

    '                    End Try

    '                Next

    '            Loop

    '            '--------------------------------------------------
    '            ' 5. Final summary
    '            '--------------------------------------------------

    '            totalTimer.Stop()

    '            LogProgress("========== RECEIPTS_DET SYNC SUMMARY ==========")
    '            LogProgress("KIOSKID: " & kioskID)
    '            LogProgress("MODE: " & If(isDryRun, "DRY RUN", "ACTUAL SYNC"))

    '            LogProgress(
    '            "Cloud receipts processed: " &
    '            receiptsProcessed.ToString("N0")
    '        )

    '            LogProgress(
    '            "Receipts uploaded: " &
    '            receiptsUploaded.ToString("N0")
    '        )

    '            LogProgress(
    '            "Details processed: " &
    '            detailsProcessed.ToString("N0")
    '        )

    '            LogProgress(
    '            "Receipt errors: " &
    '            receiptErrors.ToString("N0")
    '        )

    '            LogProgress(
    '            "Elapsed seconds: " &
    '            totalTimer.Elapsed.TotalSeconds.ToString("N2")
    '        )

    '            If isDryRun Then
    '                LogProgress("DRY RUN completed.")
    '            Else
    '                LogProgress("RECEIPTS_DET synchronization finished.")
    '            End If

    '        Catch ex As OperationCanceledException

    '            totalTimer.Stop()

    '            LogProgress("RECEIPTS_DET synchronization cancelled.")

    '        Catch ex As Exception

    '            totalTimer.Stop()

    '            LogProgress("FATAL ERROR: " & ex.Message)

    '        Finally

    '            CloseCloudConn()
    '            CloseLocalConn()

    '        End Try

    '    End Sub

    Private Class CloudReceiptInfo

        Public Property ReceiptSerNo As Decimal

        Public Property ReceiptUUID As String

    End Class

    Private Function ProcessReceiptsDetReceipt(
    kioskID As String,
    cloudReceipt As CloudReceiptInfo,
    dryRun As Boolean,
    cancellationToken As CancellationToken
) As Long

        cancellationToken.ThrowIfCancellationRequested()

        Dim localReceiptSerNo As Decimal
        Dim localCount As Long

        '--------------------------------------------------
        ' 1. Find matching local receipt
        '--------------------------------------------------

        Using cmd As New OracleCommand("
        SELECT SERNO
        FROM RECEIPTS
        WHERE UUID = :UUID
          AND KIOSKID = :KIOSKID",
        LocalConn)

            cmd.BindByName = True

            cmd.Parameters.Add(
            "UUID",
            OracleDbType.Varchar2
        ).Value = cloudReceipt.ReceiptUUID

            cmd.Parameters.Add(
            "KIOSKID",
            OracleDbType.Varchar2
        ).Value = kioskID

            Dim result = cmd.ExecuteScalar()

            If result Is Nothing OrElse result Is DBNull.Value Then
                Throw New Exception("Matching local receipt not found.")
            End If

            localReceiptSerNo = Convert.ToDecimal(result)

        End Using

        cancellationToken.ThrowIfCancellationRequested()

        '--------------------------------------------------
        ' 2. Count local detail records
        '--------------------------------------------------

        Using cmd As New OracleCommand("
        SELECT COUNT(*)
        FROM RECEIPTS_DET
        WHERE RECEIPT_SERNO = :SERNO",
        LocalConn)

            cmd.BindByName = True

            cmd.Parameters.Add(
            "SERNO",
            OracleDbType.Decimal
        ).Value = localReceiptSerNo

            localCount = Convert.ToInt64(cmd.ExecuteScalar())

        End Using

        If localCount = 0 Then
            Throw New Exception("Local receipt has no detail records.")
        End If

        cancellationToken.ThrowIfCancellationRequested()

        '--------------------------------------------------
        ' 3. Validate product UUID mappings
        '--------------------------------------------------

        Using cmd As New OracleCommand("
        SELECT COUNT(*)
        FROM RECEIPTS_DET D
        WHERE D.RECEIPT_SERNO = :SERNO
          AND NOT EXISTS (
              SELECT 1
              FROM PRODUCTS P
              WHERE P.SERNO = D.PRODUCT_SERNO
                AND P.KIOSKID = :KIOSKID
                AND P.UUID IS NOT NULL
          )",
        LocalConn)

            cmd.BindByName = True

            cmd.Parameters.Add(
            "SERNO",
            OracleDbType.Decimal
        ).Value = localReceiptSerNo

            cmd.Parameters.Add(
            "KIOSKID",
            OracleDbType.Varchar2
        ).Value = kioskID

            Dim missingProducts As Long =
            Convert.ToInt64(cmd.ExecuteScalar())

            If missingProducts > 0 Then
                Throw New Exception(
                missingProducts.ToString() &
                " detail records have no matching product UUID."
            )
            End If

        End Using

        '--------------------------------------------------
        ' 4. Dry run: no modifications
        '--------------------------------------------------

        If dryRun Then
            Return localCount
        End If

        cancellationToken.ThrowIfCancellationRequested()

        '--------------------------------------------------
        ' 5. Populate local identifiers transactionally
        '--------------------------------------------------

        Using localTx As OracleTransaction = LocalConn.BeginTransaction()

            Try

                Using cmd As New OracleCommand("
                UPDATE RECEIPTS_DET D
                SET
                    D.RECEIPT_UUID = :RECEIPT_UUID,
                    D.KIOSKID = :KIOSKID,

                    D.PRODUCT_UUID = (
                        SELECT P.UUID
                        FROM PRODUCTS P
                        WHERE P.SERNO = D.PRODUCT_SERNO
                          AND P.KIOSKID = :PRODUCT_KIOSKID
                    ),

                    D.UUID = NVL(D.UUID, RAWTOHEX(SYS_GUID())),
                    D.UPDATED_AT = NVL(D.UPDATED_AT, SYSTIMESTAMP)

                WHERE D.RECEIPT_SERNO = :SERNO",
                LocalConn)

                    cmd.BindByName = True
                    cmd.Transaction = localTx

                    cmd.Parameters.Add(
                    "RECEIPT_UUID",
                    OracleDbType.Varchar2
                ).Value = cloudReceipt.ReceiptUUID

                    cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                    cmd.Parameters.Add(
                    "PRODUCT_KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                    cmd.Parameters.Add(
                    "SERNO",
                    OracleDbType.Decimal
                ).Value = localReceiptSerNo

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    If affected <> localCount Then
                        Throw New Exception(
                        "Updated detail count differs from expected count. " &
                        "Expected: " & localCount &
                        ", Updated: " & affected
                    )
                    End If

                End Using

                cancellationToken.ThrowIfCancellationRequested()

                localTx.Commit()

            Catch

                Try
                    localTx.Rollback()
                Catch
                End Try

                Throw

            End Try

        End Using

        cancellationToken.ThrowIfCancellationRequested()

        '--------------------------------------------------
        ' 6. Upload details to cloud
        '--------------------------------------------------

        UploadReceiptsDetForReceipt(
        kioskID,
        localReceiptSerNo,
        cloudReceipt,
        cancellationToken
    )

        Return localCount

    End Function

    Private Sub UploadReceiptsDetForReceipt(
    kioskID As String,
    localReceiptSerNo As Decimal,
    cloudReceipt As CloudReceiptInfo,
    cancellationToken As CancellationToken
)

        Const BATCH_SIZE As Integer = 1000

        Dim transaction As OracleTransaction = Nothing

        Try

            transaction = CloudConn.BeginTransaction()

            Using selectCmd As New OracleCommand("
            SELECT
                D.RECEIPT_SERNO,
                D.PRODUCT_SERNO,
                D.QUANTITY,
                D.CREATED_ON,
                D.AMOUNT,
                D.VAT,
                D.K_BARCODE,
                D.K_ITEM_CODE,
                D.K_ISSUE_NUMBER,
                D.K_DELIVERY_DATE,
                D.K_ITEM_NAME,
                D.RECEIPT_UUID,
                D.PRODUCT_UUID,
                D.KIOSKID,
                D.UPDATED_AT,
                D.UUID
            FROM RECEIPTS_DET D
            WHERE D.RECEIPT_SERNO = :SERNO
              AND D.KIOSKID = :KIOSKID
              AND D.RECEIPT_UUID = :RECEIPT_UUID
            ORDER BY D.UUID",
            LocalConn)

                selectCmd.BindByName = True

                selectCmd.Parameters.Add(
                "SERNO",
                OracleDbType.Decimal
            ).Value = localReceiptSerNo

                selectCmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                selectCmd.Parameters.Add(
                "RECEIPT_UUID",
                OracleDbType.Varchar2
            ).Value = cloudReceipt.ReceiptUUID

                Using reader = selectCmd.ExecuteReader()

                    Dim rows As New List(Of Object())(BATCH_SIZE)

                    While reader.Read()

                        cancellationToken.ThrowIfCancellationRequested()

                        Dim row(15) As Object

                        For i As Integer = 0 To 15

                            row(i) = If(
                            reader.IsDBNull(i),
                            DBNull.Value,
                            reader.GetValue(i)
                        )

                        Next

                        ' Cloud RECEIPT_SERNO must use cloud SERNO.
                        row(0) = cloudReceipt.ReceiptSerNo

                        rows.Add(row)

                        If rows.Count >= BATCH_SIZE Then

                            InsertReceiptsDetBatch(
                            rows,
                            transaction
                        )

                            rows.Clear()

                        End If

                    End While

                    If rows.Count > 0 Then

                        InsertReceiptsDetBatch(
                        rows,
                        transaction
                    )

                    End If

                End Using

            End Using

            cancellationToken.ThrowIfCancellationRequested()

            ' Verify cloud count before committing.
            Dim cloudCount As Long

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM RECEIPTS_DET
            WHERE KIOSKID = :KIOSKID
              AND RECEIPT_UUID = :RECEIPT_UUID",
            CloudConn)

                cmd.Transaction = transaction
                cmd.BindByName = True

                cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                cmd.Parameters.Add(
                "RECEIPT_UUID",
                OracleDbType.Varchar2
            ).Value = cloudReceipt.ReceiptUUID

                cloudCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            ' Count the local records for this receipt.
            Dim localCount As Long

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM RECEIPTS_DET
            WHERE RECEIPT_SERNO = :SERNO
              AND KIOSKID = :KIOSKID
              AND RECEIPT_UUID = :RECEIPT_UUID",
            LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "SERNO",
                OracleDbType.Decimal
            ).Value = localReceiptSerNo

                cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                cmd.Parameters.Add(
                "RECEIPT_UUID",
                OracleDbType.Varchar2
            ).Value = cloudReceipt.ReceiptUUID

                localCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            If cloudCount <> localCount Then

                Throw New Exception(
                "Detail count mismatch. Local: " &
                localCount & ", Cloud: " & cloudCount
            )

            End If

            transaction.Commit()

        Catch

            If transaction IsNot Nothing Then

                Try
                    transaction.Rollback()
                Catch
                End Try

            End If

            Throw

        Finally

            If transaction IsNot Nothing Then
                transaction.Dispose()
            End If

        End Try

    End Sub

    Private Sub InsertReceiptsDetBatch(
    rows As List(Of Object()),
    transaction As OracleTransaction
)
        LogProgress(
    "64-bit process: " &
    Environment.Is64BitProcess.ToString()
)

        If rows Is Nothing OrElse rows.Count = 0 Then Return

        If transaction Is Nothing Then
            Throw New ArgumentNullException(NameOf(transaction))
        End If

        Const sql As String =
        "INSERT INTO RECEIPTS_DET (" &
        "RECEIPT_SERNO, " &
        "PRODUCT_SERNO, " &
        "QUANTITY, " &
        "CREATED_ON, " &
        "AMOUNT, " &
        "VAT, " &
        "K_BARCODE, " &
        "K_ITEM_CODE, " &
        "K_ISSUE_NUMBER, " &
        "K_DELIVERY_DATE, " &
        "K_ITEM_NAME, " &
        "RECEIPT_UUID, " &
        "PRODUCT_UUID, " &
        "KIOSKID, " &
        "UPDATED_AT, " &
        "UUID) " &
        "VALUES (" &
        ":RECEIPT_SERNO, " &
        ":PRODUCT_SERNO, " &
        ":QUANTITY, " &
        ":CREATED_ON, " &
        ":AMOUNT, " &
        ":VAT, " &
        ":K_BARCODE, " &
        ":K_ITEM_CODE, " &
        ":K_ISSUE_NUMBER, " &
        ":K_DELIVERY_DATE, " &
        ":K_ITEM_NAME, " &
        ":RECEIPT_UUID, " &
        ":PRODUCT_UUID, " &
        ":KIOSKID, " &
        ":UPDATED_AT, " &
        ":UUID)"

        Dim names As String() = {
        "RECEIPT_SERNO",
        "PRODUCT_SERNO",
        "QUANTITY",
        "CREATED_ON",
        "AMOUNT",
        "VAT",
        "K_BARCODE",
        "K_ITEM_CODE",
        "K_ISSUE_NUMBER",
        "K_DELIVERY_DATE",
        "K_ITEM_NAME",
        "RECEIPT_UUID",
        "PRODUCT_UUID",
        "KIOSKID",
        "UPDATED_AT",
        "UUID"
    }

        Dim types As OracleDbType() = {
        OracleDbType.Decimal,
        OracleDbType.Decimal,
        OracleDbType.Int32,
        OracleDbType.TimeStamp,
        OracleDbType.Decimal,
        OracleDbType.Int32,
        OracleDbType.Char,
        OracleDbType.Char,
        OracleDbType.Char,
        OracleDbType.Char,
        OracleDbType.Varchar2,
        OracleDbType.Varchar2,
        OracleDbType.Varchar2,
        OracleDbType.Varchar2,
        OracleDbType.TimeStamp,
        OracleDbType.Varchar2
    }

        Const columnCount As Integer = 16

        ' Validate batch structure before sending to Oracle.
        For i As Integer = 0 To rows.Count - 1

            If rows(i) Is Nothing OrElse rows(i).Length <> columnCount Then

                Throw New Exception(
                "Invalid RECEIPTS_DET batch row at position " &
                i.ToString() &
                ". Expected 16 columns."
            )

            End If

        Next

        Using cmd As New OracleCommand(sql, CloudConn)

            cmd.Transaction = transaction
            cmd.BindByName = True
            cmd.ArrayBindCount = rows.Count
            cmd.CommandTimeout = 300

            For col As Integer = 0 To columnCount - 1

                Dim values(rows.Count - 1) As Object

                For r As Integer = 0 To rows.Count - 1

                    Dim value As Object = rows(r)(col)

                    values(r) =
                    If(value Is Nothing, DBNull.Value, value)

                Next

                Dim parameter As OracleParameter =
                cmd.Parameters.Add(names(col), types(col))

                parameter.Value = values

            Next

            Try

                cmd.ExecuteNonQuery()

            Catch ex As OracleException

                Throw New Exception(
                "RECEIPTS_DET Array Binding failed. " &
                "Rows: " & rows.Count.ToString() &
                ". Oracle error: " & ex.Message,
                ex
            )

            End Try

        End Using

    End Sub


    Public Class DbColumnMetadata

        Public Property Name As String
        Public Property DataType As String
        Public Property DataLength As Integer
        Public Property DataPrecision As Integer?
        Public Property DataScale As Integer?
        Public Property Nullable As Boolean
        Public Property IsVirtual As Boolean

    End Class

    Private Function GetTableMetadata(connection As OracleConnection, tableName As String) As List(Of DbColumnMetadata)

        Dim result As New List(Of DbColumnMetadata)

        Dim sql As String =
        "SELECT COLUMN_NAME, DATA_TYPE, DATA_LENGTH, " &
        "DATA_PRECISION, DATA_SCALE, NULLABLE " &
        "FROM USER_TAB_COLUMNS " &
        "WHERE TABLE_NAME = :TABLE_NAME " &
        "ORDER BY COLUMN_ID"

        Using cmd As New OracleCommand(sql, connection)

            cmd.Parameters.Add(
            "TABLE_NAME",
            OracleDbType.Varchar2).Value = tableName.ToUpperInvariant()

            Using reader As OracleDataReader = cmd.ExecuteReader()

                While reader.Read()

                    Dim column As New DbColumnMetadata With {
                    .Name = reader("COLUMN_NAME").ToString(),
                    .DataType = reader("DATA_TYPE").ToString(),
                    .DataLength = Convert.ToInt32(reader("DATA_LENGTH")),
                    .Nullable = reader("NULLABLE").ToString() = "Y",
                    .IsVirtual = False
                }

                    If Not reader.IsDBNull(reader.GetOrdinal("DATA_PRECISION")) Then
                        column.DataPrecision =
                        Convert.ToInt32(reader("DATA_PRECISION"))
                    End If

                    If Not reader.IsDBNull(reader.GetOrdinal("DATA_SCALE")) Then
                        column.DataScale =
                        Convert.ToInt32(reader("DATA_SCALE"))
                    End If

                    result.Add(column)
                End While
            End Using
        End Using
        Return result
    End Function

    Private Function GetOracleDbType(dataType As String) As OracleDbType

        Dim normalizedType As String = dataType.Trim().ToUpperInvariant()

        ' Remove precision/scale parentheses.
        normalizedType =
        System.Text.RegularExpressions.Regex.Replace(
            normalizedType,
            "\s*\(.*?\)",
            ""
        ).Trim()

        Select Case normalizedType

            Case "VARCHAR2", "VARCHAR", "CHAR"
                Return OracleDbType.Varchar2

            Case "NVARCHAR2", "NCHAR"
                Return OracleDbType.NVarchar2

            Case "NUMBER", "FLOAT", "INTEGER", "DECIMAL"
                Return OracleDbType.Decimal

            Case "DATE"
                Return OracleDbType.Date

            Case "TIMESTAMP"
                Return OracleDbType.TimeStamp

            Case "TIMESTAMP WITH TIME ZONE"
                Return OracleDbType.TimeStampTZ

            Case "TIMESTAMP WITH LOCAL TIME ZONE"
                Return OracleDbType.TimeStampLTZ

            Case "CLOB"
                Return OracleDbType.Clob

            Case "NCLOB"
                Return OracleDbType.NClob

            Case "BLOB"
                Return OracleDbType.Blob

            Case "RAW"
                Return OracleDbType.Raw

            Case "LONG"
                Return OracleDbType.Long

            Case "LONG RAW"
                Return OracleDbType.LongRaw

            Case "BINARY_FLOAT"
                Return OracleDbType.BinaryFloat

            Case "BINARY_DOUBLE"
                Return OracleDbType.BinaryDouble

            Case Else
                Throw New NotSupportedException(
                "Unsupported Oracle data type: " & dataType
            )
        End Select
    End Function

    Private Function CreateOracleParameter(column As DbColumnMetadata, value As Object) As OracleParameter

        Dim dataType As String = column.DataType.ToUpperInvariant().Trim()

        LogProgress(
        "Creating parameter: " & column.Name &
        " | TYPE: " & dataType &
        " | LENGTH: " & column.DataLength &
        " | PRECISION: " & If(column.DataPrecision.HasValue,
                              column.DataPrecision.Value.ToString(), "NULL") &
        " | SCALE: " & If(column.DataScale.HasValue,
                          column.DataScale.Value.ToString(), "NULL")
    )

        Dim oracleType As OracleDbType = GetOracleDbType(dataType)

        Dim parameter As New OracleParameter With {
        .ParameterName = column.Name,
        .OracleDbType = oracleType
        }

        If value Is Nothing OrElse value Is DBNull.Value Then
            parameter.Value = DBNull.Value
        Else
            parameter.Value = value
        End If

        ' Do not explicitly assign Precision or Scale.
        ' Oracle can infer these from the supplied value.
        '
        ' Do not assign Size unnecessarily either.
        ' This avoids invalid size values from metadata and
        ' allows ODP.NET to determine the required size.

        Return parameter

    End Function

    Private Function SyncTableToCloud(
    tableName As String,
    primaryKey As String,
    filterColumn As String,
    filterValue As String
) As Boolean

        Const BATCH_SIZE As Integer = 1000

        Dim transaction As OracleTransaction = Nothing

        Dim recordsFound As Integer = 0
        Dim recordsUpdated As Integer = 0
        Dim recordsInserted As Integer = 0
        Dim rowErrors As Integer = 0

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Try

            '==================================================
            ' 1. VALIDATE IDENTIFIERS
            '==================================================

            tableName = tableName.ToUpperInvariant()
            primaryKey = primaryKey.ToUpperInvariant()
            filterColumn = filterColumn.ToUpperInvariant()

            Dim identifierPattern As String = "^[A-Z][A-Z0-9_]*$"

            If Not System.Text.RegularExpressions.Regex.IsMatch(
            tableName, identifierPattern) Then

                Throw New Exception("Invalid table name: " & tableName)

            End If

            If Not System.Text.RegularExpressions.Regex.IsMatch(
            primaryKey, identifierPattern) Then

                Throw New Exception("Invalid primary key: " & primaryKey)

            End If

            If Not System.Text.RegularExpressions.Regex.IsMatch(
            filterColumn, identifierPattern) Then

                Throw New Exception("Invalid filter column: " & filterColumn)

            End If

            LogProgress("")
            LogProgress("========================================")
            LogProgress("STARTING BATCH SYNC: " & tableName)
            LogProgress("Filter: " & filterColumn & " = " & filterValue)
            LogProgress("Primary key: " & primaryKey)
            LogProgress("Batch size: " & BATCH_SIZE.ToString())
            LogProgress("========================================")

            '==================================================
            ' 2. READ LOCAL METADATA
            '==================================================

            LogProgress("SYNC: Loading local metadata...")

            Dim localColumns As List(Of DbColumnMetadata) =
            GetTableMetadata(LocalConn, tableName)

            If localColumns Is Nothing OrElse localColumns.Count = 0 Then
                Throw New Exception("Local table not found: " & tableName)
            End If

            Dim pkColumn As DbColumnMetadata =
            localColumns.FirstOrDefault(
                Function(c) c.Name.Equals(
                    primaryKey,
                    StringComparison.OrdinalIgnoreCase))

            If pkColumn Is Nothing Then
                Throw New Exception("Primary key not found locally: " & primaryKey)
            End If

            Dim filterMetadata As DbColumnMetadata =
            localColumns.FirstOrDefault(
                Function(c) c.Name.Equals(
                    filterColumn,
                    StringComparison.OrdinalIgnoreCase))

            If filterMetadata Is Nothing Then
                Throw New Exception("Filter column not found locally: " & filterColumn)
            End If

            '==================================================
            ' 3. READ CLOUD METADATA
            '==================================================

            LogProgress("SYNC: Loading cloud metadata...")

            Dim cloudColumns As List(Of DbColumnMetadata) =
            GetTableMetadata(CloudConn, tableName)

            If cloudColumns Is Nothing OrElse cloudColumns.Count = 0 Then
                Throw New Exception("Cloud table not found: " & tableName)
            End If

            Dim cloudColumnDictionary As New Dictionary(
            Of String, DbColumnMetadata)(
            StringComparer.OrdinalIgnoreCase)

            For Each column As DbColumnMetadata In cloudColumns

                cloudColumnDictionary(column.Name) = column

            Next

            '==================================================
            ' 4. VALIDATE PRIMARY KEY AND FILTER COLUMN
            '==================================================

            LogProgress("SYNC: Validating primary key and filter column...")

            If Not cloudColumnDictionary.ContainsKey(primaryKey) Then

                Throw New Exception(
                "Cloud table is missing the required primary key column: " &
                primaryKey)

            End If

            If Not cloudColumnDictionary.ContainsKey(filterColumn) Then

                Throw New Exception(
                "Cloud table is missing the required filter column: " &
                filterColumn)

            End If

            Dim cloudPrimaryKey As String = primaryKey
            Dim cloudFilterColumn As String = filterColumn

            Dim cloudFilterMetadata As DbColumnMetadata =
            cloudColumnDictionary(cloudFilterColumn)

            Dim cloudPkMetadata As DbColumnMetadata =
            cloudColumnDictionary(cloudPrimaryKey)

            '==================================================
            ' 5. IDENTIFY COLUMNS AVAILABLE IN BOTH DATABASES
            '==================================================

            LogProgress("SYNC: Checking local/cloud column compatibility...")

            Dim syncColumns As New List(Of DbColumnMetadata)

            Dim cloudColumnMapping As New Dictionary(
            Of String, String)(
            StringComparer.OrdinalIgnoreCase)

            For Each column As DbColumnMetadata In localColumns

                Dim localColumnName As String = column.Name.ToUpperInvariant()

                'Use the exact same column name in the cloud.
                'No automatic alias mapping is performed.

                If cloudColumnDictionary.ContainsKey(localColumnName) Then

                    syncColumns.Add(column)

                    cloudColumnMapping.Add(
                    localColumnName,
                    localColumnName)

                Else

                    LogProgress(
                    "SKIPPING LOCAL COLUMN (NOT IN CLOUD): " &
                    localColumnName)

                End If

            Next

            'Safety check: primary key and filter must be synchronized.

            If Not cloudColumnMapping.ContainsKey(primaryKey) Then

                Throw New Exception(
                "Primary key is not available for synchronization: " &
                primaryKey)

            End If

            If Not cloudColumnMapping.ContainsKey(filterColumn) Then

                Throw New Exception(
                "Filter column is not available for synchronization: " &
                filterColumn)

            End If

            LogProgress("----------------------------------------")
            LogProgress("COLUMN VALIDATION")
            LogProgress("----------------------------------------")

            LogProgress(
            "Local columns: " &
            localColumns.Count.ToString())

            LogProgress(
            "Cloud-compatible columns: " &
            syncColumns.Count.ToString())

            LogProgress(
            "Skipped local columns: " &
            (localColumns.Count - syncColumns.Count).ToString())

            LogProgress("Cloud structure validation successful.")

            '==================================================
            ' 6. READ LOCAL RECORDS
            '==================================================

            LogProgress("SYNC: Reading local records...")

            Dim columnNames As String =
            String.Join(
                ", ",
                localColumns.Select(Function(c) c.Name)
            )

            Dim selectSql As String =
            "SELECT " & columnNames &
            " FROM " & tableName &
            " WHERE " & filterColumn & " = :P_FILTER"

            Dim localData As New DataTable

            Using cmd As New OracleCommand(selectSql, LocalConn)

                cmd.BindByName = True

                Dim filterParameter As OracleParameter =
                CreateOracleParameter(filterMetadata, filterValue)

                filterParameter.ParameterName = "P_FILTER"

                cmd.Parameters.Add(filterParameter)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    localData.Load(reader)

                End Using

            End Using

            recordsFound = localData.Rows.Count

            LogProgress(
            "Local records found: " &
            recordsFound.ToString("N0"))

            If recordsFound = 0 Then

                LogProgress("No records to synchronize.")

                Return True

            End If

            '==================================================
            ' 7. LOAD EXISTING CLOUD PRIMARY KEYS
            '==================================================

            LogProgress("SYNC: Loading existing cloud primary keys...")

            Dim cloudKeys As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

            Dim cloudKeySql As String =
            "SELECT " & cloudPrimaryKey &
            " FROM " & tableName &
            " WHERE " & cloudFilterColumn & " = :P_FILTER"

            Using cmd As New OracleCommand(cloudKeySql, CloudConn)

                cmd.BindByName = True

                Dim parameter As OracleParameter =
                CreateOracleParameter(
                    cloudFilterMetadata,
                    filterValue)

                parameter.ParameterName = "P_FILTER"

                cmd.Parameters.Add(parameter)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then

                            cloudKeys.Add(
                            Convert.ToString(
                                reader.GetValue(0),
                                Globalization.CultureInfo.InvariantCulture))

                        End If

                    End While

                End Using

            End Using

            LogProgress(
            "Existing cloud records: " &
            cloudKeys.Count.ToString("N0"))

            '==================================================
            ' 8. SEPARATE INSERTS AND UPDATES
            '==================================================

            LogProgress("SYNC: Comparing records...")

            Dim rowsToInsert As New List(Of DataRow)
            Dim rowsToUpdate As New List(Of DataRow)

            For Each row As DataRow In localData.Rows

                If row.IsNull(primaryKey) Then

                    Throw New Exception(
                    "Local record contains NULL primary key.")

                End If

                Dim key As String =
                Convert.ToString(
                    row(primaryKey),
                    Globalization.CultureInfo.InvariantCulture)

                If cloudKeys.Contains(key) Then

                    rowsToUpdate.Add(row)

                Else

                    rowsToInsert.Add(row)

                End If

            Next

            LogProgress("----------------------------------------")
            LogProgress("SYNC COMPARISON")
            LogProgress("----------------------------------------")

            LogProgress(
            "Records to UPDATE: " &
            rowsToUpdate.Count.ToString("N0"))

            LogProgress(
            "Records to INSERT: " &
            rowsToInsert.Count.ToString("N0"))

            '==================================================
            ' 9. PREPARE UPDATE COLUMNS
            '==================================================

            Dim updateColumns As List(Of DbColumnMetadata) =
            syncColumns.Where(
                Function(c)

                    Return Not c.Name.Equals(
                        primaryKey,
                        StringComparison.OrdinalIgnoreCase
                    ) AndAlso
                    Not c.Name.Equals(
                        filterColumn,
                        StringComparison.OrdinalIgnoreCase
                    )

                End Function
            ).ToList()

            '==================================================
            ' 10. PREPARE SQL COMMANDS
            '==================================================

            Dim updateCommand As OracleCommand = Nothing
            Dim insertCommand As OracleCommand = Nothing

            If rowsToUpdate.Count > 0 AndAlso updateColumns.Count > 0 Then

                Dim updateAssignments As String =
                String.Join(
                    ", ",
                    updateColumns.Select(
                        Function(c)

                            Return cloudColumnMapping(c.Name) &
                                   " = :P_" & c.Name

                        End Function)
                )

                Dim updateSql As String =
                "UPDATE " & tableName &
                " SET " & updateAssignments &
                " WHERE " & cloudPrimaryKey & " = :P_PRIMARYKEY" &
                " AND " & cloudFilterColumn & " = :P_FILTER"

                updateCommand = New OracleCommand(updateSql, CloudConn)

                updateCommand.BindByName = True

                For Each column As DbColumnMetadata In updateColumns

                    Dim parameter As OracleParameter =
                    CreateOracleParameter(column, DBNull.Value)

                    parameter.ParameterName = "P_" & column.Name

                    updateCommand.Parameters.Add(parameter)

                Next

                Dim pkParameter As OracleParameter =
                CreateOracleParameter(cloudPkMetadata, DBNull.Value)

                pkParameter.ParameterName = "P_PRIMARYKEY"

                updateCommand.Parameters.Add(pkParameter)

                Dim filterParameter As OracleParameter =
                CreateOracleParameter(cloudFilterMetadata, DBNull.Value)

                filterParameter.ParameterName = "P_FILTER"

                updateCommand.Parameters.Add(filterParameter)

            End If

            '==================================================
            ' 11. PREPARE INSERT COMMAND
            '==================================================

            Dim insertColumnNames As String =
            String.Join(
                ", ",
                syncColumns.Select(
                    Function(c) cloudColumnMapping(c.Name))
            )

            Dim insertParameters As String =
            String.Join(
                ", ",
                syncColumns.Select(Function(c) ":P_" & c.Name)
            )

            Dim insertSql As String =
            "INSERT INTO " & tableName &
            " (" & insertColumnNames & ")" &
            " VALUES (" & insertParameters & ")"

            If rowsToInsert.Count > 0 Then

                insertCommand = New OracleCommand(insertSql, CloudConn)

                insertCommand.BindByName = True

                For Each column As DbColumnMetadata In syncColumns

                    Dim parameter As OracleParameter =
                    CreateOracleParameter(column, DBNull.Value)

                    parameter.ParameterName = "P_" & column.Name

                    insertCommand.Parameters.Add(parameter)

                Next

            End If

            '==================================================
            ' 12. START CLOUD TRANSACTION
            '==================================================

            LogProgress("SYNC: Starting cloud transaction...")

            transaction = CloudConn.BeginTransaction()

            If updateCommand IsNot Nothing Then
                updateCommand.Transaction = transaction
            End If

            If insertCommand IsNot Nothing Then
                insertCommand.Transaction = transaction
            End If

            '==================================================
            ' 13. BATCH UPDATE EXISTING RECORDS
            '==================================================

            If rowsToUpdate.Count > 0 AndAlso
           updateCommand IsNot Nothing Then

                LogProgress("SYNC: Starting batch UPDATE...")

                Dim processed As Integer = 0

                For startIndex As Integer = 0 To rowsToUpdate.Count - 1 Step BATCH_SIZE

                    Dim batch As List(Of DataRow) =
                    rowsToUpdate.Skip(startIndex).
                    Take(BATCH_SIZE).
                    ToList()

                    Dim batchCount As Integer = batch.Count

                    updateCommand.ArrayBindCount = batchCount

                    For Each column As DbColumnMetadata In updateColumns

                        Dim values(batchCount - 1) As Object

                        For i As Integer = 0 To batchCount - 1

                            values(i) =
                            If(batch(i).IsNull(column.Name),
                               DBNull.Value,
                               batch(i)(column.Name))

                        Next

                        updateCommand.Parameters(
                        "P_" & column.Name).Value = values

                    Next

                    Dim pkValues(batchCount - 1) As Object
                    Dim filterValues(batchCount - 1) As Object

                    For i As Integer = 0 To batchCount - 1

                        pkValues(i) = batch(i)(primaryKey)
                        filterValues(i) = filterValue

                    Next

                    updateCommand.Parameters("P_PRIMARYKEY").Value = pkValues
                    updateCommand.Parameters("P_FILTER").Value = filterValues

                    updateCommand.ExecuteNonQuery()

                    processed += batchCount
                    recordsUpdated += batchCount

                    LogProgress(
                    "UPDATE progress: " &
                    processed.ToString("N0") &
                    "/" &
                    rowsToUpdate.Count.ToString("N0"))

                Next

            End If

            '==================================================
            ' 14. BATCH INSERT MISSING RECORDS
            '==================================================

            If rowsToInsert.Count > 0 Then

                LogProgress("SYNC: Starting batch INSERT...")

                Dim processed As Integer = 0

                For startIndex As Integer = 0 To rowsToInsert.Count - 1 Step BATCH_SIZE

                    Dim batch As List(Of DataRow) =
                    rowsToInsert.Skip(startIndex).
                    Take(BATCH_SIZE).
                    ToList()

                    Dim batchCount As Integer = batch.Count

                    insertCommand.ArrayBindCount = batchCount

                    For Each column As DbColumnMetadata In syncColumns

                        Dim values(batchCount - 1) As Object

                        For i As Integer = 0 To batchCount - 1

                            values(i) =
                            If(batch(i).IsNull(column.Name),
                               DBNull.Value,
                               batch(i)(column.Name))

                        Next

                        insertCommand.Parameters(
                        "P_" & column.Name).Value = values

                    Next

                    insertCommand.ExecuteNonQuery()

                    processed += batchCount
                    recordsInserted += batchCount

                    LogProgress(
                    "INSERT progress: " &
                    processed.ToString("N0") &
                    "/" &
                    rowsToInsert.Count.ToString("N0") &
                    " | Total inserted: " &
                    recordsInserted.ToString("N0"))

                Next

            End If

            '==================================================
            ' 15. CLEAN UP COMMANDS
            '==================================================

            If updateCommand IsNot Nothing Then
                updateCommand.Dispose()
            End If

            If insertCommand IsNot Nothing Then
                insertCommand.Dispose()
            End If

            '==================================================
            ' 16. COMMIT TRANSACTION
            '==================================================

            LogProgress("SYNC: Committing cloud transaction...")

            transaction.Commit()

            LogProgress("Cloud transaction committed successfully.")

            '==================================================
            ' 17. FINAL RESULTS
            '==================================================

            totalTimer.Stop()

            LogProgress("")
            LogProgress("========================================")
            LogProgress("BATCH SYNC COMPLETED: " & tableName)
            LogProgress("========================================")

            LogProgress(
            "Local records: " &
            recordsFound.ToString("N0"))

            LogProgress(
            "Updated records: " &
            recordsUpdated.ToString("N0"))

            LogProgress(
            "Inserted records: " &
            recordsInserted.ToString("N0"))

            LogProgress(
            "Skipped local columns: " &
            (localColumns.Count - syncColumns.Count).ToString())

            LogProgress(
            "Row errors: " &
            rowErrors.ToString("N0"))

            LogProgress(
            "Total elapsed seconds: " &
            totalTimer.Elapsed.TotalSeconds.ToString("N2"))

            LogProgress("========================================")

            Return True

        Catch ex As Exception

            totalTimer.Stop()

            LogProgress("")
            LogProgress("SYNC ERROR (" & tableName & ")")
            LogProgress(ex.Message)
            LogProgress("ERROR TYPE: " & ex.GetType().FullName)
            LogProgress("STACK TRACE: " & ex.StackTrace)

            If TypeOf ex Is OracleException Then

                Dim oracleEx As OracleException =
                DirectCast(ex, OracleException)

                LogProgress(
                "ORACLE ERROR CODE: " &
                oracleEx.Number.ToString())

            End If

            If transaction IsNot Nothing Then

                Try

                    transaction.Rollback()

                    LogProgress("Cloud transaction rolled back.")

                Catch rollbackEx As Exception

                    LogProgress(
                    "ROLLBACK ERROR: " & rollbackEx.Message)

                End Try

            End If

            Return False

        Finally

            If transaction IsNot Nothing Then
                transaction.Dispose()
            End If

        End Try

    End Function

    Public Class DbColumnDefinition
        Public Property Name As String
        Public Property DataType As String
        Public Property IsNullable As Boolean = True
        Public Property DefaultValue As String = Nothing
    End Class

    Public Sub LogProgress(message As String)

        If txtBoxProgress.InvokeRequired Then
            txtBoxProgress.Invoke(New Action(Of String)(AddressOf LogProgress), message)
            Return
        End If

        txtBoxProgress.AppendText(DateTime.Now.ToString("HH:mm:ss") & " - " & message & Environment.NewLine)
        txtBoxProgress.SelectionStart = txtBoxProgress.TextLength
        txtBoxProgress.ScrollToCaret()
        Application.DoEvents()
    End Sub

    Private Function EnsureTableColumns(connection As OracleConnection, tableName As String, columns As List(Of DbColumnDefinition), databaseName As String, kioskID As String) As Boolean
        Try

            tableName = tableName.ToUpperInvariant()

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID cannot be empty.")
            End If

            Dim identifierPattern As String = "^[A-Z][A-Z0-9_]*$"

            If Not System.Text.RegularExpressions.Regex.IsMatch(tableName, identifierPattern) Then
                Throw New Exception("Invalid table name: " & tableName)
            End If

            '------------------------------------------
            ' Ensure KIOSKID is always included
            '------------------------------------------
            Dim requiredColumns As New List(Of DbColumnDefinition)(columns)

            Dim kioskColumn As DbColumnDefinition =
            requiredColumns.FirstOrDefault(
                Function(c) c.Name.Equals(
                    "KIOSKID",
                    StringComparison.OrdinalIgnoreCase))

            If kioskColumn Is Nothing Then

                requiredColumns.Add(
                New DbColumnDefinition With {
                    .Name = "KIOSKID",
                    .DataType = "VARCHAR2(32 BYTE)",
                    .IsNullable = True
                })

            End If

            '------------------------------------------
            ' Read existing columns
            '------------------------------------------
            LogProgress(databaseName & ": Checking table " & tableName)
            Dim existingColumns As List(Of DbColumnMetadata) = GetTableMetadata(connection, tableName)

            If existingColumns.Count = 0 Then
                Throw New Exception(
                "Table " & tableName &
                " does not exist in " & databaseName & ".")
            End If

            LogProgress(databaseName & ": Existing columns found: " & existingColumns.Count)
            Dim addedColumns As Integer = 0

            '------------------------------------------
            ' Check every required column
            '------------------------------------------
            For Each column As DbColumnDefinition In requiredColumns

                Dim columnName As String = column.Name.ToUpperInvariant()

                If Not System.Text.RegularExpressions.Regex.IsMatch(columnName, identifierPattern) Then
                    Throw New Exception("Invalid column name: " & columnName)
                End If

                Dim exists As Boolean =
                existingColumns.Any(
                    Function(c) c.Name.Equals(
                        columnName,
                        StringComparison.OrdinalIgnoreCase))

                LogProgress(databaseName & ": Checking " & tableName & "." & columnName & " | EXISTS=" & exists.ToString())

                '--------------------------------------
                ' KIOSKID already exists:
                ' Update its default value
                '--------------------------------------
                If columnName = "KIOSKID" AndAlso exists Then

                    Dim safeKioskID As String = kioskID.Replace("'", "''")

                    Dim alterSql As String =
                    "ALTER TABLE " & tableName &
                    " MODIFY (KIOSKID DEFAULT '" &
                    safeKioskID & "')"

                    LogProgress(databaseName & ": Updating KIOSKID default.")
                    LogProgress("SQL: " & alterSql)

                    Using cmd As New OracleCommand(alterSql, connection)
                        cmd.ExecuteNonQuery()
                    End Using

                    LogProgress(databaseName & ": KIOSKID default updated successfully.")
                    Continue For
                End If

                '--------------------------------------
                ' Column already exists
                '--------------------------------------
                If exists Then
                    LogProgress(databaseName & ": Column already exists: " & columnName)
                    Continue For
                End If

                '--------------------------------------
                ' Build ADD COLUMN SQL
                '--------------------------------------
                Dim sql As String

                If columnName = "KIOSKID" Then
                    Dim safeKioskID As String = kioskID.Replace("'", "''")
                    sql =
                    "ALTER TABLE " & tableName &
                    " ADD (KIOSKID VARCHAR2(32 BYTE)" &
                    " DEFAULT '" & safeKioskID & "')"
                Else
                    sql =
                    "ALTER TABLE " & tableName &
                    " ADD (" & columnName & " " &
                    column.DataType

                    If Not String.IsNullOrWhiteSpace(column.DefaultValue) Then
                        sql &= " DEFAULT " & column.DefaultValue
                    End If

                    If Not column.IsNullable Then
                        sql &= " NOT NULL"
                    End If

                    sql &= ")"
                End If

                '--------------------------------------
                ' Execute ALTER TABLE
                '--------------------------------------
                LogProgress(databaseName & ": Adding missing column " & tableName & "." & columnName)
                LogProgress("SQL: " & sql)

                Using cmd As New OracleCommand(sql, connection)
                    cmd.ExecuteNonQuery()
                End Using

                addedColumns += 1

                LogProgress(databaseName & ": Successfully added " & tableName & "." & columnName)
            Next

            LogProgress(databaseName & ": Schema check completed for " & tableName)
            LogProgress(databaseName & ": Columns added: " & addedColumns)
            Return True
        Catch ex As Exception
            LogProgress(databaseName & " SCHEMA ERROR (" & tableName & "): " & ex.Message)
            LogProgress("STACK TRACE: " & ex.StackTrace)
            Return False
        End Try
    End Function

    Private Function ValidateCloudColumns(tableName As String, requiredColumns As List(Of DbColumnDefinition)) As Boolean
        Try
            Dim cloudColumns As List(Of DbColumnMetadata) = GetTableMetadata(CloudConn, tableName)

            Dim existingColumns As New HashSet(Of String)(
            cloudColumns.Select(Function(c) c.Name),
            StringComparer.OrdinalIgnoreCase)

            Dim missingColumns As New List(Of String)

            For Each column In requiredColumns
                If Not existingColumns.Contains(column.Name) Then
                    missingColumns.Add(column.Name)
                End If
            Next

            If missingColumns.Count > 0 Then
                LogProgress("CLOUD: Missing columns in " & tableName & ":")

                For Each column In missingColumns
                    LogProgress("  - " & column)
                Next
                Return False
            End If

            LogProgress("CLOUD: Required columns verified for " & tableName)

            Return True
        Catch ex As Exception
            LogProgress("CLOUD VALIDATION ERROR: " & ex.Message)
            Return False
        End Try
    End Function

    Private Function ApplyUserConflictMigration(kioskID As String) As Boolean

        Dim cloudUsers As New Dictionary(Of String, HashSet(Of String))(StringComparer.OrdinalIgnoreCase)
        Dim processedUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim conflictingUsers As New List(Of String)

        Dim migratedCount As Integer = 0
        Dim errorCount As Integer = 0

        Try
            LogProgress("========== USER CONFLICT MIGRATION ==========")

            '-----------------------------------------
            ' 1. READ CLOUD USERS
            '-----------------------------------------
            LogProgress("Reading cloud USERS...")

            Using cmd As New OracleCommand("SELECT UUID, KIOSKID FROM USERS", CloudConn)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        Dim uuid As String = Convert.ToString(reader("UUID")).Trim()
                        Dim cloudKioskID As String = ""

                        If Not IsDBNull(reader("KIOSKID")) Then
                            cloudKioskID =
                            Convert.ToString(reader("KIOSKID")).Trim()
                        End If

                        If Not cloudUsers.ContainsKey(uuid) Then
                            cloudUsers.Add(uuid, New HashSet(Of String)(StringComparer.OrdinalIgnoreCase))
                        End If

                        cloudUsers(uuid).Add(cloudKioskID)
                    End While
                End Using
            End Using

            LogProgress("Cloud users loaded: " & cloudUsers.Count)

            '-----------------------------------------
            ' 2. READ LOCAL USERS
            '-----------------------------------------
            LogProgress("Reading local USERS...")

            Using cmd As New OracleCommand("SELECT UUID FROM USERS WHERE KIOSKID = :P_KIOSKID ORDER BY UUID", LocalConn)

                cmd.BindByName = True
                cmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()
                        Dim uuid As String = Convert.ToString(reader("UUID")).Trim()
                        processedUUIDs.Add(uuid)

                        If cloudUsers.ContainsKey(uuid) Then
                            If Not cloudUsers(uuid).Contains(kioskID) Then
                                conflictingUsers.Add(uuid)
                            End If
                        End If
                    End While
                End Using
            End Using

            LogProgress("Local users checked: " & processedUUIDs.Count)
            LogProgress("Conflicting users found: " & conflictingUsers.Count)

            If conflictingUsers.Count = 0 Then
                LogProgress("No user UUID conflicts found.")
                Return True
            End If

            '-----------------------------------------
            ' 3. GET USERS COLUMN NAMES
            '-----------------------------------------
            Dim usersTable As New DataTable()
            Using cmd As New OracleCommand("SELECT * FROM USERS WHERE 1 = 0", LocalConn)

                Using adapter As New OracleDataAdapter(cmd)
                    adapter.Fill(usersTable)
                End Using

            End Using

            Dim columns As New List(Of String)

            For Each col As DataColumn In usersTable.Columns
                columns.Add(col.ColumnName)
            Next

            If Not columns.Any(Function(c) c.Equals("UUID", StringComparison.OrdinalIgnoreCase)) Then
                Throw New Exception("USERS.UUID column not found.")
            End If

            '-----------------------------------------
            ' 4. PROCESS EACH CONFLICT
            '-----------------------------------------
            For Each oldUUID As String In conflictingUsers
                Dim newUUID As String = ""

                Do
                    newUUID = Guid.NewGuid().ToString("N").ToUpperInvariant()
                Loop While processedUUIDs.Contains(newUUID) OrElse cloudUsers.ContainsKey(newUUID)

                Dim transaction As OracleTransaction = Nothing

                Try
                    LogProgress("--------------------------------------------")
                    LogProgress("Migrating user: " & oldUUID)
                    LogProgress("New UUID: " & newUUID)

                    transaction = LocalConn.BeginTransaction()

                    '-----------------------------------------
                    ' 4A. LOCK ORIGINAL USER
                    '-----------------------------------------

                    Using cmd As New OracleCommand(
                    "SELECT UUID FROM USERS " &
                    "WHERE UUID = :P_UUID AND KIOSKID = :P_KIOSKID FOR UPDATE",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add("P_UUID", OracleDbType.Varchar2).Value = oldUUID
                        cmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskID

                        Dim result = cmd.ExecuteScalar()

                        If result Is Nothing OrElse result Is DBNull.Value Then
                            Throw New Exception("Original user no longer exists.")
                        End If

                    End Using

                    '-----------------------------------------
                    ' 4B. INSERT TEMPORARY USER WITH NEW UUID
                    '-----------------------------------------
                    Dim insertColumns As New List(Of String)
                    Dim selectColumns As New List(Of String)

                    For Each col As String In columns

                        insertColumns.Add(col)

                        If col.Equals("UUID", StringComparison.OrdinalIgnoreCase) Then
                            selectColumns.Add(":P_NEW_UUID")
                        Else
                            selectColumns.Add(col)
                        End If
                    Next

                    Dim insertSQL As String =
                    "INSERT INTO USERS (" &
                    String.Join(", ", insertColumns) &
                    ") SELECT " &
                    String.Join(", ", selectColumns) &
                    " FROM USERS " &
                    "WHERE UUID = :P_OLD_UUID " &
                    "AND KIOSKID = :P_KIOSKID"

                    Using cmd As New OracleCommand(insertSQL, LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add("P_NEW_UUID", OracleDbType.Varchar2).Value = newUUID
                        cmd.Parameters.Add("P_OLD_UUID", OracleDbType.Varchar2).Value = oldUUID
                        cmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskID

                        Dim affected As Integer = cmd.ExecuteNonQuery()

                        If affected <> 1 Then
                            Throw New Exception("Expected to duplicate one user. Inserted: " & affected)
                        End If
                    End Using

                    LogProgress("Temporary user created successfully.")

                    '-----------------------------------------
                    ' 4C. UPDATE DEPENDENCIES
                    '-----------------------------------------

                    Dim paymentsUpdated As Integer =
                    UpdateUserReference(
                        "PAYMENTS",
                        "CREATED_BY",
                        oldUUID,
                        newUUID,
                        transaction)

                    Dim receiptsUpdated As Integer =
                    UpdateUserReference(
                        "RECEIPTS",
                        "CREATED_BY",
                        oldUUID,
                        newUUID,
                        transaction)

                    Dim sessionsUpdated As Integer =
                    UpdateUserReference(
                        "SESSIONS",
                        "USER_ID",
                        oldUUID,
                        newUUID,
                        transaction)

                    Dim reportsUpdated As Integer =
                    UpdateUserReference(
                        "X_REPORT",
                        "USER_ID",
                        oldUUID,
                        newUUID,
                        transaction)

                    Dim usersCreatedByUpdated As Integer =
                    UpdateUserReference(
                        "USERS",
                        "CREATED_BY",
                        oldUUID,
                        newUUID,
                        transaction)

                    LogProgress("PAYMENTS updated: " & paymentsUpdated)
                    LogProgress("RECEIPTS updated: " & receiptsUpdated)
                    LogProgress("SESSIONS updated: " & sessionsUpdated)
                    LogProgress("X_REPORT updated: " & reportsUpdated)
                    LogProgress("USERS.CREATED_BY updated: " & usersCreatedByUpdated)

                    '-----------------------------------------
                    ' 4D. DELETE ORIGINAL USER
                    '-----------------------------------------

                    Using cmd As New OracleCommand(
                    "DELETE FROM USERS " &
                    "WHERE UUID = :P_OLD_UUID AND KIOSKID = :P_KIOSKID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add("P_OLD_UUID", OracleDbType.Varchar2).Value = oldUUID
                        cmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskID

                        Dim affected As Integer = cmd.ExecuteNonQuery()

                        If affected <> 1 Then
                            Throw New Exception("Expected to delete one original user. Deleted: " & affected)
                        End If
                    End Using

                    '-----------------------------------------
                    ' 4E. VERIFY OLD UUID DOES NOT EXIST
                    '-----------------------------------------

                    Dim remainingReferences As Integer = 0

                    remainingReferences += CountUserReferences("PAYMENTS", "CREATED_BY", oldUUID, transaction)
                    remainingReferences += CountUserReferences("RECEIPTS", "CREATED_BY", oldUUID, transaction)
                    remainingReferences += CountUserReferences("SESSIONS", "USER_ID", oldUUID, transaction)
                    remainingReferences += CountUserReferences("X_REPORT", "USER_ID", oldUUID, transaction)
                    remainingReferences += CountUserReferences("USERS", "CREATED_BY", oldUUID, transaction)

                    Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM USERS WHERE UUID = :P_UUID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add("P_UUID", OracleDbType.Varchar2).Value = oldUUID
                        remainingReferences += Convert.ToInt32(cmd.ExecuteScalar())
                    End Using

                    If remainingReferences <> 0 Then
                        Throw New Exception("Old UUID references remain: " & remainingReferences)
                    End If

                    '-----------------------------------------
                    ' 4F. COMMIT
                    '-----------------------------------------
                    transaction.Commit()

                    migratedCount += 1
                    processedUUIDs.Add(newUUID)

                    LogProgress("SUCCESS: User migrated.")
                    LogProgress("Old UUID: " & oldUUID)
                    LogProgress("New UUID: " & newUUID)

                Catch ex As Exception

                    errorCount += 1

                    LogProgress("ERROR migrating user: " & oldUUID)
                    LogProgress(ex.Message)

                    If transaction IsNot Nothing Then

                        Try
                            transaction.Rollback()
                        Catch rollbackEx As Exception
                            LogProgress("Rollback error: " & rollbackEx.Message)
                        End Try

                    End If
                Finally
                    If transaction IsNot Nothing Then
                        transaction.Dispose()
                    End If
                End Try
            Next

            '-----------------------------------------
            ' 5. SUMMARY
            '-----------------------------------------

            LogProgress("========== USER MIGRATION SUMMARY ==========")
            LogProgress("Conflicts found: " & conflictingUsers.Count)
            LogProgress("Successfully migrated: " & migratedCount)
            LogProgress("Failed: " & errorCount)

            Return errorCount = 0 AndAlso migratedCount = conflictingUsers.Count

        Catch ex As Exception
            LogProgress("USER MIGRATION FAILED: " & ex.Message)
            Return False
        End Try
    End Function

    Private Function UpdateUserReference(
    tableName As String,
    columnName As String,
    oldUUID As String,
    newUUID As String,
    transaction As OracleTransaction
) As Integer

        Dim allowedReferences As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase) From {
            "PAYMENTS.CREATED_BY",
            "RECEIPTS.CREATED_BY",
            "SESSIONS.USER_ID",
            "USERS.CREATED_BY",
            "X_REPORT.USER_ID"
        }

        Dim referenceName As String = tableName & "." & columnName

        If Not allowedReferences.Contains(referenceName) Then
            Throw New Exception("Invalid user reference: " & referenceName)
        End If

        Dim sql As String =
        "UPDATE " & tableName &
        " SET " & columnName & " = :P_NEW_UUID" &
        " WHERE " & columnName & " = :P_OLD_UUID"

        Using cmd As New OracleCommand(sql, LocalConn)

            cmd.Transaction = transaction
            cmd.BindByName = True

            cmd.Parameters.Add(
            "P_NEW_UUID",
            OracleDbType.Varchar2
        ).Value = newUUID

            cmd.Parameters.Add(
            "P_OLD_UUID",
            OracleDbType.Varchar2
        ).Value = oldUUID

            Return cmd.ExecuteNonQuery()

        End Using

    End Function

    Private Function CountUserReferences(
    tableName As String,
    columnName As String,
    userUUID As String,
    transaction As OracleTransaction
) As Integer

        Dim allowedReferences As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase) From {
            "PAYMENTS.CREATED_BY",
            "RECEIPTS.CREATED_BY",
            "SESSIONS.USER_ID",
            "USERS.CREATED_BY",
            "X_REPORT.USER_ID"
        }

        Dim referenceName As String = tableName & "." & columnName

        If Not allowedReferences.Contains(referenceName) Then
            Throw New Exception("Invalid user reference: " & referenceName)
        End If

        Dim sql As String =
        "SELECT COUNT(*) FROM " & tableName &
        " WHERE " & columnName & " = :P_UUID"

        Using cmd As New OracleCommand(sql, LocalConn)

            cmd.Transaction = transaction
            cmd.BindByName = True

            cmd.Parameters.Add(
            "P_UUID",
            OracleDbType.Varchar2
        ).Value = userUUID

            Return Convert.ToInt32(cmd.ExecuteScalar())

        End Using

    End Function

    Private Function CreateUserSyncParameter(
    parameterName As String,
    column As DbColumnMetadata,
    value As Object
) As OracleParameter

        Dim parameter As New OracleParameter()

        parameter.ParameterName = parameterName
        parameter.OracleDbType = GetOracleDbType(column.DataType)
        parameter.Value = If(value Is Nothing, DBNull.Value, value)

        ' VARCHAR2 / CHAR sizes
        If column.DataType.StartsWith(
        "VARCHAR2",
        StringComparison.OrdinalIgnoreCase
    ) OrElse column.DataType.StartsWith(
        "CHAR",
        StringComparison.OrdinalIgnoreCase
    ) Then

            If column.DataLength > 0 Then
                parameter.Size = column.DataLength
            End If

        End If

        ' NUMBER precision and scale
        If column.DataPrecision.HasValue AndAlso
       column.DataPrecision.Value > 0 Then

            parameter.Precision =
            CByte(Math.Min(column.DataPrecision.Value, 255))

        End If

        If column.DataScale.HasValue Then

            parameter.Scale =
            CByte(Math.Max(0, Math.Min(column.DataScale.Value, 255)))

        End If

        Return parameter

    End Function

    Private Function SyncUsersToCloud(kioskID As String) As Boolean

        Dim users As New DataTable()

        Dim inserted As Integer = 0
        Dim updated As Integer = 0
        Dim errors As Integer = 0
        Dim processed As Integer = 0

        Try

            '-----------------------------------------
            ' GET LOCAL TABLE METADATA
            '-----------------------------------------

            LogProgress("Reading local USERS column metadata...")

            Dim metadata As List(Of DbColumnMetadata) =
            GetTableMetadata(LocalConn, "USERS")

            If metadata Is Nothing OrElse metadata.Count = 0 Then
                Throw New Exception("Could not retrieve USERS column metadata.")
            End If

            Dim metadataDictionary As New Dictionary(Of String, DbColumnMetadata)(
            StringComparer.OrdinalIgnoreCase)

            For Each col As DbColumnMetadata In metadata
                metadataDictionary(col.Name) = col
            Next

            '-----------------------------------------
            ' READ LOCAL USERS
            '-----------------------------------------

            LogProgress("Reading local USERS for KIOSKID: " & kioskID)

            Using cmd As New OracleCommand(
            "SELECT * FROM USERS WHERE KIOSKID = :KIOSKID",
            LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                Using adapter As New OracleDataAdapter(cmd)
                    adapter.Fill(users)
                End Using

            End Using

            LogProgress("Local users found: " & users.Rows.Count)

            If users.Rows.Count = 0 Then
                LogProgress("No users found for this KIOSKID.")
                Return True
            End If

            '-----------------------------------------
            ' GET COLUMN NAMES
            '-----------------------------------------

            Dim columns As New List(Of String)

            For Each col As DataColumn In users.Columns

                If Not metadataDictionary.ContainsKey(col.ColumnName) Then
                    Throw New Exception(
                    "Missing metadata for column: " & col.ColumnName)
                End If

                columns.Add(col.ColumnName)

            Next

            Dim updateColumns As New List(Of String)

            For Each col As String In columns

                If Not col.Equals("UUID", StringComparison.OrdinalIgnoreCase) AndAlso
               Not col.Equals("KIOSKID", StringComparison.OrdinalIgnoreCase) Then

                    updateColumns.Add(col)

                End If

            Next

            '-----------------------------------------
            ' BUILD UPDATE SQL
            '-----------------------------------------

            Dim updateParts As New List(Of String)

            For Each col As String In updateColumns
                updateParts.Add(col & " = :" & col)
            Next

            Dim updateSQL As String =
            "UPDATE USERS SET " &
            String.Join(", ", updateParts) &
            " WHERE UUID = :UUID AND KIOSKID = :KIOSKID"

            '-----------------------------------------
            ' BUILD INSERT SQL
            '-----------------------------------------

            Dim insertColumns As String =
            String.Join(", ", columns)

            Dim insertValues As New List(Of String)

            For Each col As String In columns
                insertValues.Add(":" & col)
            Next

            Dim insertSQL As String =
            "INSERT INTO USERS (" & insertColumns & ") VALUES (" &
            String.Join(", ", insertValues) & ")"

            '-----------------------------------------
            ' CLOUD TRANSACTION
            '-----------------------------------------

            Using transaction As OracleTransaction = CloudConn.BeginTransaction()

                Try

                    Using updateCmd As New OracleCommand(updateSQL, CloudConn)

                        updateCmd.Transaction = transaction
                        updateCmd.BindByName = True

                        ' Create UPDATE parameters using actual Oracle datatypes.

                        For Each col As String In updateColumns

                            updateCmd.Parameters.Add(
                            CreateUserSyncParameter(
                                col,
                                metadataDictionary(col),
                                DBNull.Value
                            )
                        )

                        Next

                        updateCmd.Parameters.Add(
                        "UUID",
                        OracleDbType.Varchar2
                    )

                        updateCmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2
                    )

                        Using insertCmd As New OracleCommand(insertSQL, CloudConn)

                            insertCmd.Transaction = transaction
                            insertCmd.BindByName = True

                            ' Create INSERT parameters using actual Oracle datatypes.

                            For Each col As String In columns

                                insertCmd.Parameters.Add(
                                CreateUserSyncParameter(
                                    col,
                                    metadataDictionary(col),
                                    DBNull.Value
                                )
                            )

                            Next

                            '-----------------------------------------
                            ' PROCESS USERS
                            '-----------------------------------------

                            For Each row As DataRow In users.Rows

                                Try

                                    updateCmd.Parameters("UUID").Value =
                                    row("UUID")

                                    updateCmd.Parameters("KIOSKID").Value =
                                    row("KIOSKID")

                                    For Each col As String In updateColumns

                                        updateCmd.Parameters(col).Value =
                                        If(row.IsNull(col),
                                           DBNull.Value,
                                           row(col))

                                    Next

                                    Dim affected As Integer =
                                    updateCmd.ExecuteNonQuery()

                                    If affected > 0 Then

                                        updated += 1

                                    Else

                                        For Each col As String In columns

                                            insertCmd.Parameters(col).Value =
                                            If(row.IsNull(col),
                                               DBNull.Value,
                                               row(col))

                                        Next

                                        insertCmd.ExecuteNonQuery()

                                        inserted += 1

                                    End If

                                Catch ex As Exception

                                    errors += 1

                                    LogProgress(
                                    "ERROR UUID " & row("UUID").ToString() &
                                    ": " & ex.Message)

                                End Try

                                processed += 1

                                If processed Mod 50 = 0 Then

                                    LogProgress(
                                    "Processed: " & processed &
                                    " / " & users.Rows.Count)

                                End If

                            Next

                        End Using

                    End Using

                    transaction.Commit()

                Catch

                    transaction.Rollback()
                    Throw

                End Try

            End Using

            '-----------------------------------------
            ' RESULTS
            '-----------------------------------------

            LogProgress("------------------------------------")
            LogProgress("Total local users: " & users.Rows.Count)
            LogProgress("Inserted in cloud: " & inserted)
            LogProgress("Updated in cloud: " & updated)
            LogProgress("Errors: " & errors)
            LogProgress("------------------------------------")

            Return errors = 0

        Catch ex As Exception

            LogProgress("SYNC ERROR: " & ex.Message)

            Return False

        End Try

    End Function

    Private Sub CmdUsers_Click(
    ByVal sender As System.Object,
    ByVal e As System.EventArgs
) Handles cmdUsers.Click

        txtBoxProgress.Clear()

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "Users Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        If kioskID.Length <> 32 Then
            MessageBox.Show(
            "KIOSKID must contain exactly 32 characters.",
            "Invalid KIOSKID",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)
            Return
        End If

        Try

            LogProgress("========== USERS MIGRATION AND SYNCHRONIZATION ==========")

            '-----------------------------------------
            ' LOCAL CONNECTION
            '-----------------------------------------

            LogProgress("Connecting to local database...")

            If Not OpenLocalConn() Then
                Throw New Exception("Local database connection failed.")
            End If

            LogProgress("Local database connected.")

            '-----------------------------------------
            ' PREPARE LOCAL STRUCTURE
            '-----------------------------------------

            LogProgress("Checking local USERS structure...")

            If Not EnsureTableColumns(
            LocalConn,
            "USERS",
            GetUsersColumns(),
            "LOCAL",
            kioskID) Then

                Throw New Exception("Failed to prepare local USERS table.")

            End If

            '-----------------------------------------
            ' CLOUD CONNECTION
            '-----------------------------------------

            LogProgress("Connecting to cloud database...")

            If Not OpenCloudConn() Then
                Throw New Exception("Cloud database connection failed.")
            End If

            LogProgress("Cloud database connected.")

            '-----------------------------------------
            ' VALIDATE CLOUD STRUCTURE
            '-----------------------------------------

            LogProgress("Validating cloud USERS structure...")

            If Not ValidateCloudColumns(
            "USERS",
            GetUsersColumns()) Then

                Throw New Exception("Cloud USERS structure is incompatible.")

            End If

            '-----------------------------------------
            ' STEP 1: LOCAL CONFLICT MIGRATION
            '-----------------------------------------

            LogProgress("Starting local user conflict migration...")

            If Not ApplyUserConflictMigration(kioskID) Then
                Throw New Exception(
                "User conflict migration failed. Synchronization cancelled.")
            End If

            LogProgress("Local user conflicts resolved.")

            '-----------------------------------------
            ' STEP 2: SYNCHRONIZE USERS ONLY
            '-----------------------------------------

            LogProgress("Starting USERS synchronization...")

            If Not SyncUsersToCloud(kioskID) Then
                Throw New Exception("Users synchronization failed.")
            End If

            LogProgress("USERS MIGRATION AND SYNCHRONIZATION COMPLETED SUCCESSFULLY.")

        Catch ex As Exception

            LogProgress("FATAL ERROR: " & ex.Message)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub


    Private Sub FrmMain_FormClosed(ByVal sender As Object, ByVal e As System.Windows.Forms.FormClosedEventArgs) Handles Me.FormClosed
        BtnExit_Click(sender, e)
    End Sub



    Private Sub FrmMain_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim WhoAmI As String = "frmMain.FrmMain_Load"

        InitializeConnections()
        OpenLocalConn()
        OpenCloudConn()




    End Sub

    Private Sub DgvMessages_CellMouseDown(ByVal sender As Object, ByVal e As System.Windows.Forms.DataGridViewCellMouseEventArgs)
        If e.RowIndex <> -1 And e.ColumnIndex <> -1 Then
            If e.Button = MouseButtons.Right Then
                Dim clickCell As DataGridViewCell = sender.Rows(e.RowIndex).Cells(e.ColumnIndex)
                clickCell.Selected = True
            End If
        End If
    End Sub

    Private Sub DgvExpiry_CellMouseDown(ByVal sender As Object, ByVal e As System.Windows.Forms.DataGridViewCellMouseEventArgs)
        If e.RowIndex <> -1 And e.ColumnIndex <> -1 Then
            If e.Button = MouseButtons.Right Then
                Dim clickCell As DataGridViewCell = sender.Rows(e.RowIndex).Cells(e.ColumnIndex)
                clickCell.Selected = True
            End If
        End If
    End Sub

    Private Sub btnCategories_Click(sender As Object, e As EventArgs) Handles btnCategories.Click

        Dim kioskID As String = InputBox(
        "Enter the KIOSKID to process:",
        "Category Migration"
    ).Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            Return
        End If

        If kioskID.Length <> 32 Then
            MessageBox.Show(
            "KIOSKID must contain exactly 32 characters.",
            "Invalid KIOSKID",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning
        )
            Return
        End If

        Dim answer As DialogResult = MessageBox.Show(
        "Choose the operation:" & Environment.NewLine & Environment.NewLine &
        "YES = Dry Run (no changes will be made)" & Environment.NewLine &
        "NO = Actual execution" & Environment.NewLine &
        "CANCEL = Exit",
        "Category Migration",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Question
    )

        If answer = DialogResult.Cancel Then
            Return
        End If

        Dim dryRun As Boolean = (answer = DialogResult.Yes)

        If Not OpenLocalConn() Then
            MessageBox.Show(
            "Cannot connect to local Oracle.",
            "Connection Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        )
            Return
        End If

        If Not OpenCloudConn() Then
            CloseLocalConn()

            MessageBox.Show(
            "Cannot connect to cloud Oracle.",
            "Connection Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        )
            Return
        End If

        Try

            Dim result As Boolean =
            FixCategoryConflictsAndSyncToCloud(kioskID, dryRun)

            If result Then

                If dryRun Then
                    MessageBox.Show(
                    "Category Dry Run completed successfully." &
                    Environment.NewLine &
                    "No changes were made.",
                    "Dry Run Completed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                )
                Else
                    MessageBox.Show(
                    "Category migration and synchronization completed successfully.",
                    "Completed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                )
                End If

            Else

                MessageBox.Show(
                "Category migration/synchronization failed." &
                Environment.NewLine &
                "Check the progress log for details.",
                "Operation Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            )

            End If

        Catch ex As Exception

            LogProgress("CATEGORY OPERATION ERROR: " & ex.Message)

            MessageBox.Show(
            ex.Message,
            "Category Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        )

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Function ApplyCategoryConflictMigration(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Try

            LogProgress("")
            LogProgress("--------------------------------------------")
            LogProgress("CATEGORY UUID CONFLICT ANALYSIS")
            LogProgress("--------------------------------------------")

            Dim localUUIDs As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase
        )

            Dim cloudUUIDs As New Dictionary(Of String, HashSet(Of String))(
            StringComparer.OrdinalIgnoreCase
        )

            ' -------------------------------------------------
            ' Read cloud categories
            ' -------------------------------------------------

            Using cmd As New OracleCommand(
            "SELECT UUID, KIOSKID FROM CATEGORIES",
            CloudConn)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If reader.IsDBNull(0) Then Continue While

                        Dim uuid As String = reader.GetString(0).Trim()

                        Dim cloudKiosk As String = ""

                        If Not reader.IsDBNull(1) Then
                            cloudKiosk = reader.GetString(1).Trim()
                        End If

                        If Not cloudUUIDs.ContainsKey(uuid) Then

                            cloudUUIDs.Add(
                            uuid,
                            New HashSet(Of String)(
                                StringComparer.OrdinalIgnoreCase
                            )
                        )

                        End If

                        cloudUUIDs(uuid).Add(cloudKiosk)

                    End While

                End Using

            End Using

            LogProgress(
            "Cloud category UUIDs loaded: " & cloudUUIDs.Count.ToString()
        )

            ' -------------------------------------------------
            ' Read local categories for selected kiosk
            ' -------------------------------------------------

            Dim hasKioskColumn As Boolean =
            CategoryColumnExists(LocalConn, "CATEGORIES", "KIOSKID")

            Dim localCategories As New List(Of String)

            Dim localSQL As String

            If hasKioskColumn Then

                localSQL =
                "SELECT UUID FROM CATEGORIES " &
                "WHERE KIOSKID = :P_KIOSKID"

            Else

                localSQL =
                "SELECT UUID FROM CATEGORIES"

            End If

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True

                If hasKioskColumn Then

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2,
                    kioskID,
                    ParameterDirection.Input
                )

                End If

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If reader.IsDBNull(0) Then Continue While

                        localCategories.Add(reader.GetString(0).Trim())

                    End While

                End Using

            End Using

            For Each uuid As String In localCategories
                localUUIDs.Add(uuid)
            Next

            LogProgress(
            "Local categories loaded: " & localCategories.Count.ToString()
        )

            ' -------------------------------------------------
            ' Identify conflicts
            ' -------------------------------------------------

            Dim conflicts As New List(Of String)

            For Each localUUID As String In localCategories

                If Not cloudUUIDs.ContainsKey(localUUID) Then
                    Continue For
                End If

                Dim belongsToSelectedKiosk As Boolean = False

                For Each cloudKiosk As String In cloudUUIDs(localUUID)

                    If String.Equals(
                    cloudKiosk,
                    kioskID,
                    StringComparison.OrdinalIgnoreCase) Then

                        belongsToSelectedKiosk = True
                        Exit For

                    End If

                Next

                If Not belongsToSelectedKiosk Then
                    conflicts.Add(localUUID)
                End If

            Next

            LogProgress(
            "UUID conflicts found: " & conflicts.Count.ToString()
        )

            If conflicts.Count = 0 Then

                LogProgress("No category UUID conflicts found.")

                Return True

            End If

            ' -------------------------------------------------
            ' Process conflicts
            ' -------------------------------------------------

            Dim conflictNumber As Integer = 0

            For Each oldUUID As String In conflicts

                conflictNumber += 1

                LogProgress("")
                LogProgress(
                "Conflict " & conflictNumber.ToString() &
                " / " & conflicts.Count.ToString()
            )

                LogProgress("Existing UUID: " & oldUUID)

                Dim linkedProducts As New List(Of Decimal)

                Using cmd As New OracleCommand(
                "SELECT SERNO " &
                "FROM PRODUCTS " &
                "WHERE CATEGORY_ID = :P_UUID " &
                "ORDER BY SERNO",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_UUID",
                    OracleDbType.Varchar2,
                    oldUUID,
                    ParameterDirection.Input
                )

                    Using reader As OracleDataReader = cmd.ExecuteReader()

                        While reader.Read()

                            If Not reader.IsDBNull(0) Then
                                linkedProducts.Add(
                                Convert.ToDecimal(reader.GetValue(0))
                            )
                            End If

                        End While

                    End Using

                End Using

                LogProgress(
                "Linked products: " & linkedProducts.Count.ToString()
            )

                Dim newUUID As String =
                GenerateUniqueCategoryUUID(localUUIDs, cloudUUIDs)

                LogProgress("Proposed new UUID: " & newUUID)

                If dryRun Then

                    LogProgress(
                    "DRY RUN: Category UUID would be changed."
                )

                    LogProgress(
                    "DRY RUN: " & linkedProducts.Count.ToString() &
                    " product references would be updated."
                )

                    localUUIDs.Add(newUUID)

                    Continue For

                End If

                ' -------------------------------------------------
                ' Actual migration: transaction per category
                ' -------------------------------------------------

                Using transaction As OracleTransaction =
                LocalConn.BeginTransaction()

                    Try

                        ' Lock the category row.

                        Using cmd As New OracleCommand(
                        "SELECT UUID " &
                        "FROM CATEGORIES " &
                        "WHERE UUID = :P_UUID " &
                        "AND KIOSKID = :P_KIOSKID " &
                        "FOR UPDATE",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_UUID",
                            OracleDbType.Varchar2,
                            oldUUID,
                            ParameterDirection.Input
                        )

                            cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2,
                            kioskID,
                            ParameterDirection.Input
                        )

                            Dim lockedUUID As Object = cmd.ExecuteScalar()

                            If lockedUUID Is Nothing OrElse
                           lockedUUID Is DBNull.Value Then

                                Throw New Exception(
                                "Category no longer exists for selected kiosk: " &
                                oldUUID
                            )

                            End If

                        End Using

                        ' Lock linked product rows and read their SERNO values.

                        linkedProducts.Clear()

                        Using cmd As New OracleCommand(
                        "SELECT SERNO " &
                        "FROM PRODUCTS " &
                        "WHERE CATEGORY_ID = :P_UUID " &
                        "ORDER BY SERNO " &
                        "FOR UPDATE",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_UUID",
                            OracleDbType.Varchar2,
                            oldUUID,
                            ParameterDirection.Input
                        )

                            Using reader As OracleDataReader = cmd.ExecuteReader()

                                While reader.Read()

                                    If Not reader.IsDBNull(0) Then

                                        linkedProducts.Add(
                                        Convert.ToDecimal(reader.GetValue(0))
                                    )

                                    End If

                                End While

                            End Using

                        End Using

                        ' Temporarily remove product references.

                        Using cmd As New OracleCommand(
                        "UPDATE PRODUCTS " &
                        "SET CATEGORY_ID = NULL " &
                        "WHERE CATEGORY_ID = :P_UUID",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_UUID",
                            OracleDbType.Varchar2,
                            oldUUID,
                            ParameterDirection.Input
                        )

                            Dim affected As Integer = cmd.ExecuteNonQuery()

                            LogProgress(
                            "Temporarily detached product references: " &
                            affected.ToString()
                        )

                        End Using

                        ' Change category UUID.

                        Using cmd As New OracleCommand(
                        "UPDATE CATEGORIES " &
                        "SET UUID = :P_NEW_UUID, " &
                        "UPDATED_AT = CURRENT_TIMESTAMP " &
                        "WHERE UUID = :P_OLD_UUID " &
                        "AND KIOSKID = :P_KIOSKID",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_NEW_UUID",
                            OracleDbType.Varchar2,
                            newUUID,
                            ParameterDirection.Input
                        )

                            cmd.Parameters.Add(
                            "P_OLD_UUID",
                            OracleDbType.Varchar2,
                            oldUUID,
                            ParameterDirection.Input
                        )

                            cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2,
                            kioskID,
                            ParameterDirection.Input
                        )

                            Dim affected As Integer = cmd.ExecuteNonQuery()

                            If affected <> 1 Then

                                Throw New Exception(
                                "Could not update category UUID: " & oldUUID
                            )

                            End If

                        End Using

                        ' Restore product references in batches of 900.

                        Const batchSize As Integer = 900

                        For startIndex As Integer = 0 To linkedProducts.Count - 1 Step batchSize

                            Dim batch As List(Of Decimal) =
                            linkedProducts.Skip(startIndex).
                            Take(batchSize).
                            ToList()

                            Dim parameterNames As New List(Of String)

                            Using cmd As New OracleCommand()

                                cmd.Connection = LocalConn
                                cmd.Transaction = transaction
                                cmd.BindByName = True

                                cmd.Parameters.Add(
                                "P_NEW_UUID",
                                OracleDbType.Varchar2,
                                newUUID,
                                ParameterDirection.Input
                            )

                                For i As Integer = 0 To batch.Count - 1

                                    Dim parameterName As String =
                                    "P_SERNO" & i.ToString()

                                    parameterNames.Add(":" & parameterName)

                                    cmd.Parameters.Add(
                                    parameterName,
                                    OracleDbType.Decimal,
                                    batch(i),
                                    ParameterDirection.Input
                                )

                                Next

                                cmd.CommandText =
                                "UPDATE PRODUCTS " &
                                "SET CATEGORY_ID = :P_NEW_UUID " &
                                "WHERE SERNO IN (" &
                                String.Join(",", parameterNames) & ")"

                                Dim affected As Integer = cmd.ExecuteNonQuery()

                                LogProgress(
                                "Restored product references: " &
                                affected.ToString()
                            )

                            End Using

                        Next

                        ' Verify no old references remain.

                        Using cmd As New OracleCommand(
                        "SELECT COUNT(*) " &
                        "FROM PRODUCTS " &
                        "WHERE CATEGORY_ID = :P_UUID",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_UUID",
                            OracleDbType.Varchar2,
                            oldUUID,
                            ParameterDirection.Input
                        )

                            Dim remaining As Integer =
                            Convert.ToInt32(cmd.ExecuteScalar())

                            If remaining > 0 Then

                                Throw New Exception(
                                "Verification failed. " &
                                remaining.ToString() &
                                " products still reference the old UUID."
                            )

                            End If

                        End Using

                        transaction.Commit()

                        LogProgress(
                        "Category migrated successfully: " &
                        oldUUID & " -> " & newUUID
                    )

                        localUUIDs.Add(newUUID)

                        If cloudUUIDs.ContainsKey(oldUUID) Then
                            ' Keep the original cloud UUID in the dictionary:
                            ' it belongs to another kiosk and must not be changed.
                        End If

                    Catch

                        Try
                            transaction.Rollback()
                        Catch
                        End Try

                        Throw

                    End Try

                End Using

            Next

            LogProgress("")
            LogProgress("Category conflict processing completed.")

            Return True

        Catch ex As Exception

            LogProgress("CATEGORY CONFLICT ERROR: " & ex.Message)

            Return False

        End Try

    End Function

    Private Function GenerateUniqueCategoryUUID(localUUIDs As HashSet(Of String), cloudUUIDs As Dictionary(Of String, HashSet(Of String))) As String
        Dim newUUID As String
        Do
            newUUID = Guid.NewGuid().ToString("N").ToUpperInvariant()
        Loop While localUUIDs.Contains(newUUID) OrElse cloudUUIDs.ContainsKey(newUUID)
        Return newUUID
    End Function

    Private Function FixCategoryConflictsAndSyncToCloud(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Try

            LogProgress("")
            LogProgress("================================================")
            LogProgress("CATEGORY CONFLICT MIGRATION AND CLOUD SYNC")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("MODE: " & If(dryRun, "DRY RUN", "ACTUAL"))
            LogProgress("================================================")

            ' -------------------------------------------------
            ' STEP 1: Check local schema
            ' -------------------------------------------------

            LogProgress("")
            LogProgress("STEP 1: Checking LOCAL CATEGORIES structure...")

            If dryRun Then

                If Not CategoryColumnExists(
                LocalConn,
                "CATEGORIES",
                "UUID") Then

                    LogProgress("ERROR: LOCAL CATEGORIES.UUID does not exist.")
                    Return False

                End If

                If Not CategoryColumnExists(
                LocalConn,
                "CATEGORIES",
                "KIOSKID") Then

                    LogProgress(
                    "DRY RUN: KIOSKID column does not exist locally. " &
                    "All existing local categories will be treated as belonging " &
                    "to the selected kiosk."
                )

                End If

                If Not CategoryColumnExists(
                LocalConn,
                "CATEGORIES",
                "UPDATED_AT") Then

                    LogProgress(
                    "DRY RUN: UPDATED_AT column would need to be added."
                )

                End If

                If Not CategoryColumnExists(
                LocalConn,
                "CATEGORIES",
                "ISDELETED") Then

                    LogProgress(
                    "DRY RUN: ISDELETED column would need to be added."
                )

                End If

            Else

                If Not EnsureTableColumns(
                LocalConn,
                "CATEGORIES",
                GetCategoriesColumns(),
                "LOCAL",
                kioskID) Then

                    Throw New Exception(
                    "Could not prepare LOCAL CATEGORIES structure."
                )

                End If

                LogProgress("LOCAL CATEGORIES structure prepared.")

            End If

            ' -------------------------------------------------
            ' STEP 2: Validate cloud schema
            ' -------------------------------------------------

            LogProgress("")
            LogProgress("STEP 2: Validating CLOUD CATEGORIES structure...")

            If Not ValidateCloudColumns(
            "CATEGORIES",
            GetCategoriesColumns()) Then

                Throw New Exception(
                "CLOUD CATEGORIES structure is incompatible."
            )

            End If

            LogProgress("CLOUD CATEGORIES structure validated.")

            ' -------------------------------------------------
            ' STEP 3: Check local kiosk ownership
            ' -------------------------------------------------

            LogProgress("")
            LogProgress("STEP 3: Checking local category ownership...")

            Dim hasKioskColumn As Boolean =
            CategoryColumnExists(LocalConn, "CATEGORIES", "KIOSKID")

            Dim nullKioskCount As Integer = 0

            If hasKioskColumn Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM CATEGORIES " &
                "WHERE KIOSKID IS NOT NULL " &
                "AND KIOSKID <> :P_KIOSKID",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2,
                    kioskID,
                    ParameterDirection.Input
                )

                    Dim foreignCount As Integer =
                    Convert.ToInt32(cmd.ExecuteScalar())

                    If foreignCount > 0 Then

                        LogProgress(
                        "ERROR: Found " & foreignCount.ToString() &
                        " categories belonging to another KIOSKID."
                    )

                        LogProgress(
                        "Migration stopped to protect other kiosk data."
                    )

                        Return False

                    End If

                End Using

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM CATEGORIES " &
                "WHERE KIOSKID IS NULL",
                LocalConn)

                    nullKioskCount = Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            End If

            LogProgress(
            "Categories with NULL KIOSKID: " & nullKioskCount.ToString()
        )

            If dryRun Then

                LogProgress(
                "DRY RUN: " & nullKioskCount.ToString() &
                " categories would receive the selected KIOSKID."
            )

            Else

                If nullKioskCount > 0 Then

                    Using cmd As New OracleCommand(
                    "UPDATE CATEGORIES " &
                    "SET KIOSKID = :P_KIOSKID " &
                    "WHERE KIOSKID IS NULL",
                    LocalConn)

                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2,
                        kioskID,
                        ParameterDirection.Input
                    )

                        Dim affected As Integer = cmd.ExecuteNonQuery()

                        LogProgress(
                        "Assigned KIOSKID to " & affected.ToString() &
                        " local categories."
                    )

                    End Using

                End If

                Using cmd As New OracleCommand(
                "UPDATE CATEGORIES " &
                "SET UPDATED_AT = CURRENT_TIMESTAMP " &
                "WHERE KIOSKID = :P_KIOSKID " &
                "AND UPDATED_AT IS NULL",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2,
                    kioskID,
                    ParameterDirection.Input
                )

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress(
                    "Initialized UPDATED_AT for " &
                    affected.ToString() & " categories."
                )

                End Using

                Using cmd As New OracleCommand(
                "UPDATE CATEGORIES " &
                "SET ISDELETED = 0 " &
                "WHERE KIOSKID = :P_KIOSKID " &
                "AND ISDELETED IS NULL",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2,
                    kioskID,
                    ParameterDirection.Input
                )

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress(
                    "Initialized ISDELETED for " &
                    affected.ToString() & " categories."
                )

                End Using

                LocalConn.Commit()

            End If

            ' -------------------------------------------------
            ' STEP 4: Analyze category conflicts
            ' -------------------------------------------------

            LogProgress("")
            LogProgress("STEP 4: Analyzing category UUID conflicts...")

            If Not ApplyCategoryConflictMigration(kioskID, dryRun) Then

                Throw New Exception(
                "Category conflict migration failed."
            )

            End If

            ' -------------------------------------------------
            ' STEP 5: Synchronize categories
            ' -------------------------------------------------

            LogProgress("")
            LogProgress("STEP 5: Category synchronization...")

            If Not SyncCategories(kioskID, dryRun) Then

                Throw New Exception(
                "Category synchronization failed."
            )

            End If

            LogProgress("")
            LogProgress("================================================")

            If dryRun Then
                LogProgress("CATEGORY DRY RUN COMPLETED.")
                LogProgress("NO DATA OR SCHEMA CHANGES WERE MADE.")
            Else
                LogProgress("CATEGORY MIGRATION AND SYNC COMPLETED.")
            End If

            LogProgress("================================================")

            Return True

        Catch ex As Exception

            LogProgress("")
            LogProgress("CATEGORY MIGRATION FAILED.")
            LogProgress(ex.Message)
            LogProgress(ex.StackTrace)

            Return False

        End Try

    End Function

    Private Function CategoryColumnExists(
    connection As OracleConnection,
    tableName As String,
    columnName As String
) As Boolean

        Using cmd As New OracleCommand(
        "SELECT COUNT(*) " &
        "FROM USER_TAB_COLUMNS " &
        "WHERE TABLE_NAME = :P_TABLE_NAME " &
        "AND COLUMN_NAME = :P_COLUMN_NAME",
        connection)

            cmd.BindByName = True

            cmd.Parameters.Add(
            "P_TABLE_NAME",
            OracleDbType.Varchar2,
            tableName.ToUpperInvariant(),
            ParameterDirection.Input
        )

            cmd.Parameters.Add(
            "P_COLUMN_NAME",
            OracleDbType.Varchar2,
            columnName.ToUpperInvariant(),
            ParameterDirection.Input
        )

            Return Convert.ToInt32(cmd.ExecuteScalar()) > 0

        End Using

    End Function

    Private Function DryRunCategoryConflicts(kioskID As String) As Boolean

        Try

            LogProgress("========================================")
            LogProgress("CATEGORY CONFLICT MIGRATION - DRY RUN")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("========================================")

            '==================================================
            ' 1. READ CLOUD CATEGORY UUIDs AND KIOSKIDs
            '==================================================

            LogProgress("Reading cloud categories...")

            ' One UUID may exist under multiple kiosks.
            Dim cloudCategories As New Dictionary(
            Of String, HashSet(Of String))(
            StringComparer.OrdinalIgnoreCase)

            Dim cloudSql As String =
            "SELECT UUID, KIOSKID FROM CATEGORIES"

            Using cmd As New OracleCommand(cloudSql, CloudConn)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If reader.IsDBNull(0) Then Continue While

                        Dim uuid As String =
                        reader("UUID").ToString()

                        Dim cloudKioskID As String =
                        If(reader.IsDBNull(1),
                           "",
                           reader("KIOSKID").ToString())

                        If Not cloudCategories.ContainsKey(uuid) Then

                            cloudCategories.Add(
                            uuid,
                            New HashSet(Of String)(
                                StringComparer.OrdinalIgnoreCase))

                        End If

                        cloudCategories(uuid).Add(cloudKioskID)

                    End While

                End Using

            End Using

            LogProgress(
            "Cloud UUIDs found: " & cloudCategories.Count)


            '==================================================
            ' 2. READ LOCAL CATEGORIES FOR THIS KIOSK
            '==================================================

            LogProgress("Reading local categories...")

            Dim localCategories As New DataTable

            Dim localSql As String =
            "SELECT UUID, DESCRIPTION, VAT, KIOSKID, " &
            "UPDATED_AT, ISDELETED " &
            "FROM CATEGORIES " &
            "WHERE KIOSKID = :P_KIOSKID"

            Using cmd As New OracleCommand(localSql, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "P_KIOSKID",
                OracleDbType.Varchar2).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()
                    localCategories.Load(reader)
                End Using

            End Using

            LogProgress(
            "Local categories found: " &
            localCategories.Rows.Count)


            '==================================================
            ' 3. IDENTIFY CONFLICTING CATEGORIES
            '==================================================

            Dim conflictCount As Integer = 0
            Dim totalLinkedProducts As Integer = 0

            Dim processedUUIDs As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

            For Each category As DataRow In localCategories.Rows

                Dim oldUUID As String =
                If(category.IsNull("UUID"),
                   "",
                   category("UUID").ToString())

                If String.IsNullOrWhiteSpace(oldUUID) Then
                    LogProgress("WARNING: Category has NULL UUID.")
                    Continue For
                End If

                If Not processedUUIDs.Add(oldUUID) Then
                    LogProgress(
                    "WARNING: Duplicate local UUID: " & oldUUID)
                    Continue For
                End If

                Dim description As String =
                If(category.IsNull("DESCRIPTION"),
                   "",
                   category("DESCRIPTION").ToString())

                Dim vat As String =
                If(category.IsNull("VAT"),
                   "",
                   category("VAT").ToString())

                Dim localKiosk As String =
                If(category.IsNull("KIOSKID"),
                   "",
                   category("KIOSKID").ToString())

                ' UUID does not exist in cloud:
                ' This is a normal insertion, not a conflict.
                If Not cloudCategories.ContainsKey(oldUUID) Then
                    Continue For
                End If

                ' UUID already exists under this kiosk:
                ' This is not a conflict.
                If cloudCategories(oldUUID).Contains(localKiosk) Then
                    Continue For
                End If

                ' UUID exists under another kiosk.
                conflictCount += 1

                Dim newUUID As String =
                Guid.NewGuid().ToString("N").ToUpperInvariant()

                LogProgress("")
                LogProgress("----------------------------------------")
                LogProgress("CONFLICT #" & conflictCount)
                LogProgress("DESCRIPTION: " & description)
                LogProgress("VAT: " & vat)
                LogProgress("OLD UUID: " & oldUUID)
                LogProgress("LOCAL KIOSKID: " & localKiosk)
                LogProgress(
                "CLOUD KIOSKID(S): " &
                String.Join(", ", cloudCategories(oldUUID)))
                LogProgress("PROPOSED NEW UUID: " & newUUID)


                '==================================================
                ' 4. FIND LINKED LOCAL PRODUCTS
                '==================================================

                LogProgress("Finding linked products...")

                Dim productSernos As New List(Of String)

                Dim productSql As String =
                "SELECT SERNO " &
                "FROM PRODUCTS " &
                "WHERE CATEGORY_ID = :P_CATEGORY_ID " &
                "ORDER BY SERNO"

                Using productCmd As New OracleCommand(
                productSql, LocalConn)

                    productCmd.BindByName = True

                    productCmd.Parameters.Add(
                    "P_CATEGORY_ID",
                    OracleDbType.Varchar2).Value = oldUUID

                    Using reader As OracleDataReader =
                    productCmd.ExecuteReader()

                        While reader.Read()

                            If Not reader.IsDBNull(0) Then
                                productSernos.Add(
                                reader("SERNO").ToString())
                            End If

                        End While

                    End Using

                End Using

                totalLinkedProducts += productSernos.Count

                LogProgress(
                "LINKED PRODUCTS: " & productSernos.Count)

                If productSernos.Count > 0 Then

                    LogProgress("PRODUCT SERNO LIST:")

                    For Each serno As String In productSernos

                        LogProgress("  SERNO: " & serno)

                    Next

                Else

                    LogProgress("No linked products found.")

                End If


                '==================================================
                ' 5. PROPOSED MIGRATION
                '==================================================

                LogProgress("PROPOSED MIGRATION:")
                LogProgress("  1. Temporarily set CATEGORY_ID = NULL")
                LogProgress("  2. Change category UUID to " & newUUID)
                LogProgress("  3. Restore linked products using new UUID")

                LogProgress("----------------------------------------")

            Next


            '==================================================
            ' 6. FINAL SUMMARY
            '==================================================

            LogProgress("")
            LogProgress("========================================")
            LogProgress("CATEGORY CONFLICT DRY RUN COMPLETED")
            LogProgress("========================================")

            LogProgress(
            "Local categories checked: " &
            localCategories.Rows.Count)

            LogProgress(
            "Conflicting categories: " &
            conflictCount)

            LogProgress(
            "Total linked products: " &
            totalLinkedProducts)

            LogProgress("========================================")
            LogProgress("NO DATABASE RECORDS WERE MODIFIED.")
            LogProgress("NO UUIDs WERE CHANGED.")
            LogProgress("NO PRODUCTS WERE UPDATED.")
            LogProgress("========================================")

            Return True

        Catch ex As Exception

            LogProgress(
            "CATEGORY CONFLICT DRY RUN ERROR: " &
            ex.Message)

            LogProgress("STACK TRACE: " & ex.StackTrace)

            Return False

        End Try

    End Function


    Private Sub BtnSyncSuppliers_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnSyncSuppliers.Click
        Try

            '-----------------------------------------
            ' PROMPT FOR KIOSKID
            '-----------------------------------------

            Dim kioskID As String =
                InputBox(
                    "Enter the KIOSKID to synchronize:",
                    "SUPPLIERS Synchronization"
                ).Trim()

            If String.IsNullOrWhiteSpace(kioskID) Then Return

            '-----------------------------------------
            ' DRY RUN / ACTUAL
            '-----------------------------------------

            Dim result As DialogResult =
                MessageBox.Show(
                    "Do you want to perform a Dry Run?" &
                    vbCrLf & vbCrLf &
                    "YES = Dry Run (no database changes)" &
                    vbCrLf &
                    "NO = Actual synchronization",
                    "SUPPLIERS Synchronization",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question)

            If result = DialogResult.Cancel Then Return

            Dim dryRun As Boolean = (result = DialogResult.Yes)

            '-----------------------------------------
            ' OPEN CONNECTIONS
            '-----------------------------------------

            If Not OpenLocalConn() Then Return

            If Not OpenCloudConn() Then
                CloseLocalConn()
                Return
            End If

            Try

                Dim success As Boolean =
                    SyncSuppliers(kioskID, dryRun)

                If success Then

                    MessageBox.Show(
                        If(dryRun,
                           "SUPPLIERS dry run completed.",
                           "SUPPLIERS synchronization completed."),
                        "SUPPLIERS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                Else

                    MessageBox.Show(
                        "SUPPLIERS synchronization failed. Check the log.",
                        "SUPPLIERS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error)

                End If

            Finally

                CloseCloudConn()
                CloseLocalConn()

            End Try

        Catch ex As Exception

            LogProgress("SUPPLIERS button error: " & ex.Message)

        End Try

    End Sub

    Private Sub BtnProducts_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnSyncProducts.Click
        Try

            '-----------------------------------------
            ' 1. PROMPT FOR KIOSKID
            '-----------------------------------------

            Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "BTN_POS Synchronization",
            "").Trim()

            If String.IsNullOrWhiteSpace(kioskID) Then
                Return
            End If

            '-----------------------------------------
            ' 2. SELECT DRY RUN / ACTUAL
            '-----------------------------------------

            Dim result As DialogResult =
                MessageBox.Show(
                    "Do you want to perform a Dry Run?" &
                    vbCrLf & vbCrLf &
                    "YES = Dry Run (no database changes)" &
                    vbCrLf &
                    "NO = Actual synchronization",
                    "PRODUCTS Synchronization",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question)

            If result = DialogResult.Cancel Then Return

            Dim dryRun As Boolean = (result = DialogResult.Yes)

            '-----------------------------------------
            ' 3. OPEN DATABASE CONNECTIONS
            '-----------------------------------------

            If Not OpenLocalConn() Then Return

            If Not OpenCloudConn() Then
                CloseLocalConn()
                Return
            End If

            Try

                '-----------------------------------------
                ' 4. EXECUTE SYNCHRONIZATION
                '-----------------------------------------

                Dim success As Boolean =
                    SyncProducts(kioskID, dryRun)

                If success Then

                    MessageBox.Show(
                        If(dryRun,
                           "PRODUCTS dry run completed.",
                           "PRODUCTS synchronization completed."),
                        "PRODUCTS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                Else

                    MessageBox.Show(
                        "PRODUCTS synchronization failed. Check the log.",
                        "PRODUCTS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error)

                End If

            Finally

                CloseCloudConn()
                CloseLocalConn()

            End Try

        Catch ex As Exception

            LogProgress("PRODUCTS button error: " & ex.Message)

        End Try
    End Sub



    Private Sub BtnReceipts_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btnReceipts.Click
        Dim kioskID As String = InputBox(
        "Enter the KIOSKID to synchronize:",
        "RECEIPTS Synchronization"
    ).Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            MessageBox.Show("KIOSKID is required.")
            Return
        End If

        Dim answer = MessageBox.Show(
        "Do you want to perform a Dry Run?" &
        vbCrLf & vbCrLf &
        "YES = Dry Run" & vbCrLf &
        "NO = Actual Synchronization" & vbCrLf &
        "CANCEL = Abort",
        "RECEIPTS Synchronization",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Question
    )

        If answer = DialogResult.Cancel Then Return

        Dim dryRun As Boolean = (answer = DialogResult.Yes)

        Dim result = SyncReceipts(kioskID, dryRun)

        MessageBox.Show(
        If(result,
           "RECEIPTS synchronization completed.",
           "RECEIPTS synchronization failed. Check the log."),
        "RECEIPTS Synchronization",
        MessageBoxButtons.OK,
        If(result, MessageBoxIcon.Information, MessageBoxIcon.Error)
    )
    End Sub






    Protected Overrides ReadOnly Property CreateParams() As CreateParams
        'Disables X button
        Get
            Dim param As CreateParams = MyBase.CreateParams
            param.ClassStyle = param.ClassStyle Or &H200
            Return param
        End Get
    End Property

    Private Sub Button1_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        If Not IsLoggedIn(username) Then
            MessageBox.Show("Ο χρήστης δεν ειναι συνδεμένος", "Σφάλμα", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End If
        Me.Hide()

    End Sub

    Private Sub btnSyncBtnPos_Click(
    sender As Object,
    e As EventArgs
) Handles btnSyncBtnPos.Click

        txtBoxProgress.Clear()

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "BTN_POS Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        If kioskID.Length <> 32 Then

            MessageBox.Show(
            "KIOSKID must contain exactly 32 characters.",
            "Invalid KIOSKID",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        '-----------------------------------------
        ' ASK DRY RUN
        '-----------------------------------------

        Dim answer As DialogResult =
        MessageBox.Show(
            "Do you want to perform a Dry Run?" &
            Environment.NewLine & Environment.NewLine &
            "YES = Preview only (no database changes)" &
            Environment.NewLine &
            "NO = Delete and synchronize cloud records",
            "BTN_POS Synchronization",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)

        Dim dryRun As Boolean =
        (answer = DialogResult.Yes)

        Try

            LogProgress(
            If(dryRun,
               "Selected mode: DRY RUN",
               "Selected mode: ACTUAL SYNCHRONIZATION"))

            '-----------------------------------------
            ' CONNECTIONS
            '-----------------------------------------

            If Not OpenLocalConn() Then
                Throw New Exception("Local database connection failed.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Cloud database connection failed.")
            End If

            '-----------------------------------------
            ' EXECUTE
            '-----------------------------------------

            If SyncBtnPosTables(kioskID, dryRun) Then

                MessageBox.Show(
                If(dryRun,
                   "Dry Run completed. No database records were modified.",
                   "BTN_POS tables synchronized successfully."),
                If(dryRun, "Dry Run Completed", "Synchronization Completed"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

            Else

                MessageBox.Show(
                "Operation failed. Check the progress log.",
                "Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

            End If

        Catch ex As Exception

            LogProgress("FATAL ERROR: " & ex.Message)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Function SyncVatTypes(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Dim cloudVatTypes As New Dictionary(Of String, HashSet(Of String))(
        StringComparer.OrdinalIgnoreCase)

        Dim processedUUIDs As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

        Dim conflictingVatTypes As New List(Of String)

        Dim migratedCount As Integer = 0
        Dim migratedProducts As Integer = 0
        Dim errorCount As Integer = 0

        Dim totalLocal As Integer = 0
        Dim totalCloud As Integer = 0

        Try

            LogProgress("========== VAT_TYPES SYNCHRONIZATION ==========")

            If dryRun Then
                LogProgress("MODE: DRY RUN - NO DATABASE CHANGES")
            Else
                LogProgress("MODE: ACTUAL SYNCHRONIZATION")
            End If

            '-----------------------------------------
            ' 1. CHECK LOCAL TABLE EXISTS
            '-----------------------------------------

            LogProgress("Checking local VAT_TYPES structure...")

            Dim localMetadata As List(Of DbColumnMetadata) =
            GetTableMetadata(LocalConn, "VAT_TYPES")

            If localMetadata Is Nothing OrElse localMetadata.Count = 0 Then
                Throw New Exception("Local VAT_TYPES table does not exist.")
            End If

            '-----------------------------------------
            ' 2. CHECK REQUIRED LOCAL COLUMNS
            '-----------------------------------------

            Dim localColumnNames As New HashSet(Of String)(
            localMetadata.Select(Function(c) c.Name),
            StringComparer.OrdinalIgnoreCase)

            For Each requiredColumn As String In
            {"UUID", "DESCRIPTION", "VAT"}

                If Not localColumnNames.Contains(requiredColumn) Then

                    Throw New Exception(
                    "Local VAT_TYPES is missing required column: " &
                    requiredColumn)

                End If

            Next

            Dim missingColumns As New List(Of String)

            If Not localColumnNames.Contains("KIOSKID") Then
                missingColumns.Add("KIOSKID")
            End If

            If Not localColumnNames.Contains("UPDATED_AT") Then
                missingColumns.Add("UPDATED_AT")
            End If

            '-----------------------------------------
            ' 3. PREPARE LOCAL STRUCTURE
            '-----------------------------------------

            If missingColumns.Count > 0 Then

                LogProgress(
                "Missing local columns: " &
                String.Join(", ", missingColumns))

                If dryRun Then

                    LogProgress("DRY RUN: The following columns would be added:")

                    For Each col As String In missingColumns
                        LogProgress("  " & col)
                    Next

                Else

                    LogProgress("Adding missing local columns...")

                    If Not EnsureTableColumns(
                    LocalConn,
                    "VAT_TYPES",
                    GetVatTypesColumns(),
                    "LOCAL",
                    kioskID) Then

                        Throw New Exception(
                        "Failed to prepare local VAT_TYPES structure.")

                    End If

                    LogProgress("Local VAT_TYPES structure updated.")

                    ' Refresh metadata after DDL.

                    localMetadata =
                    GetTableMetadata(LocalConn, "VAT_TYPES")

                    localColumnNames = New HashSet(Of String)(
                    localMetadata.Select(Function(c) c.Name),
                    StringComparer.OrdinalIgnoreCase)

                End If

            Else

                LogProgress("Local VAT_TYPES structure OK.")

                If Not dryRun Then

                    If Not EnsureTableColumns(
                    LocalConn,
                    "VAT_TYPES",
                    GetVatTypesColumns(),
                    "LOCAL",
                    kioskID) Then

                        Throw New Exception(
                        "Failed to validate local VAT_TYPES structure.")

                    End If

                End If

            End If

            '-----------------------------------------
            ' 4. VALIDATE CLOUD STRUCTURE
            '-----------------------------------------

            LogProgress("Validating cloud VAT_TYPES structure...")

            If Not ValidateCloudColumns(
            "VAT_TYPES",
            GetVatTypesColumns()) Then

                Throw New Exception(
                "Cloud VAT_TYPES structure is incompatible.")

            End If

            LogProgress("Cloud VAT_TYPES structure OK.")

            '-----------------------------------------
            ' 5. READ CLOUD VAT TYPES
            '-----------------------------------------

            LogProgress("Reading cloud VAT_TYPES...")

            Using cmd As New OracleCommand(
            "SELECT UUID, KIOSKID FROM VAT_TYPES",
            CloudConn)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        Dim uuid As String =
                        Convert.ToString(reader("UUID")).Trim()

                        Dim cloudKioskID As String = ""

                        If Not IsDBNull(reader("KIOSKID")) Then
                            cloudKioskID =
                            Convert.ToString(reader("KIOSKID")).Trim()
                        End If

                        If Not cloudVatTypes.ContainsKey(uuid) Then

                            cloudVatTypes.Add(
                            uuid,
                            New HashSet(Of String)(
                                StringComparer.OrdinalIgnoreCase)
                        )

                        End If

                        cloudVatTypes(uuid).Add(cloudKioskID)

                    End While

                End Using

            End Using

            LogProgress("Cloud VAT types loaded: " & cloudVatTypes.Count)

            '-----------------------------------------
            ' 6. READ LOCAL VAT TYPES
            '-----------------------------------------

            LogProgress("Reading local VAT_TYPES...")

            Dim hasLocalKioskID As Boolean =
            localColumnNames.Contains("KIOSKID")

            Dim localSQL As String

            If hasLocalKioskID Then

                localSQL =
                "SELECT UUID FROM VAT_TYPES WHERE KIOSKID = :P_KIOSKID"

            Else

                ' In actual mode, this situation should no longer occur.
                ' In dry run, adding KIOSKID would assign all existing
                ' rows to the selected kiosk.

                localSQL = "SELECT UUID FROM VAT_TYPES"

            End If

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True

                If hasLocalKioskID Then

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                End If

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        Dim uuid As String =
                        Convert.ToString(reader("UUID")).Trim()

                        processedUUIDs.Add(uuid)
                        totalLocal += 1

                        ' UUID only conflicts when it exists in cloud
                        ' but NOT under the same KIOSKID.

                        If cloudVatTypes.ContainsKey(uuid) Then

                            If Not cloudVatTypes(uuid).Contains(kioskID) Then

                                conflictingVatTypes.Add(uuid)

                            End If

                        End If

                    End While

                End Using

            End Using

            LogProgress("Local VAT types checked: " & totalLocal)

            LogProgress(
            "Conflicting VAT types found: " &
            conflictingVatTypes.Count)

            '-----------------------------------------
            ' 7. DRY RUN
            '-----------------------------------------

            If dryRun Then

                LogProgress("")
                LogProgress("========== VAT_TYPES DRY RUN ==========")

                For Each oldUUID As String In conflictingVatTypes

                    Dim newUUID As String

                    Do

                        newUUID =
                        Guid.NewGuid().ToString("N").ToUpperInvariant()

                    Loop While processedUUIDs.Contains(newUUID) OrElse
                           cloudVatTypes.ContainsKey(newUUID)

                    Dim productCount As Integer = 0

                    Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM PRODUCTS " &
                    "WHERE VATTYPE_ID = :P_UUID",
                    LocalConn)

                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        productCount =
                        Convert.ToInt32(cmd.ExecuteScalar())

                    End Using

                    LogProgress("------------------------------------")
                    LogProgress("Conflicting VAT UUID: " & oldUUID)
                    LogProgress("Proposed new UUID: " & newUUID)
                    LogProgress("Products referencing it: " & productCount)

                    migratedProducts += productCount

                Next

                '-----------------------------------------
                ' COUNT CLOUD RECORDS
                '-----------------------------------------

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM VAT_TYPES " &
                "WHERE KIOSKID = :P_KIOSKID",
                CloudConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                    totalCloud = Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                LogProgress("------------------------------------")
                LogProgress("Local VAT types: " & totalLocal)
                LogProgress("Cloud VAT types for kiosk: " & totalCloud)
                LogProgress("UUID conflicts: " & conflictingVatTypes.Count)
                LogProgress("Products requiring local reference changes: " &
                        migratedProducts)
                LogProgress("Products synchronized to cloud: 0")
                LogProgress("NO DATABASE RECORDS WERE MODIFIED.")
                LogProgress("============================================")

                Return True

            End If

            '-----------------------------------------
            ' 8. PROCESS UUID CONFLICTS
            '-----------------------------------------

            For Each oldUUID As String In conflictingVatTypes

                Dim newUUID As String

                Do

                    newUUID =
                    Guid.NewGuid().ToString("N").ToUpperInvariant()

                Loop While processedUUIDs.Contains(newUUID) OrElse
                       cloudVatTypes.ContainsKey(newUUID)

                Dim transaction As OracleTransaction = Nothing

                Try

                    LogProgress("------------------------------------")
                    LogProgress("Migrating VAT type: " & oldUUID)
                    LogProgress("New UUID: " & newUUID)

                    transaction = LocalConn.BeginTransaction()

                    '-----------------------------------------
                    ' LOCK ORIGINAL VAT TYPE
                    '-----------------------------------------

                    Using cmd As New OracleCommand(
                    "SELECT UUID FROM VAT_TYPES " &
                    "WHERE UUID = :P_UUID AND KIOSKID = :P_KIOSKID FOR UPDATE",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        Dim result = cmd.ExecuteScalar()

                        If result Is Nothing OrElse result Is DBNull.Value Then
                            Throw New Exception(
                            "VAT type no longer exists locally.")
                        End If

                    End Using

                    '-----------------------------------------
                    ' INSERT NEW VAT TYPE FIRST
                    '-----------------------------------------

                    Dim insertColumns As New List(Of String)
                    Dim selectColumns As New List(Of String)

                    For Each col As DbColumnMetadata In localMetadata

                        insertColumns.Add(col.Name)

                        If col.Name.Equals(
                        "UUID",
                        StringComparison.OrdinalIgnoreCase) Then

                            selectColumns.Add(":P_NEW_UUID")

                        Else

                            selectColumns.Add(col.Name)

                        End If

                    Next

                    Dim insertSQL As String =
                    "INSERT INTO VAT_TYPES (" &
                    String.Join(", ", insertColumns) &
                    ") SELECT " &
                    String.Join(", ", selectColumns) &
                    " FROM VAT_TYPES " &
                    "WHERE UUID = :P_OLD_UUID " &
                    "AND KIOSKID = :P_KIOSKID"

                    Using cmd As New OracleCommand(insertSQL, LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_NEW_UUID",
                        OracleDbType.Varchar2
                    ).Value = newUUID

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        Dim affected As Integer = cmd.ExecuteNonQuery()

                        If affected <> 1 Then

                            Throw New Exception(
                            "Failed to duplicate VAT type. Inserted: " &
                            affected)

                        End If

                    End Using

                    LogProgress("New VAT type inserted locally.")

                    '-----------------------------------------
                    ' UPDATE PRODUCTS REFERENCES
                    '-----------------------------------------

                    Dim productsUpdated As Integer

                    Using cmd As New OracleCommand(
                    "UPDATE PRODUCTS SET VATTYPE_ID = :P_NEW_UUID " &
                    "WHERE VATTYPE_ID = :P_OLD_UUID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_NEW_UUID",
                        OracleDbType.Varchar2
                    ).Value = newUUID

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        productsUpdated = cmd.ExecuteNonQuery()

                    End Using

                    LogProgress(
                    "Products updated locally: " & productsUpdated)

                    '-----------------------------------------
                    ' DELETE ORIGINAL VAT TYPE
                    '-----------------------------------------

                    Using cmd As New OracleCommand(
                    "DELETE FROM VAT_TYPES " &
                    "WHERE UUID = :P_OLD_UUID AND KIOSKID = :P_KIOSKID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        Dim affected As Integer = cmd.ExecuteNonQuery()

                        If affected <> 1 Then

                            Throw New Exception(
                            "Failed to delete original VAT type.")

                        End If

                    End Using

                    '-----------------------------------------
                    ' VERIFY NO OLD REFERENCES REMAIN
                    '-----------------------------------------

                    Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM PRODUCTS " &
                    "WHERE VATTYPE_ID = :P_UUID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        Dim remaining As Integer =
                        Convert.ToInt32(cmd.ExecuteScalar())

                        If remaining <> 0 Then

                            Throw New Exception(
                            "Products still reference old VAT UUID: " &
                            remaining)

                        End If

                    End Using

                    Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM VAT_TYPES WHERE UUID = :P_UUID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        Dim remaining As Integer =
                        Convert.ToInt32(cmd.ExecuteScalar())

                        If remaining <> 0 Then

                            Throw New Exception(
                            "Old VAT type UUID still exists.")

                        End If

                    End Using

                    '-----------------------------------------
                    ' COMMIT
                    '-----------------------------------------

                    transaction.Commit()

                    migratedCount += 1
                    migratedProducts += productsUpdated

                    processedUUIDs.Add(newUUID)

                    LogProgress("SUCCESS: VAT type migrated.")
                    LogProgress("Old UUID: " & oldUUID)
                    LogProgress("New UUID: " & newUUID)

                Catch ex As Exception

                    errorCount += 1

                    LogProgress("ERROR migrating VAT type: " & oldUUID)
                    LogProgress(ex.Message)

                    If transaction IsNot Nothing Then

                        Try
                            transaction.Rollback()
                        Catch rollbackEx As Exception
                            LogProgress("Rollback error: " & rollbackEx.Message)
                        End Try

                    End If

                Finally

                    If transaction IsNot Nothing Then
                        transaction.Dispose()
                    End If

                End Try

            Next

            '-----------------------------------------
            ' 9. STOP IF MIGRATION ERRORS
            '-----------------------------------------

            If errorCount > 0 OrElse
           migratedCount <> conflictingVatTypes.Count Then

                Throw New Exception(
                "VAT_TYPES conflict migration failed. " &
                "Cloud synchronization cancelled.")

            End If

            '-----------------------------------------
            ' 10. SYNCHRONIZE VAT_TYPES ONLY
            '-----------------------------------------

            LogProgress("------------------------------------")
            LogProgress("Starting VAT_TYPES cloud synchronization...")

            If Not SyncTableToCloud(
            "VAT_TYPES",
            "UUID",
            "KIOSKID",
            kioskID) Then

                Throw New Exception(
                "VAT_TYPES cloud synchronization failed.")

            End If

            '-----------------------------------------
            ' 11. FINAL SUMMARY
            '-----------------------------------------

            LogProgress("============================================")
            LogProgress("VAT_TYPES SYNCHRONIZATION COMPLETED")
            LogProgress("Local UUID conflicts migrated: " & migratedCount)
            LogProgress("Local products updated: " & migratedProducts)
            LogProgress("Products synchronized to cloud: 0")
            LogProgress("Cloud synchronization: VAT_TYPES ONLY")
            LogProgress("============================================")

            Return True

        Catch ex As Exception

            LogProgress("VAT_TYPES SYNCHRONIZATION FAILED.")
            LogProgress(ex.Message)

            Return False

        End Try

    End Function

    Private Function SyncProducts(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Const BATCH_SIZE As Integer = 1000

        Dim totalProducts As Integer = 0
        Dim missingUUID As Integer = 0
        Dim missingKioskID As Integer = 0
        Dim missingUpdatedAt As Integer = 0

        Dim cloudProducts As Integer = 0
        Dim productsToInsert As Integer = 0
        Dim productsToUpdate As Integer = 0
        Dim uuidConflicts As Integer = 0

        Try

            LogProgress("========== PRODUCTS SYNCHRONIZATION ==========")

            If dryRun Then
                LogProgress("MODE: DRY RUN - NO DATABASE CHANGES")
            Else
                LogProgress("MODE: ACTUAL EXECUTION")
            End If

            '==================================================
            ' 1. CHECK LOCAL TABLE STRUCTURE
            '==================================================

            LogProgress("Checking local PRODUCTS structure...")

            Dim metadata As List(Of DbColumnMetadata) =
            GetTableMetadata(LocalConn, "PRODUCTS")

            If metadata Is Nothing OrElse metadata.Count = 0 Then
                Throw New Exception("Local PRODUCTS table does not exist.")
            End If

            Dim columns As New HashSet(Of String)(
            metadata.Select(Function(c) c.Name),
            StringComparer.OrdinalIgnoreCase)

            For Each requiredColumn As String In
            {"SERNO", "DESCRIPTION", "AVAIL_QUANTITY"}

                If Not columns.Contains(requiredColumn) Then
                    Throw New Exception(
                    "Required local column missing: " & requiredColumn)
                End If

            Next

            Dim missingColumns As New List(Of String)

            If Not columns.Contains("UUID") Then
                missingColumns.Add("UUID")
            End If

            If Not columns.Contains("KIOSKID") Then
                missingColumns.Add("KIOSKID")
            End If

            If Not columns.Contains("UPDATED_AT") Then
                missingColumns.Add("UPDATED_AT")
            End If

            '==================================================
            ' 2. COUNT LOCAL PRODUCTS
            '==================================================

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM PRODUCTS",
            LocalConn)

                totalProducts = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            LogProgress("Local products: " & totalProducts.ToString("N0"))

            '==================================================
            ' 3. CHECK MISSING VALUES
            '==================================================

            If columns.Contains("UUID") Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM PRODUCTS WHERE UUID IS NULL",
                LocalConn)

                    missingUUID = Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            Else

                missingUUID = totalProducts

            End If

            If columns.Contains("KIOSKID") Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM PRODUCTS WHERE KIOSKID IS NULL",
                LocalConn)

                    missingKioskID = Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            Else

                missingKioskID = totalProducts

            End If

            If columns.Contains("UPDATED_AT") Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM PRODUCTS WHERE UPDATED_AT IS NULL",
                LocalConn)

                    missingUpdatedAt = Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            Else

                missingUpdatedAt = totalProducts

            End If

            '==================================================
            ' 4. DRY RUN / ACTUAL LOCAL PREPARATION
            '==================================================

            LogProgress("--------------------------------------------")
            LogProgress("LOCAL STRUCTURE")

            If missingColumns.Count > 0 Then

                LogProgress(
                "Missing columns: " &
                String.Join(", ", missingColumns))

            Else

                LogProgress("All required columns exist.")

            End If

            LogProgress("UUIDs requiring population: " & missingUUID)
            LogProgress("KIOSKIDs requiring population: " & missingKioskID)
            LogProgress("UPDATED_AT requiring population: " & missingUpdatedAt)

            If dryRun Then

                LogProgress("DRY RUN: Local structure changes skipped.")

            Else

                '------------------------------------------
                ' ADD MISSING COLUMNS
                '------------------------------------------

                If Not columns.Contains("UUID") Then

                    LogProgress("Adding UUID column...")

                    Using cmd As New OracleCommand(
                    "ALTER TABLE PRODUCTS ADD (UUID VARCHAR2(32 BYTE))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                If Not columns.Contains("KIOSKID") Then

                    LogProgress("Adding KIOSKID column...")

                    Using cmd As New OracleCommand(
                    "ALTER TABLE PRODUCTS ADD (KIOSKID VARCHAR2(32 BYTE))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                If Not columns.Contains("UPDATED_AT") Then

                    LogProgress("Adding UPDATED_AT column...")

                    Using cmd As New OracleCommand(
                    "ALTER TABLE PRODUCTS ADD (UPDATED_AT TIMESTAMP(6))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                '------------------------------------------
                ' POPULATE UUIDS IN BATCHES
                '------------------------------------------

                Dim populatedUUID As Integer = 0

                Do

                    Dim affected As Integer

                    Using transaction As OracleTransaction =
                    LocalConn.BeginTransaction()

                        Using cmd As New OracleCommand(
                        "UPDATE PRODUCTS " &
                        "SET UUID = RAWTOHEX(SYS_GUID()) " &
                        "WHERE ROWID IN (" &
                        " SELECT ROWID FROM PRODUCTS " &
                        " WHERE UUID IS NULL AND ROWNUM <= :P_BATCH" &
                        ")",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_BATCH",
                            OracleDbType.Int32
                        ).Value = BATCH_SIZE

                            affected = cmd.ExecuteNonQuery()

                        End Using

                        transaction.Commit()

                    End Using

                    populatedUUID += affected

                    If affected = 0 Then Exit Do

                    LogProgress(
                    "UUIDs populated: " &
                    populatedUUID.ToString("N0"))

                Loop

                '------------------------------------------
                ' POPULATE KIOSKIDs IN BATCHES
                '------------------------------------------

                Dim populatedKiosk As Integer = 0

                Do

                    Dim affected As Integer

                    Using transaction As OracleTransaction =
                    LocalConn.BeginTransaction()

                        Using cmd As New OracleCommand(
                        "UPDATE PRODUCTS " &
                        "SET KIOSKID = :P_KIOSKID " &
                        "WHERE ROWID IN (" &
                        " SELECT ROWID FROM PRODUCTS " &
                        " WHERE KIOSKID IS NULL AND ROWNUM <= :P_BATCH" &
                        ")",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2
                        ).Value = kioskID

                            cmd.Parameters.Add(
                            "P_BATCH",
                            OracleDbType.Int32
                        ).Value = BATCH_SIZE

                            affected = cmd.ExecuteNonQuery()

                        End Using

                        transaction.Commit()

                    End Using

                    populatedKiosk += affected

                    If affected = 0 Then Exit Do

                    LogProgress(
                    "KIOSKIDs populated: " &
                    populatedKiosk.ToString("N0"))

                Loop

                '------------------------------------------
                ' POPULATE UPDATED_AT IN BATCHES
                '------------------------------------------

                Dim populatedDates As Integer = 0

                Do

                    Dim affected As Integer

                    Using transaction As OracleTransaction =
                    LocalConn.BeginTransaction()

                        Using cmd As New OracleCommand(
                        "UPDATE PRODUCTS " &
                        "SET UPDATED_AT = SYSTIMESTAMP " &
                        "WHERE ROWID IN (" &
                        " SELECT ROWID FROM PRODUCTS " &
                        " WHERE UPDATED_AT IS NULL AND ROWNUM <= :P_BATCH" &
                        ")",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_BATCH",
                            OracleDbType.Int32
                        ).Value = BATCH_SIZE

                            affected = cmd.ExecuteNonQuery()

                        End Using

                        transaction.Commit()

                    End Using

                    populatedDates += affected

                    If affected = 0 Then Exit Do

                    LogProgress(
                    "UPDATED_AT populated: " &
                    populatedDates.ToString("N0"))

                Loop

                '------------------------------------------
                ' CREATE UNIQUE UUID INDEX
                '------------------------------------------

                Dim indexExists As Boolean

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM USER_INDEXES " &
                "WHERE INDEX_NAME = 'UX_PRODUCTS_UUID'",
                LocalConn)

                    indexExists =
                    Convert.ToInt32(cmd.ExecuteScalar()) > 0

                End Using

                If Not indexExists Then

                    LogProgress("Creating unique UUID index...")

                    Using cmd As New OracleCommand(
                    "CREATE UNIQUE INDEX UX_PRODUCTS_UUID " &
                    "ON PRODUCTS(UUID)",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                LogProgress("Local PRODUCTS preparation completed.")

            End If

            '==================================================
            ' 5. CLOUD STRUCTURE VALIDATION
            '==================================================

            LogProgress("Validating cloud PRODUCTS structure...")

            If Not ValidateCloudColumns(
            "PRODUCTS",
            GetProductsColumns()) Then

                Throw New Exception(
                "Cloud PRODUCTS structure is incompatible.")

            End If

            '==================================================
            ' 6. CLOUD COMPARISON
            '==================================================

            LogProgress("Comparing local and cloud PRODUCTS...")

            ' If KIOSKID is missing locally, all existing
            ' products will receive the selected KIOSKID
            ' during actual preparation.

            Dim localKioskFilter As String

            If columns.Contains("KIOSKID") Then

                localKioskFilter = "KIOSKID = :P_KIOSKID"

            Else

                localKioskFilter = "1 = 1"

            End If

            ' Cloud products belonging to this kiosk.

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM PRODUCTS WHERE KIOSKID = :P_KIOSKID",
            CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "P_KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                cloudProducts = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            ' If UUID does not exist in local yet,
            ' comparison cannot be performed until actual preparation.

            If missingUUID > 0 Then

                LogProgress(
                "UUID comparison deferred until UUID population.")

                If Not dryRun Then

                    Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM PRODUCTS " &
                    "WHERE " & localKioskFilter,
                    LocalConn)

                        cmd.BindByName = True

                        If columns.Contains("KIOSKID") Then

                            cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2
                        ).Value = kioskID

                        End If

                        productsToInsert = Convert.ToInt32(cmd.ExecuteScalar())

                    End Using

                Else

                    ' Initial migration: no local UUIDs exist.
                    ' These products will need initial upload.
                    productsToInsert = totalProducts

                End If

            Else

                '------------------------------------------
                ' MATCHING PRODUCTS
                '------------------------------------------

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM PRODUCTS L " &
                "WHERE " & localKioskFilter &
                " AND EXISTS (" &
                "   SELECT 1 FROM PRODUCTS C " &
                "   WHERE C.UUID = L.UUID " &
                "   AND C.KIOSKID = :P_CLOUD_KIOSK" &
                ")",
                LocalConn)

                    cmd.BindByName = True

                    If columns.Contains("KIOSKID") Then

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    End If

                    cmd.Parameters.Add(
                    "P_CLOUD_KIOSK",
                    OracleDbType.Varchar2
                ).Value = kioskID

                    productsToUpdate =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                '------------------------------------------
                ' UUID CONFLICTS
                '------------------------------------------

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM PRODUCTS L " &
                "WHERE " & localKioskFilter &
                " AND EXISTS (" &
                "   SELECT 1 FROM PRODUCTS C " &
                "   WHERE C.UUID = L.UUID " &
                "   AND (C.KIOSKID <> :P_CLOUD_KIOSK " &
                "        OR C.KIOSKID IS NULL)" &
                ") " &
                "AND NOT EXISTS (" &
                "   SELECT 1 FROM PRODUCTS C " &
                "   WHERE C.UUID = L.UUID " &
                "   AND C.KIOSKID = :P_CLOUD_KIOSK" &
                ")",
                LocalConn)

                    cmd.BindByName = True

                    If columns.Contains("KIOSKID") Then

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    End If

                    cmd.Parameters.Add(
                    "P_CLOUD_KIOSK",
                    OracleDbType.Varchar2
                ).Value = kioskID

                    uuidConflicts =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                productsToInsert =
                Math.Max(
                    0,
                    totalProducts - productsToUpdate - uuidConflicts)

            End If

            '==================================================
            ' 7. DRY RUN REPORT
            '==================================================

            LogProgress("--------------------------------------------")
            LogProgress("PRODUCTS SYNCHRONIZATION REPORT")
            LogProgress("--------------------------------------------")

            LogProgress("Local products: " & totalProducts.ToString("N0"))
            LogProgress("Cloud products for kiosk: " & cloudProducts.ToString("N0"))

            LogProgress("Missing UUIDs: " & missingUUID)
            LogProgress("Missing KIOSKIDs: " & missingKioskID)
            LogProgress("Missing UPDATED_AT: " & missingUpdatedAt)

            LogProgress("Products to INSERT: " & productsToInsert.ToString("N0"))
            LogProgress("Products to UPDATE: " & productsToUpdate.ToString("N0"))
            LogProgress("UUID conflicts: " & uuidConflicts.ToString("N0"))

            If dryRun Then

                LogProgress("NO DATABASE CHANGES WERE MADE.")
                LogProgress("============================================")

                Return True

            End If

            '==================================================
            ' 8. VALIDATE LOCAL PREPARATION
            '==================================================

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM PRODUCTS " &
            "WHERE UUID IS NULL " &
            "OR KIOSKID IS NULL " &
            "OR UPDATED_AT IS NULL",
            LocalConn)

                Dim remaining As Integer =
                Convert.ToInt32(cmd.ExecuteScalar())

                If remaining > 0 Then

                    Throw New Exception(
                    remaining &
                    " products still have missing synchronization values.")

                End If

            End Using

            '==================================================
            ' 9. STOP IF UUID CONFLICTS EXIST
            '==================================================

            If uuidConflicts > 0 Then

                Throw New Exception(
                "UUID conflicts detected. Cloud synchronization cancelled.")

            End If

            '==================================================
            ' 10. SYNCHRONIZE PRODUCTS TO CLOUD
            '==================================================

            LogProgress("Starting PRODUCTS cloud synchronization...")

            If Not SyncTableToCloud(
            "PRODUCTS",
            "UUID",
            "KIOSKID",
            kioskID) Then

                Throw New Exception("PRODUCTS cloud synchronization failed.")

            End If

            LogProgress("PRODUCTS cloud synchronization completed.")
            LogProgress("============================================")

            Return True

        Catch ex As Exception

            LogProgress("PRODUCTS SYNCHRONIZATION FAILED.")
            LogProgress(ex.Message)

            Return False

        End Try

    End Function

    Private Function GetProductsColumns() As List(Of DbColumnDefinition)

        Return New List(Of DbColumnDefinition) From {
        New DbColumnDefinition With {.Name = "DESCRIPTION", .DataType = "VARCHAR2(64 BYTE)"},
        New DbColumnDefinition With {.Name = "MIN_QUANTITY", .DataType = "NUMBER(5,0)"},
        New DbColumnDefinition With {.Name = "AVAIL_QUANTITY", .DataType = "NUMBER(5,0)", .IsNullable = False},
        New DbColumnDefinition With {.Name = "ALERT_ON_MIN", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "EXPIRY_DATE", .DataType = "DATE"},
        New DbColumnDefinition With {.Name = "ALERT_ON_EXPIRY", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "ALERT_DATE", .DataType = "DATE"},
        New DbColumnDefinition With {.Name = "SERNO", .DataType = "NUMBER(10,0)"},
        New DbColumnDefinition With {.Name = "BUY_AMT", .DataType = "NUMBER(10,2)"},
        New DbColumnDefinition With {.Name = "SELL_AMT", .DataType = "NUMBER(10,2)"},
        New DbColumnDefinition With {.Name = "CATEGORY_ID", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "SUPPLIER_ID", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "NOTES", .DataType = "VARCHAR2(100 BYTE)"},
        New DbColumnDefinition With {.Name = "STOCK_QUANTITY", .DataType = "NUMBER(4,0)"},
        New DbColumnDefinition With {.Name = "PROFIT_PERCENT", .DataType = "NUMBER(10,2)"},
        New DbColumnDefinition With {.Name = "AMT_PROFIT", .DataType = "NUMBER(10,2)"},
        New DbColumnDefinition With {.Name = "OFFER", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "OFFER_TYPE", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "OFFER_X", .DataType = "NUMBER(4,0)"},
        New DbColumnDefinition With {.Name = "OFFER_Y", .DataType = "NUMBER(4,0)"},
        New DbColumnDefinition With {.Name = "OFFER_DISC", .DataType = "NUMBER(4,2)"},
        New DbColumnDefinition With {.Name = "OFFER_AT", .DataType = "NUMBER(4,0)"},
        New DbColumnDefinition With {.Name = "LASTMODIFIEDBY", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "LASTMODIFIEDSCREEN", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "VATTYPE_ID", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "ISBOX", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "BOX_QNT", .DataType = "NUMBER(4,0)"},
        New DbColumnDefinition With {.Name = "OFFERFROMDATE", .DataType = "DATE"},
        New DbColumnDefinition With {.Name = "OFFERTODATE", .DataType = "DATE"},
        New DbColumnDefinition With {.Name = "BUY_AMT_NO_VAT", .DataType = "NUMBER(10,3)"},
        New DbColumnDefinition With {.Name = "BUY_AMT_NEW", .DataType = "NUMBER(10,3)"},
        New DbColumnDefinition With {.Name = "KIOSKID", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "UPDATED_AT", .DataType = "TIMESTAMP(6)"},
        New DbColumnDefinition With {.Name = "UUID", .DataType = "VARCHAR2(32 BYTE)", .IsNullable = False}
    }

    End Function


    Private Function GetVatTypesColumns() As List(Of DbColumnDefinition)

        Return New List(Of DbColumnDefinition) From {
        New DbColumnDefinition With {
            .Name = "UUID",
            .DataType = "VARCHAR2(32 BYTE)",
            .IsNullable = False
        },
        New DbColumnDefinition With {
            .Name = "DESCRIPTION",
            .DataType = "VARCHAR2(32 BYTE)",
            .IsNullable = True
        },
        New DbColumnDefinition With {
            .Name = "VAT",
            .DataType = "NUMBER(4,0)",
            .IsNullable = True
        },
        New DbColumnDefinition With {
            .Name = "KIOSKID",
            .DataType = "VARCHAR2(32 BYTE)",
            .IsNullable = True
        },
        New DbColumnDefinition With {
            .Name = "UPDATED_AT",
            .DataType = "TIMESTAMP(6)",
            .DefaultValue = "CURRENT_TIMESTAMP",
            .IsNullable = True
        }
    }

    End Function

    Private Sub btnVatTypes_Click(
    sender As Object,
    e As EventArgs
) Handles btnVATTypes.Click

        txtBoxProgress.Clear()

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "VAT_TYPES Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        If kioskID.Length <> 32 Then

            MessageBox.Show(
            "KIOSKID must contain exactly 32 characters.",
            "Invalid KIOSKID",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)

            Return

        End If

        '-----------------------------------------
        ' ASK DRY RUN
        '-----------------------------------------

        Dim answer As DialogResult =
        MessageBox.Show(
            "Do you want to perform a Dry Run?" &
            Environment.NewLine & Environment.NewLine &
            "YES = Preview only (no database changes)" &
            Environment.NewLine &
            "NO = Apply migration and synchronize VAT_TYPES",
            "VAT_TYPES Synchronization",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)

        Dim dryRun As Boolean =
        (answer = DialogResult.Yes)

        Try

            If Not OpenLocalConn() Then
                Throw New Exception("Local database connection failed.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Cloud database connection failed.")
            End If

            If SyncVatTypes(kioskID, dryRun) Then

                MessageBox.Show(
                If(dryRun,
                   "Dry Run completed. No database records were modified.",
                   "VAT_TYPES synchronized successfully."),
                "VAT_TYPES",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

            Else

                MessageBox.Show(
                "Operation failed. Check the progress log.",
                "VAT_TYPES",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

            End If

        Catch ex As Exception

            LogProgress("FATAL ERROR: " & ex.Message)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Sub BtnLottery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        If Not IsLoggedIn(username) Then
            MessageBox.Show("Ο χρήστης δεν ειναι συνδεμένος", "Σφάλμα", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Exit Sub
        End If
        Me.Hide()

    End Sub

    Private Sub BtnDataMigration_Click(sender As Object, e As EventArgs)
        Dim mgr As New MigrationManager()
        Dim tables = mgr.GetTables()
        Dim exporter As New Exporter("C:\Migration\CSV")
        Dim gen As New ControlFileGenerator()
        For Each t In tables
            Debug.Print(t)
            exporter.ExportTable(t)
            gen.Generate(t, "C:\Migration\CTL")
        Next
    End Sub

    Private Sub BtnCleanup_Click(sender As Object, e As EventArgs)
        Dim WhoAmI As String = "frmMain.BtnCleanup_Click"
        Try
            Me.Cursor = Cursors.WaitCursor
            Application.DoEvents()
            CleanupOldSQLiteData()
            Me.Cursor = Cursors.Default
        Catch ex As Exception
            CreateExceptionFile(WhoAmI + " " + ex.Message, "")
        End Try
    End Sub

    Private Sub btnGPs_Click(sender As Object, e As EventArgs) Handles btnGPs.Click

        txtBoxProgress.Clear()

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "GLOBAL_PARAMS Synchronization"
        ).Trim().ToUpperInvariant()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Synchronization cancelled. KIOSKID was not provided.")
            Return
        End If

        If kioskID.Length <> 32 Then
            LogProgress("Invalid KIOSKID. Expected 32 characters.")
            Return
        End If

        Try

            LogProgress("Opening LOCAL Oracle connection...")

            If Not OpenLocalConn() Then
                Throw New Exception("Could not connect to LOCAL Oracle database.")
            End If

            LogProgress("Opening CLOUD Oracle connection...")

            If Not OpenCloudConn() Then
                Throw New Exception("Could not connect to CLOUD Oracle database.")
            End If

            LogProgress("Connections established successfully.")

            If Not SyncGlobalParams(kioskID) Then
                Throw New Exception("GLOBAL_PARAMS synchronization failed.")
            End If

            LogProgress("GLOBAL_PARAMS synchronization finished successfully.")

        Catch ex As Exception

            LogProgress("FATAL ERROR: " & ex.Message)

        Finally

            CloseLocalConn()
            CloseCloudConn()

            LogProgress("Database connections closed.")

        End Try

    End Sub

    Public Function SyncGlobalParams(kioskID As String) As Boolean

        Try

            LogProgress("========================================")
            LogProgress("GLOBAL_PARAMS SYNCHRONIZATION")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("========================================")

            '------------------------------------------
            ' 1. Ensure local columns
            '------------------------------------------

            LogProgress("Checking LOCAL GLOBAL_PARAMS structure...")

            If Not EnsureTableColumns(
                LocalConn,
                "GLOBAL_PARAMS",
                GetGlobalParamsColumns(),
                "LOCAL",
                kioskID) Then

                Throw New Exception(
                    "Could not prepare LOCAL GLOBAL_PARAMS structure.")

            End If

            '------------------------------------------
            ' 2. Validate cloud structure
            '------------------------------------------

            LogProgress("Validating CLOUD GLOBAL_PARAMS structure...")

            If Not ValidateCloudColumns(
                "GLOBAL_PARAMS",
                GetGlobalParamsColumns()) Then

                Throw New Exception(
                    "CLOUD GLOBAL_PARAMS structure is incompatible.")

            End If

            '------------------------------------------
            ' 3. Synchronize records
            '------------------------------------------

            LogProgress("Starting GLOBAL_PARAMS data synchronization...")

            If Not SyncTableToCloud(
                "GLOBAL_PARAMS",
                "PARAMKEY",
                "KIOSKID",
                kioskID) Then

                Throw New Exception(
                    "GLOBAL_PARAMS data synchronization failed.")

            End If

            LogProgress("GLOBAL_PARAMS synchronization completed successfully.")

            Return True

        Catch ex As Exception

            LogProgress("GLOBAL_PARAMS ERROR: " & ex.Message)
            LogProgress("STACK TRACE: " & ex.StackTrace)

            Return False

        End Try

    End Function

    Private Function SyncCategories(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Try

            LogProgress("")
            LogProgress("========================================")
            LogProgress("CATEGORIES SYNCHRONIZATION")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("MODE: " & If(dryRun, "DRY RUN", "ACTUAL"))
            LogProgress("========================================")

            ' Validate cloud structure.

            If Not ValidateCloudColumns(
            "CATEGORIES",
            GetCategoriesColumns()) Then

                Throw New Exception(
                "CLOUD CATEGORIES structure is incompatible."
            )

            End If

            ' Check local structure.

            If Not CategoryColumnExists(
            LocalConn,
            "CATEGORIES",
            "UUID") Then

                Throw New Exception(
                "LOCAL CATEGORIES.UUID does not exist."
            )

            End If

            If Not CategoryColumnExists(
            LocalConn,
            "CATEGORIES",
            "KIOSKID") Then

                If dryRun Then

                    LogProgress(
                    "DRY RUN: Local KIOSKID column is missing. " &
                    "All local categories are treated as belonging to the selected kiosk."
                )

                Else

                    Throw New Exception(
                    "LOCAL CATEGORIES.KIOSKID is missing."
                )

                End If

            End If

            ' Count local categories.

            Dim localCount As Integer = 0

            Dim sql As String

            If CategoryColumnExists(
            LocalConn,
            "CATEGORIES",
            "KIOSKID") Then

                sql =
                "SELECT COUNT(*) " &
                "FROM CATEGORIES " &
                "WHERE KIOSKID = :P_KIOSKID"

            Else

                sql =
                "SELECT COUNT(*) FROM CATEGORIES"

            End If

            Using cmd As New OracleCommand(sql, LocalConn)

                cmd.BindByName = True

                If sql.Contains(":P_KIOSKID") Then

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2,
                    kioskID,
                    ParameterDirection.Input
                )

                End If

                localCount = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            LogProgress(
            "Local categories for selected kiosk: " &
            localCount.ToString()
        )

            If dryRun Then

                LogProgress(
                "DRY RUN: Categories would be synchronized to cloud."
            )

                LogProgress(
                "DRY RUN: SyncTableToCloud was not executed."
            )

                Return True

            End If

            LogProgress("Starting actual CATEGORIES synchronization...")

            If Not SyncTableToCloud(
            "CATEGORIES",
            "UUID",
            "KIOSKID",
            kioskID) Then

                Throw New Exception(
                "CATEGORIES data synchronization failed."
            )

            End If

            LogProgress(
            "CATEGORIES synchronization completed successfully."
        )

            Return True

        Catch ex As Exception

            LogProgress("CATEGORIES ERROR: " & ex.Message)
            LogProgress("STACK TRACE: " & ex.StackTrace)

            Return False

        End Try

    End Function

    Private Function DryRunCategories(kioskID As String) As Boolean

        Try

            LogProgress("========================================")
            LogProgress("CATEGORIES DRY RUN")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("========================================")

            '==================================================
            ' 1. PREPARE LOCAL TABLE STRUCTURE
            '==================================================

            LogProgress("Checking LOCAL CATEGORIES structure...")

            If Not EnsureTableColumns(
            LocalConn,
            "CATEGORIES",
            GetCategoriesColumns(),
            "LOCAL",
            kioskID) Then

                Throw New Exception(
                "Could not prepare LOCAL CATEGORIES structure.")

            End If

            LogProgress("Local CATEGORIES structure ready.")

            '==================================================
            ' 2. VALIDATE CLOUD STRUCTURE
            '==================================================

            LogProgress("Validating CLOUD CATEGORIES structure...")

            Dim localColumns As List(Of DbColumnMetadata) =
            GetTableMetadata(LocalConn, "CATEGORIES")

            Dim cloudColumns As List(Of DbColumnMetadata) =
            GetTableMetadata(CloudConn, "CATEGORIES")

            If localColumns.Count = 0 Then
                Throw New Exception("Local CATEGORIES table not found.")
            End If

            If cloudColumns.Count = 0 Then
                Throw New Exception("Cloud CATEGORIES table not found.")
            End If

            Dim requiredColumns As List(Of DbColumnDefinition) =
            GetCategoriesColumns()

            For Each requiredColumn As DbColumnDefinition In requiredColumns

                If Not localColumns.Any(
                Function(c) c.Name.Equals(
                    requiredColumn.Name,
                    StringComparison.OrdinalIgnoreCase)) Then

                    Throw New Exception(
                    "Local CATEGORIES missing column: " &
                    requiredColumn.Name)

                End If

                If Not cloudColumns.Any(
                Function(c) c.Name.Equals(
                    requiredColumn.Name,
                    StringComparison.OrdinalIgnoreCase)) Then

                    Throw New Exception(
                    "Cloud CATEGORIES missing column: " &
                    requiredColumn.Name)

                End If

            Next

            LogProgress("Cloud structure validation successful.")

            '==================================================
            ' 3. READ LOCAL CATEGORIES
            '==================================================

            LogProgress("Reading local categories...")

            Dim localCategories As New DataTable

            Dim localSql As String =
            "SELECT UUID, DESCRIPTION, VAT, KIOSKID, " &
            "UPDATED_AT, ISDELETED " &
            "FROM CATEGORIES " &
            "WHERE KIOSKID = :P_KIOSKID"

            Using cmd As New OracleCommand(localSql, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "P_KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()
                    localCategories.Load(reader)
                End Using

            End Using

            LogProgress(
            "Local categories found: " &
            localCategories.Rows.Count)

            '==================================================
            ' 4. READ CLOUD CATEGORIES
            '==================================================

            LogProgress("Reading cloud categories...")

            Dim cloudCategories As New Dictionary(Of String, String)(
            StringComparer.OrdinalIgnoreCase)

            Dim cloudSql As String =
            "SELECT UUID, KIOSKID FROM CATEGORIES"

            Using cmd As New OracleCommand(cloudSql, CloudConn)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If reader.IsDBNull(0) Then
                            Continue While
                        End If

                        Dim uuid As String =
                        reader.GetString(0)

                        Dim cloudKioskID As String =
                        If(reader.IsDBNull(1),
                           "",
                           reader.GetString(1))

                        If Not cloudCategories.ContainsKey(uuid) Then

                            cloudCategories.Add(uuid, cloudKioskID)

                        Else

                            LogProgress(
                            "WARNING: Duplicate UUID in cloud: " & uuid)

                        End If

                    End While

                End Using

            End Using

            LogProgress(
            "Cloud category UUIDs found: " &
            cloudCategories.Count)

            '==================================================
            ' 5. COMPARE RECORDS
            '==================================================

            Dim wouldUpdate As Integer = 0
            Dim wouldInsert As Integer = 0
            Dim conflicts As Integer = 0
            Dim invalidRecords As Integer = 0

            Dim processedUUIDs As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

            LogProgress("Comparing local and cloud records...")

            For Each row As DataRow In localCategories.Rows

                Dim uuid As String =
                If(row.IsNull("UUID"),
                   "",
                   row("UUID").ToString())

                Dim localKioskID As String =
                If(row.IsNull("KIOSKID"),
                   "",
                   row("KIOSKID").ToString())

                If String.IsNullOrWhiteSpace(uuid) Then

                    invalidRecords += 1

                    LogProgress("INVALID RECORD: UUID is NULL.")

                    Continue For

                End If

                If Not processedUUIDs.Add(uuid) Then

                    invalidRecords += 1

                    LogProgress(
                    "DUPLICATE LOCAL UUID: " & uuid)

                    Continue For

                End If

                If cloudCategories.ContainsKey(uuid) Then

                    Dim existingKioskID As String =
                    cloudCategories(uuid)

                    If existingKioskID.Equals(
                    localKioskID,
                    StringComparison.OrdinalIgnoreCase) Then

                        wouldUpdate += 1

                        LogProgress(
                        "WOULD UPDATE: UUID=" & uuid &
                        " | KIOSKID=" & localKioskID)

                    Else

                        conflicts += 1

                        LogProgress(
                        "KIOSK CONFLICT: UUID=" & uuid &
                        " | LOCAL KIOSKID=" & localKioskID &
                        " | CLOUD KIOSKID=" & existingKioskID)

                    End If

                Else

                    wouldInsert += 1

                    LogProgress(
                    "WOULD INSERT: UUID=" & uuid &
                    " | KIOSKID=" & localKioskID)

                End If

            Next

            '==================================================
            ' 6. FINAL SUMMARY
            '==================================================

            LogProgress("========================================")
            LogProgress("CATEGORIES DRY RUN COMPLETED")
            LogProgress("========================================")

            LogProgress(
            "Local records: " &
            localCategories.Rows.Count)

            LogProgress(
            "Would UPDATE: " &
            wouldUpdate)

            LogProgress(
            "Would INSERT: " &
            wouldInsert)

            LogProgress(
            "KIOSK CONFLICTS: " &
            conflicts)

            LogProgress(
            "Invalid / duplicate records: " &
            invalidRecords)

            LogProgress("========================================")

            LogProgress("NO CATEGORY INSERTS WERE PERFORMED.")
            LogProgress("NO CATEGORY UPDATES WERE PERFORMED.")
            LogProgress("CLOUD DATABASE WAS NOT MODIFIED.")
            LogProgress("========================================")

            Return conflicts = 0 AndAlso invalidRecords = 0

        Catch ex As Exception

            LogProgress(
            "CATEGORIES DRY RUN ERROR: " & ex.Message)

            LogProgress("STACK TRACE: " & ex.StackTrace)

            Return False

        End Try

    End Function


    Private Function SyncBtnPosTables(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Dim totalInserted As Integer = 0
        Dim totalDeleted As Integer = 0
        Dim totalLocalRecords As Integer = 0

        Dim requiredColumns As New List(Of DbColumnDefinition) From {
            New DbColumnDefinition With {
                .Name = "DISP_NAME",
                .DataType = "VARCHAR2(12 BYTE)",
                .IsNullable = True
            },
            New DbColumnDefinition With {
                .Name = "IS_VISIBLE",
                .DataType = "NUMBER(1,0)",
                .IsNullable = True
            },
            New DbColumnDefinition With {
                .Name = "KIOSKID",
                .DataType = "VARCHAR2(32 BYTE)",
                .IsNullable = True
            },
            New DbColumnDefinition With {
                .Name = "UPDATED_AT",
                .DataType = "TIMESTAMP(6)",
                .DefaultValue = "CURRENT_TIMESTAMP",
                .IsNullable = True
            }
        }

        Try

            LogProgress("========== BTN_POS SYNCHRONIZATION ==========")

            If dryRun Then
                LogProgress("MODE: DRY RUN - NO DATABASE CHANGES")
            Else
                LogProgress("MODE: ACTUAL SYNCHRONIZATION")
            End If

            '-----------------------------------------
            ' VALIDATE ALL TABLES BEFORE PROCESSING
            '-----------------------------------------

            For i As Integer = 1 To 23

                Dim tableName As String = "BTN_POS" & i

                LogProgress("------------------------------------")
                LogProgress("Checking: " & tableName)

                Dim localMetadata As List(Of DbColumnMetadata) =
                    GetTableMetadata(LocalConn, tableName)

                If localMetadata Is Nothing OrElse localMetadata.Count = 0 Then
                    Throw New Exception(
                        "Local table does not exist: " & tableName)
                End If

                Dim localColumnNames As New HashSet(Of String)(
                    localMetadata.Select(Function(c) c.Name),
                    StringComparer.OrdinalIgnoreCase)

                ' Original columns must exist.
                If Not localColumnNames.Contains("DISP_NAME") Then
                    Throw New Exception(
                        tableName & " is missing DISP_NAME.")
                End If

                If Not localColumnNames.Contains("IS_VISIBLE") Then
                    Throw New Exception(
                        tableName & " is missing IS_VISIBLE.")
                End If

                ' Check missing columns.
                Dim missingColumns As New List(Of String)

                If Not localColumnNames.Contains("KIOSKID") Then
                    missingColumns.Add("KIOSKID")
                End If

                If Not localColumnNames.Contains("UPDATED_AT") Then
                    missingColumns.Add("UPDATED_AT")
                End If

                If missingColumns.Count > 0 Then

                    LogProgress(
                        "Missing local columns: " &
                        String.Join(", ", missingColumns))

                    If dryRun Then
                        LogProgress(
                            "DRY RUN: These columns would be added.")
                    Else

                        If Not EnsureTableColumns(
                            LocalConn,
                            tableName,
                            New List(Of DbColumnDefinition) From {
                                New DbColumnDefinition With {
                                    .Name = "KIOSKID",
                                    .DataType = "VARCHAR2(32 BYTE)",
                                    .IsNullable = True
                                },
                                New DbColumnDefinition With {
                                    .Name = "UPDATED_AT",
                                    .DataType = "TIMESTAMP(6)",
                                    .DefaultValue = "CURRENT_TIMESTAMP",
                                    .IsNullable = True
                                }
                            },
                            "LOCAL",
                            kioskID) Then

                            Throw New Exception(
                                "Failed to prepare local table: " & tableName)

                        End If

                    End If

                Else

                    LogProgress("Local structure OK.")

                End If

                '-----------------------------------------
                ' VALIDATE CLOUD STRUCTURE
                '-----------------------------------------

                LogProgress("Validating cloud structure...")

                If Not ValidateCloudColumns(
                    tableName,
                    requiredColumns) Then

                    Throw New Exception(
                        "Cloud table structure incompatible: " & tableName)

                End If

                LogProgress("Cloud structure OK.")

            Next

            LogProgress("All 23 tables validated.")

            '-----------------------------------------
            ' DRY RUN
            '-----------------------------------------

            If dryRun Then

                LogProgress("")
                LogProgress("========== DRY RUN RESULTS ==========")

                For i As Integer = 1 To 23

                    Dim tableName As String = "BTN_POS" & i

                    Dim localMetadata As List(Of DbColumnMetadata) =
                        GetTableMetadata(LocalConn, tableName)

                    Dim hasKioskID As Boolean =
                        localMetadata.Any(
                            Function(c) c.Name.Equals(
                                "KIOSKID",
                                StringComparison.OrdinalIgnoreCase))

                    Dim localCount As Integer = 0
                    Dim cloudCount As Integer = 0

                    '-----------------------------------------
                    ' LOCAL COUNT
                    '-----------------------------------------

                    Dim localSQL As String

                    If hasKioskID Then
                        localSQL =
                            "SELECT COUNT(*) FROM " & tableName &
                            " WHERE KIOSKID = :P_KIOSKID"
                    Else
                        ' Adding KIOSKID with DEFAULT kioskID
                        ' will assign existing rows to this kiosk.
                        localSQL =
                            "SELECT COUNT(*) FROM " & tableName
                    End If

                    Using cmd As New OracleCommand(localSQL, LocalConn)

                        cmd.BindByName = True

                        If hasKioskID Then

                            cmd.Parameters.Add(
                                "P_KIOSKID",
                                OracleDbType.Varchar2
                            ).Value = kioskID

                        End If

                        localCount = Convert.ToInt32(cmd.ExecuteScalar())

                    End Using

                    '-----------------------------------------
                    ' CLOUD COUNT
                    '-----------------------------------------

                    Using cmd As New OracleCommand(
                        "SELECT COUNT(*) FROM " & tableName &
                        " WHERE KIOSKID = :P_KIOSKID",
                        CloudConn)

                        cmd.BindByName = True

                        cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2
                        ).Value = kioskID

                        cloudCount = Convert.ToInt32(cmd.ExecuteScalar())

                    End Using

                    totalLocalRecords += localCount
                    totalDeleted += cloudCount

                    LogProgress("------------------------------------")
                    LogProgress("Table: " & tableName)
                    LogProgress("Local records: " & localCount)
                    LogProgress("Cloud records to delete: " & cloudCount)
                    LogProgress("Cloud records to insert: " & localCount)

                Next

                LogProgress("====================================")
                LogProgress("DRY RUN COMPLETED")
                LogProgress("Tables checked: 23")
                LogProgress("Total local records: " & totalLocalRecords)
                LogProgress("Cloud records to delete: " & totalDeleted)
                LogProgress("Cloud records to insert: " & totalLocalRecords)
                LogProgress("NO DATABASE RECORDS WERE MODIFIED.")
                LogProgress("====================================")

                Return True

            End If

            '-----------------------------------------
            ' ACTUAL SYNCHRONIZATION
            '-----------------------------------------

            LogProgress("")
            LogProgress("========== ACTUAL SYNCHRONIZATION ==========")

            ' Prepare local structures now.
            ' Dry run never reaches this section.

            For i As Integer = 1 To 23

                Dim tableName As String = "BTN_POS" & i

                If Not EnsureTableColumns(
                    LocalConn,
                    tableName,
                    New List(Of DbColumnDefinition) From {
                        New DbColumnDefinition With {
                            .Name = "KIOSKID",
                            .DataType = "VARCHAR2(32 BYTE)",
                            .IsNullable = True
                        },
                        New DbColumnDefinition With {
                            .Name = "UPDATED_AT",
                            .DataType = "TIMESTAMP(6)",
                            .DefaultValue = "CURRENT_TIMESTAMP",
                            .IsNullable = True
                        }
                    },
                    "LOCAL",
                    kioskID) Then

                    Throw New Exception(
                        "Failed to prepare local table: " & tableName)

                End If

            Next

            '-----------------------------------------
            ' CLOUD TRANSACTION
            '-----------------------------------------

            Using transaction As OracleTransaction =
                CloudConn.BeginTransaction()

                Try

                    For i As Integer = 1 To 23

                        Dim tableName As String = "BTN_POS" & i

                        LogProgress("------------------------------------")
                        LogProgress("Synchronizing: " & tableName)

                        '-----------------------------------------
                        ' READ LOCAL RECORDS
                        '-----------------------------------------

                        Dim localData As New DataTable()

                        Using cmd As New OracleCommand(
                            "SELECT DISP_NAME, IS_VISIBLE, KIOSKID, UPDATED_AT " &
                            "FROM " & tableName &
                            " WHERE KIOSKID = :P_KIOSKID",
                            LocalConn)

                            cmd.BindByName = True

                            cmd.Parameters.Add(
                                "P_KIOSKID",
                                OracleDbType.Varchar2
                            ).Value = kioskID

                            Using adapter As New OracleDataAdapter(cmd)
                                adapter.Fill(localData)
                            End Using

                        End Using

                        LogProgress(
                            "Local records found: " & localData.Rows.Count)

                        '-----------------------------------------
                        ' DELETE CLOUD RECORDS FOR THIS KIOSK
                        '-----------------------------------------

                        Using cmd As New OracleCommand(
                            "DELETE FROM " & tableName &
                            " WHERE KIOSKID = :P_KIOSKID",
                            CloudConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                                "P_KIOSKID",
                                OracleDbType.Varchar2
                            ).Value = kioskID

                            Dim deleted As Integer =
                                cmd.ExecuteNonQuery()

                            totalDeleted += deleted

                            LogProgress(
                                "Cloud records deleted: " & deleted)

                        End Using

                        '-----------------------------------------
                        ' INSERT LOCAL RECORDS
                        '-----------------------------------------

                        If localData.Rows.Count > 0 Then

                            Dim insertSQL As String =
                                "INSERT INTO " & tableName &
                                " (DISP_NAME, IS_VISIBLE, KIOSKID, UPDATED_AT) " &
                                "VALUES (:P_DISP_NAME, :P_IS_VISIBLE, " &
                                ":P_KIOSKID, :P_UPDATED_AT)"

                            Using cmd As New OracleCommand(
                                insertSQL,
                                CloudConn)

                                cmd.Transaction = transaction
                                cmd.BindByName = True

                                cmd.Parameters.Add(
                                    "P_DISP_NAME",
                                    OracleDbType.Varchar2,
                                    12)

                                cmd.Parameters.Add(
                                    "P_IS_VISIBLE",
                                    OracleDbType.Int16)

                                cmd.Parameters.Add(
                                    "P_KIOSKID",
                                    OracleDbType.Varchar2,
                                    32)

                                cmd.Parameters.Add(
                                    "P_UPDATED_AT",
                                    OracleDbType.TimeStamp)

                                For Each row As DataRow In localData.Rows

                                    cmd.Parameters("P_DISP_NAME").Value =
                                        If(row.IsNull("DISP_NAME"),
                                           DBNull.Value,
                                           row("DISP_NAME"))

                                    cmd.Parameters("P_IS_VISIBLE").Value =
                                        If(row.IsNull("IS_VISIBLE"),
                                           DBNull.Value,
                                           row("IS_VISIBLE"))

                                    cmd.Parameters("P_KIOSKID").Value =
                                        If(row.IsNull("KIOSKID"),
                                           DBNull.Value,
                                           row("KIOSKID"))

                                    cmd.Parameters("P_UPDATED_AT").Value =
                                        If(row.IsNull("UPDATED_AT"),
                                           DBNull.Value,
                                           row("UPDATED_AT"))

                                    cmd.ExecuteNonQuery()

                                    totalInserted += 1

                                Next

                            End Using

                        End If

                        LogProgress(
                            "Cloud records inserted: " & localData.Rows.Count)

                    Next

                    '-----------------------------------------
                    ' COMMIT ALL TABLES
                    '-----------------------------------------

                    transaction.Commit()

                Catch

                    transaction.Rollback()
                    Throw

                End Try

            End Using

            '-----------------------------------------
            ' FINAL SUMMARY
            '-----------------------------------------

            LogProgress("============================================")
            LogProgress("BTN_POS SYNCHRONIZATION COMPLETED")
            LogProgress("Tables processed: 23")
            LogProgress("Cloud records deleted: " & totalDeleted)
            LogProgress("Cloud records inserted: " & totalInserted)
            LogProgress("============================================")

            Return True

        Catch ex As Exception

            LogProgress("BTN_POS SYNCHRONIZATION FAILED.")
            LogProgress(ex.Message)

            Return False

        End Try

    End Function

    Private Function GetSuppliersColumns() As List(Of DbColumnDefinition)

        Return New List(Of DbColumnDefinition) From {
        New DbColumnDefinition With {.Name = "UUID", .DataType = "VARCHAR2(32 BYTE)", .IsNullable = False},
        New DbColumnDefinition With {.Name = "S_NAME", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "PHONE_1", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "PHONE_2", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "EMAIL", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "CONTACT_NAME", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "MON", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "TUE", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "WED", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "THU", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "FRI", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "NOTES", .DataType = "VARCHAR2(4000 BYTE)"},
        New DbColumnDefinition With {.Name = "WEB", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "ISDEFAULT", .DataType = "NUMBER(1,0)"},
        New DbColumnDefinition With {.Name = "KIOSKID", .DataType = "VARCHAR2(32 BYTE)"},
        New DbColumnDefinition With {.Name = "UPDATED_AT", .DataType = "TIMESTAMP(6)", .DefaultValue = "CURRENT_TIMESTAMP"},
        New DbColumnDefinition With {.Name = "ISDELETED", .DataType = "NUMBER(1,0)", .DefaultValue = "0"}
    }

    End Function

    Private Function ValidateSupplierDependencies() As Boolean

        Try

            For Each tableName As String In {"INVOICES", "PRODUCTS"}

                Dim metadata As List(Of DbColumnMetadata) =
                GetTableMetadata(LocalConn, tableName)

                If metadata Is Nothing OrElse metadata.Count = 0 Then

                    LogProgress("Missing local table: " & tableName)
                    Return False

                End If

                Dim columns As New HashSet(Of String)(
                metadata.Select(Function(c) c.Name),
                StringComparer.OrdinalIgnoreCase)

                If Not columns.Contains("SUPPLIER_ID") Then

                    LogProgress(
                    tableName & " is missing SUPPLIER_ID.")

                    Return False

                End If

            Next

            Return True

        Catch ex As Exception

            LogProgress(
            "Supplier dependency validation failed: " & ex.Message)

            Return False

        End Try

    End Function

    Private Function SyncSuppliers(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Dim cloudSuppliers As New Dictionary(Of String, HashSet(Of String))(
        StringComparer.OrdinalIgnoreCase)

        Dim localSuppliers As New List(Of String)
        Dim conflicts As New List(Of String)

        Dim totalLocal As Integer = 0
        Dim totalCloud As Integer = 0

        Dim missingKioskID As Integer = 0
        Dim missingUpdatedAt As Integer = 0
        Dim missingIsDeleted As Integer = 0

        Dim totalInvoiceReferences As Integer = 0
        Dim totalProductReferences As Integer = 0

        Dim migratedCount As Integer = 0
        Dim migratedInvoices As Integer = 0
        Dim migratedProducts As Integer = 0

        Dim migrationErrors As Integer = 0

        Try

            LogProgress("========== SUPPLIERS SYNCHRONIZATION ==========")

            LogProgress(
            If(dryRun,
               "MODE: DRY RUN - NO DATABASE CHANGES",
               "MODE: ACTUAL EXECUTION"))

            LogProgress("KIOSKID: " & kioskID)

            '==================================================
            ' 1. CHECK LOCAL STRUCTURE
            '==================================================

            LogProgress("Checking local SUPPLIERS structure...")

            Dim localMetadata As List(Of DbColumnMetadata) =
            GetTableMetadata(LocalConn, "SUPPLIERS")

            If localMetadata Is Nothing OrElse localMetadata.Count = 0 Then

                Throw New Exception(
                "Local SUPPLIERS table does not exist.")

            End If

            Dim localColumns As New HashSet(Of String)(
            localMetadata.Select(Function(c) c.Name),
            StringComparer.OrdinalIgnoreCase)

            ' Validate original columns.

            Dim originalColumns As String() = {
            "UUID",
            "S_NAME",
            "PHONE_1",
            "PHONE_2",
            "EMAIL",
            "CONTACT_NAME",
            "MON",
            "TUE",
            "WED",
            "THU",
            "FRI",
            "NOTES",
            "WEB",
            "ISDEFAULT"
        }

            For Each columnName As String In originalColumns

                If Not localColumns.Contains(columnName) Then

                    Throw New Exception(
                    "Required local SUPPLIERS column missing: " &
                    columnName)

                End If

            Next

            '==================================================
            ' 2. VALIDATE DEPENDENCIES
            '==================================================

            If Not ValidateSupplierDependencies() Then

                Throw New Exception(
                "Supplier dependency validation failed.")

            End If

            '==================================================
            ' 3. IDENTIFY MISSING COLUMNS
            '==================================================

            Dim missingColumns As New List(Of String)

            If Not localColumns.Contains("KIOSKID") Then
                missingColumns.Add("KIOSKID")
            End If

            If Not localColumns.Contains("UPDATED_AT") Then
                missingColumns.Add("UPDATED_AT")
            End If

            If Not localColumns.Contains("ISDELETED") Then
                missingColumns.Add("ISDELETED")
            End If

            If missingColumns.Count > 0 Then

                LogProgress(
                "Missing local columns: " &
                String.Join(", ", missingColumns))

            Else

                LogProgress("All required local columns exist.")

            End If

            '==================================================
            ' 4. CHECK EXISTING NULL VALUES
            '==================================================

            If localColumns.Contains("KIOSKID") Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM SUPPLIERS WHERE KIOSKID IS NULL",
                LocalConn)

                    missingKioskID =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            End If

            If localColumns.Contains("UPDATED_AT") Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM SUPPLIERS WHERE UPDATED_AT IS NULL",
                LocalConn)

                    missingUpdatedAt =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            End If

            If localColumns.Contains("ISDELETED") Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM SUPPLIERS WHERE ISDELETED IS NULL",
                LocalConn)

                    missingIsDeleted =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

            End If

            '==================================================
            ' 5. PREPARE LOCAL STRUCTURE
            '==================================================

            If Not dryRun Then

                LogProgress("Preparing local SUPPLIERS structure...")

                If Not EnsureTableColumns(
                LocalConn,
                "SUPPLIERS",
                GetSuppliersColumns(),
                "LOCAL",
                kioskID) Then

                    Throw New Exception(
                    "Failed to prepare local SUPPLIERS structure.")

                End If

                ' Refresh metadata.

                localMetadata =
                GetTableMetadata(LocalConn, "SUPPLIERS")

                localColumns = New HashSet(Of String)(
                localMetadata.Select(Function(c) c.Name),
                StringComparer.OrdinalIgnoreCase)

                '------------------------------------------
                ' POPULATE MISSING KIOSKID
                '------------------------------------------

                Using cmd As New OracleCommand(
                "UPDATE SUPPLIERS " &
                "SET KIOSKID = :P_KIOSKID " &
                "WHERE KIOSKID IS NULL",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress(
                    "KIOSKIDs populated: " & affected)

                End Using

                '------------------------------------------
                ' POPULATE MISSING UPDATED_AT
                '------------------------------------------

                Using cmd As New OracleCommand(
                "UPDATE SUPPLIERS " &
                "SET UPDATED_AT = SYSTIMESTAMP " &
                "WHERE UPDATED_AT IS NULL",
                LocalConn)

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress(
                    "UPDATED_AT populated: " & affected)

                End Using

                '------------------------------------------
                ' POPULATE MISSING ISDELETED
                '------------------------------------------

                Using cmd As New OracleCommand(
                "UPDATE SUPPLIERS " &
                "SET ISDELETED = 0 " &
                "WHERE ISDELETED IS NULL",
                LocalConn)

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress(
                    "ISDELETED populated: " & affected)

                End Using

            Else

                LogProgress(
                "DRY RUN: Local schema changes and population skipped.")

            End If

            '==================================================
            ' 6. VALIDATE FINAL LOCAL STRUCTURE
            '==================================================

            For Each columnName As String In {
            "UUID",
            "KIOSKID",
            "UPDATED_AT",
            "ISDELETED"
        }

                If Not localColumns.Contains(columnName) Then

                    If Not dryRun Then

                        Throw New Exception(
                        "Local SUPPLIERS is missing " & columnName)

                    End If

                End If

            Next

            '==================================================
            ' 7. VALIDATE CLOUD STRUCTURE
            '==================================================

            LogProgress("Validating cloud SUPPLIERS structure...")

            If Not ValidateCloudColumns(
            "SUPPLIERS",
            GetSuppliersColumns()) Then

                Throw New Exception(
                "Cloud SUPPLIERS structure is incompatible.")

            End If

            LogProgress("Cloud SUPPLIERS structure OK.")

            '==================================================
            ' 8. READ LOCAL SUPPLIERS
            '==================================================

            LogProgress("Reading local suppliers...")

            Dim localSQL As String

            If localColumns.Contains("KIOSKID") Then

                localSQL =
                "SELECT UUID FROM SUPPLIERS " &
                "WHERE KIOSKID = :P_KIOSKID"

            Else

                ' Dry Run when KIOSKID does not exist yet.
                ' All local records will receive this KIOSKID.

                localSQL =
                "SELECT UUID FROM SUPPLIERS"

            End If

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True

                If localColumns.Contains("KIOSKID") Then

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                End If

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If IsDBNull(reader("UUID")) Then

                            Throw New Exception(
                            "A local supplier has a NULL UUID.")

                        End If

                        Dim uuid As String =
                        Convert.ToString(reader("UUID")).Trim()

                        If String.IsNullOrWhiteSpace(uuid) Then

                            Throw New Exception(
                            "A local supplier has an empty UUID.")

                        End If

                        localSuppliers.Add(uuid)

                    End While

                End Using

            End Using

            totalLocal = localSuppliers.Count

            LogProgress(
            "Local suppliers: " &
            totalLocal.ToString("N0"))

            '==================================================
            ' 9. READ CLOUD SUPPLIERS
            '==================================================

            LogProgress("Reading cloud suppliers...")

            Using cmd As New OracleCommand(
            "SELECT UUID, KIOSKID FROM SUPPLIERS",
            CloudConn)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        Dim uuid As String =
                        Convert.ToString(reader("UUID")).Trim()

                        Dim cloudKioskID As String = ""

                        If Not IsDBNull(reader("KIOSKID")) Then

                            cloudKioskID =
                            Convert.ToString(reader("KIOSKID")).Trim()

                        End If

                        If Not cloudSuppliers.ContainsKey(uuid) Then

                            cloudSuppliers.Add(
                            uuid,
                            New HashSet(Of String)(
                                StringComparer.OrdinalIgnoreCase))

                        End If

                        cloudSuppliers(uuid).Add(cloudKioskID)

                    End While

                End Using

            End Using

            totalCloud = cloudSuppliers.Values.Sum(
            Function(x) x.Count)

            LogProgress(
            "Cloud supplier records: " &
            totalCloud.ToString("N0"))

            '==================================================
            ' 10. DETECT UUID CONFLICTS
            '==================================================

            LogProgress("Checking UUID conflicts...")

            For Each uuid As String In localSuppliers

                If cloudSuppliers.ContainsKey(uuid) Then

                    ' UUID exists under another kiosk,
                    ' but does not exist under selected kiosk.

                    If Not cloudSuppliers(uuid).Contains(kioskID) Then

                        conflicts.Add(uuid)

                    End If

                End If

            Next

            LogProgress(
            "UUID conflicts found: " &
            conflicts.Count)

            '==================================================
            ' 11. COUNT LOCAL DEPENDENCIES
            '==================================================

            For Each uuid As String In conflicts

                Dim invoiceCount As Integer = 0
                Dim productCount As Integer = 0

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM INVOICES " &
                "WHERE SUPPLIER_ID = :P_UUID",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_UUID",
                    OracleDbType.Varchar2
                ).Value = uuid

                    invoiceCount =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM PRODUCTS " &
                "WHERE SUPPLIER_ID = :P_UUID",
                LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_UUID",
                    OracleDbType.Varchar2
                ).Value = uuid

                    productCount =
                    Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                totalInvoiceReferences += invoiceCount
                totalProductReferences += productCount

                LogProgress("------------------------------------")
                LogProgress("Conflicting supplier: " & uuid)
                LogProgress("Invoice references: " & invoiceCount)
                LogProgress("Product references: " & productCount)

            Next

            '==================================================
            ' 12. DRY RUN REPORT
            '==================================================

            If dryRun Then

                LogProgress("")
                LogProgress("========== SUPPLIERS DRY RUN ==========")

                LogProgress("KIOSKID: " & kioskID)

                LogProgress("Local suppliers: " & totalLocal)
                LogProgress("Cloud suppliers: " & totalCloud)

                LogProgress("Missing columns: " &
                        If(missingColumns.Count = 0,
                           "None",
                           String.Join(", ", missingColumns)))

                LogProgress("Missing KIOSKIDs: " & missingKioskID)
                LogProgress("Missing UPDATED_AT: " & missingUpdatedAt)
                LogProgress("Missing ISDELETED: " & missingIsDeleted)

                LogProgress("UUID conflicts: " & conflicts.Count)

                LogProgress(
                "Invoice references to migrate: " &
                totalInvoiceReferences)

                LogProgress(
                "Product references to migrate: " &
                totalProductReferences)

                LogProgress("NO DATABASE CHANGES WERE MADE.")

                LogProgress("======================================")

                Return True

            End If

            '==================================================
            ' 13. MIGRATE CONFLICTING SUPPLIERS
            '==================================================

            For Each oldUUID As String In conflicts

                Dim newUUID As String

                Do

                    newUUID =
                    Guid.NewGuid().ToString("N").ToUpperInvariant()

                Loop While localSuppliers.Contains(newUUID) OrElse
                       cloudSuppliers.ContainsKey(newUUID)

                Dim transaction As OracleTransaction = Nothing

                Try

                    LogProgress("------------------------------------")
                    LogProgress("Migrating supplier: " & oldUUID)
                    LogProgress("New UUID: " & newUUID)

                    transaction = LocalConn.BeginTransaction()

                    '------------------------------------------
                    ' LOCK ORIGINAL SUPPLIER
                    '------------------------------------------

                    Using cmd As New OracleCommand(
                    "SELECT UUID FROM SUPPLIERS " &
                    "WHERE UUID = :P_OLD_UUID " &
                    "AND KIOSKID = :P_KIOSKID FOR UPDATE",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        Dim result = cmd.ExecuteScalar()

                        If result Is Nothing OrElse result Is DBNull.Value Then

                            Throw New Exception(
                            "Original supplier not found for selected KIOSKID.")

                        End If

                    End Using

                    '------------------------------------------
                    ' INSERT NEW SUPPLIER
                    '------------------------------------------

                    Dim insertSQL As String =
                    "INSERT INTO SUPPLIERS (" &
                    "UUID,S_NAME,PHONE_1,PHONE_2,EMAIL,CONTACT_NAME," &
                    "MON,TUE,WED,THU,FRI,NOTES,WEB,ISDEFAULT," &
                    "KIOSKID,UPDATED_AT,ISDELETED" &
                    ") SELECT " &
                    ":P_NEW_UUID,S_NAME,PHONE_1,PHONE_2,EMAIL,CONTACT_NAME," &
                    "MON,TUE,WED,THU,FRI,NOTES,WEB,ISDEFAULT," &
                    "KIOSKID,SYSTIMESTAMP,ISDELETED " &
                    "FROM SUPPLIERS " &
                    "WHERE UUID = :P_OLD_UUID " &
                    "AND KIOSKID = :P_KIOSKID"

                    Using cmd As New OracleCommand(insertSQL, LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_NEW_UUID",
                        OracleDbType.Varchar2
                    ).Value = newUUID

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        If cmd.ExecuteNonQuery() <> 1 Then

                            Throw New Exception(
                            "Failed to insert replacement supplier.")

                        End If

                    End Using

                    LogProgress("Replacement supplier inserted.")

                    '------------------------------------------
                    ' UPDATE INVOICES
                    '------------------------------------------

                    Dim invoicesUpdated As Integer

                    Using cmd As New OracleCommand(
                    "UPDATE INVOICES " &
                    "SET SUPPLIER_ID = :P_NEW_UUID " &
                    "WHERE SUPPLIER_ID = :P_OLD_UUID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_NEW_UUID",
                        OracleDbType.Varchar2
                    ).Value = newUUID

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        invoicesUpdated = cmd.ExecuteNonQuery()

                    End Using

                    LogProgress(
                    "Invoice references updated: " &
                    invoicesUpdated)

                    '------------------------------------------
                    ' UPDATE PRODUCTS
                    '------------------------------------------

                    Dim productsUpdated As Integer

                    Using cmd As New OracleCommand(
                    "UPDATE PRODUCTS " &
                    "SET SUPPLIER_ID = :P_NEW_UUID " &
                    "WHERE SUPPLIER_ID = :P_OLD_UUID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_NEW_UUID",
                        OracleDbType.Varchar2
                    ).Value = newUUID

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        productsUpdated = cmd.ExecuteNonQuery()

                    End Using

                    LogProgress(
                    "Product references updated: " &
                    productsUpdated)

                    '------------------------------------------
                    ' VERIFY OLD REFERENCES
                    '------------------------------------------

                    For Each tableName As String In {
                    "INVOICES",
                    "PRODUCTS"
                }

                        Using cmd As New OracleCommand(
                        "SELECT COUNT(*) FROM " & tableName &
                        " WHERE SUPPLIER_ID = :P_OLD_UUID",
                        LocalConn)

                            cmd.Transaction = transaction
                            cmd.BindByName = True

                            cmd.Parameters.Add(
                            "P_OLD_UUID",
                            OracleDbType.Varchar2
                        ).Value = oldUUID

                            Dim remaining As Integer =
                            Convert.ToInt32(cmd.ExecuteScalar())

                            If remaining > 0 Then

                                Throw New Exception(
                                "Old supplier references remain in " &
                                tableName & ": " & remaining)

                            End If

                        End Using

                    Next

                    '------------------------------------------
                    ' DELETE ORIGINAL SUPPLIER
                    '------------------------------------------

                    Using cmd As New OracleCommand(
                    "DELETE FROM SUPPLIERS " &
                    "WHERE UUID = :P_OLD_UUID " &
                    "AND KIOSKID = :P_KIOSKID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_OLD_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        If cmd.ExecuteNonQuery() <> 1 Then

                            Throw New Exception(
                            "Could not delete original supplier.")

                        End If

                    End Using

                    '------------------------------------------
                    ' VERIFY ORIGINAL SUPPLIER REMOVED
                    '------------------------------------------

                    Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM SUPPLIERS " &
                    "WHERE UUID = :P_UUID AND KIOSKID = :P_KIOSKID",
                    LocalConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "P_UUID",
                        OracleDbType.Varchar2
                    ).Value = oldUUID

                        cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                        If Convert.ToInt32(cmd.ExecuteScalar()) <> 0 Then

                            Throw New Exception(
                            "Original supplier still exists.")

                        End If

                    End Using

                    '------------------------------------------
                    ' COMMIT LOCAL TRANSACTION
                    '------------------------------------------

                    transaction.Commit()

                    migratedCount += 1
                    migratedInvoices += invoicesUpdated
                    migratedProducts += productsUpdated

                    LogProgress("Supplier migration committed successfully.")
                    LogProgress("Old UUID: " & oldUUID)
                    LogProgress("New UUID: " & newUUID)

                Catch ex As Exception

                    migrationErrors += 1

                    LogProgress(
                    "SUPPLIER MIGRATION ERROR: " & oldUUID)

                    LogProgress(ex.Message)

                    If transaction IsNot Nothing Then

                        Try

                            transaction.Rollback()

                            LogProgress("Local transaction rolled back.")

                        Catch rollbackEx As Exception

                            LogProgress(
                            "Rollback error: " &
                            rollbackEx.Message)

                        End Try

                    End If

                Finally

                    If transaction IsNot Nothing Then
                        transaction.Dispose()
                    End If

                End Try

            Next

            '==================================================
            ' 14. STOP IF MIGRATION ERRORS
            '==================================================

            If migrationErrors > 0 OrElse
           migratedCount <> conflicts.Count Then

                Throw New Exception(
                "Supplier conflict migration was not completed. " &
                "Cloud synchronization cancelled.")

            End If

            '==================================================
            ' 15. VERIFY LOCAL SUPPLIER DATA
            '==================================================

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM SUPPLIERS " &
            "WHERE KIOSKID = :P_KIOSKID " &
            "AND (UUID IS NULL OR UPDATED_AT IS NULL OR ISDELETED IS NULL)",
            LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "P_KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

                Dim remaining As Integer =
                Convert.ToInt32(cmd.ExecuteScalar())

                If remaining > 0 Then

                    Throw New Exception(
                    remaining &
                    " suppliers still have missing synchronization values.")

                End If

            End Using

            '==================================================
            ' 16. SYNCHRONIZE SUPPLIERS TO CLOUD
            '==================================================

            LogProgress("------------------------------------")
            LogProgress("Starting SUPPLIERS cloud synchronization...")

            If Not SyncTableToCloud(
            "SUPPLIERS",
            "UUID",
            "KIOSKID",
            kioskID) Then

                Throw New Exception(
                "SUPPLIERS cloud synchronization failed.")

            End If

            '==================================================
            ' 17. FINAL REPORT
            '==================================================

            LogProgress("======================================")
            LogProgress("SUPPLIERS SYNCHRONIZATION COMPLETED")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Local suppliers: " & totalLocal)
            LogProgress("UUID conflicts migrated: " & migratedCount)
            LogProgress("Invoice references updated: " & migratedInvoices)
            LogProgress("Product references updated: " & migratedProducts)
            LogProgress("Cloud synchronization: SUPPLIERS ONLY")
            LogProgress("======================================")

            Return True

        Catch ex As Exception

            LogProgress("SUPPLIERS SYNCHRONIZATION FAILED.")
            LogProgress(ex.Message)

            Return False

        End Try

    End Function


    Private Function GetBtnPosDetColumns() As List(Of DbColumnDefinition)

        Return New List(Of DbColumnDefinition) From {
        New DbColumnDefinition With {
            .Name = "PRODUCT_SERNO",
            .DataType = "NUMBER(10,0)"
        },
        New DbColumnDefinition With {
            .Name = "DISPLAY_DESC",
            .DataType = "VARCHAR2(23 BYTE)"
        },
        New DbColumnDefinition With {
            .Name = "SEQNO",
            .DataType = "NUMBER(3,0)"
        },
        New DbColumnDefinition With {
            .Name = "KIOSKID",
            .DataType = "VARCHAR2(32 BYTE)"
        },
        New DbColumnDefinition With {
            .Name = "PRODUCT_UUID",
            .DataType = "VARCHAR2(32 BYTE)"
        },
        New DbColumnDefinition With {
            .Name = "UPDATED_AT",
            .DataType = "TIMESTAMP(6)",
            .DefaultValue = "CURRENT_TIMESTAMP"
        }
    }

    End Function

    Private Function SyncBtnPosDetTables(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Const TABLE_COUNT As Integer = 23

        Dim totalLocal As Integer = 0
        Dim totalCloudDeleted As Integer = 0
        Dim totalInserted As Integer = 0
        Dim totalProductUUIDsUpdated As Integer = 0
        Dim totalUnmatchedProducts As Integer = 0

        Dim cloudTransaction As OracleTransaction = Nothing

        Try

            LogProgress("========== BTN_POS_DET SYNCHRONIZATION ==========")

            LogProgress("KIOSKID: " & kioskID)

            LogProgress(
                If(dryRun,
                   "MODE: DRY RUN - NO DATABASE CHANGES",
                   "MODE: ACTUAL EXECUTION"))

            Dim tableNames As New List(Of String)

            For i As Integer = 1 To TABLE_COUNT
                tableNames.Add("BTN_POS" & i & "_DET")
            Next

            '==================================================
            ' 1. CHECK PRODUCTS STRUCTURE
            '==================================================

            Dim productMetadata As List(Of DbColumnMetadata) =
                GetTableMetadata(LocalConn, "PRODUCTS")

            If productMetadata Is Nothing OrElse
               productMetadata.Count = 0 Then

                Throw New Exception("Local PRODUCTS table does not exist.")

            End If

            Dim productColumns As New HashSet(Of String)(
                productMetadata.Select(Function(c) c.Name),
                StringComparer.OrdinalIgnoreCase)

            For Each requiredColumn As String In
                {"SERNO", "UUID", "KIOSKID"}

                If Not productColumns.Contains(requiredColumn) Then

                    Throw New Exception(
                        "PRODUCTS is missing required column: " &
                        requiredColumn)

                End If

            Next

            '==================================================
            ' 2. CHECK ALL TABLES AND CLOUD STRUCTURE
            '==================================================

            LogProgress("Checking all 23 detail tables...")

            Dim localMetadata As New Dictionary(
                Of String, List(Of DbColumnMetadata))(
                StringComparer.OrdinalIgnoreCase)

            Dim localHasKiosk As New Dictionary(
                Of String, Boolean)(
                StringComparer.OrdinalIgnoreCase)

            Dim localHasProductUUID As New Dictionary(
                Of String, Boolean)(
                StringComparer.OrdinalIgnoreCase)

            Dim localHasUpdatedAt As New Dictionary(
                Of String, Boolean)(
                StringComparer.OrdinalIgnoreCase)

            Dim localCounts As New Dictionary(
                Of String, Integer)(
                StringComparer.OrdinalIgnoreCase)

            Dim cloudCounts As New Dictionary(
                Of String, Integer)(
                StringComparer.OrdinalIgnoreCase)

            Dim unmatchedCounts As New Dictionary(
                Of String, Integer)(
                StringComparer.OrdinalIgnoreCase)

            Dim uuidUpdateCounts As New Dictionary(
                Of String, Integer)(
                StringComparer.OrdinalIgnoreCase)

            Dim missingColumnReport As New Dictionary(
                Of String, List(Of String))(
                StringComparer.OrdinalIgnoreCase)

            For Each tableName As String In tableNames

                LogProgress("Checking " & tableName & "...")

                '------------------------------------------
                ' LOCAL METADATA
                '------------------------------------------

                Dim metadata As List(Of DbColumnMetadata) =
                    GetTableMetadata(LocalConn, tableName)

                If metadata Is Nothing OrElse metadata.Count = 0 Then

                    Throw New Exception(
                        "Local table not found: " & tableName)

                End If

                localMetadata(tableName) = metadata

                Dim columns As New HashSet(Of String)(
                    metadata.Select(Function(c) c.Name),
                    StringComparer.OrdinalIgnoreCase)

                For Each requiredColumn As String In
                    {"PRODUCT_SERNO", "DISPLAY_DESC", "SEQNO"}

                    If Not columns.Contains(requiredColumn) Then

                        Throw New Exception(
                            tableName &
                            " is missing required column: " &
                            requiredColumn)

                    End If

                Next

                localHasKiosk(tableName) =
                    columns.Contains("KIOSKID")

                localHasProductUUID(tableName) =
                    columns.Contains("PRODUCT_UUID")

                localHasUpdatedAt(tableName) =
                    columns.Contains("UPDATED_AT")

                Dim missing As New List(Of String)

                If Not localHasKiosk(tableName) Then
                    missing.Add("KIOSKID")
                End If

                If Not localHasProductUUID(tableName) Then
                    missing.Add("PRODUCT_UUID")
                End If

                If Not localHasUpdatedAt(tableName) Then
                    missing.Add("UPDATED_AT")
                End If

                missingColumnReport(tableName) = missing

                '------------------------------------------
                ' CLOUD STRUCTURE
                '------------------------------------------

                If Not ValidateCloudColumns(
                    tableName,
                    GetBtnPosDetColumns()) Then

                    Throw New Exception(
                        "Cloud structure validation failed: " &
                        tableName)

                End If

                '------------------------------------------
                ' LOCAL COUNT
                '------------------------------------------

                Dim localSQL As String

                If localHasKiosk(tableName) Then

                    localSQL =
                        "SELECT COUNT(*) FROM " & tableName &
                        " WHERE KIOSKID = :P_KIOSKID"

                Else

                    localSQL =
                        "SELECT COUNT(*) FROM " & tableName

                End If

                Using cmd As New OracleCommand(localSQL, LocalConn)

                    cmd.BindByName = True

                    If localHasKiosk(tableName) Then

                        cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2
                        ).Value = kioskID

                    End If

                    localCounts(tableName) =
                        Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                totalLocal += localCounts(tableName)

                '------------------------------------------
                ' CLOUD COUNT
                '------------------------------------------

                Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM " & tableName &
                    " WHERE KIOSKID = :P_KIOSKID",
                    CloudConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    cloudCounts(tableName) =
                        Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                '------------------------------------------
                ' UNMATCHED PRODUCTS
                '------------------------------------------

                Dim kioskCondition As String

                If localHasKiosk(tableName) Then

                    kioskCondition = "D.KIOSKID = :P_KIOSKID"

                Else

                    kioskCondition = "1 = 1"

                End If

                Dim unmatchedSQL As String =
                    "SELECT COUNT(*) " &
                    "FROM " & tableName & " D " &
                    "LEFT JOIN PRODUCTS P " &
                    "ON P.SERNO = D.PRODUCT_SERNO " &
                    "AND P.KIOSKID = :P_PRODUCT_KIOSK " &
                    "WHERE " & kioskCondition &
                    " AND (P.SERNO IS NULL OR P.UUID IS NULL)"

                Using cmd As New OracleCommand(
                    unmatchedSQL,
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_PRODUCT_KIOSK",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    If localHasKiosk(tableName) Then

                        cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2
                        ).Value = kioskID

                    End If

                    unmatchedCounts(tableName) =
                        Convert.ToInt32(cmd.ExecuteScalar())

                End Using

                totalUnmatchedProducts += unmatchedCounts(tableName)

                '------------------------------------------
                ' PRODUCT UUID UPDATE COUNT
                '------------------------------------------

                If localHasProductUUID(tableName) Then

                    Dim updateUUIDSQL As String =
                        "SELECT COUNT(*) " &
                        "FROM " & tableName & " D " &
                        "INNER JOIN PRODUCTS P " &
                        "ON P.SERNO = D.PRODUCT_SERNO " &
                        "AND P.KIOSKID = :P_PRODUCT_KIOSK " &
                        "WHERE " & kioskCondition &
                        " AND (D.PRODUCT_UUID IS NULL " &
                        "OR D.PRODUCT_UUID <> P.UUID)"

                    Using cmd As New OracleCommand(
                        updateUUIDSQL,
                        LocalConn)

                        cmd.BindByName = True

                        cmd.Parameters.Add(
                            "P_PRODUCT_KIOSK",
                            OracleDbType.Varchar2
                        ).Value = kioskID

                        If localHasKiosk(tableName) Then

                            cmd.Parameters.Add(
                                "P_KIOSKID",
                                OracleDbType.Varchar2
                            ).Value = kioskID

                        End If

                        uuidUpdateCounts(tableName) =
                            Convert.ToInt32(cmd.ExecuteScalar())

                    End Using

                Else

                    uuidUpdateCounts(tableName) =
                        localCounts(tableName) -
                        unmatchedCounts(tableName)

                End If

                LogProgress(
                    tableName &
                    " | Local: " & localCounts(tableName) &
                    " | Cloud: " & cloudCounts(tableName) &
                    " | UUID updates: " & uuidUpdateCounts(tableName) &
                    " | Unmatched products: " & unmatchedCounts(tableName))

            Next

            '==================================================
            ' 3. DRY RUN REPORT
            '==================================================

            If dryRun Then

                LogProgress("")
                LogProgress("========== BTN_POS_DET DRY RUN ==========")

                For Each tableName As String In tableNames

                    LogProgress("------------------------------------")
                    LogProgress(tableName)

                    LogProgress(
                        "Local records: " &
                        localCounts(tableName))

                    LogProgress(
                        "Cloud records to delete: " &
                        cloudCounts(tableName))

                    LogProgress(
                        "Records to insert: " &
                        localCounts(tableName))

                    LogProgress(
                        "PRODUCT_UUID values to update: " &
                        uuidUpdateCounts(tableName))

                    LogProgress(
                        "Unmatched products: " &
                        unmatchedCounts(tableName))

                    If missingColumnReport(tableName).Count > 0 Then

                        LogProgress(
                            "Missing local columns: " &
                            String.Join(
                                ", ",
                                missingColumnReport(tableName)))

                    Else

                        LogProgress("Local structure: OK")

                    End If

                Next

                LogProgress("------------------------------------")
                LogProgress("TOTAL LOCAL RECORDS: " & totalLocal)
                LogProgress("TOTAL PRODUCT UUID UPDATES: " &
                            uuidUpdateCounts.Values.Sum())
                LogProgress("TOTAL UNMATCHED PRODUCTS: " &
                            totalUnmatchedProducts)
                LogProgress("TOTAL CLOUD RECORDS TO DELETE: " &
                            cloudCounts.Values.Sum())
                LogProgress("TOTAL RECORDS TO INSERT: " & totalLocal)

                LogProgress("NO DATABASE CHANGES WERE MADE.")
                LogProgress("========================================")

                Return totalUnmatchedProducts = 0

            End If

            '==================================================
            ' 4. STOP IF PRODUCTS CANNOT BE MATCHED
            '==================================================

            If totalUnmatchedProducts > 0 Then

                Throw New Exception(
                    totalUnmatchedProducts &
                    " detail records reference products that cannot be matched " &
                    "to PRODUCTS.SERNO for the selected KIOSKID. " &
                    "Synchronization cancelled.")

            End If

            '==================================================
            ' 5. PREPARE LOCAL TABLES
            '==================================================

            LogProgress("Preparing local detail tables...")

            For Each tableName As String In tableNames

                If Not EnsureTableColumns(
                    LocalConn,
                    tableName,
                    GetBtnPosDetColumns(),
                    "LOCAL",
                    kioskID) Then

                    Throw New Exception(
                        "Could not prepare local table: " &
                        tableName)

                End If

                '------------------------------------------
                ' POPULATE KIOSKID
                '------------------------------------------

                Using cmd As New OracleCommand(
                    "UPDATE " & tableName &
                    " SET KIOSKID = :P_KIOSKID " &
                    "WHERE KIOSKID IS NULL",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    cmd.ExecuteNonQuery()

                End Using

                '------------------------------------------
                ' POPULATE UPDATED_AT
                '------------------------------------------

                Using cmd As New OracleCommand(
                    "UPDATE " & tableName &
                    " SET UPDATED_AT = SYSTIMESTAMP " &
                    "WHERE UPDATED_AT IS NULL",
                    LocalConn)

                    cmd.ExecuteNonQuery()

                End Using

                '------------------------------------------
                ' UPDATE PRODUCT_UUID
                '------------------------------------------

                Dim updateSQL As String =
                    "UPDATE " & tableName & " D " &
                    "SET PRODUCT_UUID = (" &
                    "   SELECT P.UUID " &
                    "   FROM PRODUCTS P " &
                    "   WHERE P.SERNO = D.PRODUCT_SERNO " &
                    "   AND P.KIOSKID = :P_PRODUCT_KIOSK" &
                    "), UPDATED_AT = SYSTIMESTAMP " &
                    "WHERE D.KIOSKID = :P_DETAIL_KIOSK " &
                    "AND EXISTS (" &
                    "   SELECT 1 FROM PRODUCTS P " &
                    "   WHERE P.SERNO = D.PRODUCT_SERNO " &
                    "   AND P.KIOSKID = :P_PRODUCT_KIOSK2 " &
                    "   AND P.UUID IS NOT NULL " &
                    "   AND (D.PRODUCT_UUID IS NULL " &
                    "        OR D.PRODUCT_UUID <> P.UUID)" &
                    ")"

                Using cmd As New OracleCommand(
                    updateSQL,
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_PRODUCT_KIOSK",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    cmd.Parameters.Add(
                        "P_DETAIL_KIOSK",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    cmd.Parameters.Add(
                        "P_PRODUCT_KIOSK2",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    Dim affected As Integer =
                        cmd.ExecuteNonQuery()

                    totalProductUUIDsUpdated += affected

                End Using

                LogProgress(
                    tableName & " prepared successfully.")

            Next

            LogProgress(
                "Total PRODUCT_UUID values updated: " &
                totalProductUUIDsUpdated)

            '==================================================
            ' 6. VERIFY LOCAL DATA BEFORE CLOUD DELETE
            '==================================================

            For Each tableName As String In tableNames

                Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM " & tableName &
                    " WHERE KIOSKID = :P_KIOSKID " &
                    "AND (PRODUCT_UUID IS NULL OR UPDATED_AT IS NULL)",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    Dim invalidRows As Integer =
                        Convert.ToInt32(cmd.ExecuteScalar())

                    If invalidRows > 0 Then

                        Throw New Exception(
                            tableName & " has " & invalidRows &
                            " records with missing PRODUCT_UUID or UPDATED_AT.")

                    End If

                End Using

            Next

            '==================================================
            ' 7. START CLOUD TRANSACTION
            '==================================================

            LogProgress("Starting cloud transaction...")

            cloudTransaction = CloudConn.BeginTransaction()

            '==================================================
            ' 8. DELETE CLOUD RECORDS FOR SELECTED KIOSK
            '==================================================

            For Each tableName As String In tableNames

                Using cmd As New OracleCommand(
                    "DELETE FROM " & tableName &
                    " WHERE KIOSKID = :P_KIOSKID",
                    CloudConn)

                    cmd.Transaction = cloudTransaction
                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    Dim affected As Integer =
                        cmd.ExecuteNonQuery()

                    totalCloudDeleted += affected

                    LogProgress(
                        tableName &
                        " | Cloud records deleted: " & affected)

                End Using

            Next

            '==================================================
            ' 9. INSERT LOCAL RECORDS INTO CLOUD
            '==================================================

            For Each tableName As String In tableNames

                LogProgress("Uploading " & tableName & "...")

                Dim localData As New DataTable

                Using cmd As New OracleCommand(
                    "SELECT PRODUCT_SERNO, DISPLAY_DESC, SEQNO, " &
                    "KIOSKID, PRODUCT_UUID, UPDATED_AT " &
                    "FROM " & tableName &
                    " WHERE KIOSKID = :P_KIOSKID",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2
                    ).Value = kioskID

                    Using reader As OracleDataReader =
                        cmd.ExecuteReader()

                        localData.Load(reader)

                    End Using

                End Using

                Dim insertSQL As String =
                    "INSERT INTO " & tableName &
                    " (PRODUCT_SERNO, DISPLAY_DESC, SEQNO, " &
                    "KIOSKID, PRODUCT_UUID, UPDATED_AT) " &
                    "VALUES (:P_PRODUCT_SERNO, :P_DISPLAY_DESC, " &
                    ":P_SEQNO, :P_KIOSKID, :P_PRODUCT_UUID, :P_UPDATED_AT)"

                Using cmd As New OracleCommand(
                    insertSQL,
                    CloudConn)

                    cmd.Transaction = cloudTransaction
                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "P_PRODUCT_SERNO",
                        OracleDbType.Decimal)

                    cmd.Parameters.Add(
                        "P_DISPLAY_DESC",
                        OracleDbType.Varchar2,
                        23)

                    cmd.Parameters.Add(
                        "P_SEQNO",
                        OracleDbType.Decimal)

                    cmd.Parameters.Add(
                        "P_KIOSKID",
                        OracleDbType.Varchar2,
                        32)

                    cmd.Parameters.Add(
                        "P_PRODUCT_UUID",
                        OracleDbType.Varchar2,
                        32)

                    cmd.Parameters.Add(
                        "P_UPDATED_AT",
                        OracleDbType.TimeStamp)

                    For Each row As DataRow In localData.Rows

                        cmd.Parameters("P_PRODUCT_SERNO").Value =
                            If(row.IsNull("PRODUCT_SERNO"),
                               CType(DBNull.Value, Object),
                               row("PRODUCT_SERNO"))

                        cmd.Parameters("P_DISPLAY_DESC").Value =
                            If(row.IsNull("DISPLAY_DESC"),
                               CType(DBNull.Value, Object),
                               row("DISPLAY_DESC"))

                        cmd.Parameters("P_SEQNO").Value =
                            If(row.IsNull("SEQNO"),
                               CType(DBNull.Value, Object),
                               row("SEQNO"))

                        cmd.Parameters("P_KIOSKID").Value =
                            kioskID

                        cmd.Parameters("P_PRODUCT_UUID").Value =
                            row("PRODUCT_UUID")

                        cmd.Parameters("P_UPDATED_AT").Value =
                            row("UPDATED_AT")

                        cmd.ExecuteNonQuery()

                        totalInserted += 1

                    Next

                End Using

                LogProgress(
                    tableName &
                    " | Records inserted: " &
                    localData.Rows.Count)

            Next

            '==================================================
            ' 10. COMMIT ALL CLOUD TABLES
            '==================================================

            LogProgress("Committing cloud transaction...")

            cloudTransaction.Commit()

            LogProgress("Cloud transaction committed successfully.")

            '==================================================
            ' 11. FINAL REPORT
            '==================================================

            LogProgress("========================================")
            LogProgress("BTN_POS_DET SYNCHRONIZATION COMPLETED")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Local records: " & totalLocal)
            LogProgress("Cloud records deleted: " & totalCloudDeleted)
            LogProgress("Records inserted: " & totalInserted)
            LogProgress("PRODUCT_UUID values updated locally: " &
                        totalProductUUIDsUpdated)
            LogProgress("Unmatched products: 0")
            LogProgress("Tables synchronized: " & TABLE_COUNT)
            LogProgress("========================================")

            Return True

        Catch ex As Exception

            LogProgress("BTN_POS_DET SYNCHRONIZATION FAILED.")
            LogProgress(ex.Message)

            If cloudTransaction IsNot Nothing Then

                Try

                    cloudTransaction.Rollback()

                    LogProgress(
                        "Cloud transaction rolled back. " &
                        "Original cloud records were preserved.")

                Catch rollbackEx As Exception

                    LogProgress(
                        "Cloud rollback error: " &
                        rollbackEx.Message)

                End Try

            End If

            Return False

        Finally

            If cloudTransaction IsNot Nothing Then
                cloudTransaction.Dispose()
            End If

        End Try

    End Function

    Private Sub btnSyncPosDet_Click(sender As Object, e As EventArgs) Handles btnSyncPosDet.Click

        Try

            '-----------------------------------------
            ' 1. PROMPT FOR KIOSKID
            '-----------------------------------------

            Dim kioskID As String =
                InputBox(
                    "Enter the KIOSKID to synchronize:",
                    "BTN_POS_DET Synchronization"
                ).Trim()

            If String.IsNullOrWhiteSpace(kioskID) Then
                Return
            End If

            '-----------------------------------------
            ' 2. DRY RUN / ACTUAL
            '-----------------------------------------

            Dim result As DialogResult =
                MessageBox.Show(
                    "Do you want to perform a Dry Run?" &
                    vbCrLf & vbCrLf &
                    "YES = Dry Run (no database changes)" &
                    vbCrLf &
                    "NO = Actual synchronization",
                    "BTN_POS_DET Synchronization",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question)

            If result = DialogResult.Cancel Then Return

            Dim dryRun As Boolean =
                (result = DialogResult.Yes)

            '-----------------------------------------
            ' 3. OPEN CONNECTIONS
            '-----------------------------------------

            If Not OpenLocalConn() Then Return

            If Not OpenCloudConn() Then

                CloseLocalConn()
                Return

            End If

            Try

                '-----------------------------------------
                ' 4. EXECUTE
                '-----------------------------------------

                Dim success As Boolean =
                    SyncBtnPosDetTables(kioskID, dryRun)

                If success Then

                    MessageBox.Show(
                        If(dryRun,
                           "BTN_POS_DET dry run completed.",
                           "BTN_POS_DET synchronization completed."),
                        "BTN_POS_DET",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information)

                Else

                    MessageBox.Show(
                        "BTN_POS_DET synchronization failed. Check the log.",
                        "BTN_POS_DET",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error)

                End If

            Finally

                CloseCloudConn()
                CloseLocalConn()

            End Try

        Catch ex As Exception

            LogProgress(
                "BTN_POS_DET button error: " & ex.Message)

        End Try
    End Sub

    Private Function ReceiptColumnExists(
    connection As OracleConnection,
    tableName As String,
    columnName As String
) As Boolean

        Using cmd As New OracleCommand("
        SELECT COUNT(*)
        FROM USER_TAB_COLUMNS
        WHERE TABLE_NAME = :T
          AND COLUMN_NAME = :C", connection)

            cmd.Parameters.Add("T", OracleDbType.Varchar2).Value =
            tableName.ToUpperInvariant()

            cmd.Parameters.Add("C", OracleDbType.Varchar2).Value =
            columnName.ToUpperInvariant()

            Return Convert.ToInt32(cmd.ExecuteScalar()) > 0

        End Using

    End Function

    Private Function ReceiptIndexExists(
    connection As OracleConnection,
    indexName As String
) As Boolean

        Using cmd As New OracleCommand("
        SELECT COUNT(*)
        FROM USER_INDEXES
        WHERE INDEX_NAME = :INDEX_NAME", connection)

            cmd.Parameters.Add("INDEX_NAME", OracleDbType.Varchar2).Value =
            indexName.ToUpperInvariant()

            Return Convert.ToInt32(cmd.ExecuteScalar()) > 0

        End Using

    End Function

    Private Function PopulateReceiptColumnBatched(
    kioskID As String,
    targetColumn As String
) As Long

        If targetColumn <> "UUID" AndAlso
       targetColumn <> "UPDATED_AT" Then

            Throw New ArgumentException("Invalid target column.")

        End If

        Dim totalUpdated As Long = 0
        Dim lastSerno As Decimal = Decimal.MinValue

        Do

            Dim upperSerno As Object = Nothing

            Dim sql As String =
            "SELECT MAX(SERNO) FROM (" &
            " SELECT SERNO FROM (" &
            "   SELECT SERNO " &
            "   FROM RECEIPTS " &
            "   WHERE KIOSKID = :KIOSKID " &
            "     AND SERNO > :LAST_SERNO " &
            "     AND " & targetColumn & " IS NULL " &
            "   ORDER BY SERNO" &
            " ) WHERE ROWNUM <= :BATCH_SIZE" &
            ")"

            Using cmd As New OracleCommand(sql, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "KIOSKID", OracleDbType.Varchar2
            ).Value = kioskID

                cmd.Parameters.Add(
                "LAST_SERNO", OracleDbType.Decimal
            ).Value = lastSerno

                cmd.Parameters.Add(
                "BATCH_SIZE", OracleDbType.Int32
            ).Value = RECEIPTS_BATCH_SIZE

                upperSerno = cmd.ExecuteScalar()

            End Using

            If upperSerno Is Nothing OrElse
           upperSerno Is DBNull.Value Then

                Exit Do

            End If

            Dim currentUpper As Decimal =
            Convert.ToDecimal(upperSerno)

            Dim updateSQL As String

            If targetColumn = "UUID" Then

                updateSQL = "
                UPDATE RECEIPTS
                SET UUID = RAWTOHEX(SYS_GUID())
                WHERE KIOSKID = :KIOSKID
                  AND SERNO > :LAST_SERNO
                  AND SERNO <= :UPPER_SERNO
                  AND UUID IS NULL"

            Else

                updateSQL = "
                UPDATE RECEIPTS
                SET UPDATED_AT = SYSTIMESTAMP
                WHERE KIOSKID = :KIOSKID
                  AND SERNO > :LAST_SERNO
                  AND SERNO <= :UPPER_SERNO
                  AND UPDATED_AT IS NULL"

            End If

            Using cmd As New OracleCommand(updateSQL, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "KIOSKID", OracleDbType.Varchar2
            ).Value = kioskID

                cmd.Parameters.Add(
                "LAST_SERNO", OracleDbType.Decimal
            ).Value = lastSerno

                cmd.Parameters.Add(
                "UPPER_SERNO", OracleDbType.Decimal
            ).Value = currentUpper

                Dim affected As Integer = cmd.ExecuteNonQuery()

                LocalConn.Commit()

                totalUpdated += affected

            End Using

            LogProgress(
            targetColumn & " populated: " &
            totalUpdated.ToString("N0")
        )

            lastSerno = currentUpper

        Loop

        Return totalUpdated

    End Function

    Private Const RECEIPTS_BATCH_SIZE As Integer = 5000
    Private Const RECEIPTS_IN_LIMIT As Integer = 1000

    Public Function SyncReceipts(kioskID As String, dryRun As Boolean) As Boolean

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim localCount As Long = 0
        Dim missingUUIDs As Long = 0
        Dim missingKioskIDs As Long = 0
        Dim missingUpdatedAt As Long = 0

        Dim alreadyInCloud As Long = 0
        Dim pendingUpload As Long = 0
        Dim awaitingUUID As Long = 0
        Dim insertedCount As Long = 0

        Dim localReadSeconds As Double = 0
        Dim cloudLookupSeconds As Double = 0
        Dim insertSeconds As Double = 0
        Dim comparisonSeconds As Double = 0

        ' All cloud UUIDs belonging to this kiosk.
        Dim cloudUUIDs As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

        Try

            '==================================================
            ' 1. INITIALIZATION
            '==================================================

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID cannot be empty.")
            End If

            kioskID = kioskID.Trim()

            LogProgress("")
            LogProgress("========== RECEIPTS SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("MODE: " & If(dryRun, "DRY RUN", "ACTUAL"))

            If Not OpenLocalConn() Then
                Throw New Exception("Unable to open local Oracle connection.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Unable to open cloud Oracle connection.")
            End If

            '==================================================
            ' 2. VALIDATE CLOUD STRUCTURE
            '==================================================

            Dim cloudRequiredColumns As String() = {
            "SERNO",
            "PAYMENT_TYPE",
            "TOTAL_DISCOUNT",
            "TOTAL_VAT19",
            "TOTAL_VAT5",
            "RETURN_AMT",
            "TOTAL_AMT_WITH_DISC",
            "TOTAL_AMT",
            "PAYMENT_AMT",
            "CREATED_ON",
            "CREATED_BY",
            "TOTAL_VAT0",
            "TOTAL_VAT3",
            "KIOSKID",
            "UPDATED_AT",
            "UUID"
        }

            For Each columnName In cloudRequiredColumns

                If Not ReceiptColumnExists(
                CloudConn, "RECEIPTS", columnName) Then

                    Throw New Exception(
                    "Cloud RECEIPTS is missing column: " & columnName)

                End If

            Next

            '==================================================
            ' 3. CHECK LOCAL STRUCTURE
            '==================================================

            Dim hasKioskID As Boolean =
            ReceiptColumnExists(LocalConn, "RECEIPTS", "KIOSKID")

            Dim hasUUID As Boolean =
            ReceiptColumnExists(LocalConn, "RECEIPTS", "UUID")

            Dim hasUpdatedAt As Boolean =
            ReceiptColumnExists(LocalConn, "RECEIPTS", "UPDATED_AT")

            Dim missingColumns As New List(Of String)

            If Not hasKioskID Then missingColumns.Add("KIOSKID")
            If Not hasUUID Then missingColumns.Add("UUID")
            If Not hasUpdatedAt Then missingColumns.Add("UPDATED_AT")

            LogProgress(
            "Missing local columns: " &
            If(missingColumns.Count = 0,
               "None",
               String.Join(", ", missingColumns)))

            If dryRun AndAlso missingColumns.Count > 0 Then

                Using cmd As New OracleCommand(
                "SELECT COUNT(*) FROM RECEIPTS", LocalConn)

                    localCount = Convert.ToInt64(cmd.ExecuteScalar())

                End Using

                LogProgress("Local receipts: " & localCount.ToString("N0"))
                LogProgress("Columns requiring creation: " &
                        String.Join(", ", missingColumns))

                LogProgress(
                "Cloud comparison cannot be completed until " &
                "the missing columns are created and populated.")

                LogProgress("DRY RUN COMPLETED. No changes made.")

                Return True

            End If

            '==================================================
            ' 4. ADD MISSING LOCAL COLUMNS
            '==================================================

            If Not dryRun Then

                If Not hasKioskID Then

                    Using cmd As New OracleCommand(
                    "ALTER TABLE RECEIPTS ADD (KIOSKID VARCHAR2(32))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Added local KIOSKID column.")

                End If

                If Not hasUpdatedAt Then

                    Using cmd As New OracleCommand(
                    "ALTER TABLE RECEIPTS ADD (UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Added local UPDATED_AT column.")

                End If

                If Not hasUUID Then

                    Using cmd As New OracleCommand(
                    "ALTER TABLE RECEIPTS ADD (UUID VARCHAR2(32))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Added local UUID column.")

                End If

            End If

            '==================================================
            ' 5. CREATE LOCAL INDEXES
            '==================================================

            If Not ReceiptIndexExists(
            LocalConn, "IDX_RECEIPTS_KIOSK_SERNO") Then

                If dryRun Then

                    LogProgress(
                    "DRY RUN: Local IDX_RECEIPTS_KIOSK_SERNO would be created.")

                Else

                    Using cmd As New OracleCommand(
                    "CREATE INDEX IDX_RECEIPTS_KIOSK_SERNO " &
                    "ON RECEIPTS(KIOSKID, SERNO)", LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Created local IDX_RECEIPTS_KIOSK_SERNO.")

                End If

            End If

            If Not ReceiptIndexExists(
            LocalConn, "IDX_RECEIPTS_KIOSK_UUID") Then

                If dryRun Then

                    LogProgress(
                    "DRY RUN: Local IDX_RECEIPTS_KIOSK_UUID would be created.")

                Else

                    Using cmd As New OracleCommand(
                    "CREATE INDEX IDX_RECEIPTS_KIOSK_UUID " &
                    "ON RECEIPTS(KIOSKID, UUID)", LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Created local IDX_RECEIPTS_KIOSK_UUID.")

                End If

            End If

            '==================================================
            ' 6. KIOSK ISOLATION
            '==================================================

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM RECEIPTS
            WHERE KIOSKID IS NOT NULL
              AND KIOSKID <> :KIOSKID", LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "KIOSKID", OracleDbType.Varchar2, 32
            ).Value = kioskID

                Dim otherKioskRecords As Long =
                Convert.ToInt64(cmd.ExecuteScalar())

                If otherKioskRecords > 0 Then

                    Throw New Exception(
                    "Local RECEIPTS contains " &
                    otherKioskRecords.ToString("N0") &
                    " records belonging to other KIOSKIDs. " &
                    "Synchronization stopped to protect them.")

                End If

            End Using

            '==================================================
            ' 7. VALIDATE SERNO
            '==================================================

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM RECEIPTS
            WHERE SERNO IS NULL", LocalConn)

                Dim nullSerno As Long =
                Convert.ToInt64(cmd.ExecuteScalar())

                If nullSerno > 0 Then
                    Throw New Exception(
                    "NULL SERNO values detected. Synchronization stopped.")
                End If

            End Using

            '==================================================
            ' 8. POPULATE MISSING KIOSKID
            '==================================================

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM RECEIPTS
            WHERE KIOSKID IS NULL", LocalConn)

                missingKioskIDs = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            If Not dryRun AndAlso missingKioskIDs > 0 Then

                Using cmd As New OracleCommand("
                UPDATE RECEIPTS
                SET KIOSKID = :KIOSKID
                WHERE KIOSKID IS NULL", LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "KIOSKID", OracleDbType.Varchar2, 32
                ).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LocalConn.Commit()

                    LogProgress(
                    "KIOSKID populated: " & affected.ToString("N0"))

                End Using

            End If

            '==================================================
            ' 9. COUNT LOCAL RECEIPTS AND MISSING VALUES
            '==================================================

            Using cmd As New OracleCommand("
            SELECT
                COUNT(CASE WHEN UUID IS NULL THEN 1 END),
                COUNT(CASE WHEN UPDATED_AT IS NULL THEN 1 END),
                COUNT(*)
            FROM RECEIPTS
            WHERE KIOSKID = :KIOSKID", LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "KIOSKID", OracleDbType.Varchar2, 32
            ).Value = kioskID

                Using reader = cmd.ExecuteReader()

                    If reader.Read() Then

                        missingUUIDs = Convert.ToInt64(reader.GetValue(0))
                        missingUpdatedAt = Convert.ToInt64(reader.GetValue(1))
                        localCount = Convert.ToInt64(reader.GetValue(2))

                    End If

                End Using

            End Using

            LogProgress("Local receipts: " & localCount.ToString("N0"))
            LogProgress("Missing UUIDs: " & missingUUIDs.ToString("N0"))
            LogProgress("Missing UPDATED_AT: " & missingUpdatedAt.ToString("N0"))
            LogProgress("Missing KIOSKID: " & missingKioskIDs.ToString("N0"))

            '==================================================
            ' 10. POPULATE UUID AND UPDATED_AT
            '==================================================

            If Not dryRun Then

                If missingUUIDs > 0 Then

                    LogProgress("Starting UUID generation...")

                    PopulateReceiptColumnBatched(kioskID, "UUID")

                End If

                If missingUpdatedAt > 0 Then

                    LogProgress("Starting UPDATED_AT population...")

                    PopulateReceiptColumnBatched(kioskID, "UPDATED_AT")

                End If

            End If

            '==================================================
            ' 11. VERIFY NULL VALUES
            '==================================================

            If Not dryRun Then

                Using cmd As New OracleCommand("
                SELECT COUNT(*)
                FROM RECEIPTS
                WHERE KIOSKID = :KIOSKID
                  AND (UUID IS NULL OR UPDATED_AT IS NULL)", LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "KIOSKID", OracleDbType.Varchar2, 32
                ).Value = kioskID

                    Dim remainingNulls As Long =
                    Convert.ToInt64(cmd.ExecuteScalar())

                    If remainingNulls > 0 Then

                        Throw New Exception(
                        remainingNulls.ToString("N0") &
                        " receipts still have NULL UUID or UPDATED_AT.")

                    End If

                End Using

            End If

            '==================================================
            ' 12. LOCAL UUID INDEX
            '==================================================

            If Not ReceiptIndexExists(
            LocalConn, "IDX_RECEIPTS_KIOSK_UUID") Then

                If dryRun Then

                    LogProgress("DRY RUN: Local UUID index would be created.")

                Else

                    Using cmd As New OracleCommand("
                    CREATE INDEX IDX_RECEIPTS_KIOSK_UUID
                    ON RECEIPTS(KIOSKID, UUID)", LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Created local UUID index.")

                End If

            End If

            '==================================================
            ' 13. CLOUD INDEXES
            '==================================================

            If Not ReceiptIndexExists(
            CloudConn, "UK_RECEIPTS_KIOSK_UUID") Then

                If dryRun Then

                    LogProgress("DRY RUN: Cloud unique UUID index would be created.")

                Else

                    Using cmd As New OracleCommand("
                    CREATE UNIQUE INDEX UK_RECEIPTS_KIOSK_UUID
                    ON RECEIPTS (
                        CASE WHEN UUID IS NOT NULL THEN KIOSKID END,
                        CASE WHEN UUID IS NOT NULL THEN UUID END
                    )", CloudConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Created cloud unique UUID index.")

                End If

            End If

            If Not ReceiptIndexExists(
            CloudConn, "IX_RECEIPTS_KIOSK_UUID") Then

                If dryRun Then

                    LogProgress("DRY RUN: Cloud lookup index would be created.")

                Else

                    Using cmd As New OracleCommand("
                    CREATE INDEX IX_RECEIPTS_KIOSK_UUID
                    ON RECEIPTS(KIOSKID, UUID)", CloudConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Created cloud lookup index.")

                End If

            End If

            '==================================================
            ' 14. LOAD CLOUD UUIDS ONCE
            '==================================================

            Dim cloudLoadTimer As Stopwatch = Stopwatch.StartNew()

            LogProgress("")
            LogProgress("Loading existing cloud UUIDs for this kiosk...")

            Using cmd As New OracleCommand("
            SELECT UUID
            FROM RECEIPTS
            WHERE KIOSKID = :KIOSKID
              AND UUID IS NOT NULL", CloudConn)

                cmd.BindByName = True
                cmd.FetchSize = 1024 * 1024

                cmd.Parameters.Add(
                "KIOSKID", OracleDbType.Varchar2, 32
            ).Value = kioskID

                Using reader = cmd.ExecuteReader()

                    While reader.Read()

                        cloudUUIDs.Add(reader.GetString(0))

                    End While

                End Using

            End Using

            cloudLoadTimer.Stop()

            cloudLookupSeconds = cloudLoadTimer.Elapsed.TotalSeconds

            LogProgress(
            "Cloud UUIDs loaded: " &
            cloudUUIDs.Count.ToString("N0"))

            LogProgress(
            "Cloud UUID loading time: " &
            cloudLookupSeconds.ToString("N2") & "s")

            '==================================================
            ' 15. PROCESS LOCAL RECEIPTS IN BATCHES
            '==================================================

            Dim lastSerno As Decimal = Decimal.MinValue

            Do

                Dim batch As New DataTable()

                Dim readTimer As Stopwatch = Stopwatch.StartNew()

                Using cmd As New OracleCommand("
                SELECT *
                FROM (
                    SELECT
                        SERNO,
                        PAYMENT_TYPE,
                        TOTAL_DISCOUNT,
                        TOTAL_VAT19,
                        TOTAL_VAT5,
                        RETURN_AMT,
                        TOTAL_AMT_WITH_DISC,
                        TOTAL_AMT,
                        PAYMENT_AMT,
                        CREATED_ON,
                        CREATED_BY,
                        TOTAL_VAT0,
                        TOTAL_VAT3,
                        KIOSKID,
                        UPDATED_AT,
                        UUID
                    FROM RECEIPTS
                    WHERE KIOSKID = :KIOSKID
                      AND SERNO > :LAST_SERNO
                    ORDER BY SERNO
                )
                WHERE ROWNUM <= :BATCH_SIZE", LocalConn)

                    cmd.BindByName = True
                    cmd.FetchSize = 1024 * 1024

                    cmd.Parameters.Add(
                    "KIOSKID", OracleDbType.Varchar2, 32
                ).Value = kioskID

                    cmd.Parameters.Add(
                    "LAST_SERNO", OracleDbType.Decimal
                ).Value = lastSerno

                    cmd.Parameters.Add(
                    "BATCH_SIZE", OracleDbType.Int32
                ).Value = RECEIPTS_BATCH_SIZE

                    Using adapter As New OracleDataAdapter(cmd)
                        adapter.Fill(batch)
                    End Using

                End Using

                readTimer.Stop()
                localReadSeconds += readTimer.Elapsed.TotalSeconds

                If batch.Rows.Count = 0 Then Exit Do

                lastSerno = Convert.ToDecimal(
                batch.Rows(batch.Rows.Count - 1)("SERNO"))

                '----------------------------------------------
                ' 16. COMPARE AGAINST IN-MEMORY CLOUD UUID SET
                '----------------------------------------------

                Dim compareTimer As Stopwatch = Stopwatch.StartNew()

                Dim rowsToInsert As New List(Of DataRow)
                Dim batchAlreadyInCloud As Integer = 0

                For Each row As DataRow In batch.Rows

                    If row.IsNull("UUID") Then

                        awaitingUUID += 1

                        Continue For

                    End If

                    Dim receiptUUID As String = row("UUID").ToString()

                    If cloudUUIDs.Contains(receiptUUID) Then

                        batchAlreadyInCloud += 1

                    Else

                        rowsToInsert.Add(row)

                    End If

                Next

                compareTimer.Stop()

                comparisonSeconds += compareTimer.Elapsed.TotalSeconds

                alreadyInCloud += batchAlreadyInCloud
                pendingUpload += rowsToInsert.Count

                LogProgress(
                "SERNO: " & lastSerno.ToString() &
                " | Batch: " & batch.Rows.Count.ToString("N0") &
                " | Existing: " & batchAlreadyInCloud.ToString("N0") &
                " | Missing: " & rowsToInsert.Count.ToString("N0") &
                " | Compare: " & compareTimer.Elapsed.TotalSeconds.ToString("N3") & "s")

                '----------------------------------------------
                ' 17. DRY RUN
                '----------------------------------------------

                If dryRun Then Continue Do

                '----------------------------------------------
                ' 18. INSERT ONLY MISSING RECEIPTS
                '----------------------------------------------

                If rowsToInsert.Count > 0 Then

                    Dim insertTimer As Stopwatch = Stopwatch.StartNew()

                    Dim count As Integer = rowsToInsert.Count

                    Dim serno(count - 1) As Object
                    Dim paymentType(count - 1) As Object
                    Dim totalDiscount(count - 1) As Object
                    Dim vat19(count - 1) As Object
                    Dim vat5(count - 1) As Object
                    Dim returnAmt(count - 1) As Object
                    Dim totalWithDisc(count - 1) As Object
                    Dim totalAmt(count - 1) As Object
                    Dim paymentAmt(count - 1) As Object
                    Dim createdOn(count - 1) As Object
                    Dim createdBy(count - 1) As Object
                    Dim vat0(count - 1) As Object
                    Dim vat3(count - 1) As Object
                    Dim kiosks(count - 1) As Object
                    Dim updatedAt(count - 1) As Object
                    Dim uuids(count - 1) As Object

                    For i As Integer = 0 To count - 1

                        Dim row = rowsToInsert(i)

                        serno(i) = row("SERNO")
                        paymentType(i) = If(row.IsNull("PAYMENT_TYPE"), DBNull.Value, row("PAYMENT_TYPE"))
                        totalDiscount(i) = If(row.IsNull("TOTAL_DISCOUNT"), DBNull.Value, row("TOTAL_DISCOUNT"))
                        vat19(i) = If(row.IsNull("TOTAL_VAT19"), DBNull.Value, row("TOTAL_VAT19"))
                        vat5(i) = If(row.IsNull("TOTAL_VAT5"), DBNull.Value, row("TOTAL_VAT5"))
                        returnAmt(i) = If(row.IsNull("RETURN_AMT"), DBNull.Value, row("RETURN_AMT"))
                        totalWithDisc(i) = If(row.IsNull("TOTAL_AMT_WITH_DISC"), DBNull.Value, row("TOTAL_AMT_WITH_DISC"))
                        totalAmt(i) = If(row.IsNull("TOTAL_AMT"), DBNull.Value, row("TOTAL_AMT"))
                        paymentAmt(i) = If(row.IsNull("PAYMENT_AMT"), DBNull.Value, row("PAYMENT_AMT"))
                        createdOn(i) = If(row.IsNull("CREATED_ON"), DBNull.Value, row("CREATED_ON"))
                        createdBy(i) = If(row.IsNull("CREATED_BY"), DBNull.Value, row("CREATED_BY"))
                        vat0(i) = If(row.IsNull("TOTAL_VAT0"), DBNull.Value, row("TOTAL_VAT0"))
                        vat3(i) = If(row.IsNull("TOTAL_VAT3"), DBNull.Value, row("TOTAL_VAT3"))
                        kiosks(i) = kioskID
                        updatedAt(i) = If(row.IsNull("UPDATED_AT"), DBNull.Value, row("UPDATED_AT"))
                        uuids(i) = row("UUID")

                    Next

                    Using transaction = CloudConn.BeginTransaction()

                        Try

                            Using cmd As New OracleCommand("
                            INSERT INTO RECEIPTS (
                                SERNO,
                                PAYMENT_TYPE,
                                TOTAL_DISCOUNT,
                                TOTAL_VAT19,
                                TOTAL_VAT5,
                                RETURN_AMT,
                                TOTAL_AMT_WITH_DISC,
                                TOTAL_AMT,
                                PAYMENT_AMT,
                                CREATED_ON,
                                CREATED_BY,
                                TOTAL_VAT0,
                                TOTAL_VAT3,
                                KIOSKID,
                                UPDATED_AT,
                                UUID
                            )
                            VALUES (
                                :SERNO,
                                :PAYMENT_TYPE,
                                :TOTAL_DISCOUNT,
                                :TOTAL_VAT19,
                                :TOTAL_VAT5,
                                :RETURN_AMT,
                                :TOTAL_AMT_WITH_DISC,
                                :TOTAL_AMT,
                                :PAYMENT_AMT,
                                :CREATED_ON,
                                :CREATED_BY,
                                :TOTAL_VAT0,
                                :TOTAL_VAT3,
                                :KIOSKID,
                                :UPDATED_AT,
                                :UUID
                            )", CloudConn)

                                cmd.Transaction = transaction
                                cmd.BindByName = True
                                cmd.ArrayBindCount = count

                                cmd.Parameters.Add("SERNO", OracleDbType.Decimal).Value = serno
                                cmd.Parameters.Add("PAYMENT_TYPE", OracleDbType.Char).Value = paymentType
                                cmd.Parameters.Add("TOTAL_DISCOUNT", OracleDbType.Decimal).Value = totalDiscount
                                cmd.Parameters.Add("TOTAL_VAT19", OracleDbType.Decimal).Value = vat19
                                cmd.Parameters.Add("TOTAL_VAT5", OracleDbType.Decimal).Value = vat5
                                cmd.Parameters.Add("RETURN_AMT", OracleDbType.Decimal).Value = returnAmt
                                cmd.Parameters.Add("TOTAL_AMT_WITH_DISC", OracleDbType.Decimal).Value = totalWithDisc
                                cmd.Parameters.Add("TOTAL_AMT", OracleDbType.Decimal).Value = totalAmt
                                cmd.Parameters.Add("PAYMENT_AMT", OracleDbType.Decimal).Value = paymentAmt
                                cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp).Value = createdOn
                                cmd.Parameters.Add("CREATED_BY", OracleDbType.Varchar2).Value = createdBy
                                cmd.Parameters.Add("TOTAL_VAT0", OracleDbType.Decimal).Value = vat0
                                cmd.Parameters.Add("TOTAL_VAT3", OracleDbType.Decimal).Value = vat3
                                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kiosks
                                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = updatedAt
                                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = uuids

                                cmd.ExecuteNonQuery()

                            End Using

                            transaction.Commit()

                            insertedCount += count

                            ' Add successfully inserted UUIDs to the set.
                            ' This prevents subsequent batches from trying
                            ' to insert the same UUID again.

                            For Each row As DataRow In rowsToInsert

                                cloudUUIDs.Add(row("UUID").ToString())

                            Next

                        Catch

                            Try
                                transaction.Rollback()
                            Catch
                            End Try

                            Throw

                        End Try

                    End Using

                    insertTimer.Stop()
                    insertSeconds += insertTimer.Elapsed.TotalSeconds

                    LogProgress(
                    "Inserted cloud receipts: " &
                    insertedCount.ToString("N0") &
                    " | Insert time: " &
                    insertTimer.Elapsed.TotalSeconds.ToString("N2") & "s")

                End If

            Loop

            '==================================================
            ' 19. FINAL REPORT
            '==================================================

            LogProgress("")
            LogProgress("========== RECEIPTS SYNC RESULTS ==========")

            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Local receipts: " & localCount.ToString("N0"))
            LogProgress("Cloud UUIDs loaded: " & cloudUUIDs.Count.ToString("N0"))
            LogProgress("Already in cloud: " & alreadyInCloud.ToString("N0"))
            LogProgress("Pending upload: " & pendingUpload.ToString("N0"))
            LogProgress("Awaiting UUID generation: " & awaitingUUID.ToString("N0"))

            If dryRun Then
                LogProgress("DRY RUN: No changes made.")
            Else
                LogProgress("Successfully inserted: " & insertedCount.ToString("N0"))
            End If

            LogProgress("--------------------------------------")
            LogProgress("Local batch reading: " & localReadSeconds.ToString("N2") & "s")
            LogProgress("Cloud UUID loading: " & cloudLookupSeconds.ToString("N2") & "s")
            LogProgress("In-memory comparison: " & comparisonSeconds.ToString("N2") & "s")
            LogProgress("Cloud insertion: " & insertSeconds.ToString("N2") & "s")
            LogProgress("Total elapsed: " & totalTimer.Elapsed.TotalSeconds.ToString("N2") & "s")

            LogProgress("========== RECEIPTS SYNC COMPLETE ==========")

            Return True

        Catch ex As Exception

            LogProgress("RECEIPTS SYNC ERROR: " & ex.Message)

            Return False

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Function



    Public Function SyncPayments(kioskID As String, dryRun As Boolean) As Boolean

        Const TABLE_NAME As String = "PAYMENTS"
        Const BATCH_SIZE As Integer = 1000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim localRows As DataTable = Nothing
        Dim cloudUUIDs As New HashSet(Of String)(StringComparer.Ordinal)
        Dim missingRows As New List(Of DataRow)

        Dim localCount As Integer = 0
        Dim cloudCount As Integer = 0
        Dim missingCount As Integer = 0
        Dim insertedCount As Integer = 0

        Dim missingColumns As New List(Of String)

        Try
            If String.IsNullOrWhiteSpace(kioskID) Then
                LogProgress("PAYMENTS SYNC: Invalid KIOSKID.")
                Return False
            End If

            kioskID = kioskID.Trim().ToUpperInvariant()

            LogProgress("")
            LogProgress("========== PAYMENTS SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL"))

            ' ---------------------------------------------------------
            ' OPEN LOCAL CONNECTION
            ' ---------------------------------------------------------

            If LocalConn Is Nothing OrElse LocalConn.State <> ConnectionState.Open Then
                If Not OpenLocalConn() Then
                    LogProgress("PAYMENTS SYNC: Could not open local connection.")
                    Return False
                End If
            End If

            ' ---------------------------------------------------------
            ' CHECK LOCAL TABLE
            ' ---------------------------------------------------------

            Dim localColumns As HashSet(Of String) =
                GetTableMetadata(LocalConn, TABLE_NAME).
                Select(Function(c) c.Name.ToUpperInvariant()).
                ToHashSet(StringComparer.OrdinalIgnoreCase)

            Dim requiredBaseColumns As String() = {
                "CREATED_BY",
                "CREATED_ON",
                "AMOUNT",
                "VAT",
                "AMOUNTVAT",
                "INV_NUMBER",
                "SUPPLIER_ID"
            }

            For Each columnName As String In requiredBaseColumns
                If Not localColumns.Contains(columnName) Then
                    LogProgress("PAYMENTS SYNC: Missing required local column: " & columnName)
                    Return False
                End If
            Next

            ' ---------------------------------------------------------
            ' CHECK NEW COLUMNS
            ' ---------------------------------------------------------

            Dim newColumns As New Dictionary(Of String, String) From {
                {"KIOSKID", "VARCHAR2(32 BYTE)"},
                {"UPDATED_AT", "TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP"},
                {"UUID", "VARCHAR2(32 BYTE)"}
            }

            For Each item In newColumns
                If Not localColumns.Contains(item.Key) Then
                    missingColumns.Add(item.Key)
                End If
            Next

            If dryRun Then

                LogProgress("Local missing columns: " & missingColumns.Count)

                For Each columnName In missingColumns
                    LogProgress("  Would add: " & columnName)
                Next

                If missingColumns.Count > 0 Then
                    LogProgress("Existing local rows cannot yet be compared by UUID.")
                    LogProgress("Run in ACTUAL mode to prepare the local table.")
                    LogProgress("========== PAYMENTS SYNC COMPLETE ==========")
                    Return True
                End If

            Else

                ' -----------------------------------------------------
                ' ADD MISSING COLUMNS
                ' -----------------------------------------------------

                For Each item In newColumns

                    If Not localColumns.Contains(item.Key) Then

                        Dim sql As String =
                            $"ALTER TABLE {TABLE_NAME} ADD ({item.Key} {item.Value})"

                        Using cmd As New OracleCommand(sql, LocalConn)
                            cmd.ExecuteNonQuery()
                        End Using

                        LogProgress("Added local column: " & item.Key)

                    End If

                Next

                ' -----------------------------------------------------
                ' POPULATE LEGACY ROWS
                ' Only assign the selected KIOSKID to rows with NULL.
                ' Never overwrite another kiosk's ownership.
                ' -----------------------------------------------------

                Using cmd As New OracleCommand(
                    "UPDATE PAYMENTS SET KIOSKID = :KIOSKID WHERE KIOSKID IS NULL",
                    LocalConn)

                    cmd.BindByName = True
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("Legacy rows assigned to KIOSKID: " & affected)
                End Using

                Using cmd As New OracleCommand(
                    "UPDATE PAYMENTS SET UPDATED_AT = SYSTIMESTAMP WHERE UPDATED_AT IS NULL",
                    LocalConn)

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("UPDATED_AT values populated: " & affected)
                End Using

                Using cmd As New OracleCommand(
                    "UPDATE PAYMENTS SET UUID = RAWTOHEX(SYS_GUID()) WHERE UUID IS NULL",
                    LocalConn)

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("UUID values generated: " & affected)
                End Using

                ' -----------------------------------------------------
                ' CREATE INDEXES
                ' -----------------------------------------------------

                Using cmd As New OracleCommand(
                    "CREATE UNIQUE INDEX UX_PAYMENTS_UUID ON PAYMENTS(UUID)",
                    LocalConn)

                    Try
                        cmd.ExecuteNonQuery()
                        LogProgress("Created UX_PAYMENTS_UUID.")
                    Catch ex As OracleException
                        If ex.Number <> 955 Then
                            Throw
                        End If
                    End Try

                End Using

                Using cmd As New OracleCommand(
                    "CREATE INDEX IX_PAYMENTS_KIOSK_UUID ON PAYMENTS(KIOSKID, UUID)",
                    LocalConn)

                    Try
                        cmd.ExecuteNonQuery()
                        LogProgress("Created IX_PAYMENTS_KIOSK_UUID.")
                    Catch ex As OracleException
                        If ex.Number <> 955 Then
                            Throw
                        End If
                    End Try

                End Using

            End If

            ' ---------------------------------------------------------
            ' VALIDATE CLOUD STRUCTURE
            ' ---------------------------------------------------------

            If CloudConn Is Nothing OrElse CloudConn.State <> ConnectionState.Open Then
                If Not OpenCloudConn() Then
                    LogProgress("PAYMENTS SYNC: Could not open cloud connection.")
                    Return False
                End If
            End If

            Dim cloudColumns As HashSet(Of String) =
                GetTableMetadata(CloudConn, TABLE_NAME).
                Select(Function(c) c.Name.ToUpperInvariant()).
                ToHashSet(StringComparer.OrdinalIgnoreCase)

            Dim allRequiredColumns As String() = {
                "CREATED_BY",
                "CREATED_ON",
                "AMOUNT",
                "VAT",
                "AMOUNTVAT",
                "INV_NUMBER",
                "SUPPLIER_ID",
                "KIOSKID",
                "UPDATED_AT",
                "UUID"
            }

            For Each columnName In allRequiredColumns
                If Not cloudColumns.Contains(columnName) Then
                    LogProgress("PAYMENTS SYNC: Missing cloud column: " & columnName)
                    Return False
                End If
            Next

            ' ---------------------------------------------------------
            ' DRY RUN: READ ONLY
            ' ---------------------------------------------------------

            If dryRun Then

                Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM PAYMENTS WHERE KIOSKID = :KIOSKID",
                    LocalConn)

                    cmd.BindByName = True
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                    localCount = Convert.ToInt32(cmd.ExecuteScalar())
                End Using

                Using cmd As New OracleCommand(
                    "SELECT COUNT(*) FROM PAYMENTS WHERE KIOSKID = :KIOSKID",
                    CloudConn)

                    cmd.BindByName = True
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                    cloudCount = Convert.ToInt32(cmd.ExecuteScalar())
                End Using

                LogProgress("Local payments: " & localCount)
                LogProgress("Cloud payments: " & cloudCount)
                LogProgress("Dry Run does not insert or update any payments.")
                LogProgress("Run in ACTUAL mode to perform the UUID comparison and upload.")

                LogProgress("Elapsed seconds: " & totalTimer.Elapsed.TotalSeconds.ToString("N2"))
                LogProgress("========== PAYMENTS SYNC COMPLETE ==========")

                Return True

            End If

            ' ---------------------------------------------------------
            ' READ LOCAL PAYMENTS FOR THIS KIOSK
            ' ---------------------------------------------------------

            Dim localReadTimer As Stopwatch = Stopwatch.StartNew()

            Dim localSQL As String =
                "SELECT CREATED_BY, CREATED_ON, AMOUNT, VAT, AMOUNTVAT, " &
                "INV_NUMBER, SUPPLIER_ID, KIOSKID, UPDATED_AT, UUID " &
                "FROM PAYMENTS " &
                "WHERE KIOSKID = :KIOSKID"

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True
                cmd.FetchSize = 1024 * 1024

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                Using adapter As New OracleDataAdapter(cmd)
                    localRows = New DataTable()
                    adapter.Fill(localRows)
                End Using

            End Using

            localReadTimer.Stop()

            localCount = localRows.Rows.Count

            LogProgress("Local payments loaded: " & localCount)
            LogProgress("Local read seconds: " & localReadTimer.Elapsed.TotalSeconds.ToString("N2"))

            ' ---------------------------------------------------------
            ' READ EXISTING CLOUD UUIDs FOR THIS KIOSK ONLY
            ' ---------------------------------------------------------

            Dim cloudReadTimer As Stopwatch = Stopwatch.StartNew()

            Using cmd As New OracleCommand(
                "SELECT UUID FROM PAYMENTS WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.BindByName = True
                cmd.FetchSize = 1024 * 1024

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then
                            cloudUUIDs.Add(reader.GetString(0))
                        End If

                    End While

                End Using

            End Using

            cloudReadTimer.Stop()

            cloudCount = cloudUUIDs.Count

            LogProgress("Cloud UUIDs loaded: " & cloudCount)
            LogProgress("Cloud read seconds: " & cloudReadTimer.Elapsed.TotalSeconds.ToString("N2"))

            ' ---------------------------------------------------------
            ' IDENTIFY MISSING PAYMENTS
            ' ---------------------------------------------------------

            Dim comparisonTimer As Stopwatch = Stopwatch.StartNew()

            For Each row As DataRow In localRows.Rows

                Dim uuid As String = Convert.ToString(row("UUID")).Trim()

                If String.IsNullOrWhiteSpace(uuid) Then
                    Throw New Exception("A local payment has an empty UUID.")
                End If

                If Not cloudUUIDs.Contains(uuid) Then
                    missingRows.Add(row)
                End If

            Next

            comparisonTimer.Stop()

            missingCount = missingRows.Count

            LogProgress("Payments to insert: " & missingCount)
            LogProgress("Comparison seconds: " & comparisonTimer.Elapsed.TotalSeconds.ToString("N2"))

            If missingCount = 0 Then

                LogProgress("No missing payments.")
                LogProgress("Elapsed seconds: " & totalTimer.Elapsed.TotalSeconds.ToString("N2"))
                LogProgress("========== PAYMENTS SYNC COMPLETE ==========")

                Return True

            End If

            ' ---------------------------------------------------------
            ' INSERT ONLY - ARRAY BINDING
            ' NO UPDATE STATEMENTS ARE EXECUTED.
            ' ---------------------------------------------------------

            Dim insertTimer As Stopwatch = Stopwatch.StartNew()

            Dim insertSQL As String =
                "INSERT INTO PAYMENTS (" &
                "CREATED_BY, CREATED_ON, AMOUNT, VAT, AMOUNTVAT, " &
                "INV_NUMBER, SUPPLIER_ID, KIOSKID, UPDATED_AT, UUID" &
                ") VALUES (" &
                ":CREATED_BY, :CREATED_ON, :AMOUNT, :VAT, :AMOUNTVAT, " &
                ":INV_NUMBER, :SUPPLIER_ID, :KIOSKID, :UPDATED_AT, :UUID" &
                ")"

            Using transaction As OracleTransaction = CloudConn.BeginTransaction()

                Try

                    Using cmd As New OracleCommand(insertSQL, CloudConn)

                        cmd.Transaction = transaction
                        cmd.BindByName = True
                        cmd.ArrayBindCount = 0

                        Dim pCreatedBy = cmd.Parameters.Add("CREATED_BY", OracleDbType.Varchar2)
                        pCreatedBy.Size = 32

                        Dim pCreatedOn = cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp)

                        Dim pAmount = cmd.Parameters.Add("AMOUNT", OracleDbType.Decimal)
                        pAmount.Precision = 10
                        pAmount.Scale = 2

                        Dim pVat = cmd.Parameters.Add("VAT", OracleDbType.Varchar2)
                        pVat.Size = 2

                        Dim pAmountVat = cmd.Parameters.Add("AMOUNTVAT", OracleDbType.Decimal)
                        pAmountVat.Precision = 10
                        pAmountVat.Scale = 2

                        Dim pInvNumber = cmd.Parameters.Add("INV_NUMBER", OracleDbType.Varchar2)
                        pInvNumber.Size = 32

                        Dim pSupplierID = cmd.Parameters.Add("SUPPLIER_ID", OracleDbType.Varchar2)
                        pSupplierID.Size = 32

                        Dim pKioskID = cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2)
                        pKioskID.Size = 32

                        Dim pUpdatedAt = cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp)

                        Dim pUUID = cmd.Parameters.Add("UUID", OracleDbType.Varchar2)
                        pUUID.Size = 32

                        For offset As Integer = 0 To missingRows.Count - 1 Step BATCH_SIZE

                            Dim batchCount As Integer =
                                Math.Min(BATCH_SIZE, missingRows.Count - offset)

                            Dim createdBy(batchCount - 1) As Object
                            Dim createdOn(batchCount - 1) As Object
                            Dim amount(batchCount - 1) As Object
                            Dim vat(batchCount - 1) As Object
                            Dim amountVat(batchCount - 1) As Object
                            Dim invNumber(batchCount - 1) As Object
                            Dim supplierID(batchCount - 1) As Object
                            Dim kioskIDs(batchCount - 1) As Object
                            Dim updatedAt(batchCount - 1) As Object
                            Dim uuids(batchCount - 1) As Object

                            For i As Integer = 0 To batchCount - 1

                                Dim row As DataRow = missingRows(offset + i)

                                createdBy(i) = If(row.IsNull("CREATED_BY"), DBNull.Value, row("CREATED_BY"))
                                createdOn(i) = If(row.IsNull("CREATED_ON"), DBNull.Value, row("CREATED_ON"))
                                amount(i) = If(row.IsNull("AMOUNT"), DBNull.Value, row("AMOUNT"))
                                vat(i) = If(row.IsNull("VAT"), DBNull.Value, row("VAT"))
                                amountVat(i) = If(row.IsNull("AMOUNTVAT"), DBNull.Value, row("AMOUNTVAT"))
                                invNumber(i) = If(row.IsNull("INV_NUMBER"), DBNull.Value, row("INV_NUMBER"))
                                supplierID(i) = If(row.IsNull("SUPPLIER_ID"), DBNull.Value, row("SUPPLIER_ID"))
                                kioskIDs(i) = kioskID
                                updatedAt(i) = If(row.IsNull("UPDATED_AT"), DBNull.Value, row("UPDATED_AT"))
                                uuids(i) = row("UUID").ToString()

                            Next

                            pCreatedBy.Value = createdBy
                            pCreatedOn.Value = createdOn
                            pAmount.Value = amount
                            pVat.Value = vat
                            pAmountVat.Value = amountVat
                            pInvNumber.Value = invNumber
                            pSupplierID.Value = supplierID
                            pKioskID.Value = kioskIDs
                            pUpdatedAt.Value = updatedAt
                            pUUID.Value = uuids

                            cmd.ArrayBindCount = batchCount

                            Dim affected As Integer = cmd.ExecuteNonQuery()

                            insertedCount += batchCount

                            LogProgress(
                                "PAYMENTS batch: " &
                                Math.Min(offset + batchCount, missingCount) &
                                " / " & missingCount &
                                " | ExecuteNonQuery: " & affected)

                        Next

                    End Using

                    transaction.Commit()

                Catch
                    Try
                        transaction.Rollback()
                    Catch
                    End Try

                    Throw

                End Try

            End Using

            insertTimer.Stop()

            ' ---------------------------------------------------------
            ' SUMMARY
            ' ---------------------------------------------------------

            LogProgress("")
            LogProgress("========== PAYMENTS SYNC RESULTS ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Local payments: " & localCount)
            LogProgress("Cloud payments before sync: " & cloudCount)
            LogProgress("Missing payments: " & missingCount)
            LogProgress("Inserted payments: " & insertedCount)
            LogProgress("Insert seconds: " & insertTimer.Elapsed.TotalSeconds.ToString("N2"))
            LogProgress("Total elapsed seconds: " & totalTimer.Elapsed.TotalSeconds.ToString("N2"))
            LogProgress("========== PAYMENTS SYNC COMPLETE ==========")

            Return True

        Catch ex As Exception

            LogProgress("PAYMENTS SYNC ERROR: " & ex.Message)
            LogProgress("Elapsed seconds: " & totalTimer.Elapsed.TotalSeconds.ToString("N2"))

            Return False

        End Try

    End Function

    Private Sub btnSyncPayments_Click(sender As Object, e As EventArgs) Handles btnSyncPayments.Click

        Try
            Dim kioskID As String = InputBox(
        "Enter the KIOSKID to synchronize:",
        "RECEIPTS Synchronization"
    ).Trim()

            If String.IsNullOrWhiteSpace(kioskID) Then
                MessageBox.Show("KIOSKID is required.")
                Return
            End If

            Dim result As DialogResult = MessageBox.Show(
                "How would you like to synchronize PAYMENTS?" & vbCrLf & vbCrLf &
                "YES  = Dry Run (no changes)" & vbCrLf &
                "NO   = Actual Synchronization" & vbCrLf &
                "CANCEL = Exit",
                "PAYMENTS Synchronization",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question)

            If result = DialogResult.Cancel Then Return

            Dim dryRun As Boolean = (result = DialogResult.Yes)

            btnSyncPayments.Enabled = False
            Cursor = Cursors.WaitCursor

            Dim success As Boolean = SyncPayments(kioskID, dryRun)

            If success Then
                MessageBox.Show(
                    If(dryRun,
                       "PAYMENTS Dry Run completed successfully.",
                       "PAYMENTS synchronization completed successfully."),
                    "PAYMENTS Synchronization",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)
            Else
                MessageBox.Show(
                    "PAYMENTS synchronization failed. Check the synchronization log.",
                    "PAYMENTS Synchronization",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error)
            End If

        Catch ex As Exception

            MessageBox.Show(
                "PAYMENTS synchronization error: " & ex.Message,
                "PAYMENTS Synchronization",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally
            btnSyncPayments.Enabled = True
            Cursor = Cursors.Default
        End Try

    End Sub

    Public Function SyncBarcodes(kioskID As String, dryRun As Boolean) As Boolean

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()
        Dim uploadTimer As Stopwatch

        Dim localCount As Integer = 0
        Dim cloudDeleted As Integer = 0
        Dim uploaded As Integer = 0

        Dim batchSize As Integer = 1000

        Dim cloudTransaction As OracleTransaction = Nothing
        Dim cloudTransactionStarted As Boolean = False

        Try

            LogProgress("========== BARCODES SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL"))

            If String.IsNullOrWhiteSpace(kioskID) Then
                LogProgress("ERROR: KIOSKID is empty.")
                Return False
            End If

            '--------------------------------------------------
            ' OPEN CONNECTIONS
            '--------------------------------------------------

            If Not OpenLocalConn() Then
                LogProgress("ERROR: Cannot open local Oracle connection.")
                Return False
            End If

            If Not OpenCloudConn() Then
                LogProgress("ERROR: Cannot open cloud Oracle connection.")
                Return False
            End If

            '--------------------------------------------------
            ' CHECK REQUIRED LOCAL TABLES
            '--------------------------------------------------

            Dim requiredLocalColumns As String() = {
            "BARCODE",
            "PRODUCT_SERNO",
            "KIOSKID",
            "UPDATED_AT",
            "PRODUCT_UUID"
        }

            Dim missingLocalColumns As New List(Of String)

            For Each columnName As String In requiredLocalColumns

                If Not BarcodeColumnExists(LocalConn, "BARCODES", columnName) Then
                    missingLocalColumns.Add(columnName)
                End If

            Next

            If Not BarcodeColumnExists(LocalConn, "PRODUCTS", "SERNO") Then
                LogProgress("ERROR: PRODUCTS.SERNO does not exist locally.")
                Return False
            End If

            If Not BarcodeColumnExists(LocalConn, "PRODUCTS", "UUID") Then
                LogProgress("ERROR: PRODUCTS.UUID does not exist locally.")
                Return False
            End If

            If missingLocalColumns.Count > 0 Then

                LogProgress("Missing local BARCODES columns: " &
                        String.Join(", ", missingLocalColumns))

                If dryRun Then
                    LogProgress("DRY RUN: Local schema would need modification.")
                    Return False
                End If

                ' Add only missing columns.

                If Not BarcodeColumnExists(LocalConn, "BARCODES", "KIOSKID") Then

                    Using cmd As New OracleCommand(
                    "ALTER TABLE BARCODES ADD (KIOSKID VARCHAR2(32 BYTE))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                If Not BarcodeColumnExists(LocalConn, "BARCODES", "UPDATED_AT") Then

                    Using cmd As New OracleCommand(
                    "ALTER TABLE BARCODES ADD (UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                If Not BarcodeColumnExists(LocalConn, "BARCODES", "PRODUCT_UUID") Then

                    Using cmd As New OracleCommand(
                    "ALTER TABLE BARCODES ADD (PRODUCT_UUID VARCHAR2(32 BYTE))",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                End If

                LogProgress("Local BARCODES schema updated.")

            End If

            '--------------------------------------------------
            ' CHECK CLOUD TABLE STRUCTURE
            '--------------------------------------------------

            For Each columnName As String In requiredLocalColumns

                If Not BarcodeColumnExists(CloudConn, "BARCODES", columnName) Then

                    LogProgress("ERROR: Cloud BARCODES is missing column: " & columnName)
                    Return False

                End If

            Next

            '--------------------------------------------------
            ' KIOSK ISOLATION CHECK
            '--------------------------------------------------

            Dim foreignKioskRows As Integer

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM BARCODES " &
            "WHERE KIOSKID IS NOT NULL AND KIOSKID <> :KIOSKID",
            LocalConn)

                cmd.BindByName = True
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                foreignKioskRows = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            If foreignKioskRows > 0 Then

                LogProgress("ERROR: Local BARCODES contains records belonging to another kiosk.")
                LogProgress("Foreign records: " & foreignKioskRows)
                LogProgress("Upload cancelled to protect kiosk isolation.")

                Return False

            End If

            '--------------------------------------------------
            ' COUNT RECORDS WITH MISSING KIOSKID
            '--------------------------------------------------

            Dim missingKioskRows As Integer

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM BARCODES WHERE KIOSKID IS NULL",
            LocalConn)

                missingKioskRows = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            '--------------------------------------------------
            ' COUNT RECORDS WITH MISSING UPDATED_AT
            '--------------------------------------------------

            Dim missingUpdatedRows As Integer

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM BARCODES WHERE UPDATED_AT IS NULL",
            LocalConn)

                missingUpdatedRows = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            '--------------------------------------------------
            ' POPULATE REQUIRED COLUMNS
            '--------------------------------------------------

            If Not dryRun Then

                If missingKioskRows > 0 Then

                    Using cmd As New OracleCommand(
                    "UPDATE BARCODES SET KIOSKID = :KIOSKID WHERE KIOSKID IS NULL",
                    LocalConn)

                        cmd.BindByName = True
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("KIOSKID populated: " & missingKioskRows)

                End If

                If missingUpdatedRows > 0 Then

                    Using cmd As New OracleCommand(
                    "UPDATE BARCODES SET UPDATED_AT = SYSTIMESTAMP WHERE UPDATED_AT IS NULL",
                    LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("UPDATED_AT populated: " & missingUpdatedRows)

                End If

                ' Populate PRODUCT_UUID using PRODUCTS.SERNO.
                ' Existing PRODUCT_UUID values are refreshed as well.

                Using cmd As New OracleCommand(
                "UPDATE BARCODES B " &
                "SET B.PRODUCT_UUID = (" &
                "    SELECT P.UUID " &
                "    FROM PRODUCTS P " &
                "    WHERE P.SERNO = B.PRODUCT_SERNO" &
                ") " &
                "WHERE EXISTS (" &
                "    SELECT 1 " &
                "    FROM PRODUCTS P " &
                "    WHERE P.SERNO = B.PRODUCT_SERNO" &
                ")",
                LocalConn)

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("PRODUCT_UUID populated/refreshed. Rows: " & affected)

                End Using

            End If

            '--------------------------------------------------
            ' VALIDATE LOCAL DATA
            '--------------------------------------------------

            Dim invalidRows As Integer

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM BARCODES " &
            "WHERE KIOSKID = :KIOSKID " &
            "AND (PRODUCT_UUID IS NULL OR UPDATED_AT IS NULL)",
            LocalConn)

                cmd.BindByName = True
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                invalidRows = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            If invalidRows > 0 Then

                LogProgress("ERROR: Invalid barcode records detected.")
                LogProgress("Records missing PRODUCT_UUID or UPDATED_AT: " & invalidRows)

                Return False

            End If

            ' Check that every barcode has a product reference.
            ' This also catches PRODUCT_SERNO values with no matching product.

            Dim unmatchedProducts As Integer

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) " &
            "FROM BARCODES B " &
            "WHERE B.KIOSKID = :KIOSKID " &
            "AND NOT EXISTS (" &
            "    SELECT 1 FROM PRODUCTS P " &
            "    WHERE P.SERNO = B.PRODUCT_SERNO " &
            "    AND P.UUID = B.PRODUCT_UUID" &
            ")",
            LocalConn)

                cmd.BindByName = True
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                unmatchedProducts = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            If unmatchedProducts > 0 Then

                LogProgress("ERROR: Some barcodes do not have a valid matching product.")
                LogProgress("Unmatched records: " & unmatchedProducts)

                Return False

            End If

            '--------------------------------------------------
            ' COUNT LOCAL RECORDS
            '--------------------------------------------------

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM BARCODES WHERE KIOSKID = :KIOSKID",
            LocalConn)

                cmd.BindByName = True
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                localCount = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            LogProgress("Local barcode records: " & localCount)

            '--------------------------------------------------
            ' DRY RUN
            '--------------------------------------------------

            If dryRun Then

                LogProgress("========== DRY RUN RESULTS ==========")
                LogProgress("Local records to upload: " & localCount)
                LogProgress("Cloud records that would be deleted: selected kiosk only.")
                LogProgress("Cloud records that would be inserted: " & localCount)
                LogProgress("No changes made.")

                Return True

            End If

            '--------------------------------------------------
            ' START CLOUD TRANSACTION
            '--------------------------------------------------

            cloudTransaction = CloudConn.BeginTransaction()
            cloudTransactionStarted = True

            '--------------------------------------------------
            ' DELETE EXISTING CLOUD RECORDS FOR THIS KIOSK
            '--------------------------------------------------

            Using cmd As New OracleCommand(
            "DELETE FROM BARCODES WHERE KIOSKID = :KIOSKID",
            CloudConn)

                cmd.Transaction = cloudTransaction
                cmd.BindByName = True

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                cloudDeleted = cmd.ExecuteNonQuery()

            End Using

            LogProgress("Cloud records deleted for this kiosk: " & cloudDeleted)

            '--------------------------------------------------
            ' READ LOCAL RECORDS AND ARRAY-BIND INSERT
            '--------------------------------------------------

            uploadTimer = Stopwatch.StartNew()

            Using localCmd As New OracleCommand(
            "SELECT BARCODE, PRODUCT_SERNO, KIOSKID, UPDATED_AT, PRODUCT_UUID " &
            "FROM BARCODES " &
            "WHERE KIOSKID = :KIOSKID " &
            "ORDER BY BARCODE, PRODUCT_SERNO",
            LocalConn)

                localCmd.BindByName = True
                localCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                Using reader As OracleDataReader = localCmd.ExecuteReader()

                    Dim barcodeValues As New List(Of Object)
                    Dim productSernoValues As New List(Of Object)
                    Dim kioskValues As New List(Of Object)
                    Dim updatedValues As New List(Of Object)
                    Dim productUuidValues As New List(Of Object)

                    While reader.Read()

                        barcodeValues.Add(reader.GetValue(0))
                        productSernoValues.Add(reader.GetValue(1))
                        kioskValues.Add(reader.GetValue(2))
                        updatedValues.Add(reader.GetValue(3))
                        productUuidValues.Add(reader.GetValue(4))

                        If barcodeValues.Count >= batchSize Then

                            InsertBarcodeBatch(
                            CloudConn,
                            cloudTransaction,
                            barcodeValues,
                            productSernoValues,
                            kioskValues,
                            updatedValues,
                            productUuidValues)

                            uploaded += barcodeValues.Count

                            barcodeValues.Clear()
                            productSernoValues.Clear()
                            kioskValues.Clear()
                            updatedValues.Clear()
                            productUuidValues.Clear()

                            LogProgress("Barcodes uploaded: " & uploaded & " / " & localCount)

                        End If

                    End While

                    ' Insert remaining records.

                    If barcodeValues.Count > 0 Then

                        InsertBarcodeBatch(
                        CloudConn,
                        cloudTransaction,
                        barcodeValues,
                        productSernoValues,
                        kioskValues,
                        updatedValues,
                        productUuidValues)

                        uploaded += barcodeValues.Count

                    End If

                End Using

            End Using

            uploadTimer.Stop()

            LogProgress("Uploaded records: " & uploaded)
            LogProgress("Upload time: " & uploadTimer.Elapsed.TotalSeconds.ToString("N2") & " seconds")

            '--------------------------------------------------
            ' VERIFY CLOUD COUNT BEFORE COMMIT
            '--------------------------------------------------

            Dim cloudCount As Integer

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM BARCODES WHERE KIOSKID = :KIOSKID",
            CloudConn)

                cmd.Transaction = cloudTransaction
                cmd.BindByName = True

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32).Value = kioskID

                cloudCount = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

            If cloudCount <> localCount Then

                Throw New Exception(
                "Cloud verification failed. Local count: " &
                localCount & ", Cloud count: " & cloudCount)

            End If

            '--------------------------------------------------
            ' COMMIT
            '--------------------------------------------------

            cloudTransaction.Commit()
            cloudTransactionStarted = False

            LogProgress("Cloud transaction committed successfully.")

            totalTimer.Stop()

            LogProgress("========== BARCODES SYNC COMPLETED ==========")
            LogProgress("Local records: " & localCount)
            LogProgress("Cloud records deleted: " & cloudDeleted)
            LogProgress("Cloud records inserted: " & uploaded)
            LogProgress("Final cloud count: " & cloudCount)
            LogProgress("Total elapsed: " & totalTimer.Elapsed.TotalSeconds.ToString("N2") & " seconds")

            Return True

        Catch ex As Exception

            If cloudTransactionStarted AndAlso cloudTransaction IsNot Nothing Then

                Try
                    cloudTransaction.Rollback()
                    LogProgress("Cloud transaction rolled back.")

                Catch rollbackEx As Exception

                    LogProgress("ROLLBACK ERROR: " & rollbackEx.Message)

                End Try

            End If

            LogProgress("BARCODES SYNC ERROR: " & ex.Message)

            Return False

        Finally

            If cloudTransaction IsNot Nothing Then
                cloudTransaction.Dispose()
            End If

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Function

    Private Sub InsertBarcodeBatch(
    connection As OracleConnection,
    transaction As OracleTransaction,
    barcodeValues As List(Of Object),
    productSernoValues As List(Of Object),
    kioskValues As List(Of Object),
    updatedValues As List(Of Object),
    productUuidValues As List(Of Object))

        Dim batchCount As Integer = barcodeValues.Count

        If batchCount = 0 Then Return

        Using cmd As New OracleCommand(
        "INSERT INTO BARCODES " &
        "(BARCODE, PRODUCT_SERNO, KIOSKID, UPDATED_AT, PRODUCT_UUID) " &
        "VALUES " &
        "(:BARCODE, :PRODUCT_SERNO, :KIOSKID, :UPDATED_AT, :PRODUCT_UUID)",
        connection)

            cmd.Transaction = transaction
            cmd.BindByName = True
            cmd.ArrayBindCount = batchCount

            Dim pBarcode = cmd.Parameters.Add("BARCODE", OracleDbType.Varchar2, 32)
            pBarcode.Value = barcodeValues.ToArray()

            Dim pSerno = cmd.Parameters.Add("PRODUCT_SERNO", OracleDbType.Decimal)
            pSerno.Value = productSernoValues.ToArray()

            Dim pKiosk = cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2, 32)
            pKiosk.Value = kioskValues.ToArray()

            Dim pUpdated = cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp)
            pUpdated.Value = updatedValues.ToArray()

            Dim pProductUuid = cmd.Parameters.Add("PRODUCT_UUID", OracleDbType.Varchar2, 32)
            pProductUuid.Value = productUuidValues.ToArray()

            cmd.ExecuteNonQuery()

        End Using

    End Sub

    Private Function BarcodeColumnExists(
    connection As OracleConnection,
    tableName As String,
    columnName As String) As Boolean

        Using cmd As New OracleCommand(
        "SELECT COUNT(*) " &
        "FROM USER_TAB_COLUMNS " &
        "WHERE TABLE_NAME = :TABLE_NAME " &
        "AND COLUMN_NAME = :COLUMN_NAME",
        connection)

            cmd.BindByName = True

            cmd.Parameters.Add("TABLE_NAME", OracleDbType.Varchar2).Value =
            tableName.ToUpperInvariant()

            cmd.Parameters.Add("COLUMN_NAME", OracleDbType.Varchar2).Value =
            columnName.ToUpperInvariant()

            Return Convert.ToInt32(cmd.ExecuteScalar()) > 0

        End Using

    End Function

    Private Sub btnSyncBarcodes_Click(
    sender As Object,
    e As EventArgs) Handles btnSyncBarcodes.Click

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "Users Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim result As DialogResult = MessageBox.Show(
        "YES = Dry Run" & Environment.NewLine &
        "NO = Actual Synchronization" & Environment.NewLine &
        "CANCEL = Abort",
        "Synchronize BARCODES",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then Return

        Dim dryRun As Boolean = (result = DialogResult.Yes)


        Dim success As Boolean = SyncBarcodes(kioskID, dryRun)

        If success Then

            MessageBox.Show(
            If(dryRun,
               "BARCODES dry run completed successfully.",
               "BARCODES synchronization completed successfully."),
            "BARCODES",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        Else

            MessageBox.Show(
            "BARCODES synchronization failed. Check the progress log.",
            "BARCODES",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        End If

    End Sub

    Public Function SyncBoxBarcodes(kioskID As String, dryRun As Boolean) As Boolean

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()
        Dim localReadTimer As New Stopwatch()
        Dim cloudUploadTimer As New Stopwatch()

        Dim batchSize As Integer = 1000

        Dim localCount As Long = 0
        Dim cloudPreviousCount As Long = 0
        Dim insertedCount As Long = 0
        Dim batchCount As Integer = 0

        Dim missingKioskID As Long = 0
        Dim missingUpdatedAt As Long = 0
        Dim missingProductUUID As Long = 0

        Dim transaction As OracleTransaction = Nothing
        Dim success As Boolean = False

        Try

            LogProgress("========== BOXBARCODES SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL"))

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID cannot be empty.")
            End If

            '========================================================
            ' 1. OPEN CONNECTIONS
            '========================================================

            If Not OpenLocalConn() Then
                Throw New Exception("Could not open local Oracle connection.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Could not open cloud Oracle connection.")
            End If

            '========================================================
            ' 2. CHECK REQUIRED CLOUD COLUMNS
            '========================================================

            Dim requiredColumns As String() = {
                "BARCODE",
                "PRODUCT_SERNO",
                "KIOSKID",
                "UPDATED_AT",
                "PRODUCT_UUID"
            }

            For Each columnName As String In requiredColumns

                If Not BoxBarcodeColumnExists(CloudConn, "BOXBARCODES", columnName) Then
                    Throw New Exception(
                        "Cloud BOXBARCODES is missing column: " & columnName)
                End If

            Next

            LogProgress("Cloud BOXBARCODES structure validated.")

            '========================================================
            ' 3. CHECK LOCAL TABLE
            '========================================================

            For Each columnName As String In requiredColumns

                If Not BoxBarcodeColumnExists(LocalConn, "BOXBARCODES", columnName) Then

                    If dryRun Then

                        LogProgress("DRY RUN: Local BOXBARCODES is missing column " &
                                    columnName)

                    Else

                        Select Case columnName

                            Case "KIOSKID"

                                Using cmd As New OracleCommand(
                                    "ALTER TABLE BOXBARCODES ADD (KIOSKID VARCHAR2(32 BYTE))",
                                    LocalConn)

                                    cmd.ExecuteNonQuery()
                                End Using

                            Case "UPDATED_AT"

                                Using cmd As New OracleCommand(
                                    "ALTER TABLE BOXBARCODES ADD (UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)",
                                    LocalConn)

                                    cmd.ExecuteNonQuery()
                                End Using

                            Case "PRODUCT_UUID"

                                Using cmd As New OracleCommand(
                                    "ALTER TABLE BOXBARCODES ADD (PRODUCT_UUID VARCHAR2(32 BYTE))",
                                    LocalConn)

                                    cmd.ExecuteNonQuery()
                                End Using

                            Case Else

                                Throw New Exception(
                                    "Required local column is missing: " & columnName)

                        End Select

                        LogProgress("Added local column: " & columnName)

                    End If

                End If

            Next

            '========================================================
            ' 4. POPULATE KIOSKID
            '========================================================

            If Not dryRun Then

                Using cmd As New OracleCommand(
                    "UPDATE BOXBARCODES " &
                    "SET KIOSKID = :KIOSKID " &
                    "WHERE KIOSKID IS NULL",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2,
                        32).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("KIOSKID populated. Rows: " & affected)

                End Using

            End If

            '========================================================
            ' 5. POPULATE UPDATED_AT
            '========================================================

            If Not dryRun Then

                Using cmd As New OracleCommand(
                    "UPDATE BOXBARCODES " &
                    "SET UPDATED_AT = SYSTIMESTAMP " &
                    "WHERE KIOSKID = :KIOSKID " &
                    "AND UPDATED_AT IS NULL",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2,
                        32).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("UPDATED_AT populated. Rows: " & affected)

                End Using

            End If

            '========================================================
            ' 6. POPULATE PRODUCT_UUID
            '========================================================

            If Not dryRun Then

                Using cmd As New OracleCommand(
                    "UPDATE BOXBARCODES B " &
                    "SET B.PRODUCT_UUID = (" &
                    "    SELECT P.UUID " &
                    "    FROM PRODUCTS P " &
                    "    WHERE P.SERNO = B.PRODUCT_SERNO" &
                    ") " &
                    "WHERE B.KIOSKID = :KIOSKID " &
                    "AND EXISTS (" &
                    "    SELECT 1 " &
                    "    FROM PRODUCTS P " &
                    "    WHERE P.SERNO = B.PRODUCT_SERNO" &
                    ")",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2,
                        32).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("PRODUCT_UUID populated/refreshed. Rows: " & affected)

                End Using

            End If

            '========================================================
            ' 7. COUNT LOCAL RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM BOXBARCODES " &
                "WHERE KIOSKID = :KIOSKID",
                LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                localCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            LogProgress("Local BOXBARCODES records: " & localCount)

            '========================================================
            ' 8. VALIDATE LOCAL RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "SELECT " &
                "    SUM(CASE WHEN KIOSKID IS NULL THEN 1 ELSE 0 END), " &
                "    SUM(CASE WHEN UPDATED_AT IS NULL THEN 1 ELSE 0 END), " &
                "    SUM(CASE WHEN PRODUCT_UUID IS NULL THEN 1 ELSE 0 END) " &
                "FROM BOXBARCODES " &
                "WHERE KIOSKID = :KIOSKID",
                LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    If reader.Read() Then

                        missingKioskID =
                            If(reader.IsDBNull(0), 0, Convert.ToInt64(reader.GetValue(0)))

                        missingUpdatedAt =
                            If(reader.IsDBNull(1), 0, Convert.ToInt64(reader.GetValue(1)))

                        missingProductUUID =
                            If(reader.IsDBNull(2), 0, Convert.ToInt64(reader.GetValue(2)))

                    End If

                End Using

            End Using

            If missingKioskID > 0 OrElse
               missingUpdatedAt > 0 OrElse
               missingProductUUID > 0 Then

                LogProgress("ERROR: Invalid BOXBARCODES records detected.")
                LogProgress("Missing KIOSKID: " & missingKioskID)
                LogProgress("Missing UPDATED_AT: " & missingUpdatedAt)
                LogProgress("Missing PRODUCT_UUID: " & missingProductUUID)

                Throw New Exception("Invalid BOXBARCODES records detected.")
            End If

            LogProgress("Local BOXBARCODES validation passed.")

            '========================================================
            ' 9. COUNT EXISTING CLOUD RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM BOXBARCODES " &
                "WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                cloudPreviousCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            LogProgress("Existing cloud records: " & cloudPreviousCount)

            '========================================================
            ' 10. DRY RUN
            '========================================================

            If dryRun Then

                LogProgress("DRY RUN: No records were modified.")
                LogProgress("Records that would be uploaded: " & localCount)

                success = True
                Return True

            End If

            '========================================================
            ' 11. START CLOUD TRANSACTION
            '========================================================

            transaction = CloudConn.BeginTransaction()

            '========================================================
            ' 12. DELETE ONLY SELECTED KIOSK RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "DELETE FROM BOXBARCODES WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.Transaction = transaction
                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Dim deleted As Integer = cmd.ExecuteNonQuery()

                LogProgress("Cloud records deleted for selected kiosk: " & deleted)

            End Using

            '========================================================
            ' 13. READ LOCAL RECORDS AND UPLOAD IN BATCHES
            '========================================================

            Dim barcodeValues As New List(Of String)(batchSize)
            Dim productSernoValues As New List(Of Decimal)(batchSize)
            Dim kioskValues As New List(Of String)(batchSize)
            Dim updatedValues As New List(Of DateTime)(batchSize)
            Dim productUUIDValues As New List(Of String)(batchSize)

            localReadTimer.Start()
            cloudUploadTimer.Start()

            Using cmd As New OracleCommand(
                "SELECT BARCODE, PRODUCT_SERNO, KIOSKID, UPDATED_AT, PRODUCT_UUID " &
                "FROM BOXBARCODES " &
                "WHERE KIOSKID = :KIOSKID " &
                "ORDER BY BARCODE",
                LocalConn)

                cmd.BindByName = True
                cmd.FetchSize = 1024 * 1024

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        barcodeValues.Add(reader.GetString(0))
                        productSernoValues.Add(Convert.ToDecimal(reader.GetValue(1)))
                        kioskValues.Add(reader.GetString(2))
                        updatedValues.Add(reader.GetDateTime(3))
                        productUUIDValues.Add(reader.GetString(4))

                        If barcodeValues.Count >= batchSize Then

                            localReadTimer.Stop()
                            cloudUploadTimer.Start()

                            InsertBoxBarcodeBatch(
                                CloudConn,
                                transaction,
                                barcodeValues.ToArray(),
                                productSernoValues.ToArray(),
                                kioskValues.ToArray(),
                                updatedValues.ToArray(),
                                productUUIDValues.ToArray())

                            insertedCount += barcodeValues.Count
                            batchCount += 1

                            LogProgress(
                                "Uploaded batch " & batchCount &
                                ". Records: " & insertedCount & "/" & localCount)

                            barcodeValues.Clear()
                            productSernoValues.Clear()
                            kioskValues.Clear()
                            updatedValues.Clear()
                            productUUIDValues.Clear()

                            cloudUploadTimer.Stop()
                            localReadTimer.Start()

                        End If

                    End While

                End Using

            End Using

            localReadTimer.Stop()

            '========================================================
            ' 14. INSERT REMAINING RECORDS
            '========================================================

            If barcodeValues.Count > 0 Then

                InsertBoxBarcodeBatch(
                    CloudConn,
                    transaction,
                    barcodeValues.ToArray(),
                    productSernoValues.ToArray(),
                    kioskValues.ToArray(),
                    updatedValues.ToArray(),
                    productUUIDValues.ToArray())

                insertedCount += barcodeValues.Count
                batchCount += 1

                LogProgress(
                    "Uploaded final batch. Records: " & insertedCount & "/" & localCount)

            End If

            '========================================================
            ' 15. VERIFY CLOUD COUNT
            '========================================================

            Dim cloudFinalCount As Long = 0

            Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM BOXBARCODES " &
                "WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.Transaction = transaction
                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                cloudFinalCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            LogProgress("Local records: " & localCount)
            LogProgress("Cloud records after upload: " & cloudFinalCount)

            If cloudFinalCount <> localCount Then

                Throw New Exception(
                    "BOXBARCODES verification failed. " &
                    "Local: " & localCount &
                    ", Cloud: " & cloudFinalCount)

            End If

            '========================================================
            ' 16. COMMIT
            '========================================================

            transaction.Commit()
            transaction.Dispose()
            transaction = Nothing

            success = True

            LogProgress("BOXBARCODES sync completed successfully.")

            Return True

        Catch ex As Exception

            If transaction IsNot Nothing Then

                Try
                    transaction.Rollback()
                    LogProgress("Cloud transaction rolled back.")

                Catch rollbackEx As Exception

                    LogProgress("Rollback error: " & rollbackEx.Message)

                End Try

            End If

            LogProgress("BOXBARCODES SYNC ERROR: " & ex.Message)

            Return False

        Finally

            If transaction IsNot Nothing Then

                Try
                    transaction.Dispose()
                Catch
                End Try

            End If

            totalTimer.Stop()

            LogProgress("========== BOXBARCODES SYNC SUMMARY ==========")
            LogProgress("Local records: " & localCount)
            LogProgress("Previously in cloud: " & cloudPreviousCount)
            LogProgress("Uploaded records: " & insertedCount)
            LogProgress("Batches: " & batchCount)
            LogProgress("Local read seconds: " & localReadTimer.Elapsed.TotalSeconds.ToString("F2"))
            LogProgress("Cloud upload seconds: " & cloudUploadTimer.Elapsed.TotalSeconds.ToString("F2"))
            LogProgress("Total elapsed seconds: " & totalTimer.Elapsed.TotalSeconds.ToString("F2"))
            LogProgress("Result: " & If(success, "SUCCESS", "FAILED"))
            LogProgress("==============================================")

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Function

    Private Function BoxBarcodeColumnExists(
    connection As OracleConnection,
    tableName As String,
    columnName As String) As Boolean

        Using cmd As New OracleCommand(
            "SELECT COUNT(*) " &
            "FROM USER_TAB_COLUMNS " &
            "WHERE TABLE_NAME = :TABLE_NAME " &
            "AND COLUMN_NAME = :COLUMN_NAME",
            connection)

            cmd.BindByName = True

            cmd.Parameters.Add(
                "TABLE_NAME",
                OracleDbType.Varchar2).Value = tableName.ToUpperInvariant()

            cmd.Parameters.Add(
                "COLUMN_NAME",
                OracleDbType.Varchar2).Value = columnName.ToUpperInvariant()

            Return Convert.ToInt32(cmd.ExecuteScalar()) > 0

        End Using

    End Function

    Private Sub InsertBoxBarcodeBatch(
    connection As OracleConnection,
    transaction As OracleTransaction,
    barcodeValues As String(),
    productSernoValues As Decimal(),
    kioskValues As String(),
    updatedValues As DateTime(),
    productUUIDValues As String())

        Dim batchCount As Integer = barcodeValues.Length

        If batchCount = 0 Then Return

        Using cmd As New OracleCommand(
            "INSERT INTO BOXBARCODES " &
            "(BARCODE, PRODUCT_SERNO, KIOSKID, UPDATED_AT, PRODUCT_UUID) " &
            "VALUES " &
            "(:BARCODE, :PRODUCT_SERNO, :KIOSKID, :UPDATED_AT, :PRODUCT_UUID)",
            connection)

            cmd.Transaction = transaction
            cmd.BindByName = True
            cmd.ArrayBindCount = batchCount

            cmd.Parameters.Add(
                "BARCODE",
                OracleDbType.Varchar2,
                barcodeValues,
                ParameterDirection.Input)

            cmd.Parameters.Add(
                "PRODUCT_SERNO",
                OracleDbType.Decimal,
                productSernoValues,
                ParameterDirection.Input)

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2,
                kioskValues,
                ParameterDirection.Input)

            cmd.Parameters.Add(
                "UPDATED_AT",
                OracleDbType.TimeStamp,
                updatedValues,
                ParameterDirection.Input)

            cmd.Parameters.Add(
                "PRODUCT_UUID",
                OracleDbType.Varchar2,
                productUUIDValues,
                ParameterDirection.Input)

            cmd.ExecuteNonQuery()

        End Using

    End Sub

    Private Sub btnSyncBoxBarcodes_Click(
    sender As Object,
    e As EventArgs) Handles btnSyncBoxBarcodes.Click

        Dim result As DialogResult = MessageBox.Show(
        "Choose the BOXBARCODES sync mode:" & vbCrLf & vbCrLf &
        "YES = Dry Run (no changes)" & vbCrLf &
        "NO = Actual Sync" & vbCrLf &
        "CANCEL = Abort",
        "BOXBARCODES Sync",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then
            Return
        End If

        Dim dryRun As Boolean = (result = DialogResult.Yes)

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "Users Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        If Not SyncBoxBarcodes(kioskID, dryRun) Then

            MessageBox.Show(
            "BOXBARCODES sync failed. Check the progress log for details.",
            "BOXBARCODES Sync",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Else

            MessageBox.Show(
            If(dryRun,
               "BOXBARCODES dry run completed.",
               "BOXBARCODES sync completed successfully."),
            "BOXBARCODES Sync",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        End If

    End Sub

    Public Function SyncLottery(kioskID As String, dryRun As Boolean) As Boolean

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()
        Dim uploadTimer As New Stopwatch()

        Const BATCH_SIZE As Integer = 1000

        Dim localCount As Long = 0
        Dim cloudPreviousCount As Long = 0
        Dim insertedCount As Long = 0
        Dim batchCount As Integer = 0

        Dim missingKioskID As Long = 0
        Dim missingUpdatedAt As Long = 0

        Dim transaction As OracleTransaction = Nothing
        Dim success As Boolean = False

        Try

            LogProgress("========== LOTTERY SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL"))

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID cannot be empty.")
            End If

            '========================================================
            ' 1. OPEN CONNECTIONS
            '========================================================

            If Not OpenLocalConn() Then
                Throw New Exception("Could not open local Oracle connection.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Could not open cloud Oracle connection.")
            End If

            '========================================================
            ' 2. VALIDATE CLOUD STRUCTURE
            '========================================================

            Dim requiredColumns As String() = {
                "BARCODE",
                "KIOSKID",
                "UPDATED_AT"
            }

            For Each columnName As String In requiredColumns

                If Not LotteryColumnExists(CloudConn, columnName) Then
                    Throw New Exception(
                        "Cloud LOTTERY is missing column: " & columnName)
                End If

            Next

            LogProgress("Cloud LOTTERY structure validated.")

            '========================================================
            ' 3. VALIDATE / CREATE LOCAL COLUMNS
            '========================================================

            If Not LotteryColumnExists(LocalConn, "BARCODE") Then
                Throw New Exception("Local LOTTERY is missing BARCODE.")
            End If

            If Not LotteryColumnExists(LocalConn, "KIOSKID") Then

                If dryRun Then

                    Throw New Exception(
                        "DRY RUN: Local LOTTERY is missing KIOSKID. " &
                        "Run actual sync to add the column.")

                Else

                    Using cmd As New OracleCommand(
                        "ALTER TABLE LOTTERY ADD (KIOSKID VARCHAR2(32 BYTE))",
                        LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Added local KIOSKID column.")

                End If

            End If

            If Not LotteryColumnExists(LocalConn, "UPDATED_AT") Then

                If dryRun Then

                    Throw New Exception(
                        "DRY RUN: Local LOTTERY is missing UPDATED_AT. " &
                        "Run actual sync to add the column.")

                Else

                    Using cmd As New OracleCommand(
                        "ALTER TABLE LOTTERY ADD " &
                        "(UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)",
                        LocalConn)

                        cmd.ExecuteNonQuery()

                    End Using

                    LogProgress("Added local UPDATED_AT column.")

                End If

            End If

            '========================================================
            ' 4. POPULATE KIOSKID
            '========================================================

            If Not dryRun Then

                Using cmd As New OracleCommand(
                    "UPDATE LOTTERY " &
                    "SET KIOSKID = :KIOSKID " &
                    "WHERE KIOSKID IS NULL",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2,
                        32).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("KIOSKID populated. Rows: " & affected)

                End Using

            End If

            '========================================================
            ' 5. POPULATE UPDATED_AT
            '========================================================

            If Not dryRun Then

                Using cmd As New OracleCommand(
                    "UPDATE LOTTERY " &
                    "SET UPDATED_AT = SYSTIMESTAMP " &
                    "WHERE KIOSKID = :KIOSKID " &
                    "AND UPDATED_AT IS NULL",
                    LocalConn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2,
                        32).Value = kioskID

                    Dim affected As Integer = cmd.ExecuteNonQuery()

                    LogProgress("UPDATED_AT populated. Rows: " & affected)

                End Using

            End If

            '========================================================
            ' 6. COUNT LOCAL RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM LOTTERY " &
                "WHERE KIOSKID = :KIOSKID",
                LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                localCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            LogProgress("Local LOTTERY records: " & localCount)

            '========================================================
            ' 7. VALIDATE LOCAL RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "SELECT " &
                "    SUM(CASE WHEN KIOSKID IS NULL THEN 1 ELSE 0 END), " &
                "    SUM(CASE WHEN UPDATED_AT IS NULL THEN 1 ELSE 0 END) " &
                "FROM LOTTERY " &
                "WHERE KIOSKID = :KIOSKID",
                LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    If reader.Read() Then

                        missingKioskID =
                            If(reader.IsDBNull(0), 0, Convert.ToInt64(reader.GetValue(0)))

                        missingUpdatedAt =
                            If(reader.IsDBNull(1), 0, Convert.ToInt64(reader.GetValue(1)))

                    End If

                End Using

            End Using

            If missingKioskID > 0 OrElse missingUpdatedAt > 0 Then

                LogProgress("ERROR: Invalid LOTTERY records detected.")
                LogProgress("Missing KIOSKID: " & missingKioskID)
                LogProgress("Missing UPDATED_AT: " & missingUpdatedAt)

                Throw New Exception("Invalid LOTTERY records detected.")

            End If

            LogProgress("Local LOTTERY validation passed.")

            '========================================================
            ' 8. COUNT EXISTING CLOUD RECORDS
            '========================================================

            Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM LOTTERY " &
                "WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                cloudPreviousCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            LogProgress("Existing cloud records: " & cloudPreviousCount)

            '========================================================
            ' 9. DRY RUN
            '========================================================

            If dryRun Then

                LogProgress("DRY RUN: No records were modified.")
                LogProgress("Records that would be uploaded: " & localCount)
                LogProgress("Cloud records that would be replaced: " & cloudPreviousCount)

                success = True
                Return True

            End If

            '========================================================
            ' 10. START CLOUD TRANSACTION
            '========================================================

            transaction = CloudConn.BeginTransaction()

            '========================================================
            ' 11. DELETE SELECTED KIOSK RECORDS FROM CLOUD
            '========================================================

            Using cmd As New OracleCommand(
                "DELETE FROM LOTTERY WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.Transaction = transaction
                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Dim deleted As Integer = cmd.ExecuteNonQuery()

                LogProgress("Cloud records deleted: " & deleted)

            End Using

            '========================================================
            ' 12. READ LOCAL AND UPLOAD IN BATCHES
            '========================================================

            Dim barcodeValues As New List(Of String)(BATCH_SIZE)
            Dim kioskValues As New List(Of String)(BATCH_SIZE)
            Dim updatedValues As New List(Of DateTime)(BATCH_SIZE)

            uploadTimer.Start()

            Using cmd As New OracleCommand(
                "SELECT BARCODE, KIOSKID, UPDATED_AT " &
                "FROM LOTTERY " &
                "WHERE KIOSKID = :KIOSKID " &
                "ORDER BY BARCODE",
                LocalConn)

                cmd.BindByName = True
                cmd.FetchSize = 1024 * 1024

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        barcodeValues.Add(
                            If(reader.IsDBNull(0), Nothing, reader.GetString(0)))

                        kioskValues.Add(reader.GetString(1))
                        updatedValues.Add(reader.GetDateTime(2))

                        If barcodeValues.Count >= BATCH_SIZE Then

                            InsertLotteryBatch(
                                CloudConn,
                                transaction,
                                barcodeValues.ToArray(),
                                kioskValues.ToArray(),
                                updatedValues.ToArray())

                            insertedCount += barcodeValues.Count
                            batchCount += 1

                            LogProgress(
                                "Uploaded batch " & batchCount &
                                ". Records: " & insertedCount & "/" & localCount)

                            barcodeValues.Clear()
                            kioskValues.Clear()
                            updatedValues.Clear()

                        End If

                    End While

                End Using

            End Using

            '========================================================
            ' 13. INSERT REMAINING RECORDS
            '========================================================

            If barcodeValues.Count > 0 Then

                InsertLotteryBatch(
                    CloudConn,
                    transaction,
                    barcodeValues.ToArray(),
                    kioskValues.ToArray(),
                    updatedValues.ToArray())

                insertedCount += barcodeValues.Count
                batchCount += 1

                LogProgress(
                    "Uploaded final batch. Records: " & insertedCount & "/" & localCount)

            End If

            uploadTimer.Stop()

            '========================================================
            ' 14. VERIFY CLOUD COUNT
            '========================================================

            Dim cloudFinalCount As Long

            Using cmd As New OracleCommand(
                "SELECT COUNT(*) " &
                "FROM LOTTERY " &
                "WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.Transaction = transaction
                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                cloudFinalCount = Convert.ToInt64(cmd.ExecuteScalar())

            End Using

            LogProgress("Local records: " & localCount)
            LogProgress("Uploaded records: " & insertedCount)
            LogProgress("Cloud records after upload: " & cloudFinalCount)

            If cloudFinalCount <> localCount Then

                Throw New Exception(
                    "LOTTERY verification failed. Local: " &
                    localCount & ", Cloud: " & cloudFinalCount)

            End If

            '========================================================
            ' 15. COMMIT
            '========================================================

            transaction.Commit()
            transaction.Dispose()
            transaction = Nothing

            success = True

            LogProgress("LOTTERY sync completed successfully.")

            Return True

        Catch ex As Exception

            If transaction IsNot Nothing Then

                Try
                    transaction.Rollback()
                    LogProgress("Cloud transaction rolled back.")
                Catch rollbackEx As Exception
                    LogProgress("Rollback error: " & rollbackEx.Message)
                End Try

            End If

            LogProgress("LOTTERY SYNC ERROR: " & ex.Message)

            Return False

        Finally

            If transaction IsNot Nothing Then

                Try
                    transaction.Dispose()
                Catch
                End Try

            End If

            totalTimer.Stop()

            LogProgress("========== LOTTERY SYNC SUMMARY ==========")
            LogProgress("Local records: " & localCount)
            LogProgress("Previously in cloud: " & cloudPreviousCount)
            LogProgress("Uploaded records: " & insertedCount)
            LogProgress("Batches: " & batchCount)
            LogProgress("Cloud upload seconds: " &
                        uploadTimer.Elapsed.TotalSeconds.ToString("F2"))
            LogProgress("Total elapsed seconds: " &
                        totalTimer.Elapsed.TotalSeconds.ToString("F2"))
            LogProgress("Result: " & If(success, "SUCCESS", "FAILED"))
            LogProgress("==========================================")

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Function

    Private Function LotteryColumnExists(
    connection As OracleConnection,
    columnName As String) As Boolean

        Using cmd As New OracleCommand(
            "SELECT COUNT(*) " &
            "FROM USER_TAB_COLUMNS " &
            "WHERE TABLE_NAME = 'LOTTERY' " &
            "AND COLUMN_NAME = :COLUMN_NAME",
            connection)

            cmd.BindByName = True

            cmd.Parameters.Add(
                "COLUMN_NAME",
                OracleDbType.Varchar2).Value = columnName.ToUpperInvariant()

            Return Convert.ToInt32(cmd.ExecuteScalar()) > 0

        End Using

    End Function

    Private Sub InsertLotteryBatch(
    connection As OracleConnection,
    transaction As OracleTransaction,
    barcodeValues As String(),
    kioskValues As String(),
    updatedValues As DateTime())

        Dim batchCount As Integer = barcodeValues.Length

        If batchCount = 0 Then Return

        Using cmd As New OracleCommand(
            "INSERT INTO LOTTERY " &
            "(BARCODE, KIOSKID, UPDATED_AT) " &
            "VALUES (:BARCODE, :KIOSKID, :UPDATED_AT)",
            connection)

            cmd.Transaction = transaction
            cmd.BindByName = True
            cmd.ArrayBindCount = batchCount

            cmd.Parameters.Add(
                "BARCODE",
                OracleDbType.Varchar2,
                barcodeValues,
                ParameterDirection.Input)

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2,
                kioskValues,
                ParameterDirection.Input)

            cmd.Parameters.Add(
                "UPDATED_AT",
                OracleDbType.TimeStamp,
                updatedValues,
                ParameterDirection.Input)

            cmd.ExecuteNonQuery()

        End Using

    End Sub

    Private Sub btnSyncLottery_Click(
    sender As Object,
    e As EventArgs) Handles btnSyncLottery.Click

        Dim result As DialogResult = MessageBox.Show(
        "Choose the LOTTERY sync mode:" & vbCrLf & vbCrLf &
        "YES = Dry Run (no changes)" & vbCrLf &
        "NO = Actual Sync" & vbCrLf &
        "CANCEL = Abort",
        "LOTTERY Sync",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then Return

        Dim dryRun As Boolean = (result = DialogResult.Yes)
        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "Users Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        If Not SyncLottery(kioskID, dryRun) Then

            MessageBox.Show(
            "LOTTERY sync failed. Check the progress log.",
            "LOTTERY Sync",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Else

            MessageBox.Show(
            If(dryRun,
               "LOTTERY dry run completed.",
               "LOTTERY sync completed successfully."),
            "LOTTERY Sync",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        End If

    End Sub

    Private Function GetCloudColumnName(
    tableName As String,
    localColumnName As String) As String

        tableName = tableName.ToUpperInvariant()
        localColumnName = localColumnName.ToUpperInvariant()

        Select Case tableName
            Case "PRODUCTS"
                Select Case localColumnName
                    Case "OFFERDATEFROM"
                        Return "OFFERFROMDATE"

                    Case "OFFERDATETO"
                        Return "OFFERTODATE"
                End Select
        End Select

        Return localColumnName
    End Function


    Private Function SyncXReport(
    kioskID As String,
    dryRun As Boolean
) As Boolean

        Const BATCH_SIZE As Integer = 1000

        Dim transaction As OracleTransaction = Nothing

        Dim localRecords As Integer = 0
        Dim cloudRecords As Integer = 0
        Dim recordsToInsert As Integer = 0
        Dim recordsInserted As Integer = 0
        Dim recordsSkipped As Integer = 0
        Dim rowErrors As Integer = 0

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim insertCommand As OracleCommand = Nothing

        Try

            '==================================================
            ' 1. VALIDATE
            '==================================================

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("Invalid KIOSKID.")
            End If

            kioskID = kioskID.Trim().ToUpperInvariant()

            LogProgress("")
            LogProgress("========================================")
            LogProgress("X_REPORT SYNCHRONIZATION")
            LogProgress("========================================")

            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL SYNC"))
            LogProgress("Batch size: " & BATCH_SIZE.ToString())

            EnsureXReportLocalSchema(kioskID)

            '==================================================
            ' 2. READ LOCAL METADATA
            '==================================================

            LogProgress("SYNC: Loading local metadata...")

            Dim localColumns As List(Of DbColumnMetadata) =
                GetTableMetadata(LocalConn, "X_REPORT")

            If localColumns Is Nothing OrElse localColumns.Count = 0 Then
                Throw New Exception("Local X_REPORT table not found.")
            End If

            Dim localColumnDictionary As New Dictionary(
                Of String, DbColumnMetadata)(
                StringComparer.OrdinalIgnoreCase)

            For Each column As DbColumnMetadata In localColumns
                localColumnDictionary(column.Name) = column
            Next

            If Not localColumnDictionary.ContainsKey("UUID") Then
                Throw New Exception("Local X_REPORT is missing UUID.")
            End If

            If Not localColumnDictionary.ContainsKey("KIOSKID") Then
                Throw New Exception("Local X_REPORT is missing KIOSKID.")
            End If

            '==================================================
            ' 3. READ CLOUD METADATA
            '==================================================

            LogProgress("SYNC: Loading cloud metadata...")

            Dim cloudColumns As List(Of DbColumnMetadata) =
                GetTableMetadata(CloudConn, "X_REPORT")

            If cloudColumns Is Nothing OrElse cloudColumns.Count = 0 Then
                Throw New Exception("Cloud X_REPORT table not found.")
            End If

            Dim cloudColumnDictionary As New Dictionary(
                Of String, DbColumnMetadata)(
                StringComparer.OrdinalIgnoreCase)

            For Each column As DbColumnMetadata In cloudColumns
                cloudColumnDictionary(column.Name) = column
            Next

            If Not cloudColumnDictionary.ContainsKey("UUID") Then
                Throw New Exception("Cloud X_REPORT is missing UUID.")
            End If

            If Not cloudColumnDictionary.ContainsKey("KIOSKID") Then
                Throw New Exception("Cloud X_REPORT is missing KIOSKID.")
            End If

            '==================================================
            ' 4. IDENTIFY COMPATIBLE COLUMNS
            '==================================================

            LogProgress("SYNC: Validating columns...")

            Dim syncColumns As New List(Of DbColumnMetadata)

            For Each column As DbColumnMetadata In localColumns

                If cloudColumnDictionary.ContainsKey(column.Name) Then

                    syncColumns.Add(column)

                Else

                    LogProgress(
                        "SKIPPING LOCAL COLUMN (NOT IN CLOUD): " &
                        column.Name)

                End If

            Next

            If Not syncColumns.Any(
                Function(c) c.Name.Equals(
                    "UUID",
                    StringComparison.OrdinalIgnoreCase)) Then

                Throw New Exception("UUID is not available for synchronization.")

            End If

            If Not syncColumns.Any(
                Function(c) c.Name.Equals(
                    "KIOSKID",
                    StringComparison.OrdinalIgnoreCase)) Then

                Throw New Exception("KIOSKID is not available for synchronization.")

            End If

            LogProgress(
                "Compatible columns: " &
                syncColumns.Count.ToString())

            '==================================================
            ' 5. READ LOCAL RECORDS
            '==================================================

            LogProgress("SYNC: Reading local X_REPORT records...")

            Dim columnNames As String =
                String.Join(
                    ", ",
                    localColumns.Select(Function(c) c.Name)
                )

            Dim selectSql As String =
                "SELECT " & columnNames &
                " FROM X_REPORT" &
                " WHERE KIOSKID = :P_KIOSKID"

            Dim localData As New DataTable

            Using cmd As New OracleCommand(selectSql, LocalConn)

                cmd.BindByName = True

                Dim kioskParameter As OracleParameter =
                    CreateOracleParameter(
                        localColumnDictionary("KIOSKID"),
                        kioskID)

                kioskParameter.ParameterName = "P_KIOSKID"

                cmd.Parameters.Add(kioskParameter)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    localData.Load(reader)

                End Using

            End Using

            localRecords = localData.Rows.Count

            LogProgress(
                "Local X_REPORT records: " &
                localRecords.ToString("N0"))

            If localRecords = 0 Then

                LogProgress("No local X_REPORT records to synchronize.")

                Return True

            End If

            '==================================================
            ' 6. VALIDATE LOCAL UUID VALUES
            '==================================================

            LogProgress("SYNC: Validating local UUID values...")

            For Each row As DataRow In localData.Rows

                If row.IsNull("UUID") OrElse
                   String.IsNullOrWhiteSpace(Convert.ToString(row("UUID"))) Then

                    Throw New Exception(
                        "Local X_REPORT contains records with missing UUID. " &
                        "Synchronization aborted.")

                End If

            Next

            '==================================================
            ' 7. LOAD EXISTING CLOUD UUIDS
            '==================================================

            LogProgress("SYNC: Loading existing cloud UUIDs...")

            Dim cloudUUIDs As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

            Dim cloudUuidSql As String =
                "SELECT UUID FROM X_REPORT " &
                "WHERE KIOSKID = :P_KIOSKID " &
                "AND UUID IS NOT NULL"

            Using cmd As New OracleCommand(cloudUuidSql, CloudConn)

                cmd.BindByName = True

                Dim kioskParameter As OracleParameter =
                    CreateOracleParameter(
                        cloudColumnDictionary("KIOSKID"),
                        kioskID)

                kioskParameter.ParameterName = "P_KIOSKID"

                cmd.Parameters.Add(kioskParameter)

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then

                            cloudUUIDs.Add(
                                Convert.ToString(reader.GetValue(0)).Trim())

                        End If

                    End While

                End Using

            End Using

            cloudRecords = cloudUUIDs.Count

            LogProgress(
                "Existing cloud X_REPORT records: " &
                cloudRecords.ToString("N0"))

            '==================================================
            ' 8. IDENTIFY MISSING RECORDS
            '==================================================

            LogProgress("SYNC: Comparing UUIDs...")

            Dim rowsToInsert As New List(Of DataRow)

            For Each row As DataRow In localData.Rows

                Dim uuid As String =
                    Convert.ToString(row("UUID")).Trim()

                If cloudUUIDs.Contains(uuid) Then

                    recordsSkipped += 1

                Else

                    rowsToInsert.Add(row)

                End If

            Next

            recordsToInsert = rowsToInsert.Count

            LogProgress("----------------------------------------")
            LogProgress("X_REPORT COMPARISON")
            LogProgress("----------------------------------------")

            LogProgress(
                "Local records: " &
                localRecords.ToString("N0"))

            LogProgress(
                "Existing cloud records: " &
                cloudRecords.ToString("N0"))

            LogProgress(
                "Already synchronized: " &
                recordsSkipped.ToString("N0"))

            LogProgress(
                "Missing cloud records: " &
                recordsToInsert.ToString("N0"))

            '==================================================
            ' 9. DRY RUN
            '==================================================

            If dryRun Then

                totalTimer.Stop()

                LogProgress("")
                LogProgress("========================================")
                LogProgress("X_REPORT DRY RUN COMPLETED")
                LogProgress("========================================")

                LogProgress(
                    "Records that would be inserted: " &
                    recordsToInsert.ToString("N0"))

                LogProgress(
                    "Records that would be skipped: " &
                    recordsSkipped.ToString("N0"))

                LogProgress(
                    "Elapsed seconds: " &
                    totalTimer.Elapsed.TotalSeconds.ToString("N2"))

                LogProgress("NO CLOUD DATA WAS MODIFIED.")
                LogProgress("========================================")

                Return True

            End If

            '==================================================
            ' 10. NOTHING TO INSERT
            '==================================================

            If recordsToInsert = 0 Then

                LogProgress("All X_REPORT records already exist in cloud.")

                Return True

            End If

            '==================================================
            ' 11. PREPARE INSERT COMMAND
            '==================================================

            LogProgress("SYNC: Preparing INSERT command...")

            Dim insertColumnNames As String =
                String.Join(
                    ", ",
                    syncColumns.Select(Function(c) c.Name)
                )

            Dim insertParameters As String =
                String.Join(
                    ", ",
                    syncColumns.Select(Function(c) ":P_" & c.Name)
                )

            Dim insertSql As String =
                "INSERT INTO X_REPORT (" &
                insertColumnNames &
                ") VALUES (" &
                insertParameters &
                ")"

            insertCommand = New OracleCommand(insertSql, CloudConn)

            insertCommand.BindByName = True

            For Each column As DbColumnMetadata In syncColumns

                Dim parameter As OracleParameter =
                    CreateOracleParameter(column, DBNull.Value)

                parameter.ParameterName = "P_" & column.Name

                insertCommand.Parameters.Add(parameter)

            Next

            '==================================================
            ' 12. START CLOUD TRANSACTION
            '==================================================

            LogProgress("SYNC: Starting cloud transaction...")

            transaction = CloudConn.BeginTransaction()

            insertCommand.Transaction = transaction

            '==================================================
            ' 13. BATCH INSERT
            '==================================================

            LogProgress("SYNC: Starting batch INSERT...")

            Dim processed As Integer = 0

            For startIndex As Integer = 0 To rowsToInsert.Count - 1 Step BATCH_SIZE

                Dim batch As List(Of DataRow) =
                    rowsToInsert.Skip(startIndex).
                    Take(BATCH_SIZE).
                    ToList()

                Dim batchCount As Integer = batch.Count

                insertCommand.ArrayBindCount = batchCount

                For Each column As DbColumnMetadata In syncColumns

                    Dim values(batchCount - 1) As Object

                    For i As Integer = 0 To batchCount - 1

                        values(i) =
                            If(batch(i).IsNull(column.Name),
                               DBNull.Value,
                               batch(i)(column.Name))

                    Next

                    insertCommand.Parameters(
                        "P_" & column.Name).Value = values

                Next

                insertCommand.ExecuteNonQuery()

                processed += batchCount
                recordsInserted += batchCount

                LogProgress(
                    "INSERT progress: " &
                    processed.ToString("N0") &
                    "/" &
                    recordsToInsert.ToString("N0"))

            Next

            '==================================================
            ' 14. COMMIT
            '==================================================

            LogProgress("SYNC: Committing cloud transaction...")

            transaction.Commit()

            LogProgress("Cloud transaction committed successfully.")

            '==================================================
            ' 15. FINAL RESULTS
            '==================================================

            totalTimer.Stop()

            LogProgress("")
            LogProgress("========================================")
            LogProgress("X_REPORT SYNCHRONIZATION COMPLETED")
            LogProgress("========================================")

            LogProgress(
                "Local records: " &
                localRecords.ToString("N0"))

            LogProgress(
                "Existing cloud records: " &
                cloudRecords.ToString("N0"))

            LogProgress(
                "Skipped existing records: " &
                recordsSkipped.ToString("N0"))

            LogProgress(
                "Inserted records: " &
                recordsInserted.ToString("N0"))

            LogProgress(
                "Row errors: " &
                rowErrors.ToString("N0"))

            LogProgress(
                "Elapsed seconds: " &
                totalTimer.Elapsed.TotalSeconds.ToString("N2"))

            LogProgress("========================================")

            Return True

        Catch ex As Exception

            totalTimer.Stop()

            LogProgress("")
            LogProgress("SYNC ERROR (X_REPORT)")
            LogProgress(ex.Message)
            LogProgress("ERROR TYPE: " & ex.GetType().FullName)
            LogProgress("STACK TRACE: " & ex.StackTrace)

            If TypeOf ex Is OracleException Then

                Dim oracleEx As OracleException =
                    DirectCast(ex, OracleException)

                LogProgress(
                    "ORACLE ERROR CODE: " &
                    oracleEx.Number.ToString())

            End If

            If transaction IsNot Nothing Then

                Try

                    transaction.Rollback()

                    LogProgress("Cloud transaction rolled back.")

                Catch rollbackEx As Exception

                    LogProgress(
                        "ROLLBACK ERROR: " & rollbackEx.Message)

                End Try

            End If

            Return False

        Finally

            If insertCommand IsNot Nothing Then
                insertCommand.Dispose()
            End If

            If transaction IsNot Nothing Then
                transaction.Dispose()
            End If

        End Try

    End Function

    Private Sub btnSyncXReport_Click(sender As Object, e As EventArgs) Handles btnSyncXReport.Click

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "Users Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim result As DialogResult =
        MessageBox.Show(
            "YES = Dry Run (no changes will be made)." & Environment.NewLine &
            "NO = Perform actual synchronization." & Environment.NewLine &
            "CANCEL = Abort.",
            "Synchronize X_REPORT",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then Return

        Dim dryRun As Boolean = (result = DialogResult.Yes)

        Try
            If Not OpenLocalConn() Then Return
            If Not OpenCloudConn() Then Return

            SyncXReport(kioskId, dryRun)

        Catch ex As Exception
            LogProgress("X_REPORT BUTTON ERROR: " & ex.Message)

            MessageBox.Show(
            ex.Message,
            "X_REPORT Synchronization Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally
            CloseLocalConn()
            CloseCloudConn()
        End Try

    End Sub

    Public Sub SyncZReport(kioskID As String, dryRun As Boolean)

        Const TABLE_NAME As String = "Z_REPORT"
        Const BATCH_SIZE As Integer = 1000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim localRows As New DataTable

        Dim cloudUUIDs As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

        Dim localUUIDs As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

        Dim recordsRead As Integer = 0
        Dim recordsAlreadyExist As Integer = 0
        Dim recordsToInsert As Integer = 0
        Dim recordsInserted As Integer = 0

        Try

            '==================================================
            ' VALIDATE KIOSKID
            '==================================================

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID is required.")
            End If

            kioskID = kioskID.Trim()

            LogProgress("")
            LogProgress("========================================")
            LogProgress("Z_REPORT SYNCHRONIZATION")
            LogProgress("========================================")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL SYNC"))
            LogProgress("Batch size: " & BATCH_SIZE)

            '==================================================
            ' OPEN LOCAL CONNECTION
            '==================================================

            LogProgress("SYNC: Checking local connection...")

            If LocalConn Is Nothing OrElse
           LocalConn.State <> ConnectionState.Open Then

                If Not OpenLocalConn() Then
                    Throw New Exception(
                    "Unable to open local database connection.")
                End If

            End If

            If LocalConn Is Nothing OrElse
           LocalConn.State <> ConnectionState.Open Then

                Throw New Exception(
                "Local database connection is not open.")

            End If

            LogProgress("SYNC: Local connection OPEN.")

            '==================================================
            ' OPEN CLOUD CONNECTION
            '==================================================

            LogProgress("SYNC: Checking cloud connection...")

            If CloudConn Is Nothing OrElse
           CloudConn.State <> ConnectionState.Open Then

                If Not OpenCloudConn() Then
                    Throw New Exception(
                    "Unable to open cloud database connection.")
                End If

            End If

            If CloudConn Is Nothing OrElse
           CloudConn.State <> ConnectionState.Open Then

                Throw New Exception(
                "Cloud database connection is not open.")

            End If

            LogProgress("SYNC: Cloud connection OPEN.")

            '==================================================
            ' ENSURE LOCAL SCHEMA
            '==================================================

            LogProgress("SYNC: Checking local Z_REPORT schema...")

            EnsureZReportLocalSchema(kioskID)

            LogProgress("SYNC: Local Z_REPORT schema ready.")

            '==================================================
            ' LOAD LOCAL METADATA
            '==================================================

            LogProgress("SYNC: Loading local metadata...")

            Dim localMetadata = GetTableMetadata(
            LocalConn,
            TABLE_NAME)

            LogProgress("SYNC: Loading cloud metadata...")

            Dim cloudMetadata = GetTableMetadata(
            CloudConn,
            TABLE_NAME)

            Dim localColumns As New HashSet(Of String)(
            localMetadata.Select(
                Function(c) c.Name.ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase)

            Dim cloudColumns As New HashSet(Of String)(
            cloudMetadata.Select(
                Function(c) c.Name.ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase)

            '==================================================
            ' VALIDATE REQUIRED COLUMNS
            '==================================================

            Dim requiredColumns As String() = {
            "KIOSKID",
            "UPDATED_AT",
            "Z_UUID"
        }

            For Each columnName As String In requiredColumns

                If Not localColumns.Contains(columnName) Then

                    Throw New Exception(
                    "Local Z_REPORT is missing column: " &
                    columnName)

                End If

                If Not cloudColumns.Contains(columnName) Then

                    Throw New Exception(
                    "Cloud Z_REPORT is missing column: " &
                    columnName)

                End If

            Next

            '==================================================
            ' BUILD COMMON COLUMN LIST
            '==================================================

            Dim syncColumns = localMetadata.
            Where(Function(c) cloudColumns.Contains(c.Name)).
            ToList()

            For Each column In localMetadata

                If Not cloudColumns.Contains(column.Name) Then

                    LogProgress(
                    "SKIPPED LOCAL-ONLY COLUMN: " &
                    column.Name)

                End If

            Next

            '==================================================
            ' VERIFY REQUIRED COLUMNS ARE INCLUDED
            '==================================================

            For Each requiredColumn As String In requiredColumns

                If Not syncColumns.Any(
                Function(c) c.Name.Equals(
                    requiredColumn,
                    StringComparison.OrdinalIgnoreCase)) Then

                    Throw New Exception(
                    "Required column is not available for synchronization: " &
                    requiredColumn)

                End If

            Next

            '==================================================
            ' BUILD SELECT SQL
            '==================================================

            Dim selectColumns As String =
            String.Join(
                ", ",
                syncColumns.Select(Function(c) c.Name))

            '==================================================
            ' READ LOCAL RECORDS FOR SELECTED KIOSK
            '==================================================

            LogProgress("SYNC: Reading local Z_REPORT records...")

            Dim localSQL As String =
            "SELECT " & selectColumns &
            " FROM Z_REPORT " &
            " WHERE KIOSKID = :P_KIOSKID"

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "P_KIOSKID",
                OracleDbType.Varchar2).Value = kioskID

                Using adapter As New OracleDataAdapter(cmd)

                    adapter.Fill(localRows)

                End Using

            End Using

            recordsRead = localRows.Rows.Count

            LogProgress(
            "Local records found: " &
            recordsRead)

            '==================================================
            ' VALIDATE LOCAL RECORDS
            '==================================================

            LogProgress("SYNC: Validating local records...")

            For Each row As DataRow In localRows.Rows

                '----------------------------------------------
                ' KIOSKID VALIDATION
                '----------------------------------------------

                If row.IsNull("KIOSKID") OrElse
               Not String.Equals(
                   Convert.ToString(row("KIOSKID")).Trim(),
                   kioskID,
                   StringComparison.OrdinalIgnoreCase) Then

                    Throw New Exception(
                    "A local Z_REPORT record has an invalid KIOSKID.")

                End If

                '----------------------------------------------
                ' Z_UUID VALIDATION
                '----------------------------------------------

                If row.IsNull("Z_UUID") OrElse
               String.IsNullOrWhiteSpace(
                   Convert.ToString(row("Z_UUID"))) Then

                    Throw New Exception(
                    "A local Z_REPORT record has a missing Z_UUID.")

                End If

                Dim zUUID As String =
                Convert.ToString(row("Z_UUID")).Trim()

                '----------------------------------------------
                ' DUPLICATE UUID VALIDATION
                '----------------------------------------------

                If Not localUUIDs.Add(zUUID) Then

                    Throw New Exception(
                    "Duplicate Z_UUID found in local Z_REPORT: " &
                    zUUID)

                End If

            Next

            LogProgress("Local record validation completed.")

            '==================================================
            ' LOAD EXISTING CLOUD UUIDs FOR SELECTED KIOSK
            '==================================================

            LogProgress("SYNC: Loading existing cloud UUIDs...")

            Dim cloudSQL As String =
            "SELECT Z_UUID " &
            "FROM Z_REPORT " &
            "WHERE KIOSKID = :P_KIOSKID " &
            "AND Z_UUID IS NOT NULL"

            Using cmd As New OracleCommand(cloudSQL, CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                "P_KIOSKID",
                OracleDbType.Varchar2).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then

                            Dim zUUID As String =
                            reader.GetString(0).Trim()

                            cloudUUIDs.Add(zUUID)

                        End If

                    End While

                End Using

            End Using

            LogProgress(
            "Existing cloud records for kiosk: " &
            cloudUUIDs.Count)

            '==================================================
            ' IDENTIFY RECORDS TO INSERT
            '==================================================

            LogProgress("SYNC: Checking for missing records...")

            Dim rowsToInsert As New List(Of DataRow)

            For Each row As DataRow In localRows.Rows

                Dim zUUID As String =
                Convert.ToString(row("Z_UUID")).Trim()

                If cloudUUIDs.Contains(zUUID) Then

                    recordsAlreadyExist += 1

                Else

                    rowsToInsert.Add(row)

                End If

            Next

            recordsToInsert = rowsToInsert.Count

            LogProgress(
            "Records already existing: " &
            recordsAlreadyExist)

            LogProgress(
            "Records to insert: " &
            recordsToInsert)

            '==================================================
            ' DRY RUN
            '==================================================

            If dryRun Then

                totalTimer.Stop()

                LogProgress("")
                LogProgress("========== DRY RUN SUMMARY ==========")
                LogProgress("KIOSKID: " & kioskID)
                LogProgress("Local records: " & recordsRead)
                LogProgress("Already existing: " & recordsAlreadyExist)
                LogProgress("Would insert: " & recordsToInsert)
                LogProgress("Records inserted: 0")

                LogProgress(
                "Total elapsed seconds: " &
                totalTimer.Elapsed.TotalSeconds.ToString("N2"))

                LogProgress(
                "DRY RUN COMPLETED - NO CLOUD CHANGES MADE.")

                LogProgress("========================================")

                Return

            End If

            '==================================================
            ' NOTHING TO INSERT
            '==================================================

            If recordsToInsert = 0 Then

                totalTimer.Stop()

                LogProgress("No new Z_REPORT records to upload.")

                LogProgress(
                "Total elapsed seconds: " &
                totalTimer.Elapsed.TotalSeconds.ToString("N2"))

                LogProgress("========================================")

                Return

            End If

            '==================================================
            ' BUILD INSERT SQL
            '==================================================

            LogProgress("SYNC: Preparing cloud INSERT...")

            Dim insertColumnNames As String =
            String.Join(
                ", ",
                syncColumns.Select(Function(c) c.Name))

            Dim insertParameters As String =
            String.Join(
                ", ",
                syncColumns.Select(Function(c) ":P_" & c.Name))

            Dim insertSQL As String =
            "INSERT INTO Z_REPORT (" &
            insertColumnNames &
            ") VALUES (" &
            insertParameters &
            ")"

            '==================================================
            ' INSERT IN BATCHES
            '==================================================

            LogProgress("SYNC: Starting cloud transaction...")

            Using transaction As OracleTransaction =
            CloudConn.BeginTransaction()

                Try

                    For batchStart As Integer = 0 To rowsToInsert.Count - 1 Step BATCH_SIZE

                        Dim batchCount As Integer =
                        Math.Min(
                            BATCH_SIZE,
                            rowsToInsert.Count - batchStart)

                        Using insertCommand As New OracleCommand(
                        insertSQL,
                        CloudConn)

                            insertCommand.Transaction = transaction
                            insertCommand.BindByName = True
                            insertCommand.ArrayBindCount = batchCount

                            '----------------------------------
                            ' CREATE PARAMETERS
                            '----------------------------------

                            For Each column In syncColumns

                                Dim parameter As OracleParameter =
                                CreateOracleParameter(
                                    column,
                                    DBNull.Value)

                                parameter.ParameterName =
                                "P_" & column.Name

                                insertCommand.Parameters.Add(parameter)

                            Next

                            '----------------------------------
                            ' POPULATE ARRAY PARAMETERS
                            '----------------------------------

                            For Each column In syncColumns

                                Dim values(batchCount - 1) As Object

                                For i As Integer = 0 To batchCount - 1

                                    Dim row As DataRow =
                                    rowsToInsert(batchStart + i)

                                    If column.Name.Equals(
                                    "KIOSKID",
                                    StringComparison.OrdinalIgnoreCase) Then

                                        ' Always use selected KIOSKID
                                        values(i) = kioskID

                                    Else

                                        values(i) =
                                        If(
                                            row.IsNull(column.Name),
                                            DBNull.Value,
                                            row(column.Name))

                                    End If

                                Next

                                insertCommand.Parameters(
                                "P_" & column.Name).Value = values

                            Next

                            '----------------------------------
                            ' EXECUTE BATCH
                            '----------------------------------

                            insertCommand.ExecuteNonQuery()

                        End Using

                        recordsInserted += batchCount

                        LogProgress(
                        "Inserted batch: " &
                        recordsInserted & " / " &
                        recordsToInsert)

                    Next

                    '------------------------------------------
                    ' COMMIT TRANSACTION
                    '------------------------------------------

                    transaction.Commit()

                    LogProgress("Cloud transaction committed.")

                Catch

                    Try

                        transaction.Rollback()

                        LogProgress("Cloud transaction rolled back.")

                    Catch rollbackEx As Exception

                        LogProgress(
                        "Rollback error: " &
                        rollbackEx.Message)

                    End Try

                    Throw

                End Try

            End Using

            '==================================================
            ' FINAL SUMMARY
            '==================================================

            totalTimer.Stop()

            LogProgress("")
            LogProgress("========== Z_REPORT SYNC SUMMARY ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Local records: " & recordsRead)
            LogProgress("Already existing: " & recordsAlreadyExist)
            LogProgress("Records to insert: " & recordsToInsert)
            LogProgress("Records inserted: " & recordsInserted)

            LogProgress(
            "Total elapsed seconds: " &
            totalTimer.Elapsed.TotalSeconds.ToString("N2"))

            LogProgress("Z_REPORT SYNCHRONIZATION COMPLETED")
            LogProgress("========================================")

        Catch ex As Exception

            totalTimer.Stop()

            LogProgress("")
            LogProgress("SYNC ERROR (Z_REPORT)")
            LogProgress(ex.Message)
            LogProgress("ERROR TYPE: " & ex.GetType().FullName)
            LogProgress("STACK TRACE: " & ex.StackTrace)

            Throw

        End Try

    End Sub

    Private Sub btnSyncZReport_Click(sender As Object, e As EventArgs) Handles btnSyncZReport.Click

        Dim kioskID As String =
            Microsoft.VisualBasic.Interaction.InputBox(
                "Enter KIOSKID:",
                "Z_REPORT Synchronization",
                "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        '--------------------------------------------------
        ' ENSURE LOCAL TABLE STRUCTURE
        '--------------------------------------------------
        EnsureZReportLocalSchema(kioskID)

        Dim result As DialogResult =
            MessageBox.Show(
                "YES = Dry Run (no changes)." & Environment.NewLine &
                "NO = Actual Synchronization." & Environment.NewLine &
                "CANCEL = Abort.",
                "Z_REPORT Synchronization",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim dryRun As Boolean = (result = DialogResult.Yes)

        Try

            If Not OpenLocalConn() Then Return
            If Not OpenCloudConn() Then Return

            SyncZReport(kioskID, dryRun)

            MessageBox.Show(
                "Z_REPORT synchronization completed.",
                "Synchronization",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
                ex.Message,
                "Z_REPORT Synchronization Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Sub EnsureZReportLocalSchema(kioskID As String)

        Const TABLE_NAME As String = "Z_REPORT"

        If String.IsNullOrWhiteSpace(kioskID) Then
            Throw New Exception("KIOSKID is required.")
        End If

        kioskID = kioskID.Trim()

        Dim existingColumns As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

        '--------------------------------------------------
        ' LOAD EXISTING LOCAL COLUMNS
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "SELECT COLUMN_NAME " &
        "FROM USER_TAB_COLUMNS " &
        "WHERE TABLE_NAME = :TABLE_NAME",
        LocalConn)

            cmd.BindByName = True
            cmd.Parameters.Add(
            "TABLE_NAME",
            OracleDbType.Varchar2).Value = TABLE_NAME

            Using reader = cmd.ExecuteReader()

                While reader.Read()
                    existingColumns.Add(reader.GetString(0))
                End While

            End Using

        End Using

        '--------------------------------------------------
        ' ADD KIOSKID
        '--------------------------------------------------

        If Not existingColumns.Contains("KIOSKID") Then

            Using cmd As New OracleCommand(
            "ALTER TABLE Z_REPORT ADD (KIOSKID VARCHAR2(32 BYTE))",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("Z_REPORT: Added local column KIOSKID.")

        End If

        '--------------------------------------------------
        ' ADD UPDATED_AT
        '--------------------------------------------------

        If Not existingColumns.Contains("UPDATED_AT") Then

            Using cmd As New OracleCommand(
            "ALTER TABLE Z_REPORT ADD (" &
            "UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("Z_REPORT: Added local column UPDATED_AT.")

        End If

        '--------------------------------------------------
        ' ADD Z_UUID
        '--------------------------------------------------

        If Not existingColumns.Contains("Z_UUID") Then

            Using cmd As New OracleCommand(
            "ALTER TABLE Z_REPORT ADD (" &
            "Z_UUID VARCHAR2(32 BYTE) DEFAULT SYS_GUID())",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("Z_REPORT: Added local column Z_UUID.")

        End If

        '--------------------------------------------------
        ' POPULATE MISSING KIOSKID
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "UPDATE Z_REPORT " &
        "SET KIOSKID = :KIOSKID " &
        "WHERE KIOSKID IS NULL",
        LocalConn)

            cmd.BindByName = True

            cmd.Parameters.Add(
            "KIOSKID",
            OracleDbType.Varchar2).Value = kioskID

            Dim affected As Integer = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress(
                "Z_REPORT: KIOSKID populated for " &
                affected & " records.")
            End If

        End Using

        '--------------------------------------------------
        ' POPULATE MISSING UPDATED_AT
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "UPDATE Z_REPORT " &
        "SET UPDATED_AT = CURRENT_TIMESTAMP " &
        "WHERE UPDATED_AT IS NULL",
        LocalConn)

            Dim affected As Integer = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress(
                "Z_REPORT: UPDATED_AT populated for " &
                affected & " records.")
            End If

        End Using

        '--------------------------------------------------
        ' POPULATE MISSING Z_UUID
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "UPDATE Z_REPORT " &
        "SET Z_UUID = RAWTOHEX(SYS_GUID()) " &
        "WHERE Z_UUID IS NULL",
        LocalConn)

            Dim affected As Integer = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress(
                "Z_REPORT: Z_UUID generated for " &
                affected & " records.")
            End If

        End Using

        '--------------------------------------------------
        ' VERIFY REQUIRED VALUES
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "SELECT COUNT(*) " &
        "FROM Z_REPORT " &
        "WHERE KIOSKID IS NULL " &
        "OR UPDATED_AT IS NULL " &
        "OR Z_UUID IS NULL",
        LocalConn)

            Dim missingCount As Integer =
            Convert.ToInt32(cmd.ExecuteScalar())

            If missingCount > 0 Then

                Throw New Exception(
                "Z_REPORT still contains " & missingCount &
                " records with missing KIOSKID, UPDATED_AT or Z_UUID.")

            End If

        End Using

        '--------------------------------------------------
        ' CHECK WHETHER Z_UUID IS ALREADY NOT NULL
        '--------------------------------------------------

        Dim zUuidNullable As Boolean = True

        Using cmd As New OracleCommand(
        "SELECT NULLABLE " &
        "FROM USER_TAB_COLUMNS " &
        "WHERE TABLE_NAME = 'Z_REPORT' " &
        "AND COLUMN_NAME = 'Z_UUID'",
        LocalConn)

            Dim result As Object = cmd.ExecuteScalar()

            If result Is Nothing OrElse result Is DBNull.Value Then
                Throw New Exception(
                "Unable to verify Z_REPORT.Z_UUID column.")
            End If

            zUuidNullable =
            (Convert.ToString(result) = "Y")

        End Using

        If zUuidNullable Then

            Using cmd As New OracleCommand(
            "ALTER TABLE Z_REPORT MODIFY (Z_UUID NOT NULL)",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("Z_REPORT: Z_UUID changed to NOT NULL.")

        Else

            LogProgress("Z_REPORT: Z_UUID is already NOT NULL.")

        End If

        LogProgress("Z_REPORT: Local schema verification completed.")

    End Sub

    Private Sub EnsureXReportLocalSchema(kioskID As String)

        Const TABLE_NAME As String = "X_REPORT"

        If String.IsNullOrWhiteSpace(kioskID) Then
            Throw New Exception("KIOSKID is required.")
        End If

        kioskID = kioskID.Trim()

        Dim existingColumns As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

        '--------------------------------------------------
        ' LOAD EXISTING LOCAL COLUMNS
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "SELECT COLUMN_NAME " &
        "FROM USER_TAB_COLUMNS " &
        "WHERE TABLE_NAME = :TABLE_NAME",
        LocalConn)

            cmd.BindByName = True
            cmd.Parameters.Add(
            "TABLE_NAME",
            OracleDbType.Varchar2).Value = TABLE_NAME

            Using reader = cmd.ExecuteReader()

                While reader.Read()
                    existingColumns.Add(reader.GetString(0))
                End While

            End Using

        End Using

        '--------------------------------------------------
        ' ADD KIOSKID
        '--------------------------------------------------

        If Not existingColumns.Contains("KIOSKID") Then

            Using cmd As New OracleCommand(
            "ALTER TABLE X_REPORT ADD (KIOSKID VARCHAR2(32 BYTE))",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("X_REPORT: Added local column KIOSKID.")

        End If

        '--------------------------------------------------
        ' ADD UPDATED_AT
        '--------------------------------------------------

        If Not existingColumns.Contains("UPDATED_AT") Then

            Using cmd As New OracleCommand(
            "ALTER TABLE X_REPORT ADD (" &
            "UPDATED_AT TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP)",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("X_REPORT: Added local column UPDATED_AT.")

        End If

        '--------------------------------------------------
        ' ADD UUID
        '--------------------------------------------------

        If Not existingColumns.Contains("UUID") Then

            Using cmd As New OracleCommand(
            "ALTER TABLE X_REPORT ADD (" &
            "UUID VARCHAR2(32 BYTE) DEFAULT SYS_GUID())",
            LocalConn)

                cmd.ExecuteNonQuery()

            End Using

            LogProgress("X_REPORT: Added local column UUID.")

        End If

        '--------------------------------------------------
        ' POPULATE MISSING KIOSKID
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "UPDATE X_REPORT " &
        "SET KIOSKID = :KIOSKID " &
        "WHERE KIOSKID IS NULL",
        LocalConn)

            cmd.BindByName = True
            cmd.Parameters.Add(
            "KIOSKID",
            OracleDbType.Varchar2).Value = kioskID

            Dim affected As Integer = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress(
                "X_REPORT: KIOSKID populated for " &
                affected & " records.")
            End If

        End Using

        '--------------------------------------------------
        ' POPULATE MISSING UPDATED_AT
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "UPDATE X_REPORT " &
        "SET UPDATED_AT = CURRENT_TIMESTAMP " &
        "WHERE UPDATED_AT IS NULL",
        LocalConn)

            Dim affected As Integer = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress(
                "X_REPORT: UPDATED_AT populated for " &
                affected & " records.")
            End If

        End Using

        '--------------------------------------------------
        ' POPULATE MISSING UUID
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "UPDATE X_REPORT " &
        "SET UUID = RAWTOHEX(SYS_GUID()) " &
        "WHERE UUID IS NULL",
        LocalConn)

            Dim affected As Integer = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress(
                "X_REPORT: UUID generated for " &
                affected & " records.")
            End If

        End Using

        '--------------------------------------------------
        ' VERIFY REQUIRED COLUMNS
        '--------------------------------------------------

        Using cmd As New OracleCommand(
        "SELECT COUNT(*) " &
        "FROM X_REPORT " &
        "WHERE KIOSKID IS NULL " &
        "OR UPDATED_AT IS NULL " &
        "OR UUID IS NULL",
        LocalConn)

            Dim missingCount As Integer =
            Convert.ToInt32(cmd.ExecuteScalar())

            If missingCount > 0 Then
                Throw New Exception(
                "X_REPORT still contains " & missingCount &
                " records with missing KIOSKID, UPDATED_AT or UUID.")
            End If

        End Using

        LogProgress("X_REPORT: Local schema verification completed.")

    End Sub

    Private Sub EnsureInvoicesLocalSchema(kioskID As String)

        If LocalConn Is Nothing OrElse
           LocalConn.State <> ConnectionState.Open Then

            Throw New InvalidOperationException(
                "Local Oracle connection is not open.")
        End If

        Dim existingColumns As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

        Using cmd As New OracleCommand("
        SELECT COLUMN_NAME
        FROM USER_TAB_COLUMNS
        WHERE TABLE_NAME = 'INVOICES'",
            LocalConn)

            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    existingColumns.Add(reader.GetString(0))
                End While
            End Using
        End Using

        ' UUID
        If Not existingColumns.Contains("UUID") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES
            ADD (UUID VARCHAR2(32 BYTE)
                 DEFAULT RAWTOHEX(SYS_GUID()))",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES: UUID column added locally.")
        End If

        ' KIOSKID
        If Not existingColumns.Contains("KIOSKID") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES
            ADD (KIOSKID VARCHAR2(32 BYTE))",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES: KIOSKID column added locally.")
        End If

        ' UPDATED_AT
        If Not existingColumns.Contains("UPDATED_AT") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES
            ADD (UPDATED_AT TIMESTAMP(6)
                 DEFAULT CURRENT_TIMESTAMP)",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES: UPDATED_AT column added locally.")
        End If

        ' Populate missing values.
        Using cmd As New OracleCommand("
        UPDATE INVOICES
        SET UUID = RAWTOHEX(SYS_GUID())
        WHERE UUID IS NULL",
            LocalConn)

            Dim affected = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress($"INVOICES: Generated UUIDs for {affected} existing rows.")
            End If
        End Using

        Using cmd As New OracleCommand("
        UPDATE INVOICES
        SET KIOSKID = :KIOSKID
        WHERE KIOSKID IS NULL",
            LocalConn)

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2,
                32).Value = kioskID

            Dim affected = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress($"INVOICES: Assigned KIOSKID to {affected} existing rows.")
            End If
        End Using

        Using cmd As New OracleCommand("
        UPDATE INVOICES
        SET UPDATED_AT = CURRENT_TIMESTAMP
        WHERE UPDATED_AT IS NULL",
            LocalConn)

            Dim affected = cmd.ExecuteNonQuery()

            If affected > 0 Then
                LogProgress($"INVOICES: Updated timestamps for {affected} existing rows.")
            End If
        End Using

        ' Verify required values.
        Using cmd As New OracleCommand("
        SELECT COUNT(*)
        FROM INVOICES
        WHERE UUID IS NULL
           OR KIOSKID IS NULL
           OR UPDATED_AT IS NULL",
            LocalConn)

            Dim missing = Convert.ToInt32(cmd.ExecuteScalar())

            If missing > 0 Then
                Throw New Exception(
                    $"INVOICES local schema verification failed. {missing} rows have missing required values.")
            End If
        End Using

        ' Make UUID NOT NULL if it is currently nullable.
        Dim uuidNullable As String = "Y"

        Using cmd As New OracleCommand("
        SELECT NULLABLE
        FROM USER_TAB_COLUMNS
        WHERE TABLE_NAME = 'INVOICES'
          AND COLUMN_NAME = 'UUID'",
            LocalConn)

            Dim result = cmd.ExecuteScalar()

            If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                uuidNullable = result.ToString()
            End If
        End Using

        If uuidNullable = "Y" Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES
            MODIFY (UUID NOT NULL)",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

        End If

        LogProgress("INVOICES: Local schema verification completed.")

    End Sub

    Public Sub SyncInvoices(kioskID As String, dryRun As Boolean)

        Const BATCH_SIZE As Integer = 1000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim localCount As Integer = 0
        Dim existingCount As Integer = 0
        Dim missingCount As Integer = 0
        Dim insertedCount As Integer = 0

        Dim transaction As OracleTransaction = Nothing

        Try

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID is required.")
            End If

            kioskID = kioskID.Trim()

            ' Ensure connections are open.
            If LocalConn Is Nothing OrElse
               LocalConn.State <> ConnectionState.Open Then

                If Not OpenLocalConn() Then
                    Throw New Exception("Unable to open local Oracle connection.")
                End If
            End If

            If CloudConn Is Nothing OrElse
               CloudConn.State <> ConnectionState.Open Then

                If Not OpenCloudConn() Then
                    Throw New Exception("Unable to open cloud Oracle connection.")
                End If
            End If

            LogProgress("========== INVOICES SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL SYNC"))

            ' Add missing local columns and populate defaults.
            EnsureInvoicesLocalSchema(kioskID)

            ' Read table metadata.
            Dim localMetadata = GetTableMetadata(LocalConn, "INVOICES")
            Dim cloudMetadata = GetTableMetadata(CloudConn, "INVOICES")

            Dim localColumns As New HashSet(Of String)(
                localMetadata.Select(Function(c) c.Name),
                StringComparer.OrdinalIgnoreCase)

            Dim cloudColumns As New HashSet(Of String)(
                cloudMetadata.Select(Function(c) c.Name),
                StringComparer.OrdinalIgnoreCase)

            ' Required columns.
            For Each requiredColumn In {
                "SERNO",
                "UUID",
                "KIOSKID",
                "UPDATED_AT"
            }

                If Not localColumns.Contains(requiredColumn) Then
                    Throw New Exception(
                        $"Local INVOICES is missing {requiredColumn}.")
                End If

                If Not cloudColumns.Contains(requiredColumn) Then
                    Throw New Exception(
                        $"Cloud INVOICES is missing {requiredColumn}.")
                End If

            Next

            ' Use only columns available in both databases.
            Dim syncColumns = localMetadata.
                Where(Function(c) cloudColumns.Contains(c.Name)).
                ToList()

            If syncColumns.Count = 0 Then
                Throw New Exception("No common columns found for INVOICES.")
            End If

            For Each requiredColumn In {
                "SERNO",
                "UUID",
                "KIOSKID",
                "UPDATED_AT"
            }

                If Not syncColumns.Any(
                    Function(c) c.Name.Equals(
                        requiredColumn,
                        StringComparison.OrdinalIgnoreCase)) Then

                    Throw New Exception(
                        $"Required column {requiredColumn} cannot be synchronized.")

                End If

            Next

            ' Read local invoices for this kiosk.
            Dim localData As New DataTable()

            Dim columnList As String =
                String.Join(", ",
                    syncColumns.Select(Function(c) """" & c.Name & """"))

            Using cmd As New OracleCommand(
                $"SELECT {columnList}
              FROM INVOICES
              WHERE KIOSKID = :KIOSKID
              ORDER BY SERNO",
                LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using adapter As New OracleDataAdapter(cmd)
                    adapter.Fill(localData)
                End Using

            End Using

            localCount = localData.Rows.Count

            LogProgress($"Local invoices for kiosk: {localCount}")

            ' Validate local UUIDs and kiosk ownership.
            Dim localUUIDs As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

            For Each row As DataRow In localData.Rows

                Dim rowKioskID As String =
                    Convert.ToString(row("KIOSKID")).Trim()

                If Not rowKioskID.Equals(
                    kioskID,
                    StringComparison.OrdinalIgnoreCase) Then

                    Throw New Exception(
                        "A local invoice belongs to a different kiosk. Sync aborted.")

                End If

                If row.IsNull("UUID") OrElse
                   String.IsNullOrWhiteSpace(Convert.ToString(row("UUID"))) Then

                    Throw New Exception(
                        $"Invoice SERNO {row("SERNO")} has no UUID.")

                End If

                Dim uuid As String = Convert.ToString(row("UUID")).Trim()

                If Not localUUIDs.Add(uuid) Then
                    Throw New Exception(
                        $"Duplicate local invoice UUID detected: {uuid}")
                End If

            Next

            ' Load existing cloud UUIDs for this kiosk.
            Dim cloudUUIDs As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

            Using cmd As New OracleCommand("
            SELECT UUID
            FROM INVOICES
            WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then

                            cloudUUIDs.Add(
                                reader.GetString(0).Trim())

                        End If

                    End While

                End Using

            End Using

            LogProgress($"Existing cloud invoices for kiosk: {cloudUUIDs.Count}")

            ' Separate existing and missing records.
            Dim missingRows As New List(Of DataRow)

            For Each row As DataRow In localData.Rows

                Dim uuid As String = Convert.ToString(row("UUID")).Trim()

                If cloudUUIDs.Contains(uuid) Then
                    existingCount += 1
                Else
                    missingRows.Add(row)
                End If

            Next

            missingCount = missingRows.Count

            LogProgress($"Already existing: {existingCount}")
            LogProgress($"Missing in cloud: {missingCount}")

            ' Dry run: no cloud changes.
            If dryRun Then

                LogProgress("DRY RUN completed. No cloud records were inserted.")
                LogProgress($"Would insert: {missingCount}")
                LogProgress($"Total elapsed: {totalTimer.Elapsed.TotalSeconds:F2} seconds")

                Return

            End If

            If missingRows.Count = 0 Then

                LogProgress("All local invoices already exist in the cloud.")
                Return

            End If

            ' Prepare INSERT statement.
            Dim insertColumnList As String =
                String.Join(", ",
                    syncColumns.Select(Function(c) """" & c.Name & """"))

            Dim parameterList As String =
                String.Join(", ",
                    syncColumns.Select(Function(c) ":" & c.Name))

            Dim insertSQL As String =
                $"INSERT INTO INVOICES ({insertColumnList})
              VALUES ({parameterList})"

            transaction = CloudConn.BeginTransaction()

            Dim processed As Integer = 0

            For batchStart As Integer = 0 To missingRows.Count - 1 Step BATCH_SIZE

                Dim batchRows = missingRows.
                    Skip(batchStart).
                    Take(BATCH_SIZE).
                    ToList()

                Using cmd As New OracleCommand(insertSQL, CloudConn)

                    cmd.Transaction = transaction
                    cmd.BindByName = True
                    cmd.ArrayBindCount = batchRows.Count

                    For Each column In syncColumns

                        Dim values(batchRows.Count - 1) As Object

                        For i As Integer = 0 To batchRows.Count - 1

                            Dim row = batchRows(i)

                            If column.Name.Equals(
                                "KIOSKID",
                                StringComparison.OrdinalIgnoreCase) Then

                                values(i) = kioskID

                            ElseIf row.IsNull(column.Name) Then

                                values(i) = DBNull.Value

                            Else

                                values(i) = row(column.Name)

                            End If

                        Next

                        Dim parameter As OracleParameter =
                            CreateOracleParameter(column, DBNull.Value)

                        parameter.ParameterName = column.Name
                        parameter.Value = values

                        cmd.Parameters.Add(parameter)

                    Next

                    cmd.ExecuteNonQuery()

                End Using

                insertedCount += batchRows.Count
                processed += batchRows.Count

                LogProgress(
                    $"INVOICES inserted: {processed}/{missingRows.Count}")

            Next

            transaction.Commit()
            transaction = Nothing

            LogProgress("INVOICES synchronization completed successfully.")
            LogProgress($"Inserted: {insertedCount}")
            LogProgress($"Already existing: {existingCount}")
            LogProgress($"Total elapsed: {totalTimer.Elapsed.TotalSeconds:F2} seconds")

        Catch ex As Exception

            If transaction IsNot Nothing Then

                Try
                    transaction.Rollback()
                Catch
                End Try

            End If

            LogProgress("INVOICES SYNC ERROR: " & ex.Message)

            Throw

        Finally

            If transaction IsNot Nothing Then
                transaction.Dispose()
            End If

        End Try

    End Sub

    Private Sub btnSyncInvoices_Click(
    sender As Object,
    e As EventArgs
) Handles btnSyncInvoices.Click

        Dim kioskID As String =
            Microsoft.VisualBasic.Interaction.InputBox(
                "Enter KIOSKID:",
                "INVOICES Synchronization",
                "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim result As DialogResult = MessageBox.Show(
            "YES = Dry Run" & Environment.NewLine &
            "NO = Actual Synchronization" & Environment.NewLine &
            "CANCEL = Abort",
            "INVOICES Synchronization",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim dryRun As Boolean = (result = DialogResult.Yes)

        Try

            If Not OpenLocalConn() Then
                Throw New Exception("Unable to connect to local Oracle database.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Unable to connect to cloud Oracle database.")
            End If

            SyncInvoices(kioskID, dryRun)

            MessageBox.Show(
                "INVOICES synchronization completed.",
                "Synchronization",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
                ex.Message,
                "INVOICES Synchronization Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Sub EnsureInvoicesDetLocalSchema(kioskID As String)

        If LocalConn Is Nothing OrElse
           LocalConn.State <> ConnectionState.Open Then

            Throw New InvalidOperationException(
                "Local Oracle connection is not open.")
        End If

        Dim existingColumns As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

        Using cmd As New OracleCommand("
        SELECT COLUMN_NAME
        FROM USER_TAB_COLUMNS
        WHERE TABLE_NAME = 'INVOICES_DET'",
            LocalConn)

            Using reader = cmd.ExecuteReader()
                While reader.Read()
                    existingColumns.Add(reader.GetString(0))
                End While
            End Using

        End Using

        ' UUID
        If Not existingColumns.Contains("UUID") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES_DET
            ADD (UUID VARCHAR2(32 BYTE)
                 DEFAULT RAWTOHEX(SYS_GUID()))",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES_DET: UUID column added.")

        End If

        ' INV_UUID
        If Not existingColumns.Contains("INV_UUID") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES_DET
            ADD (INV_UUID VARCHAR2(32 BYTE))",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES_DET: INV_UUID column added.")

        End If

        ' PRODUCT_UUID
        If Not existingColumns.Contains("PRODUCT_UUID") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES_DET
            ADD (PRODUCT_UUID VARCHAR2(32 BYTE))",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES_DET: PRODUCT_UUID column added.")

        End If

        ' KIOSKID
        If Not existingColumns.Contains("KIOSKID") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES_DET
            ADD (KIOSKID VARCHAR2(32 BYTE))",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES_DET: KIOSKID column added.")

        End If

        ' UPDATED_AT
        If Not existingColumns.Contains("UPDATED_AT") Then

            Using cmd As New OracleCommand("
            ALTER TABLE INVOICES_DET
            ADD (UPDATED_AT TIMESTAMP(6)
                 DEFAULT CURRENT_TIMESTAMP)",
                LocalConn)

                cmd.ExecuteNonQuery()
            End Using

            LogProgress("INVOICES_DET: UPDATED_AT column added.")

        End If

        LogProgress("INVOICES_DET: Local schema verification completed.")

    End Sub

    Public Sub SyncInvoicesDet(kioskID As String, dryRun As Boolean)

        Const BATCH_SIZE As Integer = 1000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim invoiceCount As Integer = 0
        Dim localDetailCount As Integer = 0
        Dim eligibleCount As Integer = 0
        Dim existingCount As Integer = 0
        Dim missingCount As Integer = 0
        Dim insertedCount As Integer = 0
        Dim skippedNoInvoice As Integer = 0

        Dim transaction As OracleTransaction = Nothing

        Try

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID is required.")
            End If

            kioskID = kioskID.Trim()

            '--------------------------------------------------
            ' OPEN CONNECTIONS
            '--------------------------------------------------

            If LocalConn Is Nothing OrElse
               LocalConn.State <> ConnectionState.Open Then

                If Not OpenLocalConn() Then
                    Throw New Exception("Unable to open local Oracle connection.")
                End If

            End If

            If CloudConn Is Nothing OrElse
               CloudConn.State <> ConnectionState.Open Then

                If Not OpenCloudConn() Then
                    Throw New Exception("Unable to open cloud Oracle connection.")
                End If

            End If

            LogProgress("========== INVOICES_DET SYNC ==========")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL SYNC"))

            '--------------------------------------------------
            ' ENSURE LOCAL SCHEMA
            '--------------------------------------------------

            EnsureInvoicesDetLocalSchema(kioskID)

            '--------------------------------------------------
            ' STEP A:
            ' LOAD CLOUD INVOICES FOR THIS KIOSK
            ' UUID + SERNO
            '--------------------------------------------------

            Dim cloudInvoiceMap As New Dictionary(Of Decimal, String)

            Using cmd As New OracleCommand("
            SELECT UUID, SERNO
            FROM INVOICES
            WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader = cmd.ExecuteReader()

                    While reader.Read()

                        If reader.IsDBNull(0) OrElse reader.IsDBNull(1) Then
                            Throw New Exception(
                                "A cloud invoice has a missing UUID or SERNO.")
                        End If

                        Dim invoiceSerno As Decimal =
                            Convert.ToDecimal(reader.GetValue(1))

                        Dim invoiceUUID As String =
                            reader.GetString(0).Trim()

                        If cloudInvoiceMap.ContainsKey(invoiceSerno) Then
                            Throw New Exception(
                                $"Duplicate invoice SERNO {invoiceSerno} found for kiosk {kioskID} in cloud.")
                        End If

                        cloudInvoiceMap.Add(invoiceSerno, invoiceUUID)

                    End While

                End Using

            End Using

            invoiceCount = cloudInvoiceMap.Count

            LogProgress($"Cloud invoices found for kiosk: {invoiceCount}")

            If invoiceCount = 0 Then

                LogProgress("No cloud invoices found for this kiosk.")
                Return

            End If

            '--------------------------------------------------
            ' STEP B:
            ' FIND LOCAL INVOICE DETAILS
            '
            ' Only details belonging to local invoices for
            ' this kiosk are considered.
            '
            ' PRODUCT_UUID comes from PRODUCTS.UUID.
            '--------------------------------------------------

            Dim localMetadata = GetTableMetadata(
                LocalConn,
                "INVOICES_DET")

            Dim cloudMetadata = GetTableMetadata(
                CloudConn,
                "INVOICES_DET")

            Dim cloudColumns As New HashSet(Of String)(
                cloudMetadata.Select(Function(c) c.Name),
                StringComparer.OrdinalIgnoreCase)

            Dim syncColumns = localMetadata.
                Where(Function(c) cloudColumns.Contains(c.Name)).
                ToList()

            For Each requiredColumn In {
                "SERNO",
                "INV_SERNO",
                "INV_UUID",
                "UUID",
                "PRODUCT_UUID",
                "KIOSKID",
                "UPDATED_AT"
            }

                If Not syncColumns.Any(
                    Function(c) c.Name.Equals(
                        requiredColumn,
                        StringComparison.OrdinalIgnoreCase)) Then

                    Throw New Exception(
                        $"INVOICES_DET synchronization requires column {requiredColumn} in both databases.")

                End If

            Next

            Dim columnList As String =
                String.Join(", ",
                    syncColumns.Select(
                        Function(c) "D.""" & c.Name & """"))

            Dim localData As New DataTable()

            Dim localSQL As String =
                $"SELECT ROWIDTOCHAR(D.ROWID) AS LOCAL_ROWID,
                     {columnList},
                     P.UUID AS MATCH_PRODUCT_UUID
              FROM INVOICES_DET D
              INNER JOIN INVOICES I
                  ON I.SERNO = D.INV_SERNO
                 AND I.KIOSKID = :KIOSKID
              LEFT JOIN PRODUCTS P
                  ON P.SERNO = D.INV_PR_SERNO
                 AND P.KIOSKID = :KIOSKID
              ORDER BY D.INV_SERNO, D.SERNO"

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using adapter As New OracleDataAdapter(cmd)
                    adapter.Fill(localData)
                End Using

            End Using

            localDetailCount = localData.Rows.Count

            LogProgress($"Local invoice details found: {localDetailCount}")

            '--------------------------------------------------
            ' PREPARE ELIGIBLE RECORDS
            '--------------------------------------------------

            Dim eligibleRows As New List(Of DataRow)

            Dim localUUIDs As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

            For Each row As DataRow In localData.Rows

                Dim invoiceSerno As Decimal =
                    Convert.ToDecimal(row("INV_SERNO"))

                ' Check whether this invoice exists in cloud.
                If Not cloudInvoiceMap.ContainsKey(invoiceSerno) Then

                    skippedNoInvoice += 1
                    Continue For

                End If

                ' Verify existing kiosk ownership.
                If Not row.IsNull("KIOSKID") Then

                    Dim existingKioskID As String =
                        Convert.ToString(row("KIOSKID")).Trim()

                    If Not existingKioskID.Equals(
                        kioskID,
                        StringComparison.OrdinalIgnoreCase) Then

                        Throw New Exception(
                            $"Invoice detail SERNO {row("SERNO")} already belongs to another kiosk.")

                    End If

                End If

                ' Generate UUID if missing.
                If row.IsNull("UUID") OrElse
                   String.IsNullOrWhiteSpace(Convert.ToString(row("UUID"))) Then

                    row("UUID") = Guid.NewGuid().ToString("N").ToUpperInvariant()

                End If

                Dim detailUUID As String =
                    Convert.ToString(row("UUID")).Trim()

                If Not localUUIDs.Add(detailUUID) Then

                    Throw New Exception(
                        $"Duplicate local INVOICES_DET UUID: {detailUUID}")

                End If

                ' Assign the cloud invoice UUID.
                row("INV_UUID") =
                    cloudInvoiceMap(invoiceSerno)

                ' Product UUID must be found.
                If row.IsNull("MATCH_PRODUCT_UUID") OrElse
                   String.IsNullOrWhiteSpace(
                       Convert.ToString(row("MATCH_PRODUCT_UUID"))) Then

                    Throw New Exception(
                        $"Product UUID not found for invoice detail SERNO {row("SERNO")}, product SERNO {row("INV_PR_SERNO")}.")

                End If

                row("PRODUCT_UUID") =
                    Convert.ToString(row("MATCH_PRODUCT_UUID")).Trim()

                ' Assign selected kiosk.
                row("KIOSKID") = kioskID

                ' Populate timestamp if missing.
                If row.IsNull("UPDATED_AT") Then
                    row("UPDATED_AT") = DateTime.Now
                End If

                eligibleRows.Add(row)

            Next

            eligibleCount = eligibleRows.Count

            LogProgress($"Eligible invoice details: {eligibleCount}")
            LogProgress($"Skipped - invoice not in cloud: {skippedNoInvoice}")

            '--------------------------------------------------
            ' PERSIST LOCAL UUID / INV_UUID / PRODUCT_UUID /
            ' KIOSKID / UPDATED_AT
            '--------------------------------------------------

            If eligibleRows.Count > 0 Then

                Dim updateSQL As String =
                    "UPDATE INVOICES_DET
                 SET UUID = :P_UUID,
                     INV_UUID = :P_INV_UUID,
                     PRODUCT_UUID = :P_PRODUCT_UUID,
                     KIOSKID = :P_KIOSKID,
                     UPDATED_AT = :P_UPDATED_AT
                 WHERE ROWID = CHARTOROWID(:P_ROWID)"

                For batchStart As Integer = 0 To eligibleRows.Count - 1 Step BATCH_SIZE

                    Dim batchRows = eligibleRows.
                        Skip(batchStart).
                        Take(BATCH_SIZE).
                        ToList()

                    Using cmd As New OracleCommand(updateSQL, LocalConn)

                        cmd.BindByName = True
                        cmd.ArrayBindCount = batchRows.Count

                        Dim uuids(batchRows.Count - 1) As Object
                        Dim invoiceUUIDs(batchRows.Count - 1) As Object
                        Dim productUUIDs(batchRows.Count - 1) As Object
                        Dim kioskIDs(batchRows.Count - 1) As Object
                        Dim timestamps(batchRows.Count - 1) As Object
                        Dim rowIDs(batchRows.Count - 1) As Object

                        For i As Integer = 0 To batchRows.Count - 1

                            Dim row = batchRows(i)

                            uuids(i) = row("UUID")
                            invoiceUUIDs(i) = row("INV_UUID")
                            productUUIDs(i) = row("PRODUCT_UUID")
                            kioskIDs(i) = kioskID
                            timestamps(i) = row("UPDATED_AT")
                            rowIDs(i) = row("LOCAL_ROWID")

                        Next

                        cmd.Parameters.Add(
                            "P_UUID",
                            OracleDbType.Varchar2,
                            32).Value = uuids

                        cmd.Parameters.Add(
                            "P_INV_UUID",
                            OracleDbType.Varchar2,
                            32).Value = invoiceUUIDs

                        cmd.Parameters.Add(
                            "P_PRODUCT_UUID",
                            OracleDbType.Varchar2,
                            32).Value = productUUIDs

                        cmd.Parameters.Add(
                            "P_KIOSKID",
                            OracleDbType.Varchar2,
                            32).Value = kioskIDs

                        cmd.Parameters.Add(
                            "P_UPDATED_AT",
                            OracleDbType.TimeStamp).Value = timestamps

                        cmd.Parameters.Add(
                            "P_ROWID",
                            OracleDbType.Varchar2,
                            30).Value = rowIDs

                        cmd.ExecuteNonQuery()

                    End Using

                Next

            End If

            LogProgress("Local invoice detail UUID/linkage population completed.")

            '--------------------------------------------------
            ' STEP C:
            ' LOAD EXISTING CLOUD DETAIL UUIDS FOR THIS KIOSK
            '--------------------------------------------------

            Dim cloudDetailUUIDs As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

            Using cmd As New OracleCommand("
            SELECT UUID
            FROM INVOICES_DET
            WHERE KIOSKID = :KIOSKID",
                CloudConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2,
                    32).Value = kioskID

                Using reader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then

                            cloudDetailUUIDs.Add(
                                reader.GetString(0).Trim())

                        End If

                    End While

                End Using

            End Using

            LogProgress(
                $"Existing cloud invoice details for kiosk: {cloudDetailUUIDs.Count}")

            '--------------------------------------------------
            ' STEP D:
            ' FIND MISSING RECORDS
            '--------------------------------------------------

            Dim missingRows As New List(Of DataRow)

            For Each row In eligibleRows

                Dim uuid As String =
                    Convert.ToString(row("UUID")).Trim()

                If cloudDetailUUIDs.Contains(uuid) Then

                    existingCount += 1

                Else

                    missingRows.Add(row)

                End If

            Next

            missingCount = missingRows.Count

            LogProgress($"Already existing: {existingCount}")
            LogProgress($"Missing in cloud: {missingCount}")

            '--------------------------------------------------
            ' DRY RUN
            '--------------------------------------------------

            If dryRun Then

                LogProgress("========== INVOICES_DET DRY RUN SUMMARY ==========")
                LogProgress($"Cloud invoices: {invoiceCount}")
                LogProgress($"Local invoice details: {localDetailCount}")
                LogProgress($"Eligible details: {eligibleCount}")
                LogProgress($"Skipped - invoice not in cloud: {skippedNoInvoice}")
                LogProgress($"Already existing in cloud: {existingCount}")
                LogProgress($"Would insert: {missingCount}")
                LogProgress("No cloud records were inserted.")
                LogProgress(
                    $"Total elapsed: {totalTimer.Elapsed.TotalSeconds:F2} seconds")

                Return

            End If

            If missingRows.Count = 0 Then

                LogProgress("All eligible invoice details already exist in cloud.")
                Return

            End If

            '--------------------------------------------------
            ' STEP E:
            ' INSERT MISSING RECORDS INTO CLOUD
            '--------------------------------------------------

            Dim insertColumnList As String =
                String.Join(", ",
                    syncColumns.Select(Function(c) """" & c.Name & """"))

            Dim parameterList As String =
                String.Join(", ",
                    syncColumns.Select(Function(c) ":" & c.Name))

            Dim insertSQL As String =
                $"INSERT INTO INVOICES_DET
              ({insertColumnList})
              VALUES ({parameterList})"

            transaction = CloudConn.BeginTransaction()

            For batchStart As Integer = 0 To missingRows.Count - 1 Step BATCH_SIZE

                Dim batchRows = missingRows.
                    Skip(batchStart).
                    Take(BATCH_SIZE).
                    ToList()

                Using cmd As New OracleCommand(insertSQL, CloudConn)

                    cmd.Transaction = transaction
                    cmd.BindByName = True
                    cmd.ArrayBindCount = batchRows.Count

                    For Each column In syncColumns

                        Dim values(batchRows.Count - 1) As Object

                        For i As Integer = 0 To batchRows.Count - 1

                            Dim row = batchRows(i)

                            If column.Name.Equals(
                                "KIOSKID",
                                StringComparison.OrdinalIgnoreCase) Then

                                values(i) = kioskID

                            ElseIf row.IsNull(column.Name) Then

                                values(i) = DBNull.Value

                            Else

                                values(i) = row(column.Name)

                            End If

                        Next

                        Dim parameter As OracleParameter =
                            CreateOracleParameter(column, DBNull.Value)

                        parameter.ParameterName = column.Name
                        parameter.Value = values

                        cmd.Parameters.Add(parameter)

                    Next

                    cmd.ExecuteNonQuery()

                End Using

                insertedCount += batchRows.Count

                LogProgress(
                    $"INVOICES_DET inserted: {insertedCount}/{missingRows.Count}")

            Next

            transaction.Commit()
            transaction = Nothing

            LogProgress("========== INVOICES_DET SYNC COMPLETED ==========")
            LogProgress($"Cloud invoices: {invoiceCount}")
            LogProgress($"Local invoice details: {localDetailCount}")
            LogProgress($"Eligible details: {eligibleCount}")
            LogProgress($"Skipped - invoice not in cloud: {skippedNoInvoice}")
            LogProgress($"Already existing: {existingCount}")
            LogProgress($"Inserted: {insertedCount}")
            LogProgress(
                $"Total elapsed: {totalTimer.Elapsed.TotalSeconds:F2} seconds")

        Catch ex As Exception

            If transaction IsNot Nothing Then

                Try
                    transaction.Rollback()
                Catch
                End Try

            End If

            LogProgress("INVOICES_DET SYNC ERROR: " & ex.Message)

            Throw

        Finally

            If transaction IsNot Nothing Then
                transaction.Dispose()
            End If

        End Try

    End Sub

    Private Sub btnSyncInvoicesDet_Click(
    sender As Object,
    e As EventArgs
) Handles btnSyncInvoicesDet.Click

        Dim kioskID As String =
        Microsoft.VisualBasic.Interaction.InputBox(
            "Enter KIOSKID:",
            "INVOICES_DET Synchronization",
            "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim result As DialogResult = MessageBox.Show(
        "YES = Dry Run" & Environment.NewLine &
        "NO = Actual Synchronization" & Environment.NewLine &
        "CANCEL = Abort",
        "INVOICES_DET Synchronization",
        MessageBoxButtons.YesNoCancel,
        MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim dryRun As Boolean = (result = DialogResult.Yes)

        Try

            If Not OpenLocalConn() Then
                Throw New Exception(
                "Unable to connect to local Oracle database.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception(
                "Unable to connect to cloud Oracle database.")
            End If

            SyncInvoicesDet(kioskID, dryRun)

            MessageBox.Show(
            If(dryRun,
               "INVOICES_DET dry run completed.",
               "INVOICES_DET synchronization completed."),
            "Synchronization",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
            ex.Message,
            "INVOICES_DET Synchronization Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Sub EnsureSessionsSchema(
    conn As OracleConnection,
    kioskID As String,
    assignNullKioskID As Boolean
)

        Dim columns As New Dictionary(Of String, String) From {
        {"KIOSKID", "VARCHAR2(32 BYTE)"},
        {"UPDATED_AT", "TIMESTAMP(6) DEFAULT CURRENT_TIMESTAMP"}
    }

        For Each col In columns

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM USER_TAB_COLUMNS " &
            "WHERE TABLE_NAME = 'SESSIONS' AND COLUMN_NAME = :COL",
            conn)

                cmd.Parameters.Add("COL", OracleDbType.Varchar2).Value = col.Key

                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then

                    Using alterCmd As New OracleCommand(
                    $"ALTER TABLE SESSIONS ADD ({col.Key} {col.Value})",
                    conn)

                        alterCmd.ExecuteNonQuery()

                    End Using

                    LogSessionsProgress("Added column " & col.Key)

                End If

            End Using

        Next

        If assignNullKioskID Then

            Using cmd As New OracleCommand(
            "UPDATE SESSIONS SET KIOSKID = :KIOSKID " &
            "WHERE KIOSKID IS NULL",
            conn)

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskID

                Dim affected As Integer = cmd.ExecuteNonQuery()

                LogSessionsProgress(
                "KIOSKID assigned to " & affected & " local records.")

            End Using

        End If

        Using cmd As New OracleCommand(
        "UPDATE SESSIONS SET UPDATED_AT = CURRENT_TIMESTAMP " &
        "WHERE UPDATED_AT IS NULL",
        conn)

            Dim affected As Integer = cmd.ExecuteNonQuery()

            LogSessionsProgress(
            "UPDATED_AT populated for " & affected & " records.")

        End Using

    End Sub

    Private Sub LogSessionsProgress(message As String)

        If Me.InvokeRequired Then

            Me.BeginInvoke(
            New Action(Of String)(AddressOf LogSessionsProgress),
            message)

        Else

            LogProgress(message)

        End If

    End Sub

    Public Sub SyncSessions(
    kioskID As String,
    dryRun As Boolean
)

        Const BATCH_SIZE As Integer = 1000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim inserted As Integer = 0
        Dim updated As Integer = 0
        Dim duplicateLocal As Integer = 0

        Dim initialSync As Boolean = False
        Dim cutoffDate As DateTime = DateTime.Now.AddDays(-7)

        Dim cloudTransaction As OracleTransaction = Nothing

        Try

            If Not OpenLocalConn() Then
                Throw New Exception("Unable to connect to local database.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Unable to connect to cloud database.")
            End If

            LogSessionsProgress("========== SESSIONS SYNC ==========")
            LogSessionsProgress("KIOSKID: " & kioskID)
            LogSessionsProgress("Mode: " & If(dryRun, "DRY RUN", "ACTUAL SYNC"))

            ' --------------------------------------------------
            ' 1. Ensure schema
            ' --------------------------------------------------

            LogSessionsProgress("Checking local SESSIONS schema...")

            EnsureSessionsSchema(LocalConn, kioskID, True)

            LogSessionsProgress("Checking cloud SESSIONS schema...")

            EnsureSessionsSchema(CloudConn, kioskID, False)

            ' --------------------------------------------------
            ' 2. Determine initial synchronization
            ' --------------------------------------------------

            Using cmd As New OracleCommand(
            "SELECT COUNT(*) FROM SESSIONS WHERE KIOSKID = :KIOSKID",
            CloudConn)

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskID

                initialSync = Convert.ToInt64(cmd.ExecuteScalar()) = 0

            End Using

            LogSessionsProgress(
            If(initialSync,
               "Initial synchronization detected. Processing all sessions.",
               "Existing synchronization detected. Processing only the last 7 days.")
        )

            If Not initialSync Then
                LogSessionsProgress("Cutoff date: " & cutoffDate.ToString("yyyy-MM-dd HH:mm:ss"))
            End If

            ' --------------------------------------------------
            ' 3. Load local sessions
            ' --------------------------------------------------

            Dim localTable As New DataTable

            Dim localSQL As String =
            "SELECT UUID, LOGIN_WHEN, IS_ACTIVE, MACHINE_NAME, USER_ID, " &
            "LOGOUT_WHEN, AMOUNTLAXEIAONLOGIN, KIOSKID, UPDATED_AT " &
            "FROM SESSIONS " &
            "WHERE KIOSKID = :KIOSKID "

            If Not initialSync Then
                localSQL &= "AND LOGIN_WHEN >= :CUTOFF "
            End If

            localSQL &= "ORDER BY LOGIN_WHEN"

            Using cmd As New OracleCommand(localSQL, LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskID

                If Not initialSync Then
                    cmd.Parameters.Add("CUTOFF", OracleDbType.TimeStamp).Value = cutoffDate
                End If

                Using adapter As New OracleDataAdapter(cmd)
                    adapter.Fill(localTable)
                End Using

            End Using

            LogSessionsProgress("Local sessions selected: " & localTable.Rows.Count)

            ' --------------------------------------------------
            ' 4. Load cloud UUIDs ONCE
            ' --------------------------------------------------

            Dim cloudUUIDs As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

            Using cmd As New OracleCommand(
            "SELECT UUID FROM SESSIONS WHERE KIOSKID = :KIOSKID",
            CloudConn)

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskID

                Using reader As OracleDataReader = cmd.ExecuteReader()

                    While reader.Read()

                        If Not reader.IsDBNull(0) Then

                            Dim uuid As String = reader.GetString(0).Trim()

                            If uuid <> "" Then
                                cloudUUIDs.Add(uuid)
                            End If

                        End If

                    End While

                End Using

            End Using

            LogSessionsProgress("Cloud UUIDs loaded: " & cloudUUIDs.Count)

            ' --------------------------------------------------
            ' 5. Classify local sessions
            ' --------------------------------------------------

            Dim insertRows As New List(Of DataRow)
            Dim updateRows As New List(Of DataRow)

            Dim processedUUIDs As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase)

            For Each row As DataRow In localTable.Rows

                Dim uuid As String = Convert.ToString(row("UUID")).Trim()

                If String.IsNullOrWhiteSpace(uuid) Then
                    Throw New Exception("A local session has an empty UUID.")
                End If

                Dim rowKioskID As String = Convert.ToString(row("KIOSKID")).Trim()

                If Not String.Equals(
                rowKioskID,
                kioskID,
                StringComparison.OrdinalIgnoreCase) Then

                    Throw New Exception(
                    "Session " & uuid & " belongs to another kiosk.")

                End If

                If Not processedUUIDs.Add(uuid) Then

                    duplicateLocal += 1
                    Continue For

                End If

                If cloudUUIDs.Contains(uuid) Then

                    updateRows.Add(row)

                Else

                    insertRows.Add(row)

                    ' Prevent duplicate UUIDs in the current local batch
                    cloudUUIDs.Add(uuid)

                End If

            Next

            inserted = insertRows.Count
            updated = updateRows.Count

            LogSessionsProgress("Sessions to insert: " & inserted)
            LogSessionsProgress("Sessions to update: " & updated)
            LogSessionsProgress("Duplicate local UUIDs skipped: " & duplicateLocal)

            ' --------------------------------------------------
            ' 6. Dry run ends here
            ' --------------------------------------------------

            If dryRun Then

                LogSessionsProgress("DRY RUN: No cloud records were inserted or updated.")

            Else

                ' --------------------------------------------------
                ' 7. Actual synchronization using Array Binding
                ' --------------------------------------------------

                cloudTransaction = CloudConn.BeginTransaction()

                ' INSERT batches
                For startIndex As Integer = 0 To insertRows.Count - 1 Step BATCH_SIZE

                    Dim batch = insertRows.Skip(startIndex).Take(BATCH_SIZE).ToList()

                    ExecuteSessionsBatch(
                    batch,
                    CloudConn,
                    cloudTransaction,
                    kioskID,
                    False)

                    LogSessionsProgress(
                    "Inserted batch: " & Math.Min(startIndex + batch.Count, insertRows.Count) &
                    " / " & insertRows.Count)

                Next

                ' UPDATE batches
                For startIndex As Integer = 0 To updateRows.Count - 1 Step BATCH_SIZE

                    Dim batch = updateRows.Skip(startIndex).Take(BATCH_SIZE).ToList()

                    ExecuteSessionsBatch(
                    batch,
                    CloudConn,
                    cloudTransaction,
                    kioskID,
                    True)

                    LogSessionsProgress(
                    "Updated batch: " & Math.Min(startIndex + batch.Count, updateRows.Count) &
                    " / " & updateRows.Count)

                Next

                cloudTransaction.Commit()

                LogSessionsProgress("Cloud transaction committed successfully.")

            End If

            ' --------------------------------------------------
            ' 8. Summary
            ' --------------------------------------------------

            LogSessionsProgress("========== SESSIONS SYNC SUMMARY ==========")
            LogSessionsProgress("Initial synchronization: " & initialSync)
            LogSessionsProgress("Local sessions selected: " & localTable.Rows.Count)
            LogSessionsProgress("Cloud UUIDs loaded: " & cloudUUIDs.Count)
            LogSessionsProgress("Inserted: " & inserted)
            LogSessionsProgress("Updated: " & updated)
            LogSessionsProgress("Duplicate local UUIDs skipped: " & duplicateLocal)
            LogSessionsProgress("Dry run: " & dryRun)
            LogSessionsProgress(
            "Total elapsed seconds: " &
            totalTimer.Elapsed.TotalSeconds.ToString("N2"))

            LogSessionsProgress("========== SESSIONS SYNC COMPLETED ==========")

        Catch ex As Exception

            If cloudTransaction IsNot Nothing Then

                Try
                    cloudTransaction.Rollback()
                Catch
                End Try

            End If

            LogSessionsProgress("SESSIONS SYNC ERROR: " & ex.Message)

            Throw

        Finally

            If cloudTransaction IsNot Nothing Then
                cloudTransaction.Dispose()
            End If

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Sub ExecuteSessionsBatch(
    rows As List(Of DataRow),
    conn As OracleConnection,
    trans As OracleTransaction,
    kioskID As String,
    isUpdate As Boolean
)

        If rows Is Nothing OrElse rows.Count = 0 Then Return

        Dim sql As String

        If isUpdate Then

            sql =
            "UPDATE SESSIONS SET " &
            "LOGIN_WHEN = :LOGIN_WHEN, " &
            "IS_ACTIVE = :IS_ACTIVE, " &
            "MACHINE_NAME = :MACHINE_NAME, " &
            "USER_ID = :USER_ID, " &
            "LOGOUT_WHEN = :LOGOUT_WHEN, " &
            "AMOUNTLAXEIAONLOGIN = :AMOUNTLAXEIAONLOGIN, " &
            "UPDATED_AT = :UPDATED_AT " &
            "WHERE UUID = :UUID AND KIOSKID = :KIOSKID"

        Else

            sql =
            "INSERT INTO SESSIONS " &
            "(UUID, LOGIN_WHEN, IS_ACTIVE, MACHINE_NAME, USER_ID, " &
            "LOGOUT_WHEN, AMOUNTLAXEIAONLOGIN, KIOSKID, UPDATED_AT) " &
            "VALUES " &
            "(:UUID, :LOGIN_WHEN, :IS_ACTIVE, :MACHINE_NAME, :USER_ID, " &
            ":LOGOUT_WHEN, :AMOUNTLAXEIAONLOGIN, :KIOSKID, :UPDATED_AT)"

        End If

        Dim uuids(rows.Count - 1) As Object
        Dim loginWhen(rows.Count - 1) As Object
        Dim isActive(rows.Count - 1) As Object
        Dim machineNames(rows.Count - 1) As Object
        Dim userIDs(rows.Count - 1) As Object
        Dim logoutWhen(rows.Count - 1) As Object
        Dim amounts(rows.Count - 1) As Object
        Dim kioskIDs(rows.Count - 1) As Object
        Dim updatedAt(rows.Count - 1) As Object

        For i As Integer = 0 To rows.Count - 1

            Dim row As DataRow = rows(i)

            uuids(i) = Convert.ToString(row("UUID"))
            loginWhen(i) = If(row.IsNull("LOGIN_WHEN"), DBNull.Value, row("LOGIN_WHEN"))
            isActive(i) = If(row.IsNull("IS_ACTIVE"), DBNull.Value, row("IS_ACTIVE"))
            machineNames(i) = If(row.IsNull("MACHINE_NAME"), DBNull.Value, row("MACHINE_NAME"))
            userIDs(i) = If(row.IsNull("USER_ID"), DBNull.Value, row("USER_ID"))
            logoutWhen(i) = If(row.IsNull("LOGOUT_WHEN"), DBNull.Value, row("LOGOUT_WHEN"))
            amounts(i) = If(row.IsNull("AMOUNTLAXEIAONLOGIN"), DBNull.Value, row("AMOUNTLAXEIAONLOGIN"))
            kioskIDs(i) = kioskID
            updatedAt(i) = If(row.IsNull("UPDATED_AT"), DateTime.Now, row("UPDATED_AT"))

        Next

        Using cmd As New OracleCommand(sql, conn)

            cmd.Transaction = trans
            cmd.BindByName = True
            cmd.ArrayBindCount = rows.Count

            If isUpdate Then

                cmd.Parameters.Add("LOGIN_WHEN", OracleDbType.TimeStamp).Value = loginWhen
                cmd.Parameters.Add("IS_ACTIVE", OracleDbType.Int16).Value = isActive
                cmd.Parameters.Add("MACHINE_NAME", OracleDbType.Varchar2).Value = machineNames
                cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value = userIDs
                cmd.Parameters.Add("LOGOUT_WHEN", OracleDbType.TimeStamp).Value = logoutWhen
                cmd.Parameters.Add("AMOUNTLAXEIAONLOGIN", OracleDbType.Decimal).Value = amounts
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = updatedAt
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = uuids
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskIDs

            Else

                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = uuids
                cmd.Parameters.Add("LOGIN_WHEN", OracleDbType.TimeStamp).Value = loginWhen
                cmd.Parameters.Add("IS_ACTIVE", OracleDbType.Int16).Value = isActive
                cmd.Parameters.Add("MACHINE_NAME", OracleDbType.Varchar2).Value = machineNames
                cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value = userIDs
                cmd.Parameters.Add("LOGOUT_WHEN", OracleDbType.TimeStamp).Value = logoutWhen
                cmd.Parameters.Add("AMOUNTLAXEIAONLOGIN", OracleDbType.Decimal).Value = amounts
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskIDs
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = updatedAt

            End If

            cmd.ExecuteNonQuery()

        End Using

    End Sub

    Private Sub btnSyncSessions_Click(
    sender As Object,
    e As EventArgs
) Handles btnSyncSessions.Click

        Dim kioskID As String =
            Microsoft.VisualBasic.Interaction.InputBox(
                "Enter KIOSKID:",
                "SESSIONS Synchronization",
                "").Trim()

        If String.IsNullOrWhiteSpace(kioskID) Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim result As DialogResult = MessageBox.Show(
            "YES = Dry Run" & Environment.NewLine &
            "NO = Actual Synchronization" & Environment.NewLine &
            "CANCEL = Abort",
            "SESSIONS Synchronization",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question)

        If result = DialogResult.Cancel Then
            LogProgress("Operation cancelled.")
            Return
        End If

        Dim dryRun As Boolean = (result = DialogResult.Yes)

        Try

            If Not OpenLocalConn() Then
                Throw New Exception("Unable to connect to local database.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Unable to connect to cloud database.")
            End If

            SyncSessions(kioskID, dryRun)

            MessageBox.Show(
                If(dryRun,
                   "SESSIONS dry run completed.",
                   "SESSIONS synchronization completed."),
                "Synchronization",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

        Catch ex As Exception

            MessageBox.Show(
                ex.Message,
                "SESSIONS Synchronization Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        Finally

            CloseLocalConn()
            CloseCloudConn()

        End Try

    End Sub

    Private Sub AddSessionParameters(
    cmd As OracleCommand,
    row As DataRow,
    kioskID As String,
    isUpdate As Boolean
)

        If isUpdate Then

            cmd.Parameters.Add("LOGIN_WHEN", OracleDbType.TimeStamp).Value =
                If(row.IsNull("LOGIN_WHEN"), CType(DBNull.Value, Object), row("LOGIN_WHEN"))

            cmd.Parameters.Add("IS_ACTIVE", OracleDbType.Int16).Value =
                If(row.IsNull("IS_ACTIVE"), CType(DBNull.Value, Object), row("IS_ACTIVE"))

            cmd.Parameters.Add("MACHINE_NAME", OracleDbType.Varchar2).Value =
                If(row.IsNull("MACHINE_NAME"), CType(DBNull.Value, Object), row("MACHINE_NAME"))

            cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value =
                If(row.IsNull("USER_ID"), CType(DBNull.Value, Object), row("USER_ID"))

            cmd.Parameters.Add("LOGOUT_WHEN", OracleDbType.TimeStamp).Value =
                If(row.IsNull("LOGOUT_WHEN"), CType(DBNull.Value, Object), row("LOGOUT_WHEN"))

            cmd.Parameters.Add("AMOUNTLAXEIAONLOGIN", OracleDbType.Decimal).Value =
                If(row.IsNull("AMOUNTLAXEIAONLOGIN"), CType(DBNull.Value, Object), row("AMOUNTLAXEIAONLOGIN"))

            cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value =
                If(row.IsNull("UPDATED_AT"), CType(DateTime.Now, Object), row("UPDATED_AT"))

            cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value =
                Convert.ToString(row("UUID"))

            cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskID

        Else

            cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value =
                Convert.ToString(row("UUID"))

            cmd.Parameters.Add("LOGIN_WHEN", OracleDbType.TimeStamp).Value =
                If(row.IsNull("LOGIN_WHEN"), CType(DBNull.Value, Object), row("LOGIN_WHEN"))

            cmd.Parameters.Add("IS_ACTIVE", OracleDbType.Int16).Value =
                If(row.IsNull("IS_ACTIVE"), CType(DBNull.Value, Object), row("IS_ACTIVE"))

            cmd.Parameters.Add("MACHINE_NAME", OracleDbType.Varchar2).Value =
                If(row.IsNull("MACHINE_NAME"), CType(DBNull.Value, Object), row("MACHINE_NAME"))

            cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value =
                If(row.IsNull("USER_ID"), CType(DBNull.Value, Object), row("USER_ID"))

            cmd.Parameters.Add("LOGOUT_WHEN", OracleDbType.TimeStamp).Value =
                If(row.IsNull("LOGOUT_WHEN"), CType(DBNull.Value, Object), row("LOGOUT_WHEN"))

            cmd.Parameters.Add("AMOUNTLAXEIAONLOGIN", OracleDbType.Decimal).Value =
                If(row.IsNull("AMOUNTLAXEIAONLOGIN"), CType(DBNull.Value, Object), row("AMOUNTLAXEIAONLOGIN"))

            cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskID

            cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value =
                If(row.IsNull("UPDATED_AT"), CType(DateTime.Now, Object), row("UPDATED_AT"))

        End If

    End Sub

    Private Function LoadCloudProductMappings(
    kioskID As String
) As Dictionary(Of String, Decimal)

        Dim result As New Dictionary(Of String, Decimal)(
        StringComparer.OrdinalIgnoreCase
    )

        Using cmd As New OracleCommand("
        SELECT SERNO, UUID
        FROM PRODUCTS
        WHERE KIOSKID = :KIOSKID
          AND UUID IS NOT NULL
    ", CloudConn)

            cmd.BindByName = True
            cmd.CommandTimeout = 600

            cmd.Parameters.Add(
            "KIOSKID",
            OracleDbType.Varchar2
        ).Value = kioskID

            Using reader = cmd.ExecuteReader()

                While reader.Read()

                    Dim uuid = reader("UUID").ToString().Trim()
                    Dim serno = Convert.ToDecimal(reader("SERNO"))

                    If result.ContainsKey(uuid) Then
                        Throw New Exception(
                        "Duplicate cloud product UUID: " & uuid
                    )
                    End If

                    result.Add(uuid, serno)

                End While

            End Using

        End Using

        Return result

    End Function

    Private Function LoadCloudReceiptMappings(
    kioskID As String
) As Dictionary(Of String, Decimal)

        Dim result As New Dictionary(Of String, Decimal)(
        StringComparer.OrdinalIgnoreCase
    )

        Using cmd As New OracleCommand("
        SELECT SERNO, UUID
        FROM RECEIPTS
        WHERE KIOSKID = :KIOSKID
          AND UUID IS NOT NULL
    ", CloudConn)

            cmd.BindByName = True
            cmd.CommandTimeout = 600

            cmd.Parameters.Add(
            "KIOSKID",
            OracleDbType.Varchar2
        ).Value = kioskID

            Using reader = cmd.ExecuteReader()

                While reader.Read()

                    Dim uuid = reader("UUID").ToString().Trim()
                    Dim serno = Convert.ToDecimal(reader("SERNO"))

                    If result.ContainsKey(uuid) Then
                        Throw New Exception(
                        "Duplicate cloud receipt UUID: " & uuid
                    )
                    End If

                    result.Add(uuid, serno)

                End While

            End Using

        End Using

        Return result

    End Function



    Private Sub SyncReceiptsDetBulk(
    kioskID As String,
    cancellationToken As CancellationToken
)

        Const RECEIPT_BATCH_SIZE As Integer = 5000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim localLoadTimer As New Stopwatch()
        Dim productLoadTimer As New Stopwatch()
        Dim cloudReadTimer As New Stopwatch()
        Dim validationTimer As New Stopwatch()

        Dim receiptsProcessed As Long = 0
        Dim receiptsFoundLocally As Long = 0
        Dim receiptsMissingLocally As Long = 0
        Dim receiptsWithoutDetails As Long = 0

        Dim totalDetails As Long = 0

        Dim detailsWithMissingLocalProducts As Long = 0
        Dim detailsWithMismatchedKiosk As Long = 0

        Dim missingCloudProductUUIDs As Long = 0

        Dim lastUUID As String = Nothing

        Try

            LogProgress("========================================")
            LogProgress("RECEIPTS_DET OPTIMIZED BULK DRY RUN")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("MODE: READ ONLY")
            LogProgress("========================================")

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID cannot be empty.")
            End If

            cancellationToken.ThrowIfCancellationRequested()

            If Not OpenLocalConn() Then
                Throw New Exception("Could not open local Oracle connection.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Could not open cloud Oracle connection.")
            End If

            LogProgress("Database connections opened.")

            ' ==========================================
            ' 1. LOAD LOCAL RECEIPTS AND DETAIL COUNTS
            ' ==========================================

            cancellationToken.ThrowIfCancellationRequested()

            localLoadTimer.Start()

            Dim localReceipts As Dictionary(Of String, LocalReceiptBulkInfo) =
            LoadLocalReceiptsBulk(kioskID)

            localLoadTimer.Stop()

            LogProgress(
            "Local receipts loaded: " &
            localReceipts.Count.ToString("N0")
        )

            LogProgress(
            "Local receipt loading seconds: " &
            localLoadTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            ' ==========================================
            ' 2. LOAD PRODUCT UUIDS
            ' ==========================================

            cancellationToken.ThrowIfCancellationRequested()

            productLoadTimer.Start()

            Dim localProductUUIDs As HashSet(Of String) =
            GetLocalProductUUIDs(kioskID)

            Dim cloudProductUUIDs As HashSet(Of String) =
            GetCloudProductUUIDs(kioskID)

            productLoadTimer.Stop()

            LogProgress(
            "Local product UUIDs: " &
            localProductUUIDs.Count.ToString("N0")
        )

            LogProgress(
            "Cloud product UUIDs: " &
            cloudProductUUIDs.Count.ToString("N0")
        )

            For Each productUUID In localProductUUIDs

                If Not cloudProductUUIDs.Contains(productUUID) Then
                    missingCloudProductUUIDs += 1
                End If

            Next

            LogProgress(
            "Product UUIDs missing in cloud: " &
            missingCloudProductUUIDs.ToString("N0")
        )

            LogProgress(
            "Product loading seconds: " &
            productLoadTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            ' ==========================================
            ' 3. PROCESS CLOUD RECEIPTS
            ' ==========================================

            Do

                cancellationToken.ThrowIfCancellationRequested()

                cloudReadTimer.Start()

                Dim cloudReceipts As List(Of CloudReceiptInfo) =
                GetNextCloudReceiptsDetBatch(
                    kioskID,
                    lastUUID,
                    RECEIPT_BATCH_SIZE
                )

                cloudReadTimer.Stop()

                If cloudReceipts.Count = 0 Then
                    Exit Do
                End If

                LogProgress(
                "Cloud batch retrieved: " &
                cloudReceipts.Count.ToString("N0")
            )

                lastUUID =
                cloudReceipts(cloudReceipts.Count - 1).ReceiptUUID

                validationTimer.Start()

                For Each cloudReceipt In cloudReceipts

                    cancellationToken.ThrowIfCancellationRequested()

                    receiptsProcessed += 1

                    Dim localInfo As LocalReceiptBulkInfo = Nothing

                    If Not localReceipts.TryGetValue(
                    cloudReceipt.ReceiptUUID,
                    localInfo
                ) Then

                        receiptsMissingLocally += 1

                        Continue For

                    End If

                    receiptsFoundLocally += 1

                    If localInfo.DetailCount = 0 Then

                        receiptsWithoutDetails += 1

                        Continue For

                    End If

                    totalDetails += localInfo.DetailCount

                    detailsWithMissingLocalProducts +=
                    localInfo.MissingLocalProductCount

                    detailsWithMismatchedKiosk +=
                    localInfo.MismatchedDetailKioskCount

                Next

                validationTimer.Stop()

                LogProgress(
                "Progress: " &
                receiptsProcessed.ToString("N0") &
                " receipts | " &
                totalDetails.ToString("N0") &
                " details"
            )

            Loop

            totalTimer.Stop()

            ' ==========================================
            ' 4. SUMMARY
            ' ==========================================

            LogProgress("")
            LogProgress("========================================")
            LogProgress("OPTIMIZED RECEIPTS_DET DRY RUN SUMMARY")
            LogProgress("========================================")

            LogProgress(
            "Cloud receipts processed: " &
            receiptsProcessed.ToString("N0")
        )

            LogProgress(
            "Matching local receipts: " &
            receiptsFoundLocally.ToString("N0")
        )

            LogProgress(
            "Missing local receipts: " &
            receiptsMissingLocally.ToString("N0")
        )

            LogProgress(
            "Receipts without details: " &
            receiptsWithoutDetails.ToString("N0")
        )

            LogProgress(
            "Total local details: " &
            totalDetails.ToString("N0")
        )

            LogProgress(
            "Details with missing local products: " &
            detailsWithMissingLocalProducts.ToString("N0")
        )

            LogProgress(
            "Details with mismatched KIOSKID: " &
            detailsWithMismatchedKiosk.ToString("N0")
        )

            LogProgress(
            "Local product UUIDs missing in cloud: " &
            missingCloudProductUUIDs.ToString("N0")
        )

            LogProgress("----------------------------------------")

            LogProgress(
            "Local receipt aggregation seconds: " &
            localLoadTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            LogProgress(
            "Product loading seconds: " &
            productLoadTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            LogProgress(
            "Cloud receipt retrieval seconds: " &
            cloudReadTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            LogProgress(
            "In-memory validation seconds: " &
            validationTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            LogProgress("----------------------------------------")

            LogProgress(
            "TOTAL ELAPSED SECONDS: " &
            totalTimer.Elapsed.TotalSeconds.ToString("N2")
        )

            LogProgress("========================================")

        Catch ex As OperationCanceledException

            LogProgress("DRY RUN CANCELLED.")

        Catch ex As Exception

            LogProgress("DRY RUN ERROR: " & ex.ToString())

        Finally

            CloseCloudConn()
            CloseLocalConn()

        End Try

    End Sub

    Private Class ReceiptDetailValidation

        Public Property DetailCount As Long

        Public Property MissingLocalProductCount As Long

        Public Property MissingCloudProductCount As Long

    End Class

    Private Function GetCloudProductUUIDs(
    kioskID As String
) As HashSet(Of String)

        Dim result As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase
        )

        Using cmd As New OracleCommand("
        SELECT UUID
        FROM PRODUCTS
        WHERE KIOSKID = :KIOSKID
          AND UUID IS NOT NULL
    ", CloudConn)

            cmd.BindByName = True

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

            cmd.CommandTimeout = 300

            Using reader = cmd.ExecuteReader()

                While reader.Read()

                    If Not reader.IsDBNull(0) Then
                        result.Add(reader.GetString(0).Trim())
                    End If

                End While

            End Using

        End Using

        Return result

    End Function


    Private Function GetNextCloudReceiptsDetBatch(
    kioskID As String,
    lastUUID As String,
    batchSize As Integer
) As List(Of CloudReceiptInfo)

        Dim result As New List(Of CloudReceiptInfo)

        Dim sql As String

        If String.IsNullOrEmpty(lastUUID) Then

            sql = "
            SELECT SERNO, UUID
            FROM (
                SELECT R.SERNO, R.UUID
                FROM RECEIPTS R
                WHERE R.KIOSKID = :KIOSKID
                  AND R.UUID IS NOT NULL
                  AND NOT EXISTS (
                      SELECT 1
                      FROM RECEIPTS_DET D
                      WHERE D.KIOSKID = R.KIOSKID
                        AND D.RECEIPT_UUID = R.UUID
                  )
                ORDER BY R.UUID
            )
            WHERE ROWNUM <= :BATCHSIZE
        "

        Else

            sql = "
            SELECT SERNO, UUID
            FROM (
                SELECT R.SERNO, R.UUID
                FROM RECEIPTS R
                WHERE R.KIOSKID = :KIOSKID
                  AND R.UUID IS NOT NULL
                  AND R.UUID > :LASTUUID
                  AND NOT EXISTS (
                      SELECT 1
                      FROM RECEIPTS_DET D
                      WHERE D.KIOSKID = R.KIOSKID
                        AND D.RECEIPT_UUID = R.UUID
                  )
                ORDER BY R.UUID
            )
            WHERE ROWNUM <= :BATCHSIZE
        "

        End If

        Using cmd As New OracleCommand(sql, CloudConn)

            cmd.BindByName = True
            cmd.CommandTimeout = 300

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

            If Not String.IsNullOrEmpty(lastUUID) Then

                cmd.Parameters.Add(
                    "LASTUUID",
                    OracleDbType.Varchar2
                ).Value = lastUUID

            End If

            cmd.Parameters.Add(
                "BATCHSIZE",
                OracleDbType.Int32
            ).Value = batchSize

            Using reader = cmd.ExecuteReader()

                While reader.Read()

                    result.Add(
                        New CloudReceiptInfo With {
                            .ReceiptSerNo = Convert.ToDecimal(reader("SERNO")),
                            .ReceiptUUID = reader("UUID").ToString().Trim()
                        }
                    )

                End While

            End Using

        End Using

        Return result

    End Function

    Private Class LocalReceiptBulkInfo

        Public Property ReceiptSerNo As Decimal

        Public Property DetailCount As Long

        Public Property MissingLocalProductCount As Long

        Public Property MismatchedDetailKioskCount As Long

    End Class

    Private Function LoadLocalReceiptsBulk(
    kioskID As String
) As Dictionary(Of String, LocalReceiptBulkInfo)

        Dim result As New Dictionary(Of String, LocalReceiptBulkInfo)(
            StringComparer.OrdinalIgnoreCase
        )

        Const sql As String = "
        SELECT
            R.UUID,
            R.SERNO,

            COUNT(D.RECEIPT_SERNO) AS DETAIL_COUNT,

            NVL(
                SUM(
                    CASE
                        WHEN D.RECEIPT_SERNO IS NOT NULL
                         AND P.SERNO IS NULL
                        THEN 1
                        ELSE 0
                    END
                ), 0
            ) AS MISSING_PRODUCT_COUNT,

            NVL(
                SUM(
                    CASE
                        WHEN D.KIOSKID IS NOT NULL
                         AND D.KIOSKID <> R.KIOSKID
                        THEN 1
                        ELSE 0
                    END
                ), 0
            ) AS MISMATCHED_KIOSK_COUNT

        FROM RECEIPTS R

        LEFT JOIN RECEIPTS_DET D
            ON D.RECEIPT_SERNO = R.SERNO

        LEFT JOIN PRODUCTS P
            ON P.SERNO = D.PRODUCT_SERNO
           AND P.KIOSKID = R.KIOSKID
           AND P.UUID IS NOT NULL

        WHERE R.KIOSKID = :KIOSKID
          AND R.UUID IS NOT NULL

        GROUP BY
            R.UUID,
            R.SERNO
    "

        Using cmd As New OracleCommand(sql, LocalConn)

            cmd.BindByName = True
            cmd.CommandTimeout = 600

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

            Using reader = cmd.ExecuteReader()

                While reader.Read()

                    Dim uuid As String =
                        reader("UUID").ToString().Trim()

                    Dim info As New LocalReceiptBulkInfo With {
                        .ReceiptSerNo = Convert.ToDecimal(reader("SERNO")),
                        .DetailCount = Convert.ToInt64(reader("DETAIL_COUNT")),
                        .MissingLocalProductCount = Convert.ToInt64(reader("MISSING_PRODUCT_COUNT")),
                        .MismatchedDetailKioskCount = Convert.ToInt64(reader("MISMATCHED_KIOSK_COUNT"))
                    }

                    If result.ContainsKey(uuid) Then

                        Throw New Exception(
                            "Duplicate local receipt UUID: " & uuid
                        )

                    End If

                    result.Add(uuid, info)

                End While

            End Using

        End Using

        Return result

    End Function

    Private Function GetLocalProductUUIDs(
    kioskID As String
) As HashSet(Of String)

        Dim result As New HashSet(Of String)(
            StringComparer.OrdinalIgnoreCase
        )

        Using cmd As New OracleCommand("
        SELECT UUID
        FROM PRODUCTS
        WHERE KIOSKID = :KIOSKID
          AND UUID IS NOT NULL
    ", LocalConn)

            cmd.BindByName = True
            cmd.CommandTimeout = 300

            cmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskID

            Using reader = cmd.ExecuteReader()

                While reader.Read()

                    result.Add(reader.GetString(0).Trim())

                End While

            End Using

        End Using

        Return result

    End Function

    Private Sub SyncReceiptsDetActual(
    kioskID As String,
    cancellationToken As CancellationToken
)

        Const RECEIPT_GROUP_SIZE As Integer = 500
        Const DETAIL_BATCH_SIZE As Integer = 5000

        Dim totalTimer As Stopwatch = Stopwatch.StartNew()

        Dim receiptsUploaded As Long = 0
        Dim receiptsSkipped As Long = 0
        Dim detailsUploaded As Long = 0
        Dim receiptErrors As Long = 0

        Dim lastUUID As String = Nothing

        Try

            LogProgress("========================================")
            LogProgress("RECEIPTS_DET ACTUAL MIGRATION")
            LogProgress("KIOSKID: " & kioskID)
            LogProgress("MODE: ACTUAL UPLOAD")
            LogProgress("========================================")

            If String.IsNullOrWhiteSpace(kioskID) Then
                Throw New Exception("KIOSKID cannot be empty.")
            End If

            cancellationToken.ThrowIfCancellationRequested()

            If Not OpenLocalConn() Then
                Throw New Exception("Cannot open local connection.")
            End If

            If Not OpenCloudConn() Then
                Throw New Exception("Cannot open cloud connection.")
            End If

            ' Prepare local schema.
            LogProgress("Preparing local RECEIPTS_DET schema...")

            PrepareLocalReceiptsDetSchema()

            cancellationToken.ThrowIfCancellationRequested()

            ' Load mappings.
            LogProgress("Loading local receipt mappings...")

            Dim localReceipts =
                LoadLocalReceiptsBulk(kioskID)

            LogProgress("Local receipts loaded: " &
                        localReceipts.Count.ToString("N0"))

            LogProgress("Loading cloud receipt mappings...")

            Dim cloudReceipts =
                LoadCloudReceiptMappings(kioskID)

            LogProgress("Cloud receipts loaded: " &
                        cloudReceipts.Count.ToString("N0"))

            LogProgress("Loading cloud product mappings...")

            Dim cloudProducts =
                LoadCloudProductMappings(kioskID)

            LogProgress("Cloud products loaded: " &
                        cloudProducts.Count.ToString("N0"))

            ' Start pagination.
            Do

                cancellationToken.ThrowIfCancellationRequested()

                Dim cloudBatch =
                    GetNextCloudReceiptsDetBatch(
                        kioskID,
                        lastUUID,
                        RECEIPT_GROUP_SIZE
                    )

                If cloudBatch.Count = 0 Then
                    Exit Do
                End If

                lastUUID =
                    cloudBatch(cloudBatch.Count - 1).ReceiptUUID

                Dim group As New List(Of CloudReceiptInfo)

                For Each receipt In cloudBatch

                    If Not localReceipts.ContainsKey(receipt.ReceiptUUID) Then

                        Throw New Exception(
                            "Local receipt missing: " &
                            receipt.ReceiptUUID
                        )

                    End If

                    If Not cloudReceipts.ContainsKey(receipt.ReceiptUUID) Then

                        Throw New Exception(
                            "Cloud receipt mapping missing: " &
                            receipt.ReceiptUUID
                        )

                    End If

                    group.Add(receipt)

                Next

                Try

                    Dim uploaded As Long =
                        UploadReceiptsDetGroup(
                            kioskID,
                            group,
                            localReceipts,
                            cloudReceipts,
                            cloudProducts,
                            DETAIL_BATCH_SIZE,
                            cancellationToken
                        )

                    detailsUploaded += uploaded
                    receiptsUploaded += group.Count

                Catch ex As OperationCanceledException

                    Throw

                Catch ex As Exception

                    receiptErrors += group.Count

                    LogProgress(
                        "GROUP ERROR. First receipt UUID: " &
                        group(0).ReceiptUUID &
                        " | " & ex.Message
                    )

                    Throw

                End Try

                LogProgress(
                    "Progress: " &
                    receiptsUploaded.ToString("N0") &
                    " receipts uploaded | " &
                    detailsUploaded.ToString("N0") &
                    " details uploaded"
                )

            Loop

            totalTimer.Stop()

            LogProgress("========================================")
            LogProgress("RECEIPTS_DET MIGRATION SUMMARY")
            LogProgress("========================================")

            LogProgress("Receipts uploaded: " &
                        receiptsUploaded.ToString("N0"))

            LogProgress("Receipts skipped: " &
                        receiptsSkipped.ToString("N0"))

            LogProgress("Details uploaded: " &
                        detailsUploaded.ToString("N0"))

            LogProgress("Group errors: " &
                        receiptErrors.ToString("N0"))

            LogProgress("Elapsed seconds: " &
                        totalTimer.Elapsed.TotalSeconds.ToString("N2"))

            LogProgress("========================================")

        Catch ex As OperationCanceledException

            LogProgress("MIGRATION CANCELLED.")

        Catch ex As Exception

            LogProgress("MIGRATION ERROR: " & ex.ToString())

        Finally

            CloseCloudConn()
            CloseLocalConn()

        End Try

    End Sub

    Private Function UploadReceiptsDetGroup(
    kioskID As String,
    receipts As List(Of CloudReceiptInfo),
    localReceipts As Dictionary(Of String, LocalReceiptBulkInfo),
    cloudReceipts As Dictionary(Of String, Decimal),
    cloudProducts As Dictionary(Of String, Decimal),
    detailBatchSize As Integer,
    cancellationToken As CancellationToken
) As Long

        Dim receiptSerNos As New List(Of Decimal)

        Dim expectedCounts As New Dictionary(Of String, Long)(
            StringComparer.OrdinalIgnoreCase
        )

        For Each receipt In receipts

            Dim localInfo = localReceipts(receipt.ReceiptUUID)

            receiptSerNos.Add(localInfo.ReceiptSerNo)

            expectedCounts.Add(
                receipt.ReceiptUUID,
                localInfo.DetailCount
            )

            If localInfo.DetailCount = 0 Then
                Throw New Exception(
                    "Receipt has no details: " & receipt.ReceiptUUID
                )
            End If

            If localInfo.MissingLocalProductCount > 0 Then
                Throw New Exception(
                    "Missing local products for receipt: " &
                    receipt.ReceiptUUID
                )
            End If

            If localInfo.MismatchedDetailKioskCount > 0 Then
                Throw New Exception(
                    "Detail KIOSKID mismatch: " & receipt.ReceiptUUID
                )
            End If

        Next

        cancellationToken.ThrowIfCancellationRequested()

        ' Prepare local details.
        Dim localTx As OracleTransaction = LocalConn.BeginTransaction()

        Try

            Dim parameters As New List(Of String)

            Using cmd As New OracleCommand()

                cmd.Connection = LocalConn
                cmd.Transaction = localTx
                cmd.BindByName = True
                cmd.CommandTimeout = 600

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                For i As Integer = 0 To receiptSerNos.Count - 1

                    Dim parameterName = "S" & i

                    parameters.Add(":" & parameterName)

                    cmd.Parameters.Add(
                        parameterName,
                        OracleDbType.Decimal
                    ).Value = receiptSerNos(i)

                Next

                cmd.CommandText = "
                UPDATE RECEIPTS_DET D
                SET
                    RECEIPT_UUID = (
                        SELECT R.UUID
                        FROM RECEIPTS R
                        WHERE R.SERNO = D.RECEIPT_SERNO
                          AND R.KIOSKID = :KIOSKID
                    ),
                    PRODUCT_UUID = (
                        SELECT P.UUID
                        FROM PRODUCTS P
                        WHERE P.SERNO = D.PRODUCT_SERNO
                          AND P.KIOSKID = :KIOSKID
                    ),
                    KIOSKID = :KIOSKID,
                    UUID = NVL(D.UUID, RAWTOHEX(SYS_GUID())),
                    UPDATED_AT = NVL(D.UPDATED_AT, SYSTIMESTAMP)
                WHERE D.RECEIPT_SERNO IN (
                    " & String.Join(",", parameters) & "
                )
                  AND (D.KIOSKID IS NULL OR D.KIOSKID = :KIOSKID)
                  AND EXISTS (
                      SELECT 1
                      FROM PRODUCTS P
                      WHERE P.SERNO = D.PRODUCT_SERNO
                        AND P.KIOSKID = :KIOSKID
                        AND P.UUID IS NOT NULL
                  )
            "

                cmd.ExecuteNonQuery()

            End Using

            localTx.Commit()

        Catch

            Try
                localTx.Rollback()
            Catch
            End Try

            Throw

        Finally

            localTx.Dispose()

        End Try

        cancellationToken.ThrowIfCancellationRequested()

        ' Retrieve prepared local details.
        Dim rows As New List(Of Object())()

        For offset As Integer = 0 To receiptSerNos.Count - 1 Step 900

            cancellationToken.ThrowIfCancellationRequested()

            Dim currentSerNos =
                receiptSerNos.Skip(offset).Take(900).ToList()

            Dim parameters As New List(Of String)

            Using cmd As New OracleCommand()

                cmd.Connection = LocalConn
                cmd.BindByName = True
                cmd.CommandTimeout = 600

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                For i As Integer = 0 To currentSerNos.Count - 1

                    Dim parameterName = "S" & i

                    parameters.Add(":" & parameterName)

                    cmd.Parameters.Add(
                        parameterName,
                        OracleDbType.Decimal
                    ).Value = currentSerNos(i)

                Next

                cmd.CommandText = "
                SELECT
                    D.RECEIPT_SERNO,
                    D.PRODUCT_SERNO,
                    D.QUANTITY,
                    D.CREATED_ON,
                    D.AMOUNT,
                    D.VAT,
                    D.K_BARCODE,
                    D.K_ITEM_CODE,
                    D.K_ISSUE_NUMBER,
                    D.K_DELIVERY_DATE,
                    D.K_ITEM_NAME,
                    D.RECEIPT_UUID,
                    D.PRODUCT_UUID,
                    D.KIOSKID,
                    D.UPDATED_AT,
                    D.UUID
                FROM RECEIPTS_DET D
                WHERE D.RECEIPT_SERNO IN (
                    " & String.Join(",", parameters) & "
                )
                  AND D.KIOSKID = :KIOSKID
                ORDER BY D.RECEIPT_SERNO, D.UUID
            "

                Using reader = cmd.ExecuteReader()

                    While reader.Read()

                        Dim receiptUUID =
                            reader("RECEIPT_UUID").ToString().Trim()

                        Dim productUUID =
                            reader("PRODUCT_UUID").ToString().Trim()

                        If Not cloudReceipts.ContainsKey(receiptUUID) Then
                            Throw New Exception(
                                "Cloud receipt UUID mapping missing: " &
                                receiptUUID
                            )
                        End If

                        If Not cloudProducts.ContainsKey(productUUID) Then
                            Throw New Exception(
                                "Cloud product UUID mapping missing: " &
                                productUUID
                            )
                        End If

                        Dim row(15) As Object

                        ' Cloud receipt SERNO.
                        row(0) = cloudReceipts(receiptUUID)

                        ' Cloud product SERNO.
                        row(1) = cloudProducts(productUUID)

                        For i As Integer = 2 To 10

                            row(i) =
                                If(reader.IsDBNull(i),
                                   DBNull.Value,
                                   reader.GetValue(i))

                        Next

                        row(11) = receiptUUID
                        row(12) = productUUID
                        row(13) = kioskID

                        row(14) =
                            If(reader.IsDBNull(14),
                               DBNull.Value,
                               reader.GetValue(14))

                        row(15) = reader("UUID").ToString().Trim()

                        rows.Add(row)

                    End While

                End Using

            End Using

        Next

        ' Verify local detail count before cloud upload.
        Dim expectedTotal As Long =
            expectedCounts.Values.Sum()

        If rows.Count <> expectedTotal Then

            Throw New Exception(
                "Local detail count mismatch. Expected: " &
                expectedTotal.ToString("N0") &
                ", retrieved: " &
                rows.Count.ToString("N0")
            )

        End If

        ' Check that every receipt has its expected detail count.
        Dim actualCounts As New Dictionary(Of String, Long)(
            StringComparer.OrdinalIgnoreCase
        )

        For Each row In rows

            Dim uuid = CStr(row(11))

            If Not actualCounts.ContainsKey(uuid) Then
                actualCounts.Add(uuid, 0)
            End If

            actualCounts(uuid) += 1

        Next

        For Each item In expectedCounts

            If Not actualCounts.ContainsKey(item.Key) OrElse
               actualCounts(item.Key) <> item.Value Then

                Throw New Exception(
                    "Detail count mismatch for receipt: " & item.Key
                )

            End If

        Next

        cancellationToken.ThrowIfCancellationRequested()

        ' Upload entire receipt group in one cloud transaction.
        Dim cloudTx As OracleTransaction = CloudConn.BeginTransaction()

        Try

            For offset As Integer = 0 To rows.Count - 1 Step detailBatchSize

                cancellationToken.ThrowIfCancellationRequested()

                Dim batch As List(Of Object()) =
                    rows.Skip(offset).
                    Take(detailBatchSize).
                    ToList()

                InsertReceiptsDetBatch(batch, cloudTx)

            Next

            ' Verify the records before committing.
            ' The cloud transaction can still be rolled back here.

            Dim cloudCounts As New Dictionary(Of String, Long)(
                StringComparer.OrdinalIgnoreCase
            )

            Dim uuidParameters As New List(Of String)

            Using cmd As New OracleCommand()

                cmd.Connection = CloudConn
                cmd.Transaction = cloudTx
                cmd.BindByName = True
                cmd.CommandTimeout = 600

                cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2
                ).Value = kioskID

                For i As Integer = 0 To receipts.Count - 1

                    Dim parameterName = "U" & i

                    uuidParameters.Add(":" & parameterName)

                    cmd.Parameters.Add(
                        parameterName,
                        OracleDbType.Varchar2
                    ).Value = receipts(i).ReceiptUUID

                Next

                cmd.CommandText = "
                SELECT RECEIPT_UUID, COUNT(*) AS DETAIL_COUNT
                FROM RECEIPTS_DET
                WHERE KIOSKID = :KIOSKID
                  AND RECEIPT_UUID IN (
                      " & String.Join(",", uuidParameters) & "
                  )
                GROUP BY RECEIPT_UUID
            "

                Using reader = cmd.ExecuteReader()

                    While reader.Read()

                        cloudCounts.Add(
                            reader("RECEIPT_UUID").ToString().Trim(),
                            Convert.ToInt64(reader("DETAIL_COUNT"))
                        )

                    End While

                End Using

            End Using

            For Each item In expectedCounts

                If Not cloudCounts.ContainsKey(item.Key) OrElse
                   cloudCounts(item.Key) <> item.Value Then

                    Throw New Exception(
                        "Cloud verification failed for receipt: " &
                        item.Key
                    )

                End If

            Next

            cancellationToken.ThrowIfCancellationRequested()

            cloudTx.Commit()

        Catch

            Try
                cloudTx.Rollback()
            Catch
            End Try

            Throw

        Finally

            cloudTx.Dispose()

        End Try

        Return rows.Count

    End Function


    Private Sub PrepareLocalReceiptsDetSchema()

        Dim columns As New Dictionary(Of String, String) From {
            {"RECEIPT_UUID", "VARCHAR2(32)"},
            {"PRODUCT_UUID", "VARCHAR2(32)"},
            {"KIOSKID", "VARCHAR2(32)"},
            {"UPDATED_AT", "TIMESTAMP(6)"},
            {"UUID", "VARCHAR2(32)"}
        }

        For Each item In columns

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM USER_TAB_COLUMNS
            WHERE TABLE_NAME = 'RECEIPTS_DET'
              AND COLUMN_NAME = :COLUMN_NAME
        ", LocalConn)

                cmd.BindByName = True
                cmd.Parameters.Add(
                    "COLUMN_NAME",
                    OracleDbType.Varchar2
                ).Value = item.Key

                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then

                    Using alterCmd As New OracleCommand(
                        "ALTER TABLE RECEIPTS_DET ADD (" &
                        item.Key & " " & item.Value & ")",
                        LocalConn
                    )
                        alterCmd.ExecuteNonQuery()
                    End Using

                End If

            End Using

        Next

        ' Create indexes if missing.

        Dim indexes As New Dictionary(Of String, String) From {
            {
                "UK_RECEIPTS_DET_UUID",
                "CREATE UNIQUE INDEX UK_RECEIPTS_DET_UUID " &
                "ON RECEIPTS_DET(UUID)"
            },
            {
                "IDX_RECEIPTSDET_KIOSK_RECEIPT",
                "CREATE INDEX IDX_RECEIPTSDET_KIOSK_RECEIPT " &
                "ON RECEIPTS_DET(KIOSKID, RECEIPT_UUID)"
            },
            {
                "IDX_RECEIPTSDET_RECEIPT_SERNO",
                "CREATE INDEX IDX_RECEIPTSDET_RECEIPT_SERNO " &
                "ON RECEIPTS_DET(RECEIPT_SERNO)"
            }
        }

        For Each item In indexes

            Using cmd As New OracleCommand("
            SELECT COUNT(*)
            FROM USER_INDEXES
            WHERE INDEX_NAME = :INDEX_NAME
        ", LocalConn)

                cmd.BindByName = True

                cmd.Parameters.Add(
                    "INDEX_NAME",
                    OracleDbType.Varchar2
                ).Value = item.Key

                If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then

                    Using createCmd As New OracleCommand(
                        item.Value,
                        LocalConn
                    )
                        createCmd.CommandTimeout = 300
                        createCmd.ExecuteNonQuery()
                    End Using

                End If

            End Using

        Next

    End Sub

End Class
