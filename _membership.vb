Imports System.Data
Imports System.Security.Principal
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis

Public Class _membership
    Shared Function GetAll(info As ItemDto) As List(Of Membership)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(User.License + ":Membership") And info.Redis = 0) Then


                Dim Membership = (From e In _correspondence.Getdoc(info.Employeeid, _structure.field.document.membership)
                                  Join a In ds.Tables("Relation").Select("field=" & _structure.field.identif.account) On e!documentid Equals a!Object
                                  Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                                  Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.Date) On e!documentid Equals d!object
                                  Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On e!documentid Equals n!object
                                  Join m In ds.Tables("Relation").Select("field=" & _structure.field.document.membership) On e!documentid Equals m!Object
                                  Group Join ds In ds.Tables("Date").Select("Field=" & _structure.field.chrono.DateEnd) On m!value Equals ds!object Into gs = Group From gsd In gs.DefaultIfEmpty
                                  Group Join de In ds.Tables("Date").Select("Field=" & _structure.field.chrono.DateEnd) On m!value Equals de!object Into ge = Group From ged In ge.DefaultIfEmpty
                                  Group Join x In ds.Tables("Relation").Select("field=" & _structure.field.generic.Scale) On m!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                                  Group Join xv In ds.Tables("Decimal").Select("field=" & _structure.field.quant.amount) On If(IsNothing(gxd), m!value, gxd!value) Equals xv!Object Into gm = Group From gmd In gm.DefaultIfEmpty
                                  Group Join xb In ds.Tables("Integer").Select("field=" & _structure.field.generic.BaseField) On If(IsNothing(gxd), m!value, gxd!value) Equals xb!object Into gb = Group From gbd In gb.DefaultIfEmpty
                                  Group Join xt In ds.Tables("Integer").Select("field=" & _structure.field.generic.taxable) On If(IsNothing(gxd), m!value, gxd!value) Equals xt!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                  Group Join xn In ds.Tables("ShortText") On If(IsNothing(gxd), Nothing, gxd!value) Equals xn!object Into gn = Group From gnd In gn.DefaultIfEmpty
                                  Select New Membership With {.id = e!documentid,
                                              .Name = n!value,
                                              .Account = New Account With {.id = a!value, .Name = an!value},
                                              .Employeeid = e!employeeid,
                                              .Base = If(IsNothing(gbd), 0, gbd!value),
                                              .Taxable = If(IsNothing(gtd), 0, gtd!value),
                                              .Value = If(IsNothing(gbd), 0, If(IsNothing(gmd), 0, gmd!value)),
                                              .Amount = If(IsNothing(gmd), 0, gmd!value),
                                              .Date = d!value,
                                              .DateStart = If(IsNothing(gsd), Nothing, gsd!value),
                                              .DateEnd = If(IsNothing(ged), LastDayofMonth(Today), ged!value)
                                               }).ToList

                If info.Redis <> 2 Then
                    Dim ll = (From l In Membership
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Membership")
                    RedisDb.HashSet(info.user.License + ":Membership", ll)
                End If

                Return Membership


            End If

            If info.id > 0 Then
                Dim l As New List(Of Membership)
                l.Add(JsonSerializer.Deserialize(Of Membership)(RedisDb.hashget(info.user.License + ":Membership", info.id)))
                Return l

            Else
                Dim _membership As HashEntry() = RedisDb.hashgetall(info.user.License + ":Membership")
                Return _membership.Select(Function(x) JsonSerializer.Deserialize(Of Membership)(x.Value)).ToList

            End If


        End If

        Return Nothing

    End Function

    Shared Function AsTable(info As ItemDto) As DataTable
        If IsNothing(info.user) Then
            info.user = User
        End If
        Return (From r In GetAll(info)
                Group By key = r.Employeeid Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable

    End Function
End Class
