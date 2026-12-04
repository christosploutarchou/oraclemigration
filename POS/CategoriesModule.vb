
Imports OracleMigration.frmMain

Module CategoriesModule
    Public Function GetCategoriesColumns() As List(Of DbColumnDefinition)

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
        },
        New DbColumnDefinition With {
            .Name = "ISDELETED",
            .DataType = "NUMBER(1,0)",
            .DefaultValue = "0",
            .IsNullable = True
        }
    }

    End Function

End Module
