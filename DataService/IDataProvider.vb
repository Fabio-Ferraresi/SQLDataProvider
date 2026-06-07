Imports System.Data
Imports System.Dynamic
Imports System.IO
Imports Objects
Imports Syncfusion.DocIO.DLS

Public Interface IDataProvider
    Function GetPdf() As MemoryStream
    Function FullData(objectid As Integer, user As User, Optional extended As Integer = 0, Optional IncludeGroup As Boolean = False) As Dictionary(Of Integer, Object)

    Function ReadBitmap() As List(Of String)

    Function GetStructure() As Object

    Function GetName(id As Integer, user As User) As String

    Function GetElementData(DataObject As Dictionary(Of Integer, Object), ObjectType As Integer, ObjectId As Integer) As Dictionary(Of Integer, Object)

    Sub PopulateCache(token As String)
    Function GetDB(token As String) As DataSet

    Function GetConstants(stringid As String) As List(Of Constants)

    Function CntxtMenu(menu As String) As CntxMenu

    Function SearchAll(info As SearchDto)

    Function GetOffSprings(info As GroupDto)
    '-------------------------------------------------------------------------------------------------------Users
    Function Signin(info As UserSetDto)
    Function UsersGet(info As UserGetDto) As List(Of User)
    Function UserGet(token As String, login As Login) As User
    Function UserSet(_user As UserSetDto) As User
    Function UserVerify(token As String, code As String)
    Function Decrypt(token As String) As String
    Function Licenses() As List(Of Subscription)
    Function LicenseSet(info As SubscriptionSetDto) As String
    Function GetLicense(login As Login, environment As String, license As String) As String
    Function CreateUser(info As Register)

    Function ValidateUsername(info As Login, Optional min As Integer = 4, Optional max As Integer = 12) As Integer

    Function ValidatePassword(info As Login, Optional MinimumLength As Integer = 8, Optional MaximumLength As Integer = 12) As Integer

    '-------------------------------------------------------------------------------------------------------Country
    Function GetHolidays(info As EventDto) As List(Of Objects.Event)
    Function GetMsg(Stringtxt As Stringtxt) As String

    Function GetLabel() As String
    '-------------------------------------------------------------------------------------------------------Statutory

    Function StatutoryDoc(info As RateDto) As XDocument
    Function GetCountry(Country As CountryDto)
    Function GetRates(info As RateDto)
    Function StatutoryLeave(info As RateDto) As StatutoryLeave
    Function GetHSCode(info As GeneralDto) As List(Of HSCode)
    Function GetHSCodes(info As GeneralDto) As Chapters
    '-------------------------------------------------------------------------------------------------------Events
    Function GetEvents(info As EventDto) As List(Of Objects.Event)
    Function GetHolidays(_user As User) As List(Of TimeSheet)
    '-------------------------------------------------------------------------------------------------------Company
    Function Changeid(oldid As Integer, id As Integer, _user As User) As Boolean
    Function GetToken(License As License)
    Function Companies(objectid As Integer) As List(Of Company)
    Function CompanyGet(info As CompanyDto) As List(Of Company)
    Function CompanySet(info As CompanyDto) As Company
    '-------------------------------------------------------------------------------------------------------Invoice
    Function InvoicesGet(info As InvoiceDto) As List(Of Invoice)
    Function JobOrderGet(info As GeneralDto) As List(Of JobOrder)
    Function TransitGet(info As GeneralDto) As List(Of Transit)
    Function TransitDocSet(info As TransitSetDto) As Identity
    '-------------------------------------------------------------------------------------------------------Employee
    Function Employees(info As EmployeeDto) As List(Of Employee)
    Function CreateEmployee(info As EmployeeSetDto)
    Function ContractGet(info As ContractDto)
    Function JobGet(info As JobDto) As List(Of Job)
    Sub JobSet(info As TemplateSetDto)
    Function ContractSet(info As CorrespondenceSetDto) As Correspondence


    '-------------------------------------------------------------------------------------------------------dossier

    Function Absences(info As AbsenceDto)
    Function AbsencesCreate(info As AbsenceDto) As Employee
    Function ItemSet(info As DossierSetDto) As Dossier
    '-------------------------------------------------------------------------------------------------------Correspondence
    Function Correspondence(info As CorrespondenceGetDto)
    Function CorrespondenceSet(_doc As CorrespondenceSetDto) As Correspondence
    Function ImportWord(_doc As SaveDto, _user As User) As String
    Function ReadAttachment(_doc As CorrespondenceReadDto) As String

    Function ReadTemplate(_doc As TemplateGetDto) As String
    Sub SetTemplate(_doc As TemplateSetDto)
    Function GetTemplates(_doc As TemplateGetDto) As List(Of Objects.Template)
    Function GetInputs(user As User) As Dictionary(Of String, List(Of Inputs))

    '-------------------------------------------------------------------------------------------------------Leave
    Function GetLeaveDays(_info As AbsenceDto)
    Function GetLeaveTaken(_info As AbsenceDto)
    Function GetLeaves(_info As AbsenceDto) As List(Of Leave)
    '-------------------------------------------------------------------------------------------------------Other
    Function GetGroup(group As GroupDto, user As User)
    Function SetAccount(Account As GroupDto) As Account
    Function Period(info As PeriodDto) As List(Of Period)
    Function Disciplinary(info As CorrespondenceGetDto)
    Function GetDocument(info As DocumentDto) As List(Of Account)
    Function GetPorts(info As GeneralDto)
    Function GetAccounts(info As GeneralDto)
    '-------------------------------------------------------------------------------------------------------Payroll
    Function PayrollGet(info As PayrollDto)
    Function GetPayrollPeriods(info As PayrollDto)
    Function PaySlipGet(info As PaySlipDto)
    Function PaySlipsGet(info As PaySlipDto)
    Function PaySlipPrint(info As PaySlipDto)
    Function ImportAttendance(info As PayrollDto)
    '-------------------------------------------------------------------------------------------------------
    Function ContractProjectSet(info As ProjectSetDto) As Contract
    Function ContractAllowanceSet(info As AllowanceSetDto) As Contract
    Function Allowance(info As ContractDto) As List(Of Welfare)
    Function AllowancesGet(info As WelfareDto) As List(Of Allowances)
    Sub SetAllowance(info As WelfareDto)
    Function Membership(info As ItemDto) As List(Of Membership)
    Function Arrears(info As ArrearsDto) As List(Of Arrears)
    Function Loan(info As Object) As List(Of Loan)

    Function GetValue(info As SaveDto, user As User)

    Function NewName(info As NameDto, user As User)

    '-------------------------------------------------------------------------------------------------------Persons
    Function Persons(info As PersonDto) As List(Of Person)
    Function PersonsAsTable(info As PersonDto) As DataTable
    Function CreatePerson(_personset As PersonSetDto) As Person
    Function SetProfile(info As ProfileDto) As String
    Function SideBarGet(user As User) As Nodes
    Sub UploadXml(info As SaveDto, _user As User)

    Function CreateObject(_object As SaveDto, _user As User)
    Function CreateObjects(_object As List(Of SaveDto), _user As User)



    'Function JsonTree(user As User)

    'Function SideBarDb(objectid As Integer) As List(Of SaveDto)
    'Sub ComposerXmlUpload(_xml As XmlUploadDto)
    'Function CntxMenu(objectid As Integer, user As User) As Dictionary(Of String, Object)
    'Function ViewControls(objectid As Integer) As List(Of ViewControl)
    Function Selection(objectid As Object, User As User) As List(Of Identity)
    'Function SyStructure() As String
    Function SetLanguage(Language As String) As String
    Function Artwork(id As String) As Artwork
    Function Events(info As EventDto) As List(Of Objects.Event)
    Function EventsList(info As EventDto) As Dictionary(Of String, Dictionary(Of String, Date))

    Function SettingsGet(info As XmlGetDto) As String
    Function DBSettingsGet(info As XmlGetDto) As String

    Function XmlGet(info As XmlGetDto) As String
    Function SelectionOptionsGet(info As XmlGetDto) As List(Of SelectionOptions)
    Sub SettingsImport(info As SettingsImportDto)
    Sub Refresh(license As String)

    '-------------------------------------------------------------------------------------------------------Image
    Function SetDocImage(info As ImageSetDto) As KeyValue

    Function GetDocImage(info As ImageSetDto) As String
    Sub ImageUpload(infdo As SaveDto, _user As User)
    Sub ImageSetBinary(info As SetData)
    Function ImageGetBinary(info As SetData) As String

    Function RepositoryGet(info As SaveDto) As Task(Of String)
    Function RepositorySet(info As SaveDto) As Task(Of String)
    '-------------------------------------------------------------------------------------------------------Save
    Function SaveData(data As SetData) As Integer
    Sub Save(SaveDtos As List(Of SaveDto), _user As User)

    Sub SaveMany(SaveDtos As List(Of SaveDto), _user As User)

    Sub Qr(cstart As Integer, cend As Integer)

    '-------------------------------------------------------------------------------------------------------Edit

    Sub DeleteObject(objectid As Integer, _user As User)
    Sub DeleteValue(objectid As Integer, field As Integer, _user As User)
End Interface


