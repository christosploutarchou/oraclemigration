Imports System.Data.SQLite
Imports System.Web.UI.WebControls
Imports Microsoft.VisualBasic.ApplicationServices
Imports Oracle.ManagedDataAccess.Client
Imports Oracle.ManagedDataAccess.Types

Module SqliteModule

    Public SqlLite As Boolean = False
    Public kioskId As String = ""
    Public ReadOnly SQLiteWriteLock As New Object()

    Public Function SqlLiteEnabled() As Boolean
        Const FILE_NAME As String = "C:\sqlite.txt"

        If Not IO.File.Exists(FILE_NAME) Then
            Return False
        Else
            Try
                Using reader As New IO.StreamReader(FILE_NAME)
                    ' Read the first non-empty line and trim spaces
                    Dim line As String
                    Do
                        line = reader.ReadLine()
                        If line Is Nothing Then Exit Do
                        line = line.Trim()
                    Loop While String.IsNullOrEmpty(line)

                    kioskId = If(String.IsNullOrEmpty(line), String.Empty, line)
                    Using conn As New SQLiteConnection("Data Source=kiosk.db")
                        conn.Open()
                        Dim sql As String = "
                                CREATE TABLE IF NOT EXISTS KIOSK (
                                                        KIOSKID TEXT PRIMARY KEY,
                                                        DESCRIPTION TEXT
                                                    );

                                INSERT INTO KIOSK (KIOSKID) VALUES (@KIOSKID)
                                ON CONFLICT(KIOSKID)
                                DO UPDATE SET
                                KIOSKID = excluded.KIOSKID                                    
                                "

                        Using cmd As New SQLiteCommand(sql, conn)
                            cmd.Parameters.AddWithValue("@KIOSKID", If(kioskId, DBNull.Value))
                            cmd.ExecuteNonQuery()
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                MessageBox.Show("Error reading kioskid: " + ex.Message, ERROR_MSG, MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return String.Empty
            End Try
            Return True
        End If
    End Function

    Public Sub SyncBoxBarcodes()
        Dim WhoAmi As String = "SyncBoxBarcodes"
        Const sql As String =
                            "
                            SELECT
                                BARCODE,
                                PRODUCT_UUID,
                                PRODUCT_SERNO,
                                KIOSKID,
                                UPDATED_AT
                            FROM BOXBARCODES
                            WHERE KIOSKID = :KIOSKID
                            "

        Using oraCmd As New OracleCommand(sql, conn)
            oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
            Using dr As OracleDataReader = ExecuteOracleReader(oraCmd)
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    While dr.Read()
                        Const upsertSql As String =
                                                    "
                                                    INSERT INTO BOXBARCODES
                                                    (
                                                        BARCODE,
                                                        PRODUCT_UUID,
                                                        PRODUCT_SERNO,
                                                        KIOSKID,
                                                        UPDATED_AT,
                                                        SYNC_STATUS
                                                    )
                                                    VALUES
                                                    (
                                                        @BARCODE,
                                                        @PRODUCT_UUID,
                                                        @PRODUCT_SERNO,
                                                        @KIOSKID,
                                                        @UPDATED_AT,
                                                        0
                                                    )

                                                    ON CONFLICT(BARCODE,PRODUCT_UUID,KIOSKID)

                                                    DO UPDATE SET

                                                        PRODUCT_SERNO=excluded.PRODUCT_SERNO,
                                                        UPDATED_AT=excluded.UPDATED_AT
                                                    "

                        Using cmd As New SQLiteCommand(upsertSql, sqliteConn)
                            cmd.Parameters.AddWithValue("@BARCODE", dr("BARCODE").ToString())
                            cmd.Parameters.AddWithValue("@PRODUCT_UUID", dr("PRODUCT_UUID").ToString())
                            If IsDBNull(dr("PRODUCT_SERNO")) Then
                                cmd.Parameters.AddWithValue("@PRODUCT_SERNO", DBNull.Value)
                            Else
                                cmd.Parameters.AddWithValue("@PRODUCT_SERNO", Convert.ToInt32(dr("PRODUCT_SERNO")))
                            End If
                            cmd.Parameters.AddWithValue("@KIOSKID", dr("KIOSKID").ToString())
                            cmd.Parameters.AddWithValue("@UPDATED_AT", Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss.fff"))
                            Try
                                ExecuteSQLiteNonQuery(cmd)
                            Catch ex As Exception
                                CreateExceptionFile(WhoAmi + " " + ex.Message, sql)
                            End Try
                        End Using
                    End While
                End Using
            End Using
        End Using
    End Sub

    'Public Sub CreateProductUpdatesTable()
    '    Const sql As String =
    '                        "
    '                            CREATE TABLE IF NOT EXISTS PRODUCT_UPDATES
    '                            (
    '                                PRODUCT_UUID       TEXT    NOT NULL,
    '                                KIOSKID            TEXT    NOT NULL,

    '                                DESCRIPTION        TEXT,
    '                                BUY_AMT            REAL,
    '                                BUY_AMT_NO_VAT     REAL,
    '                                SELL_AMT           REAL,

    '                                CATEGORY_ID        TEXT,
    '                                VATTYPE_ID         TEXT,
    '                                SUPPLIER_ID        TEXT,

    '                                AVAIL_QUANTITY     INTEGER,
    '                                MIN_QUANTITY       INTEGER,
    '                                ALERT_ON_MIN       INTEGER,
    '                                ALERT_ON_EXPIRY    INTEGER,

    '                                EXPIRY_DATE        TEXT,
    '                                ALERT_DATE         TEXT,
    '                                NOTES              TEXT,

    '                                STOCK_QUANTITY     INTEGER,

    '                                AMT_PROFIT         REAL,
    '                                PROFIT_PERCENT     REAL,

    '                                OFFER              INTEGER,
    '                                OFFER_TYPE         INTEGER,
    '                                OFFER_X            INTEGER,
    '                                OFFER_Y            INTEGER,
    '                                OFFER_DISC         REAL,
    '                                OFFER_AT           INTEGER,

    '                                LASTMODIFIEDBY     TEXT,
    '                                LASTMODIFIEDSCREEN INTEGER,

    '                                ISBOX              INTEGER,
    '                                BOX_QNT            INTEGER,

    '                                OFFERFROMDATE      TEXT,
    '                                OFFERTODATE        TEXT,

    '                                SYNC_STATUS        INTEGER DEFAULT 1,
    '                                CREATED_ON         TEXT DEFAULT CURRENT_TIMESTAMP,

    '                                BATCHID            TEXT,
    '                                MACHINE            TEXT
    '                            );
    '                        "

    '    Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
    '        sqliteConn.Open()
    '        Using cmd As New SQLiteCommand(sql, sqliteConn)
    '            cmd.ExecuteNonQuery()
    '        End Using
    '    End Using
    'End Sub


    Public Sub CreateInvoicesDetDeletionsTable()
        Const sql As String =
                            "
                                CREATE TABLE IF NOT EXISTS INVOICES_DET_DELETIONS
                                (
                                    DETAIL_UUID TEXT NOT NULL,
                                    INV_UUID TEXT NOT NULL,
                                    KIOSKID TEXT NOT NULL,
                                    SYNC_STATUS INTEGER DEFAULT 1,
                                    CREATED_ON TEXT DEFAULT CURRENT_TIMESTAMP,
                                    MACHINE TEXT
                                );
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub CreateBoxBarcodesTable()
        Const sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS BOXBARCODES
                            (
                                BARCODE TEXT NOT NULL,
                                PRODUCT_UUID TEXT,
                                PRODUCT_SERNO INTEGER,
                                KIOSKID TEXT NOT NULL,
                                UPDATED_AT TEXT,
                                SYNC_STATUS INTEGER DEFAULT 0,

                                PRIMARY KEY (BARCODE, PRODUCT_UUID, KIOSKID)
                            );
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using

            Using cmd As New SQLiteCommand(
            "CREATE INDEX IF NOT EXISTS IDX_BOXBARCODES_PRODUCTUUID ON BOXBARCODES(PRODUCT_UUID)", sqliteConn)
                cmd.ExecuteNonQuery()
            End Using

            Using cmd As New SQLiteCommand("CREATE INDEX IF NOT EXISTS IDX_BOXBARCODES_UPDATED ON BOXBARCODES(UPDATED_AT)", sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub CreateInvoiceProductUpdatesTable()
        Const sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS INVOICE_PRODUCT_UPDATES
                            (
                                PRODUCT_UUID TEXT NOT NULL,
                                KIOSKID TEXT NOT NULL,

                                DESCRIPTION TEXT,
                                BUY_AMT_NO_VAT REAL,
                                SELL_AMT REAL,
                                QUANTITY INTEGER,
                                PROFIT_PERCENT REAL,

                                SYNC_STATUS INTEGER DEFAULT 1,
                                CREATED_ON TEXT DEFAULT CURRENT_TIMESTAMP,
                                BATCHID TEXT,
                                MACHINE TEXT
                            );
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub


    Public Sub CreateOfflineSalesTable()
        Const sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS OFFLINE_SALES
                            (                               
                                PRODUCT_UUID TEXT,
                                KIOSKID TEXT NOT NULL,
                                QUANTITY INTEGER,
                                BATCHID TEXT,
                                SYNC_STATUS INTEGER DEFAULT 0,
                                CREATED_ON TEXT DEFAULT CURRENT_TIMESTAMP,
                                MACHINE TEXT
                            );
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using

            Using cmd As New SQLiteCommand(
            "CREATE INDEX IF NOT EXISTS IDX_OFFLINE_SALES_SYNCSTATUS ON OFFLINE_SALES(SYNC_STATUS,KIOSKID)", sqliteConn)
                cmd.ExecuteNonQuery()
            End Using

        End Using
    End Sub

    Public Sub CreateInvoicesTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS INVOICES
                            (
                                UUID TEXT PRIMARY KEY,
                                SERNO INTEGER,
                                I_NUMBER TEXT,
                                SUPPLIER_ID TEXT,
                                TOTAL_AMT REAL,
                                INV_DATE TEXT,
                                CLOSED INTEGER,
                                EXTRA_DISC REAL DEFAULT 0,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                                FOREIGN KEY(SUPPLIER_ID) REFERENCES SUPPLIERS(UUID),
                                FOREIGN KEY(KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );
                            CREATE INDEX IF NOT EXISTS IDX_INVOICES_SYNC ON INVOICES(SYNC_STATUS,KIOSKID);
                            CREATE INDEX IF NOT EXISTS IDX_INVOICES_UPDATED ON INVOICES(KIOSKID,UPDATED_AT);
                            CREATE INDEX IF NOT EXISTS IDX_INVOICES_SUPPLIER ON INVOICES(SUPPLIER_ID);
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub CreateInvoicesDetTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS INVOICES_DET
                            (
                                UUID TEXT PRIMARY KEY,
                                SERNO INTEGER,
                                INV_SERNO INTEGER,
                                INV_UUID TEXT,
                                INV_PR_SERNO INTEGER,
                                PRODUCT_UUID TEXT,
                                INV_PR_QNT INTEGER,
                                INV_PR_DESCR TEXT,
                                INV_PR_CUR_QNT INTEGER,
                                INV_PR_DISC REAL,
                                INV_PR_BUY_AMT REAL,
                                INV_PR_SELL_AMT REAL,
                                INV_PR_PROFIT REAL,
                                EXTRA_DISC REAL,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                                FOREIGN KEY(INV_UUID) REFERENCES INVOICES(UUID),
                                FOREIGN KEY(PRODUCT_UUID) REFERENCES PRODUCTS(UUID),
                                FOREIGN KEY(KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );

                            CREATE INDEX IF NOT EXISTS IDX_INVDET_SYNC ON INVOICES_DET(SYNC_STATUS,KIOSKID);
                            CREATE INDEX IF NOT EXISTS IDX_INVDET_UPDATED ON INVOICES_DET(KIOSKID,UPDATED_AT);
                            CREATE INDEX IF NOT EXISTS IDX_INVDET_INV_UUID ON INVOICES_DET(INV_UUID);
                            CREATE INDEX IF NOT EXISTS IDX_INVDET_PRODUCT_UUID ON INVOICES_DET(PRODUCT_UUID);
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateZReportTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS Z_REPORT
                            (
                                Z_UUID TEXT PRIMARY KEY,
                                Z_DATE TEXT,
                                Z_SEQ INTEGER,
                                TOTAL_RECEIPTS INTEGER,
                                TOTAL_AMOUNT0 REAL,
                                TOTAL_AMOUNT3 REAL,
                                TOTAL_AMOUNT5 REAL,
                                TOTAL_AMOUNT19 REAL,
                                TOTAL_AMOUNT REAL,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                                FOREIGN KEY(KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );
                            CREATE INDEX IF NOT EXISTS IDX_Z_REPORT_SYNC ON Z_REPORT(SYNC_STATUS,KIOSKID);
                            CREATE INDEX IF NOT EXISTS IDX_Z_REPORT_UPDATED ON Z_REPORT(KIOSKID,UPDATED_AT);
                            CREATE UNIQUE INDEX IF NOT EXISTS IDX_Z_REPORT_KIOSK_DATE ON Z_REPORT(KIOSKID, Z_DATE);
                            "
        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateXReportTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS X_REPORT
                            (
                                UUID TEXT PRIMARY KEY,
                                USER_ID TEXT,
                                FROM_DATE TEXT,
                                TO_DATE TEXT,
                                TOTAL_RECEIPTS INTEGER,
                                TOTAL_AMT REAL,
                                TOTAL5PERCENT REAL,
                                TOTAL19PERCENT REAL,
                                TOTAL0PERCENT REAL,
                                TOTAL3PERCENT REAL,
                                INITIAL_AMT REAL,
                                FINAL_AMT REAL,
                                PAYMENTS REAL,
                                CREATED_ON TEXT,
                                AMOUNT_LAXEIA REAL,
                                INITIALAMTLAXEIA REAL,
                                AMOUNTVISA REAL,
                                FINALAMTLAXEIA REAL,
                                DESCRIPTION TEXT,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
         
                                FOREIGN KEY(USER_ID) REFERENCES USERS(UUID),
                                FOREIGN KEY(KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );

                            CREATE INDEX IF NOT EXISTS IDX_XREPORT_SYNC ON X_REPORT(SYNC_STATUS,KIOSKID);
                            CREATE INDEX IF NOT EXISTS IDX_XREPORT_UPDATED ON X_REPORT(KIOSKID,UPDATED_AT);
                            CREATE INDEX IF NOT EXISTS IDX_XREPORT_USER ON X_REPORT(USER_ID);
                            "
        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateReceiptsDetTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS RECEIPTS_DET
                            (
                                UUID TEXT PRIMARY KEY,
                                RECEIPT_SERNO INTEGER,
                                PRODUCT_SERNO INTEGER,
                                RECEIPT_UUID TEXT,
                                PRODUCT_UUID TEXT,
                                QUANTITY INTEGER,
                                CREATED_ON TEXT,
                                AMOUNT REAL,
                                VAT INTEGER,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT,
                                SYNC_STATUS INTEGER DEFAULT 0
                            );

                            CREATE INDEX IF NOT EXISTS IDX_RECDET_RECEIPT ON RECEIPTS_DET(RECEIPT_UUID);
                            CREATE INDEX IF NOT EXISTS IDX_RECDET_PRODUCT ON RECEIPTS_DET(PRODUCT_UUID);
                            CREATE INDEX IF NOT EXISTS IDX_RECDET_SYNC ON RECEIPTS_DET(SYNC_STATUS,KIOSKID);
                            CREATE INDEX IF NOT EXISTS IDX_RECDET_UPDATED ON RECEIPTS_DET(KIOSKID,UPDATED_AT);
                            CREATE INDEX IF NOT EXISTS IDX_RECEIPTSDET_KIOSK_DATE ON RECEIPTS_DET(KIOSKID, CREATED_ON);
                            CREATE INDEX IF NOT EXISTS IDX_RECEIPTS_REPORT ON RECEIPTS (KIOSKID, CREATED_ON, TOTAL_VAT5, TOTAL_VAT19, TOTAL_VAT0,TOTAL_VAT3);
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreatePaymentsTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS PAYMENTS
                            (
                                UUID TEXT PRIMARY KEY,
                                CREATED_BY TEXT,
                                CREATED_ON TEXT,
                                AMOUNT REAL,
                                VAT TEXT,
                                AMOUNTVAT REAL,
                                INV_NUMBER TEXT,
                                SUPPLIER_ID TEXT,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS INTEGER NOT NULL DEFAULT 0,

                                FOREIGN KEY (CREATED_BY) REFERENCES USERS(UUID),
                                FOREIGN KEY (SUPPLIER_ID) REFERENCES SUPPLIERS(UUID),
                                FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );

                            CREATE INDEX IF NOT EXISTS IDX_PAYMENTS_SYNC ON PAYMENTS(SYNC_STATUS);
                            CREATE INDEX IF NOT EXISTS IDX_PAYMENTS_DATE ON PAYMENTS(CREATED_ON);
                            CREATE INDEX IF NOT EXISTS IDX_PAYMENTS_KIOSK_CREATED ON PAYMENTS (KIOSKID, CREATED_ON);
                            "
        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateReceiptsTable()
        Dim sql As String =
                            "
                            CREATE TABLE IF NOT EXISTS RECEIPTS
                            (
                                UUID TEXT PRIMARY KEY,
                                SERNO INTEGER,
                                PAYMENT_TYPE TEXT,
                                TOTAL_DISCOUNT REAL,
                                TOTAL_VAT19 REAL,
                                TOTAL_VAT5 REAL,
                                TOTAL_VAT3 REAL,
                                TOTAL_VAT0 REAL,
                                RETURN_AMT REAL,
                                TOTAL_AMT_WITH_DISC REAL,
                                TOTAL_AMT REAL,
                                PAYMENT_AMT REAL,
                                CREATED_ON TEXT,
                                CREATED_BY TEXT,
                                KIOSKID TEXT,
                                UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                                FOREIGN KEY (CREATED_BY) REFERENCES USERS(UUID),
                                FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );

                            CREATE INDEX IF NOT EXISTS IDX_RECEIPTS_SERNO ON RECEIPTS(SERNO);
                            CREATE INDEX IF NOT EXISTS IDX_RECEIPTS_USER ON RECEIPTS(CREATED_BY);
                            CREATE INDEX IF NOT EXISTS IDX_RECEIPTS_DATE ON RECEIPTS(CREATED_ON);
                            CREATE INDEX IF NOT EXISTS IDX_RECEIPTS_SYNC ON RECEIPTS(SYNC_STATUS);
                            "
        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub CreateCIUSerActionsTable()
        Const sql As String =
                    "
                    CREATE TABLE IF NOT EXISTS CI_USER_ACTIONS
                    (
                        UUID         TEXT NOT NULL PRIMARY KEY,
                        ACTION       TEXT NOT NULL,
                        USERID       TEXT NOT NULL,
                        KIOSKID      TEXT  NOT NULL,
                        UPDATED_AT   TEXT NOT NULL,
                        SYNC_STATUS  INTEGER NOT NULL DEFAULT 0
                    );

                    CREATE INDEX IF NOT EXISTS IDX_CI_USER_ACTIONS_SYNC
                    ON CI_USER_ACTIONS (SYNC_STATUS, UPDATED_AT);
                    "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub CreateProductUpdatesTable()
        Const sql As String =
                            "
                                CREATE TABLE IF NOT EXISTS PRODUCT_UPDATES
                                (
                                    PRODUCT_UUID       TEXT    NOT NULL,
                                    KIOSKID            TEXT    NOT NULL,

                                    DESCRIPTION        TEXT,
                                    BUY_AMT            REAL,
                                    BUY_AMT_NO_VAT     REAL,
                                    SELL_AMT           REAL,

                                    CATEGORY_ID        TEXT,
                                    VATTYPE_ID         TEXT,
                                    SUPPLIER_ID        TEXT,

                                    AVAIL_QUANTITY     INTEGER,
                                    MIN_QUANTITY       INTEGER,
                                    ALERT_ON_MIN       INTEGER,
                                    ALERT_ON_EXPIRY    INTEGER,

                                    EXPIRY_DATE        TEXT,
                                    ALERT_DATE         TEXT,
                                    NOTES              TEXT,

                                    STOCK_QUANTITY     INTEGER,

                                    AMT_PROFIT         REAL,
                                    PROFIT_PERCENT     REAL,

                                    OFFER              INTEGER,
                                    OFFER_TYPE         INTEGER,
                                    OFFER_X            INTEGER,
                                    OFFER_Y            INTEGER,
                                    OFFER_DISC         REAL,
                                    OFFER_AT           INTEGER,

                                    LASTMODIFIEDBY     TEXT,
                                    LASTMODIFIEDSCREEN INTEGER,

                                    ISBOX              INTEGER,
                                    BOX_QNT            INTEGER,

                                    OFFERFROMDATE      TEXT,
                                    OFFERTODATE        TEXT,

                                    SYNC_STATUS        INTEGER DEFAULT 1,
                                    CREATED_ON         TEXT DEFAULT CURRENT_TIMESTAMP,

                                    BATCHID            TEXT,
                                    MACHINE            TEXT
                                );
                            "

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub


    Private Sub CreateSyncMetadataTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS SYNC_METADATA (
                        KEY TEXT PRIMARY KEY,
                        KIOSKID TEXT,
                        VALUE TEXT
                    );
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateButtonTables()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            For i As Integer = 1 To 23

                Dim sql As String =
                                $"
                            CREATE TABLE IF NOT EXISTS BTN_POS{i}
                            (
                                DISP_NAME      TEXT,
                                IS_VISIBLE     INTEGER,
                                KIOSKID        TEXT NOT NULL,
                                UPDATED_AT     TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS    INTEGER NOT NULL DEFAULT 0,
                                PRIMARY KEY (KIOSKID),
                                FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );

                            CREATE TABLE IF NOT EXISTS BTN_POS{i}_DET
                            (
                                PRODUCT_SERNO  INTEGER,
                                PRODUCT_UUID   TEXT,
                                DISPLAY_DESC   TEXT,
                                SEQNO          INTEGER,
                                KIOSKID        TEXT NOT NULL,
                                UPDATED_AT     TEXT DEFAULT CURRENT_TIMESTAMP,
                                SYNC_STATUS    INTEGER NOT NULL DEFAULT 0,
                                PRIMARY KEY (KIOSKID, PRODUCT_UUID),
                                FOREIGN KEY (PRODUCT_UUID) REFERENCES PRODUCTS(UUID),
                                FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                            );

                            CREATE INDEX IF NOT EXISTS IDX_BTN_POS{i}_DET_PRODUCT_UUID ON BTN_POS{i}_DET(PRODUCT_UUID);
                            CREATE INDEX IF NOT EXISTS IDX_BTN_POS{i}_DET_SEQNO ON BTN_POS{i}_DET(SEQNO);
                            CREATE INDEX IF NOT EXISTS IDX_BTN_POS{i}_DET_SYNC ON BTN_POS{i}_DET(KIOSKID, UPDATED_AT);
                        "

                Using cmd As New SQLiteCommand(sql, conn)
                    cmd.ExecuteNonQuery()
                End Using
            Next
        End Using
    End Sub

    Private Sub CreateGlobalParamsTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS GLOBAL_PARAMS (
                        PARAMKEY TEXT PRIMARY KEY,
                        PARAMVALUE TEXT,
                        KIOSKID TEXT,
                        UPDATED_AT TEXT,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateUsersTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS USERS (
                        UUID TEXT PRIMARY KEY,
                        USERNAME TEXT,
                        DELETED INTEGER,
                        ACCESS_LEVEL INTEGER,
                        IS_UNLOCK INTEGER,
                        PASS TEXT,
                        FULLNAME TEXT,
                        PHONE TEXT,
                        ADDRESS TEXT,
                        ID_NUM TEXT,
                        DELETED_BY TEXT,
                        CREATED_BY TEXT,
                        VIEW_REPORTS INTEGER,
                        EDIT_PROD INTEGER,
                        EDIT_PROD_FULL INTEGER,
                        KIOSKID TEXT,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateSessionsTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS SESSIONS (
                        UUID TEXT PRIMARY KEY,
                        LOGIN_WHEN TEXT,
                        IS_ACTIVE INTEGER,
                        MACHINE_NAME TEXT,
                        USER_ID TEXT,
                        LOGOUT_WHEN TEXT,
                        AMOUNTLAXEIAONLOGIN REAL,
                        KIOSKID TEXT,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (USER_ID) REFERENCES USERS(UUID),
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );

                    CREATE INDEX IF NOT EXISTS IDX_SESSIONS_USER_ID ON SESSIONS(USER_ID);
                    CREATE INDEX IF NOT EXISTS IDX_SESSIONS_UPDATED_AT ON SESSIONS(UPDATED_AT);
                    CREATE INDEX IF NOT EXISTS IDX_SESSIONS_KIOSKID ON SESSIONS(KIOSKID);
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateLotteryTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS LOTTERY (
                        BARCODE TEXT,
                        KIOSKID TEXT,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        PRIMARY KEY (BARCODE, KIOSKID),                        
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );
                    CREATE INDEX IF NOT EXISTS IDX_LOTTERY_BARCODE ON LOTTERY(BARCODE, KIOSKID);
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateProductsTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS PRODUCTS (
                        DESCRIPTION TEXT,
                        MIN_QUANTITY INTEGER,
                        AVAIL_QUANTITY INTEGER NOT NULL,
                        ALERT_ON_MIN INTEGER,
                        EXPIRY_DATE TEXT,
                        ALERT_ON_EXPIRY INTEGER,
                        ALERT_DATE TEXT,
                        SERNO INTEGER,
                        BUY_AMT REAL,
                        SELL_AMT REAL,
                        CATEGORY_ID TEXT,
                        SUPPLIER_ID TEXT,
                        NOTES TEXT,
                        STOCK_QUANTITY INTEGER,
                        PROFIT_PERCENT REAL,
                        AMT_PROFIT REAL,
                        OFFER INTEGER,
                        OFFER_TYPE INTEGER,
                        OFFER_X INTEGER,
                        OFFER_Y INTEGER,
                        OFFER_DISC REAL,
                        OFFER_AT INTEGER,
                        LASTMODIFIEDBY TEXT,
                        LASTMODIFIEDSCREEN INTEGER,
                        VATTYPE_ID TEXT,
                        ISBOX INTEGER,
                        BOX_QNT INTEGER,
                        OFFERFROMDATE TEXT,
                        OFFERTODATE TEXT,
                        BUY_AMT_NO_VAT REAL,
                        BUY_AMT_NEW REAL,
                        KIOSKID TEXT,
                        UUID TEXT NOT NULL UNIQUE,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,                        
                        FOREIGN KEY (CATEGORY_ID) REFERENCES CATEGORIES(UUID),
                        FOREIGN KEY (SUPPLIER_ID) REFERENCES SUPPLIERS(UUID),
                        FOREIGN KEY (VATTYPE_ID) REFERENCES VAT_TYPES(UUID),
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );

                        CREATE INDEX IF NOT EXISTS IDX_PRODUCTS_SYNC ON PRODUCTS(KIOSKID, UPDATED_AT);
                        CREATE INDEX IF NOT EXISTS IDX_PRODUCTS_CATEGORY ON PRODUCTS(CATEGORY_ID);
                        CREATE INDEX IF NOT EXISTS IDX_PRODUCTS_SUPPLIER ON PRODUCTS(SUPPLIER_ID);
                        CREATE INDEX IF NOT EXISTS IDX_PRODUCTS_VATTYPE ON PRODUCTS(VATTYPE_ID);
                        CREATE INDEX IF NOT EXISTS IDX_PRODUCTS_DESCRIPTION ON PRODUCTS(DESCRIPTION);                     
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateVatTypesTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS VAT_TYPES (
                        UUID TEXT PRIMARY KEY,
                        DESCRIPTION TEXT,
                        VAT INTEGER,
                        KIOSKID TEXT,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );
                    CREATE INDEX IF NOT EXISTS IDX_VAT_TYPES_SYNC ON VAT_TYPES(KIOSKID, UPDATED_AT);
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateSuppliersTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS SUPPLIERS (
                        UUID TEXT PRIMARY KEY,
                        S_NAME TEXT,
                        PHONE_1 TEXT,
                        PHONE_2 TEXT,
                        EMAIL TEXT,
                        CONTACT_NAME TEXT,
                        MON INTEGER,
                        TUE INTEGER,
                        WED INTEGER,
                        THU INTEGER,
                        FRI INTEGER,
                        NOTES TEXT,
                        WEB INTEGER,
                        ISDEFAULT INTEGER,
                        KIOSKID TEXT,
                        ISDELETED INTEGER NOT NULL DEFAULT 0,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );

                    CREATE INDEX IF NOT EXISTS IDX_SUPPLIERS_SYNC ON SUPPLIERS(KIOSKID, UPDATED_AT);
                    CREATE INDEX IF NOT EXISTS IDX_SUPPLIERS_NAME ON SUPPLIERS(S_NAME);
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateCategoriesTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS CATEGORIES (
                        UUID TEXT PRIMARY KEY,
                        DESCRIPTION TEXT,
                        VAT INTEGER,
                        ISDELETED INTEGER NOT NULL DEFAULT 0,
                        KIOSKID TEXT,
                        UPDATED_AT TEXT DEFAULT CURRENT_TIMESTAMP,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID)
                    );
                    CREATE INDEX IF NOT EXISTS IDX_CATEGORIES_SYNC ON CATEGORIES(KIOSKID, UPDATED_AT);
                    CREATE INDEX IF NOT EXISTS IDX_CATEGORIES_DESCRIPTION ON CATEGORIES(DESCRIPTION);
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub CreateBarcodesTable()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Dim sql As String = "
                    CREATE TABLE IF NOT EXISTS BARCODES
                    (
                        BARCODE TEXT PRIMARY KEY,
                        PRODUCT_SERNO INTEGER,
                        PRODUCT_UUID TEXT,
                        KIOSKID TEXT,
                        UPDATED_AT TEXT,
                        SYNC_STATUS INTEGER NOT NULL DEFAULT 0,
                        FOREIGN KEY (KIOSKID) REFERENCES KIOSK(KIOSKID),
                        FOREIGN KEY (PRODUCT_UUID) REFERENCES PRODUCTS(UUID)
                    );
                    CREATE INDEX IF NOT EXISTS IDX_BARCODES_SYNC ON BARCODES(KIOSKID, UPDATED_AT);
                    CREATE INDEX IF NOT EXISTS IDX_BARCODES_PRODUCT_UUID ON BARCODES(PRODUCT_UUID);
                    CREATE INDEX IF NOT EXISTS IDX_BARCODES_PRODUCT_SERNO ON BARCODES(PRODUCT_SERNO);
                    CREATE INDEX IF NOT EXISTS IDX_BARCODES_BARCODE_NOCASE ON BARCODES(BARCODE COLLATE NOCASE);
                "
            Using cmd As New SQLiteCommand(sql, conn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub
    Public Sub CreateSqliteTableStructure()
        Dim WhoAmI As String = "CreateSqliteDB"
        Try
            CreateSyncMetadataTable()
            CreateGlobalParamsTable()
            CreateUsersTable()
            CreateSessionsTable()
            CreateLotteryTable()
            CreateProductsTable()
            CreateVatTypesTable()
            CreateSuppliersTable()
            CreateCategoriesTable()
            CreateBarcodesTable()
            CreateButtonTables()
            CreatePaymentsTable()
            CreateReceiptsTable()
            CreateReceiptsDetTable()
            CreateXReportTable()
            CreateZReportTable()
            CreateInvoicesTable()
            CreateInvoicesDetTable()
            CreateBoxBarcodesTable()
            CreateOfflineSalesTable()
            CreateInvoiceProductUpdatesTable()
            CreateInvoicesDetDeletionsTable()
            CreateProductUpdatesTable()
            CreateCIUSerActionsTable()

            AddUserPaymentColumns()
            AddUserAllowedReturnsColumn()

        Catch ex As Exception
            CreateExceptionFile(WhoAmI + ": " + ex.Message, " ")
            MessageBox.Show(ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Public Sub ValidateAndSyncTables(Optional updateProgress As Action(Of Integer, Integer, String) = Nothing)
        Dim WhoAmI As String = "ValidateAndSyncTables"
        Dim sync As New SyncTables()

        Try
            Dim tables As New Dictionary(Of String, Action) From
        {
            {"GLOBAL_PARAMS", AddressOf sync.SyncGlobalParams}
        }
            '{"GLOBAL_PARAMS", AddressOf sync.SyncGlobalParams},
            '{"USERS", AddressOf sync.SyncUsers},
            '{"LOTTERY", AddressOf sync.SyncLottery},
            '{"VAT_TYPES", AddressOf sync.SyncVatTypes},
            '{"SUPPLIERS", AddressOf sync.SyncSuppliers},
            '{"CATEGORIES", AddressOf sync.SyncCategories},
            '{"PRODUCTS", AddressOf sync.SyncProducts},
            '{"BARCODES", AddressOf sync.SyncBarcodes},
            '{"SESSIONS", AddressOf sync.SyncSessions},
            '{"PAYMENTS", AddressOf sync.SyncPayments},
            '{"RECEIPTS", AddressOf sync.SyncReceipts},
            '{"RECEIPTS_DET", AddressOf sync.SyncReceiptsDet},
            '{"X_REPORT", AddressOf sync.SyncXReport},
            '{"Z_REPORT", AddressOf sync.SyncZReport},
            '{"INVOICES", AddressOf sync.SyncInvoices},
            '{"INVOICES_DET", AddressOf sync.SyncInvoicesDet},
            '{"BOXBARCODES", AddressOf sync.SyncBoxBarcodes}


            '--------------------------------------------
            ' ADD BTN_POS1 - BTN_POS23
            '--------------------------------------------
            For i As Integer = 1 To 23

                Dim idx As Integer = i

                tables.Add("BTN_POS" & idx,
                Sub()
                    SyncBtnPos(idx)
                End Sub)

                tables.Add(
                "BTN_POS" & idx & "_DET",
                Sub()
                    SyncBtnPosDet(idx)
                End Sub)

            Next

            ' Progress variables
            Dim total As Integer = tables.Count
            Dim current As Integer = 0

            For Each item In tables

                current += 1
                updateProgress?.Invoke(current, total, item.Key)

                Dim tableName As String = item.Key
                Dim sqliteRows As Long = GetSQLiteTableCount(tableName)
                Dim oracleRows As Long = GetOracleTableCount(tableName)

                If (sqliteRows = 0 And oracleRows > 0) OrElse sqliteRows < oracleRows Then
                    item.Value.Invoke()
                End If

            Next
        Catch ex As Exception
            CreateExceptionFile(WhoAmI & ": " & ex.Message, "")
        End Try
    End Sub

    Private Sub SyncBtnPos(index As Integer)
        Dim tableName As String = "BTN_POS" & index
        Dim sql As String =
                            "
                            SELECT
                                DISP_NAME,
                                IS_VISIBLE,
                                KIOSKID,
                                UPDATED_AT
                            FROM " & tableName & "
                            WHERE KIOSKID=:KIOSKID
                            "

        Using oraCmd As New OracleCommand(sql, conn)
            oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
            Using dr = ExecuteOracleReader(oraCmd)
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()

                    Using tr =
                    sqliteConn.BeginTransaction()

                        Dim insertSql As String =
                                                "
                                                DELETE FROM " & tableName & ";

                                                INSERT INTO " & tableName & "
                                                (
                                                DISP_NAME,
                                                IS_VISIBLE,
                                                KIOSKID,
                                                UPDATED_AT,
                                                SYNC_STATUS
                                                )
                                                VALUES
                                                (
                                                @DISP_NAME,
                                                @IS_VISIBLE,
                                                @KIOSKID,
                                                @UPDATED_AT,
                                                0
                                                )
                                                "
                        While dr.Read()
                            Using cmd As New SQLiteCommand(insertSql, sqliteConn)
                                cmd.Transaction = tr
                                cmd.Parameters.AddWithValue("@DISP_NAME", dr("DISP_NAME"))
                                cmd.Parameters.AddWithValue("@IS_VISIBLE", dr("IS_VISIBLE"))
                                cmd.Parameters.AddWithValue("@KIOSKID", dr("KIOSKID"))
                                cmd.Parameters.AddWithValue("@UPDATED_AT", dr("UPDATED_AT"))
                                ExecuteSQLiteNonQuery(cmd)
                            End Using
                        End While
                        tr.Commit()
                    End Using
                End Using
            End Using
        End Using
    End Sub

    Private Sub SyncBtnPosDet(index As Integer)
        Dim tableName = "BTN_POS" & index & "_DET"
        Dim sql As String =
                            "
                            SELECT
                                PRODUCT_SERNO,
                                PRODUCT_UUID,
                                DISPLAY_DESC,
                                SEQNO,
                                KIOSKID,
                                UPDATED_AT

                            FROM " & tableName & "

                            WHERE KIOSKID=:KIOSKID
                            "

        Using oraCmd As New OracleCommand(sql, conn)
            oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
            Using dr = ExecuteOracleReader(oraCmd)
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using tr = sqliteConn.BeginTransaction()

                        Using del As New SQLiteCommand(
                        "DELETE FROM " & tableName,
                        sqliteConn)

                            del.Transaction = tr
                            del.ExecuteNonQuery()
                        End Using
                        While dr.Read()

                            Dim ins As String =
                                                "
                                                INSERT INTO " & tableName & "
                                                (
                                                PRODUCT_SERNO,
                                                PRODUCT_UUID,
                                                DISPLAY_DESC,
                                                SEQNO,
                                                KIOSKID,
                                                UPDATED_AT,
                                                SYNC_STATUS
                                                )
                                                VALUES
                                                (
                                                @PRODUCT_SERNO,
                                                @PRODUCT_UUID,
                                                @DISPLAY_DESC,
                                                @SEQNO,
                                                @KIOSKID,
                                                @UPDATED_AT,
                                                0
                                                )
                                                "

                            Using cmd As New SQLiteCommand(ins, sqliteConn)
                                cmd.Transaction = tr
                                For i = 0 To dr.FieldCount - 1
                                    cmd.Parameters.AddWithValue(
                                "@" & dr.GetName(i),
                                If(IsDBNull(dr(i)),
                                   DBNull.Value,
                                   dr(i)))

                                Next
                                ExecuteSQLiteNonQuery(cmd)
                            End Using
                        End While
                        tr.Commit()
                    End Using
                End Using
            End Using
        End Using
    End Sub

    Private Function GetSQLiteTableCount(tableName As String) As Long
        Dim result As Long = 0

        Dim sql As String =
                                "SELECT COUNT(*) FROM " & tableName &
                                " WHERE KIOSKID=@KIOSKID"
        Try
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    result = CLng(cmd.ExecuteScalar())
                End Using
            End Using
        Catch ex As Exception
            CreateExceptionFile("GetSQLiteTableCount " & tableName & ": " & ex.Message, sql)
        End Try
        Return result
    End Function

    Private Function GetOracleTableCount(tableName As String) As Long
        Dim result As Long = 0
        Dim sql As String =
                            "SELECT COUNT(*) FROM " &
                            tableName &
                            " WHERE KIOSKID=:KIOSKID"
        Try
            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                result = CLng(cmd.ExecuteScalar())
            End Using
        Catch ex As Exception
            CreateExceptionFile("GetOracleTableCount " & tableName & ": " & ex.Message, sql)
        End Try
        Return result
    End Function

    Public Class SyncTables
        Private Function CreateCategoryUpsertCommand(conn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO CATEGORIES
                                (
                                    UUID,
                                    DESCRIPTION,
                                    VAT,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS,
                                    ISDELETED   
                                )
                                VALUES
                                (
                                    @UUID,
                                    @DESCRIPTION,
                                    @VAT,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0,
                                    @ISDELETED
                                )
                                ON CONFLICT(UUID)
                                DO UPDATE SET
                                    DESCRIPTION = excluded.DESCRIPTION,
                                    VAT = excluded.VAT,
                                    KIOSKID = excluded.KIOSKID,
                                    UPDATED_AT = excluded.UPDATED_AT,
                                    SYNC_STATUS=0;
                                "

            Dim cmd As New SQLiteCommand(sql, conn)

            cmd.Parameters.Add("@UUID", DbType.String)
            cmd.Parameters.Add("@DESCRIPTION", DbType.String)
            cmd.Parameters.Add("@VAT", DbType.Int32)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)
            cmd.Parameters.Add("@ISDELETED", DbType.Int32)
            Return cmd
        End Function

        Private Sub ExecuteCategoryUpsert(cmd As SQLiteCommand, dr As OracleDataReader)
            cmd.Parameters("@UUID").Value = If(IsDBNull(dr("UUID")), DBNull.Value, dr("UUID"))
            cmd.Parameters("@DESCRIPTION").Value = If(IsDBNull(dr("DESCRIPTION")), DBNull.Value, dr("DESCRIPTION"))
            cmd.Parameters("@VAT").Value = If(IsDBNull(dr("VAT")), DBNull.Value, dr("VAT"))
            cmd.Parameters("@KIOSKID").Value = If(IsDBNull(dr("KIOSKID")), DBNull.Value, dr("KIOSKID"))
            cmd.Parameters("@UPDATED_AT").Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss"))
            cmd.Parameters("@ISDELETED").Value = If(IsDBNull(dr("ISDELETED")), DBNull.Value, Convert.ToInt32(dr("ISDELETED")))
            ExecuteSQLiteNonQuery(cmd)
        End Sub

        Private Function OracleProductExists(productUUID As String) As Boolean
            Const WhoAmI As String = "OracleProductExists"
            Try
                Dim sql As String =
            "SELECT COUNT(*) " &
            "FROM PRODUCTS " &
            "WHERE UUID = :UUID " &
            "AND KIOSKID = :KIOSKID"

                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = productUUID
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    Return Convert.ToInt32(cmd.ExecuteScalar()) > 0
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & " " & ex.ToString(), "")
                Return False
            End Try
        End Function

        Public Sub ProcessProductUpdates()

            Const WhoAmI As String = "ProcessProductUpdates"

            Try

                Using sqliteConn As New SQLiteConnection(
            "Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()


                    '=========================================================
                    ' STEP 1
                    ' RECOVER OLD BATCHES
                    '=========================================================
                    Dim oldBatchIds As New List(Of String)

                    Dim sql As String =
                "
                SELECT DISTINCT BATCHID
                FROM PRODUCT_UPDATES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NOT NULL
                  AND KIOSKID = @KIOSKID
                "

                    Using cmd As New SQLiteCommand(sql, sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                        Using dr = cmd.ExecuteReader()

                            While dr.Read()

                                If Not dr.IsDBNull(0) Then

                                    oldBatchIds.Add(
                                dr("BATCHID").ToString())

                                End If

                            End While

                        End Using

                    End Using


                    '=========================================================
                    ' STEP 2
                    ' CHECK OLD BATCHES IN ORACLE
                    '=========================================================
                    For Each oldBatchId As String In oldBatchIds

                        Dim oracleStatus As Integer = -1

                        Const checkBatchSql As String =
                    "
                    SELECT STATUS
                    FROM OFFLINE_SYNC_BATCHES
                    WHERE BATCHID = :BATCHID
                      AND KIOSKID = :KIOSKID
                    "

                        Using cmd As New OracleCommand(
                    checkBatchSql,
                    conn)

                            cmd.BindByName = True

                            cmd.Parameters.Add(
                        "BATCHID",
                        OracleDbType.Varchar2).Value =
                        oldBatchId

                            cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2).Value =
                        kioskId

                            Dim result As Object =
                        cmd.ExecuteScalar()

                            If result IsNot Nothing AndAlso
                       result IsNot DBNull.Value Then

                                oracleStatus =
                            Convert.ToInt32(result)

                            End If

                        End Using


                        '=====================================================
                        ' ORACLE CONFIRMED SUCCESS
                        '=====================================================
                        If oracleStatus = 1 Then

                            sql =
                        "
                        UPDATE PRODUCT_UPDATES
                           SET SYNC_STATUS = 0
                         WHERE BATCHID = @BATCHID
                           AND KIOSKID = @KIOSKID
                           AND SYNC_STATUS = 1
                        "

                            Using cmd As New SQLiteCommand(
                        sql,
                        sqliteConn)

                                cmd.Parameters.AddWithValue(
                            "@BATCHID",
                            oldBatchId)

                                cmd.Parameters.AddWithValue(
                            "@KIOSKID",
                            kioskId)

                                cmd.ExecuteNonQuery()

                            End Using


                        Else

                            '=================================================
                            ' BATCH WAS NOT COMPLETED
                            ' CLEAR BATCHID SO IT CAN BE RETRIED
                            '=================================================
                            sql =
                        "
                        UPDATE PRODUCT_UPDATES
                           SET BATCHID = NULL
                         WHERE BATCHID = @BATCHID
                           AND KIOSKID = @KIOSKID
                           AND SYNC_STATUS = 1
                        "

                            Using cmd As New SQLiteCommand(
                        sql,
                        sqliteConn)

                                cmd.Parameters.AddWithValue(
                            "@BATCHID",
                            oldBatchId)

                                cmd.Parameters.AddWithValue(
                            "@KIOSKID",
                            kioskId)

                                cmd.ExecuteNonQuery()

                            End Using

                        End If

                    Next


                    '=========================================================
                    ' STEP 3
                    ' CHECK FOR PENDING RECORDS
                    '=========================================================
                    sql =
                "
                SELECT COUNT(*)
                FROM PRODUCT_UPDATES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NULL
                  AND KIOSKID = @KIOSKID
                "

                    Dim pending As Integer

                    Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                        pending =
                    Convert.ToInt32(cmd.ExecuteScalar())

                    End Using


                    If pending = 0 Then Exit Sub


                    '=========================================================
                    ' STEP 4
                    ' GET DISTINCT PRODUCT UUIDS
                    '=========================================================
                    Dim productUUIDs As New List(Of String)

                    sql =
                "
                SELECT DISTINCT PRODUCT_UUID
                FROM PRODUCT_UPDATES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NULL
                  AND KIOSKID = @KIOSKID
                "

                    Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                        Using dr = cmd.ExecuteReader()

                            While dr.Read()

                                If Not dr.IsDBNull(
                            dr.GetOrdinal("PRODUCT_UUID")) Then

                                    Dim productUUID As String =
                                dr("PRODUCT_UUID").ToString()

                                    If Not String.IsNullOrWhiteSpace(
                                productUUID) Then

                                        productUUIDs.Add(productUUID)

                                    End If

                                End If

                            End While

                        End Using

                    End Using


                    If productUUIDs.Count = 0 Then Exit Sub


                    '=========================================================
                    ' STEP 5
                    ' CHECK WHETHER PRODUCTS EXIST IN ORACLE
                    '=========================================================
                    Dim productsToUpload As New List(Of String)

                    For Each productUUID As String In productUUIDs

                        If OracleProductExists(productUUID) Then
                            Continue For
                        End If


                        sql =
                    "
                    SELECT COUNT(*)
                    FROM PRODUCTS
                    WHERE UUID = @UUID
                      AND KIOSKID = @KIOSKID
                    "

                        Dim localExists As Boolean

                        Using cmd As New SQLiteCommand(
                    sql,
                    sqliteConn)

                            cmd.Parameters.AddWithValue(
                        "@UUID",
                        productUUID)

                            cmd.Parameters.AddWithValue(
                        "@KIOSKID",
                        kioskId)

                            localExists =
                        Convert.ToInt32(
                            cmd.ExecuteScalar()) > 0

                        End Using


                        If localExists Then

                            sql =
                        "
                        UPDATE PRODUCTS
                           SET SYNC_STATUS = 1,
                               UPDATED_AT = @UPDATED_AT
                         WHERE UUID = @UUID
                           AND KIOSKID = @KIOSKID
                        "

                            Using cmd As New SQLiteCommand(
                        sql,
                        sqliteConn)

                                cmd.Parameters.AddWithValue(
                            "@UUID",
                            productUUID)

                                cmd.Parameters.AddWithValue(
                            "@KIOSKID",
                            kioskId)

                                cmd.Parameters.AddWithValue(
                            "@UPDATED_AT",
                            DateTime.Now.ToString(
                                "yyyy-MM-dd HH:mm:ss.fff"))

                                cmd.ExecuteNonQuery()

                            End Using

                            productsToUpload.Add(productUUID)

                        End If

                    Next


                    '=========================================================
                    ' STEP 6
                    ' UPLOAD MISSING LOCAL PRODUCTS
                    '=========================================================
                    If productsToUpload.Count > 0 Then

                        UploadProducts()

                    End If


                    '=========================================================
                    ' STEP 7
                    ' RECHECK PRODUCTS IN ORACLE
                    '=========================================================
                    Dim validProductUUIDs As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

                    For Each productUUID As String In productUUIDs

                        If OracleProductExists(productUUID) Then

                            validProductUUIDs.Add(productUUID)

                        End If

                    Next


                    ' Nothing can currently be uploaded.
                    ' Leave the PRODUCT_UPDATES rows pending.
                    If validProductUUIDs.Count = 0 Then
                        Exit Sub
                    End If


                    '=========================================================
                    ' STEP 8
                    ' CREATE BATCH
                    '=========================================================
                    Dim batchId As String =
                Guid.NewGuid().ToString("N").ToUpper()


                    '=========================================================
                    ' STEP 9
                    ' ASSIGN BATCH ONLY TO VALID PRODUCTS
                    '=========================================================
                    For Each productUUID As String In validProductUUIDs

                        sql =
                    "
                    UPDATE PRODUCT_UPDATES
                       SET BATCHID = @BATCHID
                     WHERE SYNC_STATUS = 1
                       AND BATCHID IS NULL
                       AND KIOSKID = @KIOSKID
                       AND PRODUCT_UUID = @PRODUCT_UUID
                    "

                        Using cmd As New SQLiteCommand(
                    sql,
                    sqliteConn)

                            cmd.Parameters.AddWithValue(
                        "@BATCHID",
                        batchId)

                            cmd.Parameters.AddWithValue(
                        "@KIOSKID",
                        kioskId)

                            cmd.Parameters.AddWithValue(
                        "@PRODUCT_UUID",
                        productUUID)

                            cmd.ExecuteNonQuery()

                        End Using

                    Next


                    '=========================================================
                    ' STEP 10
                    ' COUNT EXACT ROWS IN THIS BATCH
                    '=========================================================
                    Dim batchRowCount As Integer

                    sql =
                "
                SELECT COUNT(*)
                FROM PRODUCT_UPDATES
                WHERE BATCHID = @BATCHID
                  AND KIOSKID = @KIOSKID
                  AND SYNC_STATUS = 1
                "

                    Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@BATCHID",
                    batchId)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                        batchRowCount =
                    Convert.ToInt32(
                        cmd.ExecuteScalar())

                    End Using


                    If batchRowCount = 0 Then
                        Exit Sub
                    End If


                    '=========================================================
                    ' STEP 11
                    ' BUILD PAYLOAD
                    '=========================================================
                    Dim sb As New System.Text.StringBuilder()

                    sql =
                "
                SELECT
                    PRODUCT_UUID,
                    DESCRIPTION,
                    BUY_AMT,
                    BUY_AMT_NO_VAT,
                    SELL_AMT,
                    CATEGORY_ID,
                    VATTYPE_ID,
                    SUPPLIER_ID,
                    AVAIL_QUANTITY,
                    MIN_QUANTITY,
                    ALERT_ON_MIN,
                    ALERT_ON_EXPIRY,
                    EXPIRY_DATE,
                    ALERT_DATE,
                    NOTES,
                    STOCK_QUANTITY,
                    AMT_PROFIT,
                    PROFIT_PERCENT,
                    OFFER,
                    OFFER_TYPE,
                    OFFER_X,
                    OFFER_Y,
                    OFFER_DISC,
                    OFFER_AT,
                    LASTMODIFIEDBY,
                    LASTMODIFIEDSCREEN,
                    ISBOX,
                    BOX_QNT,
                    OFFERFROMDATE,
                    OFFERTODATE
                FROM PRODUCT_UPDATES
                WHERE BATCHID = @BATCHID
                  AND KIOSKID = @KIOSKID
                  AND SYNC_STATUS = 1
                ORDER BY CREATED_ON
                "

                    Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@BATCHID",
                    batchId)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                        Using dr = cmd.ExecuteReader()

                            While dr.Read()

                                sb.Append(dr("PRODUCT_UUID").ToString())
                                sb.Append("|")

                                sb.Append(dr("DESCRIPTION").ToString())
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(dr("BUY_AMT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(dr("BUY_AMT_NO_VAT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(dr("SELL_AMT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(dr("CATEGORY_ID").ToString())
                                sb.Append("|")

                                sb.Append(dr("VATTYPE_ID").ToString())
                                sb.Append("|")

                                sb.Append(dr("SUPPLIER_ID").ToString())
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(
                                dr("AVAIL_QUANTITY")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(
                                dr("MIN_QUANTITY")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(
                                dr("ALERT_ON_MIN")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(
                                dr("ALERT_ON_EXPIRY")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                If IsDBNull(dr("EXPIRY_DATE")) Then
                                    sb.Append("")
                                Else
                                    sb.Append(
                                Convert.ToDateTime(
                                    dr("EXPIRY_DATE")).
                                ToString(
                                    "yyyy-MM-dd HH:mm:ss"))
                                End If

                                sb.Append("|")


                                If IsDBNull(dr("ALERT_DATE")) Then
                                    sb.Append("")
                                Else
                                    sb.Append(
                                Convert.ToDateTime(
                                    dr("ALERT_DATE")).
                                ToString(
                                    "yyyy-MM-dd HH:mm:ss"))
                                End If

                                sb.Append("|")


                                If IsDBNull(dr("NOTES")) Then
                                    sb.Append("")
                                Else
                                    sb.Append(
                                dr("NOTES").ToString())
                                End If

                                sb.Append("|")


                                sb.Append(
                            Convert.ToDouble(
                                dr("STOCK_QUANTITY")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                sb.Append(
                            Convert.ToDouble(
                                dr("AMT_PROFIT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                sb.Append(
                            Convert.ToDouble(
                                dr("PROFIT_PERCENT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                sb.Append(
                            Convert.ToInt32(
                                dr("OFFER")).ToString(
                                    Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToInt32(
                                dr("OFFER_TYPE")).ToString(
                                    Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToInt32(
                                dr("OFFER_X")).ToString(
                                    Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToInt32(
                                dr("OFFER_Y")).ToString(
                                    Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                sb.Append(
                            Convert.ToDouble(
                                dr("OFFER_DISC")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                sb.Append(
                            Convert.ToInt32(
                                dr("OFFER_AT")).ToString(
                                    Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            dr("LASTMODIFIEDBY").ToString())
                                sb.Append("|")

                                sb.Append(
                            Convert.ToInt32(
                                dr("LASTMODIFIEDSCREEN")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToInt32(
                                dr("ISBOX")).ToString(
                                    Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")

                                sb.Append(
                            Convert.ToDouble(
                                dr("BOX_QNT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                                sb.Append("|")


                                If IsDBNull(dr("OFFERFROMDATE")) Then
                                    sb.Append("")
                                Else
                                    sb.Append(
                                Convert.ToDateTime(
                                    dr("OFFERFROMDATE")).
                                ToString(
                                    "yyyy-MM-dd HH:mm:ss"))
                                End If

                                sb.Append("|")


                                If IsDBNull(dr("OFFERTODATE")) Then
                                    sb.Append("")
                                Else
                                    sb.Append(
                                Convert.ToDateTime(
                                    dr("OFFERTODATE")).
                                ToString(
                                    "yyyy-MM-dd HH:mm:ss"))
                                End If

                                sb.AppendLine()

                            End While

                        End Using

                    End Using


                    If sb.Length = 0 Then
                        Exit Sub
                    End If


                    '=========================================================
                    ' STEP 12
                    ' SEND BATCH TO ORACLE
                    '=========================================================
                    Using cmd As New OracleCommand("PROCESS_PRODUCT_UPDATE_BATCH", conn)
                        cmd.CommandType = CommandType.StoredProcedure
                        cmd.BindByName = True

                        cmd.Parameters.Add("P_BATCHID", OracleDbType.Varchar2).Value = batchId
                        cmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        cmd.Parameters.Add("P_MACHINE", OracleDbType.Varchar2).Value = computerName
                        cmd.Parameters.Add("P_ITEMS", OracleDbType.Clob).Value = sb.ToString()
                        cmd.ExecuteNonQuery()
                    End Using

                    '=========================================================
                    ' STEP 13
                    ' VERIFY ORACLE BATCH
                    '=========================================================
                    Dim oracleBatchStatus As Integer = -1

                    Const verifySql As String =
                "
                SELECT STATUS
                FROM OFFLINE_SYNC_BATCHES
                WHERE BATCHID = :BATCHID
                  AND KIOSKID = :KIOSKID
                "

                    Using cmd As New OracleCommand(
                verifySql,
                conn)

                        cmd.BindByName = True

                        cmd.Parameters.Add(
                    "BATCHID",
                    OracleDbType.Varchar2).Value =
                    batchId

                        cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2).Value =
                    kioskId

                        Dim result As Object =
                    cmd.ExecuteScalar()

                        If result IsNot Nothing AndAlso
                   result IsNot DBNull.Value Then

                            oracleBatchStatus =
                        Convert.ToInt32(result)

                        End If

                    End Using


                    '=========================================================
                    ' STEP 14
                    ' ORACLE DID NOT CONFIRM SUCCESS
                    '=========================================================
                    If oracleBatchStatus <> 1 Then

                        CreateExceptionFile(
                    WhoAmI &
                    vbCrLf &
                    "Oracle did not confirm successful processing." &
                    vbCrLf &
                    "Batch ID: " & batchId &
                    vbCrLf &
                    "Records: " & batchRowCount.ToString(),
                    verifySql)

                        Exit Sub

                    End If


                    '=========================================================
                    ' STEP 15
                    ' MARK LOCAL RECORDS AS SYNCHRONIZED
                    '=========================================================
                    sql =
                "
                UPDATE PRODUCT_UPDATES
                   SET SYNC_STATUS = 0
                 WHERE BATCHID = @BATCHID
                   AND KIOSKID = @KIOSKID
                   AND SYNC_STATUS = 1
                "

                    Dim syncedRows As Integer

                    Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@BATCHID",
                    batchId)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                        syncedRows =
                    cmd.ExecuteNonQuery()

                    End Using


                    '=========================================================
                    ' STEP 16
                    ' VERIFY LOCAL COUNT
                    '=========================================================
                    If syncedRows <> batchRowCount Then

                        CreateExceptionFile(
                    WhoAmI &
                    vbCrLf &
                    "Oracle successfully processed the batch, " &
                    "but the local row count does not match." &
                    vbCrLf &
                    "Batch ID: " & batchId &
                    vbCrLf &
                    "Expected: " & batchRowCount.ToString() &
                    vbCrLf &
                    "Marked: " & syncedRows.ToString(),
                    "")

                    End If

                End Using


            Catch ex As Exception

                CreateExceptionFile(
            WhoAmI & " " & ex.ToString(),
            "")

            End Try

        End Sub

        Public Sub SyncInvoiceDetDeletions()
            Const WhoAmI As String = "SyncInvoiceDetDeletions"

            Try

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()

                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "INVOICES_DET_DELETIONS")
                    Using oraCmd As New OracleCommand("GET_INVOICE_DET_DELETIONS", conn)
                        oraCmd.CommandType = CommandType.StoredProcedure
                        oraCmd.BindByName = True
                        oraCmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        oraCmd.Parameters.Add("P_LAST_SYNC", OracleDbType.TimeStamp).Value = lastSync
                        Dim cursorParam = oraCmd.Parameters.Add("P_CURSOR", OracleDbType.RefCursor)
                        cursorParam.Direction = ParameterDirection.Output

                        Using dr = oraCmd.ExecuteReader()

                            Dim newest As DateTime = lastSync

                            Using tr = sqliteConn.BeginTransaction()

                                While dr.Read()
                                    Dim detailUUID As String = dr("DETAIL_UUID").ToString()
                                    Dim invoiceUUID As String = dr("INV_UUID").ToString()

                                    Dim sql As String =
                                    "
                                    DELETE FROM INVOICES_DET
                                    WHERE UUID = @UUID
                                      AND INV_UUID = @INV_UUID
                                      AND KIOSKID = @KIOSKID
                                    "

                                    Using cmd As New SQLiteCommand(sql, sqliteConn, tr)
                                        cmd.Parameters.Add("@UUID", DbType.String).Value = detailUUID
                                        cmd.Parameters.Add("@INV_UUID", DbType.String).Value = invoiceUUID
                                        cmd.Parameters.Add("@KIOSKID", DbType.String).Value = kioskId
                                        cmd.ExecuteNonQuery()
                                    End Using

                                    Dim createdOn As DateTime = Convert.ToDateTime(dr("CREATED_ON"))
                                    If createdOn > newest Then
                                        newest = createdOn
                                    End If
                                End While
                                tr.Commit()
                            End Using

                            SaveLastSync(sqliteConn, newest.AddMilliseconds(-1), "INVOICES_DET_DELETIONS")
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, "")
            End Try
        End Sub

        Public Sub SyncCategories()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)
                Dim lastSync As DateTime = GetLastSync(sqliteConn, "CATEGORIES")

                Dim sql As String =
                                    "
                                    SELECT
                                        UUID,
                                        DESCRIPTION,
                                        VAT,
                                        KIOSKID,
                                        UPDATED_AT,
                                        ISDELETED
                                    FROM CATEGORIES
                                    WHERE KIOSKID = :KIOSKID
                                    ORDER BY UPDATED_AT
                                    "

                Using oracleCmd As New OracleCommand(sql, conn)
                    oracleCmd.BindByName = True
                    oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync

                    Using reader = ExecuteOracleReader(oracleCmd)
                        Dim newestTimestamp As DateTime = lastSync
                        SyncLock SQLiteWriteLock
                            Using trans = sqliteConn.BeginTransaction()

                                Dim upsertCmd = CreateCategoryUpsertCommand(sqliteConn)

                                While reader.Read()
                                    ExecuteCategoryUpsert(upsertCmd, reader)

                                    If Not IsDBNull(reader("UPDATED_AT")) Then
                                        Dim updatedAt As DateTime = Convert.ToDateTime(reader("UPDATED_AT"))
                                        If updatedAt > newestTimestamp Then
                                            newestTimestamp = updatedAt
                                        End If
                                    End If
                                End While
                                trans.Commit()
                            End Using
                        End SyncLock
                        SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "CATEGORIES")
                    End Using
                End Using
            End Using
        End Sub

        Private Function CreateSupplierUpsertCommand(conn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO SUPPLIERS
                                (
                                    UUID,
                                    S_NAME,
                                    PHONE_1,
                                    PHONE_2,
                                    EMAIL,
                                    CONTACT_NAME,
                                    MON,
                                    TUE,
                                    WED,
                                    THU,
                                    FRI,
                                    NOTES,
                                    WEB,
                                    ISDEFAULT,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS,
                                    ISDELETED
                                )
                                VALUES
                                (
                                    @UUID,
                                    @S_NAME,
                                    @PHONE_1,
                                    @PHONE_2,
                                    @EMAIL,
                                    @CONTACT_NAME,
                                    @MON,
                                    @TUE,
                                    @WED,
                                    @THU,
                                    @FRI,
                                    @NOTES,
                                    @WEB,
                                    @ISDEFAULT,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0,
                                    @ISDELETED
                                )
                                ON CONFLICT(UUID)
                                DO UPDATE SET
                                    S_NAME = excluded.S_NAME,
                                    PHONE_1 = excluded.PHONE_1,
                                    PHONE_2 = excluded.PHONE_2,
                                    EMAIL = excluded.EMAIL,
                                    CONTACT_NAME = excluded.CONTACT_NAME,
                                    MON = excluded.MON,
                                    TUE = excluded.TUE,
                                    WED = excluded.WED,
                                    THU = excluded.THU,
                                    FRI = excluded.FRI,
                                    NOTES = excluded.NOTES,
                                    WEB = excluded.WEB,
                                    ISDEFAULT = excluded.ISDEFAULT,
                                    KIOSKID = excluded.KIOSKID,
                                    UPDATED_AT = excluded.UPDATED_AT,
                                    SYNC_STATUS = 0,
                                    ISDELETED = excluded.ISDELETED;
                                "

            Dim cmd As New SQLiteCommand(sql, conn)

            cmd.Parameters.Add("@UUID", DbType.String)
            cmd.Parameters.Add("@S_NAME", DbType.String)
            cmd.Parameters.Add("@PHONE_1", DbType.String)
            cmd.Parameters.Add("@PHONE_2", DbType.String)
            cmd.Parameters.Add("@EMAIL", DbType.String)
            cmd.Parameters.Add("@CONTACT_NAME", DbType.String)
            cmd.Parameters.Add("@MON", DbType.Int32)
            cmd.Parameters.Add("@TUE", DbType.Int32)
            cmd.Parameters.Add("@WED", DbType.Int32)
            cmd.Parameters.Add("@THU", DbType.Int32)
            cmd.Parameters.Add("@FRI", DbType.Int32)
            cmd.Parameters.Add("@NOTES", DbType.String)
            cmd.Parameters.Add("@WEB", DbType.Int32)
            cmd.Parameters.Add("@ISDEFAULT", DbType.Int32)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)
            cmd.Parameters.Add("@ISDELETED", DbType.Int32)
            Return cmd
        End Function

        Private Sub ExecuteSupplierUpsert(cmd As SQLiteCommand, dr As OracleDataReader)
            cmd.Parameters("@UUID").Value = If(IsDBNull(dr("UUID")), DBNull.Value, dr("UUID"))
            cmd.Parameters("@S_NAME").Value = If(IsDBNull(dr("S_NAME")), DBNull.Value, dr("S_NAME"))
            cmd.Parameters("@PHONE_1").Value = If(IsDBNull(dr("PHONE_1")), DBNull.Value, dr("PHONE_1"))
            cmd.Parameters("@PHONE_2").Value = If(IsDBNull(dr("PHONE_2")), DBNull.Value, dr("PHONE_2"))
            cmd.Parameters("@EMAIL").Value = If(IsDBNull(dr("EMAIL")), DBNull.Value, dr("EMAIL"))
            cmd.Parameters("@CONTACT_NAME").Value = If(IsDBNull(dr("CONTACT_NAME")), DBNull.Value, dr("CONTACT_NAME"))
            cmd.Parameters("@MON").Value = If(IsDBNull(dr("MON")), DBNull.Value, dr("MON"))
            cmd.Parameters("@TUE").Value = If(IsDBNull(dr("TUE")), DBNull.Value, dr("TUE"))
            cmd.Parameters("@WED").Value = If(IsDBNull(dr("WED")), DBNull.Value, dr("WED"))
            cmd.Parameters("@THU").Value = If(IsDBNull(dr("THU")), DBNull.Value, dr("THU"))
            cmd.Parameters("@FRI").Value = If(IsDBNull(dr("FRI")), DBNull.Value, dr("FRI"))
            cmd.Parameters("@NOTES").Value = If(IsDBNull(dr("NOTES")), DBNull.Value, dr("NOTES"))
            cmd.Parameters("@WEB").Value = If(IsDBNull(dr("WEB")), DBNull.Value, dr("WEB"))
            cmd.Parameters("@ISDEFAULT").Value = If(IsDBNull(dr("ISDEFAULT")), DBNull.Value, dr("ISDEFAULT"))
            cmd.Parameters("@KIOSKID").Value = If(IsDBNull(dr("KIOSKID")), DBNull.Value, dr("KIOSKID"))
            cmd.Parameters("@UPDATED_AT").Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss"))
            cmd.Parameters("@ISDELETED").Value = If(IsDBNull(dr("ISDELETED")), DBNull.Value, dr("ISDELETED"))
            ExecuteSQLiteNonQuery(cmd)
        End Sub

        Public Sub SyncSuppliers()

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)
                Dim lastSync As DateTime = GetLastSync(sqliteConn, "SUPPLIERS")

                Dim sql As String =
                                    "
                                    SELECT
                                        UUID,
                                        S_NAME,
                                        PHONE_1,
                                        PHONE_2,
                                        EMAIL,
                                        CONTACT_NAME,
                                        MON,
                                        TUE,
                                        WED,
                                        THU,
                                        FRI,
                                        NOTES,
                                        WEB,
                                        ISDEFAULT,
                                        KIOSKID,
                                        UPDATED_AT,
                                        ISDELETED       
                                    FROM SUPPLIERS
                                    WHERE KIOSKID = :KIOSKID
                                    AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
                                    ORDER BY UPDATED_AT
                                    "

                Using oracleCmd As New OracleCommand(sql, conn)
                    oracleCmd.BindByName = True
                    oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync

                    Using reader = ExecuteOracleReader(oracleCmd)
                        Dim newestTimestamp As DateTime = lastSync
                        SyncLock SQLiteWriteLock
                            Using trans = sqliteConn.BeginTransaction()
                                Dim upsertCmd = CreateSupplierUpsertCommand(sqliteConn)

                                While reader.Read()
                                    ExecuteSupplierUpsert(upsertCmd, reader)

                                    If Not IsDBNull(reader("UPDATED_AT")) Then
                                        Dim updatedAt As DateTime = Convert.ToDateTime(reader("UPDATED_AT"))
                                        If updatedAt > newestTimestamp Then
                                            newestTimestamp = updatedAt
                                        End If
                                    End If
                                End While
                                trans.Commit()
                            End Using
                        End SyncLock
                        SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "SUPPLIERS")
                    End Using
                End Using
            End Using
        End Sub

        Public Sub SyncBoxBarcodes()

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")

                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)

                Dim lastSync As DateTime = GetLastSync(sqliteConn, "BOXBARCODES")

                Const sql As String =
        "
        SELECT
            BARCODE,
            PRODUCT_UUID,
            PRODUCT_SERNO,
            KIOSKID,
            UPDATED_AT
        FROM BOXBARCODES
        WHERE KIOSKID = :KIOSKID
          AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
        ORDER BY UPDATED_AT
        "

                Using oracleCmd As New OracleCommand(sql, conn)
                    oracleCmd.BindByName = True
                    oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync

                    Using reader = ExecuteOracleReader(oracleCmd)
                        Dim newestTimestamp As DateTime = lastSync
                        SyncLock SQLiteWriteLock
                            Using trans = sqliteConn.BeginTransaction()
                                Dim upsertCmd As SQLiteCommand = CreateBoxBarcodeUpsertCommand(sqliteConn)
                                upsertCmd.Transaction = trans
                                While reader.Read()
                                    ExecuteBoxBarcodeUpsert(upsertCmd, reader)
                                    If Not reader.IsDBNull(reader.GetOrdinal("UPDATED_AT")) Then
                                        Dim updatedAt As DateTime = reader.GetDateTime(reader.GetOrdinal("UPDATED_AT"))
                                        If updatedAt > newestTimestamp Then
                                            newestTimestamp = updatedAt
                                        End If
                                    End If
                                End While
                                trans.Commit()
                            End Using
                        End SyncLock
                        SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "BOXBARCODES")
                    End Using
                End Using
            End Using
        End Sub


        Private Function CreateBoxBarcodeUpsertCommand(sqliteConn As SQLiteConnection) As SQLiteCommand

            Const sql As String =
    "
    INSERT INTO BOXBARCODES
    (
        BARCODE,
        PRODUCT_UUID,
        PRODUCT_SERNO,
        KIOSKID,
        UPDATED_AT,
        SYNC_STATUS
    )
    VALUES
    (
        @BARCODE,
        @PRODUCT_UUID,
        @PRODUCT_SERNO,
        @KIOSKID,
        @UPDATED_AT,
        0
    )

    ON CONFLICT(BARCODE, PRODUCT_UUID, KIOSKID)

    DO UPDATE SET

        PRODUCT_SERNO = excluded.PRODUCT_SERNO,
        UPDATED_AT    = excluded.UPDATED_AT
    "

            Dim cmd As New SQLiteCommand(sql, sqliteConn)

            cmd.Parameters.Add("@BARCODE", DbType.String)
            cmd.Parameters.Add("@PRODUCT_UUID", DbType.String)
            cmd.Parameters.Add("@PRODUCT_SERNO", DbType.Int32)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)

            Return cmd

        End Function

        Private Sub ExecuteBoxBarcodeUpsert(cmd As SQLiteCommand, reader As OracleDataReader)

            cmd.Parameters("@BARCODE").Value = reader("BARCODE").ToString()
            cmd.Parameters("@PRODUCT_UUID").Value = reader("PRODUCT_UUID").ToString()

            If IsDBNull(reader("PRODUCT_SERNO")) Then
                cmd.Parameters("@PRODUCT_SERNO").Value = DBNull.Value
            Else
                cmd.Parameters("@PRODUCT_SERNO").Value = Convert.ToInt32(reader("PRODUCT_SERNO"))
            End If

            cmd.Parameters("@KIOSKID").Value = reader("KIOSKID").ToString()

            If IsDBNull(reader("UPDATED_AT")) Then
                cmd.Parameters("@UPDATED_AT").Value = DBNull.Value
            Else
                cmd.Parameters("@UPDATED_AT").Value =
            Convert.ToDateTime(reader("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss.fff")
            End If

            cmd.ExecuteNonQuery()

        End Sub

        Public Sub SyncInvoicesDet()
            Dim WhoAmI As String = "SyncInvoicesDet"
            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "INVOICES_DET")

                    Dim sql As String =
                                        "
                                        SELECT
                                            UUID,
                                            SERNO,
                                            INV_SERNO,
                                            INV_UUID,
                                            INV_PR_SERNO,
                                            PRODUCT_UUID,
                                            INV_PR_QNT,
                                            INV_PR_DESCR,
                                            INV_PR_CUR_QNT,
                                            INV_PR_DISC,
                                            INV_PR_BUY_AMT,
                                            INV_PR_SELL_AMT,
                                            INV_PR_PROFIT,
                                            EXTRA_DISC,
                                            KIOSKID,
                                            UPDATED_AT
                                        FROM INVOICES_DET
                                        WHERE KIOSKID=:KIOSKID
                                        AND UPDATED_AT>:UPDATED_AT
                                        ORDER BY UPDATED_AT
                                        "

                    Using oraCmd As New OracleCommand(sql, conn)
                        oraCmd.BindByName = True
                        oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        oraCmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = lastSync

                        Using dr = ExecuteOracleReader(oraCmd)
                            Using tr = sqliteConn.BeginTransaction()
                                Dim upsert = CreateInvoicesDetUpsert(sqliteConn)
                                upsert.Transaction = tr

                                Dim newest As DateTime = lastSync
                                While dr.Read()
                                    For i = 0 To dr.FieldCount - 1
                                        upsert.Parameters(
                                                        "@" & dr.GetName(i)
                                                        ).Value =
                                                        If(IsDBNull(dr(i)),
                                                        DBNull.Value,
                                                        dr(i))
                                    Next

                                    ExecuteSQLiteNonQuery(upsert)
                                    Dim upd = Convert.ToDateTime(dr("UPDATED_AT"))

                                    If upd > newest Then
                                        newest = upd
                                    End If
                                End While

                                tr.Commit()

                                SaveLastSync(sqliteConn, newest.AddMilliseconds(-1), "INVOICES_DET")
                            End Using
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, "")
            End Try
        End Sub

        Public Sub SyncInvoices()
            Dim WhoAmI As String = "SyncInvoices"
            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "INVOICES")

                    Dim sql As String =
                                        "
                                        SELECT
                                            UUID,
                                            SERNO,
                                            I_NUMBER,
                                            SUPPLIER_ID,
                                            TOTAL_AMT,
                                            INV_DATE,
                                            CLOSED,
                                            EXTRA_DISC,
                                            KIOSKID,
                                            UPDATED_AT
                                        FROM INVOICES
                                        WHERE KIOSKID=:KIOSKID
                                        AND UPDATED_AT>:UPDATED_AT
                                        ORDER BY UPDATED_AT
                                        "
                    Using cmdOra As New OracleCommand(sql, conn)
                        cmdOra.BindByName = True
                        cmdOra.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        cmdOra.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = lastSync
                        Using dr = ExecuteOracleReader(cmdOra)
                            Using tr = sqliteConn.BeginTransaction()
                                Dim upsert = CreateInvoicesUpsert(sqliteConn)
                                upsert.Transaction = tr

                                Dim newest As DateTime = lastSync

                                While dr.Read()
                                    For i = 0 To dr.FieldCount - 1
                                        upsert.Parameters(
                                                        "@" & dr.GetName(i)
                                                    ).Value =
                                                    If(IsDBNull(dr(i)),
                                                       DBNull.Value,
                                                       dr(i))
                                    Next

                                    ExecuteSQLiteNonQuery(upsert)
                                    Dim upd = Convert.ToDateTime(dr("UPDATED_AT"))
                                    If upd > newest Then
                                        newest = upd
                                    End If
                                End While
                                tr.Commit()

                                SaveLastSync(sqliteConn, newest.AddMilliseconds(-1), "INVOICES")
                            End Using
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, "")
            End Try
        End Sub

        Private Function CreateInvoicesDetUpsert(sqliteConn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                            "
                            INSERT INTO INVOICES_DET
                            (
                            UUID,
                            SERNO,
                            INV_SERNO,
                            INV_UUID,
                            INV_PR_SERNO,
                            PRODUCT_UUID,
                            INV_PR_QNT,
                            INV_PR_DESCR,
                            INV_PR_CUR_QNT,
                            INV_PR_DISC,
                            INV_PR_BUY_AMT,
                            INV_PR_SELL_AMT,
                            INV_PR_PROFIT,
                            EXTRA_DISC,
                            KIOSKID,
                            UPDATED_AT,
                            SYNC_STATUS
                            )

                            VALUES
                            (
                            @UUID,
                            @SERNO,
                            @INV_SERNO,
                            @INV_UUID,
                            @INV_PR_SERNO,
                            @PRODUCT_UUID,
                            @INV_PR_QNT,
                            @INV_PR_DESCR,
                            @INV_PR_CUR_QNT,
                            @INV_PR_DISC,
                            @INV_PR_BUY_AMT,
                            @INV_PR_SELL_AMT,
                            @INV_PR_PROFIT,
                            @EXTRA_DISC,
                            @KIOSKID,
                            @UPDATED_AT,
                            0
                            )


                            ON CONFLICT(UUID)

                            DO UPDATE SET

                            INV_PR_QNT=excluded.INV_PR_QNT,
                            INV_PR_DESCR=excluded.INV_PR_DESCR,
                            INV_PR_CUR_QNT=excluded.INV_PR_CUR_QNT,

                            INV_PR_DISC=excluded.INV_PR_DISC,

                            INV_PR_BUY_AMT=excluded.INV_PR_BUY_AMT,

                            INV_PR_SELL_AMT=excluded.INV_PR_SELL_AMT,

                            INV_PR_PROFIT=excluded.INV_PR_PROFIT,

                            EXTRA_DISC=excluded.EXTRA_DISC,

                            UPDATED_AT=excluded.UPDATED_AT
                            "

            Dim cmd As New SQLiteCommand(sql, sqliteConn)
            For Each p In
            {
            "UUID",
            "SERNO",
            "INV_SERNO",
            "INV_UUID",
            "INV_PR_SERNO",
            "PRODUCT_UUID",
            "INV_PR_QNT",
            "INV_PR_DESCR",
            "INV_PR_CUR_QNT",
            "INV_PR_DISC",
            "INV_PR_BUY_AMT",
            "INV_PR_SELL_AMT",
            "INV_PR_PROFIT",
            "EXTRA_DISC",
            "KIOSKID",
            "UPDATED_AT"
            }

                cmd.Parameters.Add("@" & p, DbType.Object)
            Next
            Return cmd
        End Function

        Public Sub UploadInvoicesDet()
            Dim sql As String =
                                "
                                SELECT *
                                FROM INVOICES_DET
                                WHERE SYNC_STATUS=1
                                AND KIOSKID=@KIOSKID
                                "
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadSingleInvoiceDet(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSingleInvoiceDet(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)
            Dim WhoAmI As String = "SqliteModule.UploadSingleInvoiceDet"
            Dim sql As String =
                                "
                                MERGE INTO INVOICES_DET d

                                USING
                                (
                                SELECT :UUID UUID FROM dual
                                ) src

                                ON
                                (
                                d.UUID=src.UUID
                                )

                                WHEN MATCHED THEN UPDATE SET

                                d.INV_PR_QNT=:INV_PR_QNT,
                                d.INV_PR_DESCR=:INV_PR_DESCR,
                                d.INV_PR_CUR_QNT=:INV_PR_CUR_QNT,
                                d.INV_PR_DISC=:INV_PR_DISC,
                                d.INV_PR_BUY_AMT=:INV_PR_BUY_AMT,
                                d.INV_PR_SELL_AMT=:INV_PR_SELL_AMT,
                                d.INV_PR_PROFIT=:INV_PR_PROFIT,
                                d.EXTRA_DISC=:EXTRA_DISC,
                                d.UPDATED_AT=:UPDATED_AT


                                WHEN NOT MATCHED THEN INSERT
                                (
                                UUID,
                                SERNO,
                                INV_SERNO,
                                INV_UUID,
                                INV_PR_SERNO,
                                PRODUCT_UUID,
                                INV_PR_QNT,
                                INV_PR_DESCR,
                                INV_PR_CUR_QNT,
                                INV_PR_DISC,
                                INV_PR_BUY_AMT,
                                INV_PR_SELL_AMT,
                                INV_PR_PROFIT,
                                EXTRA_DISC,
                                KIOSKID,
                                UPDATED_AT
                                )

                                VALUES
                                (
                                :UUID,
                                :SERNO,
                                :INV_SERNO,
                                :INV_UUID,
                                :INV_PR_SERNO,
                                :PRODUCT_UUID,
                                :INV_PR_QNT,
                                :INV_PR_DESCR,
                                :INV_PR_CUR_QNT,
                                :INV_PR_DISC,
                                :INV_PR_BUY_AMT,
                                :INV_PR_SELL_AMT,
                                :INV_PR_PROFIT,
                                :EXTRA_DISC,
                                :KIOSKID,
                                :UPDATED_AT
                                )
                                "

            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = dr("UUID").ToString()
                cmd.Parameters.Add("SERNO", OracleDbType.Int32).Value = Convert.ToInt32(dr("SERNO"))
                'Lookup Oracle invoice SERNO from UUID
                cmd.Parameters.Add("INV_SERNO", OracleDbType.Int32).Value = GetInvoiceSernoByUUID(dr("INV_UUID").ToString())
                cmd.Parameters.Add("INV_UUID", OracleDbType.Varchar2).Value = dr("INV_UUID").ToString()
                'Lookup Oracle product SERNO from UUID
                cmd.Parameters.Add("INV_PR_SERNO", OracleDbType.Int32).Value = GetProductSernoByUUID(dr("PRODUCT_UUID").ToString())
                cmd.Parameters.Add("PRODUCT_UUID", OracleDbType.Varchar2).Value = dr("PRODUCT_UUID").ToString()
                cmd.Parameters.Add("INV_PR_QNT", OracleDbType.Int32).Value = Convert.ToInt32(dr("INV_PR_QNT"))
                cmd.Parameters.Add("INV_PR_DESCR", OracleDbType.Varchar2).Value = dr("INV_PR_DESCR").ToString()
                cmd.Parameters.Add("INV_PR_CUR_QNT", OracleDbType.Int32).Value = Convert.ToInt32(dr("INV_PR_CUR_QNT"))
                cmd.Parameters.Add("INV_PR_DISC", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("INV_PR_DISC"))
                cmd.Parameters.Add("INV_PR_BUY_AMT", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("INV_PR_BUY_AMT"))
                cmd.Parameters.Add("INV_PR_SELL_AMT", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("INV_PR_SELL_AMT"))
                cmd.Parameters.Add("INV_PR_PROFIT", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("INV_PR_PROFIT"))
                If IsDBNull(dr("EXTRA_DISC")) Then
                    cmd.Parameters.Add("EXTRA_DISC", OracleDbType.Decimal).Value = DBNull.Value
                Else
                    cmd.Parameters.Add("EXTRA_DISC", OracleDbType.Decimal).Value = Decimal.Parse(dr("EXTRA_DISC").ToString(), Globalization.CultureInfo.InvariantCulture)
                End If
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")))
                Try
                    ExecuteOracleNonQueryWithRetry(cmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                    Exit Sub
                End Try

            End Using
            MarkInvoiceDetSynced(sqliteConn, dr("UUID").ToString())
        End Sub

        Private Function GetInvoiceSernoByUUID(invoiceUUID As String) As Integer
            Using cmd As New OracleCommand("SELECT SERNO FROM INVOICES WHERE UUID=:UUID", conn)
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = invoiceUUID
                Return Convert.ToInt32(cmd.ExecuteScalar())
            End Using
        End Function

        Private Function GetProductSernoByUUID(productUUID As String) As Integer
            Using cmd As New OracleCommand("SELECT SERNO FROM PRODUCTS WHERE UUID=:UUID", conn)
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = productUUID
                Return Convert.ToInt32(cmd.ExecuteScalar())
            End Using
        End Function

        Private Sub MarkInvoiceDetSynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                                "
                                UPDATE INVOICES_DET
                                SET SYNC_STATUS=0
                                WHERE UUID=@UUID
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Private Function CreateInvoicesUpsert(sqliteConn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO INVOICES
                                (
                                UUID,
                                SERNO,
                                I_NUMBER,
                                SUPPLIER_ID,
                                TOTAL_AMT,
                                INV_DATE,
                                CLOSED,
                                EXTRA_DISC,
                                KIOSKID,
                                UPDATED_AT,
                                SYNC_STATUS
                                )
                                VALUES
                                (
                                @UUID,
                                @SERNO,
                                @I_NUMBER,
                                @SUPPLIER_ID,
                                @TOTAL_AMT,
                                @INV_DATE,
                                @CLOSED,
                                @EXTRA_DISC,
                                @KIOSKID,
                                @UPDATED_AT,
                                0
                                )

                                ON CONFLICT(UUID)

                                DO UPDATE SET

                                SERNO=excluded.SERNO,
                                I_NUMBER=excluded.I_NUMBER,
                                SUPPLIER_ID=excluded.SUPPLIER_ID,
                                TOTAL_AMT=excluded.TOTAL_AMT,
                                INV_DATE=excluded.INV_DATE,
                                CLOSED=excluded.CLOSED,
                                EXTRA_DISC=excluded.EXTRA_DISC,
                                UPDATED_AT=excluded.UPDATED_AT
                                "

            Dim cmd As New SQLiteCommand(sql, sqliteConn)
            For Each p In
            {
            "UUID",
            "SERNO",
            "I_NUMBER",
            "SUPPLIER_ID",
            "TOTAL_AMT",
            "INV_DATE",
            "CLOSED",
            "EXTRA_DISC",
            "KIOSKID",
            "UPDATED_AT"
            }

                cmd.Parameters.Add("@" & p, DbType.Object)
            Next
            Return cmd
        End Function

        Public Sub UploadInvoices()

            Dim sql As String =
                                "
                                SELECT *
                                FROM INVOICES
                                WHERE SYNC_STATUS=1
                                AND KIOSKID=@KIOSKID
                                "

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadSingleInvoice(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSingleInvoice(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)
            Dim WhoAmI As String = "UploadSingleInvoice"
            Dim sql As String =
                            "
                            MERGE INTO INVOICES i

                            USING
                            (
                            SELECT :UUID UUID FROM dual
                            ) src

                            ON
                            (
                            i.UUID = src.UUID
                            )


                            WHEN MATCHED THEN UPDATE SET

                            i.I_NUMBER=:I_NUMBER,
                            i.SUPPLIER_ID=:SUPPLIER_ID,
                            i.TOTAL_AMT=:TOTAL_AMT,
                            i.INV_DATE=:INV_DATE,
                            i.CLOSED=:CLOSED,
                            i.EXTRA_DISC=:EXTRA_DISC,
                            i.UPDATED_AT=:UPDATED_AT


                            WHEN NOT MATCHED THEN INSERT
                            (
                            UUID,
                            SERNO,
                            I_NUMBER,
                            SUPPLIER_ID,
                            TOTAL_AMT,
                            INV_DATE,
                            CLOSED,
                            EXTRA_DISC,
                            KIOSKID,
                            UPDATED_AT
                            )

                            VALUES
                            (
                            :UUID,
                            invoicesSeq.NEXTVAL,
                            :I_NUMBER,
                            :SUPPLIER_ID,
                            :TOTAL_AMT,
                            :INV_DATE,
                            :CLOSED,
                            :EXTRA_DISC,
                            :KIOSKID,
                            :UPDATED_AT
                            )
                            "

            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = dr("UUID").ToString()
                cmd.Parameters.Add("I_NUMBER", OracleDbType.Varchar2).Value = dr("I_NUMBER").ToString()
                cmd.Parameters.Add("SUPPLIER_ID", OracleDbType.Varchar2).Value = dr("SUPPLIER_ID").ToString()
                cmd.Parameters.Add("TOTAL_AMT", OracleDbType.Decimal).Value = If(IsDBNull(dr("TOTAL_AMT")), DBNull.Value, Convert.ToDecimal(dr("TOTAL_AMT")))
                cmd.Parameters.Add("INV_DATE", OracleDbType.Varchar2).Value = If(IsDBNull(dr("INV_DATE")), DBNull.Value, dr("INV_DATE").ToString())
                cmd.Parameters.Add("CLOSED", OracleDbType.Int32).Value = If(IsDBNull(dr("CLOSED")), 0, Convert.ToInt32(dr("CLOSED")))
                cmd.Parameters.Add("EXTRA_DISC", OracleDbType.Decimal).Value = If(IsDBNull(dr("EXTRA_DISC")), 0D, Convert.ToDecimal(dr("EXTRA_DISC")))
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")))
                Try
                    ExecuteOracleNonQueryWithRetry(cmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, sql)
                    Exit Sub
                End Try
            End Using
            MarkInvoiceSynced(sqliteConn, dr("UUID").ToString())
        End Sub

        Private Sub MarkInvoiceSynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                                "
                                UPDATE INVOICES
                                SET SYNC_STATUS=0
                                WHERE UUID=@UUID
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub SyncZReport()
            Dim WhoAmI As String = "SyncZReport"
            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "Z_REPORT")
                    Dim sql As String =
                                        "
                                        SELECT
                                            Z_UUID,
                                            Z_DATE,
                                            Z_SEQ,
                                            TOTAL_RECEIPTS,
                                            TOTAL_AMOUNT0,
                                            TOTAL_AMOUNT3,
                                            TOTAL_AMOUNT5,
                                            TOTAL_AMOUNT19,
                                            TOTAL_AMOUNT,
                                            KIOSKID,
                                            UPDATED_AT
                                        FROM Z_REPORT
                                        WHERE KIOSKID=:KIOSKID AND Z_DATE >= ADD_MONTHS(TRUNC(SYSDATE), -12)
                                        AND UPDATED_AT>:UPDATED_AT
                                        ORDER BY UPDATED_AT
                                        "
                    Using oraCmd As New OracleCommand(sql, conn)
                        oraCmd.BindByName = True
                        oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        oraCmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = lastSync
                        Using dr = ExecuteOracleReader(oraCmd)
                            Using tr = sqliteConn.BeginTransaction()
                                Dim upsert = CreateZReportUpsert(sqliteConn)
                                upsert.Transaction = tr
                                Dim newest As DateTime = lastSync

                                While dr.Read()
                                    For i = 0 To dr.FieldCount - 1
                                        Dim col As String = dr.GetName(i)

                                        If IsDBNull(dr(i)) Then
                                            upsert.Parameters("@" & col).Value = DBNull.Value
                                        ElseIf col = "Z_DATE" Then
                                            Dim dt As DateTime = Convert.ToDateTime(dr("Z_DATE"))
                                            ' Match the existing SQLite format:
                                            upsert.Parameters("@Z_DATE").Value = FormatZDate(dt)
                                        Else
                                            upsert.Parameters("@" & col).Value = dr(i)
                                        End If
                                    Next

                                    Try
                                        ExecuteSQLiteNonQuery(upsert)
                                    Catch ex As Exception

                                        CreateExceptionFile(
        "SyncZReport" & vbCrLf &
        "Z_UUID      = " & dr("Z_UUID").ToString() & vbCrLf &
        "KIOSKID     = " & dr("KIOSKID").ToString() & vbCrLf &
        "Z_DATE      = " & dr("Z_DATE").ToString() & vbCrLf &
        "UPDATED_AT  = " & dr("UPDATED_AT").ToString() & vbCrLf &
        ex.ToString(),
        sql)

                                        Throw

                                    End Try

                                    Dim upd = Convert.ToDateTime(dr("UPDATED_AT"))
                                    If upd > newest Then
                                        newest = upd
                                    End If
                                End While
                                tr.Commit()

                                SaveLastSync(sqliteConn, newest.AddMilliseconds(-1), "Z_REPORT")
                            End Using
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, "")
            End Try
        End Sub

        Private Function CreateZReportUpsert(sqliteConn As SQLiteConnection) As SQLiteCommand

            Dim sql As String =
    "
    INSERT INTO Z_REPORT
    (
        Z_UUID,
        Z_DATE,
        Z_SEQ,
        TOTAL_RECEIPTS,
        TOTAL_AMOUNT0,
        TOTAL_AMOUNT3,
        TOTAL_AMOUNT5,
        TOTAL_AMOUNT19,
        TOTAL_AMOUNT,
        KIOSKID,
        UPDATED_AT,
        SYNC_STATUS
    )
    VALUES
    (
        @Z_UUID,
        @Z_DATE,
        @Z_SEQ,
        @TOTAL_RECEIPTS,
        @TOTAL_AMOUNT0,
        @TOTAL_AMOUNT3,
        @TOTAL_AMOUNT5,
        @TOTAL_AMOUNT19,
        @TOTAL_AMOUNT,
        @KIOSKID,
        @UPDATED_AT,
        0
    )

    ON CONFLICT(KIOSKID, Z_DATE)

    DO UPDATE SET

        Z_UUID          = excluded.Z_UUID,
        Z_SEQ           = excluded.Z_SEQ,
        TOTAL_RECEIPTS  = excluded.TOTAL_RECEIPTS,

        TOTAL_AMOUNT0   = excluded.TOTAL_AMOUNT0,
        TOTAL_AMOUNT3   = excluded.TOTAL_AMOUNT3,
        TOTAL_AMOUNT5   = excluded.TOTAL_AMOUNT5,
        TOTAL_AMOUNT19  = excluded.TOTAL_AMOUNT19,

        TOTAL_AMOUNT    = excluded.TOTAL_AMOUNT,

        UPDATED_AT      = excluded.UPDATED_AT,
        SYNC_STATUS     = 0
    "

            Dim cmd As New SQLiteCommand(sql, sqliteConn)

            For Each p In {
        "Z_UUID",
        "Z_DATE",
        "Z_SEQ",
        "TOTAL_RECEIPTS",
        "TOTAL_AMOUNT0",
        "TOTAL_AMOUNT3",
        "TOTAL_AMOUNT5",
        "TOTAL_AMOUNT19",
        "TOTAL_AMOUNT",
        "KIOSKID",
        "UPDATED_AT"
    }
                cmd.Parameters.Add("@" & p, DbType.Object)
            Next

            Return cmd

        End Function

        Public Sub SyncXReport()

            Dim WhoAmI As String = "SyncXReport"
            Dim lastSync As DateTime = GetLastSyncValue("X_REPORT_LAST_SYNC")

            Dim sql As String =
"
SELECT
    UUID,
    USER_ID,
    FROM_DATE,
    TO_DATE,
    TOTAL_RECEIPTS,
    TOTAL_AMT,
    TOTAL5PERCENT,
    TOTAL19PERCENT,
    INITIAL_AMT,
    FINAL_AMT,
    PAYMENTS,
    CREATED_ON,
    TOTAL0PERCENT,
    AMOUNT_LAXEIA,
    INITIALAMTLAXEIA,
    AMOUNTVISA,
    FINALAMTLAXEIA,
    DESCRIPTION,
    TOTAL3PERCENT,
    KIOSKID,
    UPDATED_AT
FROM X_REPORT
WHERE KIOSKID=:KIOSKID
AND CREATED_ON >= ADD_MONTHS(TRUNC(SYSDATE), -12)
AND UPDATED_AT>:UPDATED_AT
ORDER BY UPDATED_AT
"

            Try

                Using oraCmd As New OracleCommand(sql, conn)

                    oraCmd.BindByName = True
                    oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oraCmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = lastSync

                    Using dr = ExecuteOracleReader(oraCmd)

                        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")

                            sqliteConn.Open()

                            Using tr = sqliteConn.BeginTransaction()

                                Dim upsert = CreateXReportUpsert(sqliteConn)
                                upsert.Transaction = tr

                                Dim newest = lastSync

                                Dim rowCount As Integer = 0

                                While dr.Read()

                                    rowCount += 1

                                    If rowCount Mod 100 = 0 Then
                                        Debug.WriteLine("Reading row " & rowCount)
                                    End If

                                    Try

                                        For i = 0 To dr.FieldCount - 1

                                            upsert.Parameters("@" & dr.GetName(i)).Value =
                                        If(IsDBNull(dr(i)),
                                           DBNull.Value,
                                           dr(i))

                                        Next

                                        ExecuteSQLiteNonQuery(upsert)

                                        Dim upd = Convert.ToDateTime(dr("UPDATED_AT"))

                                        If upd > newest Then
                                            newest = upd
                                        End If

                                    Catch ex As Exception

                                        Debug.WriteLine("FAILED ROW : " & rowCount)
                                        Debug.WriteLine("UUID       : " & dr("UUID").ToString())
                                        Debug.WriteLine("UPDATED_AT : " & dr("UPDATED_AT").ToString())
                                        Debug.WriteLine("MESSAGE    : " & ex.ToString())

                                        Throw

                                    End Try

                                End While

                                Debug.WriteLine("Finished. Rows read = " & rowCount)

                                tr.Commit()

                                SaveLastSync(sqliteConn, newest.AddMilliseconds(-1), "X_REPORT")
                            End Using
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                Debug.WriteLine(ex.ToString())
                CreateExceptionFile(WhoAmI & ": " & ex.ToString(), sql)
            End Try
        End Sub

        Private Function CreateXReportUpsert(sqliteConn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO X_REPORT
                                (
                                UUID,
                                USER_ID,
                                FROM_DATE,
                                TO_DATE,
                                TOTAL_RECEIPTS,
                                TOTAL_AMT,
                                TOTAL5PERCENT,
                                TOTAL19PERCENT,
                                INITIAL_AMT,
                                FINAL_AMT,
                                PAYMENTS,
                                CREATED_ON,
                                TOTAL0PERCENT,
                                AMOUNT_LAXEIA,
                                INITIALAMTLAXEIA,
                                AMOUNTVISA,
                                FINALAMTLAXEIA,
                                DESCRIPTION,
                                TOTAL3PERCENT,
                                KIOSKID,
                                UPDATED_AT,
                                SYNC_STATUS
                                )
                                VALUES
                                (
                                @UUID,
                                @USER_ID,
                                @FROM_DATE,
                                @TO_DATE,
                                @TOTAL_RECEIPTS,
                                @TOTAL_AMT,
                                @TOTAL5PERCENT,
                                @TOTAL19PERCENT,
                                @INITIAL_AMT,
                                @FINAL_AMT,
                                @PAYMENTS,
                                @CREATED_ON,
                                @TOTAL0PERCENT,
                                @AMOUNT_LAXEIA,
                                @INITIALAMTLAXEIA,
                                @AMOUNTVISA,
                                @FINALAMTLAXEIA,
                                @DESCRIPTION,
                                @TOTAL3PERCENT,
                                @KIOSKID,
                                @UPDATED_AT,
                                0
                                )


                                ON CONFLICT
                                (
                                    UUID
                                )

                                DO UPDATE SET

                                TOTAL_RECEIPTS=excluded.TOTAL_RECEIPTS,
                                TOTAL_AMT=excluded.TOTAL_AMT,
                                FINAL_AMT=excluded.FINAL_AMT,
                                PAYMENTS=excluded.PAYMENTS,
                                DESCRIPTION=excluded.DESCRIPTION,
                                UPDATED_AT=excluded.UPDATED_AT
                                "

            Dim cmd As New SQLiteCommand(sql, sqliteConn)
            For Each p In
                        {
                        "UUID",
                        "USER_ID",
                        "FROM_DATE",
                        "TO_DATE",
                        "TOTAL_RECEIPTS",
                        "TOTAL_AMT",
                        "TOTAL5PERCENT",
                        "TOTAL19PERCENT",
                        "INITIAL_AMT",
                        "FINAL_AMT",
                        "PAYMENTS",
                        "CREATED_ON",
                        "TOTAL0PERCENT",
                        "AMOUNT_LAXEIA",
                        "INITIALAMTLAXEIA",
                        "AMOUNTVISA",
                        "FINALAMTLAXEIA",
                        "DESCRIPTION",
                        "TOTAL3PERCENT",
                        "KIOSKID",
                        "UPDATED_AT"
                        }

                cmd.Parameters.Add("@" & p, DbType.Object)
            Next
            Return cmd
        End Function
        Public Sub UploadProducts()
            Dim WhoAmI As String = "UploadProducts"
            Dim sql As String =
                                "
                                SELECT *
                                FROM PRODUCTS
                                WHERE SYNC_STATUS = 1
                                AND KIOSKID=@KIOSKID
                                "
            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        Using dr As SQLiteDataReader = cmd.ExecuteReader()
                            While dr.Read()
                                UploadSingleProduct(sqliteConn, dr)
                            End While
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
            End Try
        End Sub

        Private Sub UploadSingleProduct(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)
            Dim WhoAmI As String = "UploadSingleProduct"

            '----------------------------------------
            ' Helper Functions
            '----------------------------------------
            Dim SafeString As Func(Of Object, Object) =
                Function(v)
                    If v Is Nothing OrElse IsDBNull(v) Then
                        Return DBNull.Value
                    End If

                    Dim s = v.ToString.Trim()

                    If s = "" Then
                        Return DBNull.Value
                    End If

                    Return s
                End Function

            Dim SafeInt As Func(Of Object, Object) =
                Function(v)
                    If v Is Nothing OrElse IsDBNull(v) Then
                        Return DBNull.Value
                    End If

                    Dim s = v.ToString.Trim()

                    If s = "" Then
                        Return DBNull.Value
                    End If

                    Dim n As Integer

                    If Integer.TryParse(s, n) Then
                        Return n
                    End If

                    Return DBNull.Value
                End Function

            Dim SafeDecimal As Func(Of Object, Object) =
                Function(v)
                    If v Is Nothing OrElse IsDBNull(v) Then
                        Return DBNull.Value
                    End If

                    Dim s = v.ToString.Trim()

                    If s = "" Then
                        Return DBNull.Value
                    End If

                    Dim d As Decimal

                    If Decimal.TryParse(s,
                                        Globalization.NumberStyles.Any,
                                        Globalization.CultureInfo.InvariantCulture,
                                        d) Then

                        Return d
                    End If

                    If Decimal.TryParse(s, d) Then
                        Return d
                    End If

                    Return DBNull.Value
                End Function

            Dim SafeDate As Func(Of Object, Object) =
                Function(v)
                    If v Is Nothing OrElse IsDBNull(v) Then
                        Return DBNull.Value
                    End If

                    Dim s = v.ToString.Trim()

                    If s = "" Then
                        Return DBNull.Value
                    End If

                    Dim dt As DateTime

                    If DateTime.TryParse(s, dt) Then
                        Return dt
                    End If

                    Return DBNull.Value
                End Function

            '----------------------------------------
            ' Get Oracle SERNO
            '----------------------------------------

            '----------------------------------------
            ' Get Oracle SERNO using UUID
            '----------------------------------------

            Dim oracleSerno As Object = DBNull.Value

            Using sernoCmd As New OracleCommand("
                                                SELECT SERNO
                                                FROM PRODUCTS
                                                WHERE UUID = :UUID", conn)

                sernoCmd.BindByName = True
                sernoCmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = dr("UUID").ToString()

                Dim result = sernoCmd.ExecuteScalar()
                If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                    oracleSerno = Convert.ToInt32(result)
                End If
            End Using

            If oracleSerno Is DBNull.Value Then
                Using seqCmd As New OracleCommand("SELECT PRODUCTSSEQ.NEXTVAL FROM DUAL", conn)
                    oracleSerno = Convert.ToInt32(seqCmd.ExecuteScalar())
                End Using
            End If

            Const sql As String =
    "
    MERGE INTO PRODUCTS p

    USING
    (
        SELECT :UUID UUID
        FROM DUAL
    ) src

    ON
    (
        p.UUID = src.UUID
    )

    WHEN MATCHED THEN

    UPDATE SET

        p.DESCRIPTION = :DESCRIPTION,

        p.MIN_QUANTITY = :MIN_QUANTITY,
        p.AVAIL_QUANTITY = :AVAIL_QUANTITY,

        p.ALERT_ON_MIN = :ALERT_ON_MIN,
        p.EXPIRY_DATE = :EXPIRY_DATE,
        p.ALERT_ON_EXPIRY = :ALERT_ON_EXPIRY,
        p.ALERT_DATE = :ALERT_DATE,

        p.BUY_AMT = :BUY_AMT,
        p.SELL_AMT = :SELL_AMT,

        p.CATEGORY_ID = :CATEGORY_ID,
        p.SUPPLIER_ID = :SUPPLIER_ID,

        p.NOTES = :NOTES,

        p.STOCK_QUANTITY = :STOCK_QUANTITY,

        p.PROFIT_PERCENT = :PROFIT_PERCENT,
        p.AMT_PROFIT = :AMT_PROFIT,

        p.OFFER = :OFFER,
        p.OFFER_TYPE = :OFFER_TYPE,
        p.OFFER_X = :OFFER_X,
        p.OFFER_Y = :OFFER_Y,
        p.OFFER_DISC = :OFFER_DISC,
        p.OFFER_AT = :OFFER_AT,

        p.LASTMODIFIEDBY = :LASTMODIFIEDBY,
        p.LASTMODIFIEDSCREEN = :LASTMODIFIEDSCREEN,

        p.VATTYPE_ID = :VATTYPE_ID,

        p.ISBOX = :ISBOX,
        p.BOX_QNT = :BOX_QNT,

        p.OFFERFROMDATE = :OFFERFROMDATE,
        p.OFFERTODATE = :OFFERTODATE,

        p.BUY_AMT_NO_VAT = :BUY_AMT_NO_VAT,
        p.BUY_AMT_NEW = :BUY_AMT_NEW,

        p.KIOSKID = :KIOSKID,
        p.UPDATED_AT = :UPDATED_AT

    WHEN NOT MATCHED THEN

    INSERT
    (
        UUID,
        SERNO,

        DESCRIPTION,

        MIN_QUANTITY,
        AVAIL_QUANTITY,

        ALERT_ON_MIN,
        EXPIRY_DATE,
        ALERT_ON_EXPIRY,
        ALERT_DATE,

        BUY_AMT,
        SELL_AMT,

        CATEGORY_ID,
        SUPPLIER_ID,

        NOTES,

        STOCK_QUANTITY,

        PROFIT_PERCENT,
        AMT_PROFIT,

        OFFER,
        OFFER_TYPE,
        OFFER_X,
        OFFER_Y,
        OFFER_DISC,
        OFFER_AT,

        LASTMODIFIEDBY,
        LASTMODIFIEDSCREEN,

        VATTYPE_ID,

        ISBOX,
        BOX_QNT,

        OFFERFROMDATE,
        OFFERTODATE,

        BUY_AMT_NO_VAT,
        BUY_AMT_NEW,

        KIOSKID,
        UPDATED_AT
    )

    VALUES
    (
        :UUID,
        :SERNO,

        :DESCRIPTION,

        :MIN_QUANTITY,
        :AVAIL_QUANTITY,

        :ALERT_ON_MIN,
        :EXPIRY_DATE,
        :ALERT_ON_EXPIRY,
        :ALERT_DATE,

        :BUY_AMT,
        :SELL_AMT,

        :CATEGORY_ID,
        :SUPPLIER_ID,

        :NOTES,

        :STOCK_QUANTITY,

        :PROFIT_PERCENT,
        :AMT_PROFIT,

        :OFFER,
        :OFFER_TYPE,
        :OFFER_X,
        :OFFER_Y,
        :OFFER_DISC,
        :OFFER_AT,

        :LASTMODIFIEDBY,
        :LASTMODIFIEDSCREEN,

        :VATTYPE_ID,

        :ISBOX,
        :BOX_QNT,

        :OFFERFROMDATE,
        :OFFERTODATE,

        :BUY_AMT_NO_VAT,
        :BUY_AMT_NEW,

        :KIOSKID,
        :UPDATED_AT
    )
    "
            Try
                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    '--------------------------------------------------
                    ' Primary Keys
                    '--------------------------------------------------
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = SafeString(dr("UUID"))
                    cmd.Parameters.Add("SERNO", OracleDbType.Int32).Value = oracleSerno

                    '--------------------------------------------------
                    ' Product Details
                    '--------------------------------------------------
                    cmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value = SafeString(dr("DESCRIPTION"))
                    cmd.Parameters.Add("CATEGORY_ID", OracleDbType.Varchar2).Value = SafeString(dr("CATEGORY_ID"))
                    cmd.Parameters.Add("SUPPLIER_ID", OracleDbType.Varchar2).Value = SafeString(dr("SUPPLIER_ID"))
                    cmd.Parameters.Add("VATTYPE_ID", OracleDbType.Varchar2).Value = SafeString(dr("VATTYPE_ID"))
                    cmd.Parameters.Add("NOTES", OracleDbType.Varchar2).Value = If(dr("NOTES") Is DBNull.Value, "", dr("NOTES").ToString())

                    '--------------------------------------------------
                    ' Prices
                    '--------------------------------------------------
                    cmd.Parameters.Add("BUY_AMT", OracleDbType.Decimal).Value = SafeDecimal(dr("BUY_AMT"))
                    cmd.Parameters.Add("BUY_AMT_NO_VAT", OracleDbType.Decimal).Value = SafeDecimal(dr("BUY_AMT_NO_VAT"))
                    cmd.Parameters.Add("BUY_AMT_NEW", OracleDbType.Decimal).Value = SafeDecimal(dr("BUY_AMT_NEW"))
                    cmd.Parameters.Add("SELL_AMT", OracleDbType.Decimal).Value = SafeDecimal(dr("SELL_AMT"))
                    cmd.Parameters.Add("AMT_PROFIT", OracleDbType.Decimal).Value = SafeDecimal(dr("AMT_PROFIT"))
                    cmd.Parameters.Add("PROFIT_PERCENT", OracleDbType.Decimal).Value = SafeDecimal(dr("PROFIT_PERCENT"))

                    '--------------------------------------------------
                    ' Quantities
                    '--------------------------------------------------
                    cmd.Parameters.Add("MIN_QUANTITY", OracleDbType.Int32).Value = SafeInt(dr("MIN_QUANTITY"))
                    cmd.Parameters.Add("AVAIL_QUANTITY", OracleDbType.Int32).Value = SafeInt(dr("AVAIL_QUANTITY"))
                    cmd.Parameters.Add("STOCK_QUANTITY", OracleDbType.Int32).Value = SafeInt(dr("STOCK_QUANTITY"))

                    '--------------------------------------------------
                    ' Alerts
                    '--------------------------------------------------
                    cmd.Parameters.Add("ALERT_ON_MIN", OracleDbType.Int32).Value = SafeInt(dr("ALERT_ON_MIN"))
                    cmd.Parameters.Add("ALERT_ON_EXPIRY", OracleDbType.Int32).Value = SafeInt(dr("ALERT_ON_EXPIRY"))
                    cmd.Parameters.Add("EXPIRY_DATE", OracleDbType.TimeStamp).Value = SafeDate(dr("EXPIRY_DATE"))
                    cmd.Parameters.Add("ALERT_DATE", OracleDbType.TimeStamp).Value = SafeDate(dr("ALERT_DATE"))

                    '--------------------------------------------------
                    ' Offers
                    '--------------------------------------------------
                    cmd.Parameters.Add("OFFER", OracleDbType.Int32).Value = SafeInt(dr("OFFER"))
                    cmd.Parameters.Add("OFFER_TYPE", OracleDbType.Int32).Value = SafeInt(dr("OFFER_TYPE"))
                    cmd.Parameters.Add("OFFER_X", OracleDbType.Int32).Value = SafeInt(dr("OFFER_X"))
                    cmd.Parameters.Add("OFFER_Y", OracleDbType.Int32).Value = SafeInt(dr("OFFER_Y"))
                    cmd.Parameters.Add("OFFER_DISC", OracleDbType.Decimal).Value = SafeDecimal(dr("OFFER_DISC"))
                    cmd.Parameters.Add("OFFER_AT", OracleDbType.Int32).Value = SafeInt(dr("OFFER_AT"))
                    cmd.Parameters.Add("OFFERFROMDATE", OracleDbType.TimeStamp).Value = SafeDate(dr("OFFERFROMDATE"))
                    cmd.Parameters.Add("OFFERTODATE", OracleDbType.TimeStamp).Value = SafeDate(dr("OFFERTODATE"))

                    '--------------------------------------------------
                    ' Box Products
                    '--------------------------------------------------
                    cmd.Parameters.Add("ISBOX", OracleDbType.Int32).Value = SafeInt(dr("ISBOX"))
                    cmd.Parameters.Add("BOX_QNT", OracleDbType.Int32).Value = SafeInt(dr("BOX_QNT"))

                    '--------------------------------------------------
                    ' Audit
                    '--------------------------------------------------
                    cmd.Parameters.Add("LASTMODIFIEDBY", OracleDbType.Varchar2).Value = SafeString(dr("LASTMODIFIEDBY"))
                    cmd.Parameters.Add("LASTMODIFIEDSCREEN", OracleDbType.Int32).Value = SafeInt(dr("LASTMODIFIEDSCREEN"))
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = SafeString(dr("KIOSKID"))
                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = SafeDate(dr("UPDATED_AT"))
                    '--------------------------------------------------
                    ' Debug Parameters
                    '--------------------------------------------------
#If DEBUG Then
                    For Each p As OracleParameter In cmd.Parameters

                        Debug.WriteLine(
                    $"{p.ParameterName} [{p.OracleDbType}] = " &
                    If(p.Value Is DBNull.Value,
                       "NULL",
                       p.Value.ToString()))
                    Next
#End If

                    '--------------------------------------------------
                    ' Execute MERGE
                    '--------------------------------------------------
                    Try
                        Try
                            ExecuteOracleNonQueryWithRetry(cmd)
                            MarkProductSynced(sqliteConn, dr("UUID").ToString())
                        Catch ex As Exception
                            CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                        End Try
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                    End Try
                End Using
            Catch ex As Exception
                Dim sb As New System.Text.StringBuilder()
                sb.AppendLine("UploadSingleProduct failed")
                sb.AppendLine()
                Try
                    sb.AppendLine("UUID = " & dr("UUID").ToString())
                Catch
                End Try
                sb.AppendLine()
                sb.AppendLine("SQLite values:")
                sb.AppendLine("----------------------------")
                Try
                    For i As Integer = 0 To dr.FieldCount - 1
                        Dim value As String = "NULL"
                        If Not dr.IsDBNull(i) Then
                            value = dr(i).ToString()
                        End If
                        sb.AppendLine(dr.GetName(i) & " = " & value)
                    Next
                Catch
                End Try
                sb.AppendLine()
                sb.AppendLine("Exception:")
                sb.AppendLine(ex.ToString())
                CreateExceptionFile(WhoAmI + " " + sb.ToString(), sql)
                MessageBox.Show(ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub MarkProductSynced(sqliteConn As SQLiteConnection, productUUID As String)

            Const sql As String =
            "
            UPDATE PRODUCTS
            SET
                SYNC_STATUS = 0
            WHERE UUID = @UUID
            "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", productUUID)
                cmd.ExecuteNonQuery()
            End Using
        End Sub

        Public Sub UploadBoxBarcodes()
            Const sql As String =
                                "
                                SELECT DISTINCT PRODUCT_UUID
                                FROM BOXBARCODES
                                WHERE SYNC_STATUS = 1
                                  AND KIOSKID = @KIOSKID
                                "

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadSingleProductBoxBarcodes(sqliteConn, dr("PRODUCT_UUID").ToString())
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSingleProductBoxBarcodes(sqliteConn As SQLiteConnection, productUUID As String)
            Dim WhoAmI As String = "UploadSingleProductBoxBarcodes"
            '1. Delete Oracle rows
            Using cmd As New OracleCommand("DELETE FROM BOXBARCODES WHERE PRODUCT_UUID=:UUID", conn)
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = productUUID
                ExecuteOracleNonQueryWithRetry(cmd)
            End Using

            '2. Read SQLite rows for this product
            Const sql As String =
                                "
                                SELECT *
                                FROM BOXBARCODES
                                WHERE PRODUCT_UUID=@UUID
                                  AND KIOSKID=@KIOSKID
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", productUUID)
                cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                Using dr = cmd.ExecuteReader()
                    While dr.Read()
                        InsertSingleBoxBarcode(dr)
                    End While
                End Using
            End Using

            '3. Mark them all synced
            Using cmd As New SQLiteCommand(
                                            "
                                            UPDATE BOXBARCODES
                                               SET SYNC_STATUS=0
                                             WHERE PRODUCT_UUID=@UUID
                                               AND KIOSKID=@KIOSKID",
                                        sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", productUUID)
                cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                Try
                    SyncLock SQLiteWriteLock
                        cmd.ExecuteNonQuery()
                    End SyncLock
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, sql)
                End Try
            End Using
        End Sub

        Private Sub InsertSingleBoxBarcode(dr As SQLiteDataReader)
            Dim WhoAmi As String = "InsertSingleBoxBarcode"
            Const sql As String =
                                "
                                INSERT INTO BOXBARCODES
                                (
                                    BARCODE,
                                    PRODUCT_UUID,
                                    PRODUCT_SERNO,
                                    KIOSKID,
                                    UPDATED_AT
                                )
                                VALUES
                                (
                                    :BARCODE,
                                    :PRODUCT_UUID,
                                    :PRODUCT_SERNO,
                                    :KIOSKID,
                                    :UPDATED_AT
                                )
                                "

            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("BARCODE", OracleDbType.Varchar2).Value = dr("BARCODE").ToString()
                cmd.Parameters.Add("PRODUCT_UUID", OracleDbType.Varchar2).Value = dr("PRODUCT_UUID").ToString()
                If IsDBNull(dr("PRODUCT_SERNO")) Then
                    cmd.Parameters.Add("PRODUCT_SERNO", OracleDbType.Int32).Value = DBNull.Value
                Else
                    cmd.Parameters.Add("PRODUCT_SERNO", OracleDbType.Int32).Value = Convert.ToInt32(dr("PRODUCT_SERNO"))
                End If
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                Try
                    ExecuteOracleNonQueryWithRetry(cmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmi + " " + ex.Message, sql)
                End Try
            End Using
        End Sub

        Public Sub UploadUsers()
            Dim WhoAmI As String = "UploadUsers"
            Dim sql As String =
                                "
                                SELECT *
                                FROM USERS
                                WHERE SYNC_STATUS = 1
                                AND KIOSKID=@KIOSKID
                                "

            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        Using dr As SQLiteDataReader = cmd.ExecuteReader()
                            While dr.Read()
                                UploadSingleUser(sqliteConn, dr)
                            End While
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
            End Try
        End Sub

        Private Sub UploadSingleUser(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)
            Dim WhoAmI As String = "UploadSingleUser"
            Dim sql As String =
                                "
                                MERGE INTO USERS u

                                USING
                                (
                                    SELECT :UUID UUID FROM dual
                                ) src

                                ON
                                (
                                    u.UUID = src.UUID
                                )


                                WHEN MATCHED THEN UPDATE SET

                                    u.USERNAME = :USERNAME,
                                    u.DELETED = :DELETED,
                                    u.ACCESS_LEVEL = :ACCESS_LEVEL,
                                    u.IS_UNLOCK = :IS_UNLOCK,
                                    u.PASS = :PASS,
                                    u.FULLNAME = :FULLNAME,
                                    u.PHONE = :PHONE,
                                    u.ADDRESS = :ADDRESS,
                                    u.ID_NUM = :ID_NUM,

                                    u.DELETED_BY = :DELETED_BY,
                                    u.CREATED_BY = :CREATED_BY,

                                    u.VIEW_REPORTS = :VIEW_REPORTS,
                                    u.EDIT_PROD = :EDIT_PROD,
                                    u.EDIT_PROD_FULL = :EDIT_PROD_FULL,
                                    u.PAYMENTS = :PAYMENTS,
                                    u.PAYMENTS_AMT = :PAYMENTS_AMT,
                                    u.ALLOWED_RETURNS = :ALLOWED_RETURNS,

                                    u.KIOSKID = :KIOSKID,
                                    u.UPDATED_AT = :UPDATED_AT


                                WHEN NOT MATCHED THEN

                                INSERT
                                (
                                    UUID,
                                    USERNAME,
                                    DELETED,
                                    ACCESS_LEVEL,
                                    IS_UNLOCK,
                                    PASS,
                                    FULLNAME,
                                    PHONE,
                                    ADDRESS,
                                    ID_NUM,
                                    DELETED_BY,
                                    CREATED_BY,
                                    VIEW_REPORTS,
                                    EDIT_PROD,
                                    EDIT_PROD_FULL,
                                    PAYMENTS,
                                    PAYMENTS_AMT,   
                                    ALLOWED_RETURNS,
                                    KIOSKID,
                                    UPDATED_AT
                                )

                                VALUES
                                (
                                    :UUID,
                                    :USERNAME,
                                    :DELETED,
                                    :ACCESS_LEVEL,
                                    :IS_UNLOCK,
                                    :PASS,
                                    :FULLNAME,
                                    :PHONE,
                                    :ADDRESS,
                                    :ID_NUM,
                                    :DELETED_BY,
                                    :CREATED_BY,
                                    :VIEW_REPORTS,
                                    :EDIT_PROD,
                                    :EDIT_PROD_FULL,
                                    :PAYMENTS,
                                    :PAYMENTS_AMT,
                                    :ALLOWED_RETURNS,
                                    :KIOSKID,
                                    :UPDATED_AT
                                )
                                "
            Try
                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = dr("UUID")
                    cmd.Parameters.Add("USERNAME", OracleDbType.Varchar2).Value = dr("USERNAME")
                    cmd.Parameters.Add("DELETED", OracleDbType.Int32).Value = dr("DELETED")
                    cmd.Parameters.Add("ACCESS_LEVEL", OracleDbType.Int32).Value = dr("ACCESS_LEVEL")
                    cmd.Parameters.Add("IS_UNLOCK", OracleDbType.Int32).Value = dr("IS_UNLOCK")
                    cmd.Parameters.Add("PASS", OracleDbType.Varchar2).Value = dr("PASS")
                    cmd.Parameters.Add("FULLNAME", OracleDbType.Varchar2).Value = dr("FULLNAME")
                    cmd.Parameters.Add("PHONE", OracleDbType.Varchar2).Value = dr("PHONE")
                    cmd.Parameters.Add("ADDRESS", OracleDbType.Varchar2).Value = dr("ADDRESS")
                    cmd.Parameters.Add("ID_NUM", OracleDbType.Varchar2).Value = dr("ID_NUM")
                    cmd.Parameters.Add("DELETED_BY", OracleDbType.Varchar2).Value = If(IsDBNull(dr("DELETED_BY")), DBNull.Value, dr("DELETED_BY"))
                    cmd.Parameters.Add("CREATED_BY", OracleDbType.Varchar2).Value = If(IsDBNull(dr("CREATED_BY")), DBNull.Value, dr("CREATED_BY"))
                    cmd.Parameters.Add("VIEW_REPORTS", OracleDbType.Int32).Value = dr("VIEW_REPORTS")
                    cmd.Parameters.Add("EDIT_PROD", OracleDbType.Int32).Value = dr("EDIT_PROD")
                    cmd.Parameters.Add("EDIT_PROD_FULL", OracleDbType.Int32).Value = dr("EDIT_PROD_FULL")
                    cmd.Parameters.Add("PAYMENTS", OracleDbType.Int32).Value = dr("PAYMENTS")
                    cmd.Parameters.Add("PAYMENTS_AMT", OracleDbType.Decimal).Value = dr("PAYMENTS_AMT")
                    cmd.Parameters.Add("ALLOWED_RETURNS", OracleDbType.Int32).Value = dr("ALLOWED_RETURNS")
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID")
                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                    Try
                        ExecuteOracleNonQueryWithRetry(cmd)
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
                        Exit Sub
                    End Try
                End Using
                MarkUserSynced(sqliteConn, dr("UUID").ToString())
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
            End Try
        End Sub

        Private Sub MarkUserSynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                                "
                                UPDATE USERS
                                SET SYNC_STATUS=0
                                WHERE UUID=@UUID
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub UploadZReport()
            Dim sql As String =
                                "
                                SELECT *
                                FROM Z_REPORT
                                WHERE SYNC_STATUS=1
                                AND KIOSKID=@KIOSKID
                                "

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()

                        While dr.Read()
                            UploadSingleZReport(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSingleZReport(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)

            Const WhoAmI As String = "UploadSingleZReport"

            Dim sql As String =
    "
    MERGE INTO Z_REPORT z

    USING DUAL

    ON (z.Z_UUID = :Z_UUID)

    WHEN MATCHED THEN UPDATE SET

        z.Z_DATE = :Z_DATE,
        z.Z_SEQ = :Z_SEQ,

        z.TOTAL_RECEIPTS = :TOTAL_RECEIPTS,

        z.TOTAL_AMOUNT0 = :TOTAL_AMOUNT0,
        z.TOTAL_AMOUNT3 = :TOTAL_AMOUNT3,
        z.TOTAL_AMOUNT5 = :TOTAL_AMOUNT5,
        z.TOTAL_AMOUNT19 = :TOTAL_AMOUNT19,

        z.TOTAL_AMOUNT = :TOTAL_AMOUNT,

        z.KIOSKID = :KIOSKID,

        z.UPDATED_AT = :UPDATED_AT

    WHEN NOT MATCHED THEN

        INSERT
        (
            Z_UUID,
            Z_DATE,
            Z_SEQ,
            TOTAL_RECEIPTS,
            TOTAL_AMOUNT0,
            TOTAL_AMOUNT3,
            TOTAL_AMOUNT5,
            TOTAL_AMOUNT19,
            TOTAL_AMOUNT,
            KIOSKID,
            UPDATED_AT
        )
        VALUES
        (
            :Z_UUID,
            :Z_DATE,
            :Z_SEQ,
            :TOTAL_RECEIPTS,
            :TOTAL_AMOUNT0,
            :TOTAL_AMOUNT3,
            :TOTAL_AMOUNT5,
            :TOTAL_AMOUNT19,
            :TOTAL_AMOUNT,
            :KIOSKID,
            :UPDATED_AT
        )
    "

            Try

                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    cmd.Parameters.Add("Z_UUID", OracleDbType.Varchar2).Value = dr("Z_UUID").ToString()
                    Dim zDate As Object = DBNull.Value

                    If Not IsDBNull(dr("Z_DATE")) Then
                        Dim s = dr("Z_DATE").ToString().Trim()

                        Dim dt As DateTime
                        If DateTime.TryParse(s, dt) Then
                            zDate = dt
                        Else
                            Throw New Exception("Invalid Z_DATE in SQLite: [" & s & "]")
                        End If
                    End If

                    cmd.Parameters.Add("Z_DATE", OracleDbType.Date).Value = zDate

                    cmd.Parameters.Add("Z_SEQ", OracleDbType.Int32).Value =
                If(IsDBNull(dr("Z_SEQ")), 0, Convert.ToInt32(dr("Z_SEQ")))

                    cmd.Parameters.Add("TOTAL_RECEIPTS", OracleDbType.Int32).Value =
                If(IsDBNull(dr("TOTAL_RECEIPTS")), 0, Convert.ToInt32(dr("TOTAL_RECEIPTS")))

                    cmd.Parameters.Add("TOTAL_AMOUNT0", OracleDbType.Decimal).Value =
                If(IsDBNull(dr("TOTAL_AMOUNT0")), 0D, Convert.ToDecimal(dr("TOTAL_AMOUNT0")))

                    cmd.Parameters.Add("TOTAL_AMOUNT3", OracleDbType.Decimal).Value =
                If(IsDBNull(dr("TOTAL_AMOUNT3")), 0D, Convert.ToDecimal(dr("TOTAL_AMOUNT3")))

                    cmd.Parameters.Add("TOTAL_AMOUNT5", OracleDbType.Decimal).Value =
                If(IsDBNull(dr("TOTAL_AMOUNT5")), 0D, Convert.ToDecimal(dr("TOTAL_AMOUNT5")))

                    cmd.Parameters.Add("TOTAL_AMOUNT19", OracleDbType.Decimal).Value =
                If(IsDBNull(dr("TOTAL_AMOUNT19")), 0D, Convert.ToDecimal(dr("TOTAL_AMOUNT19")))

                    cmd.Parameters.Add("TOTAL_AMOUNT", OracleDbType.Decimal).Value =
                If(IsDBNull(dr("TOTAL_AMOUNT")), 0D, Convert.ToDecimal(dr("TOTAL_AMOUNT")))

                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value =
                dr("KIOSKID").ToString()

                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value =
                If(IsDBNull(dr("UPDATED_AT")),
                   CType(DBNull.Value, Object),
                   Convert.ToDateTime(dr("UPDATED_AT")))

                    ExecuteOracleNonQueryWithRetry(cmd)
                End Using
                MarkZReportSynced(sqliteConn, dr("Z_UUID").ToString())
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & vbCrLf & ex.ToString(), sql)
            End Try
        End Sub

        Private Sub MarkZReportSynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                                "
                                UPDATE Z_REPORT
                                SET SYNC_STATUS=0
                                WHERE Z_UUID=@UUID
                                "
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub UploadXReport()
            Dim sql As String =
                                "
                                SELECT *
                                FROM X_REPORT
                                WHERE SYNC_STATUS=1
                                AND KIOSKID=@KIOSKID
                                "

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadSingleXReport(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSingleXReport(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)

            Const WhoAmI As String = "UploadSingleXReport"

            Dim sql As String =
    "
    MERGE INTO X_REPORT x

    USING DUAL

    ON (x.UUID = :UUID)

    WHEN MATCHED THEN
        UPDATE SET

            x.USER_ID = :USER_ID,
            x.FROM_DATE = :FROM_DATE,
            x.TO_DATE = :TO_DATE,

            x.TOTAL_RECEIPTS = :TOTAL_RECEIPTS,
            x.TOTAL_AMT = :TOTAL_AMT,

            x.TOTAL5PERCENT = :TOTAL5PERCENT,
            x.TOTAL19PERCENT = :TOTAL19PERCENT,
            x.TOTAL0PERCENT = :TOTAL0PERCENT,
            x.TOTAL3PERCENT = :TOTAL3PERCENT,

            x.INITIAL_AMT = :INITIAL_AMT,
            x.FINAL_AMT = :FINAL_AMT,

            x.PAYMENTS = :PAYMENTS,

            x.AMOUNT_LAXEIA = :AMOUNT_LAXEIA,
            x.INITIALAMTLAXEIA = :INITIALAMTLAXEIA,
            x.AMOUNTVISA = :AMOUNTVISA,
            x.FINALAMTLAXEIA = :FINALAMTLAXEIA,

            x.DESCRIPTION = :DESCRIPTION,
            x.KIOSKID = :KIOSKID,
            x.UPDATED_AT = :UPDATED_AT

    WHEN NOT MATCHED THEN

        INSERT
        (
            UUID,
            USER_ID,
            FROM_DATE,
            TO_DATE,

            TOTAL_RECEIPTS,
            TOTAL_AMT,

            TOTAL5PERCENT,
            TOTAL19PERCENT,
            TOTAL0PERCENT,
            TOTAL3PERCENT,

            INITIAL_AMT,
            FINAL_AMT,

            PAYMENTS,

            CREATED_ON,

            AMOUNT_LAXEIA,
            INITIALAMTLAXEIA,
            AMOUNTVISA,
            FINALAMTLAXEIA,

            DESCRIPTION,

            KIOSKID,

            UPDATED_AT
        )
        VALUES
        (
            :UUID,
            :USER_ID,
            :FROM_DATE,
            :TO_DATE,

            :TOTAL_RECEIPTS,
            :TOTAL_AMT,

            :TOTAL5PERCENT,
            :TOTAL19PERCENT,
            :TOTAL0PERCENT,
            :TOTAL3PERCENT,

            :INITIAL_AMT,
            :FINAL_AMT,

            :PAYMENTS,

            :CREATED_ON,

            :AMOUNT_LAXEIA,
            :INITIALAMTLAXEIA,
            :AMOUNTVISA,
            :FINALAMTLAXEIA,

            :DESCRIPTION,

            :KIOSKID,

            :UPDATED_AT
        )
    "

            Try

                Using cmd As New OracleCommand(sql, conn)

                    cmd.BindByName = True

                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = dr("UUID").ToString()
                    cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value = dr("USER_ID").ToString()

                    cmd.Parameters.Add("FROM_DATE", OracleDbType.TimeStamp).Value =
                If(IsDBNull(dr("FROM_DATE")), CType(DBNull.Value, Object), Convert.ToDateTime(dr("FROM_DATE")))

                    cmd.Parameters.Add("TO_DATE", OracleDbType.TimeStamp).Value =
                If(IsDBNull(dr("TO_DATE")), CType(DBNull.Value, Object), Convert.ToDateTime(dr("TO_DATE")))

                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()

                    For Each c As String In
            {
                "TOTAL_RECEIPTS",
                "TOTAL_AMT",
                "TOTAL5PERCENT",
                "TOTAL19PERCENT",
                "TOTAL0PERCENT",
                "TOTAL3PERCENT",
                "INITIAL_AMT",
                "FINAL_AMT",
                "PAYMENTS",
                "AMOUNT_LAXEIA",
                "INITIALAMTLAXEIA",
                "AMOUNTVISA",
                "FINALAMTLAXEIA"
            }

                        cmd.Parameters.Add(c, OracleDbType.Decimal).Value =
                    If(IsDBNull(dr(c)), 0D, Convert.ToDecimal(dr(c)))

                    Next

                    cmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value =
                If(IsDBNull(dr("DESCRIPTION")), "", dr("DESCRIPTION").ToString())

                    cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp).Value =
                If(IsDBNull(dr("CREATED_ON")), CType(DBNull.Value, Object), Convert.ToDateTime(dr("CREATED_ON")))

                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value =
                If(IsDBNull(dr("UPDATED_AT")), CType(DBNull.Value, Object), Convert.ToDateTime(dr("UPDATED_AT")))

                    ExecuteOracleNonQueryWithRetry(cmd)
                End Using

                MarkXReportSynced(sqliteConn, dr("UUID").ToString())
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & vbCrLf & ex.ToString(), sql)
            End Try
        End Sub

        Private Sub MarkXReportSynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                                "
                                UPDATE X_REPORT
                                SET SYNC_STATUS=0
                                WHERE UUID=@UUID
                                AND KIOSKID=@KIOSKID
                                "
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub SyncGlobalParams()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)
                Dim lastSync As DateTime = GetLastSync(sqliteConn, "GLOBAL_PARAMS")

                Dim sql As String = "
                                    SELECT
                                        PARAMKEY,
                                        PARAMVALUE,
                                        KIOSKID,
                                        UPDATED_AT
                                    FROM GLOBAL_PARAMS
                                    WHERE KIOSKID = :KIOSKID AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
                                    ORDER BY UPDATED_AT"
                Try
                    Using cmd As New OracleCommand(sql, conn)
                        cmd.BindByName = True
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        cmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync
                        Using reader = ExecuteOracleReader(cmd)
                            Dim newestTimestamp As DateTime = lastSync

                            While reader.Read()
                                Dim updatedAt As DateTime = If(IsDBNull(reader("UPDATED_AT")), "01/01/1900", Convert.ToDateTime(reader("UPDATED_AT")))

                                UpsertGlobalParam(
                                        sqliteConn,
                                        reader("PARAMKEY").ToString(),
                                        If(IsDBNull(reader("PARAMVALUE")),
                                           Nothing,
                                           reader("PARAMVALUE").ToString()),
                                        If(IsDBNull(reader("KIOSKID")),
                                           Nothing,
                                           reader("KIOSKID").ToString()),
                                        updatedAt)

                                If updatedAt > newestTimestamp Then
                                    newestTimestamp = updatedAt
                                End If
                            End While

                            SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "GLOBAL_PARAMS")
                        End Using
                    End Using
                Catch ex As Exception

                End Try
            End Using
        End Sub

        Private Function CreateVatTypeUpsertCommand(conn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO VAT_TYPES
                                (
                                    UUID,
                                    DESCRIPTION,
                                    VAT,
                                    KIOSKID,
                                    UPDATED_AT
                                )
                                VALUES
                                (
                                    @UUID,
                                    @DESCRIPTION,
                                    @VAT,
                                    @KIOSKID,
                                    @UPDATED_AT
                                )
                                ON CONFLICT(UUID)
                                DO UPDATE SET
                                    DESCRIPTION = excluded.DESCRIPTION,
                                    VAT = excluded.VAT,
                                    KIOSKID = excluded.KIOSKID,
                                    UPDATED_AT = excluded.UPDATED_AT
                                "

            Dim cmd As New SQLiteCommand(sql, conn)
            cmd.Parameters.Add("@UUID", DbType.String)
            cmd.Parameters.Add("@DESCRIPTION", DbType.String)
            cmd.Parameters.Add("@VAT", DbType.Int32)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)
            Return cmd
        End Function

        Private Sub ExecuteVatTypeUpsert(cmd As SQLiteCommand, dr As OracleDataReader)
            cmd.Parameters("@UUID").Value = If(IsDBNull(dr("UUID")), DBNull.Value, dr("UUID"))
            cmd.Parameters("@DESCRIPTION").Value = If(IsDBNull(dr("DESCRIPTION")), DBNull.Value, dr("DESCRIPTION"))
            cmd.Parameters("@VAT").Value = If(IsDBNull(dr("VAT")), DBNull.Value, dr("VAT"))
            cmd.Parameters("@KIOSKID").Value = If(IsDBNull(dr("KIOSKID")), DBNull.Value, dr("KIOSKID"))
            cmd.Parameters("@UPDATED_AT").Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss"))
            ExecuteSQLiteNonQuery(cmd)
        End Sub

        Public Sub SyncVatTypes()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)
                Dim lastSync As DateTime = GetLastSync(sqliteConn, "VAT_TYPES")

                Dim sql As String =
                                    "
                                    SELECT
                                        UUID,
                                        DESCRIPTION,
                                        VAT,
                                        KIOSKID,
                                        UPDATED_AT
                                    FROM VAT_TYPES
                                    WHERE KIOSKID = :KIOSKID
                                    AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
                                    ORDER BY UPDATED_AT
                                    "

                Using oracleCmd As New OracleCommand(sql, conn)
                    oracleCmd.BindByName = True
                    oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync
                    Using reader = ExecuteOracleReader(oracleCmd)
                        Dim newestTimestamp As DateTime = lastSync
                        SyncLock SQLiteWriteLock
                            Using trans = sqliteConn.BeginTransaction()
                                Dim upsertCmd = CreateVatTypeUpsertCommand(sqliteConn)
                                While reader.Read()
                                    ExecuteVatTypeUpsert(upsertCmd, reader)

                                    If Not IsDBNull(reader("UPDATED_AT")) Then
                                        Dim updatedAt As DateTime = Convert.ToDateTime(reader("UPDATED_AT"))

                                        If updatedAt > newestTimestamp Then
                                            newestTimestamp = updatedAt
                                        End If
                                    End If
                                End While
                                trans.Commit()
                            End Using
                        End SyncLock
                        SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "VAT_TYPES")
                    End Using
                End Using
            End Using
        End Sub

        Public Sub SyncUsers()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)
                Try
                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "USERS")
                    Dim sql As String =
                                        "
                                    SELECT
                                        UUID,
                                        USERNAME,
                                        DELETED,
                                        ACCESS_LEVEL,
                                        IS_UNLOCK,
                                        PASS,
                                        FULLNAME,
                                        PHONE,
                                        ADDRESS,
                                        ID_NUM,
                                        DELETED_BY,
                                        CREATED_BY,
                                        VIEW_REPORTS,
                                        EDIT_PROD,
                                        EDIT_PROD_FULL,
                                        PAYMENTS,
                                        PAYMENTS_AMT,
                                        ALLOWED_RETURNS,
                                        KIOSKID,
                                        UPDATED_AT
                                    FROM USERS
                                    WHERE KIOSKID = :KIOSKID
                                    AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
                                    ORDER BY UPDATED_AT
                                    "

                    Using cmd As New OracleCommand(sql, conn)
                        cmd.BindByName = True
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        cmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync
                        Using reader = ExecuteOracleReader(cmd)
                            Dim newestTimestamp As DateTime = lastSync
                            While reader.Read()
                                Dim updatedAt As DateTime = If(IsDBNull(reader("UPDATED_AT")), New DateTime(1900, 1, 1), Convert.ToDateTime(reader("UPDATED_AT")))

                                UpsertUser(
                                        sqliteConn,
                                        reader("UUID").ToString(),
                                        If(IsDBNull(reader("USERNAME")), Nothing, reader("USERNAME").ToString()),
                                        If(IsDBNull(reader("DELETED")), 0, Convert.ToInt32(reader("DELETED"))),
                                        If(IsDBNull(reader("ACCESS_LEVEL")), 0, Convert.ToInt32(reader("ACCESS_LEVEL"))),
                                        If(IsDBNull(reader("IS_UNLOCK")), 0, Convert.ToInt32(reader("IS_UNLOCK"))),
                                        If(IsDBNull(reader("PASS")), Nothing, reader("PASS").ToString()),
                                        If(IsDBNull(reader("FULLNAME")), Nothing, reader("FULLNAME").ToString()),
                                        If(IsDBNull(reader("PHONE")), Nothing, reader("PHONE").ToString()),
                                        If(IsDBNull(reader("ADDRESS")), Nothing, reader("ADDRESS").ToString()),
                                        If(IsDBNull(reader("ID_NUM")), Nothing, reader("ID_NUM").ToString()),
                                        If(IsDBNull(reader("DELETED_BY")), Nothing, reader("DELETED_BY").ToString()),
                                        If(IsDBNull(reader("CREATED_BY")), Nothing, reader("CREATED_BY").ToString()),
                                        If(IsDBNull(reader("VIEW_REPORTS")), 0, Convert.ToInt32(reader("VIEW_REPORTS"))),
                                        If(IsDBNull(reader("EDIT_PROD")), 0, Convert.ToInt32(reader("EDIT_PROD"))),
                                        If(IsDBNull(reader("EDIT_PROD_FULL")), 0, Convert.ToInt32(reader("EDIT_PROD_FULL"))),
                                        If(IsDBNull(reader("PAYMENTS")), 0, Convert.ToInt32(reader("PAYMENTS"))),
                                        If(IsDBNull(reader("PAYMENTS_AMT")), 0, Convert.ToDecimal(reader("PAYMENTS_AMT"))),
                                        If(IsDBNull(reader("ALLOWED_RETURNS")), 0, Convert.ToInt32(reader("ALLOWED_RETURNS"))),
                                        If(IsDBNull(reader("KIOSKID")), Nothing, reader("KIOSKID").ToString()),
                                        updatedAt)

                                If updatedAt > newestTimestamp Then
                                    newestTimestamp = updatedAt
                                End If
                            End While

                            SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "USERS")
                        End Using
                    End Using
                Catch ex As Exception

                End Try

            End Using
        End Sub

        Private Sub UpsertUser(
                                conn As SQLiteConnection,
                                uuid As String,
                                username As String,
                                deleted As Integer,
                                accessLevel As Integer,
                                isUnlock As Integer,
                                pass As String,
                                fullName As String,
                                phone As String,
                                address As String,
                                idNum As String,
                                deletedBy As String,
                                createdBy As String,
                                viewReports As Integer,
                                editProd As Integer,
                                editProdFull As Integer,
                                payments As Integer,
                                paymentsAmt As Decimal,
                                allowedReturns As Integer,
                                kioskId As String,
                                updatedAt As DateTime)

            Dim sql As String =
                                "
                                INSERT INTO USERS
                                (
                                    UUID,
                                    USERNAME,
                                    DELETED,
                                    ACCESS_LEVEL,
                                    IS_UNLOCK,
                                    PASS,
                                    FULLNAME,
                                    PHONE,
                                    ADDRESS,
                                    ID_NUM,
                                    DELETED_BY,
                                    CREATED_BY,
                                    VIEW_REPORTS,
                                    EDIT_PROD,
                                    EDIT_PROD_FULL,
                                    PAYMENTS,
                                    PAYMENTS_AMT,
                                    ALLOWED_RETURNS,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS
                                )
                                VALUES
                                (
                                    @UUID,
                                    @USERNAME,
                                    @DELETED,
                                    @ACCESS_LEVEL,
                                    @IS_UNLOCK,
                                    @PASS,
                                    @FULLNAME,
                                    @PHONE,
                                    @ADDRESS,
                                    @ID_NUM,
                                    @DELETED_BY,
                                    @CREATED_BY,
                                    @VIEW_REPORTS,
                                    @EDIT_PROD,
                                    @EDIT_PROD_FULL,
                                    @PAYMENTS, 
                                    @PAYMENTS_AMT,
                                    @ALLOWED_RETURNS,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0
                                )
                                ON CONFLICT(UUID)
                                DO UPDATE SET
                                    USERNAME = excluded.USERNAME,
                                    DELETED = excluded.DELETED,
                                    ACCESS_LEVEL = excluded.ACCESS_LEVEL,
                                    IS_UNLOCK = excluded.IS_UNLOCK,
                                    PASS = excluded.PASS,
                                    FULLNAME = excluded.FULLNAME,
                                    PHONE = excluded.PHONE,
                                    ADDRESS = excluded.ADDRESS,
                                    ID_NUM = excluded.ID_NUM,
                                    DELETED_BY = excluded.DELETED_BY,
                                    CREATED_BY = excluded.CREATED_BY,
                                    VIEW_REPORTS = excluded.VIEW_REPORTS,
                                    EDIT_PROD = excluded.EDIT_PROD,
                                    EDIT_PROD_FULL = excluded.EDIT_PROD_FULL,
                                    PAYMENTS = excluded.PAYMENTS,       
                                    PAYMENTS_AMT = excluded.PAYMENTS_AMT,   
                                    ALLOWED_RETURNS = excluded.ALLOWED_RETURNS,
                                    KIOSKID = excluded.KIOSKID,
                                    UPDATED_AT = excluded.UPDATED_AT
                                "

            Using cmd As New SQLiteCommand(sql, conn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                cmd.Parameters.AddWithValue("@USERNAME", If(username, DBNull.Value))
                cmd.Parameters.AddWithValue("@DELETED", deleted)
                cmd.Parameters.AddWithValue("@ACCESS_LEVEL", accessLevel)
                cmd.Parameters.AddWithValue("@IS_UNLOCK", isUnlock)
                cmd.Parameters.AddWithValue("@PASS", If(pass, DBNull.Value))
                cmd.Parameters.AddWithValue("@FULLNAME", If(fullName, DBNull.Value))
                cmd.Parameters.AddWithValue("@PHONE", If(phone, DBNull.Value))
                cmd.Parameters.AddWithValue("@ADDRESS", If(address, DBNull.Value))
                cmd.Parameters.AddWithValue("@ID_NUM", If(idNum, DBNull.Value))
                cmd.Parameters.AddWithValue("@DELETED_BY", If(deletedBy, DBNull.Value))
                cmd.Parameters.AddWithValue("@CREATED_BY", If(createdBy, DBNull.Value))
                cmd.Parameters.AddWithValue("@VIEW_REPORTS", viewReports)
                cmd.Parameters.AddWithValue("@EDIT_PROD", editProd)
                cmd.Parameters.AddWithValue("@EDIT_PROD_FULL", editProdFull)
                cmd.Parameters.AddWithValue("@PAYMENTS", payments)
                cmd.Parameters.AddWithValue("@PAYMENTS_AMT", paymentsAmt)
                cmd.Parameters.AddWithValue("@ALLOWED_RETURNS", allowedReturns)
                cmd.Parameters.AddWithValue("@KIOSKID", If(kioskId, DBNull.Value))
                cmd.Parameters.AddWithValue("@UPDATED_AT", updatedAt.ToString("yyyy-MM-dd HH:mm:ss"))
                ExecuteSQLiteNonQuery(cmd)
            End Using
        End Sub

        Private Sub UpsertGlobalParam(conn As SQLiteConnection, paramKey As String, paramValue As String, kioskId As String, updatedAt As DateTime)
            Dim sql As String = "
                                INSERT INTO GLOBAL_PARAMS
                                (
                                    PARAMKEY,
                                    PARAMVALUE,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS
                                )
                                VALUES
                                (
                                    @PARAMKEY,
                                    @PARAMVALUE,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0
                                )

                                ON CONFLICT(PARAMKEY)
                                DO UPDATE SET
                                    KIOSKID = excluded.KIOSKID,
                                    PARAMVALUE=excluded.PARAMVALUE,
                                    UPDATED_AT=excluded.UPDATED_AT,
                                    SYNC_STATUS=0;
                                "

            Using cmd As New SQLiteCommand(sql, conn)
                cmd.Parameters.AddWithValue("@PARAMKEY", paramKey)
                cmd.Parameters.AddWithValue("@PARAMVALUE", If(paramValue, DBNull.Value))
                cmd.Parameters.AddWithValue("@KIOSKID", If(kioskId, DBNull.Value))
                cmd.Parameters.AddWithValue("@UPDATED_AT", updatedAt.ToString("yyyy-MM-dd HH:mm:ss"))
                ExecuteSQLiteNonQuery(cmd)
            End Using
        End Sub

        Public Sub SyncLottery()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)
                Dim lastSync As DateTime = GetLastSync(sqliteConn, "LOTTERY")
                Dim sql As String =
                                    "
                                    SELECT
                                        BARCODE,
                                        KIOSKID,
                                        UPDATED_AT
                                    FROM LOTTERY
                                    WHERE KIOSKID = :KIOSKID
                                    AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
                                    ORDER BY UPDATED_AT
                                    "

                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    cmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync
                    Using reader = ExecuteOracleReader(cmd)
                        Dim newestTimestamp As DateTime = lastSync
                        While reader.Read()
                            Dim updatedAt As DateTime = If(IsDBNull(reader("UPDATED_AT")), New DateTime(1900, 1, 1), Convert.ToDateTime(reader("UPDATED_AT")))

                            UpsertLottery(
                                        sqliteConn,
                                        reader("BARCODE").ToString(),
                                        If(IsDBNull(reader("KIOSKID")),
                                           Nothing,
                                           reader("KIOSKID").ToString()),
                                        updatedAt
                                         )

                            If updatedAt > newestTimestamp Then
                                newestTimestamp = updatedAt
                            End If
                        End While
                        SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "LOTTERY")
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UpsertLottery(conn As SQLiteConnection, barcode As String, kioskId As String, updatedAt As DateTime)
            Dim sql As String =
                                "
                                INSERT INTO LOTTERY
                                (
                                    BARCODE,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS
                                )
                                VALUES
                                (
                                    @BARCODE,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0
                                )
                                ON CONFLICT(BARCODE,KIOSKID)
                                DO UPDATE SET
                                    KIOSKID = excluded.KIOSKID,
                                    UPDATED_AT = excluded.UPDATED_AT,
                                    SYNC_STATUS = 0
                                "

            Using cmd As New SQLiteCommand(sql, conn)
                cmd.Parameters.AddWithValue("@BARCODE", barcode)
                If kioskId Is Nothing Then
                    cmd.Parameters.AddWithValue("@KIOSKID", DBNull.Value)
                Else
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                End If
                cmd.Parameters.AddWithValue("@UPDATED_AT", updatedAt.ToString("yyyy-MM-dd HH:mm:ss"))
                ExecuteSQLiteNonQuery(cmd)
            End Using
        End Sub

        Public Sub UploadBarcodes()
            Const sql As String =
                                    "
                                    SELECT DISTINCT PRODUCT_UUID
                                    FROM BARCODES
                                    WHERE SYNC_STATUS = 1
                                      AND KIOSKID = @KIOSKID
                                    "

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadSingleProductBarcodes(sqliteConn, dr("PRODUCT_UUID").ToString())
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSingleProductBarcodes(sqliteConn As SQLiteConnection, productUUID As String)
            Dim WhoAmI As String = "UploadSingleProductBarcodes"
            Dim oracleTran As OracleTransaction = conn.BeginTransaction()
            Try
                'Delete Oracle rows
                Using cmd As New OracleCommand("DELETE FROM BARCODES WHERE PRODUCT_UUID=:UUID", conn)
                    cmd.Transaction = oracleTran
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = productUUID
                    ExecuteOracleNonQueryWithRetry(cmd)
                End Using

                'Insert current SQLite rows
                Const sql As String =
                                    "
                                    SELECT *
                                    FROM BARCODES
                                    WHERE PRODUCT_UUID=@UUID
                                      AND KIOSKID=@KIOSKID
                                    "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@UUID", productUUID)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            InsertSingleBarcode(dr, oracleTran)
                        End While
                    End Using
                End Using
                oracleTran.Commit()

                'Mark SQLite rows synced
                Using cmd As New SQLiteCommand(
                                                "
                                                UPDATE BARCODES
                                                   SET SYNC_STATUS=0
                                                 WHERE PRODUCT_UUID=@UUID
                                                   AND KIOSKID=@KIOSKID",
                                                sqliteConn)
                    cmd.Parameters.AddWithValue("@UUID", productUUID)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Try
                        SyncLock SQLiteWriteLock
                            cmd.ExecuteNonQuery()
                        End SyncLock
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                    End Try

                End Using
            Catch ex As Exception
                oracleTran.Rollback()
                CreateExceptionFile(WhoAmI + " " + ex.Message, "")
            End Try
        End Sub

        Private Sub InsertSingleBarcode(dr As SQLiteDataReader, oracleTran As OracleTransaction)
            Dim WhoAmI As String = "InsertSingleBarcode"
            Const sql As String =
                                "
                                INSERT INTO BARCODES
                                (
                                    BARCODE,
                                    PRODUCT_UUID,
                                    PRODUCT_SERNO,
                                    KIOSKID,
                                    UPDATED_AT
                                )
                                VALUES
                                (
                                    :BARCODE,
                                    :PRODUCT_UUID,
                                    :PRODUCT_SERNO,
                                    :KIOSKID,
                                    :UPDATED_AT
                                )
                                "

            Using cmd As New OracleCommand(sql, conn)
                cmd.Transaction = oracleTran
                cmd.BindByName = True
                cmd.Parameters.Add("BARCODE", OracleDbType.Varchar2).Value = dr("BARCODE").ToString()
                cmd.Parameters.Add("PRODUCT_UUID", OracleDbType.Varchar2).Value = dr("PRODUCT_UUID").ToString()
                If IsDBNull(dr("PRODUCT_SERNO")) Then
                    cmd.Parameters.Add("PRODUCT_SERNO", OracleDbType.Int32).Value = DBNull.Value
                Else
                    cmd.Parameters.Add("PRODUCT_SERNO", OracleDbType.Int32).Value = Convert.ToInt32(dr("PRODUCT_SERNO"))
                End If

                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                Try
                    ExecuteOracleNonQueryWithRetry(cmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, sql)
                End Try
            End Using
        End Sub

        Public Function SyncAllProductBarcodes() As Boolean

            Const WhoAmI As String = "SyncAllProductBarcodes"

            Dim oracleBarcodes As New Dictionary(Of String, HashSet(Of String))(StringComparer.OrdinalIgnoreCase)
            Dim localBarcodes As New Dictionary(Of String, HashSet(Of String))(StringComparer.OrdinalIgnoreCase)

            Try
                '=========================================================
                ' 1. LOAD ALL REMOTE BARCODES FROM ORACLE
                '=========================================================
                Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                                "SELECT PRODUCT_UUID, BARCODE
                                 FROM BARCODES
                                 WHERE KIOSKID = :KIOSKID
                                 ORDER BY PRODUCT_UUID",
                                conn)

                    cmd.Parameters.Add("KIOSKID", Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = kioskId
                    Using reader = cmd.ExecuteReader()

                        While reader.Read()
                            If reader.IsDBNull(0) OrElse reader.IsDBNull(1) Then
                                Continue While
                            End If

                            Dim productUUID As String = reader.GetString(0)
                            Dim barcode As String = reader.GetString(1)

                            If Not oracleBarcodes.ContainsKey(productUUID) Then
                                oracleBarcodes(productUUID) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                            End If

                            oracleBarcodes(productUUID).Add(barcode)
                        End While
                    End Using
                End Using

                '=========================================================
                ' 2. LOAD ALL LOCAL BARCODES FROM SQLITE
                '=========================================================
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New System.Data.SQLite.SQLiteCommand(
                            "SELECT PRODUCT_UUID, BARCODE
                             FROM BARCODES
                             WHERE KIOSKID = @KIOSKID",
                            sqliteConn)

                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        Using reader = cmd.ExecuteReader()
                            While reader.Read()

                                If reader.IsDBNull(0) OrElse reader.IsDBNull(1) Then
                                    Continue While
                                End If

                                Dim productUUID As String = reader.GetString(0)
                                Dim barcode As String = reader.GetString(1)

                                If Not localBarcodes.ContainsKey(productUUID) Then
                                    localBarcodes(productUUID) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                                End If

                                localBarcodes(productUUID).Add(barcode)
                            End While
                        End Using
                    End Using
                End Using

                '=========================================================
                ' 3. IDENTIFY PRODUCTS WITH DIFFERENT BARCODE SETS
                '=========================================================
                Dim productsToSync As New HashSet(Of String)(oracleBarcodes.Keys, StringComparer.OrdinalIgnoreCase)

                For Each productUUID In localBarcodes.Keys
                    productsToSync.Add(productUUID)
                Next

                Dim changedProducts As New List(Of String)

                For Each productUUID In productsToSync

                    Dim remoteSet As HashSet(Of String) = Nothing
                    Dim localSet As HashSet(Of String) = Nothing

                    oracleBarcodes.TryGetValue(productUUID, remoteSet)
                    localBarcodes.TryGetValue(productUUID, localSet)

                    If remoteSet Is Nothing Then
                        remoteSet = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    End If

                    If localSet Is Nothing Then
                        localSet = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    End If

                    If Not remoteSet.SetEquals(localSet) Then
                        changedProducts.Add(productUUID)
                    End If

                Next

                '=========================================================
                ' 4. NOTHING TO UPDATE
                '=========================================================
                If changedProducts.Count = 0 Then
                    Debug.WriteLine($"{WhoAmI}: All product barcodes are synchronized.")
                    Return True
                End If

                '=========================================================
                ' 5. REPLACE CHANGED PRODUCTS IN ONE SQLITE TRANSACTION
                '=========================================================
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using transaction = sqliteConn.BeginTransaction()

                        ' Delete existing barcodes for changed products.
                        Using deleteCmd As New System.Data.SQLite.SQLiteCommand(
                            "DELETE FROM BARCODES
                            WHERE KIOSKID = @KIOSKID
                            AND PRODUCT_UUID = @PRODUCT_UUID",
                            sqliteConn,
                            transaction)

                            deleteCmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                            Dim uuidParam = deleteCmd.Parameters.Add("@PRODUCT_UUID", System.Data.DbType.String)

                            For Each productUUID In changedProducts
                                uuidParam.Value = productUUID
                                deleteCmd.ExecuteNonQuery()
                            Next
                        End Using

                        ' Insert the authoritative Oracle barcode sets.
                        Using insertCmd As New System.Data.SQLite.SQLiteCommand(
                            "INSERT INTO BARCODES
                            (PRODUCT_UUID, BARCODE, KIOSKID)
                            VALUES
                            (@PRODUCT_UUID, @BARCODE, @KIOSKID)",
                            sqliteConn,
                            transaction)

                            Dim uuidParam = insertCmd.Parameters.Add("@PRODUCT_UUID", System.Data.DbType.String)
                            Dim barcodeParam = insertCmd.Parameters.Add("@BARCODE", System.Data.DbType.String)

                            insertCmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                            For Each productUUID In changedProducts

                                Dim remoteSet As HashSet(Of String) = Nothing

                                If Not oracleBarcodes.TryGetValue(productUUID, remoteSet) Then
                                    ' No Oracle barcodes: leave the product
                                    ' with no local barcode rows.
                                    Continue For

                                End If

                                uuidParam.Value = productUUID

                                For Each barcode In remoteSet
                                    barcodeParam.Value = barcode
                                    insertCmd.ExecuteNonQuery()
                                Next
                            Next
                        End Using
                        transaction.Commit()
                    End Using
                End Using

                Debug.WriteLine(
            $"{WhoAmI}: Completed. " &
            $"Oracle products: {oracleBarcodes.Count}, " &
            $"Local products: {localBarcodes.Count}, " &
            $"Products synchronized: {changedProducts.Count}")

                Return True
            Catch ex As Exception
                Debug.WriteLine($"{WhoAmI}: Synchronization failed: {ex.Message}")
                Return False
            End Try
        End Function

        Public Function SyncProductBarcodes(productUUID As String) As Boolean

            Const WhoAmI As String = "SyncProductBarcodes"

            If String.IsNullOrWhiteSpace(productUUID) Then Return False

            Try
                '=========================================================
                ' 1. GET REMOTE BARCODES FROM ORACLE
                '=========================================================
                Dim oracleBarcodes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                    "SELECT BARCODE
                     FROM BARCODES
                     WHERE PRODUCT_UUID = :PRODUCT_UUID
                       AND KIOSKID = :KIOSKID",
                    conn)

                    cmd.Parameters.Add("PRODUCT_UUID", Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = productUUID
                    cmd.Parameters.Add("KIOSKID", Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = kioskId

                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            If Not reader.IsDBNull(0) Then
                                oracleBarcodes.Add(reader.GetString(0))
                            End If
                        End While
                    End Using
                End Using

                '=========================================================
                ' 2. GET LOCAL BARCODES FROM SQLITE
                '=========================================================
                Dim localBarcodes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New System.Data.SQLite.SQLiteCommand(
                           "SELECT BARCODE
                             FROM BARCODES
                             WHERE PRODUCT_UUID = @PRODUCT_UUID
                               AND KIOSKID = @KIOSKID",
                           sqliteConn)

                        cmd.Parameters.AddWithValue("@PRODUCT_UUID", productUUID)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                        Using reader = cmd.ExecuteReader()
                            While reader.Read()
                                If Not reader.IsDBNull(0) Then
                                    localBarcodes.Add(reader.GetString(0))
                                End If
                            End While
                        End Using
                    End Using
                End Using

                '=========================================================
                ' 3. COMPARE BARCODE SETS
                '=========================================================
                If localBarcodes.SetEquals(oracleBarcodes) Then
                    Return True
                End If

                '=========================================================
                ' 4. REPLACE LOCAL BARCODES
                '=========================================================
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using transaction = sqliteConn.BeginTransaction()

                        Using cmd As New System.Data.SQLite.SQLiteCommand(
                            "DELETE FROM BARCODES
                             WHERE PRODUCT_UUID = @PRODUCT_UUID
                             AND KIOSKID = @KIOSKID",
                            sqliteConn,
                            transaction)

                            cmd.Parameters.AddWithValue("@PRODUCT_UUID", productUUID)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                            cmd.ExecuteNonQuery()
                        End Using

                        Using cmd As New System.Data.SQLite.SQLiteCommand(
                                    "INSERT INTO BARCODES
                                    (BARCODE, PRODUCT_UUID, KIOSKID)
                                    VALUES
                                    (@BARCODE, @PRODUCT_UUID, @KIOSKID)",
                                    sqliteConn,
                                    transaction)

                            Dim barcodeParam = cmd.Parameters.Add("@BARCODE", System.Data.DbType.String)
                            cmd.Parameters.AddWithValue("@PRODUCT_UUID", productUUID)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                            For Each barcode As String In oracleBarcodes
                                barcodeParam.Value = barcode
                                cmd.ExecuteNonQuery()
                            Next
                        End Using
                        transaction.Commit()
                    End Using
                End Using

                Debug.WriteLine($"{WhoAmI}: Synchronized product {productUUID}. " & $"Local: {localBarcodes.Count}, Oracle: {oracleBarcodes.Count}")
                Return True

            Catch ex As Exception
                Debug.WriteLine($"{WhoAmI}: Failed for product {productUUID}: {ex.Message}")
                Return False
            End Try
        End Function

        Public Sub SyncBarcodes()
            Const WhoAmI As String = "SyncBarcodes"
            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    EnableForeignKeys(sqliteConn)

                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "BARCODES")

                    Dim sql As String =
                                        "
                                        SELECT
                                            BARCODE,
                                            PRODUCT_SERNO,
                                            PRODUCT_UUID,
                                            KIOSKID,
                                            UPDATED_AT
                                        FROM BARCODES
                                        WHERE KIOSKID = :KIOSKID
                                        AND (UPDATED_AT IS NULL OR UPDATED_AT > :LASTSYNC)
                                        ORDER BY UPDATED_AT
                                        "

                    Using oracleCmd As New OracleCommand(sql, conn)
                        oracleCmd.BindByName = True
                        oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync

                        Using reader = ExecuteOracleReader(oracleCmd)
                            Dim newestTimestamp As DateTime = lastSync
                            SyncLock SQLiteWriteLock
                                Using trans = sqliteConn.BeginTransaction()
                                    Dim cmd = CreateBarcodeUpsertCommand(sqliteConn)
                                    cmd.Transaction = trans

                                    While reader.Read()
                                        Dim productUUID As String = reader("PRODUCT_UUID").ToString()
                                        '--------------------------------------------------
                                        ' Check if the product exists locally
                                        '--------------------------------------------------
                                        Dim productExists As Boolean = False
                                        Dim productSql As String =
                                                                    "
                                                                    SELECT COUNT(*)
                                                                    FROM PRODUCTS
                                                                    WHERE UUID = @UUID
                                                                      AND KIOSKID = @KIOSKID
                                                                    "

                                        Using productCmd As New SQLiteCommand(productSql, sqliteConn, trans)
                                            productCmd.Parameters.Add("@UUID", DbType.String).Value = productUUID
                                            productCmd.Parameters.Add("@KIOSKID", DbType.String).Value = kioskId
                                            productExists = CInt(productCmd.ExecuteScalar()) > 0
                                        End Using

                                        '--------------------------------------------------
                                        ' Product doesn't exist locally.
                                        ' Skip barcode.
                                        '
                                        ' IMPORTANT:
                                        ' Do NOT update newestTimestamp here.
                                        ' This allows the barcode to be downloaded
                                        ' again after the product arrives.
                                        '--------------------------------------------------

                                        If Not productExists Then
                                            Debug.WriteLine(WhoAmI & ": Skipping barcode " & reader("BARCODE").ToString() &
                                                                     " because product " & productUUID & " does not exist locally.")
                                            Continue While
                                        End If


                                        '--------------------------------------------------
                                        ' Product exists -> process barcode
                                        '--------------------------------------------------
                                        ExecuteBarcodeUpsert(cmd, reader)

                                        '--------------------------------------------------
                                        ' Only successfully processed records can
                                        ' advance the sync timestamp.
                                        '--------------------------------------------------

                                        If Not IsDBNull(reader("UPDATED_AT")) Then
                                            Dim ts As DateTime = Convert.ToDateTime(reader("UPDATED_AT"))
                                            If ts > newestTimestamp Then
                                                newestTimestamp = ts
                                            End If
                                        End If
                                    End While
                                    trans.Commit()
                                End Using
                            End SyncLock

                            '--------------------------------------------------
                            ' Save checkpoint only for successfully processed
                            ' barcode records.
                            '--------------------------------------------------
                            SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "BARCODES")
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.ToString(), "")
                Throw
            End Try
        End Sub

        Public Sub SyncBarcodesForMissingProducts(
    missingUUIDs As List(Of String))

            Const WhoAmI As String = "SyncBarcodesForMissingProducts"

            If missingUUIDs Is Nothing OrElse missingUUIDs.Count = 0 Then
                Return
            End If

            Try

                Using sqliteConn As New SQLiteConnection(
            "Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()
                    EnableForeignKeys(sqliteConn)

                    '==========================================================
                    ' Oracle query
                    '==========================================================
                    Const sql As String =
                "
                SELECT
                    BARCODE,
                    PRODUCT_SERNO,
                    PRODUCT_UUID,
                    KIOSKID,
                    UPDATED_AT
                FROM BARCODES
                WHERE KIOSKID = :KIOSKID
                  AND PRODUCT_UUID = :PRODUCT_UUID
                ORDER BY UPDATED_AT
                "

                    SyncLock SQLiteWriteLock

                        Using trans As SQLiteTransaction =
                    sqliteConn.BeginTransaction()

                            Try

                                Dim barcodeCmd =
                            CreateBarcodeUpsertCommand(sqliteConn)

                                barcodeCmd.Transaction = trans

                                Using oracleCmd As New OracleCommand(sql, conn)

                                    oracleCmd.BindByName = True

                                    oracleCmd.Parameters.Add(
                                "KIOSKID",
                                OracleDbType.Varchar2).Value = kioskId

                                    oracleCmd.Parameters.Add(
                                "PRODUCT_UUID",
                                OracleDbType.Varchar2)

                                    Dim syncedBarcodeCount As Integer = 0
                                    Dim productCount As Integer = 0

                                    For Each productUUID As String In missingUUIDs

                                        If String.IsNullOrWhiteSpace(productUUID) Then
                                            Continue For
                                        End If

                                        productCount += 1

                                        Try

                                            Debug.WriteLine(
                                        WhoAmI &
                                        ": Syncing barcodes for product " &
                                        productUUID)

                                            oracleCmd.Parameters(
                                        "PRODUCT_UUID").Value =
                                        productUUID.Trim()

                                            Dim productBarcodeCount As Integer = 0

                                            Using reader =
                                        ExecuteOracleReader(oracleCmd)

                                                While reader.Read()

                                                    ExecuteBarcodeUpsert(
                                                barcodeCmd,
                                                reader)

                                                    productBarcodeCount += 1
                                                    syncedBarcodeCount += 1

                                                End While

                                            End Using

                                            Debug.WriteLine(
                                        WhoAmI &
                                        ": Product " &
                                        productUUID &
                                        " -> " &
                                        productBarcodeCount &
                                        " barcode(s)")

                                        Catch ex As Exception

                                            Debug.WriteLine(
                                        WhoAmI &
                                        ": Error syncing barcodes for product " &
                                        productUUID &
                                        ": " &
                                        ex.ToString())

                                            CreateExceptionFile(
                                        WhoAmI &
                                        ": ProductUUID=" &
                                        productUUID &
                                        " " &
                                        ex.ToString(),
                                        "")

                                            'Continue with the next product

                                        End Try

                                    Next

                                    trans.Commit()

                                    Debug.WriteLine(
                                WhoAmI &
                                ": Products processed = " &
                                productCount)

                                    Debug.WriteLine(
                                WhoAmI &
                                ": Barcodes synced = " &
                                syncedBarcodeCount)

                                End Using

                            Catch

                                Try
                                    trans.Rollback()
                                Catch
                                End Try

                                Throw

                            End Try

                        End Using

                    End SyncLock

                End Using

            Catch ex As Exception

                CreateExceptionFile(
            WhoAmI &
            ": " &
            ex.ToString(),
            "")

                Throw

            End Try

        End Sub

        Private Function CreateBarcodeUpsertCommand(conn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO BARCODES
                                (
                                    BARCODE,
                                    PRODUCT_SERNO,
                                    PRODUCT_UUID,
                                    KIOSKID,
                                    UPDATED_AT
                                )
                                VALUES
                                (
                                    @BARCODE,
                                    @PRODUCT_SERNO,
                                    @PRODUCT_UUID,
                                    @KIOSKID,
                                    @UPDATED_AT
                                )

                                ON CONFLICT(BARCODE)

                                DO UPDATE SET

                                    PRODUCT_SERNO = excluded.PRODUCT_SERNO,
                                    PRODUCT_UUID = excluded.PRODUCT_UUID,
                                    KIOSKID = excluded.KIOSKID,
                                    UPDATED_AT = excluded.UPDATED_AT;
"

            Dim cmd As New SQLiteCommand(sql, conn)
            cmd.Parameters.Add("@BARCODE", DbType.String)
            cmd.Parameters.Add("@PRODUCT_SERNO", DbType.Int64)
            cmd.Parameters.Add("@PRODUCT_UUID", DbType.String)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)
            Return cmd
        End Function

        Private Sub ExecuteBarcodeUpsert(cmd As SQLiteCommand, dr As OracleDataReader)
            cmd.Parameters("@BARCODE").Value = If(IsDBNull(dr("BARCODE")), DBNull.Value, dr("BARCODE"))
            cmd.Parameters("@PRODUCT_SERNO").Value = If(IsDBNull(dr("PRODUCT_SERNO")), DBNull.Value, dr("PRODUCT_SERNO"))
            cmd.Parameters("@PRODUCT_UUID").Value = If(IsDBNull(dr("PRODUCT_UUID")), DBNull.Value, dr("PRODUCT_UUID"))
            cmd.Parameters("@KIOSKID").Value = If(IsDBNull(dr("KIOSKID")), DBNull.Value, dr("KIOSKID"))
            cmd.Parameters("@UPDATED_AT").Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss"))
            ExecuteSQLiteNonQuery(cmd)
        End Sub

        Private Function CreateProductUpsertCommand(conn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO PRODUCTS
                                (
                                UUID,                                
                                DESCRIPTION,
                                MIN_QUANTITY,
                                AVAIL_QUANTITY,
                                ALERT_ON_MIN,
                                EXPIRY_DATE,
                                ALERT_ON_EXPIRY,
                                ALERT_DATE,
                                SERNO,
                                BUY_AMT,
                                SELL_AMT,
                                CATEGORY_ID,
                                SUPPLIER_ID,
                                NOTES,
                                STOCK_QUANTITY,
                                PROFIT_PERCENT,
                                AMT_PROFIT,
                                OFFER,
                                OFFER_TYPE,
                                OFFER_X,
                                OFFER_Y,
                                OFFER_DISC,
                                OFFER_AT,
                                LASTMODIFIEDBY,
                                LASTMODIFIEDSCREEN,
                                VATTYPE_ID,
                                ISBOX,
                                BOX_QNT,
                                OFFERFROMDATE,
                                OFFERTODATE,
                                BUY_AMT_NO_VAT,
                                BUY_AMT_NEW,
                                KIOSKID,
                                UPDATED_AT,
                                SYNC_STATUS
                                )
                                VALUES
                                (
                                @UUID,
                                @DESCRIPTION,
                                @MIN_QUANTITY,
                                @AVAIL_QUANTITY,
                                @ALERT_ON_MIN,
                                @EXPIRY_DATE,
                                @ALERT_ON_EXPIRY,
                                @ALERT_DATE,
                                @SERNO,
                                @BUY_AMT,
                                @SELL_AMT,
                                @CATEGORY_ID,
                                @SUPPLIER_ID,
                                @NOTES,
                                @STOCK_QUANTITY,
                                @PROFIT_PERCENT,
                                @AMT_PROFIT,
                                @OFFER,
                                @OFFER_TYPE,
                                @OFFER_X,
                                @OFFER_Y,
                                @OFFER_DISC,
                                @OFFER_AT,
                                @LASTMODIFIEDBY,
                                @LASTMODIFIEDSCREEN,
                                @VATTYPE_ID,
                                @ISBOX,
                                @BOX_QNT,
                                @OFFERFROMDATE,
                                @OFFERTODATE,
                                @BUY_AMT_NO_VAT,
                                @BUY_AMT_NEW,
                                @KIOSKID,
                                @UPDATED_AT,
                                0
                                )
                                ON CONFLICT(UUID)
                                DO UPDATE SET

                                DESCRIPTION=excluded.DESCRIPTION,
                                MIN_QUANTITY=excluded.MIN_QUANTITY,
                                AVAIL_QUANTITY=excluded.AVAIL_QUANTITY,
                                ALERT_ON_MIN=excluded.ALERT_ON_MIN,
                                EXPIRY_DATE=excluded.EXPIRY_DATE,
                                ALERT_ON_EXPIRY=excluded.ALERT_ON_EXPIRY,
                                ALERT_DATE=excluded.ALERT_DATE,
                                BUY_AMT=excluded.BUY_AMT,
                                SELL_AMT=excluded.SELL_AMT,
                                CATEGORY_ID=excluded.CATEGORY_ID,
                                SUPPLIER_ID=excluded.SUPPLIER_ID,
                                NOTES=excluded.NOTES,
                                STOCK_QUANTITY=excluded.STOCK_QUANTITY,
                                PROFIT_PERCENT=excluded.PROFIT_PERCENT,
                                AMT_PROFIT=excluded.AMT_PROFIT,
                                OFFER=excluded.OFFER,
                                OFFER_TYPE=excluded.OFFER_TYPE,
                                OFFER_X=excluded.OFFER_X,
                                OFFER_Y=excluded.OFFER_Y,
                                OFFER_DISC=excluded.OFFER_DISC,
                                OFFER_AT=excluded.OFFER_AT,
                                LASTMODIFIEDBY=excluded.LASTMODIFIEDBY,
                                LASTMODIFIEDSCREEN=excluded.LASTMODIFIEDSCREEN,
                                VATTYPE_ID=excluded.VATTYPE_ID,
                                ISBOX=excluded.ISBOX,
                                BOX_QNT=excluded.BOX_QNT,
                                OFFERFROMDATE=excluded.OFFERFROMDATE,
                                OFFERTODATE=excluded.OFFERTODATE,
                                BUY_AMT_NO_VAT=excluded.BUY_AMT_NO_VAT,
                                BUY_AMT_NEW=excluded.BUY_AMT_NEW,
                                KIOSKID=excluded.KIOSKID,
                                UPDATED_AT=excluded.UPDATED_AT,
                                SYNC_STATUS=excluded.SYNC_STATUS
                                "

            Dim cmd As New SQLiteCommand(sql, conn)
            cmd.Parameters.Add("@UUID", DbType.String)
            cmd.Parameters.Add("@DESCRIPTION", DbType.String)
            cmd.Parameters.Add("@MIN_QUANTITY", DbType.Int32)
            cmd.Parameters.Add("@AVAIL_QUANTITY", DbType.Int32)
            cmd.Parameters.Add("@ALERT_ON_MIN", DbType.Int32)
            cmd.Parameters.Add("@EXPIRY_DATE", DbType.String)
            cmd.Parameters.Add("@ALERT_ON_EXPIRY", DbType.Int32)
            cmd.Parameters.Add("@ALERT_DATE", DbType.String)
            cmd.Parameters.Add("@SERNO", DbType.Int64)
            cmd.Parameters.Add("@BUY_AMT", DbType.Decimal)
            cmd.Parameters.Add("@SELL_AMT", DbType.Decimal)
            cmd.Parameters.Add("@CATEGORY_ID", DbType.String)
            cmd.Parameters.Add("@SUPPLIER_ID", DbType.String)
            cmd.Parameters.Add("@NOTES", DbType.String)
            cmd.Parameters.Add("@STOCK_QUANTITY", DbType.Int32)
            cmd.Parameters.Add("@PROFIT_PERCENT", DbType.Decimal)
            cmd.Parameters.Add("@AMT_PROFIT", DbType.Decimal)
            cmd.Parameters.Add("@OFFER", DbType.Int32)
            cmd.Parameters.Add("@OFFER_TYPE", DbType.Int32)
            cmd.Parameters.Add("@OFFER_X", DbType.Int32)
            cmd.Parameters.Add("@OFFER_Y", DbType.Int32)
            cmd.Parameters.Add("@OFFER_DISC", DbType.Decimal)
            cmd.Parameters.Add("@OFFER_AT", DbType.Int32)
            cmd.Parameters.Add("@LASTMODIFIEDBY", DbType.String)
            cmd.Parameters.Add("@LASTMODIFIEDSCREEN", DbType.Int32)
            cmd.Parameters.Add("@VATTYPE_ID", DbType.String)
            cmd.Parameters.Add("@ISBOX", DbType.Int32)
            cmd.Parameters.Add("@BOX_QNT", DbType.Int32)
            cmd.Parameters.Add("@OFFERFROMDATE", DbType.String)
            cmd.Parameters.Add("@OFFERTODATE", DbType.String)
            cmd.Parameters.Add("@BUY_AMT_NO_VAT", DbType.Decimal)
            cmd.Parameters.Add("@BUY_AMT_NEW", DbType.Decimal)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)
            Return cmd
        End Function

        Private Sub ExecuteProductUpsert(cmd As SQLiteCommand, dr As OracleDataReader)
            cmd.Parameters("@UUID").Value = dr("UUID")
            cmd.Parameters("@DESCRIPTION").Value = If(IsDBNull(dr("DESCRIPTION")), DBNull.Value, dr("DESCRIPTION"))
            cmd.Parameters("@MIN_QUANTITY").Value = If(IsDBNull(dr("MIN_QUANTITY")), DBNull.Value, dr("MIN_QUANTITY"))
            cmd.Parameters("@AVAIL_QUANTITY").Value = If(IsDBNull(dr("AVAIL_QUANTITY")), 0, dr("AVAIL_QUANTITY"))
            cmd.Parameters("@ALERT_ON_MIN").Value = If(IsDBNull(dr("ALERT_ON_MIN")), DBNull.Value, dr("ALERT_ON_MIN"))
            cmd.Parameters("@EXPIRY_DATE").Value = If(IsDBNull(dr("EXPIRY_DATE")), DBNull.Value, Convert.ToDateTime(dr("EXPIRY_DATE")).ToString("yyyy-MM-dd"))
            cmd.Parameters("@ALERT_ON_EXPIRY").Value = If(IsDBNull(dr("ALERT_ON_EXPIRY")), DBNull.Value, dr("ALERT_ON_EXPIRY"))
            cmd.Parameters("@ALERT_DATE").Value = If(IsDBNull(dr("ALERT_DATE")), DBNull.Value, Convert.ToDateTime(dr("ALERT_DATE")).ToString("yyyy-MM-dd"))
            cmd.Parameters("@SERNO").Value = dr("SERNO")
            cmd.Parameters("@BUY_AMT").Value = If(IsDBNull(dr("BUY_AMT")), DBNull.Value, dr("BUY_AMT"))
            cmd.Parameters("@SELL_AMT").Value = If(IsDBNull(dr("SELL_AMT")), DBNull.Value, dr("SELL_AMT"))
            cmd.Parameters("@CATEGORY_ID").Value = If(IsDBNull(dr("CATEGORY_ID")), DBNull.Value, dr("CATEGORY_ID"))
            cmd.Parameters("@SUPPLIER_ID").Value = If(IsDBNull(dr("SUPPLIER_ID")), DBNull.Value, dr("SUPPLIER_ID"))
            cmd.Parameters("@NOTES").Value = If(IsDBNull(dr("NOTES")), DBNull.Value, dr("NOTES"))
            cmd.Parameters("@STOCK_QUANTITY").Value = If(IsDBNull(dr("STOCK_QUANTITY")), DBNull.Value, dr("STOCK_QUANTITY"))
            cmd.Parameters("@PROFIT_PERCENT").Value = If(IsDBNull(dr("PROFIT_PERCENT")), DBNull.Value, dr("PROFIT_PERCENT"))
            cmd.Parameters("@AMT_PROFIT").Value = If(IsDBNull(dr("AMT_PROFIT")), DBNull.Value, dr("AMT_PROFIT"))
            cmd.Parameters("@OFFER").Value = If(IsDBNull(dr("OFFER")), DBNull.Value, dr("OFFER"))
            cmd.Parameters("@OFFER_TYPE").Value = If(IsDBNull(dr("OFFER_TYPE")), DBNull.Value, dr("OFFER_TYPE"))
            cmd.Parameters("@OFFER_X").Value = If(IsDBNull(dr("OFFER_X")), DBNull.Value, dr("OFFER_X"))
            cmd.Parameters("@OFFER_Y").Value = If(IsDBNull(dr("OFFER_Y")), DBNull.Value, dr("OFFER_Y"))
            cmd.Parameters("@OFFER_DISC").Value = If(IsDBNull(dr("OFFER_DISC")), DBNull.Value, dr("OFFER_DISC"))
            cmd.Parameters("@OFFER_AT").Value = If(IsDBNull(dr("OFFER_AT")), DBNull.Value, dr("OFFER_AT"))
            cmd.Parameters("@LASTMODIFIEDBY").Value = If(IsDBNull(dr("LASTMODIFIEDBY")), DBNull.Value, dr("LASTMODIFIEDBY"))
            cmd.Parameters("@LASTMODIFIEDSCREEN").Value = If(IsDBNull(dr("LASTMODIFIEDSCREEN")), DBNull.Value, dr("LASTMODIFIEDSCREEN"))
            cmd.Parameters("@VATTYPE_ID").Value = If(IsDBNull(dr("VATTYPE_ID")), DBNull.Value, dr("VATTYPE_ID"))
            cmd.Parameters("@ISBOX").Value = If(IsDBNull(dr("ISBOX")), DBNull.Value, dr("ISBOX"))
            cmd.Parameters("@BOX_QNT").Value = If(IsDBNull(dr("BOX_QNT")), DBNull.Value, dr("BOX_QNT"))
            cmd.Parameters("@OFFERFROMDATE").Value = If(IsDBNull(dr("OFFERFROMDATE")), DBNull.Value, Convert.ToDateTime(dr("OFFERFROMDATE")).ToString("yyyy-MM-dd"))
            cmd.Parameters("@OFFERTODATE").Value = If(IsDBNull(dr("OFFERTODATE")), DBNull.Value, Convert.ToDateTime(dr("OFFERTODATE")).ToString("yyyy-MM-dd"))
            cmd.Parameters("@BUY_AMT_NO_VAT").Value = If(IsDBNull(dr("BUY_AMT_NO_VAT")), DBNull.Value, dr("BUY_AMT_NO_VAT"))
            cmd.Parameters("@BUY_AMT_NEW").Value = If(IsDBNull(dr("BUY_AMT_NEW")), DBNull.Value, dr("BUY_AMT_NEW"))
            cmd.Parameters("@KIOSKID").Value = If(IsDBNull(dr("KIOSKID")), DBNull.Value, dr("KIOSKID"))
            cmd.Parameters("@UPDATED_AT").Value = If(IsDBNull(dr("UPDATED_AT")), DBNull.Value, Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss"))
            Try
                ExecuteSQLiteNonQuery(cmd)
            Catch ex As Exception

                MessageBox.Show(
        "Product: " & dr("DESCRIPTION").ToString() & vbCrLf &
        "UUID: " & dr("UUID").ToString() & vbCrLf &
        "CATEGORY_ID: " & dr("CATEGORY_ID").ToString() & vbCrLf &
        "SUPPLIER_ID: " & dr("SUPPLIER_ID").ToString() & vbCrLf &
        "VATTYPE_ID: " & dr("VATTYPE_ID").ToString())

                Debug.WriteLine("Product: " & dr("DESCRIPTION").ToString() & vbCrLf &
        "UUID: " & dr("UUID").ToString() & vbCrLf &
        "CATEGORY_ID: " & dr("CATEGORY_ID").ToString() & vbCrLf &
        "SUPPLIER_ID: " & dr("SUPPLIER_ID").ToString() & vbCrLf &
        "VATTYPE_ID: " & dr("VATTYPE_ID").ToString())


                Throw

            End Try
        End Sub

        Public Sub SyncProducts()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)

                Using pragmaCmd As New SQLiteCommand("PRAGMA journal_mode=WAL;", sqliteConn)
                    pragmaCmd.ExecuteNonQuery()
                End Using

                Dim lastSync As DateTime = GetLastSync(sqliteConn, "PRODUCTS")
                Dim sql As String =
                                    "
                                    SELECT
                                        DESCRIPTION,
                                        MIN_QUANTITY,
                                        AVAIL_QUANTITY,
                                        ALERT_ON_MIN,
                                        EXPIRY_DATE,
                                        ALERT_ON_EXPIRY,
                                        ALERT_DATE,
                                        SERNO,
                                        BUY_AMT,
                                        SELL_AMT,
                                        CATEGORY_ID,
                                        SUPPLIER_ID,
                                        NOTES,
                                        STOCK_QUANTITY,
                                        PROFIT_PERCENT,
                                        AMT_PROFIT,
                                        OFFER,
                                        OFFER_TYPE,
                                        OFFER_X,
                                        OFFER_Y,
                                        OFFER_DISC,
                                        OFFER_AT,
                                        LASTMODIFIEDBY,
                                        LASTMODIFIEDSCREEN,
                                        VATTYPE_ID,
                                        ISBOX,
                                        BOX_QNT,
                                        OFFERFROMDATE,
                                        OFFERTODATE,
                                        BUY_AMT_NO_VAT,
                                        BUY_AMT_NEW,
                                        KIOSKID,
                                        UPDATED_AT,
                                        UUID
                                    FROM PRODUCTS
                                    WHERE KIOSKID = :KIOSKID
                                    AND UPDATED_AT > :LASTSYNC
                                    ORDER BY UPDATED_AT
                                    "
                Try
                    Using oracleCmd As New OracleCommand(sql, conn)
                        oracleCmd.BindByName = True
                        oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        'oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync
                        oracleCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = New Oracle.ManagedDataAccess.Types.OracleTimeStamp(lastSync)
                        Debug.WriteLine(lastSync.ToString("dd-MMM-yyyy hh:mm:ss.fffffff tt"))

                        Dim count As Integer = 0
                        Using reader = ExecuteOracleReader(oracleCmd)
                            Dim newestTimestamp As DateTime = lastSync
                            SyncLock SQLiteWriteLock
                                Using trans = sqliteConn.BeginTransaction()

                                    Dim upsertCmd = CreateProductUpsertCommand(sqliteConn)
                                    upsertCmd.Transaction = trans

                                    While reader.Read()
                                        count += 1

                                        ExecuteProductUpsert(upsertCmd, reader)

                                        If Not IsDBNull(reader("UPDATED_AT")) Then
                                            Dim updatedAt As DateTime = Convert.ToDateTime(reader("UPDATED_AT"))
                                            If updatedAt > newestTimestamp Then
                                                newestTimestamp = updatedAt
                                            End If
                                        End If
                                    End While
                                    trans.Commit()
                                End Using
                            End SyncLock
                            'MessageBox.Show("Rows read from Oracle: " & count)
                            SaveLastSync(sqliteConn, newestTimestamp.AddMilliseconds(-1), "PRODUCTS")
                        End Using
                    End Using
                Catch ex As SQLiteException

                    If ex.Message.Contains("FOREIGN KEY") Then

                        Using cmd As New SQLiteCommand("PRAGMA foreign_key_check;", sqliteConn)

                            Using dr = cmd.ExecuteReader()

                                While dr.Read()

                                    Debug.WriteLine(
                        "Table: " & dr(0).ToString() &
                        " RowId: " & dr(1).ToString() &
                        " Parent: " & dr(2).ToString() &
                        " FK Index: " & dr(3).ToString())

                                End While
                            End Using
                        End Using
                    End If
                    Throw
                End Try
            End Using
        End Sub

        Public Sub SyncMissingProducts(missingUUIDs As List(Of String))

            If missingUUIDs Is Nothing OrElse missingUUIDs.Count = 0 Then
                Return
            End If

            Using sqliteConn As New SQLiteConnection(
        "Data Source=kiosk.db;BusyTimeout=10000;")

                sqliteConn.Open()
                EnableForeignKeys(sqliteConn)

                Using pragmaCmd As New SQLiteCommand(
            "PRAGMA journal_mode=WAL;",
            sqliteConn)

                    pragmaCmd.ExecuteNonQuery()

                End Using

                Try

                    Const sql As String =
                "
                SELECT
                    DESCRIPTION,
                    MIN_QUANTITY,
                    AVAIL_QUANTITY,
                    ALERT_ON_MIN,
                    EXPIRY_DATE,
                    ALERT_ON_EXPIRY,
                    ALERT_DATE,
                    SERNO,
                    BUY_AMT,
                    SELL_AMT,
                    CATEGORY_ID,
                    SUPPLIER_ID,
                    NOTES,
                    STOCK_QUANTITY,
                    PROFIT_PERCENT,
                    AMT_PROFIT,
                    OFFER,
                    OFFER_TYPE,
                    OFFER_X,
                    OFFER_Y,
                    OFFER_DISC,
                    OFFER_AT,
                    LASTMODIFIEDBY,
                    LASTMODIFIEDSCREEN,
                    VATTYPE_ID,
                    ISBOX,
                    BOX_QNT,
                    OFFERFROMDATE,
                    OFFERTODATE,
                    BUY_AMT_NO_VAT,
                    BUY_AMT_NEW,
                    KIOSKID,
                    UPDATED_AT,
                    UUID
                FROM PRODUCTS
                WHERE KIOSKID = :KIOSKID
                AND UUID = :UUID
                "

                    SyncLock SQLiteWriteLock

                        Using trans As SQLiteTransaction =
                    sqliteConn.BeginTransaction()

                            Try

                                Dim upsertCmd =
                            CreateProductUpsertCommand(sqliteConn)

                                upsertCmd.Transaction = trans

                                Using oracleCmd As New OracleCommand(sql, conn)

                                    oracleCmd.BindByName = True

                                    Dim kioskParameter =
                                oracleCmd.Parameters.Add(
                                    "KIOSKID",
                                    OracleDbType.Varchar2)

                                    Dim uuidParameter =
                                oracleCmd.Parameters.Add(
                                    "UUID",
                                    OracleDbType.Varchar2)

                                    kioskParameter.Value = kioskId

                                    Dim count As Integer = 0

                                    For Each uuid As String In missingUUIDs

                                        If String.IsNullOrWhiteSpace(uuid) Then
                                            Continue For
                                        End If

                                        Try

                                            uuidParameter.Value = uuid.Trim()

                                            Debug.WriteLine(
                                        "Syncing missing product: " &
                                        uuid)

                                            Using reader =
                                        ExecuteOracleReader(oracleCmd)

                                                If reader.Read() Then

                                                    ExecuteProductUpsert(
                                                upsertCmd,
                                                reader)

                                                    count += 1

                                                    Debug.WriteLine(
                                                "Product synced: " &
                                                uuid)

                                                Else

                                                    Debug.WriteLine(
                                                "Product not found in Oracle: " &
                                                uuid)

                                                End If

                                            End Using

                                        Catch ex As Exception

                                            Debug.WriteLine(
                                        "Error syncing product " &
                                        uuid &
                                        ": " &
                                        ex.ToString())

                                            CreateExceptionFile(
                                        "SyncMissingProducts UUID=" &
                                        uuid &
                                        " " &
                                        ex.ToString(),
                                        "")

                                            'Continue with the next product
                                        End Try

                                    Next

                                    trans.Commit()

                                    Debug.WriteLine(
                                "Missing products synced: " &
                                count &
                                " / " &
                                missingUUIDs.Count)

                                End Using

                            Catch

                                Try
                                    trans.Rollback()
                                Catch
                                End Try

                                Throw

                            End Try

                        End Using

                    End SyncLock

                Catch ex As SQLiteException

                    If ex.Message.Contains("FOREIGN KEY") Then

                        Using cmd As New SQLiteCommand(
                    "PRAGMA foreign_key_check;",
                    sqliteConn)

                            Using dr = cmd.ExecuteReader()

                                While dr.Read()

                                    Debug.WriteLine(
                                "Table: " & dr(0).ToString() &
                                " RowId: " & dr(1).ToString() &
                                " Parent: " & dr(2).ToString() &
                                " FK Index: " & dr(3).ToString())

                                End While

                            End Using

                        End Using

                    End If

                    Throw

                End Try

            End Using

        End Sub


        Private Function GetLastSync(conn As SQLiteConnection, TableName As String) As DateTime
            Dim sql As String = "
                            SELECT VALUE
                            FROM SYNC_METADATA
                            WHERE KEY='" + TableName + "_LAST_SYNC'
                            AND KIOSKID=:KIOSKID
                            "

            Using cmd As New SQLiteCommand(sql, conn)
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                Dim result = cmd.ExecuteScalar()

                If result Is Nothing _
                OrElse result Is DBNull.Value Then
                    Return New DateTime(2000, 1, 1)
                End If

                Return DateTime.Parse(result.ToString())
            End Using
        End Function

        Private Sub SaveLastSync(conn As SQLiteConnection, syncDate As DateTime, TableName As String)
            Dim sql As String = "
                            INSERT INTO SYNC_METADATA
                            (
                                KEY,
                                VALUE,
                                KIOSKID
                            )
                            VALUES
                            (
                                '" + TableName + "_LAST_SYNC',
                                @VALUE,
                                '" + kioskId + "'
                            )
                            ON CONFLICT(KEY)
                            DO UPDATE SET
                                VALUE = excluded.VALUE
                            "

            Using cmd As New SQLiteCommand(sql, conn)
                'cmd.Parameters.AddWithValue("@VALUE", syncDate.ToString("yyyy-MM-dd HH:mm:ss"))
                cmd.Parameters.AddWithValue("@VALUE", syncDate.ToString("O"))
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Private Sub EnableForeignKeys(conn As SQLiteConnection)
            Using cmd As New SQLiteCommand("PRAGMA foreign_keys = ON;", conn)
                cmd.ExecuteNonQuery()
            End Using
        End Sub

        Public Sub UploadButtons()
            For i As Integer = 1 To 23
                UploadSingleButton(i)
            Next
        End Sub

        Private Sub UploadSingleButton(buttonIndex As Integer)
            Const WhoAmI As String = "UploadSingleButton"
            Dim tableName As String = "BTN_POS" & buttonIndex
            Dim detailTableName As String = tableName & "_DET"

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                '----------------------------------------------------------
                ' Check whether either table requires synchronization
                '----------------------------------------------------------
                Dim hasChanges As Boolean = False
                For Each tbl As String In {tableName, detailTableName}
                    Dim sql As String = "SELECT COUNT(*) " & "FROM " & tbl & " " & "WHERE SYNC_STATUS=1 " & "AND KIOSKID=@KIOSKID"
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        If Convert.ToInt32(cmd.ExecuteScalar()) > 0 Then
                            hasChanges = True
                            Exit For
                        End If
                    End Using
                Next
                If Not hasChanges Then Exit Sub

                Dim oracleTran As OracleTransaction = conn.BeginTransaction()
                Try
                    '----------------------------------------------------------
                    ' Delete Oracle detail rows
                    '----------------------------------------------------------
                    Dim sql As String = "DELETE FROM " & detailTableName & " WHERE KIOSKID=:KIOSKID"
                    Using cmd As New OracleCommand(sql, conn)
                        cmd.Transaction = oracleTran
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        SyncLock SQLiteWriteLock
                            cmd.ExecuteNonQuery()
                        End SyncLock
                    End Using

                    '----------------------------------------------------------
                    ' Delete Oracle button rows
                    '----------------------------------------------------------
                    sql = "DELETE FROM " & tableName & " WHERE KIOSKID=:KIOSKID"
                    Using cmd As New OracleCommand(sql, conn)
                        cmd.Transaction = oracleTran
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        SyncLock SQLiteWriteLock
                            cmd.ExecuteNonQuery()
                        End SyncLock
                    End Using

                    '----------------------------------------------------------
                    ' Upload BTN_POSx
                    '----------------------------------------------------------
                    sql = "SELECT * FROM " & tableName & " WHERE KIOSKID=@KIOSKID"
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        Using dr = cmd.ExecuteReader()
                            While dr.Read()
                                InsertRow(dr, tableName, oracleTran)
                            End While
                        End Using
                    End Using

                    '----------------------------------------------------------
                    ' Upload BTN_POSx_DET
                    '----------------------------------------------------------
                    sql = "SELECT * FROM " & detailTableName & " WHERE KIOSKID=@KIOSKID"
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        Using dr = cmd.ExecuteReader()
                            While dr.Read()
                                InsertRow(dr, detailTableName, oracleTran)
                            End While
                        End Using
                    End Using
                    oracleTran.Commit()

                    '----------------------------------------------------------
                    ' Mark SQLite rows as synchronized
                    '----------------------------------------------------------
                    Using sqliteTran = sqliteConn.BeginTransaction()
                        sql = "UPDATE " & tableName & " SET SYNC_STATUS=0 WHERE KIOSKID=@KIOSKID"
                        Using cmd As New SQLiteCommand(sql, sqliteConn, sqliteTran)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                            SyncLock SQLiteWriteLock
                                cmd.ExecuteNonQuery()
                            End SyncLock
                        End Using

                        sql = "UPDATE " & detailTableName & " SET SYNC_STATUS=0 WHERE KIOSKID=@KIOSKID"
                        Using cmd As New SQLiteCommand(sql, sqliteConn, sqliteTran)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                            SyncLock SQLiteWriteLock
                                cmd.ExecuteNonQuery()
                            End SyncLock
                        End Using
                        sqliteTran.Commit()
                    End Using
                Catch ex As Exception
                    Try
                        oracleTran.Rollback()
                    Catch
                    End Try
                    CreateExceptionFile(WhoAmI & vbCrLf & ex.ToString(), tableName)
                End Try
            End Using
        End Sub

        Private Sub InsertRow(dr As SQLiteDataReader, tableName As String, tran As OracleTransaction)
            Dim columns As New List(Of String)
            Dim values As New List(Of String)

            For i As Integer = 0 To dr.FieldCount - 1
                Dim col As String = dr.GetName(i).ToUpper()
                If col = "SYNC_STATUS" Then
                    Continue For
                End If

                columns.Add(col)
                values.Add(":" & col)

            Next

            Dim sql As String = "INSERT INTO " & tableName &
                                " (" & String.Join(",", columns) & ")" &
                                " VALUES (" & String.Join(",", values) & ")"

            Using cmd As New OracleCommand(sql, conn)
                cmd.Transaction = tran
                cmd.BindByName = True
                For i As Integer = 0 To dr.FieldCount - 1
                    Dim col As String = dr.GetName(i).ToUpper()
                    If col = "SYNC_STATUS" Then
                        Continue For
                    End If
                    AddOracleParameter(cmd, col, dr(i))
                Next
                ExecuteOracleNonQueryWithRetry(cmd)
            End Using
        End Sub

        Private Sub AddOracleParameter(cmd As OracleCommand, columnName As String, value As Object)
            Dim p As OracleParameter

            Select Case columnName.ToUpper()

        '------------------------------------------------------
        ' TIMESTAMP columns
        '------------------------------------------------------
                Case "CREATED_ON",
             "UPDATED_AT",
             "EXPIRY_DATE",
             "ALERT_DATE",
             "OFFERFROMDATE",
             "OFFERTODATE",
             "LOGIN_WHEN",
             "LOGOUT_WHEN"

                    p = cmd.Parameters.Add(columnName, OracleDbType.TimeStamp)

                    If value Is DBNull.Value _
            OrElse value Is Nothing _
            OrElse String.IsNullOrWhiteSpace(value.ToString()) Then

                        p.Value = DBNull.Value

                    Else

                        Dim dt As DateTime

                        If TypeOf value Is DateTime Then

                            dt = CType(value, DateTime)

                        Else

                            Dim s As String = value.ToString().Trim()

                            Dim formats() As String =
                    {
                        "yyyy-MM-dd HH:mm:ss.fff",
                        "yyyy-MM-dd HH:mm:ss",
                        "dd-MMM-yy",
                        "d-MMM-yy",
                        "dd-MMM-yyyy",
                        "d-MMM-yyyy",
                        "yyyy-MM-dd"
                    }

                            If DateTime.TryParseExact(s,
                                              formats,
                                              Globalization.CultureInfo.InvariantCulture,
                                              Globalization.DateTimeStyles.None,
                                              dt) Then

                                p.Value = dt

                            ElseIf DateTime.TryParse(s, dt) Then

                                p.Value = dt

                            Else

                                p.Value = DBNull.Value

                            End If

                        End If

                    End If

        '------------------------------------------------------
        ' Integer columns
        '------------------------------------------------------
                Case "SERNO",
             "PRODUCT_SERNO",
             "RECEIPT_SERNO",
             "MIN_QUANTITY",
             "AVAIL_QUANTITY",
             "STOCK_QUANTITY",
             "QUANTITY",
             "VAT",
             "ACCESS_LEVEL",
             "IS_ACTIVE",
             "IS_UNLOCK",
             "VIEW_REPORTS",
             "EDIT_PROD",
             "EDIT_PROD_FULL",
             "ALERT_ON_MIN",
             "ALERT_ON_EXPIRY",
             "OFFER",
             "OFFER_TYPE",
             "OFFER_X",
             "OFFER_Y",
             "OFFER_AT",
             "LASTMODIFIEDSCREEN",
             "ISBOX",
             "BOX_QNT"

                    p = cmd.Parameters.Add(columnName, OracleDbType.Int32)

                    If value Is DBNull.Value Then
                        p.Value = DBNull.Value
                    Else
                        p.Value = Convert.ToInt32(value)
                    End If

        '------------------------------------------------------
        ' Decimal columns
        '------------------------------------------------------
                Case "BUY_AMT",
             "SELL_AMT",
             "BUY_AMT_NO_VAT",
             "BUY_AMT_NEW",
             "AMOUNT",
             "AMOUNTVAT",
             "TOTAL_AMT",
             "TOTAL_DISCOUNT",
             "PAYMENT_AMT",
             "AMT_WITH_DISC",
             "RETURN_AMT",
             "VAT0",
             "VAT3",
             "VAT5",
             "VAT19",
             "PROFIT_PERCENT",
             "AMT_PROFIT",
             "OFFER_DISC",
             "AMOUNTLAXEIAONLOGIN"

                    p = cmd.Parameters.Add(columnName, OracleDbType.Decimal)

                    If value Is DBNull.Value Then
                        p.Value = DBNull.Value
                    Else
                        p.Value = Convert.ToDecimal(value)
                    End If

        '------------------------------------------------------
        ' Notes CLOB
        '------------------------------------------------------
                Case "NOTES"

                    p = cmd.Parameters.Add(columnName, OracleDbType.Clob)

                    If value Is DBNull.Value Then
                        p.Value = DBNull.Value
                    Else
                        p.Value = value.ToString()
                    End If

                    '------------------------------------------------------
                    ' Everything else
                    '------------------------------------------------------
                Case Else

                    p = cmd.Parameters.Add(columnName, OracleDbType.Varchar2)

                    If value Is DBNull.Value Then
                        p.Value = DBNull.Value
                    Else
                        p.Value = value.ToString()
                    End If

            End Select

        End Sub

        Public Sub UploadGlobalParams()

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Dim selectSql As String =
                                        "
                                        SELECT
                                            PARAMKEY,
                                            PARAMVALUE,
                                            KIOSKID,
                                            UPDATED_AT
                                        FROM GLOBAL_PARAMS
                                        WHERE SYNC_STATUS = 1
                                        ORDER BY UPDATED_AT
                                        "

                Using selectCmd As New SQLiteCommand(selectSql, sqliteConn)
                    Using reader = selectCmd.ExecuteReader()
                        While reader.Read()
                            UploadGlobalParam(sqliteConn, reader)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadGlobalParam(sqliteConn As SQLiteConnection, reader As SQLiteDataReader)
            Dim WhoAmI As String = "UploadGlobalParam"
            Dim mergeSql As String =
                                    "
                            MERGE INTO GLOBAL_PARAMS g

                            USING
                            (
                            SELECT

                            :PARAMKEY PARAMKEY,
                            :PARAMVALUE PARAMVALUE,
                            :KIOSKID KIOSKID,
                            :UPDATED_AT UPDATED_AT

                            FROM dual

                            ) x

                            ON
                            (
                            g.PARAMKEY=x.PARAMKEY
                            AND g.KIOSKID=x.KIOSKID
                            )

                            WHEN MATCHED THEN

                            UPDATE SET

                            g.PARAMVALUE=x.PARAMVALUE,
                            g.UPDATED_AT=x.UPDATED_AT

                            WHEN NOT MATCHED THEN

                            INSERT
                            (
                            PARAMKEY,
                            PARAMVALUE,
                            KIOSKID,
                            UPDATED_AT
                            )

                            VALUES
                            (
                            x.PARAMKEY,
                            x.PARAMVALUE,
                            x.KIOSKID,
                            x.UPDATED_AT
                            )
                            "

            Using oracleCmd As New OracleCommand(mergeSql, conn)
                oracleCmd.BindByName = True
                oracleCmd.Parameters.Add("PARAMKEY", OracleDbType.Varchar2).Value = reader("PARAMKEY").ToString()
                oracleCmd.Parameters.Add("PARAMVALUE", OracleDbType.Varchar2).Value = If(IsDBNull(reader("PARAMVALUE")), DBNull.Value, reader("PARAMVALUE"))
                oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = reader("KIOSKID").ToString()
                oracleCmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(reader("UPDATED_AT"))
                Try
                    ExecuteOracleNonQueryWithRetry(oracleCmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                    Exit Sub
                End Try
            End Using
            MarkGlobalParamSynced(sqliteConn, reader("PARAMKEY").ToString())
        End Sub

        Private Sub MarkGlobalParamSynced(sqliteConn As SQLiteConnection, paramKey As String)
            Dim sql As String =
                                "
                                    UPDATE GLOBAL_PARAMS
                                    SET SYNC_STATUS=0
                                    WHERE PARAMKEY=@PARAMKEY
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@PARAMKEY", paramKey)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub UploadCategories()

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Dim sql As String =
                                    "
                                    SELECT
                                        UUID,
                                        DESCRIPTION,
                                        VAT,
                                        KIOSKID,
                                        UPDATED_AT,
                                        ISDELETED
                                    FROM CATEGORIES
                                    WHERE SYNC_STATUS = 1
                                    ORDER BY UPDATED_AT
                                    "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    Using reader As SQLiteDataReader = cmd.ExecuteReader()
                        While reader.Read()
                            UploadCategory(sqliteConn, reader)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadCategory(sqliteConn As SQLiteConnection, reader As SQLiteDataReader)
            Dim WhoAmI As String = "UploadCategory"
            Dim uuid As String = reader("UUID").ToString()
            Dim description As Object = If(IsDBNull(reader("DESCRIPTION")), DBNull.Value, reader("DESCRIPTION").ToString())
            Dim vat As Object = If(IsDBNull(reader("VAT")), DBNull.Value, Convert.ToDecimal(reader("VAT")))
            Dim kiosk As Object = If(IsDBNull(reader("KIOSKID")), DBNull.Value, reader("KIOSKID").ToString())
            Dim isDeleted As Object = If(IsDBNull(reader("ISDELETED")), DBNull.Value, Convert.ToBoolean(reader("ISDELETED")))

            '-------------------------
            ' UPDATE
            '-------------------------

            Dim updateSql As String =
                                    "
                                    UPDATE CATEGORIES
                                       SET DESCRIPTION = :DESCRIPTION,
                                           VAT = :VAT,
                                           KIOSKID = :KIOSKID,
                                           UPDATED_AT = SYSTIMESTAMP,
                                             ISDELETED = :ISDELETED      
                                     WHERE UUID = :UUID
                                    "

            Dim rows As Integer
            Using cmd As New OracleCommand(updateSql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value = description
                cmd.Parameters.Add("VAT", OracleDbType.Decimal).Value = vat
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kiosk
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = uuid
                cmd.Parameters.Add("ISDELETED", OracleDbType.Int32).Value = If(isDeleted Is DBNull.Value, 0, Convert.ToInt32(isDeleted))
                Try
                    rows = ExecuteOracleNonQueryWithRetry(cmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                End Try

            End Using

            '-------------------------
            ' INSERT
            '-------------------------
            If rows = 0 Then
                Dim insertSql As String =
                                        "
                                        INSERT INTO CATEGORIES
                                        (
                                            UUID,
                                            DESCRIPTION,
                                            VAT,
                                            KIOSKID,
                                            UPDATED_AT,
                                            ISDELETED
                                        )
                                        VALUES
                                        (
                                            :UUID,
                                            :DESCRIPTION,
                                            :VAT,
                                            :KIOSKID,
                                            SYSTIMESTAMP,
                                            :ISDELETED
                                        )
                                        "

                Using cmd As New OracleCommand(insertSql, conn)
                    cmd.BindByName = True
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = uuid
                    cmd.Parameters.Add("DESCRIPTION", OracleDbType.Varchar2).Value = description
                    cmd.Parameters.Add("VAT", OracleDbType.Decimal).Value = vat
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kiosk
                    cmd.Parameters.Add("ISDELETED", OracleDbType.Int32).Value = If(isDeleted Is DBNull.Value, 0, Convert.ToInt32(isDeleted))
                    Try
                        ExecuteOracleNonQueryWithRetry(cmd)
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                        Exit Sub
                    End Try
                End Using
            End If
            MarkCategorySynced(sqliteConn, uuid)
        End Sub

        Private Sub MarkCategorySynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                                "
                                UPDATE CATEGORIES
                                SET SYNC_STATUS = 0
                                WHERE UUID = @UUID
                                "
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub UploadSuppliers()

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Dim sql As String =
                                "
                                SELECT *
                                FROM SUPPLIERS
                                WHERE KIOSKID=@KIOSKID
                                  AND SYNC_STATUS=1
                                ORDER BY UPDATED_AT
                                "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            UploadSupplier(sqliteConn, reader)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadSupplier(sqliteConn As SQLiteConnection, reader As SQLiteDataReader)
            Dim WhoAmI As String = "UploadSupplier"
            Dim mergeSql As String =
                                    "
                            MERGE INTO SUPPLIERS s

                            USING
                            (
                                SELECT

                                    :UUID UUID,
                                    :S_NAME S_NAME,
                                    :PHONE_1 PHONE_1,
                                    :PHONE_2 PHONE_2,
                                    :EMAIL EMAIL,
                                    :CONTACT_NAME CONTACT_NAME,
                                    :MON MON,
                                    :TUE TUE,
                                    :WED WED,
                                    :THU THU,
                                    :FRI FRI,
                                    :NOTES NOTES,
                                    :ISDEFAULT ISDEFAULT,
                                    :KIOSKID KIOSKID,
                                    :UPDATED_AT UPDATED_AT,
                                    :ISDELETED ISDELETED
                                FROM dual

                            ) x

                            ON
                            (
                                s.UUID=x.UUID
                            )

                            WHEN MATCHED THEN

                            UPDATE SET

                                s.S_NAME=x.S_NAME,
                                s.PHONE_1=x.PHONE_1,
                                s.PHONE_2=x.PHONE_2,
                                s.EMAIL=x.EMAIL,
                                s.CONTACT_NAME=x.CONTACT_NAME,
                                s.MON=x.MON,
                                s.TUE=x.TUE,
                                s.WED=x.WED,
                                s.THU=x.THU,
                                s.FRI=x.FRI,
                                s.NOTES=x.NOTES,
                                s.ISDEFAULT=x.ISDEFAULT,
                                s.KIOSKID=x.KIOSKID,
                                s.UPDATED_AT=x.UPDATED_AT,
                                s.ISDELETED=x.ISDELETED

                            WHEN NOT MATCHED THEN

                            INSERT
                            (
                                UUID,
                                S_NAME,
                                PHONE_1,
                                PHONE_2,
                                EMAIL,
                                CONTACT_NAME,
                                MON,
                                TUE,
                                WED,
                                THU,
                                FRI,
                                NOTES,
                                ISDEFAULT,
                                KIOSKID,
                                UPDATED_AT,
                                ISDELETED
                            )

                            VALUES
                            (
                                x.UUID,
                                x.S_NAME,
                                x.PHONE_1,
                                x.PHONE_2,
                                x.EMAIL,
                                x.CONTACT_NAME,
                                x.MON,
                                x.TUE,
                                x.WED,
                                x.THU,
                                x.FRI,
                                x.NOTES,
                                x.ISDEFAULT,
                                x.KIOSKID,
                                x.UPDATED_AT,
                                x.ISDELETED
                            )
                            "

            Using cmd As New OracleCommand(mergeSql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = reader("UUID").ToString()
                cmd.Parameters.Add("S_NAME", OracleDbType.Varchar2).Value = If(IsDBNull(reader("S_NAME")), DBNull.Value, reader("S_NAME").ToString())
                cmd.Parameters.Add("PHONE_1", OracleDbType.Varchar2).Value = If(IsDBNull(reader("PHONE_1")), DBNull.Value, reader("PHONE_1").ToString())
                cmd.Parameters.Add("PHONE_2", OracleDbType.Varchar2).Value = If(IsDBNull(reader("PHONE_2")), DBNull.Value, reader("PHONE_2").ToString())
                cmd.Parameters.Add("EMAIL", OracleDbType.Varchar2).Value = If(IsDBNull(reader("EMAIL")), DBNull.Value, reader("EMAIL").ToString())
                cmd.Parameters.Add("CONTACT_NAME", OracleDbType.Varchar2).Value = If(IsDBNull(reader("CONTACT_NAME")), DBNull.Value, reader("CONTACT_NAME").ToString())
                cmd.Parameters.Add("MON", OracleDbType.Int32).Value = Convert.ToInt32(reader("MON"))
                cmd.Parameters.Add("TUE", OracleDbType.Int32).Value = Convert.ToInt32(reader("TUE"))
                cmd.Parameters.Add("WED", OracleDbType.Int32).Value = Convert.ToInt32(reader("WED"))
                cmd.Parameters.Add("THU", OracleDbType.Int32).Value = Convert.ToInt32(reader("THU"))
                cmd.Parameters.Add("FRI", OracleDbType.Int32).Value = Convert.ToInt32(reader("FRI"))
                cmd.Parameters.Add("NOTES", OracleDbType.Varchar2).Value = If(IsDBNull(reader("NOTES")), DBNull.Value, reader("NOTES").ToString())
                cmd.Parameters.Add("ISDEFAULT", OracleDbType.Int32).Value = 0
                cmd.Parameters.Add("ISDELETED", OracleDbType.Int32).Value = Convert.ToInt32(reader("ISDELETED"))
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = reader("KIOSKID").ToString()
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(reader("UPDATED_AT"))
                Try
                    ExecuteOracleNonQueryWithRetry(cmd)
                Catch ex As Exception
                    CreateExceptionFile(WhoAmI + " " + ex.Message, "")
                    Exit Sub
                End Try
            End Using
            MarkSupplierSynced(sqliteConn, reader("UUID").ToString())
        End Sub

        Private Sub MarkSupplierSynced(sqliteConn As SQLiteConnection, uuid As String)
            Dim sql As String =
                               "
                                UPDATE SUPPLIERS
                                SET SYNC_STATUS=0
                                WHERE UUID=@UUID
                               "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub UploadLottery()

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                'Delete existing Oracle rows
                Using cmd As New OracleCommand("DELETE FROM LOTTERY WHERE KIOSKID = :KIOSKID", conn)
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    SyncLock SQLiteWriteLock
                        cmd.ExecuteNonQuery()
                    End SyncLock
                End Using

                'Insert all SQLite rows
                Const sql As String =
                                    "
                                    SELECT BARCODE,
                                           KIOSKID,
                                           UPDATED_AT
                                    FROM LOTTERY
                                    WHERE KIOSKID=@KIOSKID
                                    ORDER BY BARCODE
                                    "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using reader = cmd.ExecuteReader()
                        While reader.Read()
                            InsertLotteryRow(reader)
                        End While
                    End Using
                End Using
                MarkLotterySynced(sqliteConn, kioskId)
            End Using
        End Sub

        Private Sub InsertLotteryRow(reader As SQLiteDataReader)
            Const sql As String =
                                "
                                INSERT INTO LOTTERY
                                (
                                    BARCODE,
                                    KIOSKID,
                                    UPDATED_AT
                                )
                                VALUES
                                (
                                    :BARCODE,
                                    :KIOSKID,
                                    :UPDATED_AT
                                )
                                "

            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True

                cmd.Parameters.Add("BARCODE", OracleDbType.Varchar2).Value = reader("BARCODE").ToString()
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = reader("KIOSKID").ToString()
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(reader("UPDATED_AT"))
                ExecuteOracleNonQueryWithRetry(cmd)
            End Using
        End Sub

        Private Sub MarkLotterySynced(sqliteConn As SQLiteConnection, kioskId As String)
            Const sql As String =
                                "
                                UPDATE LOTTERY
                                   SET SYNC_STATUS = 0
                                 WHERE KIOSKID = @KIOSKID
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub SyncButtonTables()
            Using conn As New SQLiteConnection("Data Source=kiosk.db")
                conn.Open()
                Dim x As Integer = 0
                Try
                    Using trans = conn.BeginTransaction()
                        For i As Integer = 1 To 23
                            x = i
                            SyncButtonTable(conn, trans, i)
                        Next
                        trans.Commit()
                    End Using
                Catch ex As Exception
                    MessageBox.Show(ex.Message)
                End Try
            End Using
        End Sub

        Private Sub SyncButtonTable(sqliteConn As SQLiteConnection, trans As SQLiteTransaction, buttonNo As Integer)
            SyncButtonHeader(sqliteConn, trans, buttonNo)
            SyncButtonDetails(sqliteConn, trans, buttonNo)
        End Sub

        Private Sub SyncButtonHeader(sqliteConn As SQLiteConnection, trans As SQLiteTransaction, buttonNo As Integer)
            Dim sql As String =
                                $"SELECT DISP_NAME,
                                 IS_VISIBLE,
                                 KIOSKID,
                                 UPDATED_AT
                                 FROM BTN_POS{buttonNo}
                                 WHERE KIOSKID=:KIOSKID"

            Using oraCmd As New OracleCommand(sql, conn)

                oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                Using dr = ExecuteOracleReader(oraCmd)
                    Dim sqliteCmd = CreateButtonHeaderUpsert(sqliteConn, trans, buttonNo)
                    While dr.Read()
                        sqliteCmd.Parameters("@DISP_NAME").Value = If(dr.IsDBNull(0), DBNull.Value, dr("DISP_NAME"))
                        sqliteCmd.Parameters("@IS_VISIBLE").Value = If(dr.IsDBNull(1), DBNull.Value, dr("IS_VISIBLE"))
                        sqliteCmd.Parameters("@KIOSKID").Value = dr("KIOSKID").ToString()
                        sqliteCmd.Parameters("@UPDATED_AT").Value = Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss")
                        sqliteCmd.ExecuteNonQuery()
                    End While
                End Using
            End Using
        End Sub

        Private Function CreateButtonHeaderUpsert(conn As SQLiteConnection, trans As SQLiteTransaction, buttonNo As Integer) As SQLiteCommand
            Dim sql As String =
                                $"
                                INSERT INTO BTN_POS{buttonNo}
                                (
                                    DISP_NAME,
                                    IS_VISIBLE,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS
                                )
                                VALUES
                                (
                                    @DISP_NAME,
                                    @IS_VISIBLE,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0
                                )
                                ON CONFLICT(KIOSKID)
                                DO UPDATE SET

                                    DISP_NAME=excluded.DISP_NAME,
                                    IS_VISIBLE=excluded.IS_VISIBLE,
                                    UPDATED_AT=excluded.UPDATED_AT
                                "

            Dim cmd As New SQLiteCommand(sql, conn, trans)

            cmd.Parameters.Add("@DISP_NAME", DbType.String)
            cmd.Parameters.Add("@IS_VISIBLE", DbType.Int32)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)
            Return cmd
        End Function

        Private Sub SyncButtonDetails(sqliteConn As SQLiteConnection, trans As SQLiteTransaction, buttonNo As Integer)

            Dim sql As String =
                                $"
                                SELECT
                                    PRODUCT_SERNO,
                                    PRODUCT_UUID,
                                    DISPLAY_DESC,
                                    SEQNO,
                                    KIOSKID,
                                    UPDATED_AT
                                FROM BTN_POS{buttonNo}_DET
                                WHERE KIOSKID=:KIOSKID
                        "

            Using oraCmd As New OracleCommand(sql, conn)

                oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                Using dr = oraCmd.ExecuteReader()
                    Dim sqliteCmd = CreateButtonDetailUpsert(sqliteConn, trans, buttonNo)

                    While dr.Read()
                        sqliteCmd.Parameters("@PRODUCT_SERNO").Value = If(dr.IsDBNull(0), DBNull.Value, dr("PRODUCT_SERNO"))
                        sqliteCmd.Parameters("@PRODUCT_UUID").Value = dr("PRODUCT_UUID").ToString()
                        sqliteCmd.Parameters("@DISPLAY_DESC").Value = If(dr.IsDBNull(2), DBNull.Value, dr("DISPLAY_DESC"))
                        sqliteCmd.Parameters("@SEQNO").Value = dr("SEQNO")
                        sqliteCmd.Parameters("@KIOSKID").Value = dr("KIOSKID").ToString()
                        sqliteCmd.Parameters("@UPDATED_AT").Value = Convert.ToDateTime(dr("UPDATED_AT")).ToString("yyyy-MM-dd HH:mm:ss")
                        sqliteCmd.ExecuteNonQuery()
                    End While
                End Using
            End Using
        End Sub

        Private Function CreateButtonDetailUpsert(conn As SQLiteConnection, trans As SQLiteTransaction, buttonNo As Integer) As SQLiteCommand

            ' Delete existing rows for this kiosk
            Dim sql As String =
                                $"
                                DELETE FROM BTN_POS{buttonNo}_DET
                                WHERE KIOSKID=@KIOSKID
                                "

            Using cmdDelete As New SQLiteCommand(sql, conn, trans)
                cmdDelete.Parameters.AddWithValue("@KIOSKID", kioskId)
                cmdDelete.ExecuteNonQuery()
            End Using

            sql =
            $"
            INSERT INTO BTN_POS{buttonNo}_DET
            (
                PRODUCT_SERNO,
                PRODUCT_UUID,
                DISPLAY_DESC,
                SEQNO,
                KIOSKID,
                UPDATED_AT,
                SYNC_STATUS
            )
            VALUES
            (
                @PRODUCT_SERNO,
                @PRODUCT_UUID,
                @DISPLAY_DESC,
                @SEQNO,
                @KIOSKID,
                @UPDATED_AT,
                0
            )

            ON CONFLICT(KIOSKID, PRODUCT_UUID)

            DO UPDATE SET
                PRODUCT_SERNO = excluded.PRODUCT_SERNO,
                DISPLAY_DESC  = excluded.DISPLAY_DESC,
                SEQNO         = excluded.SEQNO,
                UPDATED_AT    = excluded.UPDATED_AT
            "

            Dim cmd As New SQLiteCommand(sql, conn, trans)

            cmd.Parameters.Add("@PRODUCT_SERNO", DbType.Int64)
            cmd.Parameters.Add("@PRODUCT_UUID", DbType.String)
            cmd.Parameters.Add("@DISPLAY_DESC", DbType.String)
            cmd.Parameters.Add("@SEQNO", DbType.Int32)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)

            Return cmd
        End Function

        Public Sub SyncSessions()
            Dim sql As String =
                            "SELECT " &
                            "UUID, " &
                            "LOGIN_WHEN, " &
                            "IS_ACTIVE, " &
                            "MACHINE_NAME, " &
                            "USER_ID, " &
                            "LOGOUT_WHEN, " &
                            "AMOUNTLAXEIAONLOGIN, " &
                            "KIOSKID, " &
                            "UPDATED_AT " &
                            "FROM SESSIONS " &
                            "WHERE KIOSKID = :KIOSKID " &
                            "AND LOGIN_WHEN >= ADD_MONTHS(TRUNC(SYSDATE), -12)"

            Try
                isConnOpen()
            Catch ex As Exception
                Exit Sub
            End Try

            Using cmdOracle As New OracleCommand(sql, conn)

                cmdOracle.BindByName = True
                cmdOracle.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId

                Using dr As OracleDataReader = ExecuteOracleReader(cmdOracle)
                    Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                        sqliteConn.Open()

                        SyncLock SQLiteWriteLock
                            Using trans = sqliteConn.BeginTransaction()
                                Dim upsertCmd As SQLiteCommand = CreateSessionUpsertCommand(sqliteConn)
                                upsertCmd.Transaction = trans

                                While dr.Read()
                                    upsertCmd.Parameters("@UUID").Value = dr("UUID").ToString()
                                    upsertCmd.Parameters("@LOGIN_WHEN").Value = If(dr.IsDBNull(dr.GetOrdinal("LOGIN_WHEN")), DBNull.Value, CType(dr("LOGIN_WHEN"), DateTime).ToString("yyyy-MM-dd HH:mm:ss"))
                                    upsertCmd.Parameters("@IS_ACTIVE").Value = If(dr.IsDBNull(dr.GetOrdinal("IS_ACTIVE")), 0, Convert.ToInt32(dr("IS_ACTIVE")))
                                    upsertCmd.Parameters("@MACHINE_NAME").Value = If(dr.IsDBNull(dr.GetOrdinal("MACHINE_NAME")), DBNull.Value, dr("MACHINE_NAME").ToString())
                                    upsertCmd.Parameters("@USER_ID").Value = If(dr.IsDBNull(dr.GetOrdinal("USER_ID")), DBNull.Value, dr("USER_ID").ToString())
                                    upsertCmd.Parameters("@LOGOUT_WHEN").Value = If(dr.IsDBNull(dr.GetOrdinal("LOGOUT_WHEN")), DBNull.Value, CType(dr("LOGOUT_WHEN"), DateTime).ToString("yyyy-MM-dd HH:mm:ss"))
                                    upsertCmd.Parameters("@AMOUNTLAXEIAONLOGIN").Value = If(dr.IsDBNull(dr.GetOrdinal("AMOUNTLAXEIAONLOGIN")), 0, Convert.ToDouble(dr("AMOUNTLAXEIAONLOGIN")))
                                    upsertCmd.Parameters("@KIOSKID").Value = dr("KIOSKID").ToString()
                                    upsertCmd.Parameters("@UPDATED_AT").Value = If(dr.IsDBNull(dr.GetOrdinal("UPDATED_AT")), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), CType(dr("UPDATED_AT"), DateTime).ToString("yyyy-MM-dd HH:mm:ss"))
                                    ExecuteSQLiteNonQuery(upsertCmd)
                                End While
                                trans.Commit()
                            End Using
                        End SyncLock
                    End Using
                End Using
            End Using
        End Sub

        Private Function CreateSessionUpsertCommand(conn As SQLiteConnection) As SQLiteCommand
            Dim sql As String =
                                "
                                INSERT INTO SESSIONS
                                (
                                    UUID,
                                    LOGIN_WHEN,
                                    IS_ACTIVE,
                                    MACHINE_NAME,
                                    USER_ID,
                                    LOGOUT_WHEN,
                                    AMOUNTLAXEIAONLOGIN,
                                    KIOSKID,
                                    UPDATED_AT,
                                    SYNC_STATUS
                                )
                                VALUES
                                (
                                    @UUID,
                                    @LOGIN_WHEN,
                                    @IS_ACTIVE,
                                    @MACHINE_NAME,
                                    @USER_ID,
                                    @LOGOUT_WHEN,
                                    @AMOUNTLAXEIAONLOGIN,
                                    @KIOSKID,
                                    @UPDATED_AT,
                                    0
                                )

                                ON CONFLICT(UUID)
                                DO UPDATE SET

                                LOGIN_WHEN=excluded.LOGIN_WHEN,
                                IS_ACTIVE=excluded.IS_ACTIVE,
                                MACHINE_NAME=excluded.MACHINE_NAME,
                                USER_ID=excluded.USER_ID,
                                LOGOUT_WHEN=excluded.LOGOUT_WHEN,
                                AMOUNTLAXEIAONLOGIN=excluded.AMOUNTLAXEIAONLOGIN,
                                KIOSKID=excluded.KIOSKID,
                                UPDATED_AT=excluded.UPDATED_AT
                                "

            Dim cmd As New SQLiteCommand(sql, conn)

            cmd.Parameters.Add("@UUID", DbType.String)
            cmd.Parameters.Add("@LOGIN_WHEN", DbType.String)
            cmd.Parameters.Add("@IS_ACTIVE", DbType.Int32)
            cmd.Parameters.Add("@MACHINE_NAME", DbType.String)
            cmd.Parameters.Add("@USER_ID", DbType.String)
            cmd.Parameters.Add("@LOGOUT_WHEN", DbType.String)
            cmd.Parameters.Add("@AMOUNTLAXEIAONLOGIN", DbType.Double)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)

            Return cmd
        End Function

        Public Sub UploadSessions()
            Dim WhoAmI As String = "UploadSessions"
            Dim sql As String =
                                "
                                SELECT *
                                FROM SESSIONS
                                WHERE SYNC_STATUS = 1
                                AND KIOSKID=@KIOSKID
                                "

            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Dim syncedUUIDs As New List(Of String)
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        Using reader As SQLiteDataReader = cmd.ExecuteReader()
                            While reader.Read()
                                If UploadSession(reader) Then
                                    syncedUUIDs.Add(reader("UUID").ToString())
                                End If
                            End While
                        End Using
                    End Using

                    ' Reader has been closed.
                    ' It is now safe to update SQLite.
                    For Each uuid As String In syncedUUIDs
                        MarkSessionSynced(sqliteConn, uuid)
                    Next
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.ToString(), sql)
            End Try
        End Sub

        Private Function UploadSession(reader As SQLiteDataReader) As Boolean
            Dim WhoAmI As String = "SqliteModule.UploadSession"
            Dim updateSql As String =
                                    "UPDATE sessions SET
                                        login_when = :LOGIN_WHEN,
                                        is_active = :IS_ACTIVE,
                                        machine_name = :MACHINE_NAME,
                                        user_id = :USER_ID,
                                        logout_when = :LOGOUT_WHEN,
                                        amountlaxeiaonlogin = :AMOUNTLAXEIAONLOGIN,
                                        kioskid = :KIOSKID,
                                        updated_at = :UPDATED_AT
                                     WHERE uuid = :UUID"

            Dim insertSql As String =
                                    "INSERT INTO sessions
                                    (
                                        uuid,
                                        login_when,
                                        is_active,
                                        machine_name,
                                        user_id,
                                        logout_when,
                                        amountlaxeiaonlogin,
                                        kioskid,
                                        updated_at
                                    )
                                    VALUES
                                    (
                                        :UUID,
                                        :LOGIN_WHEN,
                                        :IS_ACTIVE,
                                        :MACHINE_NAME,
                                        :USER_ID,
                                        :LOGOUT_WHEN,
                                        :AMOUNTLAXEIAONLOGIN,
                                        :KIOSKID,
                                        :UPDATED_AT
                                    )"

            Try
                Dim loginWhen As DateTime = Convert.ToDateTime(reader("LOGIN_WHEN"))
                Dim logoutWhen As Object = DBNull.Value
                If Not IsDBNull(reader("LOGOUT_WHEN")) AndAlso reader("LOGOUT_WHEN").ToString() <> "" Then
                    logoutWhen = Convert.ToDateTime(reader("LOGOUT_WHEN"))
                End If

                Dim amountLaxeia As Object = DBNull.Value
                If Not IsDBNull(reader("AMOUNTLAXEIAONLOGIN")) Then
                    amountLaxeia = Convert.ToDecimal(reader("AMOUNTLAXEIAONLOGIN"))
                End If

                Dim updatedAt As DateTime = Convert.ToDateTime(reader("UPDATED_AT"))
                Dim rowsAffected As Integer

                Try
                    isConnOpen()
                Catch ex As Exception
                    Return False
                End Try

                Using cmd As New OracleCommand(updateSql, conn)

                    cmd.BindByName = True

                    cmd.Parameters.Add("LOGIN_WHEN", OracleDbType.TimeStamp).Value = loginWhen
                    cmd.Parameters.Add("IS_ACTIVE", OracleDbType.Int32).Value = Convert.ToInt32(reader("IS_ACTIVE"))
                    cmd.Parameters.Add("MACHINE_NAME", OracleDbType.Varchar2).Value =
                                        If(IsDBNull(reader("MACHINE_NAME")), DBNull.Value, reader("MACHINE_NAME").ToString())

                    cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value =
                                        If(IsDBNull(reader("USER_ID")), DBNull.Value, reader("USER_ID").ToString())

                    cmd.Parameters.Add("LOGOUT_WHEN", OracleDbType.TimeStamp).Value = logoutWhen
                    cmd.Parameters.Add("AMOUNTLAXEIAONLOGIN", OracleDbType.Decimal).Value = amountLaxeia
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = reader("KIOSKID").ToString()
                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = updatedAt
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = reader("UUID").ToString()
                    rowsAffected = cmd.ExecuteNonQuery()
                End Using

                If rowsAffected = 0 Then
                    Using cmd As New OracleCommand(insertSql, conn)
                        cmd.BindByName = True
                        cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = reader("UUID").ToString()
                        cmd.Parameters.Add("LOGIN_WHEN", OracleDbType.TimeStamp).Value = loginWhen
                        cmd.Parameters.Add("IS_ACTIVE", OracleDbType.Int32).Value = Convert.ToInt32(reader("IS_ACTIVE"))
                        cmd.Parameters.Add("MACHINE_NAME", OracleDbType.Varchar2).Value =
                                        If(IsDBNull(reader("MACHINE_NAME")), DBNull.Value, reader("MACHINE_NAME").ToString())
                        cmd.Parameters.Add("USER_ID", OracleDbType.Varchar2).Value =
                                        If(IsDBNull(reader("USER_ID")), DBNull.Value, reader("USER_ID").ToString())
                        cmd.Parameters.Add("LOGOUT_WHEN", OracleDbType.TimeStamp).Value = logoutWhen
                        cmd.Parameters.Add("AMOUNTLAXEIAONLOGIN", OracleDbType.Decimal).Value = amountLaxeia
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = reader("KIOSKID").ToString()
                        cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = updatedAt
                        ExecuteOracleNonQueryWithRetry(cmd)
                    End Using
                End If
                Return True
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & " " & ex.ToString(), "UploadSession")
                Return False
            End Try
        End Function

        Private Sub MarkSessionSynced(sqliteConn As SQLiteConnection, uuid As String)
            Const sql As String =
                            "
                                UPDATE SESSIONS
                                SET SYNC_STATUS = 0
                                WHERE UUID = @UUID
                            "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                ExecuteSQLiteNonQuery(cmd)
            End Using
        End Sub

        Private Function GetLastSyncValue(syncKey As String) As DateTime

            Dim WhoAmI As String = "GetLastSyncValue"

            Dim sql As String =
        "SELECT VALUE " &
        "FROM SYNC_METADATA " &
        "WHERE KEY=@KEY " &
        "AND KIOSKID=@KIOSKID"

            Try

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()

                    Using cmd As New SQLiteCommand(sql, sqliteConn)

                        cmd.Parameters.AddWithValue("@KEY", syncKey)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                        Dim result = cmd.ExecuteScalar()

                        If result IsNot Nothing AndAlso result IsNot DBNull.Value Then

                            Dim value As String = result.ToString()

                            ' New format (Round-trip)
                            Try
                                Return DateTime.ParseExact(
                            value,
                            "O",
                            Globalization.CultureInfo.InvariantCulture,
                            Globalization.DateTimeStyles.RoundtripKind)
                            Catch
                            End Try

                            ' Old format (existing production data)
                            Return DateTime.Parse(
                        value,
                        Globalization.CultureInfo.InvariantCulture)

                        End If

                    End Using

                End Using

            Catch ex As Exception

                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)

            End Try

            Return New DateTime(2000, 1, 1)

        End Function

        Public Sub SyncReceipts()
            Dim WhoAmI As String = "SyncReceipts"
            Dim lastSync As String = GetLastSyncValue("RECEIPTS_LAST_SYNC")


            Dim sql As String =
                                "
                                SELECT
                                    UUID,
                                    SERNO,
                                    PAYMENT_TYPE,
                                    TOTAL_DISCOUNT,
                                    TOTAL_VAT19,
                                    TOTAL_VAT5,
                                    TOTAL_VAT3,
                                    TOTAL_VAT0,
                                    RETURN_AMT,
                                    TOTAL_AMT_WITH_DISC,
                                    TOTAL_AMT,
                                    PAYMENT_AMT,
                                    CREATED_ON,
                                    CREATED_BY,
                                    KIOSKID,
                                    UPDATED_AT
                                FROM RECEIPTS
                                WHERE KIOSKID=:KIOSKID AND CREATED_ON >= ADD_MONTHS(TRUNC(SYSDATE), -12)
                                AND UPDATED_AT > :LASTSYNC
                                ORDER BY UPDATED_AT
                                "
            Try
                Using oraCmd As New OracleCommand(sql, conn)
                    oraCmd.BindByName = True
                    oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oraCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = Convert.ToDateTime(lastSync)

                    Using dr = ExecuteOracleReader(oraCmd)
                        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                            sqliteConn.Open()
                            Using tr = sqliteConn.BeginTransaction()
                                Dim upsert = CreateReceiptUpsertCommand(sqliteConn)
                                upsert.Transaction = tr
                                Dim newestSync As DateTime = Convert.ToDateTime(lastSync)

                                While dr.Read()
                                    For i = 0 To dr.FieldCount - 1
                                        upsert.Parameters("@" & dr.GetName(i)).Value = If(IsDBNull(dr(i)), DBNull.Value, dr(i))
                                    Next

                                    ExecuteSQLiteNonQuery(upsert)

                                    Dim upd = Convert.ToDateTime(dr("UPDATED_AT"))

                                    If upd > newestSync Then
                                        newestSync = upd
                                    End If
                                End While
                                tr.Commit()
                                SaveLastSync(sqliteConn, newestSync.AddMilliseconds(-1), "RECEIPTS")
                            End Using
                        End Using
                    End Using

                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
            End Try
        End Sub

        Public Sub SyncReceiptsDetByDateCounts(
    dtpFrom As DateTimePicker,
    dtpTo As DateTimePicker)

            Const WhoAmI As String = "SyncReceiptsDetByDateCounts"
            Const BatchSize As Integer = 900

            Dim totalTimer As Stopwatch = Stopwatch.StartNew()

            '=========================================================
            ' PERFORMANCE COUNTERS
            '=========================================================

            Dim oracleCountSeconds As Double = 0
            Dim sqliteCountSeconds As Double = 0
            Dim dateComparisonSeconds As Double = 0

            Dim oracleUUIDSeconds As Double = 0
            Dim sqliteLookupSeconds As Double = 0
            Dim oracleFullSeconds As Double = 0
            Dim sqliteInsertSeconds As Double = 0

            Dim oracleCountQuerySeconds As Double = 0
            Dim oracleUUIDQueryCount As Integer = 0
            Dim oracleFullQueryCount As Integer = 0

            Dim totalOracleRows As Long = 0
            Dim totalSQLiteRows As Long = 0

            Dim matchingDays As Integer = 0
            Dim mismatchedDays As Integer = 0

            Dim missingUUIDCount As Integer = 0
            Dim newRowsInserted As Integer = 0
            Dim rowErrors As Integer = 0

            Dim overallSuccess As Boolean = False

            Try

                '=========================================================
                ' STEP 1: VALIDATE DATES
                '=========================================================

                Dim fromDate As DateTime = dtpFrom.Value.Date
                Dim toDate As DateTime = dtpTo.Value.Date

                If fromDate > toDate Then
                    Throw New ArgumentException(
                "The From Date cannot be later than the To Date.")
                End If

                ' Exclusive upper boundary includes the entire To Date.
                Dim toDateExclusive As DateTime = toDate.AddDays(1)

                Dim oracleDailyCounts As New Dictionary(Of DateTime, Long)
                Dim sqliteDailyCounts As New Dictionary(Of DateTime, Long)

                Dim mismatchedDates As New List(Of DateTime)

                '=========================================================
                ' STEP 2: GET DAILY COUNTS FROM ORACLE
                '=========================================================

                Dim oracleCountTimer As Stopwatch = Stopwatch.StartNew()

                Dim oracleCountSql As String =
            "SELECT TRUNC(CREATED_ON) AS SALE_DATE, COUNT(*) AS TOTAL " &
            "FROM RECEIPTS_DET " &
            "WHERE KIOSKID = :KIOSKID " &
            "AND CREATED_ON >= :FROM_DATE " &
            "AND CREATED_ON < :TO_DATE " &
            "GROUP BY TRUNC(CREATED_ON) " &
            "ORDER BY SALE_DATE"

                Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
            oracleCountSql, conn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                "KIOSKID",
                Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
            ).Value = kioskId

                    cmd.Parameters.Add(
                "FROM_DATE",
                Oracle.ManagedDataAccess.Client.OracleDbType.Date
            ).Value = fromDate

                    cmd.Parameters.Add(
                "TO_DATE",
                Oracle.ManagedDataAccess.Client.OracleDbType.Date
            ).Value = toDateExclusive

                    Using reader = ExecuteOracleReader(cmd)

                        While reader.Read()

                            Dim saleDate As DateTime =
                        Convert.ToDateTime(reader.GetValue(0)).Date

                            Dim rowCount As Long =
                        Convert.ToInt64(reader.GetValue(1))

                            oracleDailyCounts(saleDate) = rowCount

                            totalOracleRows += rowCount

                        End While

                    End Using

                End Using

                oracleCountTimer.Stop()

                oracleCountSeconds = oracleCountTimer.Elapsed.TotalSeconds

                oracleCountQuerySeconds = oracleCountSeconds

                '=========================================================
                ' STEP 3: GET DAILY COUNTS FROM SQLITE
                '=========================================================

                Using sqliteConn As New SQLiteConnection(
            "Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()

                    Dim sqliteCountTimer As Stopwatch = Stopwatch.StartNew()

                    ' SQLite stores CREATED_ON as a date/time value.
                    ' This query assumes CREATED_ON is stored in a
                    ' consistent SQLite-compatible date/time format.

                    Dim sqliteCountSql As String =
                "SELECT DATE(CREATED_ON) AS SALE_DATE, COUNT(*) AS TOTAL " &
                "FROM RECEIPTS_DET " &
                "WHERE KIOSKID = @KIOSKID " &
                "AND CREATED_ON >= @FROM_DATE " &
                "AND CREATED_ON < @TO_DATE " &
                "GROUP BY DATE(CREATED_ON) " &
                "ORDER BY SALE_DATE"

                    Using cmd As New SQLiteCommand(
                sqliteCountSql, sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID", kioskId)

                        cmd.Parameters.AddWithValue(
                    "@FROM_DATE",
                    fromDate.ToString("yyyy-MM-dd HH:mm:ss"))

                        cmd.Parameters.AddWithValue(
                    "@TO_DATE",
                    toDateExclusive.ToString("yyyy-MM-dd HH:mm:ss"))

                        Using reader = cmd.ExecuteReader()

                            While reader.Read()

                                Dim saleDate As DateTime =
                            DateTime.Parse(
                                reader.GetString(0)).Date

                                Dim rowCount As Long =
                            Convert.ToInt64(reader.GetValue(1))

                                sqliteDailyCounts(saleDate) = rowCount

                                totalSQLiteRows += rowCount

                            End While

                        End Using

                    End Using

                    sqliteCountTimer.Stop()

                    sqliteCountSeconds =
                sqliteCountTimer.Elapsed.TotalSeconds

                    '=========================================================
                    ' STEP 4: COMPARE DAILY COUNTS
                    '=========================================================

                    Dim comparisonTimer As Stopwatch = Stopwatch.StartNew()

                    Dim currentDate As DateTime = fromDate

                    While currentDate <= toDate

                        Dim oracleCount As Long = 0
                        Dim sqliteCount As Long = 0

                        oracleDailyCounts.TryGetValue(
                    currentDate, oracleCount)

                        sqliteDailyCounts.TryGetValue(
                    currentDate, sqliteCount)

                        If oracleCount = sqliteCount Then

                            matchingDays += 1

                        Else

                            mismatchedDays += 1

                            mismatchedDates.Add(currentDate)

                            Debug.WriteLine(
                        String.Format(
                            "{0:yyyy-MM-dd}: Oracle={1:N0}, SQLite={2:N0}",
                            currentDate,
                            oracleCount,
                            sqliteCount))

                        End If

                        currentDate = currentDate.AddDays(1)

                    End While

                    comparisonTimer.Stop()

                    dateComparisonSeconds =
                comparisonTimer.Elapsed.TotalSeconds

                    '=========================================================
                    ' STEP 5: PROCESS MISMATCHED DAYS
                    '=========================================================

                    For Each saleDate As DateTime In mismatchedDates

                        Debug.WriteLine(
                    "Synchronizing RECEIPTS_DET for " &
                    saleDate.ToString("yyyy-MM-dd"))

                        Dim saleDateEnd As DateTime =
                    saleDate.AddDays(1)

                        '-----------------------------------------------------
                        ' STEP 5A: GET ORACLE UUIDS FOR THIS DAY
                        '-----------------------------------------------------

                        Dim oracleUUIDs As New HashSet(Of String)(
                    StringComparer.OrdinalIgnoreCase)

                        Dim uuidSql As String =
                    "SELECT UUID " &
                    "FROM RECEIPTS_DET " &
                    "WHERE KIOSKID = :KIOSKID " &
                    "AND CREATED_ON >= :FROM_DATE " &
                    "AND CREATED_ON < :TO_DATE"

                        Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                    uuidSql, conn)

                            cmd.BindByName = True

                            cmd.Parameters.Add(
                        "KIOSKID",
                        Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                    ).Value = kioskId

                            cmd.Parameters.Add(
                        "FROM_DATE",
                        Oracle.ManagedDataAccess.Client.OracleDbType.Date
                    ).Value = saleDate

                            cmd.Parameters.Add(
                        "TO_DATE",
                        Oracle.ManagedDataAccess.Client.OracleDbType.Date
                    ).Value = saleDateEnd

                            cmd.FetchSize = 8 * 1024 * 1024

                            Dim uuidTimer As Stopwatch = Stopwatch.StartNew()

                            Using reader = ExecuteOracleReader(cmd)

                                While reader.Read()

                                    If reader.IsDBNull(0) Then
                                        Continue While
                                    End If

                                    Dim uuid As String =
                                reader.GetString(0)

                                    If Not String.IsNullOrWhiteSpace(uuid) Then
                                        oracleUUIDs.Add(uuid)
                                    End If

                                End While

                            End Using

                            uuidTimer.Stop()

                            oracleUUIDSeconds +=
                        uuidTimer.Elapsed.TotalSeconds

                            oracleUUIDQueryCount += 1

                        End Using

                        If oracleUUIDs.Count = 0 Then
                            Continue For
                        End If

                        '-----------------------------------------------------
                        ' STEP 5B: FIND EXISTING SQLITE UUIDS
                        '-----------------------------------------------------

                        Dim existingUUIDs As New HashSet(Of String)(
                    StringComparer.OrdinalIgnoreCase)

                        Dim oracleUUIDList As List(Of String) =
                    oracleUUIDs.ToList()

                        Dim localLookupTimer As Stopwatch =
                    Stopwatch.StartNew()

                        For batchStart As Integer = 0 To oracleUUIDList.Count - 1 Step BatchSize

                            Dim batch As List(Of String) =
                        oracleUUIDList.Skip(batchStart).
                        Take(BatchSize).ToList()

                            Dim parameterNames As New List(Of String)

                            For i As Integer = 0 To batch.Count - 1
                                parameterNames.Add("@P" & i)
                            Next

                            Dim localSql As String =
                        "SELECT UUID FROM RECEIPTS_DET " &
                        "WHERE UUID IN (" &
                        String.Join(",", parameterNames) & ")"

                            Using cmd As New SQLiteCommand(
                        localSql, sqliteConn)

                                For i As Integer = 0 To batch.Count - 1

                                    cmd.Parameters.AddWithValue(
                                "@P" & i, batch(i))

                                Next

                                Using reader = cmd.ExecuteReader()

                                    While reader.Read()

                                        If Not reader.IsDBNull(0) Then
                                            existingUUIDs.Add(
                                        reader.GetString(0))
                                        End If

                                    End While

                                End Using

                            End Using

                        Next

                        localLookupTimer.Stop()

                        sqliteLookupSeconds +=
                    localLookupTimer.Elapsed.TotalSeconds

                        '-----------------------------------------------------
                        ' STEP 5C: IDENTIFY MISSING UUIDS
                        '-----------------------------------------------------

                        Dim missingUUIDs As List(Of String) =
                    oracleUUIDList.
                    Where(Function(x) Not existingUUIDs.Contains(x)).
                    ToList()

                        missingUUIDCount += missingUUIDs.Count

                        If missingUUIDs.Count = 0 Then
                            Continue For
                        End If

                        Debug.WriteLine(
                    saleDate.ToString("yyyy-MM-dd") &
                    ": Missing UUIDs = " & missingUUIDs.Count)

                        '-----------------------------------------------------
                        ' STEP 5D: FETCH AND INSERT MISSING RECORDS
                        '-----------------------------------------------------

                        Using tr = sqliteConn.BeginTransaction()

                            Using insertCmd = CreateReceiptDetUpsertCommand(
                        sqliteConn)

                                insertCmd.Transaction = tr

                                For batchStart As Integer = 0 To missingUUIDs.Count - 1 Step BatchSize

                                    Dim batch As List(Of String) =
                                missingUUIDs.Skip(batchStart).
                                Take(BatchSize).ToList()

                                    Dim parameterNames As New List(Of String)

                                    For i As Integer = 0 To batch.Count - 1
                                        parameterNames.Add(":P" & i)
                                    Next

                                    Dim fullSql As String =
                                "SELECT UUID, RECEIPT_SERNO, PRODUCT_SERNO, " &
                                "RECEIPT_UUID, PRODUCT_UUID, QUANTITY, " &
                                "CREATED_ON, AMOUNT, VAT, KIOSKID, UPDATED_AT " &
                                "FROM RECEIPTS_DET " &
                                "WHERE KIOSKID = :KIOSKID " &
                                "AND UUID IN (" &
                                String.Join(",", parameterNames) & ")"

                                    Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                                fullSql, conn)

                                        cmd.BindByName = True

                                        cmd.Parameters.Add(
                                    "KIOSKID",
                                    Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                ).Value = kioskId

                                        For i As Integer = 0 To batch.Count - 1

                                            cmd.Parameters.Add(
                                        "P" & i,
                                        Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                    ).Value = batch(i)

                                        Next

                                        cmd.FetchSize = 8 * 1024 * 1024

                                        Dim fullTimer As Stopwatch =
                                    Stopwatch.StartNew()

                                        oracleFullQueryCount += 1

                                        Using reader = ExecuteOracleReader(cmd)

                                            While reader.Read()

                                                Try

                                                    insertCmd.Parameters("@UUID").Value =
                                                If(reader.IsDBNull(0),
                                                   DBNull.Value,
                                                   reader.GetValue(0))

                                                    insertCmd.Parameters("@RECEIPT_SERNO").Value =
                                                If(reader.IsDBNull(1),
                                                   DBNull.Value,
                                                   reader.GetValue(1))

                                                    insertCmd.Parameters("@PRODUCT_SERNO").Value =
                                                If(reader.IsDBNull(2),
                                                   DBNull.Value,
                                                   reader.GetValue(2))

                                                    insertCmd.Parameters("@RECEIPT_UUID").Value =
                                                If(reader.IsDBNull(3),
                                                   DBNull.Value,
                                                   reader.GetValue(3))

                                                    insertCmd.Parameters("@PRODUCT_UUID").Value =
                                                If(reader.IsDBNull(4),
                                                   DBNull.Value,
                                                   reader.GetValue(4))

                                                    insertCmd.Parameters("@QUANTITY").Value =
                                                If(reader.IsDBNull(5),
                                                   DBNull.Value,
                                                   reader.GetValue(5))

                                                    insertCmd.Parameters("@CREATED_ON").Value =
                                                If(reader.IsDBNull(6),
                                                   DBNull.Value,
                                                   reader.GetValue(6))

                                                    insertCmd.Parameters("@AMOUNT").Value =
                                                If(reader.IsDBNull(7),
                                                   DBNull.Value,
                                                   reader.GetValue(7))

                                                    insertCmd.Parameters("@VAT").Value =
                                                If(reader.IsDBNull(8),
                                                   DBNull.Value,
                                                   reader.GetValue(8))

                                                    insertCmd.Parameters("@KIOSKID").Value =
                                                If(reader.IsDBNull(9),
                                                   DBNull.Value,
                                                   reader.GetValue(9))

                                                    insertCmd.Parameters("@UPDATED_AT").Value =
                                                If(reader.IsDBNull(10),
                                                   DBNull.Value,
                                                   reader.GetValue(10))

                                                    Dim insertTimer As Stopwatch =
                                                Stopwatch.StartNew()

                                                    ExecuteSQLiteNonQuery(insertCmd)

                                                    insertTimer.Stop()

                                                    sqliteInsertSeconds +=
                                                insertTimer.Elapsed.TotalSeconds

                                                    newRowsInserted += 1

                                                Catch rowEx As Exception

                                                    rowErrors += 1

                                                    CreateExceptionFile(
                                                WhoAmI &
                                                " - Date: " &
                                                saleDate.ToString("yyyy-MM-dd") &
                                                " - UUID: " &
                                                If(reader.IsDBNull(0),
                                                   "(NULL)",
                                                   Convert.ToString(reader.GetValue(0))) &
                                                " - " & rowEx.ToString(),
                                                "")

                                                End Try

                                            End While

                                        End Using

                                        fullTimer.Stop()

                                        oracleFullSeconds +=
                                    fullTimer.Elapsed.TotalSeconds

                                    End Using

                                Next

                            End Using

                            tr.Commit()

                        End Using

                    Next

                End Using

                overallSuccess = (rowErrors = 0)

            Catch ex As Exception

                CreateExceptionFile(
            WhoAmI & ": " & ex.ToString(), "")

            Finally

                totalTimer.Stop()

                '=========================================================
                ' PERFORMANCE REPORT
                '=========================================================

                Debug.WriteLine("")
                Debug.WriteLine("========== RECEIPTS_DET DAILY COUNT SYNC ==========")

                Debug.WriteLine("From date: " &
                        dtpFrom.Value.Date.ToString("yyyy-MM-dd"))

                Debug.WriteLine("To date: " &
                        dtpTo.Value.Date.ToString("yyyy-MM-dd"))

                Debug.WriteLine("Oracle total rows: " & totalOracleRows.ToString("N0"))
                Debug.WriteLine("SQLite total rows: " & totalSQLiteRows.ToString("N0"))

                Debug.WriteLine("Matching days: " & matchingDays)
                Debug.WriteLine("Mismatched days: " & mismatchedDays)

                Debug.WriteLine("Oracle UUID queries: " & oracleUUIDQueryCount)
                Debug.WriteLine("Oracle full-record queries: " & oracleFullQueryCount)

                Debug.WriteLine("Missing UUIDs: " & missingUUIDCount)
                Debug.WriteLine("New rows inserted: " & newRowsInserted)
                Debug.WriteLine("Row errors: " & rowErrors)

                Debug.WriteLine("--- Daily count queries ---")

                Debug.WriteLine("Oracle daily count seconds: " &
                        oracleCountSeconds.ToString("F2"))

                Debug.WriteLine("SQLite daily count seconds: " &
                        sqliteCountSeconds.ToString("F2"))

                Debug.WriteLine("Date comparison seconds: " &
                        dateComparisonSeconds.ToString("F2"))

                Debug.WriteLine("--- Mismatched-day synchronization ---")

                Debug.WriteLine("Oracle UUID query seconds: " &
                        oracleUUIDSeconds.ToString("F2"))

                Debug.WriteLine("SQLite UUID lookup seconds: " &
                        sqliteLookupSeconds.ToString("F2"))

                Debug.WriteLine("Oracle full-record query seconds: " &
                        oracleFullSeconds.ToString("F2"))

                Debug.WriteLine("SQLite insertion seconds: " &
                        sqliteInsertSeconds.ToString("F2"))

                Debug.WriteLine("Overall success: " & overallSuccess)

                Debug.WriteLine("Total elapsed seconds: " &
                        totalTimer.Elapsed.TotalSeconds.ToString("F2"))

                Debug.WriteLine("===================================================")

            End Try

        End Sub


        Public Function SyncReceiptsWithDates(dtpFrom As DateTimePicker, dtpTo As DateTimePicker) As HashSet(Of String)

            Const WhoAmI As String = "SyncReceiptsWithDates"

            Dim changedReceipts As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim totalTimer As Stopwatch = Stopwatch.StartNew()

            Dim oracleRowsRead As Integer = 0
            Dim rowsProcessed As Integer = 0
            Dim rowErrors As Integer = 0

            Dim oracleExecuteSeconds As Double = 0
            Dim oracleFetchSeconds As Double = 0
            Dim rowProcessingSeconds As Double = 0
            Dim readerLoopSeconds As Double = 0
            Dim sqliteInsertSeconds As Double = 0
            Dim commitSeconds As Double = 0
            Dim saveSyncSeconds As Double = 0

            Dim oracleRowSizeBytes As Long = 0
            Dim oracleFetchSizeBytes As Long = 0
            Dim slowReadCount As Integer = 0
            Dim slowReadAtRow As Integer = 0
            Dim maxReadSeconds As Double = 0
            Dim firstReadSeconds As Double = -1

            Try
                Dim lastSync As DateTime = Convert.ToDateTime(GetLastSyncValue("RECEIPTS_LAST_SYNC"))

                Dim fromDate As DateTime = dtpFrom.Value.Date
                Dim toDateExclusive As DateTime = dtpTo.Value.Date.AddDays(1)

                Const sql As String =
                            "SELECT /*+ INDEX(r IDX_RECEIPTS_KIOSK_CREATED) */ " &
                            "    UUID, " &
                            "    SERNO, " &
                            "    PAYMENT_TYPE, " &
                            "    TOTAL_DISCOUNT, " &
                            "    TOTAL_VAT19, " &
                            "    TOTAL_VAT5, " &
                            "    TOTAL_VAT3, " &
                            "    TOTAL_VAT0, " &
                            "    RETURN_AMT, " &
                            "    TOTAL_AMT_WITH_DISC, " &
                            "    TOTAL_AMT, " &
                            "    PAYMENT_AMT, " &
                            "    CREATED_ON, " &
                            "    CREATED_BY, " &
                            "    KIOSKID, " &
                            "    UPDATED_AT " &
                            "FROM RECEIPTS r " &
                            "WHERE r.KIOSKID = :KIOSKID " &
                            "  AND r.CREATED_ON >= :FROMDATE " &
                            "  AND r.CREATED_ON < :TODATEEXCLUSIVE"

                Using oraCmd As New OracleCommand(sql, conn)
                    oraCmd.BindByName = True
                    oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    oraCmd.Parameters.Add("FROMDATE", OracleDbType.TimeStamp).Value = fromDate
                    oraCmd.Parameters.Add("TODATEEXCLUSIVE", OracleDbType.TimeStamp).Value = toDateExclusive

                    oraCmd.FetchSize = 16L * 1024L * 1024L

                    Dim oracleExecuteTimer As Stopwatch = Stopwatch.StartNew()

                    Using dr As OracleDataReader = ExecuteOracleReader(oraCmd)
                        oracleExecuteTimer.Stop()
                        oracleExecuteSeconds = oracleExecuteTimer.Elapsed.TotalSeconds

                        oracleRowSizeBytes = dr.RowSize
                        oracleFetchSizeBytes = dr.FetchSize

                        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                            sqliteConn.Open()

                            Using tr = sqliteConn.BeginTransaction()
                                Using upsert As SQLiteCommand = CreateReceiptUpsertCommand(sqliteConn)

                                    upsert.Transaction = tr

                                    Dim targetParams As New List(Of SQLiteParameter)

                                    For i As Integer = 0 To dr.FieldCount - 1
                                        Dim paramName As String = "@" & dr.GetName(i)
                                        targetParams.Add(upsert.Parameters(paramName))
                                    Next

                                    Dim uuidOrdinal As Integer = dr.GetOrdinal("UUID")
                                    Dim updatedAtOrdinal As Integer = dr.GetOrdinal("UPDATED_AT")
                                    Dim newestSync As DateTime = lastSync

                                    Dim readerTimer As Stopwatch = Stopwatch.StartNew()

                                    While True
                                        Dim fetchStart As Long = Stopwatch.GetTimestamp()
                                        Dim hasRow As Boolean = dr.Read()

                                        Dim readSeconds As Double = CDbl(Stopwatch.GetTimestamp() - fetchStart) / Stopwatch.Frequency

                                        oracleFetchSeconds += readSeconds

                                        If firstReadSeconds < 0 Then
                                            firstReadSeconds = readSeconds
                                        End If

                                        If readSeconds > maxReadSeconds Then
                                            maxReadSeconds = readSeconds
                                        End If

                                        If readSeconds >= 0.1 Then
                                            slowReadCount += 1
                                            slowReadAtRow = oracleRowsRead + 1
                                        End If

                                        If Not hasRow Then Exit While

                                        oracleRowsRead += 1

                                        Dim processingStart As Long = Stopwatch.GetTimestamp()

                                        For i As Integer = 0 To dr.FieldCount - 1
                                            targetParams(i).Value =
                                        If(dr.IsDBNull(i),
                                           DBNull.Value,
                                           dr.GetValue(i))
                                        Next

                                        If Not dr.IsDBNull(uuidOrdinal) Then
                                            changedReceipts.Add(dr.GetValue(uuidOrdinal).ToString())
                                        End If

                                        If Not dr.IsDBNull(updatedAtOrdinal) Then
                                            Dim upd As DateTime =
                                        Convert.ToDateTime(dr.GetValue(updatedAtOrdinal))

                                            If upd > newestSync Then
                                                newestSync = upd
                                            End If
                                        End If

                                        rowProcessingSeconds +=
                                    CDbl(Stopwatch.GetTimestamp() - processingStart) /
                                    Stopwatch.Frequency

                                        Dim insertTimer As Stopwatch = Stopwatch.StartNew()
                                        ExecuteSQLiteNonQuery(upsert)
                                        insertTimer.Stop()

                                        sqliteInsertSeconds += insertTimer.Elapsed.TotalSeconds
                                        rowsProcessed += 1
                                    End While

                                    readerTimer.Stop()
                                    readerLoopSeconds = readerTimer.Elapsed.TotalSeconds

                                    Dim commitTimer As Stopwatch = Stopwatch.StartNew()
                                    tr.Commit()
                                    commitTimer.Stop()
                                    commitSeconds = commitTimer.Elapsed.TotalSeconds

                                    Dim saveTimer As Stopwatch = Stopwatch.StartNew()
                                    SaveLastSync(sqliteConn, newestSync.AddMilliseconds(-1), "RECEIPTS")
                                    saveTimer.Stop()
                                    saveSyncSeconds = saveTimer.Elapsed.TotalSeconds
                                End Using
                            End Using
                        End Using
                    End Using
                End Using

            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.ToString(), "")

            Finally
                totalTimer.Stop()

                Debug.WriteLine("========== RECEIPTS SYNC TIMINGS ==========")
                Debug.WriteLine("Receipt UUIDs returned: " & changedReceipts.Count)
                Debug.WriteLine("Oracle rows read: " & oracleRowsRead)
                Debug.WriteLine("Rows processed: " & rowsProcessed)
                Debug.WriteLine("Row errors: " & rowErrors)
                Debug.WriteLine("Oracle execute/reader creation seconds: " &
                        oracleExecuteSeconds.ToString("F3"))
                Debug.WriteLine("Oracle fetch seconds: " &
                        oracleFetchSeconds.ToString("F3"))
                Debug.WriteLine("Oracle RowSize bytes: " & oracleRowSizeBytes)
                Debug.WriteLine("Oracle FetchSize bytes: " & oracleFetchSizeBytes)
                Debug.WriteLine("First Read seconds: " &
                        firstReadSeconds.ToString("F3"))
                Debug.WriteLine("Slow Read calls (>= 0.1 s): " & slowReadCount)
                Debug.WriteLine("Slow Read occurred at row: " & slowReadAtRow)
                Debug.WriteLine("Slowest Read seconds: " &
                        maxReadSeconds.ToString("F3"))
                Debug.WriteLine("VB.NET row processing seconds: " &
                        rowProcessingSeconds.ToString("F3"))
                Debug.WriteLine("Complete reader loop seconds: " &
                        readerLoopSeconds.ToString("F3"))
                Debug.WriteLine("SQLite upsert seconds: " &
                        sqliteInsertSeconds.ToString("F3"))
                Debug.WriteLine("Transaction commit seconds: " &
                        commitSeconds.ToString("F3"))
                Debug.WriteLine("SaveLastSync seconds: " &
                        saveSyncSeconds.ToString("F3"))
                Debug.WriteLine("Total elapsed seconds: " &
                        totalTimer.Elapsed.TotalSeconds.ToString("F3"))
                Debug.WriteLine("============================================")
            End Try

            Return changedReceipts
        End Function


        Public Function SyncReceiptsWithDateCounts(
    dtpFrom As DateTimePicker,
    dtpTo As DateTimePicker
) As HashSet(Of String)

            Const WhoAmI As String = "SyncReceiptsWithDateCounts"
            Const BatchSize As Integer = 900

            Dim insertedReceiptUUIDs As New HashSet(Of String)(
        StringComparer.OrdinalIgnoreCase)

            Dim totalTimer As Stopwatch = Stopwatch.StartNew()

            '=========================================================
            ' PERFORMANCE COUNTERS
            '=========================================================

            Dim oracleCountSeconds As Double = 0
            Dim sqliteCountSeconds As Double = 0
            Dim comparisonSeconds As Double = 0

            Dim oracleUUIDSeconds As Double = 0
            Dim sqliteLookupSeconds As Double = 0
            Dim oracleFullSeconds As Double = 0
            Dim sqliteInsertSeconds As Double = 0
            Dim commitSeconds As Double = 0

            Dim oracleUUIDQueryCount As Integer = 0
            Dim oracleFullQueryCount As Integer = 0

            Dim oracleTotalRows As Long = 0
            Dim sqliteTotalRows As Long = 0

            Dim matchingDays As Integer = 0
            Dim mismatchedDays As Integer = 0

            Dim missingUUIDCount As Integer = 0
            Dim rowsInserted As Integer = 0
            Dim rowErrors As Integer = 0

            Dim overallSuccess As Boolean = False

            Try

                '=========================================================
                ' STEP 1: VALIDATE DATE RANGE
                '=========================================================

                Dim fromDate As DateTime = dtpFrom.Value.Date
                Dim toDate As DateTime = dtpTo.Value.Date

                If fromDate > toDate Then
                    Throw New ArgumentException(
                "The From Date cannot be later than the To Date.")
                End If

                Dim toDateExclusive As DateTime = toDate.AddDays(1)

                Dim oracleDailyCounts As New Dictionary(Of DateTime, Long)
                Dim sqliteDailyCounts As New Dictionary(Of DateTime, Long)

                Dim mismatchedDates As New List(Of DateTime)

                '=========================================================
                ' STEP 2: GET DAILY COUNTS FROM ORACLE
                '=========================================================

                Dim oracleCountSql As String =
            "SELECT TRUNC(CREATED_ON) AS SALE_DATE, COUNT(*) AS TOTAL " &
            "FROM RECEIPTS r " &
            "WHERE r.KIOSKID = :KIOSKID " &
            "AND r.CREATED_ON >= :FROMDATE " &
            "AND r.CREATED_ON < :TODATE " &
            "GROUP BY TRUNC(CREATED_ON) " &
            "ORDER BY SALE_DATE"

                Dim oracleCountTimer As Stopwatch = Stopwatch.StartNew()

                Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
            oracleCountSql, conn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                "KIOSKID",
                Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
            ).Value = kioskId

                    cmd.Parameters.Add(
                "FROMDATE",
                Oracle.ManagedDataAccess.Client.OracleDbType.TimeStamp
            ).Value = fromDate

                    cmd.Parameters.Add(
                "TODATE",
                Oracle.ManagedDataAccess.Client.OracleDbType.TimeStamp
            ).Value = toDateExclusive

                    Using reader = ExecuteOracleReader(cmd)

                        While reader.Read()

                            Dim saleDate As DateTime =
                        Convert.ToDateTime(reader.GetValue(0)).Date

                            Dim rowCount As Long =
                        Convert.ToInt64(reader.GetValue(1))

                            oracleDailyCounts(saleDate) = rowCount

                            oracleTotalRows += rowCount

                        End While

                    End Using

                End Using

                oracleCountTimer.Stop()

                oracleCountSeconds =
            oracleCountTimer.Elapsed.TotalSeconds

                '=========================================================
                ' STEP 3: GET DAILY COUNTS FROM SQLITE
                '=========================================================

                Using sqliteConn As New SQLiteConnection(
            "Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()

                    Dim sqliteCountSql As String =
                "SELECT DATE(CREATED_ON) AS SALE_DATE, COUNT(*) AS TOTAL " &
                "FROM RECEIPTS " &
                "WHERE KIOSKID = @KIOSKID " &
                "AND CREATED_ON >= @FROMDATE " &
                "AND CREATED_ON < @TODATE " &
                "GROUP BY DATE(CREATED_ON) " &
                "ORDER BY SALE_DATE"

                    Dim sqliteCountTimer As Stopwatch = Stopwatch.StartNew()

                    Using cmd As New SQLiteCommand(
                sqliteCountSql, sqliteConn)

                        cmd.Parameters.AddWithValue(
                    "@KIOSKID", kioskId)

                        cmd.Parameters.AddWithValue(
                    "@FROMDATE",
                    fromDate.ToString("yyyy-MM-dd HH:mm:ss"))

                        cmd.Parameters.AddWithValue(
                    "@TODATE",
                    toDateExclusive.ToString("yyyy-MM-dd HH:mm:ss"))

                        Using reader = cmd.ExecuteReader()

                            While reader.Read()

                                Dim saleDate As DateTime =
                            DateTime.Parse(
                                Convert.ToString(reader.GetValue(0))).Date

                                Dim rowCount As Long =
                            Convert.ToInt64(reader.GetValue(1))

                                sqliteDailyCounts(saleDate) = rowCount

                                sqliteTotalRows += rowCount

                            End While

                        End Using

                    End Using

                    sqliteCountTimer.Stop()

                    sqliteCountSeconds =
                sqliteCountTimer.Elapsed.TotalSeconds

                    '=========================================================
                    ' STEP 4: COMPARE DAILY COUNTS
                    '=========================================================

                    Dim comparisonTimer As Stopwatch = Stopwatch.StartNew()

                    Dim currentDate As DateTime = fromDate

                    While currentDate <= toDate

                        Dim oracleCount As Long = 0
                        Dim sqliteCount As Long = 0

                        oracleDailyCounts.TryGetValue(
                    currentDate, oracleCount)

                        sqliteDailyCounts.TryGetValue(
                    currentDate, sqliteCount)

                        If oracleCount = sqliteCount Then

                            matchingDays += 1

                        Else

                            mismatchedDays += 1

                            mismatchedDates.Add(currentDate)

                            Debug.WriteLine(
                        String.Format(
                            "{0:yyyy-MM-dd}: Oracle={1:N0}, SQLite={2:N0}",
                            currentDate,
                            oracleCount,
                            sqliteCount))

                        End If

                        currentDate = currentDate.AddDays(1)

                    End While

                    comparisonTimer.Stop()

                    comparisonSeconds =
                comparisonTimer.Elapsed.TotalSeconds

                    '=========================================================
                    ' STEP 5: PROCESS MISMATCHED DAYS
                    '=========================================================

                    For Each saleDate As DateTime In mismatchedDates

                        Dim saleDateEnd As DateTime =
                    saleDate.AddDays(1)

                        Debug.WriteLine(
                    "Synchronizing RECEIPTS for " &
                    saleDate.ToString("yyyy-MM-dd"))

                        '-----------------------------------------------------
                        ' STEP 5A: GET ORACLE RECEIPT UUIDS FOR THIS DAY
                        '-----------------------------------------------------

                        Dim oracleUUIDs As New HashSet(Of String)(
                    StringComparer.OrdinalIgnoreCase)

                        Dim uuidSql As String =
                    "SELECT UUID " &
                    "FROM RECEIPTS " &
                    "WHERE KIOSKID = :KIOSKID " &
                    "AND CREATED_ON >= :FROMDATE " &
                    "AND CREATED_ON < :TODATE"

                        Dim uuidTimer As Stopwatch = Stopwatch.StartNew()

                        Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                    uuidSql, conn)

                            cmd.BindByName = True

                            cmd.Parameters.Add(
                        "KIOSKID",
                        Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                    ).Value = kioskId

                            cmd.Parameters.Add(
                        "FROMDATE",
                        Oracle.ManagedDataAccess.Client.OracleDbType.TimeStamp
                    ).Value = saleDate

                            cmd.Parameters.Add(
                        "TODATE",
                        Oracle.ManagedDataAccess.Client.OracleDbType.TimeStamp
                    ).Value = saleDateEnd

                            cmd.FetchSize = 8L * 1024L * 1024L

                            Using reader = ExecuteOracleReader(cmd)

                                While reader.Read()

                                    If reader.IsDBNull(0) Then
                                        Continue While
                                    End If

                                    Dim uuid As String =
                                Convert.ToString(reader.GetValue(0))

                                    If Not String.IsNullOrWhiteSpace(uuid) Then
                                        oracleUUIDs.Add(uuid)
                                    End If

                                End While

                            End Using

                        End Using

                        uuidTimer.Stop()

                        oracleUUIDSeconds +=
                    uuidTimer.Elapsed.TotalSeconds

                        oracleUUIDQueryCount += 1

                        If oracleUUIDs.Count = 0 Then
                            Continue For
                        End If

                        '-----------------------------------------------------
                        ' STEP 5B: FIND EXISTING SQLITE RECEIPT UUIDS
                        '-----------------------------------------------------

                        Dim existingUUIDs As New HashSet(Of String)(
                    StringComparer.OrdinalIgnoreCase)

                        Dim oracleUUIDList As List(Of String) =
                    oracleUUIDs.ToList()

                        Dim lookupTimer As Stopwatch = Stopwatch.StartNew()

                        For batchStart As Integer = 0 To oracleUUIDList.Count - 1 Step BatchSize

                            Dim batch As List(Of String) =
                        oracleUUIDList.Skip(batchStart).
                        Take(BatchSize).ToList()

                            Dim parameterNames As New List(Of String)

                            For i As Integer = 0 To batch.Count - 1
                                parameterNames.Add("@P" & i)
                            Next

                            Dim localSql As String =
                        "SELECT UUID FROM RECEIPTS " &
                        "WHERE UUID IN (" &
                        String.Join(",", parameterNames) & ")"

                            Using cmd As New SQLiteCommand(
                        localSql, sqliteConn)

                                For i As Integer = 0 To batch.Count - 1

                                    cmd.Parameters.AddWithValue(
                                "@P" & i, batch(i))

                                Next

                                Using reader = cmd.ExecuteReader()

                                    While reader.Read()

                                        If Not reader.IsDBNull(0) Then
                                            existingUUIDs.Add(
                                        Convert.ToString(reader.GetValue(0)))
                                        End If

                                    End While

                                End Using

                            End Using

                        Next

                        lookupTimer.Stop()

                        sqliteLookupSeconds +=
                    lookupTimer.Elapsed.TotalSeconds

                        '-----------------------------------------------------
                        ' STEP 5C: IDENTIFY MISSING RECEIPTS
                        '-----------------------------------------------------

                        Dim missingUUIDs As List(Of String) =
                    oracleUUIDList.
                    Where(Function(x) Not existingUUIDs.Contains(x)).
                    ToList()

                        missingUUIDCount += missingUUIDs.Count

                        If missingUUIDs.Count = 0 Then
                            Continue For
                        End If

                        Debug.WriteLine(
                    saleDate.ToString("yyyy-MM-dd") &
                    ": Missing UUIDs = " & missingUUIDs.Count)

                        '-----------------------------------------------------
                        ' STEP 5D: FETCH AND INSERT MISSING RECEIPTS
                        '-----------------------------------------------------

                        Dim insertedThisDay As New HashSet(Of String)(
                    StringComparer.OrdinalIgnoreCase)

                        Using tr = sqliteConn.BeginTransaction()

                            Try

                                Using upsert As SQLiteCommand =
                            CreateReceiptUpsertCommand(sqliteConn)

                                    upsert.Transaction = tr

                                    For batchStart As Integer = 0 To missingUUIDs.Count - 1 Step BatchSize

                                        Dim batch As List(Of String) =
                                    missingUUIDs.Skip(batchStart).
                                    Take(BatchSize).ToList()

                                        Dim parameterNames As New List(Of String)

                                        For i As Integer = 0 To batch.Count - 1
                                            parameterNames.Add(":P" & i)
                                        Next

                                        Dim fullSql As String =
                                    "SELECT UUID, SERNO, PAYMENT_TYPE, " &
                                    "TOTAL_DISCOUNT, TOTAL_VAT19, TOTAL_VAT5, " &
                                    "TOTAL_VAT3, TOTAL_VAT0, RETURN_AMT, " &
                                    "TOTAL_AMT_WITH_DISC, TOTAL_AMT, PAYMENT_AMT, " &
                                    "CREATED_ON, CREATED_BY, KIOSKID, UPDATED_AT " &
                                    "FROM RECEIPTS " &
                                    "WHERE KIOSKID = :KIOSKID " &
                                    "AND UUID IN (" &
                                    String.Join(",", parameterNames) & ")"

                                        Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                                    fullSql, conn)

                                            cmd.BindByName = True

                                            cmd.Parameters.Add(
                                        "KIOSKID",
                                        Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                    ).Value = kioskId

                                            For i As Integer = 0 To batch.Count - 1

                                                cmd.Parameters.Add(
                                            "P" & i,
                                            Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                        ).Value = batch(i)

                                            Next

                                            cmd.FetchSize = 8L * 1024L * 1024L

                                            Dim fullTimer As Stopwatch =
                                        Stopwatch.StartNew()

                                            oracleFullQueryCount += 1

                                            Using reader = ExecuteOracleReader(cmd)

                                                While reader.Read()

                                                    Dim currentUUID As String =
                                                If(reader.IsDBNull(0),
                                                   "",
                                                   Convert.ToString(reader.GetValue(0)))

                                                    Try

                                                        If String.IsNullOrWhiteSpace(currentUUID) Then
                                                            Throw New InvalidOperationException(
                                                        "Oracle returned a receipt with a NULL UUID.")
                                                        End If

                                                        For i As Integer = 0 To reader.FieldCount - 1

                                                            Dim paramName As String =
                                                        "@" & reader.GetName(i)

                                                            upsert.Parameters(paramName).Value =
                                                        If(reader.IsDBNull(i),
                                                           DBNull.Value,
                                                           reader.GetValue(i))

                                                        Next

                                                        Dim insertTimer As Stopwatch =
                                                    Stopwatch.StartNew()

                                                        ExecuteSQLiteNonQuery(upsert)

                                                        insertTimer.Stop()

                                                        sqliteInsertSeconds +=
                                                    insertTimer.Elapsed.TotalSeconds

                                                        insertedThisDay.Add(currentUUID)

                                                    Catch rowEx As Exception

                                                        rowErrors += 1

                                                        CreateExceptionFile(
                                                    WhoAmI &
                                                    " - Date: " &
                                                    saleDate.ToString("yyyy-MM-dd") &
                                                    " - UUID: " &
                                                    If(String.IsNullOrWhiteSpace(currentUUID),
                                                       "(NULL)",
                                                       currentUUID) &
                                                    " - " & rowEx.ToString(),
                                                    "")

                                                    End Try

                                                End While

                                            End Using

                                            fullTimer.Stop()

                                            oracleFullSeconds +=
                                        fullTimer.Elapsed.TotalSeconds

                                        End Using

                                    Next

                                End Using

                                Dim commitTimer As Stopwatch =
                            Stopwatch.StartNew()

                                tr.Commit()

                                commitTimer.Stop()

                                commitSeconds +=
                            commitTimer.Elapsed.TotalSeconds

                                ' Return UUIDs only after the transaction commits.
                                For Each uuid As String In insertedThisDay
                                    insertedReceiptUUIDs.Add(uuid)
                                Next

                            Catch

                                Try
                                    tr.Rollback()
                                Catch
                                End Try

                                Throw

                            End Try

                        End Using

                    Next

                End Using

                overallSuccess = (rowErrors = 0)

            Catch ex As Exception

                CreateExceptionFile(
            WhoAmI & ": " & ex.ToString(), "")

            Finally

                totalTimer.Stop()

                '=========================================================
                ' PERFORMANCE REPORT
                '=========================================================

                Debug.WriteLine("")
                Debug.WriteLine("========== RECEIPTS DAILY COUNT SYNC ==========")

                Debug.WriteLine("From date: " &
                        dtpFrom.Value.Date.ToString("yyyy-MM-dd"))

                Debug.WriteLine("To date: " &
                        dtpTo.Value.Date.ToString("yyyy-MM-dd"))

                Debug.WriteLine("Oracle total rows: " &
                        oracleTotalRows.ToString("N0"))

                Debug.WriteLine("SQLite total rows: " &
                        sqliteTotalRows.ToString("N0"))

                Debug.WriteLine("Matching days: " & matchingDays)
                Debug.WriteLine("Mismatched days: " & mismatchedDays)

                Debug.WriteLine("Oracle UUID queries: " & oracleUUIDQueryCount)
                Debug.WriteLine("Oracle full-record queries: " & oracleFullQueryCount)

                Debug.WriteLine("Missing UUIDs: " & missingUUIDCount)

                Debug.WriteLine("New receipt UUIDs returned: " &
                        insertedReceiptUUIDs.Count)

                Debug.WriteLine("Row errors: " & rowErrors)

                Debug.WriteLine("--- Daily count queries ---")

                Debug.WriteLine("Oracle daily count seconds: " &
                        oracleCountSeconds.ToString("F3"))

                Debug.WriteLine("SQLite daily count seconds: " &
                        sqliteCountSeconds.ToString("F3"))

                Debug.WriteLine("Date comparison seconds: " &
                        comparisonSeconds.ToString("F3"))

                Debug.WriteLine("--- Mismatched-day synchronization ---")

                Debug.WriteLine("Oracle UUID query seconds: " &
                        oracleUUIDSeconds.ToString("F3"))

                Debug.WriteLine("SQLite UUID lookup seconds: " &
                        sqliteLookupSeconds.ToString("F3"))

                Debug.WriteLine("Oracle full-record query seconds: " &
                        oracleFullSeconds.ToString("F3"))

                Debug.WriteLine("SQLite insertion seconds: " &
                        sqliteInsertSeconds.ToString("F3"))

                Debug.WriteLine("Transaction commit seconds: " &
                        commitSeconds.ToString("F3"))

                Debug.WriteLine("Overall success: " & overallSuccess)

                Debug.WriteLine("Total elapsed seconds: " &
                        totalTimer.Elapsed.TotalSeconds.ToString("F3"))

                Debug.WriteLine("===============================================")

            End Try

            Return insertedReceiptUUIDs

        End Function


        'Public Function SyncReceiptsWithDates(dtpFrom As DateTimePicker, dtpTo As DateTimePicker) As HashSet(Of String)

        '    Const WhoAmI As String = "SyncReceiptsWithDates"

        '    Dim changedReceipts As New HashSet(Of String)

        '    Dim lastSync As DateTime = Convert.ToDateTime(GetLastSyncValue("RECEIPTS_LAST_SYNC"))

        '    Const sql As String =
        '                "
        '                SELECT
        '                    UUID,
        '                    SERNO,
        '                    PAYMENT_TYPE,
        '                    TOTAL_DISCOUNT,
        '                    TOTAL_VAT19,
        '                    TOTAL_VAT5,
        '                    TOTAL_VAT3,
        '                    TOTAL_VAT0,
        '                    RETURN_AMT,
        '                    TOTAL_AMT_WITH_DISC,
        '                    TOTAL_AMT,
        '                    PAYMENT_AMT,
        '                    CREATED_ON,
        '                    CREATED_BY,
        '                    KIOSKID,
        '                    UPDATED_AT
        '                FROM RECEIPTS
        '                WHERE KIOSKID = :KIOSKID
        '                  AND CREATED_ON >= :FROMDATE
        '                  AND CREATED_ON < :TODATE + 1
        '                ORDER BY UPDATED_AT
        '                "

        '    Try

        '        Using oraCmd As New OracleCommand(sql, conn)

        '            oraCmd.BindByName = True

        '            oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
        '            oraCmd.Parameters.Add("FROMDATE", OracleDbType.TimeStamp).Value = dtpFrom.Value.Date
        '            oraCmd.Parameters.Add("TODATE", OracleDbType.TimeStamp).Value = dtpTo.Value.Date
        '            'oraCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync

        '            Using dr = ExecuteOracleReader(oraCmd)

        '                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")

        '                    sqliteConn.Open()

        '                    Using tr = sqliteConn.BeginTransaction()

        '                        Dim upsert = CreateReceiptUpsertCommand(sqliteConn)
        '                        upsert.Transaction = tr

        '                        Dim newestSync As DateTime = lastSync

        '                        While dr.Read()

        '                            For i As Integer = 0 To dr.FieldCount - 1
        '                                upsert.Parameters("@" & dr.GetName(i)).Value = If(dr.IsDBNull(i), DBNull.Value, dr(i))
        '                            Next
        '                            ExecuteSQLiteNonQuery(upsert)

        '                            'Remember this receipt
        '                            changedReceipts.Add(dr("UUID").ToString())

        '                            If Not dr.IsDBNull(dr.GetOrdinal("UPDATED_AT")) Then

        '                                Dim upd As DateTime = Convert.ToDateTime(dr("UPDATED_AT"))
        '                                If upd > newestSync Then
        '                                    newestSync = upd
        '                                End If
        '                            End If
        '                        End While
        '                        tr.Commit()
        '                        SaveLastSync(sqliteConn, newestSync.AddMilliseconds(-1), "RECEIPTS")
        '                    End Using
        '                End Using
        '            End Using
        '        End Using
        '    Catch ex As Exception
        '        CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
        '    End Try
        '    Return changedReceipts
        'End Function

        Private Function CreateReceiptUpsertCommand(conn As SQLiteConnection) As SQLiteCommand

            Dim sql As String =
                            "
                            INSERT INTO RECEIPTS
                            (
                            UUID,
                            SERNO,
                            PAYMENT_TYPE,
                            TOTAL_DISCOUNT,
                            TOTAL_VAT19,
                            TOTAL_VAT5,
                            TOTAL_VAT3,
                            TOTAL_VAT0,
                            RETURN_AMT,
                            TOTAL_AMT_WITH_DISC,
                            TOTAL_AMT,
                            PAYMENT_AMT,
                            CREATED_ON,
                            CREATED_BY,
                            KIOSKID,
                            UPDATED_AT,
                            SYNC_STATUS
                            )
                            VALUES
                            (
                            @UUID,
                            @SERNO,
                            @PAYMENT_TYPE,
                            @TOTAL_DISCOUNT,
                            @TOTAL_VAT19,
                            @TOTAL_VAT5,
                            @TOTAL_VAT3,
                            @TOTAL_VAT0,
                            @RETURN_AMT,
                            @TOTAL_AMT_WITH_DISC,
                            @TOTAL_AMT,
                            @PAYMENT_AMT,
                            @CREATED_ON,
                            @CREATED_BY,
                            @KIOSKID,
                            @UPDATED_AT,
                            0
                            )

                            ON CONFLICT(UUID)

                            DO UPDATE SET

                            PAYMENT_TYPE=excluded.PAYMENT_TYPE,
                            TOTAL_AMT=excluded.TOTAL_AMT,
                            TOTAL_AMT_WITH_DISC=excluded.TOTAL_AMT_WITH_DISC,
                            UPDATED_AT=excluded.UPDATED_AT
                            "

            Dim cmd As New SQLiteCommand(sql, conn)
            For Each p In
            {
            "UUID",
            "SERNO",
            "PAYMENT_TYPE",
            "TOTAL_DISCOUNT",
            "TOTAL_VAT19",
            "TOTAL_VAT5",
            "TOTAL_VAT3",
            "TOTAL_VAT0",
            "RETURN_AMT",
            "TOTAL_AMT_WITH_DISC",
            "TOTAL_AMT",
            "PAYMENT_AMT",
            "CREATED_ON",
            "CREATED_BY",
            "KIOSKID",
            "UPDATED_AT"
            }

                cmd.Parameters.Add("@" & p, DbType.Object)
            Next
            Return cmd
        End Function

        Private Function CreateReceiptDetUpsertCommand(sqliteConn As SQLiteConnection) As SQLiteCommand

            Dim sql As String =
                            "
                            INSERT INTO RECEIPTS_DET
                            (
                            UUID,
                            RECEIPT_UUID,
                            PRODUCT_UUID,
                            RECEIPT_SERNO,
                            PRODUCT_SERNO,
                            QUANTITY,
                            CREATED_ON,
                            AMOUNT,
                            VAT,
                            KIOSKID,
                            UPDATED_AT,
                            SYNC_STATUS
                            )
                            VALUES
                            (
                            @UUID,
                            @RECEIPT_UUID,
                            @PRODUCT_UUID,
                            @RECEIPT_SERNO,
                            @PRODUCT_SERNO,
                            @QUANTITY,
                            @CREATED_ON,
                            @AMOUNT,
                            @VAT,
                            @KIOSKID,
                            @UPDATED_AT,
                            0
                            )

                            ON CONFLICT(UUID)

                            DO UPDATE SET

                            QUANTITY=excluded.QUANTITY,
                            AMOUNT=excluded.AMOUNT,
                            VAT=excluded.VAT,
                            UPDATED_AT=excluded.UPDATED_AT
                            "

            Dim cmd As New SQLiteCommand(sql, sqliteConn)
            For Each p In
            {
            "UUID",
            "RECEIPT_UUID",
            "PRODUCT_UUID",
            "RECEIPT_SERNO",
            "PRODUCT_SERNO",
            "QUANTITY",
            "CREATED_ON",
            "AMOUNT",
            "VAT",
            "KIOSKID",
            "UPDATED_AT"
            }

                cmd.Parameters.Add("@" & p, DbType.Object)
            Next
            Return cmd
        End Function

        Public Sub SyncReceiptsDet()

            Dim WhoAmI As String = "SyncReceiptsDet"

            Dim oracleRows As Integer = 0
            Dim sqliteRows As Integer = 0
            Dim failedRows As Integer = 0
            Dim noAffectedRows As Integer = 0

            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Dim sql As String =
                                        "
                                        SELECT
                                        UUID,
                                        RECEIPT_SERNO,
                                        PRODUCT_SERNO,
                                        RECEIPT_UUID,
                                        PRODUCT_UUID,
                                        QUANTITY,
                                        CREATED_ON,
                                        AMOUNT,
                                        VAT,
                                        KIOSKID,
                                        UPDATED_AT
                                        FROM RECEIPTS_DET
                                        WHERE KIOSKID=:KIOSKID AND CREATED_ON >= ADD_MONTHS(TRUNC(SYSDATE), -12)
                                        AND UPDATED_AT > :LASTSYNC
                                        ORDER BY UPDATED_AT
                                        "

                    Dim lastSync As DateTime = GetLastSync(sqliteConn, "RECEIPTS_DET")
                    Using oraCmd As New OracleCommand(sql, conn)
                        oraCmd.BindByName = True
                        oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        oraCmd.Parameters.Add("LASTSYNC", OracleDbType.TimeStamp).Value = lastSync

                        Using dr As OracleDataReader = ExecuteOracleReader(oraCmd)
                            Using tr = sqliteConn.BeginTransaction()
                                Dim insertCmd = CreateReceiptDetUpsertCommand(sqliteConn)
                                insertCmd.Transaction = tr

                                While dr.Read()
                                    oracleRows += 1
                                    Try
                                        For i As Integer = 0 To dr.FieldCount - 1
                                            insertCmd.Parameters("@" & dr.GetName(i)).Value = If(IsDBNull(dr(i)), DBNull.Value, dr(i))
                                        Next

                                        ExecuteSQLiteNonQuery(insertCmd)

                                    Catch rowEx As Exception
                                        failedRows += 1
                                        CreateExceptionFile(WhoAmI + " " +
                                                            "FAILED RECEIPTS_DET" &
                                                            vbCrLf &
                                                            "Oracle row=" & oracleRows &
                                                            vbCrLf &
                                                            "Receipt serno=" &
                                                            dr("RECEIPT_SERNO").ToString() &
                                                            vbCrLf &
                                                            "Product serno=" &
                                                            dr("PRODUCT_SERNO").ToString() &
                                                            vbCrLf &
                                                            "Receipt UUID=" &
                                                            dr("RECEIPT_UUID").ToString() &
                                                            vbCrLf &
                                                            "Product UUID=" &
                                                            dr("PRODUCT_UUID").ToString() &
                                                            vbCrLf &
                                                            rowEx.Message,
                                                            "")

                                    End Try

                                End While
                                tr.Commit()
                            End Using
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, "")
            End Try
        End Sub

        Public Sub SyncReceiptsDetWithDates(receiptUUIDs As HashSet(Of String))

            Const WhoAmI As String = "SyncReceiptsDetWithDates"
            Const BatchSize As Integer = 900

            Dim totalTimer As Stopwatch = Stopwatch.StartNew()

            Dim oracleUUIDQueryCount As Integer = 0
            Dim oracleFullQueryCount As Integer = 0

            Dim oracleRowsChecked As Integer = 0
            Dim totalDistinctOracleUUIDs As Integer = 0
            Dim existingLocalUUIDs As Integer = 0
            Dim missingUUIDCount As Integer = 0
            Dim newRowsInserted As Integer = 0
            Dim rowErrors As Integer = 0

            Dim oracleUUIDSeconds As Double = 0
            Dim oracleUUIDExecuteSeconds As Double = 0
            Dim oracleUUIDFetchSeconds As Double = 0

            Dim sqliteLookupSeconds As Double = 0

            Dim oracleFullSeconds As Double = 0
            Dim oracleFullExecuteSeconds As Double = 0
            Dim oracleFullFetchSeconds As Double = 0

            Dim sqliteInsertSeconds As Double = 0

            Dim newestSync As DateTime = DateTime.MinValue
            Dim lastSync As DateTime = DateTime.MinValue

            Try
                If receiptUUIDs Is Nothing OrElse receiptUUIDs.Count = 0 Then
                    Exit Sub
                End If

                '=========================================================
                ' PREPARE RECEIPT UUIDS
                '=========================================================
                Dim receiptList As List(Of String) = receiptUUIDs.Where(Function(x) Not String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()

                If receiptList.Count = 0 Then
                    Exit Sub
                End If

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()

                    lastSync = GetLastSync(sqliteConn, "RECEIPTS_DET")
                    newestSync = lastSync

                    Dim oracleUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    '=========================================================
                    ' STEP 1: GET UUIDS AND UPDATED_AT FROM ORACLE
                    '=========================================================

                    Dim oracleUUIDTimer As Stopwatch = Stopwatch.StartNew()

                    For batchStart As Integer = 0 To receiptList.Count - 1 Step BatchSize

                        Dim batch As List(Of String) = receiptList.Skip(batchStart).Take(BatchSize).ToList()
                        Dim parameterNames As New List(Of String)

                        For i As Integer = 0 To batch.Count - 1
                            parameterNames.Add(":P" & i)
                        Next

                        Dim sql As String =
                            "SELECT /*+ INDEX(rd IDX_RECEIPTSDET_KIOSK_RECEIPT) */ " &
                            "rd.UUID, rd.UPDATED_AT " &
                            "FROM RECEIPTS_DET rd " &
                            "WHERE rd.KIOSKID = :KIOSKID " &
                            "AND rd.RECEIPT_UUID IN (" &
                            String.Join(",", parameterNames) & ")"

                        Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(sql, conn)
                            cmd.BindByName = True
                            cmd.Parameters.Add(":KIOSKID", Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = kioskId

                            For i As Integer = 0 To batch.Count - 1
                                cmd.Parameters.Add(":P" & i, Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = batch(i)
                            Next

                            oracleUUIDQueryCount += 1

                            cmd.FetchSize = 8 * 1024 * 1024

                            ' Measure ExecuteOracleReader separately.
                            Dim executeTimer As Stopwatch = Stopwatch.StartNew()
                            Using reader = ExecuteOracleReader(cmd)
                                executeTimer.Stop()
                                oracleUUIDExecuteSeconds += executeTimer.Elapsed.TotalSeconds

                                ' Measure reading and processing separately.
                                Dim fetchTimer As Stopwatch = Stopwatch.StartNew()

                                While reader.Read()
                                    oracleRowsChecked += 1

                                    Dim uuid As String = If(reader.IsDBNull(0), "", reader.GetString(0))

                                    If uuid = "" Then Continue While

                                    oracleUUIDs.Add(uuid)

                                    If Not reader.IsDBNull(1) Then
                                        Dim updatedAt As DateTime = Convert.ToDateTime(reader.GetValue(1))

                                        If updatedAt > newestSync Then
                                            newestSync = updatedAt
                                        End If
                                    End If
                                End While
                                fetchTimer.Stop()
                                oracleUUIDFetchSeconds += fetchTimer.Elapsed.TotalSeconds
                            End Using
                        End Using
                    Next
                    oracleUUIDTimer.Stop()
                    oracleUUIDSeconds = oracleUUIDTimer.Elapsed.TotalSeconds
                    totalDistinctOracleUUIDs = oracleUUIDs.Count

                    If oracleUUIDs.Count = 0 Then
                        Exit Sub
                    End If

                    '=========================================================
                    ' STEP 2: FIND EXISTING UUIDS IN SQLITE
                    '=========================================================
                    Dim localTimer As Stopwatch = Stopwatch.StartNew()

                    Dim existingUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    Dim oracleUUIDList As List(Of String) = oracleUUIDs.ToList()

                    For batchStart As Integer = 0 To oracleUUIDList.Count - 1 Step BatchSize

                        Dim batch As List(Of String) = oracleUUIDList.Skip(batchStart).Take(BatchSize).ToList()

                        Dim parameterNames As New List(Of String)

                        For i As Integer = 0 To batch.Count - 1
                            parameterNames.Add("@P" & i)
                        Next

                        Dim sql As String =
                            "SELECT UUID FROM RECEIPTS_DET " &
                            "WHERE UUID IN (" &
                            String.Join(",", parameterNames) & ")"

                        Using cmd As New SQLiteCommand(sql, sqliteConn)

                            For i As Integer = 0 To batch.Count - 1
                                cmd.Parameters.AddWithValue("@P" & i, batch(i))
                            Next

                            Using reader = cmd.ExecuteReader()
                                While reader.Read()

                                    If Not reader.IsDBNull(0) Then
                                        existingUUIDs.Add(reader.GetString(0))
                                    End If

                                End While

                            End Using

                        End Using

                    Next

                    localTimer.Stop()

                    sqliteLookupSeconds = localTimer.Elapsed.TotalSeconds

                    existingLocalUUIDs = existingUUIDs.Count

                    '=========================================================
                    ' IDENTIFY MISSING UUIDS
                    '=========================================================
                    Dim missingUUIDs As List(Of String) = oracleUUIDList.Where(Function(x) Not existingUUIDs.Contains(x)).ToList()
                    missingUUIDCount = missingUUIDs.Count

                    '=========================================================
                    ' STEP 3: FETCH AND INSERT MISSING RECORDS
                    '=========================================================

                    If missingUUIDs.Count > 0 Then

                        Using tr = sqliteConn.BeginTransaction()

                            Using insertCmd = CreateReceiptDetUpsertCommand(sqliteConn)

                                insertCmd.Transaction = tr

                                For batchStart As Integer = 0 To missingUUIDs.Count - 1 Step BatchSize

                                    Dim batch As List(Of String) =
                                missingUUIDs.Skip(batchStart).Take(BatchSize).ToList()

                                    Dim parameterNames As New List(Of String)

                                    For i As Integer = 0 To batch.Count - 1
                                        parameterNames.Add(":P" & i)
                                    Next

                                    Dim sql As String =
                                "SELECT UUID, RECEIPT_SERNO, PRODUCT_SERNO, " &
                                "RECEIPT_UUID, PRODUCT_UUID, QUANTITY, " &
                                "CREATED_ON, AMOUNT, VAT, KIOSKID, UPDATED_AT " &
                                "FROM RECEIPTS_DET " &
                                "WHERE KIOSKID = :KIOSKID " &
                                "AND UUID IN (" &
                                String.Join(",", parameterNames) & ")"

                                    Dim fullTimer As Stopwatch = Stopwatch.StartNew()

                                    Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(sql, conn)

                                        cmd.BindByName = True

                                        cmd.Parameters.Add(
                                    ":KIOSKID",
                                    Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                ).Value = kioskId

                                        For i As Integer = 0 To batch.Count - 1

                                            cmd.Parameters.Add(
                                        ":P" & i,
                                        Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                    ).Value = batch(i)

                                        Next

                                        oracleFullQueryCount += 1

                                        cmd.FetchSize = 8 * 1024 * 1024

                                        ' Measure ExecuteOracleReader separately.
                                        Dim executeTimer As Stopwatch = Stopwatch.StartNew()

                                        Using reader = ExecuteOracleReader(cmd)

                                            executeTimer.Stop()

                                            oracleFullExecuteSeconds +=
                                        executeTimer.Elapsed.TotalSeconds

                                            ' Include row fetching and processing in this measurement.
                                            Dim fetchTimer As Stopwatch = Stopwatch.StartNew()

                                            While reader.Read()

                                                Try

                                                    insertCmd.Parameters("@UUID").Value =
                                                If(reader.IsDBNull(0),
                                                   DBNull.Value,
                                                   reader.GetValue(0))

                                                    insertCmd.Parameters("@RECEIPT_SERNO").Value =
                                                If(reader.IsDBNull(1),
                                                   DBNull.Value,
                                                   reader.GetValue(1))

                                                    insertCmd.Parameters("@PRODUCT_SERNO").Value =
                                                If(reader.IsDBNull(2),
                                                   DBNull.Value,
                                                   reader.GetValue(2))

                                                    insertCmd.Parameters("@RECEIPT_UUID").Value =
                                                If(reader.IsDBNull(3),
                                                   DBNull.Value,
                                                   reader.GetValue(3))

                                                    insertCmd.Parameters("@PRODUCT_UUID").Value =
                                                If(reader.IsDBNull(4),
                                                   DBNull.Value,
                                                   reader.GetValue(4))

                                                    insertCmd.Parameters("@QUANTITY").Value =
                                                If(reader.IsDBNull(5),
                                                   DBNull.Value,
                                                   reader.GetValue(5))

                                                    insertCmd.Parameters("@CREATED_ON").Value =
                                                If(reader.IsDBNull(6),
                                                   DBNull.Value,
                                                   reader.GetValue(6))

                                                    insertCmd.Parameters("@AMOUNT").Value =
                                                If(reader.IsDBNull(7),
                                                   DBNull.Value,
                                                   reader.GetValue(7))

                                                    insertCmd.Parameters("@VAT").Value =
                                                If(reader.IsDBNull(8),
                                                   DBNull.Value,
                                                   reader.GetValue(8))

                                                    insertCmd.Parameters("@KIOSKID").Value =
                                                If(reader.IsDBNull(9),
                                                   DBNull.Value,
                                                   reader.GetValue(9))

                                                    insertCmd.Parameters("@UPDATED_AT").Value =
                                                If(reader.IsDBNull(10),
                                                   DBNull.Value,
                                                   reader.GetValue(10))

                                                    Dim insertTimer As Stopwatch =
                                                Stopwatch.StartNew()

                                                    ExecuteSQLiteNonQuery(insertCmd)

                                                    insertTimer.Stop()

                                                    sqliteInsertSeconds +=
                                                insertTimer.Elapsed.TotalSeconds

                                                    newRowsInserted += 1

                                                Catch rowEx As Exception

                                                    rowErrors += 1

                                                    CreateExceptionFile(
                                                WhoAmI &
                                                " - UUID: " &
                                                If(reader.IsDBNull(0),
                                                   "(NULL)",
                                                   Convert.ToString(reader.GetValue(0))) &
                                                " - " & rowEx.ToString(),
                                                "")

                                                End Try

                                            End While

                                            fetchTimer.Stop()

                                            oracleFullFetchSeconds +=
                                        fetchTimer.Elapsed.TotalSeconds

                                        End Using

                                    End Using

                                    fullTimer.Stop()

                                    oracleFullSeconds +=
                                fullTimer.Elapsed.TotalSeconds

                                Next

                            End Using

                            tr.Commit()

                        End Using

                    End If

                    '=========================================================
                    ' STEP 4: SAVE SYNC TIMESTAMP
                    '=========================================================

                    If rowErrors = 0 AndAlso newestSync > lastSync Then

                        SaveLastSync(
                    sqliteConn,
                    newestSync.AddMilliseconds(-1),
                    "RECEIPTS_DET")

                    End If

                End Using

            Catch ex As Exception

                CreateExceptionFile(WhoAmI & ": " & ex.ToString(), "")

            Finally

                totalTimer.Stop()

        Debug.WriteLine("========== RECEIPTS_DET SYNC ==========")

        Debug.WriteLine("Receipt UUIDs supplied: " &
            If(receiptUUIDs Is Nothing, 0, receiptUUIDs.Count))

        Debug.WriteLine("Oracle UUID queries: " & oracleUUIDQueryCount)
        Debug.WriteLine("Oracle full-record queries: " & oracleFullQueryCount)

        Debug.WriteLine("Oracle rows checked: " & oracleRowsChecked)
        Debug.WriteLine("Distinct Oracle UUIDs: " & totalDistinctOracleUUIDs)
        Debug.WriteLine("Existing local UUIDs: " & existingLocalUUIDs)
        Debug.WriteLine("Missing UUIDs: " & missingUUIDCount)
        Debug.WriteLine("New rows inserted: " & newRowsInserted)
        Debug.WriteLine("Row errors: " & rowErrors)

        Debug.WriteLine("--- Oracle UUID queries ---")

        Debug.WriteLine("Total UUID query seconds: " &
            oracleUUIDSeconds.ToString("F2"))

        Debug.WriteLine("UUID reader execution seconds: " &
            oracleUUIDExecuteSeconds.ToString("F2"))

        Debug.WriteLine("UUID fetch and processing seconds: " &
            oracleUUIDFetchSeconds.ToString("F2"))

        Debug.WriteLine("--- SQLite lookups ---")

        Debug.WriteLine("SQLite UUID lookup seconds: " &
            sqliteLookupSeconds.ToString("F2"))

        Debug.WriteLine("--- Oracle full-record queries ---")

        Debug.WriteLine("Full-record query total seconds: " &
            oracleFullSeconds.ToString("F2"))

        Debug.WriteLine("Full-record reader execution seconds: " &
            oracleFullExecuteSeconds.ToString("F2"))

        Debug.WriteLine("Full-record fetch and processing seconds: " &
            oracleFullFetchSeconds.ToString("F2"))

        Debug.WriteLine("--- SQLite insertions ---")

        Debug.WriteLine("SQLite insertion seconds: " &
            sqliteInsertSeconds.ToString("F2"))

        Debug.WriteLine("Total elapsed seconds: " &
            totalTimer.Elapsed.TotalSeconds.ToString("F2"))

        Debug.WriteLine("=======================================")

    End Try

End Sub



        Public Sub SyncReceiptsDetWithDatesBK(receiptUUIDs As HashSet(Of String))

            Const WhoAmI As String = "SyncReceiptsDetWithDates"
            Const BatchSize As Integer = 900

            Dim totalTimer As Stopwatch = Stopwatch.StartNew()

            Dim oracleUUIDQueryCount As Integer = 0
            Dim oracleFullQueryCount As Integer = 0

            Dim oracleRowsChecked As Integer = 0
            Dim totalDistinctOracleUUIDs As Integer = 0
            Dim existingLocalUUIDs As Integer = 0
            Dim missingUUIDCount As Integer = 0
            Dim newRowsInserted As Integer = 0
            Dim rowErrors As Integer = 0

            Dim oracleUUIDSeconds As Double = 0
            Dim sqliteLookupSeconds As Double = 0
            Dim oracleFullSeconds As Double = 0
            Dim sqliteInsertSeconds As Double = 0

            Dim newestSync As DateTime = DateTime.MinValue
            Dim lastSync As DateTime = DateTime.MinValue

            Try

                If receiptUUIDs Is Nothing OrElse receiptUUIDs.Count = 0 Then
                    Exit Sub
                End If

                ' Remove empty UUIDs and duplicates.
                Dim receiptList As List(Of String) = receiptUUIDs.Where(Function(x) Not String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                If receiptList.Count = 0 Then
                    Exit Sub
                End If

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()

                    lastSync = GetLastSync(sqliteConn, "RECEIPTS_DET")
                    newestSync = lastSync

                    ' UUIDs found in Oracle for the requested receipts.
                    Dim oracleUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    '=========================================================
                    ' STEP 1: GET UUIDs AND UPDATED_AT FROM ORACLE
                    '=========================================================

                    Dim oracleTimer As Stopwatch = Stopwatch.StartNew()
                    For batchStart As Integer = 0 To receiptList.Count - 1 Step BatchSize

                        Dim batch As List(Of String) = receiptList.Skip(batchStart).Take(BatchSize).ToList()
                        Dim parameterNames As New List(Of String)
                        For i As Integer = 0 To batch.Count - 1
                            parameterNames.Add(":P" & i)
                        Next

                        Dim sql As String =
                                        "SELECT /*+ INDEX(rd IDX_RECEIPTSDET_KIOSK_RECEIPT) */ " &
                                        "rd.UUID, rd.UPDATED_AT " &
                                        "FROM RECEIPTS_DET rd " &
                                        "WHERE rd.KIOSKID = :KIOSKID " &
                                        "AND rd.RECEIPT_UUID IN (" &
                                        String.Join(",", parameterNames) & ")"

                        Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(sql, conn)

                            cmd.BindByName = True
                            cmd.Parameters.Add(":KIOSKID", Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = kioskId

                            For i As Integer = 0 To batch.Count - 1
                                cmd.Parameters.Add(":P" & i, Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = batch(i)
                            Next
                            oracleUUIDQueryCount += 1

                            '=========================================
                            ' Oracle fetch buffer: 8 MB
                            '=========================================
                            cmd.FetchSize = 8 * 1024 * 1024

                            Using reader = ExecuteOracleReader(cmd)
                                While reader.Read()
                                    oracleRowsChecked += 1

                                    Dim uuid As String = If(reader.IsDBNull(0), "", reader.GetString(0))
                                    If uuid = "" Then Continue While

                                    oracleUUIDs.Add(uuid)

                                    If Not reader.IsDBNull(1) Then
                                        Dim updatedAt As DateTime = Convert.ToDateTime(reader.GetValue(1))
                                        If updatedAt > newestSync Then
                                            newestSync = updatedAt
                                        End If
                                    End If
                                End While
                            End Using
                        End Using
                    Next
                    oracleTimer.Stop()
                    oracleUUIDSeconds = oracleTimer.Elapsed.TotalSeconds

                    totalDistinctOracleUUIDs = oracleUUIDs.Count
                    If oracleUUIDs.Count = 0 Then
                        Exit Sub
                    End If

                    '=========================================================
                    ' STEP 2: FIND EXISTING UUIDs IN SQLITE
                    '=========================================================
                    Dim localTimer As Stopwatch = Stopwatch.StartNew()
                    Dim existingUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    Dim oracleUUIDList As List(Of String) = oracleUUIDs.ToList()

                    For batchStart As Integer = 0 To oracleUUIDList.Count - 1 Step BatchSize

                        Dim batch As List(Of String) = oracleUUIDList.Skip(batchStart).Take(BatchSize).ToList()
                        Dim parameterNames As New List(Of String)
                        For i As Integer = 0 To batch.Count - 1
                            parameterNames.Add("@P" & i)
                        Next

                        Dim sql As String =
                                        "SELECT UUID FROM RECEIPTS_DET " &
                                        "WHERE UUID IN (" &
                                        String.Join(",", parameterNames) & ")"

                        Using cmd As New SQLiteCommand(sql, sqliteConn)

                            For i As Integer = 0 To batch.Count - 1
                                cmd.Parameters.AddWithValue("@P" & i, batch(i))
                            Next

                            Using reader = cmd.ExecuteReader()

                                While reader.Read()
                                    If Not reader.IsDBNull(0) Then
                                        existingUUIDs.Add(reader.GetString(0))
                                    End If
                                End While
                            End Using
                        End Using
                    Next

                    localTimer.Stop()
                    sqliteLookupSeconds = localTimer.Elapsed.TotalSeconds

                    existingLocalUUIDs = existingUUIDs.Count

                    ' Only retrieve complete records that do not exist locally.
                    Dim missingUUIDs As List(Of String) = oracleUUIDList.Where(Function(x) Not existingUUIDs.Contains(x)).ToList()
                    missingUUIDCount = missingUUIDs.Count

                    '=========================================================
                    ' STEP 3: FETCH AND INSERT MISSING RECORDS
                    '=========================================================
                    If missingUUIDs.Count > 0 Then

                        Using tr = sqliteConn.BeginTransaction()
                            Using insertCmd = CreateReceiptDetUpsertCommand(sqliteConn)

                                insertCmd.Transaction = tr

                                For batchStart As Integer = 0 To missingUUIDs.Count - 1 Step BatchSize

                                    Dim batch As List(Of String) = missingUUIDs.Skip(batchStart).Take(BatchSize).ToList()
                                    Dim parameterNames As New List(Of String)

                                    For i As Integer = 0 To batch.Count - 1
                                        parameterNames.Add(":P" & i)
                                    Next

                                    Dim sql As String =
                                            "SELECT UUID, RECEIPT_SERNO, PRODUCT_SERNO, " &
                                            "RECEIPT_UUID, PRODUCT_UUID, QUANTITY, " &
                                            "CREATED_ON, AMOUNT, VAT, KIOSKID, UPDATED_AT " &
                                            "FROM RECEIPTS_DET " &
                                            "WHERE KIOSKID = :KIOSKID " &
                                            "AND UUID IN (" &
                                            String.Join(",", parameterNames) & ")"

                                    Dim fullTimer As Stopwatch = Stopwatch.StartNew()

                                    Using cmd As New Oracle.ManagedDataAccess.Client.OracleCommand(sql, conn)

                                        cmd.BindByName = True

                                        cmd.Parameters.Add(":KIOSKID", Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2).Value = kioskId

                                        For i As Integer = 0 To batch.Count - 1
                                            cmd.Parameters.Add(
                                        ":P" & i,
                                        Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                                    ).Value = batch(i)
                                        Next

                                        oracleFullQueryCount += 1

                                        '=========================================
                                        ' Oracle fetch buffer: 8 MB
                                        '=========================================
                                        cmd.FetchSize = 8 * 1024 * 1024
                                        Using reader = ExecuteOracleReader(cmd)

                                            fullTimer.Stop()
                                            oracleFullSeconds += fullTimer.Elapsed.TotalSeconds

                                            While reader.Read()

                                                Try
                                                    insertCmd.Parameters("@UUID").Value =
                                                If(reader.IsDBNull(0),
                                                   DBNull.Value,
                                                   reader.GetValue(0))

                                                    insertCmd.Parameters("@RECEIPT_SERNO").Value =
                                                If(reader.IsDBNull(1),
                                                   DBNull.Value,
                                                   reader.GetValue(1))

                                                    insertCmd.Parameters("@PRODUCT_SERNO").Value =
                                                If(reader.IsDBNull(2),
                                                   DBNull.Value,
                                                   reader.GetValue(2))

                                                    insertCmd.Parameters("@RECEIPT_UUID").Value =
                                                If(reader.IsDBNull(3),
                                                   DBNull.Value,
                                                   reader.GetValue(3))

                                                    insertCmd.Parameters("@PRODUCT_UUID").Value =
                                                If(reader.IsDBNull(4),
                                                   DBNull.Value,
                                                   reader.GetValue(4))

                                                    insertCmd.Parameters("@QUANTITY").Value =
                                                If(reader.IsDBNull(5),
                                                   DBNull.Value,
                                                   reader.GetValue(5))

                                                    insertCmd.Parameters("@CREATED_ON").Value =
                                                If(reader.IsDBNull(6),
                                                   DBNull.Value,
                                                   reader.GetValue(6))

                                                    insertCmd.Parameters("@AMOUNT").Value =
                                                If(reader.IsDBNull(7),
                                                   DBNull.Value,
                                                   reader.GetValue(7))

                                                    insertCmd.Parameters("@VAT").Value =
                                                If(reader.IsDBNull(8),
                                                   DBNull.Value,
                                                   reader.GetValue(8))

                                                    insertCmd.Parameters("@KIOSKID").Value =
                                                If(reader.IsDBNull(9),
                                                   DBNull.Value,
                                                   reader.GetValue(9))

                                                    insertCmd.Parameters("@UPDATED_AT").Value =
                                                If(reader.IsDBNull(10),
                                                   DBNull.Value,
                                                   reader.GetValue(10))

                                                    Dim insertTimer As Stopwatch =
                                                Stopwatch.StartNew()

                                                    ExecuteSQLiteNonQuery(insertCmd)

                                                    insertTimer.Stop()
                                                    sqliteInsertSeconds +=
                                                insertTimer.Elapsed.TotalSeconds

                                                    newRowsInserted += 1

                                                Catch rowEx As Exception

                                                    rowErrors += 1

                                                    CreateExceptionFile(
                                                WhoAmI &
                                                " - UUID: " &
                                                If(reader.IsDBNull(0),
                                                   "(NULL)",
                                                   Convert.ToString(reader.GetValue(0))) &
                                                " - " & rowEx.ToString(),
                                                "")

                                                End Try
                                            End While
                                        End Using
                                    End Using
                                Next
                            End Using
                            tr.Commit()
                        End Using
                    End If

                    '=========================================================
                    ' STEP 4: SAVE SYNC TIMESTAMP
                    '=========================================================

                    If rowErrors = 0 AndAlso newestSync > lastSync Then

                        SaveLastSync(
                    sqliteConn,
                    newestSync.AddMilliseconds(-1),
                    "RECEIPTS_DET")

                    End If

                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.ToString(), "")
            Finally
                totalTimer.Stop()

                Debug.WriteLine("========== RECEIPTS_DET SYNC ==========")
                Debug.WriteLine("Receipt UUIDs supplied: " &
                        If(receiptUUIDs Is Nothing, 0, receiptUUIDs.Count))
                Debug.WriteLine("Oracle UUID queries: " & oracleUUIDQueryCount)
                Debug.WriteLine("Oracle full-record queries: " & oracleFullQueryCount)
                Debug.WriteLine("Oracle rows checked: " & oracleRowsChecked)
                Debug.WriteLine("Distinct Oracle UUIDs: " & totalDistinctOracleUUIDs)
                Debug.WriteLine("Existing local UUIDs: " & existingLocalUUIDs)
                Debug.WriteLine("Missing UUIDs: " & missingUUIDCount)
                Debug.WriteLine("New rows inserted: " & newRowsInserted)
                Debug.WriteLine("Row errors: " & rowErrors)
                Debug.WriteLine("Oracle UUID query seconds: " &
                        oracleUUIDSeconds.ToString("F2"))
                Debug.WriteLine("SQLite UUID lookup seconds: " &
                        sqliteLookupSeconds.ToString("F2"))
                Debug.WriteLine("Oracle full-record query seconds: " &
                        oracleFullSeconds.ToString("F2"))
                Debug.WriteLine("SQLite insertion seconds: " &
                        sqliteInsertSeconds.ToString("F2"))
                Debug.WriteLine("Total elapsed seconds: " &
                        totalTimer.Elapsed.TotalSeconds.ToString("F2"))
                Debug.WriteLine("=======================================")
            End Try
        End Sub

        Public Sub UploadReceiptsDet()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Dim sql As String =
                                    "
                                    SELECT *
                                    FROM RECEIPTS_DET
                                    WHERE SYNC_STATUS=1
                                    AND KIOSKID=@KIOSKID
                                    "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()

                        While dr.Read()
                            UploadReceiptDet(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadReceiptDet(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)

            Dim WhoAmI As String = "SqliteModule.UploadReceiptDet"
            Const sql As String =
                                "INSERT INTO RECEIPTS_DET " &
                                "(UUID, QUANTITY, CREATED_ON, AMOUNT, VAT, RECEIPT_UUID, PRODUCT_UUID, KIOSKID, UPDATED_AT) " &
                                "VALUES " &
                                "(:UUID, :QUANTITY, :CREATED_ON, :AMOUNT, :VAT, :RECEIPT_UUID, :PRODUCT_UUID, :KIOSKID, :UPDATED_AT)"

            Try
                Dim detailUUID As String = dr("UUID").ToString()

                '=========================================================
                ' UPLOAD RECEIPT DETAIL
                '=========================================================
                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = detailUUID
                    cmd.Parameters.Add("QUANTITY", OracleDbType.Int32).Value = Convert.ToInt32(dr("QUANTITY"))
                    cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("CREATED_ON"))
                    cmd.Parameters.Add("AMOUNT", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("AMOUNT"))
                    cmd.Parameters.Add("VAT", OracleDbType.Int32).Value = Convert.ToInt32(dr("VAT"))
                    cmd.Parameters.Add("RECEIPT_UUID", OracleDbType.Varchar2).Value = dr("RECEIPT_UUID").ToString()
                    cmd.Parameters.Add("PRODUCT_UUID", OracleDbType.Varchar2).Value = dr("PRODUCT_UUID").ToString()
                    cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()
                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                    ExecuteOracleNonQueryWithRetry(cmd)
                End Using

                '=========================================================
                ' VERIFY THAT THE DETAIL ACTUALLY EXISTS IN ORACLE
                '=========================================================
                Dim detailExists As Boolean = False
                Const verifySql As String =
                                            "
                                            SELECT COUNT(*)
                                            FROM RECEIPTS_DET
                                            WHERE UUID = :UUID
                                              AND KIOSKID = :KIOSKID
                                            "

                Using verifyCmd As New OracleCommand(verifySql, conn)
                    verifyCmd.BindByName = True
                    verifyCmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = detailUUID
                    verifyCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID").ToString()
                    detailExists = Convert.ToInt32(verifyCmd.ExecuteScalar()) > 0
                End Using

                '=========================================================
                ' ONLY MARK SYNCED IF IT EXISTS IN ORACLE
                '=========================================================
                If detailExists Then
                    MarkReceiptDetSynced(sqliteConn, dr("RECEIPT_UUID").ToString(), dr("PRODUCT_UUID").ToString())
                Else
                    ' Do NOT mark as synced.
                    ' It will remain pending for the next upload attempt.
                    CreateExceptionFile(WhoAmI &
                                        vbCrLf &
                                        "Receipt detail upload verification failed." &
                                        vbCrLf &
                                        "UUID=" & detailUUID &
                                        vbCrLf &
                                        "RECEIPT_UUID=" & dr("RECEIPT_UUID").ToString() &
                                        vbCrLf &
                                        "PRODUCT_UUID=" & dr("PRODUCT_UUID").ToString(),
                                        verifySql)
                End If

            Catch ex As Exception
                CreateExceptionFile(WhoAmI & " " & ex.Message, sql)
            End Try
        End Sub

        Private Sub MarkReceiptDetSynced(sqliteConn As SQLiteConnection, receiptUUID As String, productUUID As String)
            Dim sql As String =
                                "
                                UPDATE RECEIPTS_DET
                                SET SYNC_STATUS=0
                                WHERE RECEIPT_UUID=@R
                                AND PRODUCT_UUID=@P
                                "
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@R", receiptUUID)
                cmd.Parameters.AddWithValue("@P", productUUID)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub SyncPayments()

            Dim totalTimer As Stopwatch = Stopwatch.StartNew()

            Dim oracleFetchTimer As New Stopwatch()
            Dim sqliteWriteTimer As New Stopwatch()

            Dim totalFetched As Integer = 0
            Dim totalErrors As Integer = 0

            Dim oracleToday As DateTime = DateTime.MinValue

            Try

                '========================================================
                ' 1. OPEN SQLITE
                '========================================================

                Using sqliteConn As New SQLiteConnection(
            "Data Source=kiosk.db;BusyTimeout=10000;")

                    sqliteConn.Open()
                    EnableForeignKeys(sqliteConn)

                    Debug.WriteLine("")
                    Debug.WriteLine("========== PAYMENTS DAILY SYNC ==========")
                    Debug.WriteLine("SQLite database: " &
                IO.Path.GetFullPath(sqliteConn.DataSource))
                    Debug.WriteLine("KIOSKID: " & kioskId)

                    '====================================================
                    ' 2. GET ORACLE SERVER DATE
                    '====================================================

                    Using cutoffCmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                "SELECT TRUNC(SYSDATE) FROM DUAL", conn)

                        oracleToday = Convert.ToDateTime(
                    cutoffCmd.ExecuteScalar()).Date

                    End Using

                    Debug.WriteLine(
                "Payment date: " & oracleToday.ToString("yyyy-MM-dd"))

                    '====================================================
                    ' 3. FETCH TODAY'S PAYMENTS FROM ORACLE
                    '====================================================

                    Dim oracleSql As String =
                "
                SELECT
                    UUID,
                    ROWIDTOCHAR(ROWID) AS ORACLE_ROWID,
                    CREATED_BY,
                    CREATED_ON,
                    AMOUNT,
                    VAT,
                    AMOUNTVAT,
                    INV_NUMBER,
                    SUPPLIER_ID,
                    KIOSKID,
                    UPDATED_AT
                FROM PAYMENTS
                WHERE KIOSKID = :KIOSKID
                  AND CREATED_ON >= :STARTDATE
                  AND CREATED_ON < :ENDDATE
                ORDER BY CREATED_ON
                "

                    Using oraCmd As New Oracle.ManagedDataAccess.Client.OracleCommand(
                oracleSql, conn)

                        oraCmd.BindByName = True

                        oraCmd.Parameters.Add(
                    "KIOSKID",
                    Oracle.ManagedDataAccess.Client.OracleDbType.Varchar2
                ).Value = kioskId

                        oraCmd.Parameters.Add(
                    "STARTDATE",
                    Oracle.ManagedDataAccess.Client.OracleDbType.Date
                ).Value = oracleToday

                        oraCmd.Parameters.Add(
                    "ENDDATE",
                    Oracle.ManagedDataAccess.Client.OracleDbType.Date
                ).Value = oracleToday.AddDays(1)

                        oraCmd.FetchSize = 1024 * 1024 * 4

                        '================================================
                        ' 4. SQLITE TRANSACTION
                        '================================================

                        Using tr As SQLiteTransaction =
                    sqliteConn.BeginTransaction()

                            Using upsert As SQLiteCommand =
                        CreatePaymentUpsertCommand(sqliteConn)

                                upsert.Transaction = tr

                                oracleFetchTimer.Start()

                                Using reader = ExecuteOracleReader(oraCmd)

                                    oracleFetchTimer.Stop()

                                    sqliteWriteTimer.Start()

                                    While reader.Read()

                                        Try

                                            ExecutePaymentUpsert(upsert, reader)

                                            totalFetched += 1

                                        Catch ex As Exception

                                            totalErrors += 1

                                            Debug.WriteLine(
                                        "PAYMENT SYNC ROW ERROR: " &
                                        ex.ToString())

                                            Throw

                                        End Try

                                    End While

                                    sqliteWriteTimer.Stop()

                                End Using

                            End Using

                            'Commit only if all payments synchronized successfully.
                            tr.Commit()

                        End Using

                    End Using

                    '====================================================
                    ' 5. FINAL STATISTICS
                    '====================================================

                    totalTimer.Stop()

                    Debug.WriteLine("")
                    Debug.WriteLine("========== PAYMENTS SYNC TIMINGS ==========")

                    Debug.WriteLine(
                "Oracle fetch: " &
                oracleFetchTimer.Elapsed.TotalSeconds.ToString("0.000") &
                " seconds")

                    Debug.WriteLine(
                "SQLite writes: " &
                sqliteWriteTimer.Elapsed.TotalSeconds.ToString("0.000") &
                " seconds")

                    Debug.WriteLine("Payments fetched: " & totalFetched)
                    Debug.WriteLine("Row errors: " & totalErrors)
                    Debug.WriteLine("Local payments deleted: 0")

                    Debug.WriteLine(
                "TOTAL TIME: " &
                totalTimer.Elapsed.TotalSeconds.ToString("0.000") &
                " seconds")

                    Debug.WriteLine("============================================")

                End Using

            Catch ex As Exception

                totalTimer.Stop()

                Debug.WriteLine("SyncPayments ERROR: " & ex.ToString())

                Debug.WriteLine(
            "FAILED AFTER: " &
            totalTimer.Elapsed.TotalSeconds.ToString("0.000") &
            " seconds")

            End Try

        End Sub

        Private Function CreatePaymentUpsertCommand(conn As SQLiteConnection) As SQLiteCommand

            Const sql As String =
"
INSERT INTO PAYMENTS
(
    UUID,
    CREATED_BY,
    CREATED_ON,
    AMOUNT,
    VAT,
    AMOUNTVAT,
    INV_NUMBER,
    SUPPLIER_ID,
    KIOSKID,
    UPDATED_AT,
    SYNC_STATUS
)
VALUES
(
    @UUID,
    @CREATED_BY,
    @CREATED_ON,
    @AMOUNT,
    @VAT,
    @AMOUNTVAT,
    @INV_NUMBER,
    @SUPPLIER_ID,
    @KIOSKID,
    @UPDATED_AT,
    0
)
ON CONFLICT(UUID)
DO UPDATE SET
    CREATED_BY = excluded.CREATED_BY,
    CREATED_ON = excluded.CREATED_ON,
    AMOUNT = excluded.AMOUNT,
    VAT = excluded.VAT,
    AMOUNTVAT = excluded.AMOUNTVAT,
    INV_NUMBER = excluded.INV_NUMBER,
    SUPPLIER_ID = excluded.SUPPLIER_ID,
    KIOSKID = excluded.KIOSKID,
    UPDATED_AT = excluded.UPDATED_AT
"

            Dim cmd As New SQLiteCommand(sql, conn)

            cmd.Parameters.Add("@UUID", DbType.String)
            cmd.Parameters.Add("@CREATED_BY", DbType.String)
            cmd.Parameters.Add("@CREATED_ON", DbType.String)
            cmd.Parameters.Add("@AMOUNT", DbType.Double)
            cmd.Parameters.Add("@VAT", DbType.Double)
            cmd.Parameters.Add("@AMOUNTVAT", DbType.Double)
            cmd.Parameters.Add("@INV_NUMBER", DbType.String)
            cmd.Parameters.Add("@SUPPLIER_ID", DbType.String)
            cmd.Parameters.Add("@KIOSKID", DbType.String)
            cmd.Parameters.Add("@UPDATED_AT", DbType.String)

            Return cmd

        End Function

        Private Sub ExecutePaymentUpsert(
    cmd As SQLiteCommand,
    reader As OracleDataReader)

            ' ==========================================================
            ' 1. GET UUID
            ' ==========================================================

            Dim paymentUUID As String = ""

            If Not reader.IsDBNull(reader.GetOrdinal("UUID")) Then
                paymentUUID = reader("UUID").ToString().Trim()
            End If

            Dim isLegacy As Boolean =
        String.IsNullOrWhiteSpace(paymentUUID)

            If isLegacy Then

                Dim oracleRowId As String =
            reader("ORACLE_ROWID").ToString().Trim()

                If String.IsNullOrWhiteSpace(oracleRowId) Then
                    Throw New Exception("Payment has empty UUID and Oracle ROWID.")
                End If

                paymentUUID = "LEGACY_" & oracleRowId

            End If

            ' ==========================================================
            ' 2. PREPARE PARAMETERS
            ' ==========================================================

            cmd.Parameters("@UUID").Value = paymentUUID

            cmd.Parameters("@CREATED_BY").Value =
        If(reader.IsDBNull(reader.GetOrdinal("CREATED_BY")),
           CType(DBNull.Value, Object),
           reader("CREATED_BY").ToString())

            Dim createdOn As String =
        reader.GetDateTime(
            reader.GetOrdinal("CREATED_ON")
        ).ToString("yyyy-MM-dd HH:mm:ss.fff")

            cmd.Parameters("@CREATED_ON").Value = createdOn

            cmd.Parameters("@AMOUNT").Value =
        If(reader.IsDBNull(reader.GetOrdinal("AMOUNT")),
           CType(DBNull.Value, Object),
           Convert.ToDouble(reader("AMOUNT")))

            cmd.Parameters("@VAT").Value =
        If(reader.IsDBNull(reader.GetOrdinal("VAT")),
           CType(DBNull.Value, Object),
           Convert.ToDouble(reader("VAT")))

            cmd.Parameters("@AMOUNTVAT").Value =
        If(reader.IsDBNull(reader.GetOrdinal("AMOUNTVAT")),
           CType(DBNull.Value, Object),
           Convert.ToDouble(reader("AMOUNTVAT")))

            cmd.Parameters("@INV_NUMBER").Value =
        If(reader.IsDBNull(reader.GetOrdinal("INV_NUMBER")),
           CType(DBNull.Value, Object),
           reader("INV_NUMBER").ToString())

            If reader.IsDBNull(reader.GetOrdinal("SUPPLIER_ID")) OrElse
       String.IsNullOrWhiteSpace(reader("SUPPLIER_ID").ToString()) Then

                cmd.Parameters("@SUPPLIER_ID").Value = DBNull.Value

            Else

                cmd.Parameters("@SUPPLIER_ID").Value =
            reader("SUPPLIER_ID").ToString()

            End If

            Dim paymentKioskId As String =
        reader("KIOSKID").ToString().Trim()

            cmd.Parameters("@KIOSKID").Value = paymentKioskId

            Dim updatedAt As Object = DBNull.Value

            If Not reader.IsDBNull(reader.GetOrdinal("UPDATED_AT")) Then
                updatedAt = reader.GetDateTime(
            reader.GetOrdinal("UPDATED_AT")
        ).ToString("yyyy-MM-dd HH:mm:ss.fff")
            End If

            cmd.Parameters("@UPDATED_AT").Value = updatedAt

            ' ==========================================================
            ' 3. HANDLE LEGACY PAYMENTS
            ' ==========================================================

            If isLegacy Then

                Const adoptSql As String =
"
UPDATE PAYMENTS
SET
    UUID = @UUID,
    CREATED_BY = @CREATED_BY,
    CREATED_ON = @CREATED_ON,
    AMOUNT = @AMOUNT,
    VAT = @VAT,
    AMOUNTVAT = @AMOUNTVAT,
    INV_NUMBER = @INV_NUMBER,
    SUPPLIER_ID = @SUPPLIER_ID,
    KIOSKID = @KIOSKID,
    UPDATED_AT = @UPDATED_AT,
    SYNC_STATUS = 0
WHERE rowid =
(
    SELECT rowid
    FROM PAYMENTS
    WHERE
        (UUID IS NULL OR TRIM(UUID) = '')
        AND KIOSKID IS @KIOSKID
        AND CREATED_ON IS @CREATED_ON
        AND CREATED_BY IS @CREATED_BY
        AND AMOUNT IS @AMOUNT
        AND VAT IS @VAT
        AND AMOUNTVAT IS @AMOUNTVAT
        AND INV_NUMBER IS @INV_NUMBER
        AND SUPPLIER_ID IS @SUPPLIER_ID
    LIMIT 1
)
"

                Using adoptCmd As New SQLiteCommand(
            adoptSql, cmd.Connection, cmd.Transaction)

                    For Each p As SQLiteParameter In cmd.Parameters

                        adoptCmd.Parameters.AddWithValue(
                    p.ParameterName,
                    If(p.Value Is Nothing, DBNull.Value, p.Value))

                    Next

                    Dim adopted As Integer = adoptCmd.ExecuteNonQuery()

                    If adopted > 0 Then

                        Debug.WriteLine(
                    $"LEGACY ADOPTED: {paymentUUID} | " &
                    $"KIOSKID={paymentKioskId} | " &
                    $"DATE={createdOn}")

                        VerifyPaymentWrite(
                    cmd.Connection,
                    cmd.Transaction,
                    paymentUUID,
                    paymentKioskId,
                    createdOn)

                        Return

                    End If

                End Using

            End If

            ' ==========================================================
            ' 4. NORMAL UPSERT
            ' ==========================================================

            Dim affected As Integer = cmd.ExecuteNonQuery()

            ' ==========================================================
            ' 5. VERIFY THE ACTUAL RECORD
            ' ==========================================================

            VerifyPaymentWrite(
        cmd.Connection,
        cmd.Transaction,
        paymentUUID,
        paymentKioskId,
        createdOn,
        affected)

        End Sub


        Private Sub VerifyPaymentWrite(
    conn As SQLiteConnection,
    tr As SQLiteTransaction,
    paymentUUID As String,
    kiosk As String,
    createdOn As String,
    Optional affected As Integer = -1)

            Const verifySql As String =
"
SELECT
    UUID,
    CREATED_ON,
    KIOSKID,
    AMOUNT
FROM PAYMENTS
WHERE UUID = @UUID
LIMIT 1
"

            Using verifyCmd As New SQLiteCommand(
        verifySql, conn, tr)

                verifyCmd.Parameters.AddWithValue("@UUID", paymentUUID)

                Using r = verifyCmd.ExecuteReader()

                    If r.Read() Then

                        Debug.WriteLine(
                    $"PAYMENT WRITE VERIFIED | " &
                    $"UUID={paymentUUID} | " &
                    $"DB DATE={r("CREATED_ON")} | " &
                    $"DB KIOSKID={r("KIOSKID")} | " &
                    $"EXPECTED DATE={createdOn} | " &
                    $"EXPECTED KIOSKID={kiosk} | " &
                    $"AFFECTED={affected}")

                    Else

                        Debug.WriteLine(
                    $"PAYMENT WRITE FAILED VERIFICATION | " &
                    $"UUID={paymentUUID} | " &
                    $"EXPECTED DATE={createdOn} | " &
                    $"EXPECTED KIOSKID={kiosk} | " &
                    $"AFFECTED={affected}")

                    End If

                End Using

            End Using

        End Sub

        Public Sub UploadPayments()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Dim sql As String =
                                    "SELECT *
                                     FROM PAYMENTS
                                     WHERE SYNC_STATUS=1"

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadPayment(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadPayment(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)
            Dim sql As String =
                                "
                                INSERT INTO PAYMENTS
                                (
                                UUID,
                                CREATED_BY,
                                CREATED_ON,
                                AMOUNT,
                                VAT,
                                AMOUNTVAT,
                                INV_NUMBER,
                                SUPPLIER_ID,
                                KIOSKID,
                                UPDATED_AT
                                )
                                VALUES
                                (
                                :UUID,
                                :CREATED_BY,
                                :CREATED_ON,
                                :AMOUNT,
                                :VAT,
                                :AMOUNTVAT,
                                :INV_NUMBER,
                                :SUPPLIER_ID,
                                :KIOSKID,
                                :UPDATED_AT
                                )
                        "
            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = dr("UUID")
                cmd.Parameters.Add("CREATED_BY", OracleDbType.Varchar2).Value = dr("CREATED_BY")
                cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("CREATED_ON"))
                cmd.Parameters.Add("AMOUNT", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("AMOUNT"))
                cmd.Parameters.Add("VAT", OracleDbType.Varchar2).Value = dr("VAT")
                cmd.Parameters.Add("AMOUNTVAT", OracleDbType.Decimal).Value = Convert.ToDecimal(dr("AMOUNTVAT"))
                cmd.Parameters.Add("INV_NUMBER", OracleDbType.Varchar2).Value = dr("INV_NUMBER")
                cmd.Parameters.Add("SUPPLIER_ID", OracleDbType.Varchar2).Value = dr("SUPPLIER_ID")
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = dr("KIOSKID")
                cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                ExecuteOracleNonQueryWithRetry(cmd)
            End Using
            MarkPaymentSynced(sqliteConn, dr("CREATED_BY").ToString(), dr("CREATED_ON").ToString())
        End Sub

        Private Sub MarkPaymentSynced(sqliteConn As SQLiteConnection, createdBy As String, createdOn As String)
            Dim sql As String =
                                "
                                UPDATE PAYMENTS
                                SET SYNC_STATUS=0
                                WHERE CREATED_BY=@CREATED_BY
                                AND CREATED_ON=@CREATED_ON
                                "

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@CREATED_BY", createdBy)
                cmd.Parameters.AddWithValue("@CREATED_ON", createdOn)
                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        End Sub

        Public Sub UploadReceipts()
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Using cmd As New SQLiteCommand("SELECT * FROM RECEIPTS WHERE SYNC_STATUS=1", sqliteConn)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            UploadReceipt(sqliteConn, dr)
                        End While
                    End Using
                End Using
            End Using
        End Sub

        Private Sub UploadReceipt(sqliteConn As SQLiteConnection, dr As SQLiteDataReader)

            Dim WhoAmI As String = "SqliteModule.UploadReceipt"
            Dim sql As String =
                        "
                        MERGE INTO RECEIPTS r

                        USING
                        (
                        SELECT
                        :UUID UUID
                        FROM dual
                        )x

                        ON
                        (
                        r.UUID=x.UUID
                        )

                        WHEN NOT MATCHED THEN

                        INSERT
                        (
                        UUID,
                        SERNO,
                        PAYMENT_TYPE,
                        TOTAL_DISCOUNT,
                        TOTAL_VAT19,
                        TOTAL_VAT5,
                        TOTAL_VAT3,
                        TOTAL_VAT0,
                        RETURN_AMT,
                        TOTAL_AMT_WITH_DISC,
                        TOTAL_AMT,
                        PAYMENT_AMT,
                        CREATED_ON,
                        CREATED_BY,
                        KIOSKID,
                        UPDATED_AT
                        )

                        VALUES
                        (
                        :UUID,
                        :SERNO,
                        :PAYMENT_TYPE,
                        :TOTAL_DISCOUNT,
                        :TOTAL_VAT19,
                        :TOTAL_VAT5,
                        :TOTAL_VAT3,
                        :TOTAL_VAT0,
                        :RETURN_AMT,
                        :TOTAL_AMT_WITH_DISC,
                        :TOTAL_AMT,
                        :PAYMENT_AMT,
                        :CREATED_ON,
                        :CREATED_BY,
                        :KIOSKID,
                        :UPDATED_AT
                        )
                        "

            Try
                Dim receiptUUID As String = dr("UUID").ToString()

                '=========================================================
                ' UPLOAD RECEIPT
                '=========================================================
                Using cmd As New OracleCommand(sql, conn)
                    cmd.BindByName = True
                    For Each col As String In
                    {
                        "UUID",
                        "PAYMENT_TYPE",
                        "CREATED_BY",
                        "KIOSKID"
                    }
                        cmd.Parameters.Add(col, OracleDbType.Varchar2).Value = dr(col)
                    Next

                    Dim receiptSerno As Integer
                    Using cmdInner As New OracleCommand("SELECT receiptsSeq.NEXTVAL FROM dual", conn)
                        receiptSerno = CInt(cmdInner.ExecuteScalar())
                    End Using

                    cmd.Parameters.Add("SERNO", OracleDbType.Int32).Value = receiptSerno
                    For Each col As String In
                    {
                        "TOTAL_DISCOUNT",
                        "TOTAL_VAT19",
                        "TOTAL_VAT5",
                        "TOTAL_VAT3",
                        "TOTAL_VAT0",
                        "RETURN_AMT",
                        "TOTAL_AMT_WITH_DISC",
                        "TOTAL_AMT",
                        "PAYMENT_AMT"
                    }

                        cmd.Parameters.Add(col, OracleDbType.Decimal).Value = dr(col)
                    Next

                    cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("CREATED_ON"))
                    cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                    ExecuteOracleNonQueryWithRetry(cmd)
                End Using

                '=========================================================
                ' VERIFY THAT THE RECEIPT ACTUALLY EXISTS IN ORACLE
                '=========================================================
                Dim receiptExists As Boolean = False
                Const verifySql As String =
                "
                SELECT COUNT(*)
                FROM RECEIPTS
                WHERE UUID = :UUID
                  AND KIOSKID = :KIOSKID
                "

                Using verifyCmd As New OracleCommand(verifySql, conn)
                    verifyCmd.BindByName = True
                    verifyCmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = receiptUUID
                    verifyCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    receiptExists = Convert.ToInt32(verifyCmd.ExecuteScalar()) > 0
                End Using

                '=========================================================
                ' ONLY MARK LOCAL RECEIPT AS SYNCED IF IT EXISTS REMOTELY
                '=========================================================
                If receiptExists Then
                    MarkReceiptSynced(sqliteConn, receiptUUID)
                Else
                    ' Do NOT mark it as synced.
                    ' It will remain pending and be retried later.
                    CreateExceptionFile(WhoAmI & vbCrLf & "Receipt upload verification failed." & vbCrLf & "UUID=" & receiptUUID, verifySql)
                End If

            Catch ex As Exception
                CreateExceptionFile(WhoAmI + " " + ex.Message, sql)
            End Try
        End Sub

        Private Sub MarkReceiptSynced(sqliteConn As SQLiteConnection, uuid As String)
            Using cmd As New SQLiteCommand("UPDATE RECEIPTS SET SYNC_STATUS=0 WHERE UUID=@UUID", sqliteConn)
                cmd.Parameters.AddWithValue("@UUID", uuid)
                cmd.ExecuteNonQuery()
            End Using
        End Sub
    End Class

    Public Function GetProductID(ByVal serno As Integer) As String
        Const sql As String =
                            "SELECT uuid
                             FROM products
                             WHERE serno = @SERNO
                             AND kioskid = @KIOSKID"

        Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
            sqliteConn.Open()
            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.AddWithValue("@SERNO", serno)
                cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                Dim result = cmd.ExecuteScalar()
                If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                    Return result.ToString()
                End If
            End Using
        End Using
        Return String.Empty
    End Function

    Public Sub ExecuteSQLiteNonQuery(cmd As SQLiteCommand)
        Try
            SyncLock SQLiteWriteLock
                cmd.ExecuteNonQuery()
            End SyncLock
        Catch ex As Exception
            CreateExceptionFile(ex.Message, "")
        End Try

    End Sub

    Public Sub ProcessOfflineSales()

        Const WhoAmI As String = "ProcessOfflineSales"
        Try
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                '=========================================================
                ' STEP 1
                ' RECOVER OLD BATCHES
                '=========================================================
                Dim oldBatchIds As New List(Of String)
                Dim sql As String =
                "
                SELECT DISTINCT BATCHID
                FROM OFFLINE_SALES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NOT NULL
                  AND KIOSKID = @KIOSKID
                "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            If Not dr.IsDBNull(0) Then
                                oldBatchIds.Add(dr("BATCHID").ToString())
                            End If
                        End While
                    End Using
                End Using

                '=========================================================
                ' CHECK EACH OLD BATCH IN ORACLE
                '=========================================================
                For Each oldBatchId As String In oldBatchIds
                    Dim oracleStatus As Integer = -1
                    Const checkBatchSql As String =
                    "
                    SELECT STATUS
                    FROM OFFLINE_SYNC_BATCHES
                    WHERE BATCHID = :BATCHID
                      AND KIOSKID = :KIOSKID
                    "

                    Using cmd As New OracleCommand(checkBatchSql, conn)
                        cmd.BindByName = True
                        cmd.Parameters.Add("BATCHID", OracleDbType.Varchar2).Value = oldBatchId
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId

                        Dim result = cmd.ExecuteScalar()

                        If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                            oracleStatus = Convert.ToInt32(result)
                        End If
                    End Using

                    '-----------------------------------------------------
                    ' Oracle says this batch was already completed
                    '-----------------------------------------------------
                    If oracleStatus = 1 Then
                        sql =
                        "
                        UPDATE OFFLINE_SALES
                           SET SYNC_STATUS = 0
                         WHERE BATCHID = @BATCHID
                           AND KIOSKID = @KIOSKID
                           AND SYNC_STATUS = 1
                        "

                        Using cmd As New SQLiteCommand(sql, sqliteConn)
                            cmd.Parameters.AddWithValue("@BATCHID", oldBatchId)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                            cmd.ExecuteNonQuery()
                        End Using
                    Else
                        '-------------------------------------------------
                        ' Batch does not exist or was not completed.
                        ' Clear BATCHID so it can be retried.
                        '-------------------------------------------------
                        sql =
                        "
                        UPDATE OFFLINE_SALES
                           SET BATCHID = NULL
                         WHERE BATCHID = @BATCHID
                           AND KIOSKID = @KIOSKID
                           AND SYNC_STATUS = 1
                        "

                        Using cmd As New SQLiteCommand(sql, sqliteConn)
                            cmd.Parameters.AddWithValue("@BATCHID", oldBatchId)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                            cmd.ExecuteNonQuery()
                        End Using
                    End If
                Next

                '=========================================================
                ' STEP 2
                ' CHECK IF THERE IS ANYTHING NEW TO PROCESS
                '=========================================================
                sql =
                "
                SELECT COUNT(*)
                FROM OFFLINE_SALES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NULL
                  AND KIOSKID = @KIOSKID
                "

                Dim pending As Integer
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    pending = CInt(cmd.ExecuteScalar())
                End Using

                If pending = 0 Then Exit Sub

                '=========================================================
                ' STEP 3
                ' CREATE NEW BATCH
                '=========================================================
                Dim batchId As String = Guid.NewGuid().ToString("N").ToUpper()
                sql =
                "
                UPDATE OFFLINE_SALES
                   SET BATCHID = @BATCHID
                 WHERE SYNC_STATUS = 1
                   AND BATCHID IS NULL
                   AND KIOSKID = @KIOSKID
                "

                Dim batchRowCount As Integer

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@BATCHID", batchId)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    batchRowCount = cmd.ExecuteNonQuery()
                End Using

                If batchRowCount = 0 Then Exit Sub

                '=========================================================
                ' STEP 4
                ' BUILD PAYLOAD
                '=========================================================
                Dim sb As New System.Text.StringBuilder()
                sql =
                "
                SELECT
                    PRODUCT_UUID,
                    QUANTITY
                FROM OFFLINE_SALES
                WHERE BATCHID = @BATCHID
                  AND KIOSKID = @KIOSKID
                ORDER BY CREATED_ON
                "

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@BATCHID", batchId)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)

                    Using dr = cmd.ExecuteReader()
                        While dr.Read()
                            sb.Append(dr("PRODUCT_UUID").ToString())
                            sb.Append("|")
                            sb.Append(dr("QUANTITY").ToString())
                            sb.AppendLine()
                        End While
                    End Using
                End Using

                If sb.Length = 0 Then Exit Sub

                '=========================================================
                ' STEP 5
                ' SEND BATCH TO ORACLE
                '=========================================================
                'Debug.WriteLine(sb.ToString())

                Using cmd As New OracleCommand("PROCESS_OFFLINE_BATCH", conn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.BindByName = True
                    cmd.Parameters.Add("P_BATCHID", OracleDbType.Varchar2).Value = batchId
                    cmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskId
                    cmd.Parameters.Add("P_MACHINE", OracleDbType.Varchar2).Value = computerName
                    cmd.Parameters.Add("P_ITEMS", OracleDbType.Clob).Value = sb.ToString()
                    cmd.ExecuteNonQuery()
                End Using

                '=========================================================
                ' STEP 6
                ' VERIFY ORACLE BATCH
                '=========================================================
                Dim oracleBatchStatus As Integer = -1
                Const verifySql As String =
                "
                SELECT STATUS
                FROM OFFLINE_SYNC_BATCHES
                WHERE BATCHID = :BATCHID
                  AND KIOSKID = :KIOSKID
                "

                Using verifyCmd As New OracleCommand(verifySql, conn)
                    verifyCmd.BindByName = True
                    verifyCmd.Parameters.Add("BATCHID", OracleDbType.Varchar2).Value = batchId
                    verifyCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId

                    Dim result = verifyCmd.ExecuteScalar()

                    If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                        oracleBatchStatus = Convert.ToInt32(result)
                    End If
                End Using

                '=========================================================
                ' STEP 7
                ' ORACLE DID NOT CONFIRM
                '=========================================================
                If oracleBatchStatus <> 1 Then
                    CreateExceptionFile(
                        WhoAmI &
                        vbCrLf &
                        "Oracle did not confirm successful processing." &
                        vbCrLf &
                        "Batch ID: " & batchId &
                        vbCrLf &
                        "Records: " & batchRowCount.ToString(),
                        verifySql)
                    Exit Sub
                End If

                '=========================================================
                ' STEP 8
                ' MARK LOCAL ROWS AS SYNCHRONIZED
                '=========================================================
                sql =
                "
                UPDATE OFFLINE_SALES
                   SET SYNC_STATUS = 0
                 WHERE BATCHID = @BATCHID
                   AND KIOSKID = @KIOSKID
                   AND SYNC_STATUS = 1
                "

                Dim syncedRows As Integer
                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@BATCHID", batchId)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    syncedRows = cmd.ExecuteNonQuery()
                End Using

                '=========================================================
                ' STEP 9
                ' VERIFY LOCAL COUNT
                '=========================================================
                If syncedRows <> batchRowCount Then
                    CreateExceptionFile(
                        WhoAmI &
                        vbCrLf &
                        "Oracle successfully processed the batch, " &
                        "but the local row count does not match." &
                        vbCrLf & vbCrLf &
                        "Batch ID: " & batchId &
                        vbCrLf &
                        "Expected: " & batchRowCount.ToString() &
                        vbCrLf &
                        "Marked: " & syncedRows.ToString(),
                        "")
                    Exit Sub
                End If
            End Using
        Catch ex As Exception
            CreateExceptionFile(WhoAmI & " " & ex.ToString(), "")
        End Try
    End Sub

    Private Function OracleProductExists(productUUID As String) As Boolean
        Const WhoAmI As String = "OracleProductExists"
        Dim sql As String =
                                "
                                SELECT COUNT(*)
                                FROM PRODUCTS
                                WHERE UUID = :UUID
                                  AND KIOSKID = :KIOSKID
                                "

        Try
            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = productUUID
                cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                Return Convert.ToInt32(cmd.ExecuteScalar()) > 0
            End Using
        Catch ex As Exception
            CreateExceptionFile(WhoAmI & ": " & ex.ToString(), sql)
            Throw
        End Try
    End Function

    Public Sub ProcessInvoiceProductUpdates()

        Const WhoAmI As String = "ProcessInvoiceProductUpdates"

        Try

            Using sqliteConn As New SQLiteConnection(
            "Data Source=kiosk.db;BusyTimeout=10000;")

                sqliteConn.Open()


                '=========================================================
                ' STEP 1
                ' RECOVER OLD BATCHES
                '=========================================================
                Dim oldBatchIds As New List(Of String)

                Dim sql As String =
                "
                SELECT DISTINCT BATCHID
                FROM INVOICE_PRODUCT_UPDATES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NOT NULL
                  AND KIOSKID = @KIOSKID
                "

                Using cmd As New SQLiteCommand(sql, sqliteConn)

                    cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                    Using dr = cmd.ExecuteReader()

                        While dr.Read()

                            If Not dr.IsDBNull(0) Then

                                oldBatchIds.Add(
                                dr("BATCHID").ToString())

                            End If

                        End While

                    End Using

                End Using


                '=========================================================
                ' STEP 2
                ' CHECK OLD BATCHES IN ORACLE
                '=========================================================
                For Each oldBatchId As String In oldBatchIds

                    Dim oracleStatus As Integer = -1

                    Const checkBatchSql As String =
                    "
                    SELECT STATUS
                    FROM OFFLINE_SYNC_BATCHES
                    WHERE BATCHID = :BATCHID
                      AND KIOSKID = :KIOSKID
                    "

                    Using cmd As New OracleCommand(
                    checkBatchSql,
                    conn)

                        cmd.BindByName = True

                        cmd.Parameters.Add(
                        "BATCHID",
                        OracleDbType.Varchar2).Value =
                        oldBatchId

                        cmd.Parameters.Add(
                        "KIOSKID",
                        OracleDbType.Varchar2).Value =
                        kioskId

                        Dim result As Object =
                        cmd.ExecuteScalar()

                        If result IsNot Nothing AndAlso
                       result IsNot DBNull.Value Then

                            oracleStatus =
                            Convert.ToInt32(result)

                        End If

                    End Using


                    '=====================================================
                    ' ORACLE CONFIRMED SUCCESS
                    '=====================================================
                    If oracleStatus = 1 Then

                        sql =
                        "
                        UPDATE INVOICE_PRODUCT_UPDATES
                           SET SYNC_STATUS = 0
                         WHERE BATCHID = @BATCHID
                           AND KIOSKID = @KIOSKID
                           AND SYNC_STATUS = 1
                        "

                        Using cmd As New SQLiteCommand(
                        sql,
                        sqliteConn)

                            cmd.Parameters.AddWithValue(
                            "@BATCHID",
                            oldBatchId)

                            cmd.Parameters.AddWithValue(
                            "@KIOSKID",
                            kioskId)

                            cmd.ExecuteNonQuery()

                        End Using


                    Else

                        '=================================================
                        ' BATCH WAS NOT COMPLETED
                        ' CLEAR BATCHID SO IT CAN BE RETRIED
                        '=================================================
                        sql =
                        "
                        UPDATE INVOICE_PRODUCT_UPDATES
                           SET BATCHID = NULL
                         WHERE BATCHID = @BATCHID
                           AND KIOSKID = @KIOSKID
                           AND SYNC_STATUS = 1
                        "

                        Using cmd As New SQLiteCommand(
                        sql,
                        sqliteConn)

                            cmd.Parameters.AddWithValue(
                            "@BATCHID",
                            oldBatchId)

                            cmd.Parameters.AddWithValue(
                            "@KIOSKID",
                            kioskId)

                            cmd.ExecuteNonQuery()

                        End Using

                    End If

                Next


                '=========================================================
                ' STEP 3
                ' GET PENDING PRODUCT UUIDS
                '=========================================================
                sql =
                "
                SELECT DISTINCT PRODUCT_UUID
                FROM INVOICE_PRODUCT_UPDATES
                WHERE SYNC_STATUS = 1
                  AND BATCHID IS NULL
                  AND KIOSKID = @KIOSKID
                ORDER BY PRODUCT_UUID
                "

                Dim productUUIDs As New List(Of String)

                Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                    cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                    Using dr = cmd.ExecuteReader()

                        While dr.Read()

                            If Not dr.IsDBNull(
                            dr.GetOrdinal("PRODUCT_UUID")) Then

                                Dim productUUID As String =
                                dr("PRODUCT_UUID").ToString()

                                If Not String.IsNullOrWhiteSpace(
                                productUUID) Then

                                    productUUIDs.Add(productUUID)

                                End If

                            End If

                        End While

                    End Using

                End Using


                If productUUIDs.Count = 0 Then Exit Sub


                '=========================================================
                ' STEP 4
                ' RESOLVE PRODUCT DEPENDENCIES
                '=========================================================
                Dim eligibleProducts As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)

                Dim productsToUpload As New HashSet(Of String)(
                StringComparer.OrdinalIgnoreCase)


                For Each productUUID As String In productUUIDs

                    '-----------------------------------------------------
                    ' Product already exists in Oracle.
                    '-----------------------------------------------------
                    If OracleProductExists(productUUID) Then

                        eligibleProducts.Add(productUUID)

                        Continue For

                    End If


                    '-----------------------------------------------------
                    ' Check local SQLite.
                    '-----------------------------------------------------
                    sql =
                    "
                    SELECT COUNT(*)
                    FROM PRODUCTS
                    WHERE UUID = @UUID
                      AND KIOSKID = @KIOSKID
                    "

                    Dim productExistsLocally As Boolean

                    Using cmd As New SQLiteCommand(
                    sql,
                    sqliteConn)

                        cmd.Parameters.AddWithValue(
                        "@UUID",
                        productUUID)

                        cmd.Parameters.AddWithValue(
                        "@KIOSKID",
                        kioskId)

                        productExistsLocally =
                        Convert.ToInt32(
                            cmd.ExecuteScalar()) > 0

                    End Using


                    If Not productExistsLocally Then

                        Debug.WriteLine(
                        WhoAmI &
                        ": Product " &
                        productUUID &
                        " does not exist locally or in Oracle. " &
                        "Leaving update pending.")

                        Continue For

                    End If


                    '-----------------------------------------------------
                    ' Mark local product for upload.
                    '-----------------------------------------------------
                    sql =
                    "
                    UPDATE PRODUCTS
                       SET SYNC_STATUS = 1,
                           UPDATED_AT = @UPDATED_AT
                     WHERE UUID = @UUID
                       AND KIOSKID = @KIOSKID
                    "

                    Using cmd As New SQLiteCommand(
                    sql,
                    sqliteConn)

                        cmd.Parameters.AddWithValue(
                        "@UPDATED_AT",
                        DateTime.Now.ToString(
                            "yyyy-MM-dd HH:mm:ss.fff"))

                        cmd.Parameters.AddWithValue(
                        "@UUID",
                        productUUID)

                        cmd.Parameters.AddWithValue(
                        "@KIOSKID",
                        kioskId)

                        cmd.ExecuteNonQuery()

                    End Using


                    productsToUpload.Add(productUUID)

                Next


                '=========================================================
                ' STEP 5
                ' UPLOAD ALL MISSING PRODUCTS ONCE
                '=========================================================
                If productsToUpload.Count > 0 Then

                    Try

                        Dim sync As New SyncTables()
                        sync.UploadProducts()

                    Catch ex As Exception

                        CreateExceptionFile(
                        WhoAmI &
                        vbCrLf &
                        "Failed uploading missing products." &
                        vbCrLf &
                        ex.ToString(),
                        "")

                    End Try

                End If


                '=========================================================
                ' STEP 6
                ' RECHECK PRODUCTS IN ORACLE
                '=========================================================
                For Each productUUID As String In productUUIDs

                    If OracleProductExists(productUUID) Then

                        eligibleProducts.Add(productUUID)

                    End If

                Next


                '---------------------------------------------------------
                ' Nothing currently eligible.
                ' Leave records pending.
                '---------------------------------------------------------
                If eligibleProducts.Count = 0 Then
                    Exit Sub
                End If


                '=========================================================
                ' STEP 7
                ' CREATE BATCH
                '=========================================================
                Dim batchId As String =
                Guid.NewGuid().ToString("N").ToUpper()


                '=========================================================
                ' STEP 8
                ' ASSIGN BATCH ONLY TO ELIGIBLE PRODUCTS
                '=========================================================
                For Each productUUID As String In eligibleProducts

                    sql =
                    "
                    UPDATE INVOICE_PRODUCT_UPDATES
                       SET BATCHID = @BATCHID
                     WHERE SYNC_STATUS = 1
                       AND BATCHID IS NULL
                       AND KIOSKID = @KIOSKID
                       AND PRODUCT_UUID = @PRODUCT_UUID
                    "

                    Using cmd As New SQLiteCommand(
                    sql,
                    sqliteConn)

                        cmd.Parameters.AddWithValue(
                        "@BATCHID",
                        batchId)

                        cmd.Parameters.AddWithValue(
                        "@KIOSKID",
                        kioskId)

                        cmd.Parameters.AddWithValue(
                        "@PRODUCT_UUID",
                        productUUID)

                        cmd.ExecuteNonQuery()

                    End Using

                Next


                '=========================================================
                ' STEP 9
                ' COUNT EXACT BATCH ROWS
                '=========================================================
                Dim batchRowCount As Integer

                sql =
                "
                SELECT COUNT(*)
                FROM INVOICE_PRODUCT_UPDATES
                WHERE BATCHID = @BATCHID
                  AND KIOSKID = @KIOSKID
                  AND SYNC_STATUS = 1
                "

                Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                    cmd.Parameters.AddWithValue(
                    "@BATCHID",
                    batchId)

                    cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                    batchRowCount =
                    Convert.ToInt32(
                        cmd.ExecuteScalar())

                End Using


                If batchRowCount = 0 Then
                    Exit Sub
                End If


                '=========================================================
                ' STEP 10
                ' BUILD PAYLOAD
                '=========================================================
                Dim sb As New System.Text.StringBuilder()

                sql =
                "
                SELECT
                    PRODUCT_UUID,
                    DESCRIPTION,
                    BUY_AMT_NO_VAT,
                    SELL_AMT,
                    QUANTITY,
                    PROFIT_PERCENT
                FROM INVOICE_PRODUCT_UPDATES
                WHERE BATCHID = @BATCHID
                  AND KIOSKID = @KIOSKID
                  AND SYNC_STATUS = 1
                ORDER BY CREATED_ON
                "

                Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                    cmd.Parameters.AddWithValue(
                    "@BATCHID",
                    batchId)

                    cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                    Using dr = cmd.ExecuteReader()

                        While dr.Read()

                            sb.Append(
                            dr("PRODUCT_UUID").ToString())
                            sb.Append("|")

                            sb.Append(
                            dr("DESCRIPTION").ToString())
                            sb.Append("|")

                            sb.Append(
                            Convert.ToDouble(
                                dr("BUY_AMT_NO_VAT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                            sb.Append("|")

                            sb.Append(
                            Convert.ToDouble(
                                dr("SELL_AMT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                            sb.Append("|")

                            sb.Append(
                            Convert.ToDouble(
                                dr("QUANTITY")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))
                            sb.Append("|")

                            sb.Append(
                            Convert.ToDouble(
                                dr("PROFIT_PERCENT")).
                            ToString(
                                Globalization.CultureInfo.InvariantCulture))

                            sb.AppendLine()

                        End While

                    End Using

                End Using


                If sb.Length = 0 Then
                    Exit Sub
                End If


                '=========================================================
                ' STEP 11
                ' SEND BATCH TO ORACLE
                '=========================================================
                Using cmd As New OracleCommand(
                "PROCESS_INVOICE_PRODUCT_BATCH",
                conn)

                    cmd.CommandType =
                    CommandType.StoredProcedure

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "P_BATCHID",
                    OracleDbType.Varchar2).Value =
                    batchId

                    cmd.Parameters.Add(
                    "P_KIOSKID",
                    OracleDbType.Varchar2).Value =
                    kioskId

                    cmd.Parameters.Add(
                    "P_MACHINE",
                    OracleDbType.Varchar2).Value =
                    computerName

                    cmd.Parameters.Add(
                    "P_ITEMS",
                    OracleDbType.Clob).Value =
                    sb.ToString()

                    cmd.ExecuteNonQuery()

                End Using


                '=========================================================
                ' STEP 12
                ' VERIFY ORACLE BATCH STATUS
                '=========================================================
                Dim oracleBatchStatus As Integer = -1

                Const verifySql As String =
                "
                SELECT STATUS
                FROM OFFLINE_SYNC_BATCHES
                WHERE BATCHID = :BATCHID
                  AND KIOSKID = :KIOSKID
                "

                Using cmd As New OracleCommand(
                verifySql,
                conn)

                    cmd.BindByName = True

                    cmd.Parameters.Add(
                    "BATCHID",
                    OracleDbType.Varchar2).Value =
                    batchId

                    cmd.Parameters.Add(
                    "KIOSKID",
                    OracleDbType.Varchar2).Value =
                    kioskId

                    Dim result As Object =
                    cmd.ExecuteScalar()

                    If result IsNot Nothing AndAlso
                   result IsNot DBNull.Value Then

                        oracleBatchStatus =
                        Convert.ToInt32(result)

                    End If

                End Using


                '=========================================================
                ' STEP 13
                ' ORACLE DID NOT CONFIRM SUCCESS
                '=========================================================
                If oracleBatchStatus <> 1 Then

                    CreateExceptionFile(
                    WhoAmI &
                    vbCrLf &
                    "Oracle did not confirm successful processing." &
                    vbCrLf &
                    "Batch ID: " & batchId &
                    vbCrLf &
                    "Records: " & batchRowCount.ToString(),
                    verifySql)

                    Exit Sub

                End If


                '=========================================================
                ' STEP 14
                ' MARK LOCAL RECORDS SYNCHRONIZED
                '=========================================================
                sql =
                "
                UPDATE INVOICE_PRODUCT_UPDATES
                   SET SYNC_STATUS = 0
                 WHERE BATCHID = @BATCHID
                   AND KIOSKID = @KIOSKID
                   AND SYNC_STATUS = 1
                "

                Dim syncedRows As Integer

                Using cmd As New SQLiteCommand(
                sql,
                sqliteConn)

                    cmd.Parameters.AddWithValue(
                    "@BATCHID",
                    batchId)

                    cmd.Parameters.AddWithValue(
                    "@KIOSKID",
                    kioskId)

                    syncedRows =
                    cmd.ExecuteNonQuery()

                End Using


                '=========================================================
                ' STEP 15
                ' VERIFY LOCAL ROW COUNT
                '=========================================================
                If syncedRows <> batchRowCount Then

                    CreateExceptionFile(
                    WhoAmI &
                    vbCrLf &
                    "Oracle successfully processed the batch, " &
                    "but the local row count does not match." &
                    vbCrLf &
                    "Batch ID: " & batchId &
                    vbCrLf &
                    "Expected: " & batchRowCount.ToString() &
                    vbCrLf &
                    "Marked: " & syncedRows.ToString(),
                    "")

                End If

            End Using


        Catch ex As Exception

            CreateExceptionFile(
            WhoAmI & " " & ex.ToString(),
            "")

        End Try

    End Sub

    Private Function IsTransientOracleError(ex As OracleException) As Boolean

        Select Case ex.Number

            Case 12537,
             12541,
             12543,
             12545,
             12570,
             12571,
             3113,
             3114,
             3135
                Return True
            Case Else
                Return False
        End Select
    End Function

    Private Function ExecuteOracleNonQueryWithRetry(cmd As OracleCommand) As Integer
        Const WhoAmI As String = "ExecuteOracleNonQueryWithRetry"
        For attempt As Integer = 1 To 2
            Try
                Return cmd.ExecuteNonQuery()
            Catch ex As OracleException

                If Not IsTransientOracleError(ex) Then
                    Throw
                End If

                CreateExceptionFile(
                WhoAmI &
                vbCrLf &
                "Attempt=" & attempt &
                vbCrLf &
                ex.Message,
                cmd.CommandText)

                If attempt = 2 Then
                    Throw
                End If

                If Not IsOracleReachable(dbHostName, 1521, 500) Then
                    Throw
                End If

                If Not ReconnectOracle() Then
                    Throw
                End If

                cmd.Connection = conn

                Threading.Thread.Sleep(1000)
            End Try
        Next
        Throw New Exception("ExecuteOracleNonQueryWithRetry failed.")
    End Function

    Private Function ExecuteOracleReader(cmd As OracleCommand) As OracleDataReader
        Const WhoAmI As String = "ExecuteOracleReader"

        For attempt As Integer = 1 To 2
            'Dim attemptTimer As Stopwatch = Stopwatch.StartNew()

            Try
                'Dim executeTimer As Stopwatch = Stopwatch.StartNew()
                Dim reader As OracleDataReader = cmd.ExecuteReader()
                'executeTimer.Stop()
                'attemptTimer.Stop()

                'Debug.WriteLine(
                '$"Oracle ExecuteReader attempt {attempt}: " &
                '$"execute={executeTimer.Elapsed.TotalSeconds:F3}s; " &
                '$"attempt total={attemptTimer.Elapsed.TotalSeconds:F3}s"
                ' )

                Return reader

            Catch ex As OracleException
                '    attemptTimer.Stop()

                '    Debug.WriteLine(
                '    $"Oracle ExecuteReader attempt {attempt} failed after " &
                '    $"{attemptTimer.Elapsed.TotalSeconds:F3}s; " &
                '    $"Oracle error={ex.Number}"
                ')

                Select Case ex.Number
                    Case 12570, 12571, 3113, 3114, 3135
                        CreateExceptionFile(
                        WhoAmI &
                        vbCrLf &
                        "Attempt=" & attempt &
                        vbCrLf &
                        ex.Message,
                        cmd.CommandText)

                        If attempt = 2 Then Throw

                        Dim reachabilityTimer As Stopwatch = Stopwatch.StartNew()
                        Dim reachable As Boolean =
                        IsOracleReachable(dbHostName, 1521, 500)
                        reachabilityTimer.Stop()

                        Debug.WriteLine(
                        $"Oracle reachability check: " &
                        $"{reachabilityTimer.Elapsed.TotalSeconds:F3}s; " &
                        $"reachable={reachable}"
                    )

                        If Not reachable Then Throw

                        Dim reconnectTimer As Stopwatch = Stopwatch.StartNew()
                        Dim reconnected As Boolean = ReconnectOracle()
                        reconnectTimer.Stop()

                        Debug.WriteLine(
                        $"Oracle reconnect: " &
                        $"{reconnectTimer.Elapsed.TotalSeconds:F3}s; " &
                        $"success={reconnected}"
                    )

                        If Not reconnected Then Throw

                        cmd.Connection = conn

                        Debug.WriteLine("Oracle retry delay: 1.000s")
                        Threading.Thread.Sleep(1000)

                    Case Else
                        Throw
                End Select
            End Try
        Next

        Throw New Exception("ExecuteOracleReader failed.")
    End Function


    Private Function ExecuteOracleReaderBK(cmd As OracleCommand) As OracleDataReader
        Const WhoAmI As String = "ExecuteOracleReader"
        For attempt As Integer = 1 To 2
            Try
                Return cmd.ExecuteReader()
            Catch ex As OracleException
                Select Case ex.Number
                    Case 12570, 12571, 3113, 3114, 3135
                        CreateExceptionFile(
                            WhoAmI &
                            vbCrLf &
                            "Attempt=" & attempt &
                            vbCrLf &
                            ex.Message,
                            cmd.CommandText)

                        If attempt = 2 Then Throw

                        If Not IsOracleReachable(dbHostName, 1521, 500) Then
                            Throw
                        End If

                        If Not ReconnectOracle() Then
                            Throw
                        End If

                        cmd.Connection = conn
                        Threading.Thread.Sleep(1000)
                    Case Else
                        Throw
                End Select
            End Try
        Next
        Throw New Exception("ExecuteOracleReader failed.")
    End Function

    Public Sub SyncProductsByUUIDs(productUUIDs As List(Of String))

        Const WhoAmI As String = "SyncProductsByUUID"

        If productUUIDs Is Nothing OrElse productUUIDs.Count = 0 Then Exit Sub

        Try

            '------------------------------------------------------
            ' Remove empty / duplicate UUIDs
            '------------------------------------------------------

            Dim uuids As List(Of String) =
            productUUIDs.
            Where(Function(x) Not String.IsNullOrWhiteSpace(x)).
            Distinct(StringComparer.OrdinalIgnoreCase).
            ToList()

            If uuids.Count = 0 Then Exit Sub


            '------------------------------------------------------
            ' Build Oracle IN clause
            '------------------------------------------------------

            Dim parameterNames As New List(Of String)

            For i As Integer = 0 To uuids.Count - 1
                parameterNames.Add(":UUID" & i.ToString())
            Next


            Dim sql As String =
            "
            SELECT
                UUID,
                DESCRIPTION,
                BUY_AMT_NO_VAT,
                SELL_AMT,
                VATTYPE_ID,
                OFFER,
                OFFER_TYPE,
                OFFER_X,
                OFFER_Y,
                OFFER_DISC,
                OFFER_AT,
                ISBOX,
                BOX_QNT,
                OFFERFROMDATE,
                OFFERTODATE,
                AVAIL_QUANTITY,
                KIOSKID,
                UPDATED_AT
            FROM PRODUCTS
            WHERE UUID IN (" & String.Join(",", parameterNames) & ")
              AND KIOSKID = :KIOSKID
            "


            '------------------------------------------------------
            ' Oracle
            '------------------------------------------------------

            Using oraCmd As New OracleCommand(sql, conn)

                oraCmd.BindByName = True

                For i As Integer = 0 To uuids.Count - 1

                    oraCmd.Parameters.Add(
                    "UUID" & i.ToString(),
                    OracleDbType.Varchar2
                ).Value = uuids(i)

                Next

                oraCmd.Parameters.Add(
                "KIOSKID",
                OracleDbType.Varchar2
            ).Value = kioskId


                Using dr As OracleDataReader = ExecuteOracleReader(oraCmd)

                    '--------------------------------------------------
                    ' SQLite
                    '--------------------------------------------------

                    Using sqliteConn As New SQLiteConnection(
                    "Data Source=kiosk.db;BusyTimeout=10000;"
                )

                        sqliteConn.Open()

                        Using tr = sqliteConn.BeginTransaction()

                            Dim sqliteSql As String =
                            "
                            INSERT INTO PRODUCTS
                            (
                                UUID,
                                DESCRIPTION,
                                BUY_AMT_NO_VAT,
                                SELL_AMT,
                                VATTYPE_ID,
                                OFFER,
                                OFFER_TYPE,
                                OFFER_X,
                                OFFER_Y,
                                OFFER_DISC,
                                OFFER_AT,
                                ISBOX,
                                BOX_QNT,
                                OFFERFROMDATE,
                                OFFERTODATE,
                                AVAIL_QUANTITY,
                                KIOSKID,
                                UPDATED_AT,
                                SYNC_STATUS
                            )
                            VALUES
                            (
                                @UUID,
                                @DESCRIPTION,
                                @BUY_AMT_NO_VAT,
                                @SELL_AMT,
                                @VATTYPE_ID,
                                @OFFER,
                                @OFFER_TYPE,
                                @OFFER_X,
                                @OFFER_Y,
                                @OFFER_DISC,
                                @OFFER_AT,
                                @ISBOX,
                                @BOX_QNT,
                                @OFFERFROMDATE,
                                @OFFERTODATE,
                                @AVAIL_QUANTITY,
                                @KIOSKID,
                                @UPDATED_AT,
                                0
                            )
                            ON CONFLICT(UUID)
                            DO UPDATE SET
                                DESCRIPTION      = excluded.DESCRIPTION,
                                BUY_AMT_NO_VAT   = excluded.BUY_AMT_NO_VAT,
                                SELL_AMT         = excluded.SELL_AMT,
                                VATTYPE_ID       = excluded.VATTYPE_ID,
                                OFFER            = excluded.OFFER,
                                OFFER_TYPE       = excluded.OFFER_TYPE,
                                OFFER_X          = excluded.OFFER_X,
                                OFFER_Y          = excluded.OFFER_Y,
                                OFFER_DISC       = excluded.OFFER_DISC,
                                OFFER_AT         = excluded.OFFER_AT,
                                ISBOX             = excluded.ISBOX,
                                BOX_QNT           = excluded.BOX_QNT,
                                OFFERFROMDATE     = excluded.OFFERFROMDATE,
                                OFFERTODATE       = excluded.OFFERTODATE,
                                AVAIL_QUANTITY    = excluded.AVAIL_QUANTITY,
                                KIOSKID           = excluded.KIOSKID,
                                UPDATED_AT        = excluded.UPDATED_AT
                            "


                            Using sqliteCmd As New SQLiteCommand(
                            sqliteSql,
                            sqliteConn,
                            tr
                        )

                                '--------------------------------------------------
                                ' Prepare parameters once
                                '--------------------------------------------------

                                sqliteCmd.Parameters.Add("@UUID", DbType.String)
                                sqliteCmd.Parameters.Add("@DESCRIPTION", DbType.String)
                                sqliteCmd.Parameters.Add("@BUY_AMT_NO_VAT", DbType.Double)
                                sqliteCmd.Parameters.Add("@SELL_AMT", DbType.Double)
                                sqliteCmd.Parameters.Add("@VATTYPE_ID", DbType.String)
                                sqliteCmd.Parameters.Add("@OFFER", DbType.Int32)
                                sqliteCmd.Parameters.Add("@OFFER_TYPE", DbType.Int32)
                                sqliteCmd.Parameters.Add("@OFFER_X", DbType.Int32)
                                sqliteCmd.Parameters.Add("@OFFER_Y", DbType.Int32)
                                sqliteCmd.Parameters.Add("@OFFER_DISC", DbType.Double)
                                sqliteCmd.Parameters.Add("@OFFER_AT", DbType.Int32)
                                sqliteCmd.Parameters.Add("@ISBOX", DbType.Int32)
                                sqliteCmd.Parameters.Add("@BOX_QNT", DbType.Int32)
                                sqliteCmd.Parameters.Add("@OFFERFROMDATE", DbType.String)
                                sqliteCmd.Parameters.Add("@OFFERTODATE", DbType.String)
                                sqliteCmd.Parameters.Add("@AVAIL_QUANTITY", DbType.Int32)
                                sqliteCmd.Parameters.Add("@KIOSKID", DbType.String)
                                sqliteCmd.Parameters.Add("@UPDATED_AT", DbType.String)


                                '--------------------------------------------------
                                ' Read all Oracle products
                                '--------------------------------------------------

                                While dr.Read()

                                    sqliteCmd.Parameters("@UUID").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("UUID")),
                                        DBNull.Value,
                                        dr("UUID")
                                    )

                                    sqliteCmd.Parameters("@DESCRIPTION").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("DESCRIPTION")),
                                        DBNull.Value,
                                        dr("DESCRIPTION")
                                    )

                                    sqliteCmd.Parameters("@BUY_AMT_NO_VAT").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("BUY_AMT_NO_VAT")),
                                        DBNull.Value,
                                        dr("BUY_AMT_NO_VAT")
                                    )

                                    sqliteCmd.Parameters("@SELL_AMT").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("SELL_AMT")),
                                        DBNull.Value,
                                        dr("SELL_AMT")
                                    )

                                    sqliteCmd.Parameters("@VATTYPE_ID").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("VATTYPE_ID")),
                                        DBNull.Value,
                                        dr("VATTYPE_ID")
                                    )

                                    sqliteCmd.Parameters("@OFFER").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFER")),
                                        DBNull.Value,
                                        dr("OFFER")
                                    )

                                    sqliteCmd.Parameters("@OFFER_TYPE").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFER_TYPE")),
                                        DBNull.Value,
                                        dr("OFFER_TYPE")
                                    )

                                    sqliteCmd.Parameters("@OFFER_X").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFER_X")),
                                        DBNull.Value,
                                        dr("OFFER_X")
                                    )

                                    sqliteCmd.Parameters("@OFFER_Y").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFER_Y")),
                                        DBNull.Value,
                                        dr("OFFER_Y")
                                    )

                                    sqliteCmd.Parameters("@OFFER_DISC").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFER_DISC")),
                                        DBNull.Value,
                                        dr("OFFER_DISC")
                                    )

                                    sqliteCmd.Parameters("@OFFER_AT").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFER_AT")),
                                        DBNull.Value,
                                        dr("OFFER_AT")
                                    )

                                    sqliteCmd.Parameters("@ISBOX").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("ISBOX")),
                                        DBNull.Value,
                                        dr("ISBOX")
                                    )

                                    sqliteCmd.Parameters("@BOX_QNT").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("BOX_QNT")),
                                        DBNull.Value,
                                        dr("BOX_QNT")
                                    )

                                    sqliteCmd.Parameters("@OFFERFROMDATE").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFERFROMDATE")),
                                        DBNull.Value,
                                        dr("OFFERFROMDATE").ToString()
                                    )

                                    sqliteCmd.Parameters("@OFFERTODATE").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("OFFERTODATE")),
                                        DBNull.Value,
                                        dr("OFFERTODATE").ToString()
                                    )

                                    sqliteCmd.Parameters("@AVAIL_QUANTITY").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("AVAIL_QUANTITY")),
                                        DBNull.Value,
                                        dr("AVAIL_QUANTITY")
                                    )

                                    sqliteCmd.Parameters("@KIOSKID").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("KIOSKID")),
                                        DBNull.Value,
                                        dr("KIOSKID")
                                    )

                                    sqliteCmd.Parameters("@UPDATED_AT").Value =
                                    If(
                                        dr.IsDBNull(dr.GetOrdinal("UPDATED_AT")),
                                        DBNull.Value,
                                        dr("UPDATED_AT").ToString()
                                    )


                                    '--------------------------------------------------
                                    ' Upsert
                                    '--------------------------------------------------

                                    sqliteCmd.ExecuteNonQuery()

                                End While

                            End Using

                            tr.Commit()

                        End Using

                    End Using

                End Using

            End Using

        Catch ex As Exception

            CreateExceptionFile(
            WhoAmI &
            vbCrLf &
            "PRODUCT_UUID COUNT=" &
            If(productUUIDs Is Nothing, 0, productUUIDs.Count).ToString() &
            vbCrLf &
            ex.ToString(),
            ""
        )

            Throw

        End Try

    End Sub



    Public Sub SyncProductByUUID(productUUID As String)

        Const WhoAmI As String = "SyncProductByUUID"

        If String.IsNullOrWhiteSpace(productUUID) Then Exit Sub

        Dim sql As String =
                            "
                        SELECT
                            UUID,
                            DESCRIPTION,
                            BUY_AMT_NO_VAT,
                            SELL_AMT,
                            VATTYPE_ID,
                            OFFER,
                            OFFER_TYPE,
                            OFFER_X,
                            OFFER_Y,
                            OFFER_DISC,
                            OFFER_AT,
                            ISBOX,
                            BOX_QNT,
                            OFFERFROMDATE,
                            OFFERTODATE,
                            AVAIL_QUANTITY,
                            KIOSKID,
                            UPDATED_AT
                        FROM PRODUCTS
                        WHERE UUID = :UUID
                          AND KIOSKID = :KIOSKID
                        "

        Try
            Using oraCmd As New OracleCommand(sql, conn)

                oraCmd.BindByName = True
                oraCmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = productUUID
                oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId

                Using dr As OracleDataReader = ExecuteOracleReader(oraCmd)
                    If Not dr.Read() Then
                        Exit Sub
                    End If

                    Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                        sqliteConn.Open()

                        Dim sqliteSql As String =
                            "
                        INSERT INTO PRODUCTS
                        (
                            UUID,
                            DESCRIPTION,
                            BUY_AMT_NO_VAT,
                            SELL_AMT,
                            VATTYPE_ID,
                            OFFER,
                            OFFER_TYPE,
                            OFFER_X,
                            OFFER_Y,
                            OFFER_DISC,
                            OFFER_AT,
                            ISBOX,
                            BOX_QNT,
                            OFFERFROMDATE,
                            OFFERTODATE,
                            AVAIL_QUANTITY,
                            KIOSKID,
                            UPDATED_AT,
                            SYNC_STATUS
                        )
                        VALUES
                        (
                            @UUID,
                            @DESCRIPTION,
                            @BUY_AMT_NO_VAT,
                            @SELL_AMT,
                            @VATTYPE_ID,
                            @OFFER,
                            @OFFER_TYPE,
                            @OFFER_X,
                            @OFFER_Y,
                            @OFFER_DISC,
                            @OFFER_AT,
                            @ISBOX,
                            @BOX_QNT,
                            @OFFERFROMDATE,
                            @OFFERTODATE,
                            @AVAIL_QUANTITY,
                            @KIOSKID,
                            @UPDATED_AT,
                            0
                        )
                        ON CONFLICT(UUID)
                        DO UPDATE SET
                            DESCRIPTION      = excluded.DESCRIPTION,
                            BUY_AMT_NO_VAT   = excluded.BUY_AMT_NO_VAT,
                            SELL_AMT         = excluded.SELL_AMT,
                            VATTYPE_ID       = excluded.VATTYPE_ID,
                            OFFER            = excluded.OFFER,
                            OFFER_TYPE       = excluded.OFFER_TYPE,
                            OFFER_X          = excluded.OFFER_X,
                            OFFER_Y          = excluded.OFFER_Y,
                            OFFER_DISC       = excluded.OFFER_DISC,
                            OFFER_AT         = excluded.OFFER_AT,
                            ISBOX            = excluded.ISBOX,
                            BOX_QNT          = excluded.BOX_QNT,
                            OFFERFROMDATE    = excluded.OFFERFROMDATE,
                            OFFERTODATE      = excluded.OFFERTODATE,
                            AVAIL_QUANTITY   = excluded.AVAIL_QUANTITY,
                            KIOSKID          = excluded.KIOSKID,
                            UPDATED_AT       = excluded.UPDATED_AT
                        "

                        Using sqliteCmd As New SQLiteCommand(sqliteSql, sqliteConn)
                            sqliteCmd.Parameters.Add("@UUID", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("UUID")), DBNull.Value, dr("UUID"))
                            sqliteCmd.Parameters.Add("@DESCRIPTION", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("DESCRIPTION")), DBNull.Value, dr("DESCRIPTION"))
                            sqliteCmd.Parameters.Add("@BUY_AMT_NO_VAT", DbType.Double).Value = If(dr.IsDBNull(dr.GetOrdinal("BUY_AMT_NO_VAT")), DBNull.Value, dr("BUY_AMT_NO_VAT"))
                            sqliteCmd.Parameters.Add("@SELL_AMT", DbType.Double).Value = If(dr.IsDBNull(dr.GetOrdinal("SELL_AMT")), DBNull.Value, dr("SELL_AMT"))
                            sqliteCmd.Parameters.Add("@VATTYPE_ID", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("VATTYPE_ID")), DBNull.Value, dr("VATTYPE_ID"))
                            sqliteCmd.Parameters.Add("@OFFER", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFER")), DBNull.Value, dr("OFFER"))
                            sqliteCmd.Parameters.Add("@OFFER_TYPE", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFER_TYPE")), DBNull.Value, dr("OFFER_TYPE"))
                            sqliteCmd.Parameters.Add("@OFFER_X", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFER_X")), DBNull.Value, dr("OFFER_X"))
                            sqliteCmd.Parameters.Add("@OFFER_Y", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFER_Y")), DBNull.Value, dr("OFFER_Y"))
                            sqliteCmd.Parameters.Add("@OFFER_DISC", DbType.Double).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFER_DISC")), DBNull.Value, dr("OFFER_DISC"))
                            sqliteCmd.Parameters.Add("@OFFER_AT", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFER_AT")), DBNull.Value, dr("OFFER_AT"))
                            sqliteCmd.Parameters.Add("@ISBOX", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("ISBOX")), DBNull.Value, dr("ISBOX"))
                            sqliteCmd.Parameters.Add("@BOX_QNT", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("BOX_QNT")), DBNull.Value, dr("BOX_QNT"))
                            sqliteCmd.Parameters.Add("@OFFERFROMDATE", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFERFROMDATE")), DBNull.Value, dr("OFFERFROMDATE").ToString())
                            sqliteCmd.Parameters.Add("@OFFERTODATE", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("OFFERTODATE")), DBNull.Value, dr("OFFERTODATE").ToString())
                            sqliteCmd.Parameters.Add("@AVAIL_QUANTITY", DbType.Int32).Value = If(dr.IsDBNull(dr.GetOrdinal("AVAIL_QUANTITY")), DBNull.Value, dr("AVAIL_QUANTITY"))
                            sqliteCmd.Parameters.Add("@KIOSKID", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("KIOSKID")), DBNull.Value, dr("KIOSKID"))
                            sqliteCmd.Parameters.Add("@UPDATED_AT", DbType.String).Value = If(dr.IsDBNull(dr.GetOrdinal("UPDATED_AT")), DBNull.Value, dr("UPDATED_AT").ToString())
                            sqliteCmd.ExecuteNonQuery()
                        End Using
                    End Using
                End Using
            End Using
        Catch ex As Exception
            CreateExceptionFile(WhoAmI & vbCrLf & "PRODUCT_UUID=" & productUUID & vbCrLf & ex.ToString(), sql)
            Throw
        End Try
    End Sub

    Public Sub UploadInvoiceDetDeletions()

        Const WhoAmI As String = "UploadInvoiceDetDeletions"

        Dim sql As String =
                            "
                        SELECT
                            DETAIL_UUID,
                            INV_UUID,
                            KIOSKID,
                            MACHINE
                        FROM INVOICES_DET_DELETIONS
                        WHERE SYNC_STATUS = 1
                        AND KIOSKID = @KIOSKID
                        "

        Try

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Using cmd As New SQLiteCommand(sql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    Using dr = cmd.ExecuteReader()
                        While dr.Read()

                            Dim detailUUID As String = dr("DETAIL_UUID").ToString()
                            Dim invoiceUUID As String = dr("INV_UUID").ToString()
                            Dim machine As String = dr("MACHINE").ToString()

                            Using oraCmd As New OracleCommand("PROCESS_INVOICE_DET_DELETION", conn)
                                oraCmd.CommandType = CommandType.StoredProcedure
                                oraCmd.BindByName = True

                                oraCmd.Parameters.Add("P_DETAIL_UUID", OracleDbType.Varchar2).Value = detailUUID
                                oraCmd.Parameters.Add("P_INV_UUID", OracleDbType.Varchar2).Value = invoiceUUID
                                oraCmd.Parameters.Add("P_KIOSKID", OracleDbType.Varchar2).Value = kioskId
                                oraCmd.Parameters.Add("P_MACHINE", OracleDbType.Varchar2).Value = machine
                                ExecuteOracleNonQueryWithRetry(oraCmd)
                            End Using

                            MarkInvoiceDetDeletionSynced(sqliteConn, detailUUID)
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            CreateExceptionFile(WhoAmI & " " & ex.Message, sql)
        End Try
    End Sub

    Private Sub MarkInvoiceDetDeletionSynced(ByVal sqliteConn As SQLiteConnection, ByVal detailUUID As String)

        Const WhoAmI As String = "MarkInvoiceDetDeletionSynced"

        Dim sql As String =
                            "
                        UPDATE INVOICES_DET_DELETIONS
                           SET SYNC_STATUS = 0
                         WHERE DETAIL_UUID = @DETAIL_UUID
                           AND KIOSKID = @KIOSKID
                        "

        Try

            Using cmd As New SQLiteCommand(sql, sqliteConn)
                cmd.Parameters.Add("@DETAIL_UUID", DbType.String).Value = detailUUID
                cmd.Parameters.Add("@KIOSKID", DbType.String).Value = kioskId

                SyncLock SQLiteWriteLock
                    cmd.ExecuteNonQuery()
                End SyncLock
            End Using
        Catch ex As Exception
            CreateExceptionFile(WhoAmI & vbCrLf & ex.ToString(), sql)
            Throw
        End Try
    End Sub

    Public Sub RetryUploadReceipt(receiptUUID As String)

        Const WhoAmI As String = "SqliteModule.RetryUploadReceipt"

        If String.IsNullOrWhiteSpace(receiptUUID) Then Exit Sub

        Const selectSql As String =
                                    "
                                SELECT *
                                FROM RECEIPTS
                                WHERE UUID = @UUID
                                "

        Const uploadSql As String =
            "
        MERGE INTO RECEIPTS r

        USING
        (
        SELECT
        :UUID UUID
        FROM dual
        )x

        ON
        (
        r.UUID=x.UUID
        )

        WHEN NOT MATCHED THEN

        INSERT
        (
        UUID,
        SERNO,
        PAYMENT_TYPE,
        TOTAL_DISCOUNT,
        TOTAL_VAT19,
        TOTAL_VAT5,
        TOTAL_VAT3,
        TOTAL_VAT0,
        RETURN_AMT,
        TOTAL_AMT_WITH_DISC,
        TOTAL_AMT,
        PAYMENT_AMT,
        CREATED_ON,
        CREATED_BY,
        KIOSKID,
        UPDATED_AT
        )

        VALUES
        (
        :UUID,
        :SERNO,
        :PAYMENT_TYPE,
        :TOTAL_DISCOUNT,
        :TOTAL_VAT19,
        :TOTAL_VAT5,
        :TOTAL_VAT3,
        :TOTAL_VAT0,
        :RETURN_AMT,
        :TOTAL_AMT_WITH_DISC,
        :TOTAL_AMT,
        :PAYMENT_AMT,
        :CREATED_ON,
        :CREATED_BY,
        :KIOSKID,
        :UPDATED_AT
        )
        "

        Try
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()
                Using sqliteCmd As New SQLiteCommand(selectSql, sqliteConn)
                    sqliteCmd.Parameters.AddWithValue("@UUID", receiptUUID)

                    Using dr As SQLiteDataReader = sqliteCmd.ExecuteReader()
                        If Not dr.Read() Then

                            MessageBox.Show(
        WhoAmI &
        vbCrLf &
        "Receipt not found locally." &
        vbCrLf &
        "UUID=" & receiptUUID,
        WhoAmI,
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning)

                            Exit Sub

                        End If


                        '=================================================
                        ' UPLOAD RECEIPT
                        '=================================================
                        Using cmd As New OracleCommand(uploadSql, conn)
                            cmd.BindByName = True


                            For Each col As String In
                            {
                                "UUID",
                                "PAYMENT_TYPE",
                                "CREATED_BY",
                                "KIOSKID"
                            }

                                cmd.Parameters.Add(
                                    col,
                                    OracleDbType.Varchar2).Value =
                                    dr(col)

                            Next


                            Dim receiptSerno As Integer

                            Using cmdInner As New OracleCommand(
                                "SELECT receiptsSeq.NEXTVAL FROM dual",
                                conn)

                                receiptSerno =
                                    CInt(cmdInner.ExecuteScalar())

                            End Using


                            cmd.Parameters.Add(
                                "SERNO",
                                OracleDbType.Int32).Value =
                                receiptSerno


                            For Each col As String In
                            {
                                "TOTAL_DISCOUNT",
                                "TOTAL_VAT19",
                                "TOTAL_VAT5",
                                "TOTAL_VAT3",
                                "TOTAL_VAT0",
                                "RETURN_AMT",
                                "TOTAL_AMT_WITH_DISC",
                                "TOTAL_AMT",
                                "PAYMENT_AMT"
                            }

                                cmd.Parameters.Add(
                                    col,
                                    OracleDbType.Decimal).Value =
                                    dr(col)

                            Next


                            cmd.Parameters.Add("CREATED_ON", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("CREATED_ON"))
                            cmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = Convert.ToDateTime(dr("UPDATED_AT"))
                            ExecuteOracleNonQueryWithRetry(cmd)
                        End Using
                    End Using
                End Using
            End Using
            MessageBox.Show("RECEIPTS sync completed", "RECEIPTS Sync", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show(
        WhoAmI &
        vbCrLf &
        "UUID=" & receiptUUID &
        vbCrLf &
        ex.ToString(),
        WhoAmI,
        MessageBoxButtons.OK,
        MessageBoxIcon.Error)
        End Try
    End Sub

    Public Sub RetryUploadReceiptDet(detailUUID As String)

        Const WhoAmI As String = "SqliteModule.RetryUploadReceiptDet"

        If String.IsNullOrWhiteSpace(detailUUID) Then Exit Sub

        Const selectSql As String =
            "
        SELECT *
        FROM RECEIPTS_DET
        WHERE UUID = @UUID
        "

        Const uploadSql As String =
            "
        INSERT INTO RECEIPTS_DET
        (
            UUID,
            QUANTITY,
            CREATED_ON,
            AMOUNT,
            VAT,
            RECEIPT_UUID,
            PRODUCT_UUID,
            KIOSKID,
            UPDATED_AT
        )
        VALUES
        (
            :UUID,
            :QUANTITY,
            :CREATED_ON,
            :AMOUNT,
            :VAT,
            :RECEIPT_UUID,
            :PRODUCT_UUID,
            :KIOSKID,
            :UPDATED_AT
        )
        "

        Try

            Using sqliteConn As New SQLiteConnection(
                "Data Source=kiosk.db;BusyTimeout=10000;")

                sqliteConn.Open()

                Using sqliteCmd As New SQLiteCommand(
                    selectSql,
                    sqliteConn)

                    sqliteCmd.Parameters.AddWithValue(
                        "@UUID",
                        detailUUID)

                    Using dr As SQLiteDataReader =
                        sqliteCmd.ExecuteReader()

                        If Not dr.Read() Then

                            MessageBox.Show(
                                WhoAmI &
                                vbCrLf &
                                "Receipt detail not found locally." &
                                vbCrLf &
                                "UUID=" & detailUUID,
                                WhoAmI,
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)

                            Exit Sub

                        End If


                        '=================================================
                        ' UPLOAD RECEIPT DETAIL
                        '=================================================
                        Using cmd As New OracleCommand(
                            uploadSql,
                            conn)

                            cmd.BindByName = True

                            cmd.Parameters.Add(
                                "UUID",
                                OracleDbType.Varchar2).Value =
                                detailUUID

                            cmd.Parameters.Add(
                                "QUANTITY",
                                OracleDbType.Int32).Value =
                                Convert.ToInt32(dr("QUANTITY"))

                            cmd.Parameters.Add(
                                "CREATED_ON",
                                OracleDbType.TimeStamp).Value =
                                Convert.ToDateTime(dr("CREATED_ON"))

                            cmd.Parameters.Add(
                                "AMOUNT",
                                OracleDbType.Decimal).Value =
                                Convert.ToDecimal(dr("AMOUNT"))

                            cmd.Parameters.Add(
                                "VAT",
                                OracleDbType.Int32).Value =
                                Convert.ToInt32(dr("VAT"))

                            cmd.Parameters.Add(
                                "RECEIPT_UUID",
                                OracleDbType.Varchar2).Value =
                                dr("RECEIPT_UUID").ToString()

                            cmd.Parameters.Add(
                                "PRODUCT_UUID",
                                OracleDbType.Varchar2).Value =
                                dr("PRODUCT_UUID").ToString()

                            cmd.Parameters.Add(
                                "KIOSKID",
                                OracleDbType.Varchar2).Value =
                                dr("KIOSKID").ToString()

                            cmd.Parameters.Add(
                                "UPDATED_AT",
                                OracleDbType.TimeStamp).Value =
                                Convert.ToDateTime(dr("UPDATED_AT"))

                            ExecuteOracleNonQueryWithRetry(cmd)

                        End Using

                    End Using

                End Using

            End Using

        Catch ex As Exception
            MessageBox.Show(
                WhoAmI &
                vbCrLf &
                "UUID=" & detailUUID &
                vbCrLf &
                ex.ToString(),
                WhoAmI,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
        End Try
    End Sub

    Public Sub CheckMissingReceiptDetailsLast2Days()

        Const WhoAmI As String = "CheckMissingReceiptDetailsLast2Days"
        Const BatchSize As Integer = 900

        Dim localUUIDs As New List(Of String)
        Dim missingUUIDs As New List(Of String)

        '=========================================================
        ' TODAY + YESTERDAY
        '=========================================================
        Dim fromDate As DateTime = DateTime.Today.AddDays(-1)
        Dim toDate As DateTime = DateTime.Today.AddDays(1)

        Try

            '=========================================================
            ' 1. GET LOCAL RECEIPTS_DET UUIDs
            '=========================================================
            Const localSql As String =
            "SELECT UUID " &
            "FROM RECEIPTS_DET " &
            "WHERE KIOSKID = @KIOSKID " &
            "AND CREATED_ON >= @FROMDATE " &
            "AND CREATED_ON < @TODATE " &
            "AND UUID IS NOT NULL " &
            "ORDER BY CREATED_ON"

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Using cmd As New SQLiteCommand(localSql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    cmd.Parameters.AddWithValue("@FROMDATE", fromDate.ToString("yyyy-MM-dd HH:mm:ss"))
                    cmd.Parameters.AddWithValue("@TODATE", toDate.ToString("yyyy-MM-dd HH:mm:ss"))

                    Using dr As SQLiteDataReader = cmd.ExecuteReader()
                        While dr.Read()
                            If Not dr.IsDBNull(0) Then
                                Dim uuid As String = dr("UUID").ToString()

                                If Not String.IsNullOrWhiteSpace(uuid) Then
                                    localUUIDs.Add(uuid)
                                End If
                            End If
                        End While
                    End Using
                End Using
            End Using

            '=========================================================
            ' 2. NOTHING TO CHECK
            '=========================================================
            If localUUIDs.Count = 0 Then
                Exit Sub
            End If

            '=========================================================
            ' 3. CHECK ORACLE IN BATCHES
            '=========================================================
            For batchStart As Integer = 0 To localUUIDs.Count - 1 Step BatchSize
                Dim batch As List(Of String) = localUUIDs.Skip(batchStart).Take(BatchSize).ToList()

                Dim sb As New System.Text.StringBuilder()
                sb.AppendLine(
                    "SELECT UUID " &
                    "FROM RECEIPTS_DET " &
                    "WHERE KIOSKID = :KIOSKID " &
                    "AND UUID IN (")

                For i As Integer = 0 To batch.Count - 1
                    If i > 0 Then
                        sb.Append(",")
                    End If
                    sb.Append(":P" & i)
                Next

                sb.AppendLine(")")

                Using oraCmd As New OracleCommand(sb.ToString(), conn)
                    oraCmd.BindByName = True
                    oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId

                    For i As Integer = 0 To batch.Count - 1
                        oraCmd.Parameters.Add("P" & i, OracleDbType.Varchar2).Value = batch(i)
                    Next

                    '=================================================
                    ' GET UUIDs THAT EXIST IN ORACLE
                    '=================================================
                    Dim remoteUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    Using dr As OracleDataReader = oraCmd.ExecuteReader()
                        While dr.Read()
                            If Not dr.IsDBNull(0) Then
                                Dim uuid As String = dr("UUID").ToString()

                                If Not String.IsNullOrWhiteSpace(uuid) Then
                                    remoteUUIDs.Add(uuid)
                                End If
                            End If
                        End While
                    End Using

                    '=================================================
                    ' FIND MISSING UUIDs
                    '=================================================
                    For Each uuid As String In batch
                        If Not remoteUUIDs.Contains(uuid) Then
                            missingUUIDs.Add(uuid)
                        End If
                    Next
                End Using
            Next

            '=========================================================
            ' 4. AUTOMATICALLY UPLOAD MISSING DETAILS
            '=========================================================
            For Each receiptDetUUID As String In missingUUIDs
                Try
                    RetryUploadReceiptDet(receiptDetUUID)

                Catch ex As Exception
                    CreateExceptionFile(
                        WhoAmI &
                        vbCrLf &
                        "Failed to upload missing RECEIPTS_DET." &
                        vbCrLf &
                        "UUID: " & receiptDetUUID &
                        vbCrLf &
                        ex.ToString(),
                        "")
                End Try
            Next
        Catch ex As Exception
            'Do not interrupt login.
            CreateExceptionFile(
                WhoAmI &
                vbCrLf &
                "Automatic RECEIPTS_DET check failed." &
                vbCrLf &
                ex.ToString(),
                "")
        End Try
    End Sub

    Public Sub CheckMissingReceiptDetailsLast1Hour()

        Const WhoAmI As String = "CheckMissingReceiptDetailsLast1Hour"
        Const BatchSize As Integer = 900

        Dim localUUIDs As New List(Of String)
        Dim missingUUIDs As New List(Of String)

        '=========================================================
        ' LAST 10 HOURS
        '=========================================================
        Dim toDate As DateTime = DateTime.Now
        Dim fromDate As DateTime = toDate.AddHours(-1)

        Try
            '=========================================================
            ' 1. GET LOCAL RECEIPTS_DET UUIDs
            '=========================================================
            Const localSql As String =
            "SELECT UUID " &
            "FROM RECEIPTS_DET " &
            "WHERE KIOSKID = @KIOSKID " &
            "AND CREATED_ON >= @FROMDATE " &
            "AND CREATED_ON < @TODATE " &
            "AND UUID IS NOT NULL " &
            "ORDER BY CREATED_ON"

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Using cmd As New SQLiteCommand(localSql, sqliteConn)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    cmd.Parameters.AddWithValue("@FROMDATE", fromDate.ToString("yyyy-MM-dd HH:mm:ss"))
                    cmd.Parameters.AddWithValue("@TODATE", toDate.ToString("yyyy-MM-dd HH:mm:ss"))

                    Using dr As SQLiteDataReader = cmd.ExecuteReader()
                        While dr.Read()
                            If Not dr.IsDBNull(0) Then
                                Dim uuid As String = dr("UUID").ToString()

                                If Not String.IsNullOrWhiteSpace(uuid) Then
                                    localUUIDs.Add(uuid)
                                End If
                            End If
                        End While
                    End Using
                End Using
            End Using

            '=========================================================
            ' 2. NOTHING TO CHECK
            '=========================================================
            If localUUIDs.Count = 0 Then
                Exit Sub
            End If

            '=========================================================
            ' 3. CHECK ORACLE IN BATCHES
            '=========================================================
            For batchStart As Integer = 0 To localUUIDs.Count - 1 Step BatchSize

                Dim batch As List(Of String) = localUUIDs.Skip(batchStart).Take(BatchSize).ToList()

                Dim sb As New System.Text.StringBuilder()
                sb.AppendLine(
                    "SELECT UUID " &
                    "FROM RECEIPTS_DET " &
                    "WHERE KIOSKID = :KIOSKID " &
                    "AND UUID IN (")

                For i As Integer = 0 To batch.Count - 1
                    If i > 0 Then
                        sb.Append(",")
                    End If
                    sb.Append(":P" & i)
                Next
                sb.AppendLine(")")

                Using oraCmd As New OracleCommand(sb.ToString(), conn)
                    oraCmd.BindByName = True
                    oraCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId

                    For i As Integer = 0 To batch.Count - 1
                        oraCmd.Parameters.Add("P" & i, OracleDbType.Varchar2).Value = batch(i)
                    Next

                    '=================================================
                    ' GET UUIDs THAT EXIST IN ORACLE
                    '=================================================
                    Dim remoteUUIDs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    Using dr As OracleDataReader = oraCmd.ExecuteReader()
                        While dr.Read()
                            If Not dr.IsDBNull(0) Then
                                Dim uuid As String = dr("UUID").ToString()

                                If Not String.IsNullOrWhiteSpace(uuid) Then
                                    remoteUUIDs.Add(uuid)
                                End If
                            End If
                        End While
                    End Using

                    '=================================================
                    ' FIND MISSING UUIDs
                    '=================================================
                    For Each uuid As String In batch
                        If Not remoteUUIDs.Contains(uuid) Then
                            missingUUIDs.Add(uuid)
                        End If
                    Next
                End Using
            Next

            '=========================================================
            ' 4. AUTOMATICALLY UPLOAD MISSING DETAILS
            '=========================================================
            For Each receiptDetUUID As String In missingUUIDs
                Try
                    RetryUploadReceiptDet(receiptDetUUID)
                Catch ex As Exception
                    CreateExceptionFile(
                        WhoAmI &
                        vbCrLf &
                        "Failed to upload missing RECEIPTS_DET." &
                        vbCrLf &
                        "UUID: " & receiptDetUUID &
                        vbCrLf &
                        ex.ToString(),
                        "")
                End Try
            Next
        Catch ex As Exception
            'Do not interrupt login.
            CreateExceptionFile(
                WhoAmI &
                vbCrLf &
                "Automatic RECEIPTS_DET check failed." &
                vbCrLf &
                ex.ToString(),
                "")
        End Try
    End Sub

    Public Sub AddUserPaymentColumns()

        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Using cmd As New SQLiteCommand(conn)

                cmd.CommandText = "PRAGMA table_info(USERS);"

                Dim hasPayments As Boolean = False
                Dim hasPaymentsAmt As Boolean = False

                Using reader As SQLiteDataReader = cmd.ExecuteReader()
                    While reader.Read()

                        Select Case reader("name").ToString().ToUpper()
                            Case "PAYMENTS"
                                hasPayments = True

                            Case "PAYMENTS_AMT"
                                hasPaymentsAmt = True
                        End Select

                    End While
                End Using

                If Not hasPayments Then
                    Using addCmd As New SQLiteCommand(
                        "ALTER TABLE USERS ADD COLUMN PAYMENTS INTEGER DEFAULT 0;", conn)

                        addCmd.ExecuteNonQuery()
                    End Using
                End If

                If Not hasPaymentsAmt Then
                    Using addCmd As New SQLiteCommand(
                        "ALTER TABLE USERS ADD COLUMN PAYMENTS_AMT NUMERIC DEFAULT 0;", conn)

                        addCmd.ExecuteNonQuery()
                    End Using
                End If
            End Using
        End Using
    End Sub

    Public Sub AddUserAllowedReturnsColumn()
        Using conn As New SQLiteConnection("Data Source=kiosk.db")
            conn.Open()
            Using cmd As New SQLiteCommand(conn)

                cmd.CommandText = "PRAGMA table_info(USERS);"

                Dim hasAllowedReturns As Boolean = False

                Using reader As SQLiteDataReader = cmd.ExecuteReader()
                    While reader.Read()

                        Select Case reader("name").ToString().ToUpper()
                            Case "ALLOWED_RETURNS"
                                hasAllowedReturns = True
                        End Select

                    End While
                End Using

                If Not hasAllowedReturns Then
                    Using addCmd As New SQLiteCommand(
                        "ALTER TABLE USERS ADD COLUMN ALLOWED_RETURNS INTEGER DEFAULT 20;", conn)

                        addCmd.ExecuteNonQuery()
                    End Using
                End If
            End Using
        End Using
    End Sub


    Public Function SaveCIUserAction(action As String, userID As String) As Boolean
        Try
            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Using cmd As New SQLiteCommand("
                INSERT INTO CI_USER_ACTIONS
                (
                    UUID,
                    ACTION,
                    USERID,
                    KIOSKID,
                    UPDATED_AT,
                    SYNC_STATUS
                )
                VALUES
                (
                    @UUID,
                    @ACTION,
                    @USERID,
                    @KIOSKID,
                    @UPDATED_AT,
                    1
                )", sqliteConn)

                    cmd.Parameters.AddWithValue("@UUID", Guid.NewGuid().ToString("N"))
                    cmd.Parameters.AddWithValue("@ACTION", action)
                    cmd.Parameters.AddWithValue("@USERID", userID)
                    cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                    cmd.Parameters.AddWithValue("@UPDATED_AT", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                    cmd.ExecuteNonQuery()
                End Using
            End Using

            UploadCIUserActions()

            Return True
        Catch ex As Exception
            Debug.WriteLine("SaveCIUserAction: " & ex.Message)
            Return False
        End Try
    End Function

    Public Function SyncCIUserActions() As Boolean

        Dim uploaded As Integer = 0
        Dim failed As Integer = 0

        Try

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Dim pendingActions As New DataTable

                Using cmd As New SQLiteCommand("
                SELECT UUID, ACTION, USERID, KIOSKID, UPDATED_AT
                FROM CI_USER_ACTIONS
                WHERE SYNC_STATUS = 0
                ORDER BY UPDATED_AT", sqliteConn)

                    Using adapter As New SQLiteDataAdapter(cmd)
                        adapter.Fill(pendingActions)
                    End Using

                End Using

                If pendingActions.Rows.Count = 0 Then Return True

                For Each row As DataRow In pendingActions.Rows

                    Dim actionUUID As String = row("UUID").ToString()

                    Try

                        Using oracleCmd As New OracleCommand("
                        MERGE INTO CI_USER_ACTIONS T
                        USING
                        (
                            SELECT
                                :UUID AS UUID,
                                :ACTION AS ACTION,
                                :USERID AS USERID,
                                :KIOSKID AS KIOSKID,
                                :UPDATED_AT AS UPDATED_AT
                            FROM DUAL
                        ) S
                        ON (T.UUID = S.UUID)

                        WHEN NOT MATCHED THEN
                            INSERT
                            (
                                UUID,
                                ACTION,
                                USERID,
                                KIOSKID,
                                UPDATED_AT,
                                SYNC_STATUS
                            )
                            VALUES
                            (
                                S.UUID,
                                S.ACTION,
                                S.USERID,
                                S.KIOSKID,
                                S.UPDATED_AT,
                                1
                            )", conn)

                            oracleCmd.BindByName = True

                            oracleCmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value =
                                actionUUID

                            oracleCmd.Parameters.Add("ACTION", OracleDbType.Varchar2).Value =
                                row("ACTION").ToString()

                            oracleCmd.Parameters.Add("USERID", OracleDbType.Int32).Value =
                                Convert.ToInt32(row("USERID"))

                            oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Int32).Value =
                                Convert.ToInt32(row("KIOSKID"))

                            oracleCmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value =
                                DateTime.Parse(row("UPDATED_AT").ToString())

                            oracleCmd.ExecuteNonQuery()

                        End Using

                        Using updateCmd As New SQLiteCommand("
                        UPDATE CI_USER_ACTIONS
                        SET SYNC_STATUS = 1
                        WHERE UUID = @UUID", sqliteConn)

                            updateCmd.Parameters.AddWithValue("@UUID", actionUUID)
                            updateCmd.ExecuteNonQuery()

                        End Using

                        uploaded += 1

                    Catch ex As Exception

                        failed += 1

                        Debug.WriteLine(
                            "SyncCIUserActions - " &
                            actionUUID & ": " & ex.Message
                        )

                    End Try

                Next

            End Using

            Debug.WriteLine("========== CI USER ACTIONS SYNC ==========")
            Debug.WriteLine("Uploaded: " & uploaded)
            Debug.WriteLine("Failed: " & failed)

            Return failed = 0

        Catch ex As Exception
            Debug.WriteLine("SyncCIUserActions: " & ex.Message)
            Return False
        End Try

    End Function

    Public Function UploadCIUserActions() As Boolean

        Dim uploaded As Integer = 0
        Dim failed As Integer = 0

        Try

            Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                sqliteConn.Open()

                Dim pendingActions As New DataTable

                Using cmd As New SQLiteCommand("
                SELECT UUID, ACTION, USERID, KIOSKID, UPDATED_AT
                FROM CI_USER_ACTIONS
                WHERE SYNC_STATUS = 1
                ORDER BY UPDATED_AT", sqliteConn)

                    Using adapter As New SQLiteDataAdapter(cmd)
                        adapter.Fill(pendingActions)
                    End Using

                End Using

                If pendingActions.Rows.Count = 0 Then Return True

                For Each row As DataRow In pendingActions.Rows

                    Dim actionUUID As String = row("UUID").ToString()

                    Try

                        Using oracleCmd As New OracleCommand("
                        MERGE INTO CI_USER_ACTIONS T
                        USING
                        (
                            SELECT
                                :UUID AS UUID,
                                :ACTION AS ACTION,
                                :USERID AS USERID,
                                :KIOSKID AS KIOSKID,
                                :UPDATED_AT AS UPDATED_AT
                            FROM DUAL
                        ) S
                        ON (T.UUID = S.UUID)

                        WHEN NOT MATCHED THEN
                            INSERT
                            (
                                UUID,
                                ACTION,
                                USERID,
                                KIOSKID,
                                UPDATED_AT,
                                SYNC_STATUS
                            )
                            VALUES
                            (
                                S.UUID,
                                S.ACTION,
                                S.USERID,
                                S.KIOSKID,
                                S.UPDATED_AT,
                                0
                            )", conn)

                            oracleCmd.BindByName = True

                            oracleCmd.Parameters.Add("UUID", OracleDbType.Varchar2).Value = actionUUID
                            oracleCmd.Parameters.Add("ACTION", OracleDbType.Varchar2).Value = row("ACTION").ToString()
                            oracleCmd.Parameters.Add("USERID", OracleDbType.Varchar2).Value = row("USERID").ToString()
                            oracleCmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = row("KIOSKID").ToString()
                            oracleCmd.Parameters.Add("UPDATED_AT", OracleDbType.TimeStamp).Value = DateTime.Parse(row("UPDATED_AT").ToString())

                            oracleCmd.ExecuteNonQuery()

                        End Using

                        ' Mark SQLite record as synchronized.
                        Using updateCmd As New SQLiteCommand("
                        UPDATE CI_USER_ACTIONS
                        SET SYNC_STATUS = 0
                        WHERE UUID = @UUID", sqliteConn)

                            updateCmd.Parameters.AddWithValue("@UUID", actionUUID)
                            updateCmd.ExecuteNonQuery()

                        End Using

                        uploaded += 1

                    Catch ex As Exception

                        failed += 1

                        Debug.WriteLine(
                            "UploadCIUserActions - UUID: " &
                            actionUUID & " - " & ex.Message
                        )

                    End Try

                Next

            End Using

            Debug.WriteLine("========== CI USER ACTIONS UPLOAD ==========")
            Debug.WriteLine("Uploaded: " & uploaded)
            Debug.WriteLine("Failed: " & failed)

            Return failed = 0

        Catch ex As Exception

            Debug.WriteLine("UploadCIUserActions: " & ex.Message)

            Return False

        End Try

    End Function

End Module
