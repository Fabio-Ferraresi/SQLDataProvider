Imports System.Data
Imports System.Drawing
Imports System.Net.Http.Headers
Imports System.Reflection.Metadata
Imports System.Security.Cryptography
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis
Imports Syncfusion.Pdf.Parsing

Public Class _contract

    Shared Function GetDetails(info As ContractDto) As List(Of Contract)

        Dim jobs As New DataTable
        If 1 And info.ContractInfo Then

            jobs = _job.GetJobs(New JobDto With {.user = info.user, .Redis = 2})

            'jobs = (From r In ds.Tables("Relation").Select("field=" & _structure.field.employment.job)
            '        Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.Desc.Description) On r!value Equals n!object
            '        Join d In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals d!object
            '        Join dn In ds.Tables("ShortText").Select("Field=" & info.user.Language) On d!value Equals dn!object
            '        Group By key = r!object Into c = Group
            '        Select key, Leafs = (From g In c Select New Job With {.id = g.r!value,
            '                                                              .Title = g.n!value,
            '                                                              .Department = g.dn!value
            '                                                             }).ToList).CopyToDataTable

        End If

        Dim Grade As New DataTable
        If 2 And info.ContractInfo Then

            Grade = (From r In ds.Tables("Relation").Select("field=" & _structure.field.employment.grade)
                     Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals n!object
                     Group By key = r!object Into c = Group
                     Select key, Leafs = (From g In c Select New Parent With {.id = g.r!value,
                                                           .Name = g.n!value
                                                           }).ToList).CopyToDataTable
        End If

        Dim grp = New List(Of Integer)
        If 4 And info.ContractInfo Then
            If Not IsNothing(info.Account) Then
                If CInt(info.Account).isChild(info.user) Then
                    grp.Add(info.Account)
                Else
                    grp = CInt(info.Account).Offsrings(info.user)
                End If
            End If
        End If

        Dim Project As New DataTable
        If 8 And info.ContractInfo Then

            Project = (From r In ds.Tables("Relation").Select("field=" & _structure.field.identif.project)
                       Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals n!object
                       Group Join p In ds.Tables("Decimal").Select("Field=" & _structure.field.quant.percentage) On r!value Equals p!object Into gp = Group From gpd In gp.DefaultIfEmpty
                       Group By key = r!object Into c = Group
                       Select key, Leafs = (From g In c Select New Project With {.id = g.r!value,
                                                           .Name = g.n!value,
                                                           .Quota = If(IsNothing(g.gpd), 100, g.gpd!value)
                                                           }).ToList).CopyToDataTable
        End If

        Dim Allowance As New DataTable

        If 16 And info.ContractInfo Then
            Allowance = _allowances.AsTable(info)
        End If

        Return (From r In ds.Tables("Relation").Select("Field=" & _structure.field.Document.Contract)
                Join rn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals rn!object
                Join ds In ds.Tables("Date").Select("Field=" & _structure.field.chrono.datestart) On r!value Equals ds!object
                Group Join de In ds.Tables("Date").Select("Field=" & _structure.field.chrono.dateend) On r!value Equals de!object Into ge = Group From ged In ge.DefaultIfEmpty
                Group Join b In ds.Tables("Relation").Select("Field=" & _structure.field.identif.branch) On r!value Equals b!object Into gb = Group From gbd In gb.DefaultIfEmpty
                Group Join bn In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On If(IsNothing(gbd), Nothing, gbd!value) Equals bn!Object Into gnb = Group From gnbd In gnb.DefaultIfEmpty
                Group Join c In ds.Tables("Relation").Select("Field=" & _structure.field.identif.country) On r!value Equals c!object Into gc = Group From gcd In gc.DefaultIfEmpty
                Group Join cn In ds.Tables("ShortText").Select("field=" & info.user.Language) On If(IsNothing(gcd), Nothing, gcd!value) Equals cn!Object Into gcn = Group From gcnd In gcn.DefaultIfEmpty
                Group Join s In ds.Tables("Decimal").Select("Field=" & _structure.field.employment.salary) On r!value Equals s!object Into gs = Group From gsd In gs.DefaultIfEmpty
                Group Join p In Project On r!value Equals p!key Into gp = Group From gpd In gp.DefaultIfEmpty
                Group Join g In Grade On r!value Equals g!key Into gg = Group From ggd In gg.DefaultIfEmpty
                Group Join j In jobs On r!value Equals j!key Into gj = Group From gjd In gj.DefaultIfEmpty
                Group Join l In Allowance On r!value Equals l!key Into gl = Group From gld In gl.DefaultIfEmpty
                Group Join w In ds.Tables("ShortText").Select("Field=" & _structure.field.employment.workschedule) On r!value Equals w!object Into gw = Group From gwd In gw.DefaultIfEmpty
                Select New Contract With {.id = r!value,
                                       .Name = rn!value,
                                       .DateStart = ds!value,
                                       .DateEnd = If(Not IsNothing(ged), ged!value, Nothing),
                                       .Branch = If(IsNothing(gbd), Nothing, New Parent With {.id = gbd!value, .Name = If(IsNothing(gnbd), Nothing, gnbd!value)}),
                                       .Country = If(IsNothing(gcd), Nothing, New Parent With {.id = gcd!value, .Name = If(IsNothing(gcnd), Nothing, gcnd!value)}),
                                       .Salary = If(IsNothing(gsd), Nothing, gsd!value),
                                       .Job = If(Not IsNothing(gjd), gjd(1), Nothing),
                                       .Department = If(IsNothing(gjd), Nothing, New Parent With {.id = gjd(1)(0).account.id, .StringId = gjd(1)(0).account.StringId}),
                                       .WorkShedule = If(IsNothing(gwd), If(IsNothing(gjd), Nothing, gjd(1)(0).workshedule), gwd!value),
                                       .Grade = If(Not IsNothing(ggd), ggd(1)(0), Nothing),
                                       .Projects = If(Not IsNothing(gpd), gpd(1), Nothing),
                                       .Allowances = If(Not IsNothing(gld), gld(1), Nothing)
                     }).OrderByDescending(Function(x) x.DateStart).ToList

    End Function


    Shared Function GetAll(info As ContractDto) As List(Of Contract)

        If IsNothing(info.user) Then
            info.user = User
        End If


        If Not IsNothing(info.user.License) Then


            If Not (RedisDb.KeyExists(info.user.License + ":Contract") And info.Redis = 0) Then

                Dim _period = Nothing
                If Not IsNothing(info.Period) Then
                    _period = New Period
                    _period.DateStart = info.Period.DateStart
                    _period.DateEnd = info.Period.DateEnd
                End If

                Dim doc = _correspondence.Getdoc(info.Employeeid, _structure.Field.document.contract, If(info.id > 0, info.id, 0))


                'Dim Terminated As New List(Of Integer)
                'If info.Active = 1 Then
                '    Terminated = (From e In doc
                '                  Join de In ds.Tables("Date").Select("Field=" & _structure.field.chrono.dateend) On e!detailid Equals de!object
                '                  Select CInt(e!Employeeid)).ToList
                'End If


                Dim details = GetDetails(info)


                Dim Contracts = (From e In doc
                                 Join en In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On e!Employeeid Equals en!object
                                 Group Join d In details On d.id Equals e!detailid Into gd = Group From gdd In gd.DefaultIfEmpty
                                 Select New Contract With {.id = If(IsNothing(gdd), Nothing, gdd.id),
                                       .Name = If(IsNothing(gdd), Nothing, gdd.Name),
                                       .Employee = New Employee With {.id = e!employeeid, .Name = en!value, .Active = Nothing}, 'Not Terminated.Contains(.id)},
                                       .DateStart = If(IsNothing(gdd), Nothing, gdd.DateStart),
                                       .DateEnd = If(IsNothing(gdd), Nothing, gdd.DateEnd),
                                       .Account = If(IsNothing(gdd), Nothing, gdd.Account),
                                       .Branch = If(IsNothing(gdd), Nothing, gdd.Branch),
                                       .Country = If(IsNothing(gdd), Nothing, gdd.Country),
                                       .Projects = If(IsNothing(gdd), Nothing, gdd.Projects),
                                       .Salary = If(IsNothing(gdd), Nothing, gdd.Salary),
                                       .Job = If(IsNothing(gdd), Nothing, gdd.Job),
                                       .Department = If(IsNothing(gdd), Nothing, gdd.Department),
                                       .WorkShedule = If(IsNothing(gdd), Nothing, If(IsNothing(gdd.WorkShedule), "Office.Regular", gdd.WorkShedule)),
                                       .Grade = If(IsNothing(gdd), Nothing, gdd.Grade),
                                       .Allowances = If(IsNothing(gdd), Nothing, gdd.Allowances)
                     }).OrderBy(Function(x) x.Employee.Name).OrderByDescending(Function(x) x.DateStart).ToList


                Dim _contracts As New List(Of Contract)

                _contracts = Contracts

                For Each c In _contracts
                    If Not IsNothing(c.Allowances) Then
                        Dim aa = c.Allowances.Where(Function(x) x.Base = _structure.Field.Employment.salary).ToList
                        For Each a In aa
                            a.Amount = Math.Round(a.Value * c.Salary, 2)
                        Next
                    End If
                Next

                If info.Redis <> 2 Then
                    Dim pp = (From p In _contracts
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Contract")
                    RedisDb.HashSet(info.user.License + ":Contract", pp)
                End If

                Return _contracts


            End If


            Dim _rediscontracts As HashEntry() = RedisDb.hashgetall(info.user.License + ":Contract")
            Return _rediscontracts.Select(Function(x) JsonSerializer.Deserialize(Of Contract)(x.Value)).ToList

        End If

        Return Nothing

    End Function
    Shared Function AsTable(info As ContractDto) As DataTable
        If Not IsNothing(info.user.License) Then
            Return (From r In GetAll(info) Where Not IsNothing(r)
                    Group By key = r.Employee.id Into c = Group
                    Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
        End If
        Return Nothing
    End Function
    'Shared Function Current(info As PaySlipDto)

    '    Dim cntrct = info.Employee.Contract.OrderBy(Function(x) x.DateStart).ToList

    '    Dim cs = New List(Of Contract)
    '    If cntrct.Count > 0 Then
    '        If Not IsNothing(info.Period) Then
    '            For i = 0 To cntrct.Count - 2
    '                cntrct(i).DateEnd = DateAdd(DateInterval.Day, -1, cntrct(i + 1).DateStart)
    '            Next
    '            cntrct.Last.DateEnd = info.Period.DateEnd

    '            For Each c In cntrct

    '                If info.Period.DateStart <= c.DateEnd Then
    '                    If info.Period.DateStart >= c.DateStart Then
    '                        If info.Period.DateEnd <= c.DateEnd Then
    '                            If info.Period.DateStart <= c.DateEnd Then
    '                                cs.Add(c)
    '                            End If
    '                        Else
    '                            If info.Period.DateEnd > c.DateEnd Then
    '                                cs.Add(c)
    '                            End If
    '                        End If
    '                    Else
    '                        If info.Period.DateEnd <= c.DateEnd Then
    '                            cs.Add(c)
    '                        End If
    '                    End If
    '                End If

    '            Next
    '        End If
    '    End If
    '    Return cs
    'End Function
    Shared Function GetCurrent(Period As Period, Contracts As List(Of Contract)) As List(Of Contract)
        If Not IsNothing(Contracts) Then

            Contracts = Contracts.OrderBy(Function(x) x.DateStart).ToList
            Dim lst As New List(Of Contract)
            For i = 0 To Contracts.Count - 1
                If Contracts.Count > 1 Then
                    If Not Contracts(i).DateStart = Date.MinValue Then
                        If (i + 1) < Contracts.Count Then
                            Contracts(i).DateEnd = DateAdd(DateInterval.Day, -1, Contracts(i + 1).DateStart)
                        Else
                            If IsNothing(Contracts(i).DateEnd) Then Contracts(i).DateEnd = Date.Today
                        End If
                        Dim pp = _period.CheckPeriodOverlap(Period, New Period With {.DateStart = Contracts(i).DateStart, .DateEnd = Contracts(i).DateEnd})
                        If Not IsNothing(pp) Then
                            If pp("within") Or pp("intersecting") Then
                                lst.Add(Contracts(i))
                                Exit For
                                'ElseIf pp("intersecting") Then
                                '    lst.Insert(0, Contracts(i))
                            End If
                        End If
                    End If
                End If
            Next
            Return lst
        End If
        Return Nothing
    End Function

    Shared Function Current(info As ContractDto) As DataTable

        Dim cntrct = (From r In _contract.GetAll(info)
                      Group By k = r.Employee.id Into c = Group
                      Select k, Leafs = (From g In c Select g).OrderBy(Function(x) x.DateStart).ToList).CopyToDataTable


        Dim cs = New Dictionary(Of Integer, List(Of Contract))

        If cntrct.Rows.Count > 0 Then
            If Not IsNothing(info.Period) Then
                For Each c In cntrct.Rows
                    Dim lst As New List(Of Contract)
                    For i = 0 To c(1).Count - 1

                        If c(1).count > 1 Then

                            If Not c(1)(i).DateStart = Date.MinValue Then

                                If (i + 1) < c(1).count Then
                                    c(1)(i).DateEnd = DateAdd(DateInterval.Day, -1, c(1)(i + 1).DateStart)
                                Else
                                    If IsNothing(c(1)(i).DateEnd) Then c(1)(i).DateEnd = Date.Today
                                End If

                                Dim pp = _period.CheckPeriodOverlap(info.Period, New Period With {.DateStart = c(1)(i).DateStart, .DateEnd = c(1)(i).DateEnd})

                                If pp("within") Then
                                    lst.Add(c(1)(i))
                                    Exit For
                                ElseIf pp("intersecting") Then
                                    lst.Add(c(1)(i))
                                End If
                            End If
                        End If
                    Next
                    If lst.Count > 0 Then cs.Add(c(0), lst)
                Next
            End If
        End If
        Return cs.CopyToDataTable
    End Function
    Shared Function Rename()
        Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.Document & " and field=" & _structure.collection.document.contract)
                Join e In ds.Tables("Relation").Select("field=" & _structure.field.document.contract) On r!value Equals e!value
                Join en In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On e!value Equals en!object
                Select en!value).ToList
    End Function

    Shared Function Create(_info As ContractSetDto)


        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then
            Dim _contract = New Contract
            Dim infoc = New ContractDto
            infoc.Employeeid = _info.Employee.id
            infoc.Redis = 2

            Dim cntrs = GetAll(infoc)
            '_contract.collectionid = info.collectionid
            _contract.DateStart = _info.doc.Date

            If cntrs.Where(Function(x) x.DateStart >= _contract.DateStart).ToList.Count > 0 Then Return Nothing
            If cntrs.Count > 0 Then
                    _contract.Name = cntrs.First.Name.NewNumber(1, "[Name]:-:[00]", False)
                Else
                    _contract.Name = _info.Employee.id.Name(_info.user) & "-01"
                End If

                _contract.Account = _info.Account

                _contract.id = _data.Insert.NewObject(_info.user)

            Dim svs = New List(Of SetDataItem)
            svs.Add(New SetDataItem With {.Object = _info.doc.id, .Field = _structure.field.document.contract, .Value = _contract.id})
            svs.Add(New SetDataItem With {.Object = _contract.id, .Field = _structure.field.identif.account, .Value = _contract.Account.id})
            svs.Add(New SetDataItem With {.Object = _contract.id, .Field = _structure.field.identif.name, .Value = _contract.Name})
            svs.Add(New SetDataItem With {.Object = _contract.id, .Field = _structure.field.chrono.DateStart, .Value = _contract.DateStart})
            svs.Add(New SetDataItem With {.Object = _contract.id, .Field = _structure.field.employment.salary, .Value = 0})

            SaveMany(New SetData With {.items = svs, .user = _info.user})

            RedisDb.HashSet(_info.user.License + ":Contracts", _contract.id.ToString, System.Text.Json.JsonSerializer.Serialize(_contract).ToString)


                Return _contract
            End If
            Return Nothing
    End Function

    Shared Function ContractAllowanceSet(_info As AllowanceSetDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then


            Dim myAllowance = _info.Contract.Allowances.Where(Function(x) x.Account.id = _info.Welfare).SingleOrDefault

            If IsNothing(myAllowance) Then
                myAllowance = New Allowance
                myAllowance.id = _data.Insert.NewObject(_info.user)
                myAllowance.Account = New Account With {.id = _info.Welfare, .Name = .id.Name(_info.user)}
                myAllowance.Name = myAllowance.Account.Name & " - " & _info.Scale.Name(_info.user)
                _info.Contract.Allowances.Add(myAllowance)
            End If

            myAllowance.Amount = (From r In ds.Tables("decimal").Select("object= " & _info.Scale & " and field= " & _structure.field.quant.amount) Select r!value).SingleOrDefault

            Dim svs = New List(Of SaveDto)
            svs.Add(New SaveDto With {.Object = _info.Contract.id, .Field = _structure.field.employment.welfare, .Value = myAllowance.id})
            svs.Add(New SaveDto With {.Object = myAllowance.id, .Field = _structure.field.employment.allowance, .Value = _info.Welfare})
            svs.Add(New SaveDto With {.Object = myAllowance.id, .Field = _structure.field.generic.scale, .Value = _info.Scale})

            Save(svs, _info.user)

            RedisDb.HashSet(_info.user.License + ":Contracts", _info.Contract.id.ToString, System.Text.Json.JsonSerializer.Serialize(_info.Contract).ToString)

            Return _info.Contract
        End If
        Return Nothing
    End Function
    Shared Function ContractProjectSet(_info As ProjectSetDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim MyContract = _info.Employee.Contract.Where(Function(x) x.id = _info.Contractid).SingleOrDefault

            If IsNothing(MyContract) Then Return Nothing

            'Dim myProjects = If(IsNothing(MyContract.Projects), New List(Of Project), MyContract.Projects.Where(Function(x) x.Account.id = _info.Project.id).ToList)

            'If IsNothing(MyContract.Projects) Then MyContract.Projects = New List(Of Project)

            If IsNothing(MyContract.Projects) Then MyContract.Projects = New List(Of Project)

            If IsNothing(MyContract.Projects.Where(Function(x) x.id = _info.Project.id).SingleOrDefault) Then

                Dim myProject = New Project
                myProject.id = _info.Project.id
                myProject.Name = _info.Project.id.Name(_info.user)
                myProject.Quota = _info.Project.Quota

                MyContract.Projects.Add(myProject)

                Dim svs = New List(Of SaveDto)
                svs.Add(New SaveDto With {.Object = MyContract.id, .Field = _structure.field.identif.project, .Value = myProject.id})
                svs.Add(New SaveDto With {.Object = myProject.id, .Field = _structure.field.quant.percentage, .Value = _info.Project.Quota})

                Save(svs, _info.user)

                RedisDb.HashSet(_info.user.License + ":Contracts", MyContract.id.ToString, System.Text.Json.JsonSerializer.Serialize(MyContract).ToString)
                RedisDb.HashSet(_info.user.License + ":Employee", _info.Employee.id.ToString, System.Text.Json.JsonSerializer.Serialize(_info.Employee).ToString)

            End If

            Return MyContract
            End If
            Return Nothing
    End Function
End Class
