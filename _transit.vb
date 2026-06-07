Imports System.Data
Imports System.Text.Json
Imports LinqToDB.Common
Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports StackExchange.Redis

Public Class _transit
    Shared Function GetAll(_info As GeneralDto, Optional _Objectid As Integer = 0)


        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)

            If Not (RedisDb.KeyExists(_info.user.License + ":Transit") And _info.Redis = 0) Then


                Dim Transits = (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.operations & " And Field = " & _structure.collection.operations.joborder & If(_info.id > 0, " and value=" & _info.id, Nothing))
                                Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On r!value Equals n!object
                                Join a In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On r!value Equals a!object
                                Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object
                                Join d In ds.Tables("Date").Select("Field = " & _structure.Field.chrono.Date) On r!value Equals d!object
                                Join f In ds.Tables("Relation").Select("field = " & _structure.Field.identif.company) On r!value Equals f!object Where f!value = User.Company.id
                                Join c In ds.Tables("Relation").Select("field = " & _structure.Field.identif.stakeholder) On r!value Equals c!object
                                Join cn In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On c!value Equals cn!object
                                Group Join tn In ds.Tables("ShortText").Select("field = " & _structure.Field.Employment.tin) On c!value Equals tn!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                Group Join Det In ds.Tables("xml").Select("field = " & _structure.field.transitor.operation) On r!value Equals Det!object Into gd = Group From gdd In gd.DefaultIfEmpty
                                Order By d!value
                                Select o = New Transit With {
                                        .id = r!value,
                                        .Account = New Account With {.id = a!value, .StringId = an!value},
                                        .Name = n!value,
                                        .Date = d!value,
                                        .Stakeholder = New Company With {.id = c!value, .Name = cn!value, .Tin = If(IsNothing(gtd), Nothing, gtd!value)},
                                        .xDetails = If(gdd Is Nothing, Nothing, gdd!value)
                                    }).ToList

                'Dim xd = Transits.Where(Function(x) Not IsNothing(x.xDetails)).ToList

                For Each td In Transits
                    If Not IsNothing(td.xDetails) Then
                        Dim xdoc = XDocument.Parse(td.xDetails)

                        Dim _documents As New List(Of DocumentFile)
                        For Each _d In xdoc.Element("Operation").Elements("Documents")?.Elements
                            _documents.Add(New DocumentFile With {
                                           .Account = New Account With {.StringId = _d.Attribute("type")?.Value},
                                           .Name = _d.Attribute("name")?.Value,
                                           .Date = _d.Attribute("date")?.Value,
                                           .Amount = _d.Attribute("amount")?.Value,
                                           .Currency = _d.Attribute("currency")?.Value,
                                           .Remark = _d.Attribute("remark")?.Value,
                                           .Guid = _d.Attribute("guid")?.Value
                                           })
                        Next
                        td.Documents = _documents

                        Dim _packages As New List(Of Container)
                        For Each _p In xdoc.Element("Operation").Elements("Packing").Elements("Containers").Elements
                            _packages.Add(New Container With {
                                               .id = _p.Attribute("id")?.Value,
                                               .Name = _p.Attribute("name")?.Value,
                                               .type = _p.Attribute("type")?.Value,
                                               .size = _p.Attribute("size")?.Value,
                                               .Packages = New List(Of Package)
                                               })

                            For Each _k In _p.Elements("Item")
                                _packages?.Last.Packages.Add(New Package With {
                                                                .id = _k.Attribute("id")?.Value,
                                                                .Name = _k.Attribute("name")?.Value,
                                                                .Weight = _k.Attribute("weight")?.Value,
                                                                .Packages = _k.Attribute("packages")?.Value,
                                                                .Description = _k.Attribute("description")?.Value
                                                                 })

                            Next
                        Next
                        td.Packing = _packages

                        Dim _declarations As New List(Of Declaration)

                        For Each _c In xdoc.Element("Operation").Elements("Declarations").Elements("Declaration")

                            _declarations.Add(New Declaration With {
                                               .id = _c.Attribute("id")?.Value,
                                               .Date = _c.Attribute("date")?.Value,
                                               .Name = _c.Attribute("name")?.Value,
                                               .Currency = _c.Attribute("currency")?.Value,
                                               .Exchange = _c.Attribute("exchangerate")?.Value,
                                               .CustomsTaxes = New List(Of CustomsTax),
                                               .Overhead = New List(Of Overhead)
                                               })

                            For Each _i In _c.Elements("Overhead").Elements

                                Dim _doc = _documents?.Where(Function(x) x.Account.StringId = _i.Attribute("type")?.Value).FirstOrDefault
                                If Not IsNothing(_doc) Then
                                    Dim _overhead = New Overhead With {
                                               .Type = _doc.Account.StringId,
                                               .DocName = _doc.Name,
                                               .Amount1 = If(Not (_doc.Currency.IsEmpty), _doc.Amount, 0),
                                               .Amount2 = If(.Amount1 > 0, .Amount1 * _declarations?.Last.Exchange, If(IsNothing(_i.Attribute("amount")), _doc.Amount, _i.Attribute("amount")?.Value)),
                                               .Currency = _doc.Currency
                                               }
                                    _declarations?.Last.Overhead.Add(_overhead)

                                End If
                            Next

                            For Each _k In _c.Elements("Item")

                                _declarations?.Last.CustomsTaxes.Add(New CustomsTax With {
                                                                .id = _k.Attribute("id")?.Value,
                                                                .HSCode = _k.Attribute("hscode")?.Value,
                                                                .Amount1 = _k.Attribute("amount")?.Value,
                                                                .Amount2 = .Amount1 * _declarations?.Last.Exchange,
                                                                .Overhead = New List(Of Overhead),
                                                                .Customs = New List(Of CustomsRate)
                                                                 })

                                For Each _r In _k.Elements("Tax")

                                    _declarations?.Last.CustomsTaxes.Last.Customs.Add(New CustomsRate With {
                                                                .Code = _r.Attribute("code")?.Value,
                                                                .Rate = _r.Attribute("value")?.Value,
                                                                .Name = _r.Attribute("name")?.Value
                                                                 })
                                Next
                            Next

                        Next
                        td.Declarations = _declarations

                        If _declarations.Count > 0 Then

                            For Each _d In _declarations

                                Dim _total1 = _d.CustomsTaxes.Sum(Function(y) y.Amount1)
                                Dim _total2 = _d.CustomsTaxes.Sum(Function(y) y.Amount2)

                                For Each _dc In _d.CustomsTaxes

                                    For Each _o In _d.Overhead

                                        Dim _overhead = New Overhead With {
                                                       .Type = _o.Type,
                                                       .DocName = _o.DocName,
                                                       .Amount1 = _o.Amount1 / _total1 * _dc.Amount1,
                                                       .Amount2 = _o.Amount2 / _total2 * _dc.Amount2,
                                                       .Currency = _o.Currency
                                                       }
                                        _dc.Overhead.Add(_overhead)
                                    Next


                                    Dim _base = 0
                                    Dim _amount = 0.0
                                    For Each _r In _dc.Customs

                                        Select Case _r.Code
                                            Case "01", "12", "15"
                                                _base = _dc.Amount2 + _dc.Overhead.Sum(Function(y) y.Amount2)
                                            Case "03", "05"
                                                _base = _base + _amount
                                            Case "04"
                                                _base = If(_dc.Customs.Where(Function(x) x.Code = "05")?.FirstOrDefault()?.Base, 0) + If(_dc.Customs.Where(Function(x) x.Code = "05")?.FirstOrDefault()?.Amount, 0) + If(_dc.Customs.Where(Function(x) x.Code = "12")?.FirstOrDefault()?.Amount, 0)
                                        End Select
                                        _amount = _base * _r.Rate

                                        _r.Base = _base
                                        _r.Amount = _amount
                                    Next
                                Next
                            Next
                        End If
                    End If
                Next


                If _info.Redis <> 2 Then
                    Dim pp = (From p In Transits
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Transit")
                    RedisDb.HashSet(_info.user.License + ":Transit", pp)
                End If
                Return Transits
            End If


            If _info.id > 0 Then
                Dim l As New List(Of Transit)
                Dim e = RedisDb.hashget(_info.user.License + ":Transit", _info.id)
                If e.hasvalue Then
                    Dim _invoice = JsonSerializer.Deserialize(Of Transit)(e)
                    l.Add(_invoice)
                    Return l
                End If
            Else
                Dim _invoice As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Transit")
                Return _invoice.Select(Function(x) JsonSerializer.Deserialize(Of Transit)(x.Value)).ToList
            End If

            Return Nothing
        End If

        Return Nothing
    End Function

    Shared Function GetPorts(_info As GeneralDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)
            Return (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.definition & " And Field = " & _structure.collection.definition.ports)
                    Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On r!value Equals n!object
                    Order By n!value
                    Select o = New Identity With {
                                            .id = r!value,
                                            .Name = n!value
                                        }).ToList
        End If
        Return Nothing
    End Function

    Shared Function GetAccounts(_info As GeneralDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then
            Return (From r In ds.Tables("Relation").Select("object = 10024 And Field = 1302")
                    Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.stringid) On r!value Equals n!object
                    Order By n!value
                    Select o = New Identity With {
                                            .id = r!value,
                                            .StringId = n!value
                                        }).ToList
        End If
        Return Nothing
    End Function

    Shared Function SetDocument(_info As TransitSetDto)

        If IsNothing(_info.User) Then
            _info.User = User
        End If

        If Not IsNothing(_info.User.License) Then

            Dim doc As New DocumentFile
            doc.Parentid = _info.Parentid
            doc.id = If(_info.id = 0, _data.Insert.NewObject(_info.User), _info.id)
            doc.Account = _info.Account
            doc.Name = _info.Name
            doc.Date = _info.Date
            doc.Amount = _info.Amount
            doc.Remark = _info.Remark
            doc.Status = True

            Dim svs = New List(Of SaveDto)
            svs.Add(New SaveDto With {.Object = doc.Parentid, .Field = _structure.field.document.documentation, .Value = doc.id})
            svs.Add(New SaveDto With {.Object = doc.id, .Field = _structure.field.identif.account, .Value = doc.Account.id})
            svs.Add(New SaveDto With {.Object = doc.id, .Field = _structure.field.filetype.pdf, .BValue = Convert.FromBase64String(_info.File)})
            svs.Add(New SaveDto With {.Object = doc.id, .Field = _structure.field.chrono.date, .Value = doc.Date})
            svs.Add(New SaveDto With {.Object = doc.id, .Field = _structure.field.identif.name, .Value = doc.Name})
            If doc.Amount > 0 Then svs.Add(New SaveDto With {.Object = doc.id, .Field = _structure.field.quant.amount, .Value = doc.Amount})
            If doc.Remark <> String.Empty Then svs.Add(New SaveDto With {.Object = doc.id, .Field = _structure.field.desc.note, .Value = doc.Remark})

            _data.SaveMany(svs, _info.User)

            Return doc

            'RedisDb.HashSet(_info.User.License + ":Dossier", n.id, System.Text.Json.JsonSerializer.Serialize(n).ToString)
        End If

        Return Nothing
    End Function

End Class
