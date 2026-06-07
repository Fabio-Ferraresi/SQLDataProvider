Imports System.Drawing
Imports System.Runtime.Intrinsics.X86
Imports Objects
Imports Pipelines.Sockets.Unofficial.Arenas
Imports ServiceStack
Imports SQLitePCL
Imports Syncfusion.DocIO.DLS

Public Class _attendance

    Public Shared Property SelectedObject
    Shared _holidays As Dictionary(Of String, Dictionary(Of String, Date))
    Shared _dayoff As New Dictionary(Of String, Dictionary(Of String, Date))
    Shared _restDays As New List(Of Date)

    Shared _absences As New Dictionary(Of Integer, List(Of Date))
    Shared _flatabsence As New List(Of Date)
    Shared _attendance As New List(Of Attendance)
    Shared _workSchedule As New Dictionary(Of Date, Integer)
    Shared _exceptions As New List(Of DateTime)
    Shared lw As Array = {64, 1, 2, 4, 8, 16, 32}

    Shared Function Initialize(_info As PaySlipDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then


            _info.method = _settings.GetSetting(New XmlGetDto With {.Companyid = _info.user.Company.id,
                                         .field = _structure.field.identif.setup,
                                         .type = "Attendance",
                                         .name = "Office",
                                         .[set] = "Regular",
                                          .period = _info.Period, .Flat = True})

            _info.events = _event.GetAll(New EventDto With {.user = _info.user, .Period = _info.Period, .Redis = 2})


            _info.rule.Add("Overtime", _statutory.GetRate(New RateDto With {.id = "Overtime", .user = _info.user}))
            _info.rule.Add("Retirement", _statutory.GetRate(New RateDto With {.id = "Retirement", .user = _info.user}))
            _info.rule.Add("SalaryTax", _statutory.GetRate(New RateDto With {.id = "SalaryTax", .user = _info.user}))
            _info.rule.Add("Pension", _statutory.GetRate(New RateDto With {.id = "Pension", .user = _info.user}))


            _info.Settings.Add(New Objects.Settings With {.Name = "Contributions",
                                  .Values = _settings.GetSetting(New XmlGetDto With {.Companyid = _info.user.Company.id,
                                                 .field = _structure.field.identif.setup,
                                                 .type = "Contribution",
                                                 .name = "Regular",
                                                 .[set] = "Regular"})
                                  })

            Return _info
        End If
        Return Nothing
    End Function


    Shared Function SetTimeSheet(_info As PaySlipDto)
        If IsNothing(_info.Period) Then Return Nothing

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then
            If IsNothing(_info.Employee) Then Return Nothing

            Dim _attendance = New Attendance With {.Contracts = _contract.GetCurrent(_info.Period, _info.Employee.Contract)}

            _attendance.Absences = Absences(New AbsenceDto With {.Employee = _info.Employee, .Period = _info.Period, .user = _info.user})

            Dim earlyallowed = Integer.Parse(_info.method("EarlyEntry"))
            Dim lunchbreak = Integer.Parse(_info.method("LunchBreak"))
            Dim otrateapply = Integer.Parse(_info.method("OvertimeRateApply"))


            '----------------------------------------------------------------------------------------------workschedule

            Dim _workshedule = New Dictionary(Of Date, List(Of Date))

            _attendance.TimeSheet.Clear()

            Dim _start = _info.Period.DateStart
            Dim _end = _info.Period.DateEnd

            For Each c In _attendance.Contracts

                _start = If(_info.Period.DateStart >= c.DateStart, _info.Period.DateStart, c.DateStart)
                _end = If(_info.Period.DateEnd <= c.DateEnd, _info.Period.DateEnd, c.DateEnd)

                Dim ws As List(Of Date) = Nothing
                Dim wse = c.WorkShedule.Split(".")
                ws = _settings.GetSetting(New XmlGetDto With
                                 {.Companyid = _info.Employee.Company.id,
                                  .field = _structure.field.identif.setup,
                                  .period = New Period With {.DateStart = _start, .DateEnd = _end},
                                  .type = "WorkShedule",
                                  .name = wse(0),
                                  .[set] = wse(1),
                                  .Flat = True,
                                  .user = _info.user})


                Dim grouped = ws.GroupBy(Function(x) x.Date).ToDictionary(Function(grp) grp.Key, Function(grp) grp.ToList())

                ' Merge the grouped data into the main _workshedule dictionary

                For Each kvp In grouped
                    If _workshedule.ContainsKey(kvp.Key) Then
                        _workshedule(kvp.Key).AddRange(kvp.Value)

                    Else
                        _workshedule.Add(kvp.Key, kvp.Value)
                    End If

                    If kvp.Value.Count > 1 And IsEven(kvp.Value.Count) Then
                        For t = 0 To kvp.Value.Count - 1 Step 2
                            _attendance.ExpectedMinutes += DateDiff(DateInterval.Minute, kvp.Value(t), kvp.Value(t + 1))
                        Next
                    End If
                Next

            Next


            '------------------------------------------------------------------------------------------------------------Timesheet

            _attendance.Presence = GetPunches(_info)

            For Each d In _workshedule

                Dim c = _attendance.Contracts.Where(Function(x) x.DateStart <= d.Key And x.DateEnd >= d.Key).SingleOrDefault

                Dim TimeSheet As New TimeSheet With {.Spans = New List(Of Span), .Overtime = New Overtime(), .Date = d.Key}

                ' -----------------------------------------------------------------------------------------Check for events on the date
                Dim eventOnDate = _info.events?.FirstOrDefault(Function(x) x.Date = TimeSheet.Date)
                If eventOnDate IsNot Nothing Then
                    TimeSheet.Description = If(eventOnDate.Account.StringId = "_event.holiday_", eventOnDate.StringId, eventOnDate.Name)
                    TimeSheet.Daytype = eventOnDate.Account.StringId
                End If

                ' ------------------------------------------------------------------------------------------Check for leaves on the date
                Dim leaveOnDate = _attendance.Absences.SingleOrDefault(Function(x) x.Date = TimeSheet.Date)
                If leaveOnDate IsNot Nothing Then
                    TimeSheet.LeaveAccount = leaveOnDate.Account
                    TimeSheet.Description = leaveOnDate.Account.StringId
                    TimeSheet.Daytype = leaveOnDate.Account.StringId
                End If

                '-------------------------------------------------------------------------- Process spans if there are scheduled work times
                If d.Value.Count > 0 AndAlso IsEven(d.Value.Count) Then

                    For s = 0 To d.Value.Count - 1 Step 2
                        Dim _span As New Span With {.PunchIn = New Punch, .PunchOut = New Punch}
                        _span.PunchIn.Scheduled = d.Value(s)
                        _span.PunchOut.Scheduled = d.Value(s + 1)
                        _span.ExpectedMinutes = DateDiff(DateInterval.Minute, _span.PunchIn.Scheduled, _span.PunchOut.Scheduled)

                        '------------------------------------------------------------------------------------ Process spans for existing punches
                        If _attendance.Presence?.ContainsKey(TimeSheet.Date) Then
                            Dim punch = _attendance.Presence(TimeSheet.Date)

                            If punch.Count <> d.Value.Count Then

                                Dim fpunch = CompletePunches(d.Value, punch, 60)
                                Dim missingValues As List(Of Date) = fpunch.Except(punch).ToList()



                                _span.PunchIn.Actual = If(DateDiff(DateInterval.Minute, fpunch(s), _span.PunchIn.Scheduled) > earlyallowed, _span.PunchIn.Scheduled.AddMinutes(-earlyallowed), fpunch(s))
                                _span.PunchIn.Entry = DateDiff(DateInterval.Minute, _span.PunchIn.Actual, _span.PunchIn.Scheduled)
                                If (missingValues.Contains(fpunch(s))) Then _span.PunchIn.isFixed = True


                                _span.PunchOut.Actual = fpunch(s + 1)
                                _span.PunchOut.Leave = DateDiff(DateInterval.Minute, _span.PunchOut.Scheduled, _span.PunchOut.Actual)
                                If (missingValues.Contains(fpunch(s + 1))) Then _span.PunchOut.isFixed = True


                            Else
                                _span.PunchIn.Entry = DateDiff(DateInterval.Minute, punch(s), _span.PunchIn.Scheduled)
                                _span.PunchIn.Actual = punch(s)

                                If d.Key.Day = 16 Then
                                    Dim x = 0
                                End If
                                '--------------------------------------------------------------------------------force early morning entry to be 5m max
                                If s = 0 And _span.PunchIn.Entry > earlyallowed Then
                                    _span.PunchIn.Actual = _span.PunchIn.Scheduled.AddMinutes(-earlyallowed)
                                End If

                                '--------------------------------------------------------------------------------force lunch break to be 1h
                                If s = 2 Then
                                    If lunchbreak > 0 Then

                                        _span.PunchIn.Entry = DateDiff(DateInterval.Minute, TimeSheet.Spans(0).PunchOut.Actual.AddMinutes(lunchbreak), punch(s))

                                        If TimeSheet.Spans.Count > 0 And _span.PunchIn.Entry < 0 Then
                                            _span.PunchIn.Actual = TimeSheet.Spans(0).PunchOut.Actual.AddHours(1)
                                        End If

                                    End If
                                End If

                                _span.PunchOut.Actual = punch(s + 1)
                                _span.PunchOut.Leave = DateDiff(DateInterval.Minute, _span.PunchOut.Scheduled, _span.PunchOut.Actual)

                            End If
                        Else
                            '---------------------------------------------------------------------------------------handle missing punches

                            If c.PunchId = String.Empty Then
                                _span.PunchIn.Actual = _span.PunchIn.Scheduled
                                _span.PunchOut.Actual = _span.PunchOut.Scheduled
                            End If

                            If eventOnDate IsNot Nothing Or leaveOnDate IsNot Nothing Then
                                _span.PunchIn.Actual = _span.PunchIn.Scheduled
                                _span.PunchOut.Actual = _span.PunchOut.Scheduled
                                _span.PunchIn.isFixed = True
                                _span.PunchOut.isFixed = True

                            End If

                        End If

                        _span.ActualMinutes = DateDiff(DateInterval.Minute, _span.PunchIn.Actual, _span.PunchOut.Actual)
                        TimeSheet.Spans.Add(_span)
                    Next

                ElseIf leaveOnDate IsNot Nothing Then
                    For s = 0 To 3 Step 2
                        Dim _span As New Span With {.PunchIn = New Punch, .PunchOut = New Punch}
                        If d.Value.Count > 1 Then

                            _span.PunchIn.Scheduled = d.Value(s)
                            _span.PunchIn.Actual = d.Value(s)
                            _span.PunchOut.isFixed = True
                            _span.PunchOut.Entry = DateDiff(DateInterval.Minute, _span.PunchOut.Scheduled, _span.PunchOut.Actual)

                            _span.PunchOut.Scheduled = d.Value(s + 1)
                            _span.PunchOut.Actual = d.Value(s + 1)
                            _span.PunchOut.isFixed = True
                            _span.PunchOut.Leave = DateDiff(DateInterval.Minute, _span.PunchOut.Scheduled, _span.PunchOut.Actual)

                            _span.ActualMinutes = DateDiff(DateInterval.Minute, _span.PunchIn.Actual, _span.PunchOut.Actual)
                            _span.ExpectedMinutes = _span.ActualMinutes
                            TimeSheet.Spans.Add(_span)

                        End If

                    Next
                End If

                '------------------------------------------------------------------------------------- Calculate total and overtime minutes
                Dim totalMinutes = TimeSheet.Spans.Sum(Function(x) x.ActualMinutes)
                Dim overtimeMinutes = totalMinutes - TimeSheet.Spans.Sum(Function(x) x.ExpectedMinutes)

                If overtimeMinutes > 0 Then
                    TimeSheet.Overtime.Minutes = overtimeMinutes
                    TimeSheet.ActualMinutes = totalMinutes - overtimeMinutes
                Else
                    TimeSheet.ActualMinutes = totalMinutes
                End If

                TimeSheet.ExpectedMinutes = TimeSheet.Spans.Sum(Function(x) x.ExpectedMinutes)
                TimeSheet.SalaryperMinute = c.Salary / _attendance.ExpectedMinutes

                If _info.method("Overtime") = "Read" Then
                    GetOvertime(d.Key, _info.rule("Overtime"), TimeSheet, otrateapply)
                End If

                TimeSheet.EarningRegular = TimeSheet.SalaryperMinute * If(_info.method("Salary") = "Read", TimeSheet.ActualMinutes, TimeSheet.ExpectedMinutes)

                _attendance.TimeSheet.Add(TimeSheet)

            Next
            _attendance.ActualMinutes = _attendance.TimeSheet.Sum(Function(x) x.ActualMinutes)

            GetAllEntriesAndLeaves(_attendance)

            Return _attendance
        End If
        Return Nothing

    End Function

    Public Shared Sub GetAllEntriesAndLeaves(_attendance As Attendance)
        Dim irregularity = _attendance.TimeSheet.SelectMany(Function(ts) ts.Spans.Select(Function(span) New With {
        .Date = ts.Date,
        .Entry = span.PunchIn.Entry,
        .Leave = span.PunchOut.Leave
         })).ToList()

        Dim lates = irregularity.Where(Function(y) y.Entry < -5).ToList
        Dim earlies = irregularity.Where(Function(y) y.Leave < 3).ToList
        _attendance.Punctuality = New Punctuality With {
            .Entry = If(lates.Count > 0, New Irregularity With {.Max = lates.Min(Function(x) x.Entry), .Frequency = lates.Count, .Compliance = If(IsNothing(lates), 1, 1 - (.Frequency / _attendance.TimeSheet.Count)), .Average = lates.Average(Function(x) x.Entry)}, Nothing),
            .Leave = If(earlies.Count > 0, New Irregularity With {.Max = earlies.Min(Function(x) x.Leave)}, Nothing)
        }
    End Sub

    Shared Function CompletePunches(expectedPunches As List(Of Date), actualPunches As List(Of Date), toleranceMinutes As Integer) As List(Of Date)
        Dim completedPunches As New List(Of Date)()
        Dim actualIndex As Integer = 0

        ' Loop through each expected punch
        For Each expectedPunch In expectedPunches
            If actualIndex < actualPunches.Count AndAlso Math.Abs((expectedPunch - actualPunches(actualIndex)).TotalMinutes) <= toleranceMinutes Then
                ' If the actual punch is within the tolerance window, keep it
                completedPunches.Add(actualPunches(actualIndex))
                actualIndex += 1
            Else
                ' Otherwise, add the expected punch
                completedPunches.Add(expectedPunch)
            End If
        Next

        Return completedPunches
    End Function

    Shared Function GetPunches(_info As PaySlipDto)
        Dim _flatattendance As New List(Of DateTime)

        Dim _timesheet = Load(New XmlGetDto With {.objectid = _info.id, .field = _structure.field.employment.Timesheet, .user = _info.user})


        If Not IsNothing(_timesheet) Then
            For Each p In _timesheet.Elements.First.Elements
                For Each h In p.Elements

                    _flatattendance.Add(Date.ParseExact(p.Attributes.First.Value & " " & h.Value, "yyyy-MM-dd HH:mm", Nothing))
                Next
            Next
            Return _flatattendance.GroupBy(Function(x) x.Date).ToDictionary(Function(y) CDate(y.Key), Function(y) y.OrderBy(Function(z) z).ToList)
        End If
        Return Nothing
    End Function


    Shared Sub GetOvertime(d As Date, _rule As List(Of Proclamation), _timesheet As TimeSheet, otrateapply As Integer)

        If _timesheet.Overtime.Minutes > 0 Then
            Dim dt = GetFirstAndLastPunchDates(_timesheet)
            If _timesheet.Overtime.Minutes > otrateapply Then
                For Each r In _rule

                    If d >= r.date Then

                        If dt.FirstDate >= Date.ParseExact(d.ToString("yyyy-MM-dd") & " " & CDate(r.xe.Attribute("from").Value).ToString("hh:mm tt"), "yyyy-MM-dd hh:mm tt", Nothing) Then
                            If dt.LastDate <= Date.ParseExact(d.ToString("yyyy-MM-dd") & " " & CDate(r.xe.Attribute("from").Value).ToString("hh:mm tt"), "yyyy-MM-dd hh:mm tt", Nothing).AddHours(r.xe.Attribute("for").Value) Then
                                _timesheet.Overtime.Rate = r.xe.Attribute("value").Value
                            End If
                        End If


                    End If
                Next

                _timesheet.Overtime.Amount = _timesheet.SalaryperMinute * _timesheet.Overtime.Minutes * _timesheet.Overtime.Rate
                _timesheet.Overtime.Rate = _timesheet.Overtime.Rate

            Else
                _timesheet.Overtime.Amount = _timesheet.SalaryperMinute * _timesheet.Overtime.Minutes
                _timesheet.Overtime.Rate = 1
            End If
        End If

    End Sub
    Public Shared Function GetFirstAndLastPunchDates(timeSheet As TimeSheet) As (FirstDate As DateTime, LastDate As DateTime)
        Dim firstDate As DateTime = DateTime.MaxValue
        Dim lastDate As DateTime = DateTime.MinValue

        For Each span In timeSheet.Spans
            If span.PunchIn.Actual < firstDate Then
                firstDate = span.PunchIn.Actual
            End If
            If span.PunchOut.Actual > lastDate Then
                lastDate = span.PunchOut.Actual
            End If
        Next

        Return (firstDate, lastDate)
    End Function

    Shared Function Serialize(_info As PaySlip)

        Dim xl As New XElement("Payslip")
        'Try
        Dim xla As New XAttribute("PID", _info.id)
        xl.Add(xla)

        For Each _timesheet In _info.Attendance.TimeSheet
            If Not IsNothing(_timesheet.Spans) Then
                Dim xd As New XElement("Punches")
                Dim xda As New XAttribute("Day", _timesheet.Date.ToString("yyyy-MM-dd"))
                xd.Add(xda)

                For Each _spans In _timesheet.Spans
                    Dim xp As New XElement("Hour") With {.Value = _spans.PunchIn.Actual.ToString("HH:mm")}
                    xd.Add(xp)
                    xp = New XElement("Hour") With {.Value = _spans.PunchOut.Actual.ToString("HH:mm")}
                    xd.Add(xp)
                Next
                xl.Add(xd)
            End If
        Next

        Return xl
    End Function
    Shared Function Serialize(_payslipid As Integer, _info As Dictionary(Of Integer, Dictionary(Of Date, List(Of Date))))

        Dim xdocs = New List(Of XElement)

        For Each e In _info

            Dim xl As New XElement("Payslip")
            'Try
            Dim xla As New XAttribute("PID", _payslipid)
            xl.Add(xla)

            For Each d In e.Value
                If Not IsNothing(e.Value) Then
                    Dim xd As New XElement("Punches")
                    Dim xda As New XAttribute("Day", d.Key.Date.ToString("yyyy-MM-dd"))
                    xd.Add(xda)

                    For Each p In d.Value
                        Dim xp As New XElement("Hour") With {.Value = p.ToString("HH:mm")}
                        xd.Add(xp)
                    Next
                    xl.Add(xd)
                End If
            Next
            xdocs.Add(xl)

        Next

        Return xdocs
    End Function
    Shared Function ProcessData(_info As PayrollDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim ll = Convert.FromBase64String(_info.AttendanceSource.File).ParseCsv

            Dim le As List(Of Integer)

            If Not IsNothing(ll) Then
                If Not IsNothing(_info.Employees) Then
                    le = New List(Of Integer)
                    For Each n In _info.Employees
                        le.Add(n.id)
                    Next
                End If

                Dim einfo = New EmployeeDto
                einfo.Redis = 2
                einfo.Info = 64

                _info.Employees = _employee.GetAll(einfo).Where(Function(x) x.AttendanceMachineId > 0).ToList

                If Not IsNothing(le) Then
                    _info.Employees = _info.Employees.Where(Function(x) le.Contains(x.id)).ToList
                End If

                Dim di = New Dictionary(Of Integer, Dictionary(Of Date, List(Of Date)))

                For Each e In _info.Employees

                    Dim _payload = New PaySlipDto With {.Employee = e, .Period = _info.Period, .user = _info.user}

                    Dim payslip = _payslip.GetPayslips(_payload).FirstOrDefault

                    If IsNothing(payslip) Then
                        payslip = _payslip.Create(_payload)
                    End If

                    Dim _timesheet = ProcessOne(payslip, ll, _info.AttendanceSource.fix, _info.AttendanceSource.lunchbreak)

                    If _timesheet.count > 0 Then

                        di.Add(e.id, _data.GetValue(_timesheet))
                        _timesheet = Serialize(payslip.id, _timesheet)

                        Dim svs = New List(Of SaveDto)
                        svs.Add(New SaveDto With {.Object = payslip.id, .Field = _structure.field.employment.Timesheet, .Value = _timesheet(0).ToString})
                        _data.Save(svs, _info.user)
                    End If

                Next
                Return di
            End If
        End If
        Return Nothing
    End Function

    Shared Function ProcessOne(_info As PaySlip, source As List(Of List(Of String)), Optional fix As Boolean = False, Optional lunchbreak As Boolean = False)

        'source = source.Where(Function(x) x(0) = _info.Employee.AttendanceMachineId).ToList

        Dim di = New Dictionary(Of Integer, Dictionary(Of Date, List(Of Date)))
        If Not IsNothing(_info.Employee.AttendanceMachineId) Then

            For Each d In source.Where(Function(x) x(0) = _info.Employee.AttendanceMachineId And (CDate(x(1)).Date >= _info.Period.DateStart And CDate(x(1)).Date <= _info.Period.DateEnd))

                Dim nd = CDate(d(1)).Date

                'If nd >= _info.Period.DateStart And nd <= _info.Period.DateEnd Then

                If Not di.ContainsKey(_info.Employee.id) Then
                    Dim dd = New Dictionary(Of Date, List(Of Date))
                    Dim hh = New List(Of Date)
                    hh.Add(Date.ParseExact(d(1), "yyyy-MM-dd HH:mm", Nothing))
                    dd.Add(nd, hh)
                    di.Add(_info.Employee.id, dd)
                Else
                    If di(_info.Employee.id).ContainsKey(nd) Then

                        di(_info.Employee.id)(nd).Add((Date.ParseExact(d(1), "yyyy-MM-dd HH:mm", Nothing)))
                    Else
                        Dim dd = New Dictionary(Of Date, List(Of Date))
                        Dim hh = New List(Of Date)
                        hh.Add(Date.ParseExact(d(1), "yyyy-MM-dd HH:mm", Nothing))
                        di(_info.Employee.id).Add(nd, hh)
                    End If

                End If

                'End If


            Next
        End If

        If fix Then di = FixAttendance(di)


        '------------------------------------------------------------------------------add lunch break
        If lunchbreak Then
            If di.ContainsKey(_info.Employee.id) Then
                For Each d In di(_info.Employee.id)
                    Dim hn = New List(Of Date)
                    hn.Add(New DateTime(d.Key.Year, d.Key.Month, d.Key.Day, 12, 0, 0))
                    hn.Add(New DateTime(d.Key.Year, d.Key.Month, d.Key.Day, 13, 0, 0))
                    di(_info.Employee.id)(d.Key).AddRange(hn)
                    di(_info.Employee.id)(d.Key).Sort()
                Next
            End If
        End If

        Return di
    End Function

    Shared Function FixAttendance(di As Dictionary(Of Integer, Dictionary(Of Date, List(Of Date))))


        Dim ml = New Dictionary(Of Integer, List(Of Date))
        For Each d In di.Select(Function(x) New With {.id = x.Key, .value = x.Value.Where(Function(y) (y.Value.Count Mod 2) = 1).SelectMany(Function(y) y.Value).ToList}).ToList

            For Each p In d.value

                If DateDiff(DateInterval.Minute, p, New DateTime(p.Year, p.Month, p.Day, 12, 30, 0)) < 0 Then

                    If ml.ContainsKey(d.id) Then
                        ml(d.id).Add(New DateTime(p.Year, p.Month, p.Day, 8, 0, 0))
                    Else
                        Dim dl = New List(Of Date)
                        dl.Add(New DateTime(p.Year, p.Month, p.Day, 8, 0, 0))
                        ml.Add(d.id, dl)
                    End If

                Else
                    If ml.ContainsKey(d.id) Then
                        ml(d.id).Add(New DateTime(p.Year, p.Month, p.Day, 17, 0, 0))
                    Else
                        Dim dl = New List(Of Date)
                        dl.Add(New DateTime(p.Year, p.Month, p.Day, 17, 0, 0))
                        ml.Add(d.id, dl)
                    End If
                End If
            Next
        Next

        '------------------------------------------------------------------------------add missing punches
        For Each n In ml
            Dim nl = New Dictionary(Of Date, List(Of Date))
            For Each nd In n.Value
                di(n.Key)(nd.Date).Add(nd)
                di(n.Key)(nd.Date).Sort()
            Next
        Next

        Return di
    End Function

    Shared Sub Absences(_info As PaySlip)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim StartLeave = New aLeave

            Dim agrp = _group.Offsrings(_account.Id("_absences_", _info.user), _info.user, True).OrderBy(Function(x) x).ToList

            Dim _absences = _info.Employee.Dossier.Where(Function(x) agrp.Contains(x.Account.id)).ToList


            For Each k In _absences.OrderBy(Function(x) x.Date).ToList

                Dim a = 0
                If k.Account.StringId.Contains("reentry") Then
                    Dim _absence = New List(Of Date)

                    While StartLeave.Date < k.Date
                        _absence.Add(StartLeave.Date)

                        StartLeave.Date = DateAdd(DateInterval.Day, 1, StartLeave.Date)

                        If StartLeave.Date >= _info.Period.DateStart And StartLeave.Date <= _info.Period.DateEnd Then
                            _info.Attendance.Leaves.Add(New aLeave With {.Date = StartLeave.Date, .Account = StartLeave.Account})
                        End If

                    End While
                Else
                    StartLeave = New aLeave
                    StartLeave.Date = k.Date
                    StartLeave.Account = k.Account

                End If
            Next
        End If

    End Sub

    Shared Function Absences(_info As AbsenceDto) As List(Of Absence)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If Not IsNothing(_info.Employee) Then

                Dim Leaves = New List(Of Absence)

                Dim StartLeave = New Absence

                Dim Holidays = _event.GetHolidays(New EventDto With {.user = _info.user, .Period = New Period With {.DateStart = _info.user.Company.Registration.Commencement, .DateEnd = Today}, .Redis = 2})


                Dim agrp = _group.Offsrings(_account.Id("_absences_", _info.user), _info.user, True).OrderBy(Function(x) x).ToList

                Dim _colors = (From r In ds.Tables("Shorttext").Select("field=" & _structure.Properties.Color)
                               Join c In agrp On r!object Equals c Select r!object, r!value).ToDictionary(Function(x) x.object, Function(x) x.value)


                If IsNothing(_info.Employee.Dossier) Then

                    Dim _dinfo = New DossierDto
                    _dinfo.Employeeid = _info.Employee.id
                    _dinfo.Redis = 2
                    _info.Employee.Dossier = _dossier.GetAll(_dinfo)
                End If


                Dim _absences = _info.Employee.Dossier.Where(Function(x) agrp.Contains(x.Account.id)).OrderBy(Function(x) x.Date).ToList

                For Each k In _absences

                    If k.Account.StringId.Contains("reentry") Then
                        Dim Startday = StartLeave.Date
                        While Startday < DateAdd(DateInterval.Day, -1, k.Date)

                            Startday = DateAdd(DateInterval.Day, 1, Startday)
                            Dim ev = Holidays.Where(Function(x) x.Date = Startday).FirstOrDefault
                            Leaves.Add(New Absence With {.id = k.id, .EnployeeId = k.Employeeid, .Date = Startday, .Account = StartLeave.Account, .[Event] = If(IsNothing(ev), Nothing, ev.Name)})

                        End While

                    Else

                        StartLeave = New Absence
                        StartLeave.Date = k.Date
                        StartLeave.Account = k.Account
                        Dim ev = Holidays.Where(Function(x) x.Date = k.Date).FirstOrDefault
                        Leaves.Add(New Absence With {.id = k.id, .EnployeeId = k.Employeeid, .Date = k.Date, .Account = StartLeave.Account, .[Event] = If(IsNothing(ev), Nothing, ev.Name)})
                    End If



                Next

                Return Leaves
            End If

        End If
        Return Nothing

    End Function
End Class

