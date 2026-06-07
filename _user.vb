Imports System.Data
Imports System.Net.Http
Imports System.Net.Http.Json
Imports System.Runtime.CompilerServices
Imports System.Security.Cryptography
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports LinqToDB
Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics.Events
Imports StackExchange.Redis
Imports HttpClient = System.Net.Http.HttpClient

Public Class _user

    Shared _license

    Shared Function UsersGet(info As UserGetDto)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            If info.user.Language = 0 Then info.user.Language = _structure.languages.english
            ds = cds(info.user.License)

            If Not (RedisDb.KeyExists(info.user.License + ":User") And info.Redis = 0) Then

                Dim Employees = _employee.GetAll(New EmployeeDto With {.Info = 4,
                                                 .Redis = 2,
                                                 .user = info.user,
                                                 .Dossier = New DossierDto With {.DocumentInfo = 3}
                                                 })

                Dim users = (From c In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.company)
                             Join u In ds.Tables("Relation").Select("field=" & _structure.field.identif.user) On c!value Equals u!object Where If(info.Id = 0, True, u!value = info.Id)
                             Group Join p In ds.Tables("Relation").Select("field=" & _structure.field.identif.person) On u!value Equals p!object Into gp = Group From gpd In gp.DefaultIfEmpty
                             Group Join pn In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On If(IsNothing(gpd), Nothing, gpd!value) Equals pn!object Into gpn = Group From gpnd In gpn.DefaultIfEmpty
                             Group Join e In Employees On If(IsNothing(gpd), Nothing, gpd!value) Equals e.Person.id Into ge = Group From ged In ge.DefaultIfEmpty
                             Group Join rl In ds.Tables("Relation").Select("field=" & _structure.field.user.role) On u!value Equals rl!object Into grl = Group From grld In grl.DefaultIfEmpty
                             Group Join sb In ds.Tables("Relation").Select("field=" & _structure.field.user.sidebar) On If(IsNothing(grld), Nothing, grld!value) Equals sb!object Into gsb = Group From gsbd In gsb.DefaultIfEmpty
                             Group Join rr In ds.Tables("Relation").Select("field=" & _structure.field.identif.account) On If(IsNothing(grld), Nothing, grld!value) Equals rr!object Into grrl = Group From grrld In grrl.DefaultIfEmpty
                             Group Join rs In ds.Tables("ShortText").Select("field=" & _structure.field.identif.stringid) On If(IsNothing(grrld), Nothing, grrld!value) Equals rs!object Into grs = Group From grsd In grs.DefaultIfEmpty
                             Select New User With {.id = u!value,
                                        .License = info.user.License,
                                        .Person = If(IsNothing(gpd), Nothing, New Person With {.id = gpd!value, .Name = If(IsNothing(gpnd), Nothing, gpnd!value)}),
                                        .Employee = If(IsNothing(ged), Nothing, New Employee With {.id = ged.id, .Name = ged.Name, .Active = ged.Active}),
                                        .Company = info.user.Company,
                                        .Role = If(Not IsNothing(grld), New Objects.Role With {.id = grld!value,
                                                                                               .Sidebar = If(IsNothing(gsbd), Nothing, gsbd!value),
                                                                                               .Account = New Account With {
                                                                                               .id = grrld!value,
                                                                                               .StringId = grsd!value
                                                                                               }}, Nothing)
                    }).ToList()


                If info.Redis <> 2 Then
                    Dim _users = (From u In users.AsEnumerable
                                  Select New HashEntry(u.id, System.Text.Json.JsonSerializer.Serialize(u).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":User")
                    RedisDb.HashSet(info.user.License + ":User", _users)

                End If

                'If info.user.id > 0 Then
                '    Dim l As New List(Of User)
                '    Dim p = RedisDb.hashget(info.user.License + ":User", info.user.id)
                '    If p.hasvalue Then
                '        'l.Add(JsonSerializer.Deserialize(Of User)(p))
                '        'Return l
                '    End If
                'Else
                '    Dim a As HashEntry() = RedisDb.hashgetall(info.user.License + ":User")
                '    Return a.Select(Function(x) JsonSerializer.Deserialize(Of User)(x.Value)).ToList

                'End If

                If users.Count > 1 Then
                    Return users
                ElseIf users.Count = 1 Then
                    Dim usr = users.Select(Function(x) x).FirstOrDefault

                    If info.user.License = "52ca6237-77e6-41c0-bd53-ac0a5b3e2cf8" Then
                        usr.Period = Nothing
                        usr.License = Nothing
                        'Else
                        '    usr.Period = _period.GetPeriod(New PeriodDto With {.user = usr})
                    End If
                    Return usr
                Else
                    Return Nothing
                End If

            End If
        End If
        Return Nothing
    End Function
    Shared Function UserGet(token As String, login As Login) As User

        Dim xGuid = GetClaimValue(token, "xGuid")
        Dim License = GetClaimValue(token, "License")

        If IsNothing(License) Then Return Nothing
        ds = cds(License)


        User = (From c In ds.Tables("ShortText").Select("field=" & _structure.field.identif.guid & " and value='" & xGuid & "'")
                Join u In ds.Tables("Relation").Select("field=" & _structure.field.identif.user) On c!object Equals u!object
                Join un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name & " and value='" & login.Name & "'") On u!value Equals un!object
                Join up In ds.Tables("ShortText").Select("field=" & _structure.field.identif.password & " and value='" & login.Password & "'") On u!value Equals up!object
                Select New User With {.id = u!value,
                        .License = License,
                        .Company = If(xGuid = visitors, Nothing, New Company With {.Name = GetClaimValue(token, "Company"), .id = c!object,
                        .Registration = New Registration With {.Country = New Country With {.id = GetClaimValue(token, "Country")}}})
                        }).SingleOrDefault

        If Not IsNothing(User) Then

            User = UsersGet(New UserGetDto With {.Id = User.id, .user = User, .Redis = 2})
            Dim cm = _settings.GetDBSettings(New XmlGetDto With {.field = _structure.field.identif.registration, .user = User})
            User.Company.Registration.Settings = cm.ToString()
            User.Company.Registration.Commencement = cm.Descendants("Operations").First.Attribute("start").Value
            User.Periods = _period.GetAll(New PeriodDto With {.Account = New Account With {.StringId = "_period.finance_"}, .info = 0, .Redis = 2, .user = User})
            User.Period = User.Periods.LastOrDefault() '_period.GetLastPeriod(New PeriodDto With {.Account = New Account With {.StringId = "_period.finance_"}, .info = 0, .Redis = 2, .user = User})
            Return User

        End If

        Return Nothing
    End Function

    Shared Function Signin(_info As UserSetDto)

        If IsNothing(_structure) Then
            initialize(_info.token)
        End If

        If IsNothing(_structure) Then Return Nothing

        _info.User = New User With {.License = GetClaimValue(_info.token, "License")}
        If _info.User.Language = 0 Then
            _info.User.Language = _structure.languages.english
        End If

        If Not IsNothing(_info.Company) Then
            _info.User.Company = _info.Company
            _info.Company.Guid = GetClaimValue(_info.token, "xGuid")
            _info.Company.id = _info.User.GetCompanyid()
            _info.Company.Name = _info.Company.id.Name(_info.User)
        Else
            _info.Company = New Company With {.id = 100002, .Name = "VS045YTW"}
        End If

        Dim _user = UserSet(_info)

        If TypeOf _user Is User Then
            SendMail(_user)
            Return String.Format(_info.User.Language.GetMsg(100042), _info.Person.email)
        Else
            Return _user
        End If


    End Function

    Shared Function UserSet(_info As UserSetDto)

        If IsNothing(_info.token) Then
            Return Nothing
        End If

        If IsNothing(_structure) Then
            initialize(_info.token)
        End If

        Dim _user = New User


        If Not IsNothing(_info.token.GetUsername(_info.Login)) Then
            Return _info.User.Language.GetMsg(100030) 'username already taken
        End If

        If Not IsNothing(_info.token.GetPassword(_info.Login)) Then
            Return _info.User.Language.GetMsg(100031) 'password already taken
        Else
            _user = New User With {.msg = _info.User.Language.GetMsg(_info.Login.ValidatePassword)}
            If IsNothing(_user.msg) Then
                Return _user.msg
            End If
        End If

        If IsNothing(_info.Person.email) Then
            Return _info.User.Language.GetMsg(100039)
        End If

        If Not IsNothing(_info.Company) Then
            _user.Company = _info.Company
        End If

        _info.Person.id = _info.Person.Name.GePersontid(_info.User)

        If _info.Person.id > 0 Then

            If IsNothing(_info.Person.id.GetUserid(_info.User)) Then
                _user.Person = New Person With {.id = _info.Person.id, .Name = _info.Person.Name}
            Else
                Return String.Format(_info.User.Language.GetMsg(100032), _info.Person.Name)
            End If

        End If

        Return Create(_info)



    End Function

    Shared Sub SendMail(_user As User)

        Dim token = (_user.id.ToString & "@demo").EncryptString

        Dim sdt = New SetData
        Dim cmd = New List(Of SaveDto)
        cmd.Add(New SaveDto With {.[Object] = _user.id, .Field = _structure.field.identif.token, .Value = token})

        _data.SaveMany(cmd, _user)

        Dim link = $"http://localhost:5288/email/verify?token={Uri.EscapeDataString(token)}"

        Dim body = _user.Language.GetMsg(100040)

        Dim _email = New EMail
        _email.Template = "d:\index.html"
        _email.Sender = "info@fox-bm.com"
        _email.Name = _user.Person.Name
        _email.Recipient = _user.email
        _email.Subject = "Email verification"
        _email.Body = String.Format(body, Split(_user.Person.Name, " ")(0), link)
        SendEmail(_email)

    End Sub

    Shared Function Create(_info As UserSetDto)

        Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.User}


        'Dim cmd = New List(Of SaveDto)

        If _info.Person.id = 0 Then
            _info.Person.user = _info.User
            _info.Person.id = _person.Create(_info.Person).id
        End If

        Dim _user = New User
        _user.License = _info.User.License
        _user.Language = _info.User.Language

        _user.id = _data.Insert.NewObject(_info.User)
        _user.Name = _info.Login.Name
        _user.Person = New Person With {.id = _info.Person.id, .Name = _info.Person.Name}
        _user.email = _info.Person.email

        cmd.items.Add(New SetDataItem With {.[Object] = _info.Company.id, .Field = _structure.field.identif.user, .Value = _user.id})
        cmd.items.Add(New SetDataItem With {.[Object] = _structure.cluster.identity, .Field = _structure.collection.identity.user, .Value = _user.id})
        cmd.items.Add(New SetDataItem With {.[Object] = _user.id, .Field = _structure.field.identif.person, .Value = _info.Person.id})
        cmd.items.Add(New SetDataItem With {.[Object] = _user.id, .Field = _structure.field.desc.email, .Value = _info.Person.email})

        If Not IsNothing(_info.guid) Then
            cmd.items.Add(New SetDataItem With {.[Object] = _user.id, .Field = _structure.field.identif.guid, .Value = _info.guid})
        Else
            cmd.items.Add(New SetDataItem With {.[Object] = _user.id, .Field = _structure.field.identif.name, .Value = _user.Name})
            cmd.items.Add(New SetDataItem With {.[Object] = _user.id, .Field = _structure.field.identif.password, .Value = _info.Login.Password})
        End If

        _data.SaveMany(cmd)

        Return _user
    End Function
    Shared Function UserVerify(token As String, code As String)

        If IsNothing(_structure) Then
            initialize(token)
        End If

        Dim str = code.DecryptString
        Dim id = CInt(Split(str, "@")(0))
        Dim _user = New User With {.id = id, .License = GetClaimValue(token, "License"), .Guid = str}
        Dim userid = _user.GetUsertoken

        If IsNothing(userid) Then
        Else
            If userid = id Then
                _user = UsersGet(New UserGetDto With {.Id = id})
                Return String.Format(_structure.languages.english.GetMsg(100043), _user.Person.Name)
            End If
            Return String.Format(_structure.languages.english.GetMsg(100044), _user.Person.Name)
        End If

        Return str
    End Function
    Shared Sub AsVisitor(_info As UserSetDto)

        Dim cmd = New List(Of SaveDto)

        Dim _user = New User

        If _info.Person.id = 0 Then
            _info.Person.user = _info.User
            _info.Person.id = _person.Create(_info.Person).id
        End If

        _user.id = _data.Insert.NewObject(_info.User)
        _user.Name = _info.Login.Name
        _user.Person = New Person With {.id = _info.Person.id, .Name = _info.Person.Name}
        _user.email = _info.Person.email

        cmd.Add(New SaveDto With {.[Object] = _info.Company.id, .Field = _structure.field.identif.user, .Value = _user.id})
        cmd.Add(New SaveDto With {.[Object] = _structure.cluster.identity, .Field = _structure.collection.identity.user, .Value = _user.id})
        cmd.Add(New SaveDto With {.[Object] = _user.id, .Field = _structure.field.identif.person, .Value = _info.Person.id})
        cmd.Add(New SaveDto With {.[Object] = _user.id, .Field = _structure.field.desc.email, .Value = _info.Person.email})

        If Not IsNothing(_info.guid) Then
            cmd.Add(New SaveDto With {.[Object] = _user.id, .Field = _structure.field.identif.guid, .Value = _info.guid})
        Else
            cmd.Add(New SaveDto With {.[Object] = _user.id, .Field = _structure.field.identif.name, .Value = _user.Name})
            cmd.Add(New SaveDto With {.[Object] = _user.id, .Field = _structure.field.identif.password, .Value = _info.Login.Password})
        End If

        Dim _lic = GetLicense(New Login With {.Name = "visitor@VS045YTW"})
        Dim _visitor = New User With {.License = GetClaimValue(_lic, "License")}
        _data.SaveMany(cmd, _visitor)
    End Sub
    Shared Function GetRounding(_user As User) As Dictionary(Of String, String)

        'Dim _setting = New DataTable
        Dim SettingsInfo As New XmlGetDto With
    {
        .Companyid = _user.Company.id,
        .field = _structure.field.identif.Setup,
        .type = "Rounding",
        .name = "Allowance",
        .set = "Standard",
        .user = _user
    }
        Return JsonSerializer.Deserialize(Of Dictionary(Of String, String))(_settings.GetSetting(SettingsInfo))
    End Function
    Shared Function GetFormats(_user As User) As Dictionary(Of String, String)

        'Dim _setting = New DataTable
        Dim SettingsInfo As New XmlGetDto With
    {
        .Companyid = _user.Company.id,
        .field = _structure.field.identif.Setup,
        .type = "Format",
        .name = "Standard",
        .set = "Standard",
        .user = _user
    }
        Return JsonSerializer.Deserialize(Of Dictionary(Of String, String))(_settings.GetSetting(SettingsInfo))
    End Function

    Shared Function GetContributions(_user As User) As Dictionary(Of String, String)

        'Dim _setting = New DataTable
        Dim SettingsInfo As New XmlGetDto With
    {
        .Companyid = _user.Company.id,
        .field = _structure.field.identif.Setup,
        .type = "Contribution",
        .name = "Regular",
        .set = "Regular",
        .user = _user
 }

        Return JsonSerializer.Deserialize(Of Dictionary(Of String, String))(_settings.GetSetting(SettingsInfo))
    End Function

    Public Shared Function GetLicense(_login As Login) As String
        Dim task As Task = License(_login)
        task.Wait()
        Return _license
    End Function
    Public Shared Async Function License(_login As Login) As Task
        Try
            Dim _httpClient = New HttpClient
            Dim response As HttpResponseMessage = Await _httpClient.PostAsJsonAsync("http://fox.com/User/Get", _login)
            _license = Await response.Content.ReadAsStringAsync()
        Catch ex As HttpRequestException
            Console.WriteLine($"Error: {ex.Message}")
        End Try
    End Function

End Class

Module UserModule
    <Extension>
    Function GetUsername(token As String, login As Login)

        Return (From un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name & " and value='" & login.Name & "'")
                Select un!object).SingleOrDefault
    End Function
    <Extension>
    Function GetPassword(token As String, login As Login)

        Return (From un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.password & " and value='" & login.Password & "'")
                Select un!object).SingleOrDefault
    End Function

    <Extension>
    Function ValidateUsername(_info As Login, Optional MinimumLength As Integer = 8, Optional MaximumLength As Integer = 12) As Integer

        Dim reservedUsernames As String() = {"admin", "support", "null", "administrator"}


        If _info.Name.Length < MinimumLength Or _info.Name.Length > MaximumLength Then
            Return 100060
        End If

        If Not Regex.IsMatch(_info.Name, "^[a-zA-Z0-9@._-]+$") Then
            Return 100061
        End If

        If _info.Name.Contains("..") OrElse _info.Name.Contains("__") OrElse _info.Name.Contains("--") Then
            Return 100062
        End If

        If reservedUsernames.Contains(_info.Name.ToLower()) Then
            Return 100063
        End If

        Return 0
    End Function

    <Extension>
    Function ValidatePassword(_info As Login, Optional MinimumLength As Integer = 8, Optional MaximumLength As Integer = 12) As Integer

        If _info.Password.Length < MinimumLength Then
            Return 100034
        End If

        If Not _info.Password.Any(AddressOf Char.IsUpper) Then
            Return 100035
        End If

        If Not _info.Password.Any(AddressOf Char.IsLower) Then
            Return 100036
        End If

        If Not _info.Password.Any(AddressOf Char.IsDigit) Then
            Return 100037
        End If

        If Not Regex.IsMatch(_info.Password, "[!@#$%^&*(),.?""{}|<>]") Then
            Return 100038
        End If

        Return 0
    End Function
    <Extension>
    Function GetUserid(info As UserSetDto)

        Dim usrnm = info.Login.Name
        If info.Company.Name = "VS045YTW" Then
            usrnm = info.Login.Name.Split("@").First
        End If

        ds = cds(info.User.License)

        If Not IsNothing(info.guid) Then
            Return (From u In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.user)
                    Join g In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.guid & " and value='" & info.guid & "'") On u!value Equals g!object
                    Select u!value).SingleOrDefault
        Else
            Return (From u In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.user)
                    Join un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name & " and value='" & usrnm & "'") On u!value Equals un!object
                    Join up In ds.Tables("ShortText").Select("field=" & _structure.field.identif.password & " and value='" & info.Login.Password & "'") On u!value Equals up!object
                    Select u!value).SingleOrDefault
        End If
        Return Nothing
    End Function

    <Extension>
    Function GetUsertoken(info As User)

        ds = cds(info.License)

        Return (From u In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.user)
                Join un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.token & " and value='" & info.Guid & "'") On u!value Equals un!object
                Select u!value).SingleOrDefault

    End Function
End Module