Imports System.Configuration
Imports System.Data.SQLite
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports Oracle.ManagedDataAccess.Client
Imports Oracle.ManagedDataAccess.Types

Module MigrationModule
    Public Class ExportOptions
        Public Property ExportFolder As String
        Public Property CsvFolder As String
        Public Property CtlFolder As String
        Public Property LogFolder As String
    End Class

    Public Class MigrationManager
        Public Function GetTables() As List(Of String)

            Dim tables As New List(Of String)
            Dim sql As String = "SELECT table_name
                                 FROM user_tables
                                 ORDER BY table_name"

            Using cmd As New OracleCommand(sql, conn)
                Using dr = cmd.ExecuteReader()
                    While dr.Read()
                        tables.Add(dr.GetString(0))
                    End While
                End Using
            End Using
            Return tables
        End Function
    End Class

    Public Class Exporter

        Private ReadOnly _exportFolder As String

        Public Sub New(exportFolder As String)
            _exportFolder = exportFolder

            If Not Directory.Exists(_exportFolder) Then
                Directory.CreateDirectory(_exportFolder)
            End If
        End Sub

        Public Function ExportTable(tableName As String) As Long
            Dim fileName As String = Path.Combine(_exportFolder, tableName.ToUpper() & ".csv")
            Dim rowCount As Long = 0
            Dim swTime As New Stopwatch()
            swTime.Start()

            Try
                Dim sql As String = $"SELECT * FROM ""{tableName.ToUpper()}"""
                Using cmd As New OracleCommand(sql, conn)
                    cmd.CommandTimeout = 0                 'Unlimited
                    cmd.FetchSize = 8 * 1024 * 1024        '8 MB

                    Using dr = cmd.ExecuteReader(CommandBehavior.SequentialAccess)
                        Using fs As New FileStream(fileName,
                                           FileMode.Create,
                                           FileAccess.Write,
                                           FileShare.None,
                                           1024 * 1024,
                                           FileOptions.SequentialScan)

                            Using writer As New StreamWriter(fs, New UTF8Encoding(False), 1024 * 1024)
                                WriteHeader(dr, writer)
                                While dr.Read()
                                    WriteRow(dr, writer)
                                    rowCount += 1

                                    If rowCount Mod 10000 = 0 Then
                                        Debug.Print($"{tableName,-30} {rowCount:N0} rows   Elapsed: {swTime.Elapsed}")
                                    End If

                                    If rowCount Mod 50000 = 0 Then
                                        writer.Flush()
                                    End If

                                End While

                                writer.Flush()
                            End Using
                        End Using
                    End Using
                End Using

                swTime.Stop()

                Debug.Print("============================================")
                Debug.Print($"{tableName} exported successfully")
                Debug.Print($"Rows : {rowCount:N0}")
                Debug.Print($"Time : {swTime.Elapsed}")
                Debug.Print("============================================")

                Return rowCount
            Catch ex As Exception
                Debug.Print($"Export failed for {tableName}")
                Debug.Print(ex.ToString())
                Throw
            End Try
        End Function

        Private Sub WriteHeader(dr As OracleDataReader, writer As StreamWriter)
            For i As Integer = 0 To dr.FieldCount - 1
                If i > 0 Then writer.Write(",")
                writer.Write(dr.GetName(i).ToUpper())
            Next
            writer.WriteLine()
        End Sub

        Private Sub WriteRow(dr As OracleDataReader, writer As StreamWriter)
            For i As Integer = 0 To dr.FieldCount - 1

                If i > 0 Then writer.Write(",")

                If dr.IsDBNull(i) Then
                    Continue For
                End If
                writer.Write(EscapeCsv(dr.GetValue(i)))
            Next
            writer.WriteLine()
        End Sub

        Private Function EscapeCsv(value As Object) As String
            If value Is Nothing Then Return ""
            Dim s As String
            Select Case True
                Case TypeOf value Is Date
                    Dim dt As Date = CType(value, Date)
                    s = dt.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture)

                Case TypeOf value Is Decimal, TypeOf value Is Double, TypeOf value Is Single
                    s = Convert.ToString(value, CultureInfo.InvariantCulture)

                Case Else
                    s = value.ToString()
            End Select

            ' Keep every CSV record on a single physical line
            s = s.Replace(vbCrLf, " ")
            s = s.Replace(vbCr, " ")
            s = s.Replace(vbLf, " ")

            ' Escape quotes
            s = s.Replace("""", """""")

            ' Quote every field
            Return """" & s & """"
        End Function
    End Class

    Public Class ControlFileGenerator
        Public Property CsvFolder As String = "/opt/oracle/import/csv"
        Public Property Delimiter As String = ","

        Public Sub Generate(tableName As String, outputFolder As String)
            If Not Directory.Exists(outputFolder) Then
                Directory.CreateDirectory(outputFolder)
            End If
            Dim ctlFile As String = Path.Combine(outputFolder, tableName.ToUpper() & ".ctl")

            Dim sql As String =
                "SELECT COLUMN_NAME,
                        DATA_TYPE
                 FROM USER_TAB_COLUMNS
                 WHERE TABLE_NAME = :TABLE_NAME
                 ORDER BY COLUMN_ID"

            Using cmd As New OracleCommand(sql, conn)
                cmd.BindByName = True
                cmd.Parameters.Add(":TABLE_NAME", OracleDbType.Varchar2).Value = tableName.ToUpper()
                Using dr = cmd.ExecuteReader()
                    Using sw As New StreamWriter(ctlFile, False, New UTF8Encoding(False))
                        sw.WriteLine("OPTIONS (")
                        sw.WriteLine("    DIRECT=TRUE,")
                        sw.WriteLine("    ERRORS=1000000,")
                        sw.WriteLine("    ROWS=50000,")
                        sw.WriteLine("    BINDSIZE=10485760,")
                        sw.WriteLine("    READSIZE=10485760,")
                        sw.WriteLine("    SKIP=1")
                        sw.WriteLine(")")
                        sw.WriteLine()
                        sw.WriteLine("LOAD DATA")
                        sw.WriteLine("CHARACTERSET AL32UTF8")
                        sw.WriteLine()
                        sw.WriteLine($"INFILE '{CsvFolder}/{tableName.ToUpper()}.csv'")
                        sw.WriteLine()
                        sw.WriteLine("APPEND")
                        sw.WriteLine()
                        sw.WriteLine($"INTO TABLE ""{tableName.ToUpper()}""")
                        sw.WriteLine()
                        sw.WriteLine($"FIELDS TERMINATED BY '{Delimiter}' OPTIONALLY ENCLOSED BY '""'")
                        sw.WriteLine("TRAILING NULLCOLS")
                        sw.WriteLine("(")
                        Dim first As Boolean = True
                        While dr.Read()
                            If Not first Then
                                sw.WriteLine(",")
                            End If
                            Dim columnName As String = dr.GetString(0)
                            Dim dataType As String = dr.GetString(1).ToUpper()
                            If dataType = "DATE" Then
                                sw.Write($"    ""{columnName}"" DATE ""YYYY-MM-DD HH24:MI:SS""")

                            ElseIf dataType.StartsWith("TIMESTAMP WITH TIME ZONE") Then
                                sw.Write($"    ""{columnName}"" TIMESTAMP ""YYYY-MM-DD HH24:MI:SS.FF6 TZH:TZM""")

                            ElseIf dataType.StartsWith("TIMESTAMP WITH LOCAL TIME ZONE") Then
                                sw.Write($"    ""{columnName}"" TIMESTAMP ""YYYY-MM-DD HH24:MI:SS.FF6""")

                            ElseIf dataType.StartsWith("TIMESTAMP") Then
                                sw.Write($"    ""{columnName}"" TIMESTAMP ""YYYY-MM-DD HH24:MI:SS""")
                            Else
                                sw.Write($"    ""{columnName}""")
                            End If

                            first = False
                        End While
                        sw.WriteLine()
                        sw.WriteLine(")")
                    End Using
                End Using
            End Using
        End Sub
    End Class
End Module
