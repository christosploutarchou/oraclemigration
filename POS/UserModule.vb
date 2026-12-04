
Imports OracleMigration.frmMain

Module UserModule
    Public Function GetUsersColumns() As List(Of DbColumnDefinition)

        Return New List(Of DbColumnDefinition) From {
        New DbColumnDefinition With {
            .Name = "KIOSKID",
            .DataType = "VARCHAR2(32 BYTE)"
        },
        New DbColumnDefinition With {
            .Name = "UPDATED_AT",
            .DataType = "TIMESTAMP(6)",
            .DefaultValue = "CURRENT_TIMESTAMP"
        },
        New DbColumnDefinition With {
            .Name = "PAYMENTS",
            .DataType = "NUMBER(1,0)",
            .DefaultValue = "0",
            .IsNullable = False
        },
        New DbColumnDefinition With {
            .Name = "PAYMENTS_AMT",
            .DataType = "NUMBER(12,2)",
            .DefaultValue = "0",
            .IsNullable = False
        },
        New DbColumnDefinition With {
            .Name = "ALLOWED_RETURNS",
            .DataType = "NUMBER(12,2)",
            .DefaultValue = "20",
            .IsNullable = False
        }
    }

    End Function

End Module
