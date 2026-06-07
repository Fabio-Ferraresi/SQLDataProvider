Imports System.Data
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports StackExchange.Redis

Public Class _joborder
    Shared Function GetAll(_info As GeneralDto, Optional _Objectid As Integer = 0)


        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)

            If Not (RedisDb.KeyExists(_info.user.License + ":JobOrder") And _info.Redis = 0) Then


                Dim details = (From r In ds.Tables("Relation").Select("field = " & _structure.element.joborderdetails)
                               Group Join p In ds.Tables("Relation").Select("field = " & _structure.field.Transitor.port) On r!value Equals p!object Into gp = Group From gpd In gp.DefaultIfEmpty
                               Group Join pn In ds.Tables("ShortText").Select("field = " & _structure.field.identif.name) On If(gpd Is Nothing, Nothing, gpd!value) Equals pn!object Into gpn = Group From gpnd In gpn.DefaultIfEmpty
                               Group Join b In ds.Tables("ShortText").Select("field = " & _structure.field.Transitor.bol) On r!value Equals b!object Into gb = Group From gbd In gb.DefaultIfEmpty
                               Group Join q In ds.Tables("Decimal").Select("field = " & _structure.field.Transitor.package) On r!value Equals q!object Into gq = Group From gqd In gq.DefaultIfEmpty
                               Group Join w In ds.Tables("Decimal").Select("field = " & _structure.field.Transitor.weight) On r!value Equals w!object Into gw = Group From gwd In gw.DefaultIfEmpty
                               Group Join d In ds.Tables("Relation").Select("field = " & _structure.field.Transitor.Declaration) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                               Group Join dn In ds.Tables("ShortText").Select("field = " & _structure.field.identif.name) On If(gdd Is Nothing, Nothing, gdd!value) Equals dn!object Into gdn = Group From gdnd In gdn.DefaultIfEmpty
                               Group By key = r!Object Into c = Group
                               Select key, (From g In c Select New JobOrderDetail With {
                                    .id = g.r!value,
                                    .Description = If(g.gdd Is Nothing, Nothing, g.gdd!value)
                                }).ToList
                        ).CopyToDataTable



                Dim JobOrders = (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.operations & " And Field = " & _structure.collection.operations.joborder & If(_info.id > 0, " and value=" & _info.id, Nothing))
                                 Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On r!value Equals n!object
                                 Join a In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On r!value Equals a!object
                                 Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object
                                 Join d In ds.Tables("Date").Select("Field = " & _structure.Field.chrono.Date) On r!value Equals d!object 'Where If(User.PeriodFilter, If(IsNothing(_info.user.Period), True, d!value >= _info.user.Period.DateStart And d!value <= _info.user.Period.DateEnd), True)
                                 Join f In ds.Tables("Relation").Select("field = " & _structure.Field.identif.company) On r!value Equals f!object Where f!value = User.Company.id
                                 Join c In ds.Tables("Relation").Select("field = " & _structure.Field.identif.stakeholder) On r!value Equals c!object
                                 Join cn In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On c!value Equals cn!object
                                 Group Join tn In ds.Tables("ShortText").Select("field = " & _structure.Field.Employment.tin) On c!value Equals tn!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                 Group Join Det In details On r!value Equals Det!key Into gd = Group From gdd In gd.DefaultIfEmpty
                                 Order By d!value
                                 Select o = New JobOrder With {
                                        .id = r!value,
                                        .Account = New Account With {.id = a!value, .StringId = an!value},
                                        .Name = n!value,
                                        .Date = d!value,
                                        .Stakeholder = New Company With {.id = c!value, .Name = cn!value, .Tin = If(IsNothing(gtd), Nothing, gtd!value)},
                                        .Details = If(gdd Is Nothing, Nothing, gdd(1))
                                    }).ToList



                If _info.Redis <> 2 Then
                    Dim pp = (From p In JobOrders
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":JobOrder")
                    RedisDb.HashSet(_info.user.License + ":JobOrder", pp)
                End If
                Return JobOrders
            End If


            If _info.id > 0 Then
                Dim l As New List(Of JobOrder)
                Dim e = RedisDb.hashget(_info.user.License + ":JobOrder", _info.id)
                If e.hasvalue Then
                    Dim _invoice = JsonSerializer.Deserialize(Of JobOrder)(e)
                    l.Add(_invoice)
                    Return l
                End If
            Else
                Dim _invoice As HashEntry() = RedisDb.hashgetall(_info.user.License + ":JobOrder")
                Return _invoice.Select(Function(x) JsonSerializer.Deserialize(Of JobOrder)(x.Value)).ToList
            End If

            Return Nothing
        End If

        Return Nothing
    End Function
End Class
