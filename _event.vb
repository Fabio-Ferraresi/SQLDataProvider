Imports Microsoft.Data.Sqlite
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis
Imports Syncfusion.Pdf.Interactive
Imports System.Data
Imports System.Diagnostics.Tracing
Imports System.Drawing
Imports System.Net.Http
Imports System.Text.Json

Public Class _event

    Shared Function GetHolidays(_info As EventDto) As List(Of Objects.Event)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If IsNothing(_info.Period) Then Return Nothing

        If Not IsNothing(_info.user.License) Then


            If Not IsNothing(_structure) Then

                Dim connectionString As String = "Data Source=./Data/Sqlite/countries.db"

                Using connection As New SqliteConnection(connectionString)
                    Try
                        connection.Open()
                        Console.WriteLine("Successfully connected to the database.")

                        Dim query As String = "SELECT Relation.Value AS id, ShortText.Value, Relation_1.Value AS Expr2, ShortText_1.Value AS Expr4, ShortText_2.Value AS Expr6
                  FROM Relation INNER JOIN
                  ShortText ON Relation.Value = ShortText.Object INNER JOIN
                  Relation AS Relation_1 ON Relation.Value = Relation_1.Object INNER JOIN
                  ShortText AS ShortText_1 ON Relation_1.Value = ShortText_1.Object INNER JOIN
                  ShortText AS ShortText_2 ON Relation_1.Value = ShortText_2.Object
                  WHERE  (Relation.Value = " & _info.user.Company.Registration.Country.id & ") 
                  AND (Relation_1.Field = " & _structure.field.identif.event & ") 
                  AND (ShortText_1.Field = " & _structure.field.identif.stringid & ") 
                  AND (ShortText_2.Field = " & _structure.field.chrono.Recurrence & ")"

                        Dim Events = New List(Of Objects.Event)

                        Using command As New SqliteCommand(query, connection)
                            Using reader As SqliteDataReader = command.ExecuteReader
                                While reader.Read()
                                    For y = _info.Period.DateStart.Year To _info.Period.DateEnd.Year
                                        Dim e = New Objects.Event With {.id = reader.GetValue(2),
                                                                       .StringId = reader.GetValue(3),
                                                                       .Account = New Account With {.id = _object.stringidid("_event.holiday_"), .StringId = "_event.holiday_"},
                                                                       .Recurrence = reader.GetValue(4),
                                                                       .[Date] = GetRecurrence(.Recurrence, y)}

                                        Events.Add(e)
                                    Next
                                End While
                            End Using
                        End Using

                        Dim cevents = Events.Where(Function(X) Mid(X.Recurrence, 3, 2) = "00" And Mid(X.Recurrence, 6, 1) And 1).ToList

                        For Each cevent In cevents
                            If Mid(cevent.Recurrence, 6, 1) And 2 Then
                                Events.Add(New Objects.Event With {.StringId = "_goodfriday_", .Account = cevent.Account, .Recurrence = cevent.Recurrence, .[Date] = cevent.Date.AddDays(-2)})
                            End If

                            If Mid(cevent.Recurrence, 6, 1) And 4 Then
                                Events.Add(New Objects.Event With {.StringId = "_eastermonday_", .Account = cevent.Account, .Recurrence = cevent.Recurrence, .[Date] = cevent.Date.AddDays(1)})
                            End If
                        Next
                        Return Events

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
    Shared Function GetRecurrence(Recurrence As String, Year As Integer)
        If Not IsNothing(Recurrence) Then

            Dim cal = CInt(Mid(Recurrence, 1, 2))
            Dim Rc = CInt(Mid(Recurrence, 8, Recurrence.Length - 1))
            Dim op = CInt(Mid(Recurrence, 7, 1))
            Dim dt As New Date

            If cal = 3 Then
                dt = Hijri.GetGregorianDate(Year, CInt(Mid(Recurrence, 5, 2)), CInt(Mid(Recurrence, 3, 2)))
            Else


                If Mid(Recurrence, 3, 2) = "00" Then


                    If CInt(Mid(Recurrence, 6, 1)) And 1 Then
                        If CInt(Mid(Recurrence, 5, 1)) = 1 Then
                            dt = OrthodoxEaster.Gregorian(Year)
                        Else
                            dt = CatholicEaster.Gregorian(Year)
                        End If
                    End If
                Else
                    dt = DateSerial(Year, Mid(Recurrence, 5, 2), Mid(Recurrence, 3, 2))
                End If
            End If

            Return dt

        End If

        Return Nothing

    End Function

    Shared Function GetAll(_info As EventDto) As List(Of Objects.Event)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If IsNothing(_info.Period) Then Return Nothing

            If Not (RedisDb.KeyExists(_info.user.License + ":Events") And _info.Redis = 0) Then

                Dim Events = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.events)
                              Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!object
                              Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                              Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals s!object
                              Group Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.date) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                              Group Join f In ds.Tables("ShortText").Select("Field=" & _structure.field.chrono.recurrence) On r!value Equals f!object Into gf = Group From gfd In gf.DefaultIfEmpty
                              Group Join g In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On r!value Equals g!object Into gg = Group From ggd In gg.DefaultIfEmpty
                              Select New Objects.Event With {.id = r!value,
                                                          .Account = New Account With {.id = a!value, .StringId = an!value},
                                                          .Name = s!value,
                                                          .StringId = If(Not IsNothing(ggd), ggd!value, Nothing),
                                                          .Date = If(Not IsNothing(gdd), gdd!value, Nothing),
                                                          .Recurrence = If(Not IsNothing(gfd), gfd!value, Nothing)
                              }).ToList

                Dim ers As New List(Of Objects.Event)

                For Each e In Events.Where(Function(x) Not IsNothing(x.Recurrence))
                    For y = _info.Period.DateStart.Year To _info.Period.DateEnd.Year
                        Dim er = New Objects.Event With {.id = e.id,
                                                         .Name = e.Name,
                                                         .Account = New Account With {.id = _object.stringidid("_event.reminder_"), .StringId = "_event.reminder_"},
                                                         .Recurrence = e.Recurrence,
                                                         .[Date] = GetRecurrence(.Recurrence, y)}

                        ers.Add(er)
                    Next
                Next

                Events.AddRange(ers)
                Dim holidays = GetHolidays(_info)
                If IsNothing(holidays) Then Return Nothing
                Events.AddRange(GetHolidays(_info))

                If _info.Redis <> 2 Then
                    Dim pp = (From p In Events
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Events")
                    RedisDb.HashSet(_info.user.License + ":Events", pp)
                End If

                Return Events

            End If

            Dim _events As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Events")
            Return _events.Select(Function(x) JsonSerializer.Deserialize(Of [Event])(x.Value)).ToList

        End If
        Return Nothing
    End Function

    Shared Function GetEvents(_user As User) As List(Of TimeSheet)

        If IsNothing(_user) Then
            _user = User
        End If



        Dim eventdto = New EventDto With {.user = _user}
        Dim Events = GetAll(eventdto)

        Dim _events = New List(Of TimeSheet)

        Dim _timesheet = New TimeSheet

        For Each e In Events

            _timesheet = New TimeSheet
            _timesheet.Date = e.Date
            _timesheet.Description = e.Name
            _timesheet.Daytype = e.Account.Name
            _events.Add(_timesheet)
        Next

        Return _events.Where(Function(x) x.Daytype = "Day off").ToList

    End Function

    Shared Function GetFlat(info As EventDto) As Dictionary(Of String, Dictionary(Of String, Date))

        Dim Events = GetAll(info)
        Dim Dt As New Dictionary(Of String, Dictionary(Of String, Date))


        If Not IsNothing(Events) Then


            For Each e In Events
                If Not IsNothing(e.Recurrence) Then
                    Dim dtn As Date

                    Dim cal = Mid(e.Recurrence, 1, 2)
                    Dim Rc = CInt(Mid(e.Recurrence, 8, e.Recurrence.Length - 1))
                    Dim op = CInt(Mid(e.Recurrence, 7, 1))

                    dtn = GetRecurrence(e.Recurrence, info.Period.DateStart.Year)

                    '----------------------------------------------------------------------------------------- same recurrence multiple time in selected period
                    Dim minThisYear = DateDiff(DateInterval.Minute, dtn, DateAdd(DateInterval.Year, 1, dtn))

                    For n = 1 To CInt(minThisYear / Rc)
                        Dim dn = New Dictionary(Of String, Date)
                        If n > 1 Then
                            dn.Add(e.Name & " " & n, DateAdd(DateInterval.Minute, n * Rc, dtn))
                        Else
                            dn.Add(e.Name, dtn)

                            '---------------------------------------------------------------------Monday rest day if holiday is on sunday
                            If op = 1 Then
                                If dtn.DayOfWeek = DayOfWeek.Sunday Then
                                    dn.Add(e.Name & " Monday", DateAdd(DateInterval.Day, 1, dtn))
                                End If
                            End If

                        End If

                        If _data.GetValue(dn) >= info.Period.DateStart And _data.GetValue(dn) <= info.Period.DateEnd Then
                            If Dt.ContainsKey(e.Name) Then
                                For Each d In dn
                                    Dt(e.Name).Add(d.Key, d.Value)
                                Next
                            Else
                                Dt.Add(e.Name, dn)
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


        Return Dt.ToDictionary(Function(x) x.Key, Function(x) x.Value.OrderBy(Function(y) y.Value).ToDictionary(Function(z) z.Key, Function(z) z.Value))

    End Function


    Shared Function GetHolidays(_user As User)

        If IsNothing(_user) Then
            _user = User
        End If


        Dim Events = _user.Company.Registration.Country.Events

        Dim Dt As New Dictionary(Of String, Dictionary(Of String, Date))

        Dim Holidays = New List(Of TimeSheet)
        Dim _timesheet = New TimeSheet

        If Not IsNothing(Events) Then

            For Each e In Events

                If Not IsNothing(e.Recurrence) Then

                    Dim cal = Mid(e.Recurrence, 1, 2)
                    Dim Rc = CInt(Mid(e.Recurrence, 8, e.Recurrence.Length - 1))
                    Dim op = CInt(Mid(e.Recurrence, 7, 1))
                    Dim dtn As Date

                    If CInt(Mid(e.Recurrence, 3, 4)) = 1 Then
                        dtn = CatholicEaster.Gregorian(_user.Period.DateStart.Year)

                    ElseIf CInt(Mid(e.Recurrence, 3, 4)) = 2 Then
                        dtn = DateAdd(DateInterval.Day, -2, CatholicEaster.Gregorian(_user.Period.DateStart.Year))

                    ElseIf CInt(Mid(e.Recurrence, 3, 4)) = 3 Then
                        dtn = DateAdd(DateInterval.Day, +1, CatholicEaster.Gregorian(_user.Period.DateStart.Year))
                    Else
                        dtn = DateSerial(_user.Period.DateStart.Year, Mid(e.Recurrence, 5, 2), Mid(e.Recurrence, 3, 2))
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

                        If _data.GetValue(dn) >= _user.Period.DateStart And _data.GetValue(dn) <= _user.Period.DateEnd Then


                            _timesheet = New TimeSheet
                            _timesheet.Date = dn.GetValue
                            _timesheet.Description = dn.GetKey
                            _timesheet.Daytype = "Holiday"
                            Holidays.Add(_timesheet)

                        End If

                    Next
                Else

                    If e.Date >= _user.Period.DateStart And e.Date <= _user.Period.DateEnd Then
                        Dim dn = New Dictionary(Of String, Date)

                        '_timesheet = New TimeSheet
                        '_timesheet.Date = e.Date
                        '_timesheet.Description = e.Name
                        '_timesheet.Daytype = "Holiday"
                        'Holidays.Add(_timesheet)


                        dn.Add(e.Name, e.Date)

                        If Dt.ContainsKey(e.Account.Name) Then
                            Dt(e.Account.Name).Add(_data.GetKey(dn), _data.GetValue(dn))
                        Else
                            Dt.Add(e.Account.Name, dn)
                        End If
                    End If
                End If
            Next


            'Return Dt.ToDictionary(Function(x) x.Key, Function(x) x.Value.OrderBy(Function(y) y.Value).ToDictionary(Function(z) z.Key, Function(z) z.Value))
            Return Holidays

        End If
        Return Nothing
    End Function
End Class
