Imports System.Data
Imports objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports SkiaSharp
Imports SQLitePCL
Imports Syncfusion.DocIO.DLS

Public Class _payroll


    Shared Function GetPeriods(_info As PayrollDto)

        ds = cds(_info.user.License)

        Dim _periods As List(Of PeriodData) = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.earning & " and field=" & _structure.collection.earning.payroll)
                                                Join c In ds.Tables("Relation").Select("field=" & _structure.field.identif.company) On r!value Equals c!object
                                                Join p In ds.Tables("Relation").Select("field=" & _structure.field.chrono.period) On r!value Equals p!object
                                                Join ps In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateStart) On p!value Equals ps!object
                                                Join pe In ds.Tables("Date").Select("field=" & _structure.field.chrono.DateEnd) On p!value Equals pe!object
                                                Select New PeriodData With {.id = r!value,
                                                  .Period = New Period With {.id = p!value,
                                                                             .DateStart = ps!value,
                                                                             .DateEnd = pe!value,
                                                                             .Name = MonthName(Month(ps!value)) & " " & Year(ps!value),
                                                                             .serial = Month(ps!value)}
                                                    }).ToList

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
    End Function


    Shared Function Initialize(_info As PaySlipDto, _newinfo As PaySlipDto)
        _info.id = _newinfo.id
        _info.Employee = _newinfo.Employee
        _info.Period = _newinfo.Period
        Return _info
    End Function
    Shared Function GetAll(_info As PayrollDto) As Payroll

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If IsNothing(_info.Period) Then
                Return Nothing
            Else

            End If

            _info.Period = _period.GetPeriod(_info.Period)

            Dim _payroll = New Payroll

            Dim Employees = _employee.GetAll(New EmployeeDto With {.Info = 2, .Contract = New ContractDto With {.ContractInfo = 1}, .Redis = 2, .user = _info.user})


            Dim PayslipDto = _attendance.Initialize(New PaySlipDto With {.user = _info.user})

            'Dim _payslips = (From r In ds.Tables("Relation").Select("field=" & _structure.field.employment.payslip)
            '                 Join p In ds.Tables("Relation").Select("field=" & _structure.field.chrono.period & " and value=" & _info.Period.id) On r!value Equals p!object
            '                 Join e In ds.Tables("Relation").Select("field=" & _structure.field.identif.employee) On r!value Equals e!object
            '                 Group By key = r!object Into c = Group
            '                 Select key, Leafs = (From g In c Select _payslip.Calculate(Initialize(PayslipDto, New PaySlipDto With {.id = g.r!value, .Period = _info.Period, .Employee = Employees.Where(Function(x) x.id = g.e!value).FirstOrDefault}))).ToList).CopyToDataTable

            Dim _payslips = (From r In ds.Tables("Relation").Select("field=" & _structure.field.employment.payslip)
                             Join p In ds.Tables("Relation").Select("field=" & _structure.field.chrono.period & " and value=" & _info.Period.id) On r!object Equals p!object
                             Join e In ds.Tables("Relation").Select("field=" & _structure.field.identif.employee) On r!value Equals e!object
                             Group By key = r!object Into c = Group
                             Select key, Leafs = (From g In c Select _payslip.Calculate(Initialize(PayslipDto, New PaySlipDto With {.id = g.r!value, .Period = _info.Period, .Employee = Employees.Where(Function(x) x.id = g.e!value).FirstOrDefault}))).ToList).CopyToDataTable


            _payroll = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.earning & " and field=" & _structure.collection.earning.payroll)
                        Join p In ds.Tables("Relation").Select("field=" & _structure.field.chrono.period & " and value=" & _info.Period.id) On r!value Equals p!object
                        Group Join dt In ds.Tables("Date").Select("field=" & _structure.field.chrono.date) On r!value Equals dt!object Into gd = Group From gdd In gd.DefaultIfEmpty
                        Group Join s In _payslips On r!value Equals s!key Into gs = Group From gsd In gs.DefaultIfEmpty
                        Select New Payroll With {.id = r!value,
                                             .Period = _info.Period,
                                             .Date = If(IsNothing(gdd), Nothing, gdd!value),
                                             .PaySlips = If(IsNothing(gsd), Nothing, gsd(1))
                                    }).SingleOrDefault



            _payroll.PayrollItems = New List(Of PayrollItem)


            For Each e In _payroll.PaySlips?.OrderBy(Function(x) x?.Employee.Name).ToList
                Dim _payrollitem = New PayrollItem
                _payroll.PayrollItems.Add(_payrollitem)

                _payrollitem.Employee = e.Employee
                _payrollitem.Name = e.Employee.Name & " - " & e.Employee.Person.Name
                _payrollitem.PaySlip = e
                _payrollitem.PayRollItemData = New List(Of PayRollItemData)

                _payrollitem.PayRollItemData.Add(New PayRollItemData With
                {
                .NetPay = e.Summary.NetPay,
                .BasicSalary = e.Summary.BasicSalary,
                .Taxable = e.Summary.Taxable,
                .TaxableAdditions = 0,
                .NonTaxableAdditions = 0,
                .SalaryTax = e.Summary.SalaryTax,
                .PEmployee = e.Summary.PEmployee,
                .PEmployer = e.Summary.PEmployer,
                .Deductions = e.Summary.Deductions
                })

            Next
            _payroll.PaySlips = Nothing

            Return _payroll
        End If
        Return Nothing
    End Function
End Class
