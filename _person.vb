Imports System.Data
Imports System.Drawing
Imports System.Reflection.Metadata
Imports System.Runtime.CompilerServices
Imports System.Security.Cryptography
Imports System.Text.Json
Imports Microsoft.Data.SqlClient.DataClassification
Imports Microsoft.Identity.Client.Cache
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis
Imports Syncfusion.CompoundFile.DocIO
Imports Syncfusion.Pdf
Imports Syncfusion.Pdf.Lists
Imports Windows.Win32.UI

Public Class _person
    Shared xdoc As New XDocument

    Shared Function GetAll(_info As PersonDto) As List(Of Person)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)


            If Not (RedisDb.KeyExists(_info.user.License + ":Person") And _info.Redis = 0) Then



                Dim Emp = New DataTable

                If 256 And _info.PersonInfo Then
                    Dim EmployeeDto As New EmployeeDto With {.Info = 2, .Redis = _info.Redis, .user = _info.user}
                    EmployeeDto.Contract = New ContractDto With {.ContractInfo = 2}
                    Emp = _employee.AsTable(EmployeeDto)
                End If

                Dim Persons = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.person & If(_info.Personid > 0, " and value=" & _info.Personid, Nothing))
                               Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals n!object
                               Group Join em In Emp On r!value Equals em!key Into gem = Group From gemd In gem.DefaultIfEmpty
                               Group Join b In ds.Tables("Relation").Select("Field=" & _structure.field.personal.bio) On r!value Equals b!object Into gb = Group From gbd In gb.DefaultIfEmpty
                               Group Join x In ds.Tables("Xml").Select("field=" & _structure.field.identif.contacts) On r!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                               Group Join cu In ds.Tables("ShortText").Select("field=" & _structure.field.filetype.file) On r!value Equals cu!object Into gcu = Group From gcud In gcu.DefaultIfEmpty
                               Select New Person With {.id = r!value,
                                          .Name = n!value,
                                          .Employee = If(Not IsNothing(gemd), gemd(1)(0), Nothing),
                                          .Bio = If(Not IsNothing(gbd), New Bio With {.id = gbd!value}, Nothing),
                                          .guid = If(IsNothing(gcud), Nothing, gcud!value),
                                          .Xml = If(Not IsNothing(gxd), gxd!value, Nothing)
                                          }).ToList

                For Each p In Persons

                    If IsNothing(p.Xml) Then Continue For
                    Dim xdoc = XDocument.Parse(p.Xml)

                    Dim _x = xdoc.Element("Profile")
                    Dim _bio = _x.Element("Personal")

                    If IsNothing(p.Bio) Then p.Bio = New Bio

                    If Not IsNothing(_bio.Attribute("date")) Then
                        p.Bio.Date = CDate(_bio.Attribute("date")?.Value)
                    End If
                    p.Bio.Age = DateDiff(DateInterval.Year, p.Bio.Date, Now)
                    p.Bio.Gender = _bio.Attribute("gender")?.Value
                    p.Bio.Religion = _bio.Attribute("religion")?.Value
                    p.Bio.Nationality = _bio.Attribute("nationality")?.Value
                    p.Contacts = New List(Of Contact)


                    _xml.Contacts(_x, p)

                    _xml.Documents(_x, p)

                    If Not IsNothing(_x.Element("Education")) Then
                        p.Education = New List(Of Education)
                        For Each _d In _x.Elements("Education").Elements
                            Dim _item As New Education
                            _item.id = _d.Attribute("id")?.Value
                            _item.Institute = _d.Attribute("name")?.Value
                            _item.Level = _d.Attribute("level")?.Value
                            _item.Qualification = _d.Attribute("qualification")?.Value
                            _item.City = _d.Attribute("city")?.Value
                            _item.Date = CDate(_d.Attribute("date")?.Value)
                            p.Education.Add(_item)
                        Next
                    End If

                    If Not IsNothing(_x.Element("WorkExperience")) Then
                        p.Experience = New List(Of Experience)
                        For Each _d In _x.Elements("WorkExperience").Elements("Jobs").Elements
                            Dim _item As New Experience
                            _item.id = _d.Attribute("id")?.Value
                            _item.Company = _d.Attribute("company")?.Value
                            _item.Title = _d.Attribute("title")?.Value
                            _item.City = _d.Attribute("city")?.Value
                            _item.DateStart = CDate(_d.Attribute("from")?.Value)
                            _item.DateEnd = CDate(_d.Attribute("to")?.Value)
                            _item.Responsibilities = New List(Of Resposibility)
                            For Each _e In _d.Elements("Responsibilities").Elements
                                _item.Responsibilities.Add(New Resposibility With {.Text = _e.Value})
                            Next
                            p.Experience.Add(_item)
                        Next
                    End If

                    If Not IsNothing(_x.Element("Skills")) Then
                        p.Skills = New List(Of Skills)
                        For Each _d In _x.Elements("Skills").Elements
                            Dim _sitem = New Skills
                            _sitem.Name = _d.Name.LocalName
                            _sitem.Skill = New List(Of Skill)
                            For Each _i In _d.Elements

                                Dim _item As New Skill
                                _item.id = _i.Attribute("id")?.Value
                                _item.Name = _i.Attribute("name")?.Value
                                _item.Level = _i.Attribute("level")?.Value
                                _sitem.Skill.Add(_item)
                            Next
                            p.Skills.Add(_sitem)
                        Next
                    End If

                    For Each _n In _x.Elements("Notes").Elements
                        p.Notes = _n.Value
                    Next

                Next

                'If 16 And info.PersonInfo Or 32 And info.PersonInfo Or 64 And info.PersonInfo Then
                '    _address.GetCards(info, Persons)
                'End If

                If _info.Redis <> 2 Then
                    Dim pp = (From p In Persons
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Person")
                    RedisDb.HashSet(_info.user.License + ":Person", pp)
                End If

                Return Persons


            End If

            If _info.Personid > 0 Then
                Dim l As New List(Of Person)
                Dim p = RedisDb.hashget(_info.user.License + ":Person", _info.Personid)
                If p.hasvalue Then
                    l.Add(JsonSerializer.Deserialize(Of Person)(p))
                    Return l
                End If
            Else
                Dim _persons As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Person")
                Return _persons.Select(Function(x) JsonSerializer.Deserialize(Of Person)(x.Value)).ToList

            End If

        End If

        Return Nothing
    End Function
    Shared Function AsTable(info As PersonDto) As DataTable
        If Not IsNothing(info) Then

            Return (From r In GetAll(info)
                    Group By key = If(IsNothing(r.Employee), Nothing, r.Employee.id) Into c = Group
                    Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
        End If
        Return New DataTable
    End Function

    Shared Function AsDataTable(info As PersonDto) As DataTable

        Dim Table As DataTable = _datatable.CreateTable("Persons List")

        Dim persons = GetAll(info)
        If Not IsNothing(persons) Then


            For Each p As Person In persons
                Dim row As DataRow = Table.Rows.Add
                row("Name") = p.Name
                row("Birth Date") = p.Bio.Date
                If Not IsNothing(p.Education) Then
                    row("Education") = p.Education.OrderByDescending(Function(x) x.Date).Last.Qualification
                End If
            Next

            Return Table
        End If
        Return Nothing

    End Function

    Shared Function GetAge(_info As Integer) As Integer

        Return (From i In ds.Tables("Relation").Select("object=" & _info & " and Field=" & _structure.field.personal.bio)
                Join bd In ds.Tables("Date").Select("Field=" & _structure.field.chrono.Date) On i!value Equals bd!Object
                Select DateDiff(DateInterval.Year, bd!value, Today)).SingleOrDefault
    End Function
    Shared Function Create(_info As PersonSetDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim _personid = _info.Name.GePersontid(_info.user)
            If Not IsNothing(_personid) Then
                Return GetAll(New PersonDto With {.Personid = _personid, .Employeeid = 0, .PersonInfo = 127, .Redis = 1}).FirstOrDefault
            End If

            Dim Person As New Person

            Person.Name = _info.Name
            Person.id = _data.Insert.NewObject(_info.user)

            Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}

            cmd.items.Add(New SetDataItem With {.[Object] = _structure.cluster.identity, .Field = _structure.collection.identity.person, .Value = Person.id})
            cmd.items.Add(New SetDataItem With {.[Object] = Person.id, .Field = _structure.field.identif.name, .Value = Person.Name})

            _data.SaveMany(cmd)

            RedisDb.HashSet(_info.user.License + ":Person", Person.id.ToString, System.Text.Json.JsonSerializer.Serialize(Person).ToString)

            Return Person
        End If
        'End If
        Return Nothing

    End Function
    Shared Function SetPic(id As Integer, pic As Byte())
        Dim cmd = New List(Of SaveDto)
        cmd.Add(New SaveDto With {
                .[Object] = id,
                .Field = _structure.field.filetype.jpg,
                .Value = id
                })
        Return "ok"
    End Function
    Shared Function SetProfile(_info As ProfileDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)
            Dim Profile = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.person & If(_info.id > 0, " and value=" & _info.id, Nothing))
                           Join x In ds.Tables("Xml").Select("field=" & _structure.field.identif.contacts) On r!value Equals x!object
                           Select New Person With {.id = r!value,
                                          .Xml = x!value
                                          }).SingleOrDefault
            Dim xdoc = New XDocument

            If IsNothing(Profile) Then
                xdoc.AddFirst(New XElement("Profile"))
                xdoc.Element("Profile").Add(New XAttribute("id", _info.id))
            Else
                xdoc = XDocument.Parse(Profile.Xml)
            End If

            SetPersonal(_info, xdoc)

            Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}

            cmd.items.Add(New SetDataItem With {.Object = _info.id, .Field = _structure.field.identif.contacts, .Value = xdoc.ToString})

            _data.SaveMany(cmd)

            Return xdoc.ToString
        End If

        Return Nothing
    End Function

    Shared Sub SetPersonal(_info As ProfileDto, xdoc As XDocument)

        Dim _x = xdoc.Element("Profile")

        If Not IsNothing(_x) Then

            Dim _bio = _x.Element("Personal")

            If IsNothing(_bio) Then
                _x.Add(New XElement("Personal"))
                _bio = _x.Element("Personal")
            End If

            If Not IsNothing(_info.Bio.Date) And _info.Bio.Date <> Date.MinValue Then
                If _bio.Attribute("date") Is Nothing Then
                    _bio.Add(New XAttribute("date", _info.Bio.Date.ToString("yyyy-MM-dd")))
                Else
                    _bio.SetAttributeValue("date", _info.Bio.Date.ToString("yyyy-MM-dd"))

                End If
            End If

            If Not IsNothing(_info.Bio.Gender) Then
                If _bio.Attribute("gender") Is Nothing Then
                    _bio.Add(New XAttribute("gender", _info.Bio.Gender))
                Else
                    _bio.SetAttributeValue("gender", _info.Bio.Gender)
                End If
            End If

            If Not IsNothing(_info.Bio.Religion) Then
                If _bio.Attribute("religion") Is Nothing Then
                    _bio.Add(New XAttribute("religion", _info.Bio.Religion))
                Else
                    _bio.SetAttributeValue("religion", _info.Bio.Religion)
                End If
            End If

            If Not IsNothing(_info.Bio.Nationality) Then
                If _bio.Attribute("nationality") Is Nothing Then
                    _bio.Add(New XAttribute("nationality", _info.Bio.Nationality))
                Else
                    _bio.SetAttributeValue("nationality", _info.Bio.Nationality)
                End If
            End If
        End If



    End Sub

    Shared Sub SetDocument(_info As ProfileDto, xdoc As XDocument)

        Dim _x = xdoc.Element("Profile")

        If Not IsNothing(_x) Then

            Dim _docs = _x.Element("Documents")

            If IsNothing(_docs) Then
                _x.Add(New XElement("Documents"))
                _docs = _x.Element("Documents")
            End If

            Dim _doc = Nothing

            If Not IsNothing(_info.Documents) Then
                _doc = _docs.FindElementById(_info.id)
            End If

            If IsNothing(_doc) Then
                _docs.Add(New XElement("Item"))
                Dim _item = _docs.Element("Item")
                _item.Add(New XAttribute("id", _info.id))
                _item.Add(New XAttribute("guid", _info.id))
                _item.Add(New XAttribute("type", _info.id))
                _item.Add(New XAttribute("name", _info.id))
                _item.Add(New XAttribute("issued", _info.id))
                _item.Add(New XAttribute("expiry", _info.id))

            End If

        End If

    End Sub



End Class

Module PersonModule
    <Extension>
    Function Exists(id As Integer, _user As User) As Boolean

        ds = cds(_user.License)

        Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.person & " and value=" & id)
                Select r!value).Count

    End Function
    <Extension>
    Function GePersontid(name As String, _user As User)

        ds = cds(_user.License)

        Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.person)
                Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name & " and value='" & name & "'") On r!value Equals n!object
                Select r!value).SingleOrDefault

    End Function
    <Extension>
    Function GetEmployeeid(id As Integer, _user As User)

        Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.employee)
                Join e In ds.Tables("Relation").Select("Field=" & _structure.field.identif.person & " and value='" & id & "'") On r!value Equals e!object
                Select e!object).SingleOrDefault
    End Function

    <Extension>
    Function GetUserid(id As Integer, _user As User)

        Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.Identity.user)
                Join u In ds.Tables("Relation").Select("Field=" & _structure.field.identif.person & " and value='" & id & "'") On r!value Equals u!object
                Select u!object).SingleOrDefault


    End Function


End Module