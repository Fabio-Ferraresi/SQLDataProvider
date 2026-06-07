Imports System.Data
Imports System.Text.Json
Imports Objects
Imports StackExchange.Redis

Public Class _arrears
    Shared Function GetAll(info As ArrearsDto) As List(Of Arrears)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)

            If Not (RedisDb.KeyExists(User.License + ":Arrears") And info.Redis = 0) Then

                Dim _arrears = (From e In _correspondence.Getdoc(info.Employeeid, _structure.field.document.arrears)
                                Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On e!documentid Equals n!object
                                Join a In ds.Tables("Relation").Select("field=" & _structure.field.identif.account) On e!documentid Equals a!Object
                                Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                                Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.Date) On e!documentid Equals d!object
                                Group Join ds In ds.Tables("Date").Select("Field=" & _structure.field.chrono.DateStart) On e!documentid Equals ds!object Into gs = Group From gsd In gs.DefaultIfEmpty
                                Group Join de In ds.Tables("Date").Select("Field=" & _structure.field.chrono.DateEnd) On e!documentid Equals de!object Into ge = Group From ged In gs.DefaultIfEmpty
                                Group Join am In ds.Tables("Decimal").Select("Field=" & _structure.field.Quant.Amount) On e!documentid Equals am!object Into gm = Group From gmd In gs.DefaultIfEmpty
                                Select New Arrears With {.id = e!documentid,
                                              .Employeeid = e!employeeid,
                                              .Name = an!value,
                                              .Date = d!value,
                                              .DateStart = If(IsNothing(gsd), Nothing, gsd!value),
                                              .DateEnd = If(IsNothing(ged), Nothing, ged!value).ToString,
                                              .Amount = If(IsNothing(gmd), Nothing, gmd!value).ToString
                                               }).ToList
                If info.Redis <> 2 Then
                    Dim ll = (From l In _arrears
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Arrears")
                    RedisDb.HashSet(info.user.License + ":Arrears", ll)
                End If

                Return _arrears


            End If

            If info.id > 0 Then
                Dim l As New List(Of Arrears)
                l.Add(JsonSerializer.Deserialize(Of Arrears)(RedisDb.hashget(info.user.License + ":Arrears", info.id)))
                Return l

            Else
                Dim _loans As HashEntry() = RedisDb.hashgetall(info.user.License + ":Arrears")
                Return _loans.Select(Function(x) JsonSerializer.Deserialize(Of Arrears)(x.Value)).ToList

            End If


        End If

        Return Nothing

    End Function

    Shared Function AsTable(info As ArrearsDto) As DataTable

        If IsNothing(info.user) Then
            info.user = User
        End If

        Return (From r In GetAll(info)
                Group By key = r.Employeeid Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable

    End Function
End Class
