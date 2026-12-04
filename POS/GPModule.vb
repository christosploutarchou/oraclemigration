
Imports OracleMigration.frmMain

Module GPModule
    Public Function GetGlobalParamsColumns() As List(Of DbColumnDefinition)

        Return New List(Of DbColumnDefinition) From {
        New DbColumnDefinition With {
            .Name = "PARAMKEY",
            .DataType = "VARCHAR2(32 BYTE)",
            .IsNullable = False
        },
        New DbColumnDefinition With {
            .Name = "PARAMVALUE",
            .DataType = "VARCHAR2(40 BYTE)",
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



End Module
