Imports System.Net.NetworkInformation
Imports System.Runtime.CompilerServices
Imports System.Runtime.Intrinsics.Arm
Imports System.Security.Cryptography
Imports LinqToDB.Reflection.Methods.LinqToDB.Insert
Imports Microsoft.Data.Sqlite
Imports Newtonsoft.Json.Linq
Imports Objects
Module _xml
    <Extension>
    Function FindElementById(xdoc As XElement, id As String) As XElement
        Return xdoc.Descendants().FirstOrDefault(Function(e) e.Attribute("id") IsNot Nothing AndAlso e.Attribute("id").Value = id)
    End Function

    <Extension>
    Sub Upload(info As SaveDto, _user As User)
        Dim f = _data.GetFieldType(info.Field)
        Dim xdoc = XDocument.Load(info.Value)
        Dim cmp As New List(Of SaveDto)
        cmp.Add(New SaveDto With {.[Object] = info.Object, .Field = info.Field, .Value = xdoc.ToString})
        _data.Save(cmp, _user)
    End Sub

    Function Load(info As XmlGetDto) As XDocument
        Dim xdoc = ReadData("SELECT Value FROM Xml WHERE  (Field =" & info.field & " ) AND (Object = " & info.objectid & ")", info.user)
        If Not IsNothing(xdoc) Then

            Return XDocument.Parse(xdoc)

        End If
        Return Nothing
    End Function

    Function GetConstants(info As XmlGetDto)

        Dim Options As New List(Of SelectionOptions)

        Dim xdoc = (From r In ds.Tables("Relation").Select("object=" & info.user.Company.id & " and field=" & _structure.field.identif.settings)
                    Join x In ds.Tables("xml").Select("field=" & info.field) On r!value Equals x!object
                    Select x!value).SingleOrDefault

        If Not IsNothing(xdoc) Then
            Dim _x = XDocument.Parse(xdoc)
            If Not IsNothing(_x.Elements("SelectionOptions")) Then
                For Each _a In _x.Elements("SelectionOptions")?.Elements
                    Options.Add(New SelectionOptions With {.name = _a.Attribute("stringid").Value, .options = New List(Of SelectionOption)})
                    For Each _o In _a.Elements
                        Options.Last.options.Add(New SelectionOption With {.stringid = _o.Attribute("stringid")?.Value})
                    Next
                Next
                Return Options
            End If
        End If

        Return Nothing
    End Function
    Function GetDBSettings(info As XmlGetDto) As XDocument


        If IsNothing(info.user.License) Then Return Nothing
        If Not (cds.containskey(info.user.License)) Then Return Nothing
        ds = cds(info.user.License)

        Dim s = (From r In ds.Tables("Relation").Select("object=" & info.user.Company.id & " and field=" & _structure.field.identif.settings)
                 Select r!value).SingleOrDefault

        Dim xml = ReadData("SELECT Value FROM Xml WHERE  (Field =" & info.field & " ) AND (Object = " & s & ")", info.user)

        If info.Flat Then
            Return xml
        Else
            Return XDocument.Parse(xml)
        End If

        'Return Load(New XmlGetDto With {.objectid = s, .field = info.field, .user = info.user})

    End Function
    Function GetXDoc(_info As GeneralDto) As XDocument

        If IsNothing(_info.user) Then
            _info.user = User
        End If


        If Not IsNothing(_info.user.License) Then


            If Not IsNothing(_structure) Then

                Dim connectionString As String = "Data Source=./Data/Sqlite/countries.db"

                Using connection As New SqliteConnection(connectionString)
                    Try
                        connection.Open()
                        Console.WriteLine("Successfully connected to the database.")
                        Dim query As String = "Select xml.value
                                               From Xml 
                                               WHERE (Xml.Object = " & _info.user.Company.Registration.Country.id & ") and (Xml.field = " & _info.Info & ")"

                        Dim xdoc As New XDocument

                        Using command As New SqliteCommand(query, connection)
                            Using reader As SqliteDataReader = command.ExecuteReader
                                While reader.Read()
                                    xdoc = XDocument.Parse(reader.GetValue(0))
                                End While
                            End Using
                        End Using


                        Return xdoc

                    Catch ex As SqliteException
                        Console.WriteLine($"Error connecting to the database: {ex.Message}")
                        Return Nothing
                    Finally
                        connection.Close()
                        Console.WriteLine("Database connection closed.")
                    End Try
                End Using
            End If
        End If
        Return Nothing
    End Function

    Function Contacts(_x As XElement, p As Object)
        If Not IsNothing(_x.Element("Documents")) Then
            p.Contacts = New List(Of Contact)
            For Each _a In _x.Elements("Contacts")?.Elements
                Dim _contact As New Contact
                _contact.Type = _a.Attribute("type")?.Value
                _contact.Title = _a.Attribute("title")?.Value
                _contact.Name = _a.Attribute("name")?.Value
                _contact.Cards = New List(Of Card)
                For Each _c In _a.Elements("Cards")?.Elements
                    Dim _card As New Card
                    _card.id = _c.Attribute("id").Value
                    _card.Date = If(_c.Attribute("date")?.Value = "first", User.Company.Registration.Commencement, CDate(_c.Attribute("date")?.Value))
                    _card.Items = New List(Of CardItem)

                    For Each _i In _c.Elements
                        Dim _item As New CardItem
                        _item.id = _i.Attribute("id")?.Value
                        _item.Item = _i.Attribute("name")?.Value
                        _item.Value = _i.Attribute("value")?.Value
                        _item.Tag = _i.Attribute("tag")?.Value
                        _card.Items.Add(_item)
                    Next
                    _contact.Cards.Add(_card)
                Next
                p.Contacts.Add(_contact)
            Next

            Return p
        End If
        Return Nothing
    End Function

    Function Documents(_x As XElement, p As Object)
        If Not IsNothing(_x.Element("Documents")) Then
            p.Documents = New List(Of IdDoc)
            For Each _d In _x.Elements("Documents").Elements

                Dim _item = New IdDoc
                _item.guid = _d.Attribute("guid")?.Value
                _item.xid = _d.Attribute("id")?.Value
                _item.Type = _d.Attribute("type")?.Value
                _item.Name = _d.Attribute("name")?.Value

                If _d.Attribute("issued") IsNot Nothing Then
                    _item.IssueDate = _d.Attribute("issued").Value
                End If

                If _d.Attribute("expiry") IsNot Nothing Then
                    _item.ExpiryDate = _d.Attribute("expiry").Value
                End If

                p.Documents?.Add(_item)
            Next

            Return p
        End If
        Return Nothing
    End Function



End Module
