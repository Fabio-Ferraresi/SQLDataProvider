Imports System.ComponentModel.Design
Imports System.Data
Imports System.Linq.Expressions
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis


Public Class _period
    Shared Function CheckPeriodOverlap(period As Period, info As Period) As Dictionary(Of String, Boolean)
        If Not IsNothing(period) Then
            Dim isWithin As Boolean = (info.DateStart <= period.DateStart AndAlso period.DateEnd <= info.DateEnd)

            ' Check for partial overlap
            Dim isIntersecting As Boolean = (
        (period.DateStart < info.DateEnd AndAlso period.DateEnd > info.DateStart) AndAlso
        Not (info.DateStart <= period.DateStart AndAlso period.DateEnd <= info.DateEnd) AndAlso
        Not (period.DateStart <= info.DateStart AndAlso period.DateEnd >= info.DateEnd)
    )

            ' Return results
            Return New Dictionary(Of String, Boolean) From {
                {"within", isWithin},
                {"intersecting", isIntersecting}
            }
        End If
        Return Nothing

    End Function

    Shared Function GetAll(_info As Objects.PeriodDto) As List(Of Period)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)
            If Not (RedisDb.KeyExists(_info.user.License + ":Period") And _info.Redis = 0) Then

                Dim _subperiods = New DataTable


                _subperiods = (From p In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.definition.period)
                               Join sp In ds.Tables("Relation").Select("field=" & _structure.element.Child) On p!value Equals sp!object
                               Join ps In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateStart) On sp!value Equals ps!object
                               Join pe In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateEnd) On sp!value Equals pe!object
                               Group By key = p!value Into c = Group
                               Select key, Leafs = (From g In c Select New Period With {
                                                         .id = g.sp!value,
                                                        .Name = MonthName(Month(g.ps!value)) & " " & Year(g.ps!value),
                                                        .DateStart = g.ps!value,
                                                        .DateEnd = g.pe!value,
                                                        .serial = Month(g.ps!value)
                                                        }
                                                    ).OrderBy(Function(x) x.DateEnd).ToList).CopyToDataTable

                Dim _periods = (From p In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.definition.period)
                                Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On p!value Equals n!object
                                Join sp In _subperiods On p!value Equals sp!key
                                Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On p!value Equals a!object Where If(IsNothing(_info.Account), True, a!value = _info.Account.StringId.stringidid)
                                Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                                Select New Period With {.id = p!value,
                                                    .Name = n!value,
                                                    .Account = New Account With {.id = a!value, .StringId = an!value},
                                                    .SubPeriods = sp(1),
                                                    .DateStart = .SubPeriods.FirstOrDefault.DateStart,
                                                    .DateEnd = .SubPeriods.LastOrDefault.DateEnd,
                                                    .serial = Year(.SubPeriods.FirstOrDefault.DateStart)}
                                        ).OrderBy(Function(x) x.DateEnd).ToList


                If _periods.Count = 0 Then
                    _periods = Create(_periods, _info.user)
                Else
                    If _periods.Last.DateEnd < DateSerial(Year(Today), Month(Today), 1) Then
                        _periods.Last.DateEnd = DateSerial(Year(Today), Month(Today), 1).AddMonths(1).AddDays(-1)
                        Dim svs = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}
                        SetSubPeriods(_periods.Last, _info.user)
                    End If
                End If


                If _info.Redis <> 2 Then
                    Dim pp = (From p In _periods
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Period")
                    RedisDb.HashSet(_info.user.License + ":Period", pp)
                End If

                Return _periods


            End If
        End If

        If _info.id > 0 Then
            Dim l As New List(Of Period)
            Dim p = RedisDb.hashget(_info.user.License + ":Period", _info.id)
            If p.hasvalue Then
                l.Add(JsonSerializer.Deserialize(Of Period)(p))
                Return l
            End If
        Else
            Dim _periods As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Period")
            Return _periods.Select(Function(x) JsonSerializer.Deserialize(Of Period)(x.Value)).OrderBy(Function(x) x.DateStart).ToList

        End If


        Return Nothing
    End Function

    Shared Function GetLastPeriod(info As PeriodDto) As Period

        Dim period As Period = GetAll(info).LastOrDefault
        If Not IsNothing(period) Then
            period.SubPeriods.Clear()
        End If
        Return period
    End Function
    Shared Function GetPeriod(info As PeriodDto) As Period

        Dim period As Period = GetAll(New PeriodDto With {.Redis = 0, .user = info.user}).LastOrDefault

        Return period

    End Function

    Shared Function Create(_periods As List(Of Period), _user As User)

        'Try
        Dim xml = _settings.GetDBSettings(New XmlGetDto With {.field = _structure.field.identif.setup, .user = User})
        Dim PeriodNameFormat = xml.Descendants().FirstOrDefault(Function(e) e.Attribute("name") IsNot Nothing AndAlso e.Attribute("name").Value = "PeriodName").Attribute("value").Value

        For p = Year(_user.Company.Registration.Commencement) To Year(Today)

            Dim _period = New Period
            _period.id = _data.Insert.NewObject(_user)
            _period.DateStart = DateSerial(p, If(_periods.Count = 0, Month(_user.Company.Registration.Commencement), 1), 1)
            _period.DateEnd = _period.DateStart.AddYears(1).AddDays(-1)


            If Not IsNothing(_periods.FirstOrDefault(Function(x) x.DateStart = _period.DateStart)) Then Continue For

            _period.Name = Year(_period.DateStart) & " Financial year"
            _period.Account = New Account With {.id = _account.Id("_period.finance_", _user)}
            _period.SubPeriods = New List(Of Period)

            _periods.Add(_period)

            Dim svs = New SetData With {.items = New List(Of SetDataItem), .user = _user}

            svs.items.Add(New SetDataItem With {.[Object] = _structure.cluster.definition, .Field = _structure.collection.definition.period, .Value = _period.id})
            svs.items.Add(New SetDataItem With {.[Object] = _period.id, .Field = _structure.field.chrono.datestart, .Value = _period.DateStart})
            svs.items.Add(New SetDataItem With {.[Object] = _period.id, .Field = _structure.field.chrono.dateend, .Value = _period.DateEnd})
            svs.items.Add(New SetDataItem With {.[Object] = _period.id, .Field = _structure.field.identif.account, .Value = _period.Account.id})
            svs.items.Add(New SetDataItem With {.[Object] = _period.id, .Field = _structure.field.identif.name, .Value = _period.Name})
            svs.items.Add(New SetDataItem With {.[Object] = _period.id, .Field = _structure.field.identif.account, .Value = _object.stringidid("_period.finance_")})

            _data.SaveMany(svs)

            SetSubPeriods(_period, _user)

        Next

        'Catch ex As Exception

        'End Try
        Return _periods
    End Function
    Shared Function GetPeriod(_info As Period) As Period
        If Not IsNothing(_info) Then
            If _info.id = 0 Then
                _info = (From p In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.definition.period)
                         Join ps In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateStart) On p!value Equals ps!object Where ps!value = _info.DateStart
                         Join pe In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateEnd) On p!value Equals pe!object Where pe!value = _info.DateEnd
                         Select New Period With {.id = p!value, .DateStart = ps!value, .DateEnd = pe!value}).FirstOrDefault
            Else
                _info = (From p In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.definition.period & " and value=" & _info.id)
                         Join ps In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateStart) On p!value Equals ps!object
                         Join pe In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateEnd) On p!value Equals pe!object
                         Select New Period With {.id = p!value, .DateStart = ps!value, .DateEnd = pe!value}).FirstOrDefault
            End If
        End If
        Return _info
    End Function

    Shared Sub SetSubPeriods(_period As Period, _user As User)



        For i = Month(_period.DateStart) To Month(_period.DateEnd)
            Dim svs = New SetData With {.items = New List(Of SetDataItem), .user = _user}
            Dim _subperiod = New Period
            _subperiod.id = _data.Insert.NewObject(_user)
            _subperiod.DateStart = DateSerial(Year(_period.DateStart), i, 1)
            _subperiod.DateEnd = _subperiod.DateStart.AddMonths(1).AddDays(-1)

            If Not IsNothing(_period.SubPeriods.FirstOrDefault(Function(x) x.DateStart = _subperiod.DateStart)) Then Continue For

            _subperiod.Name = MonthName(Month(_subperiod.DateStart)) & " " & Year(_subperiod.DateStart)
            _period.SubPeriods.Add(_subperiod)

            svs.items.Add(New SetDataItem With {.[Object] = _period.id, .Field = _structure.element.child, .Value = _subperiod.id})
            svs.items.Add(New SetDataItem With {.[Object] = _subperiod.id, .Field = _structure.field.chrono.datestart, .Value = _subperiod.DateStart})
            svs.items.Add(New SetDataItem With {.[Object] = _subperiod.id, .Field = _structure.field.chrono.dateend, .Value = _subperiod.DateEnd})

            _data.SaveMany(svs)

        Next

    End Sub
End Class

