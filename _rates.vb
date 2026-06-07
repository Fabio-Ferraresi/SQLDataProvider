Imports System.Data
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports Microsoft.Extensions.Caching.Hybrid
Imports Objects
Imports ServiceStack.Text.Common
Imports SQLDataProvider


Public Class _rates

    Shared xdoc As New XDocument

    'Shared Function Upload(info As XmlUploadDto)
    '    xdoc = XDocument.Load(info.Filename)
    '    Dim cmp As New List(Of SaveDto)
    '    cmp.Add(New SaveDto With {.[Object] = info.id, .Field = _structure.field.identif.statutory, .Value = xdoc.ToString, .Table = _structure.DataType.Xml, .Unique = True})
    '    _data.Save(cmp)

    '    Return True
    'End Function

    Shared Function GetStatutory(info As RateDto)

        If info.Country.id = 0 Then

            Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.country)
                    Join s In ds.Tables("ShortText").Select(If(IsNothing(info.Country.Name), Nothing, "value='" & info.Country.Name & "'")) On r!value Equals s!object
                    Join x In ds.Tables("xml").Select("Field=" & _structure.Field.identif.statutory) On r!value Equals x!object
                    Select x!value).SingleOrDefault
        Else

            Return (From x In ds.Tables("xml").Select("object=" & info.Country.id & " and field=" & _structure.Field.identif.statutory)
                    Select x!value).SingleOrDefault

        End If
        Return Nothing
    End Function

    Shared Function GetRate(info As RateDto)

        Dim rates = GetStatutory(info)
        If IsNothing(rates) Then Return Nothing

        Dim RGroup As XElement
        RGroup = Nothing

        If Not IsNothing(rates) Then
            If xdoc.Elements.Count = 0 Then
                xdoc = XDocument.Parse(rates)
            End If

            If info.date = Date.MinValue Then Return xdoc.Elements.First.Element(info.id).ToString

            For Each r As XElement In xdoc.Elements.First.Elements(info.id).Elements
                If r.Name = "Proclamation" Then
                    For Each i As XElement In r.Elements
                        If i.Name = "Date" Then
                            If info.date >= Date.ParseExact(i.Value.Trim, "yyyy-MM-dd", Nothing) Then
                                RGroup = r
                            End If
                        End If
                    Next
                End If
            Next
        End If

        If info.amount = 0 Then
            If IsNothing(RGroup) Then Return Nothing
            Return RGroup.ToString
        Else
            Return GetRange(info.amount, RGroup, info.date, info.category, info.value)

        End If
        Return Nothing
    End Function

    Shared Function GetDBRates()
        ' * ---------------------------------------------------------------------------------------------
        ' * Fabio 2023-03-04 - 30
        If Not IsNothing(User.License) Then

            If Not RedisDb.KeyExists(User.License + ":Statutory") Then

                Dim statutory = (From r In ds.Tables("Relation").Select("object=" & User.Company.id & " and field=" & _structure.field.identif.settings)
                                 Join s In ds.Tables("Xml").Select("field=" & _structure.field.identif.statutory) On r!value Equals s!object
                                 Select s!value).SingleOrDefault


                RedisDb.StringSet(User.License + ":Statutory", statutory, TimeSpan.FromHours(18))

                Return statutory
            Else

                Return RedisDb.StringGet(User.License + ":Statutory").ToString

            End If


        End If
        Return Nothing
    End Function
    Shared Function GetAllRates(Rate As String, dt As Date)
        'Upload("D:\Aruti\FoxData\rates.xml")
        If dt = DateTime.MinValue Then dt = Today
        Return GetRates(Rate, dt).ToString
    End Function
    Shared Function GetRates(_element As String, dt As Date) As XElement
        ' * ---------------------------------------------------------------------------------------------
        ' * Fabio 2023-03-04 - 10
        Dim rates = GetDBRates()

        Dim RGroup As XElement
        RGroup = Nothing

        If Not IsNothing(rates) Then
            If xdoc.Elements.Count = 0 Then
                xdoc = XDocument.Parse(rates)
            End If

            For Each r As XElement In xdoc.Elements.First.Elements(_element).Elements
                If r.Name = "Proclamation" Then
                    For Each i As XElement In r.Elements
                        If i.Name = "Date" Then
                            If dt >= Date.ParseExact(i.Value.Trim, "yyyy-MM-dd", Nothing) Then
                                RGroup = r
                            End If
                        End If
                    Next
                End If
            Next
        End If
        Return RGroup
    End Function

    Shared Function GetRate(amount As Decimal, Rate As String, dt As Date, Optional Category As String = Nothing, Optional Value As Boolean = False)
        If dt = DateTime.MinValue Then dt = Today
        Return GetRange(amount, GetRates(Rate, dt), dt, Category, Value)
    End Function

    Shared Function GetRange(amount As Decimal, RGroup As XElement, dt As Date, Category As String, Value As Boolean)

        Dim tx As Double = 0
        Dim rmin As Decimal = 0
        Dim rmax As Decimal = 0
        Dim rate As Decimal = 0

        If Not IsNothing(RGroup) Then

            Dim cat As XElement = RGroup

            If RGroup.Elements("Category").Count > 0 Then
                If Not IsNothing(Category) Then
                    cat = RGroup.Elements.Where(Function(x) x.Attribute("type") = Category).SingleOrDefault

                End If
            End If

            If cat.Elements.Count = 0 Then Return cat.ToString

            For Each r In cat.Elements

                If r.Name.LocalName = "Range" Then

                    Dim range = r.Attribute("max")
                    If Not IsNothing(range) Then
                        rmax = CDec(range.Value.Trim)
                    Else
                        rmax = amount
                    End If

                    rate = CDec(r.Attribute("value").Value.Trim)
                    If amount > 0 Then
                        If amount > rmin Then
                            If rmax > 0 Then
                                If rmax > amount Then
                                    tx = If(Value, tx + (amount - rmin) * rate, rate)
                                Else
                                    tx = If(Value, tx + (rmax - rmin) * rate, rate)
                                End If

                            Else
                                tx = If(Value, tx + (amount - rmin) * rate, rate)
                            End If
                        End If
                        rmin = rmax
                    Else
                        tx = rate

                    End If

                ElseIf r.Name.LocalName = "TRates" Then
                    Dim rt As New Decimal
                    Dim p As New Dictionary(Of String, Decimal)

                    For Each i As XElement In r.Elements
                        For Each d As XElement In i.Elements
                            If d.Name.LocalName = "Date" Then
                                If dt >= Date.ParseExact(d.Attribute("date").Value.Trim, "yyyy-MM-dd", Nothing) Then
                                    rt = CDec(d.Attribute("value").Value)
                                End If
                            End If
                        Next

                        If amount = 0 Then
                            p.Add(i.Attribute("name").Value, rt)
                        Else
                            p.Add(i.Attribute("name").Value, rt * amount)
                        End If
                    Next

                    Return p

                ElseIf r.Name.LocalName = "Rates" Then
                    Dim rt As New Decimal
                    Dim p As New Dictionary(Of String, Object)

                    For Each i As XElement In r.Elements
                        Dim l As New Dictionary(Of Decimal, Decimal)

                        If i.Elements.First.Name.LocalName = "Rate" Then
                            Dim aa As New Dictionary(Of String, Decimal)
                            aa.Add(i.Elements.First.Attribute("on").Value, i.Elements.First.Attribute("value").Value)
                            p.Add(i.Name.LocalName, aa)
                        End If

                        For Each d As XElement In i.Elements
                            If d.Name.LocalName = "Range" Then
                                rt = CDec(d.Attribute("value").Value)

                                If p.ContainsKey(i.Name.LocalName) Then
                                    p(i.Name.LocalName).Add(d.Attribute("max").Value, rt)
                                Else
                                    If IsNothing(d.Attribute("max")) Then
                                        l.Add(24, rt)
                                    Else
                                        l.Add(d.Attribute("max").Value, rt)
                                    End If

                                    p.Add(i.Name.LocalName, l)
                                End If
                            End If
                        Next
                    Next

                    Return p

                ElseIf r.Name.LocalName = "Rules" Then
                    Dim p As New Dictionary(Of String, String)
                    For Each i As XElement In r.Elements
                        p.Add(i.Attribute("name").Value, i.Attribute("value").Value)
                    Next
                    Return p

                End If
            Next
        End If

        Return tx

    End Function


    Shared Function GetRange(_info As RatesDto)

        Dim tx As Double = 0
        Dim rmin As Decimal = 0
        Dim rmax As Decimal = 0
        Dim rate As Decimal = 0

        Dim _rule As List(Of Proclamation)
        Dim _rate As New Settings
        Dim p = New List(Of PayslipItem)

        Dim taxes = New Dictionary(Of String, List(Of Decimal))

        taxes.Add("Taxable", New List(Of Decimal) From {_info.payslip.Summary.Taxable})
        taxes.Add("Salary", New List(Of Decimal) From {_info.payslip.Summary.BasicSalary})

        _rule = _info.rule(_info.category)

        _rule.Add(New Proclamation With {.date = Today})


        For i = 0 To _rule.Count - 1
            If _rule(i).date <= _info.payslip.Period.DateStart Then
                Dim pp = _period.CheckPeriodOverlap(_info.payslip.Period, New Period With {.DateStart = _rule(i).date, .DateEnd = _rule(i + 1).date})
                If Not IsNothing(pp) Then
                    If pp("within") Then
                        _rate.Name = _info.category
                        _rate.xml = _rule(i).xe.ToString
                        Exit For
                    End If
                End If

            End If
        Next
        Dim item
        If Not IsNothing(_rate.xml) Then

            'For Each _group In XElement.Parse(_rate.xml)
            p = New List(Of PayslipItem)
            For Each _set In XElement.Parse(_rate.xml).Elements

                item = _set.Attribute("payee").Value

                For Each v In taxes(_set.Attribute("base"))
                    _info.amount = v

                    Select Case _set.Attribute("method").Value

                        Case "Progressive"
                            Dim base = _info.amount
                            For Each r In _set.Elements

                                Dim range = r.Attribute("max")
                                If Not IsNothing(range) Then
                                    rmax = CDec(range.Value.Trim)
                                Else
                                    rmax = _info.amount
                                End If

                                rate = CDec(r.Attribute("value").Value.Trim)
                                If _info.amount > 0 Then
                                    If _info.amount > rmin Then
                                        If rmax > 0 Then
                                            If rmax > _info.amount Then
                                                tx = If(_info.value, tx + (_info.amount - rmin) * rate, rate)
                                            Else
                                                tx = If(_info.value, tx + (rmax - rmin) * rate, rate)
                                            End If

                                        Else
                                            tx = If(_info.value, tx + (_info.amount - rmin) * rate, rate)
                                        End If
                                    End If
                                    rmin = rmax
                                Else
                                    tx = rate
                                End If
                            Next
                            p.Add(New PayslipItem With {.Group = "_tax.salary_", .Stringid = _info.Stringid, .Name = _rate.Name, .Payee = item, .Amount = tx, .Base = base})

                        Case "Transitory"
                            If _person.GetAge(_info.payslip.Employee.Person.id) < CInt(_info.rule("Retirement").First.xe.FirstAttribute.Value) Then
                                For Each r In _set.Elements
                                    If CDate(r.Attribute("date")) < _info.payslip.Period.DateStart Then
                                        rate = CDec(r.Attribute("value").Value)
                                        tx = rate * If(_info.amount = 0, 1, _info.amount)
                                    End If
                                Next
                            End If
                            p.Add(New PayslipItem With {.Group = "_tax.pension_", .Stringid = _info.Stringid, .Name = _rate.Name, .Payee = item, .Amount = tx, .Rate = rate, .Base = _info.amount})

                        Case "FixedRate"
                            'For Each r In _set.Elements
                            '    If CDate(r.Attribute("date")) < _info.payslip.Period.DateStart Then
                            '        tx = CDec(r.Attribute("value").Value) * If(_info.amount = 0, 1, _info.amount)
                            '    End If
                            'Next
                            'p.Add(New PayslipItem With {.Name = _rate.Name, .Payee = item, .Amount = tx})
                    End Select



                Next
            Next
            'Next


        End If


        Return p

    End Function

End Class
