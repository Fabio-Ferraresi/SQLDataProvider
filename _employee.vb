Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports ServiceStack.Text.Common
Imports StackExchange.Redis
Imports System.Data
Imports System.Diagnostics.Eventing
Imports System.IO
Imports System.Reflection.Metadata
Imports System.Runtime.CompilerServices
Imports System.Security.AccessControl
Imports System.Security.Principal
Imports System.Text.Json
Imports System.Xml

Public Class _employee

    Shared Function GetAll(info As EmployeeDto) As List(Of Employee)

        If IsNothing(info.user) Then
            info.user = User
        End If

        'ds = SetDB(info.user)

        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)

            'info.Redis = 2

            If Not (RedisDb.KeyExists(info.user.License + ":Employee") And info.Redis = 0) Then

                Dim _prs As New DataTable

                If 1 And info.Info Then
                    _prs = _person.AsTable(info.Person)
                End If

                Dim _ctr As New DataTable
                If 2 And info.Info Then
                    If Not IsNothing(info.Contract) Then
                        info.Contract.Redis = info.Redis
                        info.Contract.Employeeid = info.Employeeid
                        info.Contract.user = info.user

                        'If 64 And info.Contract.ContractInfo Then
                        '    info.Contract.Active = 1
                        'End If

                        _ctr = _contract.AsTable(info.Contract)

                    End If
                End If

                Dim _dsr As New DataTable
                If 4 And info.Info Then
                    If Not IsNothing(info.Dossier) Then
                        If info.Dossier.Redis = 0 Then info.Dossier.Redis = info.Redis
                        info.Dossier.Employeeid = info.Employeeid
                        info.Dossier.user = info.user
                        _dsr = _dossier.AsTable(info.Dossier)

                    End If
                End If

                Dim _lns As New DataTable
                If 8 And info.Info Then
                    If Not IsNothing(info.Loan) Then
                        If info.Loan.Redis = 0 Then info.Loan.Redis = info.Redis
                        If info.Employeeid > 0 Then info.Loan.Employeeid = info.Employeeid
                        _lns = _loan.AsTable(info.Loan)
                    End If
                End If

                Dim _mbr As New DataTable
                If 16 And info.Info Then
                    If Not IsNothing(info.Membership) Then
                        If info.Membership.Redis = 0 Then info.Membership.Redis = 2
                        info.Membership.Employeeid = info.Employeeid
                        _mbr = _membership.AsTable(info.Membership)
                    End If
                End If

                Dim _arr As New DataTable
                If 32 And info.Info Then
                    If Not IsNothing(info.Arrears) Then
                        info.Arrears.Employeeid = info.Employeeid
                        '_arr = _arrears.AsTable(info.Arrears)

                        info.lumpsum = New LumpSumDto With {.Employeeid = info.Employeeid, .detailid = _structure.field.document.arrears, .Redis = 2, .user = info.user}
                        _arr = _lumpsum.AsTable(info.lumpsum)
                    End If
                End If

                Dim Docs = _correspondence.Getdoc(info.Employeeid, _structure.Field.document.contract)
                Dim Active As New Dictionary(Of Integer, Boolean)


                Dim _bank As New DataTable
                If 256 And info.Info Then
                    _bank = (From r In ds.Tables("Relation").Select("field=" & _structure.field.identif.BankAccount)
                             Join a In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals a!Object
                             Join b In ds.Tables("Relation").Select("Field=" & _structure.field.identif.bank) On r!value Equals b!Object
                             Join bn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On b!value Equals bn!Object
                             Group By key = r!object Into c = Group
                             Select key, Leafs = (From g In c Select New BankAccount With {.id = g.r!value,
                                                           .Name = g.a!value,
                                                           .Bank = New Bank With {.id = g.b!value, .Name = g.bn!value}
                                                           }).ToList).CopyToDataTable
                End If


                Dim employees = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.employee & If(info.Employeeid > 0, " and value=" & info.Employeeid, Nothing))
                                 Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals n!object
                                 Join c In ds.Tables("Relation").Select("Field=" & _structure.field.identif.company & If(info.Companyid > 0, " and value=" & info.Companyid, Nothing)) On r!value Equals c!object
                                 Join p In ds.Tables("Relation").Select("field=" & _structure.field.identif.person) On r!value Equals p!object
                                 Join pn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On p!value Equals pn!object
                                 Group Join t In ds.Tables("Relation").Select("Field=" & _structure.field.generic.type) On r!value Equals t!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                 Group Join tn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On If(IsNothing(gtd), Nothing, gtd!value) Equals tn!object Into gtn = Group From gtnd In gtn.DefaultIfEmpty
                                 Group Join i In ds.Tables("ShortText").Select("field=" & _structure.field.Employment.AttendanceMachine) On r!value Equals i!object Into gi = Group From gid In gi.DefaultIfEmpty
                                 Group Join contract In _ctr On r!value Equals contract!key Into gc = Group From gcd In gc.DefaultIfEmpty
                                 Group Join dossier In _dsr On r!value Equals dossier!key Into gd = Group From gdd In gd.DefaultIfEmpty
                                 Group Join loan In _lns On r!value Equals loan!key Into gl = Group From gld In gl.DefaultIfEmpty
                                 Group Join membership In _mbr On r!value Equals membership!key Into gm = Group From gmd In gm.DefaultIfEmpty
                                 Group Join arrears In _arr On r!value Equals arrears!key Into ga = Group From gad In ga.DefaultIfEmpty
                                 Group Join bank In _bank On r!value Equals bank!key Into gb = Group From gbd In gb.DefaultIfEmpty
                                 Select New Employee With {.id = r!value,
                                      .Name = n!value,
                                      .Person = New Person With {.id = p!value, .Name = pn!value},
                                      .Type = If(IsNothing(gtd), Nothing, New ContractType With {.id = 1, .Stringid = gtnd!value}),
                                      .Contract = If(IsNothing(gcd), Nothing, gcd(1)),
                                      .Account = If(IsNothing(gcd), New Account, If(IsNothing(gcd(1)(0).department), New Account, New Account With {.id = gcd(1)(0).department.id})),
                                      .Dossier = If(IsNothing(gdd), Nothing, gdd(1)),
                                      .Loan = If(IsNothing(gld), Nothing, gld(1)),
                                      .Membership = If(IsNothing(gmd), Nothing, gmd(1)),
                                      .lumpsum = If(IsNothing(gad), Nothing, gad(1)),
                                      .Company = New Company With {.id = c!value, .Name = info.user.Company.Name},
                                      .Active = If(IsNothing(gcd), True, DirectCast(gcd(1), List(Of Contract)).Where(Function(x) Not IsNothing(x.DateEnd)).Count = 0), 'If(IsNothing(.Dossier), Nothing, If(.Dossier.Where(Function(x) x.Account.id = stringidid("_termination_")).Count > 0, 0, -1)), 'If(IsNothing(gcd), Nothing, gcd(1)(0).employee.active), 'x.Value,
                                      .AttendanceMachineId = If(IsNothing(gid), Nothing, gid!value),
                                      .BankAccount = If(IsNothing(gbd), Nothing, CType(gbd(1), List(Of BankAccount)).Last)
                                      }).ToList

                If _dsr.Rows.Count > 0 Then
                    Dim _employees = employees.Where(Function(x) Not IsNothing(x.Dossier)).ToList
                    If _employees.Count > 0 Then
                        employees = _employees
                    End If

                End If

                If _ctr.Rows.Count > 0 Then

                    Dim _employees = employees.Where(Function(x) Not IsNothing(x.Contract)).Where(Function(y) Not IsNothing(y.Contract.Where(Function(z) Not IsNothing(z.Branch)))).Where(Function(x) Not IsNothing(x.Contract)).ToList
                    If _employees.Count > 0 Then
                        employees = _employees
                    End If
                End If

                If info.Redis <> 2 Then
                    Dim pp = (From p In employees
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Employee")
                    RedisDb.HashSet(info.user.License + ":Employee", pp)
                End If
                Return employees
            End If

            If info.Employeeid > 0 Then
                Dim l As New List(Of Employee)
                Dim e = RedisDb.hashget(info.user.License + ":Employee", info.Employeeid)
                If e.hasvalue Then
                    Dim _employee = JsonSerializer.Deserialize(Of Employee)(e)
                    l.Add(_employee)
                    Return l
                End If
            Else
                Dim _employees As HashEntry() = RedisDb.hashgetall(info.user.License + ":Employee")
                Return _employees.Select(Function(x) JsonSerializer.Deserialize(Of Employee)(x.Value)).ToList
            End If
        End If
        Return Nothing
    End Function

    Shared Function AsTable(info As EmployeeDto) As DataTable
        If Not IsNothing(info) Then

            Return (From r In GetAll(info)
                    Group By key = If(IsNothing(r.Person), Nothing, r.Person.id) Into c = Group
                    Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
        End If
        Return New DataTable
    End Function
    Shared Function Create(_info As EmployeeSetDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            '-------------------------------------------------------------------Person

            If _info.Person.id > 0 Then
                If Not _info.Person.id.Exists(_info.user) Then
                    Return Nothing
                End If
            Else
                ''_info.Person.id = _info.Person.Name.GePersontid
                'If _info.Person.id = 0 Then
                '    Dim personset As New PersonSetDto
                '    personset.Name = _info.Person.Name
                '    personset.Date = _info.Person.Date
                '    _info.Person = _person.Create(personset)
                'End If
            End If

            '-------------------------------------------------------------------is Eployed
            Dim Employee = _info.Person.Name.GetEmployee(_info.user)

            '-------------------------------------------------------------------Employee

            If IsNothing(Employee.id) Then

                Employee.Person = _info.Person
                Employee.Company = New Company With {.id = _info.user.Company.id, .Name = _info.user.Company.Name, .Acronym = _info.user.Company.Acronym}
                'Employee.collectionid = _structure.collection.identity.employee
                Employee.Name = _collection.LastName(Employee, _info.user).NewNumber(1, _account.NameFormat(_info.Contract.Account, _info.user), False)
                Employee.Dossier = New List(Of Dossier)

                Employee.id = _data.Insert.NewObject(_info.user)

                Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}

                cmd.items.Add(New SetDataItem With {.[Object] = _structure.cluster.identity, .Field = _structure.collection.identity.employee, .Value = Employee.id})
                cmd.items.Add(New SetDataItem With {.[Object] = Employee.id, .Field = _structure.field.identif.name, .Value = Employee.Name})
                cmd.items.Add(New SetDataItem With {.[Object] = Employee.id, .Field = _structure.field.identif.company, .Value = Employee.Company.id})
                cmd.items.Add(New SetDataItem With {.[Object] = Employee.id, .Field = _structure.field.identif.person, .Value = Employee.Person.id})

                _data.SaveMany(cmd)
            End If

            '-------------------------------------------------------------------Corresprondence
            'If Employee.id.IsActive(_info.user) Then
            '    Dim a = 0

            'End If

            If IsNothing(_info.Correspondence) Then Return Nothing

            If IsNothing(_info.Correspondence.doc) Then

                Dim _docDto As New CorrespondenceSetDto
                _docDto.employee = Employee
                _docDto.Account = New Account With {.id = If(IsNothing(_info.Correspondence.Account.StringId), _info.Correspondence.Account.id, _account.Id(_info.Correspondence.Account.StringId, _info.user))} '_info.Correspondence.Account
                _docDto.Date = Today
                _docDto.Recipient = _info.Person.id
                _docDto.Sender = Employee.Company.id
                _docDto.Subject = _docDto.Account.id.Name(_info.user) '"Contract of employment"
                _docDto.user = _info.user
                _docDto.Contract = _info.Contract

                Employee = _correspondence.CreateDoc(_docDto)

            End If


            RedisDb.HashSet(_info.user.License + ":Employee", Employee.id.ToString, System.Text.Json.JsonSerializer.Serialize(Employee).ToString)

            Return Employee
        End If
        Return Nothing

    End Function
End Class
Module EmployeeModule
    <Extension>
    Function IsActive(id As Integer, _user As User) As Boolean

        Return _employee.GetAll(New EmployeeDto With {.Employeeid = id, .Redis = 2}).FirstOrDefault.Active

    End Function

    <Extension>
    Function GetEmployee(Name As String, _user As User) As Employee
        Dim Personid As Integer = Name.GePersontid(_user)
        Dim Employeeid = Personid.GetEmployeeid(_user)

        Return _employee.GetAll(New EmployeeDto With {.Employeeid = Employeeid, .Info = 7, .Redis = 2}).FirstOrDefault

    End Function


End Module