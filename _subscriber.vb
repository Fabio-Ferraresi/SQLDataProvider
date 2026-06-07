Imports System.Data.SqlClient
Imports System.IO
Imports System.Net
Imports System.Net.Mail
Imports System.IO.Ports

Imports LinqToDB.Sql
Imports Microsoft.Identity.Client.Cache
Imports Newtonsoft.Json.Linq
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis
Imports Google.Apis.Drive.v3.Data

Public Class _subscriber

    Shared Function LicenseSet(info As SubscriptionSetDto)

        If Not IsNothing(info.License) Then
            info.user = New Objects.User With {.License = info.License}
            ds = cds(info.License)

            Dim subscriptions = GetAll()
            Dim infoCompany = subscriptions.Where(Function(x) x.Company.Name = info.Company.Name).SingleOrDefault
            If IsNothing(infoCompany) Then

            Else
                Return "Company already subcribed"
            End If

            Dim SaveList As New List(Of SaveDto)

            Dim AccessCode As String
            Dim str = "0123456789ABCDEFGHILMNOPQRSTUVZ$%#!"

            If info.Company.AccessCode = "Random" Then

                AccessCode = GetCode(str, 8)
            ElseIf info.Company.AccessCode = Nothing Then
                If info.Company.Acronym = Nothing Then
                Else
                    AccessCode = GetCode(str, 8)
                End If
                AccessCode = info.Company.Acronym
            Else
                AccessCode = info.Company.AccessCode
            End If

            '------------------------------------------------------------------------------------------------------Company
            Dim _company = New Company With {.id = _data.Insert.NewObject(info.user),
                                          .Guid = System.Guid.NewGuid.ToString,
                                          .Name = info.Company.Name,
                                          .AccessCode = AccessCode,
                                          .Acronym = info.Company.Acronym
                                          }


            SaveList.Add(New SaveDto With {.[Object] = _structure.cluster.identity, .Field = _structure.collection.identity.company, .Value = _company.id})
            SaveList.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.name, .Value = _company.Name})
            SaveList.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.guid, .Value = _company.Guid})

            If Not IsNothing(info.Company.Acronym) Then
                _company.Acronym = info.Company.Acronym
                SaveList.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.Acronym, .Value = _company.Acronym})

            End If

            If Not IsNothing(info.Company.AccessCode) Then
                _company.AccessCode = info.Company.AccessCode
                SaveList.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.AccessCode, .Value = _company.AccessCode})
            End If

            '------------------------------------------------------------------------------------------------------License
            Dim _Subscription = New License With {.id = _data.Insert.NewObject(info.user), .Guid = System.Guid.NewGuid.ToString}
            _Subscription.Name = _collection.LastName(_structure.collection.definition.License, info.user).NewNumber(1, "LC:[00000]", False)
            _Subscription.RegistrationDate = If(IsNothing(info.RegistrationDate), Today.Date, info.RegistrationDate)
            _Subscription.ExpiryDate = If(IsNothing(info.ExpiryDate), DateAdd(DateParts.Year, 1, _Subscription.RegistrationDate), info.ExpiryDate)
            _Subscription.SubscriptionType = If(IsNothing(info.SubscriptionType), 100, info.SubscriptionType)

            SaveList.Add(New SaveDto With {.Object = _structure.cluster.definition, .Field = _structure.collection.definition.License, .Value = _Subscription.id})
            SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.identif.guid, .Value = _Subscription.Guid})
            SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.identif.name, .Value = _Subscription.Name})
            SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.chrono.date, .Value = _Subscription.RegistrationDate})
            SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.chrono.ExpiryDate, .Value = _Subscription.ExpiryDate})
            SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.generic.Type, .Value = _Subscription.SubscriptionType})

            SaveList.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.license, .Value = _Subscription.id})

            '------------------------------------------------------------------------------------------------------Country
            Dim Cntry = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and Field=" & _structure.collection.identity.country)
                         Join s In ds.Tables("ShortText").Select("Field=" & _structure.Languages.English & " and value='" & info.Country.Name & "'") On r!value Equals s!object
                         Select s!object).SingleOrDefault

            SaveList.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.Country, .Value = Cntry})

            '------------------------------------------------------------------------------------------------------Connections

            If Not IsNothing(info.Server) Then


                If Not IsNothing(info.Server.Production) Then
                    Dim _Production = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and Field=" & _structure.collection.identity.Server)
                                       Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name & " and value='" & info.Server.Production.Name & "'") On r!value Equals s!object
                                       Select s!object).SingleOrDefault

                    info.Server.Production = New Access With {
                    .Name = info.Server.Production.Name,
                    .Server = info.Server.Production.Server,
                    .Password = info.Server.Production.Password,
                    .Redis = info.Server.Production.Redis
                    }
                    SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.identif.Production, .Value = _Production})

                End If

                If Not IsNothing(info.Server.Development) Then
                    Dim _Development = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and Field=" & _structure.collection.identity.Server)
                                        Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name & " and value='" & info.Server.Development.Name & "'") On r!value Equals s!object
                                        Select s!object).SingleOrDefault

                    info.Server.Development = New Access With {
                    .Name = info.Server.Development.Name,
                    .Server = info.Server.Development.Server,
                    .Redis = info.Server.Development.Redis,
                    .Password = info.Server.Development.Password
                    }
                    SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.identif.Development, .Value = _Development})
                End If

            Else
                info.Server = New Server With {.id = 100011}
                SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.identif.server, .Value = info.Server.id})

            End If

            '------------------------------------------------------------------------------------------------------Database
            SaveList.Add(New SaveDto With {.Object = _Subscription.id, .Field = _structure.field.identif.Database, .Value = info.Database})

            _data.SaveMany(SaveList, info.user)

            Return _company.Guid
        End If
        Return Nothing
    End Function

    Shared Function GetAll() As List(Of Subscription)

        If Not IsNothing(ds) Then

            Return (From c In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.company)
                    Join cc In ds.Tables("Relation").Select("field=" & _structure.field.identif.country) On c!object Equals cc!object
                    Join g In ds.Tables("ShortText").Select("field=" & _structure.field.identif.guid) On c!value Equals g!object
                    Join n In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On c!value Equals n!object
                    Join ct In ds.Tables("Relation").Select("field=" & _structure.field.identif.country) On c!value Equals ct!object
                    Join ctn In ds.Tables("ShortText").Select("field=" & _structure.languages.english) On ct!value Equals ctn!object
                    Join l In ds.Tables("Relation").Select("field=" & _structure.field.identif.license) On c!value Equals l!object
                    Join lg In ds.Tables("ShortText").Select("field=" & _structure.field.identif.guid) On l!value Equals lg!object
                    Join rd In ds.Tables("Date").Select("field=" & _structure.field.Chrono.DateStart) On l!value Equals rd!object
                    Group Join ed In ds.Tables("Date").Select("field=" & _structure.field.Chrono.DateEnd) On l!value Equals ed!object Into ged = Group From gedd In ged.DefaultIfEmpty
                    Join t In ds.Tables("Relation").Select("field=" & _structure.field.generic.Type) On l!value Equals t!object
                    Group Join db In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.DataBase) On l!value Equals db!object Into gdb = Group From gdbd In gdb.DefaultIfEmpty
                    Group Join svd In ds.Tables("Relation").Select("Field=" & _structure.field.identif.Production) On l!value Equals svd!Object Into gsvp = Group From gsvpd In gsvp.DefaultIfEmpty
                    Group Join spn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On If(IsNothing(gsvpd), Nothing, gsvpd!value) Equals spn!object Into gspn = Group From gspnd In gspn.DefaultIfEmpty
                    Group Join dsv In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Server) On If(IsNothing(gsvpd), Nothing, gsvpd!value) Equals dsv!Object Into gsrpd = Group From gsrpdd In gsrpd.DefaultIfEmpty
                    Group Join dpw In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Password) On If(IsNothing(gsvpd), Nothing, gsvpd!value) Equals dpw!Object Into gpwpd = Group From gpwpdd In gpwpd.DefaultIfEmpty
                    Group Join dpr In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Redis) On If(IsNothing(gsvpd), Nothing, gsvpd!value) Equals dpr!Object Into gprpd = Group From gprpdd In gprpd.DefaultIfEmpty
                    Group Join svd In ds.Tables("Relation").Select("Field=" & _structure.field.identif.Development) On l!value Equals svd!Object Into gsvd = Group From gsdvd In gsvd.DefaultIfEmpty
                    Group Join svn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals svn!object Into gsvn = Group From gsvnd In gsvn.DefaultIfEmpty
                    Group Join dsv In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Server) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals dsv!Object Into gsrd = Group From gsrdd In gsrd.DefaultIfEmpty
                    Group Join dpw In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Password) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals dpw!Object Into gpwd = Group From gpwdd In gpwd.DefaultIfEmpty
                    Group Join dpr In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Redis) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals dpr!Object Into gprd = Group From gprdd In gprd.DefaultIfEmpty
                    Select New Subscription With {.id = l!value,
                                                  .Guid = lg!value,
                                                  .RegistrationDate = rd!value,
                                                  .ExpiryDate = If(IsNothing(gedd), Nothing, gedd!value),
                                                  .SubscriptionType = t!value,
                                                  .Server = New Server With {.id = If(IsNothing(gsdvd), Nothing, gsdvd!value),
                                                                    .Development = If(IsNothing(gsdvd), Nothing, New Access With {.Name = gsvnd!value,
                                                                                                    .Server = If(IsNothing(gsrdd), String.Empty, gsrdd!value),
                                                                                                    .Password = If(IsNothing(gpwdd), String.Empty, gpwdd!value),
                                                                                                    .Redis = If(IsNothing(gprdd), String.Empty, gprdd!value)
                                                                                                   }),
                                                                    .Production = If(IsNothing(gsdvd), Nothing, New Access With {.Name = gspnd!value,
                                                                                                    .Server = If(IsNothing(gsrpdd), String.Empty, gsrpdd!value),
                                                                                                   .Password = If(IsNothing(gpwpdd), Nothing, gpwpdd!value),
                                                                                                   .Redis = If(IsNothing(gprpdd), Nothing, gprpdd!value)
                                                                                                   })
                                                                    },
                                                  .Company = New Company With {.id = c!value,
                                                                                .Name = n!value,
                                                                                .Registration = New Registration With {.Country = New Country With {.id = ct!value, .Name = ctn!value}}
                                                                                                }
                                                  }).ToList
        End If
        Return Nothing

    End Function
    Shared Function GetLicense(login As Login, environment As String, license As String)

        If Not IsNothing(license) Then

            ds = cds(license)
            Dim cmp = Nothing
            If login.Name.Contains(":") Then cmp = login.Name.Split(":").LastOrDefault
            If IsNothing(cmp) Then
                cmp = "VS045YTW"
            End If

            Dim _license = (From c In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.AccessCode & " and value='" & cmp & "'") 'login.Name.Split(".")(0) & "'")
                            Join cn In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On c!object Equals cn!object
                            Join cc In ds.Tables("Relation").Select("field=" & _structure.field.identif.country) On c!object Equals cc!object
                            Join g In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.guid) On c!object Equals g!object
                            Join l In ds.Tables("Relation").Select("Field=" & _structure.field.identif.license) On c!object Equals l!object
                            Group Join lg In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.guid) On l!value Equals lg!object Into glg = Group From glgd In glg.DefaultIfEmpty
                            Group Join db In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.DataBase) On l!value Equals db!object Into gdb = Group From gdbd In gdb.DefaultIfEmpty
                            Group Join svd In ds.Tables("Relation").Select("Field=" & If(environment = "Development", _structure.field.identif.Development, _structure.field.identif.Production)) On l!value Equals svd!Object Into gsvd = Group From gsdvd In gsvd.DefaultIfEmpty
                            Group Join dsv In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Server) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals dsv!Object Into gsrd = Group From gsrdd In gsrd.DefaultIfEmpty
                            Group Join dpw In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Password) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals dpw!Object Into gpwd = Group From gpwdd In gpwd.DefaultIfEmpty
                            Group Join dpr In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Redis) On If(IsNothing(gsdvd), Nothing, gsdvd!value) Equals dpr!Object Into gprd = Group From gprdd In gprd.DefaultIfEmpty
                            Select New License With {.xGuid = g!value,
                                                     .Server = If(IsNothing(gsrdd), String.Empty, gsrdd!value),
                                                     .DataBase = If(IsNothing(gdbd), String.Empty, gdbd!value),
                                                     .Password = If(IsNothing(gpwdd), String.Empty, gpwdd!value),
                                                     .Guid = If(IsNothing(glgd), String.Empty, glgd!value),
                                                     .Redis = If(IsNothing(gprdd), String.Empty, gprdd!value),
                                                     .Company = cn!value,
                                                     .Country = cc!value
                                                    }).SingleOrDefault

            If Not IsNothing(_license) Then
                Return _token.GenerateToken(_license)
            Else
                Return Nothing
            End If

        End If
        Return Nothing
    End Function

    Shared Function Register(_info As Register)


        If IsNothing(_info.User) Then
            _info.User = User
        End If
        '    '------------------------------------------------------------------------------------------------------User

        '    Dim usr = (From u In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.user)
        '               Join un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name & " and value='" & _info.UserName & "'") On u!value Equals un!object
        '               Select u!value).SingleOrDefault

        '    If Not IsNothing(usr) Then Return "User Name already in use!"


        '    Dim psw = (From u In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.user)
        '               Join un In ds.Tables("ShortText").Select("field=" & _structure.field.identif.password & " and value='" & _info.Password & "'") On u!value Equals un!object
        '               Select u!value).SingleOrDefault

        '    If Not IsNothing(psw) Then Return "Invalid Password!"

        '    Dim lic = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.company)
        '               Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name & "and value='" & _info.CompanyName & "'") On r!value Equals n!object
        '               Join h In ds.Tables("Relation").Select("Field=" & _structure.field.identif.holding) On r!value Equals h!object
        '               Join l In ds.Tables("Relation").Select("Field=" & _structure.field.identif.license) On h!value Equals l!object
        '               Join d In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.database) On l!value Equals d!object
        '               Join g In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.guid) On l!value Equals g!object
        '               Join sd In ds.Tables("Relation").Select("Field=" & _structure.field.identif.development) On l!value Equals sd!object
        '               Join ssd In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.server) On sd!value Equals ssd!object
        '               Group Join spd In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Password) On sd!value Equals spd!object Into gdp = Group From gdpd In gdp.DefaultIfEmpty
        '               Join srd In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.redis) On sd!value Equals srd!object
        '               Join sp In ds.Tables("Relation").Select("Field=" & _structure.field.identif.production) On l!value Equals sp!object
        '               Join ssp In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.server) On sp!value Equals ssp!object
        '               Group Join spp In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.password) On sp!value Equals spp!object Into gpp = Group From gppd In gpp.DefaultIfEmpty
        '               Join srp In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.redis) On sp!value Equals srp!object
        '               Select New Subscription With {.Company = New Company With {.id = r!value, .Name = n!value},
        '                                                     .License = New License With {.Guid = l!value},
        '                                                     .Database = d!value,
        '                                                     .Guid = g!value,
        '                                                     .Server = New Server With {.Development = New Access With {.Server = ssd!value.ToString, .Password = If(IsNothing(gdpd), Nothing, gdpd!value), .Redis = srd!value},
        '                                                                                .Production = New Access With {.Server = ssp!value.ToString, .Password = If(IsNothing(gppd), Nothing, gppd!value), .Redis = srp!value}
        '                                                    }
        '                                                }
        '                        ).FirstOrDefault


        '    If Not IsNothing(lic) Then

        '        Dim secure = If(IsNothing(lic.Server.Development.Password), "Integrated Security=True", "User Id=sa;Password=" & lic.Server.Development.Password)
        '        Dim cn = New SqlConnection
        '        cn.ConnectionString = "Data Source=" & lic.Server.Development.Server & ";Initial Catalog=" & lic.Database & ";" & secure & " ;"

        '        Dim Personid = ReadData("SELECT Object FROM ShortText WHERE  (Value = '" & _info.Name & "')", cn)
        '        Dim Employeeid = ReadData("SELECT Object FROM Relation WHERE  (Field =" & _structure.field.identif.person & ") AND (Value = " & Personid & ")", cn)
        '        Dim EmployeeName = ReadData("SELECT Value FROM Shorttext WHERE  (object = " & Employeeid & ")", cn)
        '        Dim Companyid = ReadData("SELECT object FROM Shorttext WHERE  (value = '" & lic.Company.Name & "')", cn)

        '        Dim active = If(IsNothing(ReadData("Select Relation.Object From Relation INNER Join Relation As Relation_1 On Relation.Value = Relation_1.Object INNER Join Relation As Relation_2 On Relation_1.Value = Relation_2.Object INNER Join Date On Relation_2.Value = Date.Object Where (Relation.Object = 100121) And (Relation.Field = 502) And (Relation_1.Field = 130) And (Relation_2.Field = 501) And (Date.Field = 203)", cn)), True, False)

        '        If active Then
        '            Dim hasguid = If(IsNothing(ReadData("SELECT Object, Field, Value FROM ShortText WHERE  (Field = " & _structure.field.identif.guid & ") AND (Object = " & Employeeid & ")", cn)), False, True)
        '            If hasguid Then
        '                Return Nothing
        '            Else
        '                Dim pass = GetRandomPass("0123456789", 6)

        '                Dim qtxt = "Insert INTO ShortText (Object, Field, Value)  VALUES(" & Personid & "," & _structure.field.identif.code & ",@)"
        '                WriteDB(qtxt, cn, pass)

        '                Dim NewUser = New Objects.User With {.id = _data.Insert.NewObject(_info.User), .Guid = System.Guid.NewGuid.ToString}

        '                Dim SaveList As New List(Of SaveDto)
        '                SaveList.Add(New SaveDto With {.Object = NewUser.id, .Field = _structure.field.identif.name, .Value = _info.UserName})
        '                SaveList.Add(New SaveDto With {.Object = NewUser.id, .Field = _structure.field.identif.password, .Value = _info.Password})
        '                SaveList.Add(New SaveDto With {.Object = NewUser.id, .Field = _structure.field.identif.guid, .Value = NewUser.Guid})
        '                SaveList.Add(New SaveDto With {.Object = _structure.cluster.identity, .Field = _structure.collection.identity.user, .Value = NewUser.id})
        '                SaveList.Add(New SaveDto With {.Object = NewUser.id, .Field = _structure.field.identif.company, .Value = lic.Company.id})

        '                _data.SaveMany(SaveList, _info.User)

        '                RedisDb.HashSet(_info.User.License + ":User", NewUser.id, System.Text.Json.JsonSerializer.Serialize(NewUser).ToString)


        '                Dim NewUserid = _data.Insert.NewObject(cn)
        '                WriteDB("Insert INTO Relation (Object, Field, Value)  VALUES(" & _structure.cluster.identity & "," & _structure.collection.identity.user & ",@)", cn, NewUserid)
        '                WriteDB("Insert INTO Relation (Object, Field, Value)  VALUES(" & Companyid & "," & _structure.field.identif.user & ",@)", cn, NewUserid)
        '                WriteDB("Insert INTO ShortText (Object, Field, Value)  VALUES(" & NewUserid & "," & _structure.field.identif.guid & ",@)", cn, NewUser.Guid)
        '                WriteDB("Insert INTO Relation (Object, Field, Value)  VALUES(" & NewUserid & "," & _structure.field.identif.employee & ",@)", cn, Employeeid)
        '                WriteDB("Insert INTO Relation (Object, Field, Value)  VALUES(" & NewUserid & "," & _structure.field.identif.person & ",@)", cn, Personid)

        '                Dim sidebar = ReadData("SELECT Object FROM Shorttext WHERE  (value = '_selfservice_')", cn)
        '                WriteDB("Insert INTO Relation (Object, Field, Value)  VALUES(" & NewUserid & "," & _structure.field.identif.sidebar & ",@)", cn, sidebar)

        '                SendPass(pass)

        '            End If
        '        End If

        '        Return Employeeid
        '    End If
        Return Nothing
    End Function

    'Shared Function GetRandomPass(Codestring As String, digits As Integer) As String
    '    Dim pass As String = String.Empty
    '    Dim AllowedChars() As String = {Codestring, digits}
    '    Dim rnd = New Random()
    '    While pass.Length < digits
    '        Dim rndSet As Integer = rnd.Next(0, AllowedChars.Length)
    '        pass &= AllowedChars(rndSet).Substring(rnd.Next(0, AllowedChars(rndSet).Length), 1)
    '    End While
    '    Return pass
    'End Function
    'Shared Sub SendPass(info As String)

    '    Dim reader As New StreamReader("d:\index.html")
    '    Dim readFile As String = reader.ReadToEnd()
    '    Dim myString As String = ""
    '    myString = readFile

    '    Dim mail As New MailMessage()

    '    mail.From = New MailAddress("fabioferraresi63@gmail.com")
    '    mail.[To].Add("fabio.ferraresi@aruti.com")
    '    mail.Subject = "Verify your email address"

    '    mail.IsBodyHtml = True
    '    mail.Body = myString

    '    Dim smtpClient = New SmtpClient("smtp.gmail.com") With {
    '            .Port = 587,
    '            .Credentials = New NetworkCredential("fabioferraresi63@gmail.com", "yjmw yowr fynr lxcv"),
    '            .EnableSsl = True,
    '            .UseDefaultCredentials = False,
    '            .DeliveryMethod = SmtpDeliveryMethod.Network
    '        }
    '    Try
    '        smtpClient.Send(mail)
    '        Console.Write("Your Email has been sent sucessfully - Thank You")
    '    Catch exc As Exception
    '        Console.Write("Send failure: " & exc.ToString())
    '    End Try
    'End Sub

    Shared Function SetLog(_info As SubscriptionSetDto)


        Return Nothing
    End Function
End Class
