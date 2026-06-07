Imports System.Data
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports StackExchange.Redis
Imports StackExchange.Redis.Role

Public Class _invoice


    Shared Function GetAll(_info As InvoiceDto, Optional _Objectid As Integer = 0)


        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If Not (RedisDb.KeyExists(_info.user.License + ":Invoice") And _info.Redis = 0) Then


                Dim details = (From r In ds.Tables("Relation").Select("field = " & _structure.element.invoicedetails)
                               Group Join i In ds.Tables("Relation").Select("field = " & _structure.field.identif.Item) On r!value Equals i!object Into gi = Group From gid In gi.DefaultIfEmpty
                               Group Join iname In ds.Tables("ShortText").Select("field = " & _structure.field.identif.name) On If(gid Is Nothing, Nothing, gid!value) Equals iname!object Into gin = Group From gind In gin.DefaultIfEmpty
                               Group Join d In ds.Tables("ShortText").Select("field = " & _structure.field.desc.description) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                               Group Join p In ds.Tables("Decimal").Select("field = " & _structure.field.quant.price) On r!value Equals p!object Into gp = Group From gpd In gp.DefaultIfEmpty
                               Group Join q In ds.Tables("Decimal").Select("field = " & _structure.field.quant.quantity) On r!value Equals q!object Into gq = Group From gqd In gq.DefaultIfEmpty
                               Group By key = r!Object Into c = Group
                               Select key, (From g In c Select New InvoiceDetail With {
                                    .id = g.r!value,
                                    .Item = If(g.gid Is Nothing, Nothing, New Product With {.id = g.gid!value, .Name = If(g.gind Is Nothing, Nothing, g.gind!value)}),
                                    .Description = If(g.gdd Is Nothing, Nothing, g.gdd!value),
                                    .Price = If(g.gpd Is Nothing, Nothing, g.gpd!value),
                                    .Quantity = If(g.gqd Is Nothing, Nothing, g.gqd!value),
                                    .Amount = .Price * .Quantity
                                }).ToList
                        ).CopyToDataTable



                Dim Finance = (From r In ds.Tables("Relation").Select("field = " & _structure.element.InvoiceFinance)
                               Join a In ds.Tables("Relation").Select("field=" & _structure.field.identif.account) On r!value Equals a!object
                               Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object
                               Join m In ds.Tables("Decimal").Select("Field=" & _structure.field.quant.amount) On a!object Equals m!object
                               Join o In ds.Tables("Integer").Select("object=" & _structure.orderlist.InvoiceFinanceAccounts) On a!value Equals o!field
                               Group Join c In ds.Tables("Relation").Select("field=" & _structure.field.identif.check & " or field=" & _structure.field.identif.receipt) On r!value Equals c!object Into gc = Group From gcd In gc.DefaultIfEmpty
                               Group Join cn In ds.Tables("ShortText").Select("field = " & _structure.field.identif.name) On If(gcd Is Nothing, Nothing, gcd!value) Equals cn!object Into grn = Group From grnd In grn.DefaultIfEmpty
                               Group Join ca In ds.Tables("Relation").Select("field=" & _structure.field.identif.account) On r!value Equals ca!object Into gan = Group From gand In gan.DefaultIfEmpty
                               Group Join can In ds.Tables("ShortText").Select("field=" & _structure.field.identif.stringid) On If(gand Is Nothing, Nothing, gand!value) Equals can!object Into gamn = Group From ganmd In gamn.DefaultIfEmpty
                               Group Join dt In ds.Tables("Date").Select("field=" & _structure.Field.chrono.Date) On If(gcd IsNot Nothing, gcd!value, 0) Equals dt!object Into gt = Group From gtd In gt.DefaultIfEmpty
                               Group Join am In ds.Tables("Decimal").Select("field=" & _structure.field.quant.amount) On If(gcd IsNot Nothing, gcd!value, 0) Equals am!object Into ga = Group From gad In ga.DefaultIfEmpty
                               Order By o!value
                               Group By key = r!Object Into c = Group
                               Select key, Fin = (From g In c Select New InvoiceFinance With {
                                    .id = g.r!value,
                                    .Account = New Account With {.id = g.a!value, .StringId = g.an!value},
                                    .Amount = Decimal.Parse(g.m!value),
                                    .Receipt = If(g.gcd Is Nothing, Nothing,
                                                                   New Receipt With {.id = g.gcd!value,
                                                                          .Name = If(g.grnd Is Nothing, Nothing, g.grnd!value),
                                                                          .Account = If(g.grnd Is Nothing, Nothing, New Account With {.id = g.gand!value, .StringId = g.ganmd!value}),
                                                                          .field = g.gcd!field,
                                                                          .Date = g.gtd!value,
                                                                          .Amount = If(g.gad Is Nothing, Nothing, g.gad!value)
                                                                   })
                                                      }).ToList
                            ).CopyToDataTable




                Dim invoices = (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.transaction & " And Field = " & _structure.collection.transaction.invoice & If(_info.id > 0, " and value=" & _info.id, Nothing))
                                Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On r!value Equals n!object
                                Group Join i In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.acronym) On r!value Equals i!object Into gi = Group From gid In gi.DefaultIfEmpty
                                Join a In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On r!value Equals a!object
                                Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object
                                Join d In ds.Tables("Date").Select("Field = " & _structure.Field.chrono.Date) On r!value Equals d!object 'Where If(User.PeriodFilter, If(IsNothing(_info.user.Period), True, d!value >= _info.user.Period.DateStart And d!value <= _info.user.Period.DateEnd), True)
                                Join f In ds.Tables("Relation").Select("field = " & _structure.Field.identif.company) On r!value Equals f!object Where f!value = User.Company.id
                                Join c In ds.Tables("Relation").Select("field = " & _structure.Field.identif.stakeholder) On r!value Equals c!object
                                Join cn In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On c!value Equals cn!object
                                Group Join tn In ds.Tables("ShortText").Select("field = " & _structure.Field.Employment.tin) On c!value Equals tn!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                Group Join Det In details On r!value Equals Det!key Into gd = Group From gdd In gd.DefaultIfEmpty
                                Group Join Fin In Finance On r!value Equals Fin!key Into gf = Group From gfd In gf.DefaultIfEmpty
                                Order By d!value
                                Select o = New Invoice With {
                                        .id = r!value,
                                        .Account = New Account With {.id = a!value, .StringId = an!value},
                                        .Name = n!value,
                                        .iName = If(gid Is Nothing, Nothing, gid!value),
                                        .Date = d!value,
                                        .Stakeholder = New Company With {.id = c!value, .Name = cn!value, .Tin = If(IsNothing(gtd), Nothing, gtd!value)},
                                        .Details = If(gdd Is Nothing, Nothing, gdd(1)),
                                        .Finance = If(gfd Is Nothing, Nothing, gfd(1)),
                                        .Summary = New InvoiceSummary With {
                                                .Total = If(gdd Is Nothing, Nothing, DirectCast(gdd(1), List(Of InvoiceDetail)).Sum(Function(x) x.Amount)),
                                                .TotalVat = .Total * 0.15,
                                                .TotalAmount = .Total + .TotalVat,
                                                .TotalWithHolding = .Total * 0.02,
                                                .Net = .TotalAmount - .TotalWithHolding
                                        }
                                    }).ToList



                If _info.Redis <> 2 Then
                    Dim pp = (From p In invoices
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Invoice")
                    RedisDb.HashSet(_info.user.License + ":Invoice", pp)
                End If
                Return invoices
            End If


            If _info.id > 0 Then
                Dim l As New List(Of Invoice)
                Dim e = RedisDb.hashget(_info.user.License + ":Invoice", _info.id)
                If e.hasvalue Then
                    Dim _invoice = JsonSerializer.Deserialize(Of Invoice)(e)
                    l.Add(_invoice)
                    Return l
                End If
            Else
                Dim _invoice As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Invoice")
                Return _invoice.Select(Function(x) JsonSerializer.Deserialize(Of Invoice)(x.Value)).ToList
            End If

            Return Nothing
        End If

        Return Nothing
    End Function

End Class
