Imports System.ComponentModel.Design
Imports System.Data
Imports System.IdentityModel.Tokens.Jwt
Imports System.Net.Cache
Imports System.Net.Http
Imports System.Net.Http.Json
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports System.Security.AccessControl
Imports Microsoft.Data.Sqlite
Imports Objects
Imports ServiceStack.Script
Imports SQLDataProvider
Imports StackExchange.Redis


Public Class _statutory

    'Shared xdoc As New XDocument
    Shared Function GetStatutory(_info As RateDto) As XDocument

        If IsNothing(_info.user) Then
            _info.user = User
        End If


        If Not IsNothing(_info.user.License) Then


            If Not IsNothing(_structure) Then

                Dim connectionString As String = "Data Source=./Data/Sqlite/countries.db"

                Using connection As New SqliteConnection(connectionString)
                    Try
                        connection.Open()
                        Console.WriteLine("Successfully connected to the database.")
                        Dim query As String = "Select xml.value
                                               From Xml 
                                               WHERE (Xml.Object = " & _info.user.Company.Registration.Country.id & ") and (Xml.field = " & _structure.field.identif.statutory & ")"

                        Dim xdoc As New XDocument

                        Using command As New SqliteCommand(query, connection)
                            Using reader As SqliteDataReader = command.ExecuteReader
                                While reader.Read()
                                    xdoc = XDocument.Parse(reader.GetValue(0))
                                End While
                            End Using
                        End Using


                        Return xdoc

                    Catch ex As SqliteException
                        Console.WriteLine($"Error connecting to the database: {ex.Message}")
                        Return Nothing
                    Finally
                        connection.Close()
                        Console.WriteLine("Database connection closed.")
                    End Try
                End Using
            End If
        End If
        Return Nothing
    End Function

    Shared Function GetRate(_info As RateDto)


        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim _statutory = GetStatutory(_info)

            Dim RGroup As XElement
            RGroup = Nothing

            If Not IsNothing(_statutory) Then

                If _info.date = Date.MinValue Then

                    Dim Rates = _statutory.Descendants(_info.id).FirstOrDefault
                    Dim _rule = New List(Of Proclamation)
                    Dim n = 0
                    For Each p In Rates.Descendants("Proclamation")
                        For Each e In p.Elements
                            If e.Name = "Rules" Then
                                For Each r In p.Element("Rules").Element("Regular").Elements
                                    _rule.Add(New Proclamation With {.index = n, .[date] = Date.Parse(p.Element("Date").Value), .xe = r})
                                    n += 1
                                Next
                            ElseIf e.Name = "Group" Then
                                _rule.Add(New Proclamation With {.index = n, .[date] = Date.Parse(p.Element("Date").Value), .xe = e})
                                n += 1
                            End If
                        Next
                    Next
                    Return _rule
                End If

                For Each r As XElement In _statutory.Elements.First.Elements(_info.id).Elements
                    If r.Name = "Proclamation" Then
                        For Each i As XElement In r.Elements
                            If i.Name = "Date" Then
                                If _info.date >= Date.ParseExact(i.Value.Trim, "yyyy-MM-dd", Nothing) Then
                                    RGroup = r
                                End If
                            End If
                        Next
                    End If
                Next
            End If


            'Return GetValue(RGroup, _info)
        End If
        Return Nothing
    End Function
    'Shared Function GetValue(RGroup As XElement)
    '    Return RGroup.Descendants("Rule").First.Attribute("age")
    'End Function
    Shared Function GetValue(RGroup As XElement, info As RateDto)

        Dim cntrbs = New List(Of PayslipItem)

        If Not IsNothing(RGroup) Then

            Dim cat As XElement = RGroup

            If RGroup.Elements("Category").Count > 0 Then
                If Not IsNothing(info.category) Then
                    cat = RGroup.Elements.Where(Function(x) x.Attribute("type") = info.category).SingleOrDefault

                End If
            End If

            If cat.Elements.Count = 0 Then Return cat.ToString

            For Each r In cat.Elements

                If r.Name.LocalName = "Rules" Then

                    For Each c In r.Elements
                        If c.Name.LocalName = "Paid" Then
                            Return c
                        End If
                    Next

                ElseIf r.Name.LocalName = "Rates" Then

                    Dim p As New Dictionary(Of String, Object)

                    For Each e In r.Elements

                        Select Case e.Elements.First.Name.LocalName
                            Case "Range"

                                Return GetRange(e, info)

                            Case "Rate"
                        End Select


                        Dim rt As New Decimal


                        For Each i In e.Elements

                            If i.Name.LocalName = "Range" Then

                                'cntrbs.Add(GetRange(e, i, info))

                            ElseIf i.Name.LocalName = "Rate" Then

                                'If info.amount > 0 Then

                                If info.category = String.Empty Then

                                    Dim cntrb = New PayslipItem
                                    cntrb.Name = info.id
                                    cntrb.Base = i.Attribute("on").Value
                                    cntrb.Value = info.amount
                                    cntrb.Rate = If(IsNothing(i.Attributes("value").SingleOrDefault), 0, i.Attribute("value").Value)
                                    cntrb.Payee = e.Name.LocalName
                                    cntrb.Amount = info.amount * cntrb.Rate
                                    cntrb.Applicable = If(IsNothing(i.Attributes("applicable").SingleOrDefault), Nothing, i.Attribute("applicable").Value)
                                    cntrb.Taxable = If(IsNothing(i.Attributes("taxable").SingleOrDefault), True, i.Attribute("taxable").Value)
                                    cntrbs.Add(cntrb)
                                Else
                                    If e.Name.LocalName = info.category Then
                                        Dim aa As New Dictionary(Of String, Decimal)
                                        aa.Add(i.Attribute("on").Value, i.Attribute("value").Value)
                                        Return aa
                                    End If
                                End If
                                'End If

                                'End If

                            ElseIf i.Name.LocalName = "TDate" Then
                            'Dim rt As New Decimal
                            'Dim p As New Dictionary(Of String, Decimal)

                            For Each n As XElement In r.Elements
                                    For Each d As XElement In i.Elements
                                        If d.Name.LocalName = "Date" Then
                                            'If dt >= Date.ParseExact(d.Attribute("date").Value.Trim, "yyyy-MM-dd", Nothing) Then
                                            '    rt = CDec(d.Attribute("value").Value)
                                            'End If
                                        End If
                                    Next

                                    If info.amount = 0 Then
                                        p.Add(i.Attribute("name").Value, rt)
                                    Else
                                        p.Add(i.Attribute("name").Value, rt * info.amount)
                                    End If
                                Next

                                Return p
                            End If
                            ' Return p
                        Next
                    Next
                End If
            Next
            Return cntrbs

        End If
        Return Nothing
    End Function

    Shared Function GetRange(e As XElement, info As RateDto)

        Dim tx As Double = 0
        Dim rmin As Decimal = 0
        Dim rmax As Decimal = 0
        Dim rate As Decimal = 0

        Dim cntrbs = New List(Of PayslipItem)

        For Each i In e.Elements

            If i.Name.LocalName = "Range" Then
                Dim cntrb = New PayslipItem
                cntrb.Name = info.id
                cntrb.Payee = e.Name.LocalName

                Dim range = i.Attribute("max")
                If Not IsNothing(range) Then
                    rmax = CDec(range.Value.Trim)
                Else
                    rmax = info.amount
                End If

                rate = CDec(i.Attribute("value").Value.Trim)
                If info.amount > 0 Then

                    If info.amount > rmin Then
                        If rmax > 0 Then
                            If rmax > info.amount Then
                                tx = (info.amount - rmin) * rate
                                cntrb.Value = info.amount - rmin
                                cntrb.Rate = rate
                                cntrb.Amount = tx
                                cntrbs.Add(cntrb)
                                Exit For
                            Else
                                tx = (rmax - rmin) * rate
                                cntrb.Value = rmax - rmin
                                cntrb.Rate = rate
                                cntrb.Amount = tx '+ (rmax - rmin) * rate
                            End If

                        Else
                            tx = If(info.value, tx + (info.amount - rmin) * rate, rate)
                            cntrb.Value = info.amount - rmin
                            cntrb.Rate = rate
                            cntrb.Amount = tx + (info.amount - rmin) * rate
                        End If


                    End If
                    rmin = rmax
                    cntrbs.Add(cntrb)
                Else
                    tx = rate

                End If
            End If
        Next
        Return cntrbs.GroupBy(Function(x) x.Name).Select(Function(x) New PayslipItem With {.Name = x.First.Name, .Payee = x.First.Payee, .Value = info.amount, .Amount = x.Sum(Function(y) CDec(y.Amount)), .Slabs = x.ToList}).ToList

    End Function
End Class

