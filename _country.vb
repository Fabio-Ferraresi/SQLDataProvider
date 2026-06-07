Imports System.Data
Imports System.Data.SQLite
Imports System.Net.Http
Imports System.Net.Http.Json
Imports LinqToDB

Imports Objects

Public Class _country


    'Shared Function GetHolidays(info As CountryDto)

    '    If Not IsNothing(_structure) Then

    '        Dim connectionString As String = "Data Source=./Data/Sqlite/countries.db"

    '        Using connection As New SQLiteConnection(connectionString)
    '            Try
    '                connection.Open()
    '                Console.WriteLine("Successfully connected to the database.")

    '                Dim query As String = "SELECT Relation.Value AS id, ShortText.Value, Relation_1.Value AS Expr2, ShortText_1.Value AS Expr4, ShortText_2.Value AS Expr6, Relation_2.Value AS Expr8, ShortText_3.Value AS Expr3
    '              FROM Relation INNER JOIN
    '              ShortText ON Relation.Value = ShortText.Object INNER JOIN
    '              Relation AS Relation_1 ON Relation.Value = Relation_1.Object INNER JOIN
    '              ShortText AS ShortText_1 ON Relation_1.Value = ShortText_1.Object INNER JOIN
    '              ShortText AS ShortText_2 ON Relation_1.Value = ShortText_2.Object INNER JOIN
    '              Relation AS Relation_2 ON Relation_1.Value = Relation_2.Object INNER JOIN
    '              ShortText AS ShortText_3 ON Relation_2.Value = ShortText_3.Object
    '              WHERE  (Relation.Value = " & info.Country.id & ") 
    '              AND (Relation_1.Field = " & _structure.field.identif.event & ") 
    '              AND (ShortText_1.Field = " & info.Language & ") 
    '              AND (ShortText_2.Field = " & _structure.field.chrono.Recurrence & ")
    '              AND (Relation_2.Field = " & _structure.field.identif.account & ") AND (ShortText_3.Field = " & info.Language & ")"

    '                Dim Events = New List(Of Objects.Event)

    '                Using command As New SQLiteCommand(query, connection)
    '                    Using reader As SQLiteDataReader = command.ExecuteReader
    '                        While reader.Read()

    '                            Dim e = New Objects.Event With {.id = reader.GetValue(2),
    '                                                                   .Name = reader.GetValue(3),
    '                                                                   .Account = New Account With {.id = reader.GetValue(5), .Name = reader.GetValue(6)},
    '                                                                   .Recurrence = reader.GetValue(4),
    '                                                                   .[Date] = GetRecurrence(.Recurrence, info.Period.DateStart.Year)}

    '                            Events.Add(e)

    '                            '---------------------------------------------------------------------Monday rest day if holiday is on sunday
    '                            If CInt(Mid(e.Recurrence, 7, 1)) = 1 Then
    '                                If e.Date.DayOfWeek = DayOfWeek.Sunday Then

    '                                    Events.Add(New Objects.Event With {.id = e.id,
    '                                                                   .Name = e.Name & " Monday",
    '                                                                   .Account = e.Account,
    '                                                                   .Recurrence = e.Recurrence,
    '                                                                   .[Date] = DateAdd(DateInterval.Day, 1, e.Date)})

    '                                End If
    '                            End If
    '                        End While
    '                    End Using
    '                End Using


    '                Return Events

    '            Catch ex As SQLiteException
    '                Console.WriteLine($"Error connecting to the database: {ex.Message}")
    '                Return Nothing
    '            Finally
    '                connection.Close()
    '                Console.WriteLine("Database connection closed.")
    '            End Try
    '        End Using
    '    End If
    '    Return Nothing
    'End Function
    Shared Function GetRecurrence(Recurrence As String, Year As Integer)
        If Not IsNothing(Recurrence) Then

            Dim cal = Mid(Recurrence, 1, 2)
            Dim Rc = CInt(Mid(Recurrence, 8, Recurrence.Length - 1))
            Dim op = CInt(Mid(Recurrence, 7, 1))
            Dim dt As New Date

            If CInt(Mid(Recurrence, 3, 4)) = 1 Then
                dt = CatholicEaster.Gregorian(Year)

            ElseIf CInt(Mid(Recurrence, 3, 4)) = 2 Then
                dt = DateAdd(DateInterval.Day, -2, CatholicEaster.Gregorian(Year))

            ElseIf CInt(Mid(Recurrence, 3, 4)) = 3 Then
                dt = DateAdd(DateInterval.Day, +1, CatholicEaster.Gregorian(Year))
            Else
                dt = DateSerial(Year, Mid(Recurrence, 5, 2), Mid(Recurrence, 3, 2))
            End If

            Return dt

        End If

        Return Nothing
    End Function
    'Shared Function GetHoliday(_user As User)

    '    Dim _httpClient = New HttpClient
    '    Dim _payload = New CountryDto With {.Country = _user.Company.Registration.Country, .Language = _user.Language, .Period = _user.Period}
    '    Dim response As HttpResponseMessage = _httpClient.PostAsJsonAsync(GetClaimValue(_connections(User.License), "Subscribers") & "/Statutory/Holidays", _payload).Result
    '    Return Task.FromResult(response.Content.ReadAsStringAsync().Result).Result



    'End Function
    Shared Function GetAll(info As CountryDto)

        If Not IsNothing(ds) Then

            Dim _events As New DataTable
            _events = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.country)
                       Join e In ds.Tables("Relation").Select("Field=" & _structure.field.identif.event) On r!value Equals e!object
                       Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On e!value Equals a!object
                       Join an In ds.Tables("ShortText").Select("Field=" & info.Language) On a!value Equals an!object
                       Join n In ds.Tables("ShortText").Select("Field=" & info.Language) On e!value Equals n!object
                       Join d In ds.Tables("ShortText").Select("Field=" & _structure.field.chrono.Recurrence) On e!value Equals d!object
                       Group By key = r!value Into c = Group
                       Select key, Leafs = (From g In c Select New Objects.Event With {.id = g.n!object,
                                                               .Name = g.n!value,
                                                               .Account = New Account With {.id = g.a!value, .Name = g.an!value},
                                                               .Recurrence = g.d!value
                                                               }).ToList).CopyToDataTable
            If IsNothing(info.Country) Then
                'If info.Country.id = 0 Then

                Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.country)
                        Join s In ds.Tables("ShortText").Select("Field=" & info.Language & If(IsNothing(info.Country), Nothing, " and value='" & info.Country.Name & "'")) On r!value Equals s!object
                        Group Join e In _events On r!value Equals e!key Into ge = Group From ged In ge.DefaultIfEmpty
                        Select New Country With {.id = r!value, .Name = s!value,
                                                 .Events = If(Not IsNothing(ged), ged(1), Nothing)
                                                }).ToList
            Else

                Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.country & If(info.Country.id = 0, Nothing, " and value=" & info.Country.id))
                        Join s In ds.Tables("ShortText").Select("Field=" & info.Language) On r!value Equals s!object
                        Group Join e In _events On r!value Equals e!key Into ge = Group From ged In ge.DefaultIfEmpty
                        Select New Country With {.id = r!value, .Name = s!value,
                                                 .Events = If(Not IsNothing(ged), ged(1), Nothing)
                                                }).ToList


                'End If
            End If
        End If

        Return Nothing

    End Function
    Shared Function GetFlat(info As CountryDto) As Dictionary(Of String, Dictionary(Of String, Date))

        Dim Events = GetAll(info)
        Dim Dt As New Dictionary(Of String, Dictionary(Of String, Date))


        If Not IsNothing(Events) Then
            For Each c In Events
                If Not IsNothing(c.events) Then
                    For Each e In c.events

                        If Not IsNothing(e.Recurrence) Then

                            Dim cal = Mid(e.Recurrence, 1, 2)
                            Dim Rc = CInt(Mid(e.Recurrence, 8, e.Recurrence.Length - 1))
                            Dim op = CInt(Mid(e.Recurrence, 7, 1))
                            Dim dtn As Date

                            If CInt(Mid(e.Recurrence, 3, 4)) = 1 Then
                                dtn = CatholicEaster.Gregorian(info.Period.DateStart.Year)

                            ElseIf CInt(Mid(e.Recurrence, 3, 4)) = 2 Then
                                dtn = DateAdd(DateInterval.Day, -2, CatholicEaster.Gregorian(info.Period.DateStart.Year))

                            ElseIf CInt(Mid(e.Recurrence, 3, 4)) = 3 Then
                                dtn = DateAdd(DateInterval.Day, +1, CatholicEaster.Gregorian(info.Period.DateStart.Year))
                            Else
                                dtn = DateSerial(info.Period.DateStart.Year, Mid(e.Recurrence, 5, 2), Mid(e.Recurrence, 3, 2))
                            End If

                            Dim minThisYear = DateDiff(DateInterval.Minute, dtn, DateAdd(DateInterval.Year, 1, dtn))

                            For n = 1 To CInt(minThisYear / Rc)
                                Dim dn = New Dictionary(Of String, Date)
                                If n > 1 Then
                                    dn.Add(e.Name & " " & n, DateAdd(DateInterval.Minute, n * Rc, dtn))
                                Else
                                    dn.Add(e.Name, dtn)
                                    If op = 1 Then
                                        If dtn.DayOfWeek = DayOfWeek.Sunday Then
                                            dn.Add(e.Name & " Monday", DateAdd(DateInterval.Day, 1, dtn))
                                        End If
                                    End If

                                End If

                                If _data.GetValue(dn) >= info.Period.DateStart And _data.GetValue(dn) <= info.Period.DateEnd Then
                                    If Dt.ContainsKey(c.Name) Then
                                        For Each d In dn
                                            Dt(c.Name).Add(d.Key, d.Value)
                                        Next
                                        ' Dt(c.Name).Add(_data.GetKey(dn), _data.GetValue(dn))
                                    Else
                                        Dt.Add(c.Name, dn)
                                    End If
                                End If

                            Next
                        Else

                            If e.Date >= info.Period.DateStart And e.Date <= info.Period.DateEnd Then
                                Dim dn = New Dictionary(Of String, Date)
                                dn.Add(e.Name, e.Date)
                                If Dt.ContainsKey(e.Account.Name) Then
                                    Dt(e.Account.Name).Add(_data.GetKey(dn), _data.GetValue(dn))
                                Else
                                    Dt.Add(e.Account.Name, dn)
                                End If
                            End If
                        End If
                    Next
                End If

            Next
            Return Dt.ToDictionary(Function(x) x.Key, Function(x) x.Value.OrderBy(Function(y) y.Value).ToDictionary(Function(z) z.Key, Function(z) z.Value))


        End If
        Return Nothing
    End Function

End Class
