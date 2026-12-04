Imports System.Data.SQLite
Imports System.Drawing.Printing
Imports Oracle.ManagedDataAccess.Client
Imports Oracle.ManagedDataAccess.Types

Module SessionModule
    Public Class Session
        Public Sub Create(ByVal amountLaxeia As Double)
            Dim WhoAmI As String = "Session.CreateSession"
            Dim sql As String = ""

            Try
                If SqlLite Then
                    sql =
                            "INSERT INTO SESSIONS (UUID, LOGIN_WHEN, IS_ACTIVE, MACHINE_NAME, USER_ID, AMOUNTLAXEIAONLOGIN, KIOSKID, SYNC_STATUS, UPDATED_AT)
                             VALUES (@UUID, @CREATED_ON, 1, @MACHINE_NAME, ( SELECT UUID
                                                                                   FROM USERS
                                                                                   WHERE USERNAME = @USERNAME
                                                                                   AND KIOSKID = @KIOSKID
                                                                                ), @AMOUNT, @KIOSKID, 1, @UPDATED_AT)"

                    Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                        sqliteConn.Open()
                        Using cmd As New SQLiteCommand(sql, sqliteConn)
                            cmd.Parameters.AddWithValue("@UUID", Guid.NewGuid().ToString("N").ToUpper())
                            cmd.Parameters.AddWithValue("@MACHINE_NAME", computerName)
                            cmd.Parameters.AddWithValue("@USERNAME", username)
                            cmd.Parameters.AddWithValue("@AMOUNT", amountLaxeia)
                            cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                            cmd.Parameters.AddWithValue("@CREATED_ON", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                            cmd.Parameters.AddWithValue("@UPDATED_AT", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                            ExecuteSQLiteNonQuery(cmd)
                        End Using
                    End Using

                    If IsOracleReachable(dbHostName, 1521, 300) Then
                        Dim sync As New SyncTables()
                        sync.UploadSessions()
                    End If
                Else
                    sql = "insert into sessions
                               (uuid, login_when, is_active, machine_name, user_id, amountLaxeiaOnLogin)
                               values
                               (sys_guid(),
                                (Select systimestamp from dual),
                                1,
                                :1,
                                (select uuid from users where username = :2),
                                :3)"

                    Dim computerNameparam As New OracleParameter
                    computerNameparam.OracleDbType = OracleDbType.Varchar2
                    computerNameparam.Value = computerName

                    Dim userNameInsert As New OracleParameter
                    userNameInsert.OracleDbType = OracleDbType.Varchar2
                    userNameInsert.Value = username

                    Dim amountLaxeiaParam As New OracleParameter
                    amountLaxeiaParam.OracleDbType = OracleDbType.Decimal
                    amountLaxeiaParam.Value = amountLaxeia

                    Dim cmd = New OracleCommand(sql, conn)
                    cmd.Parameters.Add(computerNameparam)
                    cmd.Parameters.Add(userNameInsert)
                    cmd.Parameters.Add(amountLaxeiaParam)
                    cmd.CommandType = CommandType.Text
                    cmd.ExecuteNonQuery()

                End If
            Catch ex As Exception
                CreateExceptionFile(WhoAmI + " " + ex.Message, sql)
            End Try
        End Sub

        Public Sub LogoutUser(ByVal username As String)
            Dim WhoAmI As String = "Session.LogoutUser"
            Dim sql As String = ""
            Try
                sql =
                    "UPDATE SESSIONS
                     SET IS_ACTIVE = 0,
                         LOGOUT_WHEN = @LOGOUT_WHEN,
                         SYNC_STATUS = 1
                     WHERE IS_ACTIVE = 1
                     AND KIOSKID = @KIOSKID
                     AND USER_ID = (
                            SELECT UUID
                            FROM USERS
                            WHERE USERNAME = @USERNAME
                            AND KIOSKID = @KIOSKID
                     )"

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@USERNAME", username)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        cmd.Parameters.AddWithValue("@LOGOUT_WHEN", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        ExecuteSQLiteNonQuery(cmd)
                    End Using
                End Using

                If IsOracleReachable(dbHostName, 1521, 300) Then
                    Try
                        Dim sync As New SyncTables()
                        sync.UploadSessions()
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.ToString(), "Error while uploading sessions")
                    End Try
                End If
            Catch ex As Exception
                CreateExceptionFile(WhoAmI + " " + ex.ToString(), sql)
                MessageBox.Show(WhoAmI + " " + ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Public Sub LogoutUserByUserID(ByVal uuid As String)
            Dim WhoAmI As String = "Session.LogoutUserByUserID"
            Dim sql As String = ""

            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    sql =
                            "UPDATE SESSIONS " &
                            "SET IS_ACTIVE = 0, " &
                            "    LOGOUT_WHEN = @LOGOUT_WHEN, " &
                            "    UPDATED_AT = @UPDATED_AT, " &
                            "    SYNC_STATUS = 1 " &
                            "WHERE USER_ID = @USER_ID " &
                            "AND IS_ACTIVE = 1 " &
                            "AND KIOSKID = @KIOSKID"

                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@USER_ID", uuid)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        cmd.Parameters.AddWithValue("@LOGOUT_WHEN", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        cmd.Parameters.AddWithValue("@UPDATED_AT", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        ExecuteSQLiteNonQuery(cmd)
                    End Using
                End Using
                If IsOracleReachable(dbHostName, 1521, 300) Then
                    Try
                        Dim sync As New SyncTables()
                        sync.UploadSessions()
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.ToString(), "Error while uploading sessions")
                    End Try
                End If
            Catch ex As Exception
                CreateExceptionFile(WhoAmI + " " + ex.Message, sql)
                MessageBox.Show(ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Public Function CheckIfUserAlreadyLoggedIn(username As String) As Boolean
            Dim WhoAmI As String = "Session.CheckIfUserAlreadyLoggedIn"

            Dim sql As String = "SELECT COUNT(*) FROM sessions s 
                                WHERE KIOSKID = :KIOSKID AND 
                                s.is_active = 1 AND s.user_id = (
                                SELECT 
                                    u.uuid 
                                FROM users u 
                                WHERE  KIOSKID = :KIOSKID AND u.username = :username) "

            Try
                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.Add("KIOSKID", OracleDbType.Varchar2).Value = kioskId
                        cmd.Parameters.Add("username", OracleDbType.Varchar2).Value = username
                        Dim count As Integer = Convert.ToInt32(cmd.ExecuteScalar())
                        Return (count > 0)
                    End Using
                End Using
            Catch ex As Exception
                CreateExceptionFile(WhoAmI + " " + ex.ToString(), " " + sql)
                MessageBox.Show(ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End Try
        End Function

        Public Sub LogoutUserByUUID(ByVal uuid As String)
            Dim WhoAmI As String = "Session.LogoutUserByUUID"
            Dim sql As String = ""

            Try
                sql =
                    "UPDATE SESSIONS
                     SET IS_ACTIVE = 0,
                         LOGOUT_WHEN = @LOGOUT_WHEN,
                         SYNC_STATUS = 1
                     WHERE USER_ID = @USER_ID
                     AND KIOSKID = @KIOSKID
                     AND IS_ACTIVE = 1"

                Using sqliteConn As New SQLiteConnection("Data Source=kiosk.db;BusyTimeout=10000;")
                    sqliteConn.Open()
                    Using cmd As New SQLiteCommand(sql, sqliteConn)
                        cmd.Parameters.AddWithValue("@USER_ID", uuid)
                        cmd.Parameters.AddWithValue("@KIOSKID", kioskId)
                        cmd.Parameters.AddWithValue("@LOGOUT_WHEN", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                        ExecuteSQLiteNonQuery(cmd)
                    End Using
                End Using

                If IsOracleReachable(dbHostName, 1521, 300) Then
                    Try
                        Dim sync As New SyncTables()
                        sync.UploadSessions()
                    Catch ex As Exception
                        CreateExceptionFile(WhoAmI + " " + ex.ToString(), "Error while uploading sessions")
                    End Try
                End If
            Catch ex As Exception
                CreateExceptionFile(WhoAmI & ": " & ex.Message, sql)
                MessageBox.Show(ex.Message, APPLICATION_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub
    End Class
End Module
