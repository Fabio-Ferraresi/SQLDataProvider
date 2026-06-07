Imports System.ComponentModel.Design
Imports System.Data
Imports System.Net
Imports System.Reflection
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports Objects
Imports ServiceStack
Imports ServiceStack.Text.Common
Imports SQLitePCL
Imports StackExchange.Redis

Public Class _leave
    Shared Function GetRequest(_info As AbsenceDto) As List(Of LeaveRequest)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then
            Return (From r In ds.Tables("Relation").Select("Field=" & _structure.field.Document.Leaves)
                    Join e In ds.Tables("Relation").Select("Field=" & _structure.field.identif.employee) On r!value Equals e!object Where If(IsNothing(_info.Employee), True, e!value = _info.Employee.id)
                    Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!object
                    Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                    Join ds In ds.Tables("Date").Select("Field=" & _structure.field.chrono.datestart) On r!value Equals ds!object
                    Join de In ds.Tables("Date").Select("Field=" & _structure.field.chrono.dateend) On r!value Equals de!object
                    Select New LeaveRequest With {.id = r!value,
                                                          .Account = New Account With {.id = a!value, .StringId = an!value},
                                                          .Employee = New Employee With {.id = e!value},
                                                          .Period = New Period With {.DateStart = ds!value, .DateEnd = de!value}
                                                         }).ToList

        End If
        Return Nothing
    End Function
    Shared Function Getleaves(_info As AbsenceDto) As List(Of Leave)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then



            If IsNothing(_info.Employee) Then
                _info.Employees = _employee.GetAll(New EmployeeDto With {.Info = 2, .Contract = New ContractDto With {.ContractInfo = 1}, .Redis = 2, .user = _info.user})
            End If

            Dim _request = GetRequest(_info)

            Dim _absences As List(Of Absence) = GetAll(_info)

            Dim _leaves = New List(Of Leave)

            For Each e In _info.Employees.Where(Function(x) x.Active)

                _info.Employee = e

                Dim _leave = GetDays(_info)

                _leave.Employee = e
                _leave.Absences = _absences.Where(Function(x) x.EnployeeId = e.id).ToList

                Dim leavescount = _leave.Absences.Where(Function(prop) prop.Event Is Nothing AndAlso prop.Date.DayOfWeek <> DayOfWeek.Saturday AndAlso prop.Date.DayOfWeek <> DayOfWeek.Sunday) _
                                    .GroupBy(Function(prop) New With {Key .Year = prop.Date.Year, Key .StringId = prop.Account.StringId}) _
                                    .Select(Function(group) New Days With {.yy = group.Key.Year, .Used = group.Count()}) _
                                    .ToList()

                For Each d In _leave.Days

                    Dim tkn = leavescount.FirstOrDefault(Function(x) x.yy = d.yy)
                    If tkn IsNot Nothing Then
                        d.Used = tkn.Used
                        d.Balance = d.Accrued - d.Used
                    End If

                Next

                Dim taken = _leave.Days.Skip(Math.Max(0, leavescount.Count - 2)).Take(2).ToList()

                _leave.Request = If(IsNothing(_request), Nothing, _request?.FirstOrDefault(Function(x) x.Employee.id = e.id))
                _leave.Accrued = taken.Sum(Function(x) x.Accrued)
                _leave.Used = taken.Sum(Function(x) x.Used)
                _leave.Balance = taken.Sum(Function(x) x.Balance)
                _leave.ActualAccrued = _leave.Balance

                If Not IsNothing(_leave.Request) Then
                    Dim holidays = _event.GetHolidays(New EventDto With {.user = _info.user, .Period = _leave.Request.Period, .Redis = 2})

                    Dim dd = _leave.Request.Period.DateStart
                    For d = 1 To DateDiff(DateInterval.Day, _leave.Request.Period.DateStart, _leave.Request.Period.DateEnd) + 1
                        Dim eventOnDate = holidays?.FirstOrDefault(Function(x) x.Date = dd)
                        If eventOnDate?.Account.StringId = "_event.holiday_" Then
                            _leave.Request.ActualDays -= 1
                            _leave.ActualAccrued += 1
                        End If

                        If dd.DayOfWeek = dd.DayOfWeek = DayOfWeek.Saturday Or dd.DayOfWeek = DayOfWeek.Sunday Then
                            _leave.Request.ActualDays -= 1
                            _leave.ActualAccrued += 1
                        End If
                        _leave.Request.ActualDays += 1
                        dd = dd.AddDays(1)
                    Next

                    dd = _leave.Request.Period.DateEnd.AddDays(1)
                    For d = 1 To _leave.Balance
                        Dim eventOnDate = holidays?.FirstOrDefault(Function(x) x.Date = dd)
                        If eventOnDate?.Account.StringId = "_event.holiday_" Then
                            _leave.ActualAccrued += 1
                        End If
                        If dd.DayOfWeek = dd.DayOfWeek = DayOfWeek.Saturday Or dd.DayOfWeek = DayOfWeek.Sunday Then
                            _leave.ActualAccrued += 1
                        End If
                        dd = dd.AddDays(1)
                    Next


                End If





                _leaves.Add(_leave)
            Next





            Return _leaves
        End If
        Return Nothing
    End Function

    Shared Function GetDays(_info As AbsenceDto) As Leave

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If IsNothing(_info.Employee.Contract) Then
                _info.Employee.Contract = _contract.GetAll(New ContractDto With {.Employeeid = _info.Employee.id, .user = _info.user, .Redis = 2}).OrderBy(Function(x) x.DateStart).ToList
            End If


            'Dim _leaves = New List(Of Leaves)
            Dim _lv = New Leave
            Dim _rule As List(Of Proclamation) = _statutory.GetRate(New RateDto With {.id = "AnnualLeave", .user = _info.user})
            _rule.Add(New Proclamation With {.index = _rule.LastOrDefault.index + 1, .[date] = DateSerial(Today.Year, 12, 31).AddDays(1), .xe = Nothing})

            For Each c In _info.Employee.Contract.GroupBy(Function(x) x.Employee.id).ToDictionary(Function(g) g.Key, Function(g) g.OrderBy(Function(x) x.DateStart).ToList())

                If IsNothing(c.Value.Last.DateEnd) Then
                    c.Value.Last.DateEnd = DateSerial(Today.Year, 12, 31)
                End If



                Dim _cStart = c.Value.First.DateStart

                _lv.Employee = c.Value.First.Employee
                _lv.Days = New List(Of Days)

                Dim a = FindIndexBetween(_rule.Select(Function(x) x.date).ToList, DateAdd(DateInterval.Day, 1, _cStart))

                If Not IsNothing(a.Item1) Then

                    Dim pattern As String = "(\d+)([a-zA-Z]+)"
                    Dim match As Match = Regex.Match(_rule(a.Item1).xe.Attribute("leave").Value, pattern)
                    Dim _every As Match = Regex.Match(_rule(a.Item1).xe.Attribute("every").Value, pattern)

                    Dim _ruleds = _rule.Where(Function(x) x.index = a.Item1).First.date
                    Dim _rulede = _rule.Where(Function(x) x.index = a.Item2).First.date
                    Dim yy = 0

                    For y = _cStart.Year To CDate(c.Value.Last.DateEnd).Year
                        Dim accrued = 0

                        yy += 1

                        If yy > 1 Then _cStart = DateSerial(y, 1, 1)
                        Dim _cEnd = DateSerial(y, 12, 31)

                        While _cStart < _rulede

                            Dim entitled = (match.Groups(1).Value + If(yy = 1, 0, (yy / _every.Groups(1).Value))) / 365
                            accrued = (If(_rulede < _cEnd, _rulede, _cEnd) - _cStart).Days
                            _lv.Days.Add(New Days With {.yy = Year(_cStart), .Accrued = accrued * entitled})

                            _cStart = _cStart.AddDays(accrued)

                            If _rulede > _cEnd Then Exit While

                            match = Regex.Match(_rule(a.Item1 + 1).xe.Attribute("leave").Value, pattern)
                            _every = Regex.Match(_rule(a.Item1 + 1).xe.Attribute("every").Value, pattern)
                            _ruleds = _rule.Where(Function(x) x.index = a.Item1).First.date
                            _rulede = _rule.Where(Function(x) x.index = a.Item2 + 1).First.date
                        End While
                    Next
                End If
                '_leaves.Add(_lv)
            Next

            Return _lv
        End If
        Return Nothing
    End Function

    Public Shared Function GetCurrentProclamation(_rule As List(Of Proclamation), _splitdate As Date)
        Dim a = FindIndexBetween(_rule.Select(Function(x) x.date).ToList, DateAdd(DateInterval.Day, 1, _splitdate))
        If Not IsNothing(a.Item1) Then

            Dim pattern As String = "(\d+)([a-zA-Z]+)"
            Dim match As Match = Regex.Match(_rule(a.Item1).xe.Attribute("leave").Value, pattern)
            Dim _every As Match = Regex.Match(_rule(a.Item1).xe.Attribute("every").Value, pattern)

            Dim _ruleds = _rule.Where(Function(x) x.index = a.Item1).First.date
            Dim _rulede = _rule.Where(Function(x) x.index = a.Item2).First.date
            Return New Period With {.DateStart = _ruleds, .DateEnd = _rulede}
        End If
        Return Nothing
    End Function

    Shared Function GetLeaveRules(_info As RateDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then
            Dim leave = New StatutoryLeave

            Dim rt As New RateDto
            rt.id = "AnnualLeave"
            rt.amount = 1
            rt.Country = New Country With {.id = _info.user.Company.Registration.Country.id}
            rt.date = If(_info.user.Period.DateStart = Date.MinValue, Today, _info.user.Period.DateStart)
            rt.user = _info.user


            For Each a As XAttribute In _statutory.GetRate(rt).element("Rule").attributes
                Dim t As PropertyInfo
                t = leave.GetType.GetProperty(a.Name.LocalName.ToLower)
                'Dim f As PropertyInfo = t.GetValue(leave).GetType.GetProperty(a.Name.LocalName)
                Dim v, p
                For Each i In a.Value
                    If IsNumeric(i) Then
                        v = v & i
                    Else
                        p = p & i
                    End If

                Next
                t.SetValue(leave, a.Value)
            Next



            Return leave

        End If
        Return Nothing
    End Function

    Shared Function GetAll(_info As AbsenceDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)

            If Not (RedisDb.KeyExists(User.License + ":Leaves") And _info.Redis = 0) Then

                Dim e = _employee.GetAll(New EmployeeDto With {.Info = 4, .Dossier = New DossierDto With {.Accounts = New List(Of Integer)}, .user = _info.user, .Redis = 2})


                    Dim l = _attendance.Absences(New AbsenceDto With {.Employee = New Employee With {.id = 0}, .user = _info.user})

                'Dim _leaves = (From r In e.Where(Function(x) x.Active)
                '               Join att In l On r.id Equals att.EnployeeId
                '               Select employee = r.id, account = att.Account.id, att.Date, att.Event).ToList


                Dim _leaves = (From r In e.Where(Function(x) x.Active)
                               Join att In l On r.id Equals att.EnployeeId
                               Select New Absence With {.EnployeeId = r.id, .Account = New Account With {.id = att.Account.id}, .[Date] = att.Date, .[Event] = att.Event}).ToList


                Return _leaves
            End If
                If _info.id > 0 Then
                Dim l As New List(Of Leave)
                l.Add(JsonSerializer.Deserialize(Of Leave)(RedisDb.hashget(_info.user.License + ":Leaves", _info.id)))
                Return l

            Else
                Dim _loans As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Leaves")
                Return _loans.Select(Function(x) JsonSerializer.Deserialize(Of Leave)(x.Value)).ToList

            End If


        End If

        Return Nothing

    End Function

End Class
