Imports System.Collections.Immutable
Imports System.ComponentModel
Imports System.Data
Imports System.Dynamic
Imports System.IO
Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports System.Text.Json
Imports Microsoft.SqlServer
Imports Objects
Imports ServiceStack
Imports ServiceStack.Redis
Imports StackExchange.Redis
Imports StackExchange.Redis.KeyspaceIsolation
Imports Syncfusion
Imports Syncfusion.DocIO.DLS

Public Class DataProvider
    Implements IDataProvider

    Public Function IsServerAlive() As Boolean
        Try
            Return RedisDb.Ping()
        Catch ex As Exception
            Return False
        End Try
    End Function
    Public Function FullData(objectid As Integer, user As User, Optional extended As Integer = 0, Optional IncludeGroup As Boolean = False) As Dictionary(Of Integer, Object) Implements IDataProvider.FullData
        Dim lst = objectid.FullData(user, extended, IncludeGroup)
        Return lst
    End Function




    Public Sub PopulateCache(token As String) Implements IDataProvider.PopulateCache

        SystemStructure()

        Dim license = GetClaimValue(token, "License")

        If IsNothing(RedisDb) Then RedisDb = RedisConnect(token)

        If IsNothing(RedisDb) Then
            Console.WriteLine("Redis not Running")
            Exit Sub
        End If

        If IsNothing(license) Then Exit Sub

        If Not RedisDb.KeyExists(license + ":Structure") Then
            RedisDb.StringSet(license + ":Structure", System.Text.Json.JsonSerializer.Serialize(_data._structure), TimeSpan.FromHours(18))
        End If

        DBTablesBoolValue = BoolValue()
        DbConnection(token)
        If Not cds.ContainsKey(license) Then ReadSql(license)

    End Sub



    Public Function GetDB(token As String) As DataSet Implements IDataProvider.GetDB

        If Not IsNothing(token) Then
            Dim license = GetClaimValue(token, "License")

            If cds.containskey(license) Then
                If cds.count > 0 Then
                    ds = cds(license)
                End If
            Else
                PopulateCache(token)
                Console.WriteLine("Token Provided Successfully.")
            End If

            Return ds
        Else
            Console.WriteLine("License Not Validated")
            Return Nothing
        End If
    End Function

    Public Function GetPdf() As MemoryStream Implements IDataProvider.GetPdf
        Return _pdf.GetPdf
    End Function

    Public Function GetStructure() As Object Implements IDataProvider.GetStructure
        Return _structure
    End Function


    Public Function Changeid(oldid As Integer, id As Integer, _user As User) As Boolean Implements IDataProvider.Changeid

        SetDB(_user)

        If Not IsNothing(_user.License) Then
            ds = cds(_user.License)
            If (From r In ds.Tables("Relation").Select("value=" & id)).Any = 0 Then
                Change.ObjectId(oldid, id, _user)
                Return True
            Else
                Return False
            End If
        End If
        Return False
    End Function

    Public Function Persons(info As PersonDto) As List(Of Person) Implements IDataProvider.Persons
        Return _person.GetAll(info)
    End Function

    Public Function CreatePerson(_personset As PersonSetDto) As Person Implements IDataProvider.CreatePerson
        Return _person.Create(_personset)
    End Function

    Public Function Employees(info As EmployeeDto) As List(Of Objects.Employee) Implements IDataProvider.Employees 'objectid As Integer, PersonInfo As Integer, period As Period) As List(Of Employee) Implements IDataProvider.Employees
        'Return _employee.GetAll(objectid, PersonInfo, Period)
        Return _employee.GetAll(info)
    End Function

    'Public Function SyStructure() As String Implements IDataProvider.SyStructure
    '    If Not IsNothing(User.License) Then
    '        If Not IsNothing(User) Then
    '            Return _system.AsXml.ToString
    '        Else
    '            Return Nothing
    '        End If
    '    Else
    '        Return Nothing
    '    End If
    'End Function

    Public Function SetLanguage(Language As String) As String Implements IDataProvider.SetLanguage

        For Each l In _structure.languages
            If l.key = Language Then
                User.Language = l.value
                Return l.value
            End If
        Next
        Return Nothing
    End Function

    Public Function SideBarGet(user As User) As Nodes Implements IDataProvider.SideBarGet
        If Not IsNothing(user.License) Then
            Return _sidebar.GetSidebar(user)
        End If
        Return Nothing
    End Function
    'Public Function ViewControls(objectid As Integer) As List(Of ViewControl) Implements IDataProvider.ViewControls
    '    If Not IsNothing(User.License) Then
    '        Return _sidebar.GetViewControl(objectid)
    '    End If
    '    Return Nothing
    'End Function

    Public Function Artwork(id As String) As Artwork Implements IDataProvider.Artwork
        Return _artwork.GetArtwork(id)
    End Function

    Public Sub Refresh(license As String) Implements IDataProvider.Refresh

        cds.remove(license)

        If Not IsNothing(RedisDb) Then
            Dim pt = license + ":*"
            Dim kl = CType(RedisDb, StackExchange.Redis.IDatabase).HashKeys(pt,)
            RedisDb.KeyDelete(license + ":*")

        End If
        ReadSql(license)
    End Sub

    Public Function Events(info As EventDto) As List(Of [Event]) Implements IDataProvider.Events
        Return _event.GetAll(info)
    End Function

    Public Function EventsList(info As EventDto) As Dictionary(Of String, Dictionary(Of String, Date)) Implements IDataProvider.EventsList
        Return _event.GetFlat(info)
    End Function

    Public Function Companies(objectid As Integer) As List(Of Company) Implements IDataProvider.Companies
        Return Nothing '_company.GetAll(objectid)
    End Function

    Public Function CompanyGet(info As CompanyDto) As List(Of Company) Implements IDataProvider.CompanyGet
        Return _company.GetAll(info)
    End Function
    Public Function CompanySet(info As CompanyDto) As Company Implements IDataProvider.CompanySet
        Return _company.Create(info)
    End Function

    Public Function SettingsGet(info As XmlGetDto) As String Implements IDataProvider.SettingsGet
        Return _settings.GetSetting(info)
    End Function

    Public Sub UploadXml(info As SaveDto, _user As User) Implements IDataProvider.UploadXml
        _xml.Upload(info, _user)
    End Sub

    Public Function Loan(info As Object) As List(Of Loan) Implements IDataProvider.Loan
        Return _loan.GetAll(info)
    End Function

    Public Function ContractGet(info As ContractDto) Implements IDataProvider.ContractGet
        Return _contract.GetAll(info)
    End Function
    Public Function Correspondence(info As CorrespondenceGetDto) Implements IDataProvider.Correspondence
        Return _correspondence.GetAll(info)
    End Function

    Public Function PayrollGet(info As PayrollDto) As Object Implements IDataProvider.PayrollGet
        Return _payroll.GetAll(info)
    End Function
    Public Function UsersGet(info As UserGetDto) As List(Of User) Implements IDataProvider.UsersGet
        Return _user.UsersGet(info)
    End Function
    Public Function GetUser(token As String, login As Login) As User Implements IDataProvider.UserGet
        User = _user.UserGet(token, login)
        Return User
    End Function

    Public Function GetElementData(DataObject As Dictionary(Of Integer, Object), ObjectType As Integer, ObjectId As Integer) As Dictionary(Of Integer, Object) Implements IDataProvider.GetElementData
        Return GetElementData(DataObject, ObjectType, ObjectId)
    End Function

    Public Function AllowancesGet(info As WelfareDto) As List(Of Allowances) Implements IDataProvider.AllowancesGet
        Return _allowances.AllowancesGet(info)
    End Function
    Public Function Allowance(info As ContractDto) As List(Of Welfare) Implements IDataProvider.Allowance
        Return _allowances.GetAll(info)
    End Function
    Public Function Membership(info As ItemDto) As List(Of Membership) Implements IDataProvider.Membership
        Return _membership.GetAll(info)
    End Function

    Public Function Arrears(info As ArrearsDto) As List(Of Arrears) Implements IDataProvider.Arrears
        Return _arrears.GetAll(info)
    End Function

    Public Function GetName(id As Integer, _user As User) As String Implements IDataProvider.GetName
        Return id.Name(_user)
    End Function



    Public Function Selection(objectid As Object, User As User) As List(Of Identity) Implements IDataProvider.Selection
        Return _menu.Selection(objectid, User)
    End Function

    Public Function Disciplinary(info As CorrespondenceGetDto) As Object Implements IDataProvider.Disciplinary
        Return _disciplinary.GetAll(info)
    End Function

    Public Function ReadBitmap() As List(Of String) Implements IDataProvider.ReadBitmap
        Return _bitmap.ReadBitMap
    End Function

    Public Function SaveData(data As SetData) As Integer Implements IDataProvider.SaveData
        Return _data.SaveMany(data)
    End Function

    Public Sub Save(SaveDtos As List(Of SaveDto), _user As User) Implements IDataProvider.Save
        _data.Save(SaveDtos, _user)
    End Sub

    Public Sub SaveMany(SaveDtos As List(Of SaveDto), _user As User) Implements IDataProvider.SaveMany
        _data.SaveMany(SaveDtos, _user)
    End Sub

    'Public Function CntxMenu(objectid As Integer, _user As User) As Dictionary(Of String, Object) Implements IDataProvider.CntxMenu
    '    Return _menu.GetMenus(objectid, _user)
    'End Function

    Public Function GetToken(License As Objects.License) As Object Implements IDataProvider.GetToken
        Return _token.GenerateToken(License)
    End Function

    Public Function PersonsAsTable(info As PersonDto) As DataTable Implements IDataProvider.PersonsAsTable
        Return _person.AsDataTable(info)
    End Function

    Public Function StatutoryLeave(_user As RateDto) As StatutoryLeave Implements IDataProvider.StatutoryLeave
        Return _leave.GetLeaveRules(_user)
    End Function


    Public Sub Qr(cstart As Integer, cend As Integer) Implements IDataProvider.Qr
        _qrcode.DrawQrCode(cstart, cend)
    End Sub

    Public Function CreateObject(_object As SaveDto, _user As User) Implements IDataProvider.CreateObject
        Dim cmp As New List(Of SaveDto)
        cmp.Add(_object)
        Return _data.Save(cmp, _user)
    End Function
    Public Function CreateObjects(_objects As List(Of SaveDto), _user As User) As Object Implements IDataProvider.CreateObjects
        Return _data.SaveMany(_objects, _user)
    End Function

    Public Function CorrespondenceSet(_doc As CorrespondenceSetDto) As Correspondence Implements IDataProvider.CorrespondenceSet
        Return _correspondence.CreateDoc(_doc)
    End Function
    Public Function ImportWord(_info As SaveDto, _user As User) As String Implements IDataProvider.ImportWord
        Return _correspondence.ImportDoc(_info, _user)
    End Function
    Public Function ReadAttachment(_doc As CorrespondenceReadDto) As String Implements IDataProvider.ReadAttachment
        Return _correspondence.ReadAttachment(_doc)
    End Function
    Public Function ReadTemplate(_doc As TemplateGetDto) As String Implements IDataProvider.ReadTemplate
        Return _template.ReadTemplate(_doc)
    End Function
    Public Sub SetTemplate(_info As TemplateSetDto) Implements IDataProvider.SetTemplate
        _template.SaveTemplate(_info)
    End Sub
    Public Sub SettingsImport(info As SettingsImportDto) Implements IDataProvider.SettingsImport
        _settings.Import(info)
    End Sub

    Public Function Licenses() As List(Of Subscription) Implements IDataProvider.Licenses
        Return _subscriber.GetAll()
    End Function

    'Public Function GetUser(login As Login, environment As String) As User Implements IDataProvider.GetUser
    '    Return _subscriber.GetLicense(login, environment)
    'End Function
    Public Function GetLicense(login As Login, environment As String, license As String) As String Implements IDataProvider.GetLicense
        Return _subscriber.GetLicense(login, environment, license)
    End Function

    Public Function GetCountry(country As CountryDto) As Object Implements IDataProvider.GetCountry
        Return _country.GetAll(country)
    End Function

    Public Function CreateUser(info As Register) As Object Implements IDataProvider.CreateUser
        Return _subscriber.Register(info)
    End Function

    Public Sub SetAllowance(info As WelfareDto) Implements IDataProvider.SetAllowance
        _allowances.Create(info)
    End Sub

    Public Function CreateEmployee(info As EmployeeSetDto) As Object Implements IDataProvider.CreateEmployee
        Return _employee.Create(info)
    End Function

    'Public Function JsonTree(user As User) As Object Implements IDataProvider.JsonTree
    '    Return _sidebar.JsonTree(user)
    'End Function

    Public Function GetRates(info As RateDto) As Object Implements IDataProvider.GetRates
        Return _statutory.GetRate(info)
    End Function

    Public Sub ImageSetBinary(info As SetData) Implements IDataProvider.ImageSetBinary
        _Image.Set(info)
    End Sub
    Public Function ImageGetBinary(info As SetData) As String Implements IDataProvider.ImageGetBinary
        Return _Image.Get(info)
    End Function


    Public Sub ImageUpload(info As SaveDto, _user As User) Implements IDataProvider.ImageUpload
        _Image.Upload(info, _user)
    End Sub

    Public Function StatutoryDoc(info As RateDto) As XDocument Implements IDataProvider.StatutoryDoc
        Return _statutory.GetStatutory(info)
    End Function

    Public Function Period(info As PeriodDto) As List(Of Period) Implements IDataProvider.Period
        Return _period.GetAll(info)
    End Function

    Public Function ImportAttendance(info As PayrollDto) As Object Implements IDataProvider.ImportAttendance
        Return _attendance.ProcessData(info)
    End Function



    Public Function Absences(info As AbsenceDto) As Object Implements IDataProvider.Absences
        'Return _dossier.Read(info)
        Return _attendance.Absences(info)
    End Function

    Public Function GetValue(info As SaveDto, user As User) As Object Implements IDataProvider.GetValue
        Return _object.GetValue(info, user)
    End Function

    Public Async Function RepositoryGet(info As SaveDto) As Task(Of String) Implements IDataProvider.RepositoryGet
        Return Await _Image.RepositoryGet(info)
    End Function

    Public Async Function RepositorySet(info As SaveDto) As Task(Of String) Implements IDataProvider.RepositorySet
        Return Await _Image.RepositorySet(info)
    End Function

    Public Sub DeleteObject(objectid As Integer, _user As User) Implements IDataProvider.DeleteObject
        _data.Edit.DeleteObject(objectid, _user)
    End Sub
    Public Sub DeleteValue(objectid As Integer, fieldid As Integer, _user As User) Implements IDataProvider.DeleteValue
        _data.Edit.DeleteValue(objectid, fieldid, _user)
    End Sub

    Public Function JobGet(info As JobDto) As List(Of Job) Implements IDataProvider.JobGet
        Return _job.GetAll(info)
    End Function

    Public Function PaySlipPrint(info As PaySlipDto) As Object Implements IDataProvider.PaySlipPrint

        Return _payslip.Print(_payslip.Calculate(info))
    End Function

    Public Function AbsencesCreate(info As AbsenceDto) As Employee Implements IDataProvider.AbsencesCreate
        Return _dossier.CreateAbsence(info)
    End Function



    Public Function ItemSet(info As DossierSetDto) As Dossier Implements IDataProvider.ItemSet
        Return _dossier.Create(info)
    End Function

    Public Function NewName(info As NameDto, user As User) As Object Implements IDataProvider.NewName
        Return _collection.LastName(info, user).NewNumber(1, _account.NameFormat(info.Account, user), False)
    End Function

    Public Function SetAccount(_info As GroupDto) As Account Implements IDataProvider.SetAccount
        Return _group.Create(_info)
    End Function

    Public Function GetTemplates(_info As TemplateGetDto) As List(Of Objects.Template) Implements IDataProvider.GetTemplates
        Return _template.GetAll(_info)
    End Function

    Public Function ContractAllowanceSet(info As AllowanceSetDto) As Contract Implements IDataProvider.ContractAllowanceSet
        Return _contract.ContractAllowanceSet(info)
    End Function

    Public Function ContractSet(info As CorrespondenceSetDto) As Correspondence Implements IDataProvider.ContractSet
        Dim emp = _correspondence.CreateDoc(info)

        Return emp
    End Function

    Public Function GetGroup(group As GroupDto, user As User) As Object Implements IDataProvider.GetGroup
        If Not IsNothing(group.id) Then
            Return _data.FullData(group.id, user, 11, True)
        ElseIf Not IsNothing(group.Stringid) Then
            Return _data.FullData(_account.Id(group.Stringid, user), user, 11, True)
        End If
        Return Nothing
    End Function

    Public Function LicenseSet(info As SubscriptionSetDto) As String Implements IDataProvider.LicenseSet
        Return _subscriber.LicenseSet(info)
        'Return _license.SetLicence(info)
    End Function

    Public Function UserSet(_info As UserSetDto) As User Implements IDataProvider.UserSet
        Return _user.UserSet(_info)
    End Function

    Public Function ContractProjectSet(info As ProjectSetDto) As Contract Implements IDataProvider.ContractProjectSet
        Return _contract.ContractProjectSet(info)
    End Function

    Public Function BioSet(info As ProfileDto) As String Implements IDataProvider.SetProfile
        Return _person.SetProfile(info)
    End Function

    Public Function InvoicesGet(info As InvoiceDto) As List(Of Invoice) Implements IDataProvider.InvoicesGet
        Return _invoice.GetAll(info)
    End Function

    Public Function GetHolidays(_user As User) As List(Of TimeSheet) Implements IDataProvider.GetHolidays
        Return _event.GetHolidays(_user)
    End Function

    Public Function GetHolidays(info As EventDto) As List(Of Objects.Event) Implements IDataProvider.GetHolidays
        If IsNothing(info.Period) Then info.Period = User.Period
        Return _event.GetHolidays(info)
    End Function
    Public Function GetEvents(info As EventDto) As List(Of Objects.Event) Implements IDataProvider.GetEvents
        Return _event.GetAll(info)
    End Function
    Public Function Signin(info As UserSetDto) As Object Implements IDataProvider.Signin
        Return _user.Signin(info)
    End Function

    Public Function UserVerify(token As String, code As String) As Object Implements IDataProvider.UserVerify
        Return _user.UserVerify(token, code)
    End Function

    Public Function DDecrypt(token As String) As String Implements IDataProvider.Decrypt
        Return DecryptString(token)
    End Function

    Public Function GetMsg(Stringtxt As Stringtxt) As String Implements IDataProvider.GetMsg
        Return _msg.GetMsg(Stringtxt.language, Stringtxt.code)
    End Function

    Public Function ValidateUsername(info As Login, Optional MinimumLength As Integer = 4, Optional MaximumLength As Integer = 12) As Integer Implements IDataProvider.ValidateUsername
        Return info.ValidateUsername(MinimumLength, MaximumLength)
    End Function

    Public Function ValidatePassword(info As Login, Optional MinimumLength As Integer = 8, Optional MaximumLength As Integer = 12) As Integer Implements IDataProvider.ValidatePassword
        Return info.ValidatePassword(MinimumLength, MaximumLength)
    End Function

    Public Function GetLabel() As String Implements IDataProvider.GetLabel
        Return _msg.Getlabel()
    End Function

    Public Function GetInputs(user As User) As Dictionary(Of String, List(Of Inputs)) Implements IDataProvider.GetInputs
        Return _input.GetInputs(user)
    End Function

    Public Sub SetJob(info As TemplateSetDto) Implements IDataProvider.JobSet
        _job.JobSet(info)
    End Sub

    Public Function GetConstants(stringid As String) As List(Of Constants) Implements IDataProvider.GetConstants
        Return _data.GetConstants(stringid)
    End Function

    Public Function CntxtMenu(menu As String) As CntxMenu Implements IDataProvider.CntxtMenu
        Return _sidebar.CntxMenu(menu)
    End Function

    Public Function GetLeaveDays(_info As AbsenceDto) As Object Implements IDataProvider.GetLeaveDays
        Return _leave.GetDays(_info)
    End Function

    Public Function SearchAll(info As SearchDto) As Object Implements IDataProvider.SearchAll
        Return _data.SearchAll(info)
    End Function

    Public Function GetLeaveTaken(_info As AbsenceDto) As Object Implements IDataProvider.GetLeaveTaken
        Return _leave.GetAll(_info)
    End Function

    Public Function PaySlipsGet(info As PaySlipDto) As Object Implements IDataProvider.PaySlipsGet
        Return _payslip.GetPayslips(info)
    End Function

    Public Function PaySlipGet(info As PaySlipDto) As Object Implements IDataProvider.PaySlipGet

        info = _attendance.Initialize(info)
        Return _payslip.Calculate(info)
    End Function

    Public Function GetPayrollPeriods(info As PayrollDto) As Object Implements IDataProvider.GetPayrollPeriods
        Return _payroll.GetPeriods(info)
    End Function

    Public Function GetLeaves(_info As AbsenceDto) As List(Of Leave) Implements IDataProvider.GetLeaves
        Return _leave.Getleaves(_info)
    End Function

    Public Function GetOffSprings(info As GroupDto) As Object Implements IDataProvider.GetOffSprings
        Return _group.Offsringsa(info.id, info.user)
    End Function

    Public Function JobOrderGet(info As GeneralDto) As List(Of JobOrder) Implements IDataProvider.JobOrderGet
        Return _joborder.GetAll(info)
    End Function
    Public Function TransitGet(info As GeneralDto) As List(Of Transit) Implements IDataProvider.TransitGet
        Return _transit.GetAll(info)
    End Function

    Public Function GetDocument(info As DocumentDto) As List(Of Account) Implements IDataProvider.GetDocument
        Return _documents.GetAll(info)
    End Function

    Public Function GetPorts(info As GeneralDto) As Object Implements IDataProvider.GetPorts
        Return _transit.GetPorts(info)
    End Function

    Public Function GetAccounts(info As GeneralDto) As Object Implements IDataProvider.GetAccounts
        Return _transit.GetAccounts(info)
    End Function

    Public Function TransitDocSet(info As TransitSetDto) As Identity Implements IDataProvider.TransitDocSet
        Return _transit.SetDocument(info)
    End Function

    Public Function GetHSCode(info As GeneralDto) As List(Of HSCode) Implements IDataProvider.GetHSCode
        Return _hscode.GetAll(info)
    End Function
    Public Function GetHSCodes(info As GeneralDto) As Chapters Implements IDataProvider.GetHSCodes
        Return _hscode.GetHSCode(info)
    End Function

    Public Function SetDocImage(info As ImageSetDto) As KeyValue Implements IDataProvider.SetDocImage
        Return _pdf.SetDocumentImage(info)
    End Function

    Public Function GetDocImage(info As ImageSetDto) As String Implements IDataProvider.GetDocImage
        Return _pdf.GetDocumentImage(info)
    End Function

    Public Function DBSettingsGet(info As XmlGetDto) As String Implements IDataProvider.DBSettingsGet
        Return _settings.GetDBSettings(info).ToString()
    End Function

    Public Function SelectionOptionsGet(info As XmlGetDto) As List(Of SelectionOptions) Implements IDataProvider.SelectionOptionsGet
        Return _xml.GetConstants(info)
    End Function

    Public Function XmlGet(info As XmlGetDto) As String Implements IDataProvider.XmlGet
        Dim xdoc = _xml.Load(info)

        If Not IsNothing(xdoc) Then
            Return _xml.Load(info).ToString
        End If
        Return Nothing

    End Function


End Class
Class sobj
    Property o As String
    Property f As String
    Property v As Integer
    Property Parent As String
End Class