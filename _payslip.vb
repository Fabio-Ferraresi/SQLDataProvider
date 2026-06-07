Imports System.Data
Imports System.IO
Imports System.Net.Mail
Imports System.Reflection
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports LinqToDB.DataProvider
Imports LinqToDB.Extensions
Imports Microsoft.Identity.Client.AuthScheme
Imports Objects
Imports ServiceStack.Script
Imports SQLitePCL
Imports Syncfusion.Compression.Zip
Imports Syncfusion.Drawing
Imports Syncfusion.Pdf
Imports Syncfusion.Pdf.Graphics
Imports Syncfusion.Pdf.Parsing

Public Class _payslip

    Shared Function GetPayslips(_info As PaySlipDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If


        If Not IsNothing(_info.user.License) Then



            ds = cds(_info.user.License)

            'Dim _periods As List(Of PayslipData) = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.earning & " and field=" & _structure.collection.earning.payslip)
            '                                        Join p In ds.Tables("Relation").Select("field=" & _structure.field.chrono.period) On r!value Equals p!object
            '                                        Join ps In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateStart) On p!value Equals ps!object
            '                                        Join pe In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateEnd) On p!value Equals pe!object
            '                                        Join e In ds.Tables("Relation").Select("field=" & _structure.field.identif.employee) On r!value Equals e!object Where e!value = _info.Employee.id
            '                                        Group Join x In ds.Tables("xml").Select("field=" & _structure.field.employment.timesheet) On r!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
            '                                        Select New PayslipData With {.id = r!value,
            '                                          .Period = New Period With {.id = p!value,
            '                                                                     .DateStart = ps!value,
            '                                                                     .DateEnd = pe!value,
            '                                                                     .Name = MonthName(Month(ps!value)) & " " & Year(ps!value),
            '                                                                     .serial = Month(ps!value)},
            '                                          .xml = If(IsNothing(gxd), Nothing, gxd!value)}).ToList

            Dim _periods As List(Of PeriodData) = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.earning & " and field=" & _structure.collection.earning.payslip)
                                                   Join s In ds.Tables("Relation").Select("field=" & _structure.field.employment.payslip) On r!value Equals s!value
                                                   Join p In ds.Tables("Relation").Select("field=" & _structure.field.chrono.period) On s!object Equals p!object
                                                   Join ps In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateStart) On p!value Equals ps!object
                                                   Join pe In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateEnd) On p!value Equals pe!object
                                                   Join e In ds.Tables("Relation").Select("field=" & _structure.field.identif.employee) On r!value Equals e!object Where e!value = _info.Employee.id
                                                   Group Join x In ds.Tables("xml").Select("field=" & _structure.field.employment.timesheet) On r!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                                                   Select New PeriodData With {.id = r!value,
                                                     .Period = New Period With {.id = p!value,
                                                                                .DateStart = ps!value,
                                                                                .DateEnd = pe!value,
                                                                                .Name = MonthName(Month(ps!value)) & " " & Year(ps!value),
                                                                                .serial = Month(ps!value)},
                                                     .xml = If(IsNothing(gxd), Nothing, gxd!value)}).ToList
            If _periods.Count = 0 Then

                Dim startdate As Date = _info.Employee.Contract.OrderBy(Function(x) x.DateStart).FirstOrDefault().DateStart
                Dim xs As XDocument = XDocument.Parse(_info.user.Company.Registration.Settings)
                Dim startday = DateSerial(startdate.Year, startdate.Month, xs.Descendants("Salary").First.Attribute("start").Value)
                Dim payperiod = xs.Descendants("Salary").First.Attribute("payperiod").Value
                Dim enddate As Date = DateSerial(Today.Year, Today.Month, xs.Descendants("Salary").First.Attribute("start").Value).AddMonths(1).AddDays(-1)

                Select Case payperiod
                    Case "Monthly"
                        Dim id = 100
                        While startday <= enddate
                            _periods.Add(New PeriodData With {.id = id, .Period = New Period With {.DateStart = startday,
                                                          .DateEnd = startday.AddMonths(1),
                                                          .Name = MonthName(Month(startday)) & " " & Year(startday),
                                                          .serial = Month(startday)}})
                            startday = startday.AddMonths(1)
                            id += 1
                        End While


                End Select

            End If


            Dim i As Integer = 1

            Dim groupedPeriods = _periods.OrderByDescending(Function(x) x.Period.DateStart).ToList.GroupBy(Function(p) p.Period.DateStart.Year).
                Select(Function(g) New Period With {
                    .Name = g.Key,
                    .Payslips = g.ToList(),
                    .DateStart = DateSerial(g.Key, 1, 1)
                }).ToList()

            For Each g In groupedPeriods
                i += 1
                g.id = i
            Next

            Return groupedPeriods
        End If
        Return Nothing
    End Function
    Shared Function Calculate(_info As PaySlipDto) As PaySlip

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If IsNothing(_info.Period) Then Return Nothing

        If Not IsNothing(_info.user.License) Then

            If IsNothing(_info.Employee) Then Return Nothing
            If _info.Employee.id = 153002 Then
                Dim a = 0
            End If
            Dim _payslip As New PaySlip With {.id = _info.id, .Employee = _info.Employee, .Attendance = _attendance.SetTimeSheet(_info), .Summary = New Summary, .Paydata = New PayData, .Period = _info.Period}

            _payslip.Settings = New List(Of Settings)
                _payslip.Settings.Add(New Settings With {.Name = "Timesheet", .Values = _payslip.Attendance.Method})


                With _payslip.Paydata
                    .Earning = New Dictionary(Of String, List(Of PayslipItem))
                    .Earning.Add("_income.salary_", New List(Of PayslipItem) From {New PayslipItem With {.Name = "_income.Salary.earned_", .Taxable = True, .Amount = Math.Round(_payslip.Attendance.TimeSheet.Select(Function(ts) ts.EarningRegular).Sum, 2)}})
                    .Earning.Add("_income.overtime_", New List(Of PayslipItem) From {New PayslipItem With {.Name = "_income.overtime.regular_", .Taxable = True, .Amount = Math.Round(_payslip.Attendance.TimeSheet.Select(Function(ts) ts.Overtime.Amount).Sum, 2)}})
                    .Earning.Add("_income.base_", New List(Of PayslipItem) From {New PayslipItem With {.Name = "_income.base_", .Taxable = False, .Slabs = _payslip.Attendance.Contracts.Select(Function(x) New PayslipItem With {.Amount = x.Salary}).ToList()}})
                End With

                With _payslip.Summary

                End With
                _payslip.Summary.BasicSalary = _payslip.Paydata.Earning.Where(Function(x) x.Key = "_income.base_").SelectMany(Function(y) y.Value).SelectMany(Function(y) y.Slabs).Sum(Function(z) z.Amount)
                _payslip.Summary.Earnings = _payslip.Paydata.Earning.SelectMany(Function(x) x.Value).Sum(Function(x) x.Amount())
                _payslip.Summary.Taxable = _payslip.Paydata.Earning.SelectMany(Function(x) x.Value.Where(Function(y) y.Taxable)).Sum(Function(x) x.Amount())

                If Not IsNothing(_payslip.Attendance.Contracts) Then
                    For Each _contract In _payslip.Attendance.Contracts

                        '-----------------------------------------------------------------------------------------Allowances
                        If Not IsNothing(_contract.Allowances) Then
                            For Each _allowance In _contract.Allowances

                            Next
                        End If

                        '-----------------------------------------------------------------------------------------Additions

                        If Not IsNothing(_info.Employee.lumpsum) Then
                            'For Each l In _info.Employee.lumpsum '.Where(Function(x) x.Account.isDeduction = False)

                            '    If l.Date >= _payslip.Period.DateStart And l.Date <= _payslip.Period.DateEnd Then
                            '        Dim lp = New PayslipItem
                            '        lp.Account = l.Account
                            '        lp.Amount = l.Amount
                            '        lp.Payee = "Employee"
                            '        lp.Taxable = l.Taxable
                            '        lp.Base = l.Base.Name(User)
                            '        lp.Name = l.Account.Name



                            '        If Not IsNothing(l.Account) And l.Account.isDeduction Then
                            '            _payslip.Paydata.Deductions.Liabilities.Add(lp)
                            '            _payslip.Summary.Liabilities = Math.Round(CDec(_payslip.Paydata.Deductions.Liabilities.Sum(Function(x) x.Amount)), 2)
                            '        Else
                            '            _payslip.Paydata.Earnings.Additions.Add(lp)
                            '            _payslip.Summary.Earnings = _payslip.Summary.Earnings + lp.Amount
                            '        End If

                            '        _payslip.Summary.Taxable = _payslip.Summary.Taxable + If(lp.Taxable, lp.Amount, 0)
                            '    End If
                            'Next

                            '_payslip.Summary.EarningSummary.Additions = Math.Round(CDec(_payslip.Paydata.Earnings.Additions.Sum(Function(x) x.Amount)), 2)
                            '_payslip.Summary.TaxableDetails.Add(New TaxableDetail With {.Name = "Taxable", .Value = _payslip.Summary.Taxable})

                        End If
                        '-----------------------------------------------------------------------------------------Repayments

                        If Not IsNothing(_info.Employee.Loan) Then

                            '    For Each d In _info.Employee.Loan

                            '        If d.DateStart <= _info.Period.DateStart Then

                            '            Dim _deduction = New PayslipItem
                            '            _deduction.id = d.id
                            '            _deduction.Name = "Loan - " & d.Name
                            '            _deduction.Base = "Basic Salary"
                            '            _deduction.Value = _payslip.Paydata.Earnings.Salary.Where(Function(x) x.Name = _deduction.Base).SingleOrDefault.Amount
                            '            _deduction.Rate = d.Percentage
                            '            _deduction.Payee = "Employee"

                            '            Dim _due = 0
                            '            If Not IsNothing(d.Repayments) Then
                            '                _due = d.Repayments.Where(Function(x) x.Period.DateStart = _info.Period.DateStart).Sum(Function(x) x.Amount)
                            '            End If

                            '            If d.Tenure > 0 Then
                            '                _deduction.Amount = Math.Round(If(_due >= d.Emi, d.Emi, If(_due - d.Emi > 0, d.Emi, _due - d.Emi)), 2)
                            '            Else
                            '                _deduction.Amount = _deduction.Value * d.Percentage
                            '            End If

                            '            _payslip.Paydata.Deductions.Repayments.Add(_deduction)
                            '        End If
                            '    Next

                            '    _payslip.Summary.Repayments = Math.Round(CDec(_payslip.Paydata.Deductions.Repayments.Sum(Function(x) x.Amount)), 2)

                        End If

                        '-----------------------------------------------------------------------------------------Deductions


                        If Not IsNothing(_info.Employee.Membership) Then
                            '    For Each d In _info.Employee.Membership

                            '        If IsNothing(d.DateStart) Then
                            '            d.DateStart = _info.Period.DateStart
                            '        End If

                            '        If d.DateStart <= _payslip.Period.DateStart And d.DateEnd >= _payslip.Period.DateEnd Then
                            '            Dim _membership = New PayslipItem
                            '            _membership.id = d.id
                            '            _membership.Account = d.Account
                            '            _membership.Name = d.Account.Name
                            '            _membership.Value = d.Value
                            '            _membership.Base = _payslip.Paydata.Earnings.Salary.Where(Function(x) x.id = d.Base).Select(Function(x) x.Amount).FirstOrDefault
                            '            _membership.Amount = If(_membership.Base > 0, Math.Round(_membership.Base * d.Value, 2), d.Amount)

                            '            _membership.Amount = If(_membership.Base > 0, Math.Round(_membership.Base * d.Value, 2), d.Amount)

                            '            _payslip.Paydata.Deductions.Liabilities.Add(_membership)


                            '        End If
                            '        If Not _info.user.Settings.Contributions.ContainsKey(d.Account.Name) Then
                            '            _payslip.Summary.Liabilities = Math.Round(CDec(_payslip.Paydata.Deductions.Liabilities.Sum(Function(x) x.Amount)), 2)
                            '        End If
                            '    Next

                        End If

                    Next
                    ''----------------------------------------------------------------------------------------Contributions

                    _payslip.Settings = _info.Settings
                    Dim deductions As New List(Of PayslipItem)
                    For Each s In _payslip.Settings.FirstOrDefault(Function(x) x.Name = "Contributions").Values
                        Dim rt = New RatesDto With {.Stringid = s.Value, .category = s.Key, .payslip = _payslip, .value = True, .rule = _info.rule}
                        deductions.AddRange(_rates.GetRange(rt))
                    Next

                    _payslip.Paydata.Deduction = deductions.GroupBy(Function(x) x.Group).ToDictionary(Function(g) g.Key, Function(g) g.ToList)

                    _payslip.Summary.SalaryTax = _payslip.Paydata.Deduction.Where(Function(x) x.Key = "_tax.salary_").SelectMany(Function(y) y.Value).Sum(Function(z) z.Amount)
                    _payslip.Summary.PEmployee = _payslip.Paydata.Deduction.Where(Function(x) x.Key = "_tax.pension_").SelectMany(Function(x) x.Value.Where(Function(z) z.Payee = "Employee")).Sum(Function(t) t.Amount)
                    _payslip.Summary.PEmployer = _payslip.Paydata.Deduction.Where(Function(x) x.Key = "_tax.pension_").SelectMany(Function(x) x.Value.Where(Function(z) z.Payee = "Employer")).Sum(Function(t) t.Amount)


                    '-----------------------------------------------------------------------------------------Summary

                    _payslip.Summary.Deductions = _payslip.Paydata.Deduction.SelectMany(Function(x) x.Value).Where(Function(y) y.Payee = "Employee").Sum(Function(x) x.Amount) '_payslip.Paydata.Deduction.Where(Function(x) x.Value.Any(Function(y) y.Payee = "Employee")).SelectMany(Function(x) x.Value).Sum(Function(x) x.Amount)
                    _payslip.Summary.NetPay = _payslip.Summary.Earnings - _payslip.Summary.Deductions

                    Return _payslip
                End If
                Return Nothing
            End If
            Return Nothing
    End Function

    Shared Function Create(info As PaySlipDto)
        Dim _payslip As New PaySlip
        '_payslip.id = _data.Insert.NewObject(info.user)
        '_payslip.Period = _period.GetPeriod(info.Period, info.user)
        '_payslip.Employee = info.Employee
        'Dim svs = New List(Of SaveDto)

        'svs.Add(New SaveDto With {.Object = _structure.cluster.earning, .Field = _structure.collection.earning.payslip, .Value = _payslip.id})
        'svs.Add(New SaveDto With {.Object = _payslip.id, .Field = _structure.field.identif.employee, .Value = _payslip.Employee.id})
        'svs.Add(New SaveDto With {.Object = _payslip.id, .Field = _structure.field.chrono.period, .Value = _payslip.Period.id})
        '_data.SaveMany(svs, info.user)



        Return _payslip

    End Function

    Shared Function Print(info As PaySlip)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            Dim ms As MemoryStream = New MemoryStream()
            Dim document As New PdfDocument()

            document.PageSettings.Size = PdfPageSize.A4
            Dim page As PdfPage = document.Pages.Add()
            Dim canvas = page.Size.Width - document.PageSettings.Margins.Left - document.PageSettings.Margins.Right


            Dim graphics As PdfGraphics = page.Graphics
            Dim Header As PdfFont = New PdfStandardFont(PdfFontFamily.Helvetica, 20)
            Dim Title As PdfFont = New PdfStandardFont(PdfFontFamily.Helvetica, 14)
            Dim Body As PdfFont = New PdfStandardFont(PdfFontFamily.Helvetica, 11)

            Dim pen As PdfPen = New PdfPen(PdfBrushes.Black, 0.5F)

            Dim Rformat = New PdfStringFormat
            Rformat.Alignment = PdfTextAlignment.Right
            Rformat.LineAlignment = PdfVerticalAlignment.Bottom

            Dim Cformat = New PdfStringFormat
            Cformat.Alignment = PdfTextAlignment.Center
            Cformat.LineAlignment = PdfVerticalAlignment.Bottom

            Dim Lformat = New PdfStringFormat
            Lformat.Alignment = PdfTextAlignment.Left
            Lformat.LineAlignment = PdfVerticalAlignment.Bottom

            Dim x = 0
            Dim y = 25.ToPoints
            Dim xshift = 20.ToPoints

            Dim t As PropertyInfo
            t = info.GetType.GetProperty("Paydata")

            Dim s = GetPropertyValue(info, "Summary")
            Dim e = GetPropertyValue(info, "Employee")
            Dim n = GetPropertyValue(e, "Person")
            Dim p = GetPropertyValue(info, "Period")

            Dim FDate = info.user.Settings.Formats.Where(Function(o) o.Key = "DateShort").Single.Value
            Dim FDec = info.user.Settings.Formats.Where(Function(o) o.Key = "Decimal").Single.Value

            Dim logo = info.user.Company.Branding.Logo.Where(Function(o) o.Type = "Primary.Color").SingleOrDefault
            Dim img = New SaveDto With {.Object = logo.id, .Field = _structure.field.FileType.jpg}
            'Dim image As PdfBitmap = New PdfBitmap(New MemoryStream(DirectCast(img.Get(info.user, True), Byte())))
            'graphics.DrawImage(image, 0, 0)

            'Dim brush As PdfSolidBrush = New PdfSolidBrush(Color.Green)
            'Dim bounds As RectangleF = New RectangleF(0, 50, canvas, 50)
            'page.Graphics.DrawRectangle(pen, bounds)

            y += 5.ToPoints
            graphics.DrawString("Pay Slip", Header, PdfBrushes.Black, New PointF(canvas / 2, y), Cformat)

            y += 12.ToPoints
            graphics.DrawString("Employee: " & GetPropertyValue(e, "Name") & " - " & GetPropertyValue(n, "Name"), Title, PdfBrushes.Black, New PointF(x, y), Lformat)
            graphics.DrawString("Period: from " & Strings.Format(GetPropertyValue(p, "DateStart"), FDate) & " to " & Strings.Format(GetPropertyValue(p, "DateEnd"), FDate), Body, PdfBrushes.Black, New PointF(x + (9 * xshift), y), Rformat)

            y -= 6

            For Each p In CType(t.GetValue(info), Objects.PayData).GetType.GetProperties
                If Not IsNothing(p.GetValue(t.GetValue(info))) Then

                    y += 7.ToPoints
                    page.Graphics.DrawLine(pen, New PointF(x, y), New PointF(page.Size.Width, y))

                    y += 12.ToPoints
                    graphics.DrawString(p.Name, Title, PdfBrushes.Black, New PointF(x, y), Lformat)
                    graphics.DrawString(Strings.Format(GetPropertyValue(s, p.Name), FDec), Body, PdfBrushes.Black, New PointF(x + (9 * xshift), y), Rformat)


                    For Each e In p.GetValue(t.GetValue(info)).GetType.GetProperties

                        If e.GetValue(p.GetValue(t.GetValue(info))).count > 0 Then

                            y += 7.ToPoints
                            graphics.DrawString(e.Name, Body, PdfBrushes.Black, New PointF(x + (1.5 * xshift), y), Lformat)

                            For Each v In e.GetValue(p.GetValue(t.GetValue(info)))
                                If Not (Not IsNothing(v.payee) And v.payee = "Employer") Then

                                    y += 7.ToPoints
                                    graphics.DrawString(v.Name, Body, PdfBrushes.Black, New PointF(x + (2.5 * xshift), y), Lformat)
                                    graphics.DrawString(Strings.Format(v.Amount, FDec), Body, PdfBrushes.Black, New PointF(x + (7 * xshift), y), Rformat)
                                End If
                            Next
                        End If
                    Next
                End If

            Next

            y += 10.ToPoints
            page.Graphics.DrawLine(pen, New PointF(x, y), New PointF(page.Size.Width, y))

            y += 7.ToPoints
            graphics.DrawString("Net Pay", Title, PdfBrushes.Black, New PointF(x, y), Lformat)
            graphics.DrawString(Strings.Format(GetPropertyValue(s, "NetPay"), FDec), Body, PdfBrushes.Black, New PointF(x + (9 * xshift), y), Rformat)

            y += 3.ToPoints
            page.Graphics.DrawLine(pen, New PointF(x, y), New PointF(page.Size.Width, y))


            document.Save(ms)
            ms.Position = 0

            Dim File As FileStream = New FileStream("d:\\payslip.pdf", FileMode.Create, FileAccess.Write)
            ms.WriteTo(File)
            File.Close()

            document.Close(True)

            Return document
        End If
        Return Nothing
    End Function
    Shared Function GetPropertyValue(ByVal obj As Object, ByVal PropName As String) As Object
        Dim objType As Type = obj.GetType()
        Dim pInfo As System.Reflection.PropertyInfo = objType.GetProperty(PropName)
        Dim PropValue As Object = pInfo.GetValue(obj, Reflection.BindingFlags.GetProperty, Nothing, Nothing, Nothing)
        Return PropValue
    End Function
End Class
