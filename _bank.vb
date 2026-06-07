Imports System.Security.Cryptography
Imports System.Text.Json
Imports System.Xml
Imports Objects
Imports StackExchange.Redis

Public Class _bank
    Shared Function GetAll(objectid As Integer) As List(Of BankAccount)
        Return Nothing
    End Function

    Shared Function Accounts(info As BankAccountDto)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            ds = cds(info.user.License)

            If Not (RedisDb.KeyExists(info.user.License + ":BankAccount") And info.Redis = 0) Then

                Dim bankaccounts = (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.identity & " And field =" & _structure.collection.Identity.bankaccount)
                                    Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals n!object
                                    Join c In ds.Tables("Relation").Select("Field=" & _structure.field.identif.company & " and value=" & info.user.Company.id) On r!value Equals c!object
                                    Join b In ds.Tables("Relation").Select("field =" & _structure.field.bank) On r!value Equals b!object
                                    Join bn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On b!value Equals bn!object
                                    Select New BankAccount With {.id = r!value,
                                                                 .Name = n!value,
                                                                 .Bank = New Bank With {.id = b!value, .Name = bn!value}
                                                                 }).ToList

                If info.Redis <> 2 Then
                    Dim pp = (From p In bankaccounts
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":BankAccount")
                    RedisDb.HashSet(info.user.License + ":BankAccount", pp)
                End If
                Return bankaccounts
            End If

            If info.BankAcccountid > 0 Then
                Dim l As New List(Of Employee)
                Dim e = RedisDb.hashget(info.user.License + ":BankAccount", info.BankAcccountid)
                If e.hasvalue Then
                    Dim _employee = JsonSerializer.Deserialize(Of Employee)(e)
                    l.Add(_employee)
                    Return l
                End If
            Else
                Dim _bankaccounts As HashEntry() = RedisDb.hashgetall(info.user.License + ":BankAccount")
                Return _bankaccounts.Select(Function(x) JsonSerializer.Deserialize(Of Employee)(x.Value)).ToList
            End If
        End If
        Return Nothing
    End Function

    Shared Function Checks(user As User)

        Return (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.identity & " And field =" & _structure.collection.Identity.bankaccount))

    End Function

End Class
