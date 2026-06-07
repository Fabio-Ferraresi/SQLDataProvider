
Imports System.Data
Imports System.IO
Imports System.Reflection.Metadata
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis
Imports Syncfusion.DocIO
Imports Syncfusion.DocIO.DLS
Imports System.Reflection
Imports System.Net.WebRequestMethods
Imports System.Security.Cryptography
Imports Syncfusion.Pdf
Imports Syncfusion.Pdf.Graphics
Imports Syncfusion.Pdf.Parsing
Imports SkiaSharp
Imports System.Net.NetworkInformation
Imports StackExchange.Redis.Role
Imports System.Xml
Imports Microsoft.Data.SqlClient.DataClassification
Imports LinqToDB.DataProvider.Informix

Public Class _correspondence

    'Shared Function Getdocc(_employeeid As Integer, _user As User, Optional _detailid As Integer = 0) As DataTable

    '    Dim l = _group.Offsrings(_structure.element.document, _user, True)

    '    Return (From e In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.employee & If(_employeeid > 0, " and value=" & _employeeid, Nothing))
    '            Join x In ds.Tables("Relation").Select("field=" & _structure.field.document.dossier) On e!value Equals x!object
    '            Join r In ds.Tables("Relation").Select("field=" & _structure.field.identif.document) On x!value Equals r!object
    '            Group Join d In ds.Tables("Relation") On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty Where l.Contains(gdd!field)
    '            Select documentid = r!value,
    '                [object] = r!object,
    '                field = If(IsNothing(gdd), 0, gdd!field),
    '                value = If(IsNothing(gdd), 0, gdd!value)).CopyToDataTable
    'End Function
    Shared Function Getdoc(_employee As Integer, docid As Integer, Optional _detail As Integer = 0) As DataTable
        Return (From e In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.employee & If(_employee > 0, " and value=" & _employee, Nothing))
                Join x In ds.Tables("Relation").Select("field=" & _structure.field.document.dossier) On e!value Equals x!object
                Join r In ds.Tables("Relation").Select("field=" & _structure.field.identif.document) On x!value Equals r!object
                Join d In ds.Tables("Relation").Select("field=" & docid & If(_detail > 0, " and value=" & _detail, Nothing)) On r!value Equals d!object
                Select Employeeid = e!value, documentid = d!object, detailid = d!value).CopyToDataTable
    End Function

    Shared Function GetAll(info As CorrespondenceGetDto) As List(Of Correspondence)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)

            If Not (RedisDb.KeyExists(info.user.License + ":Correspondence") And info.Redis = 0) Then


                Dim _rel = (From r In ds.Tables("Relation").Select("object =" & _structure.cluster.binder & " And field = " & _structure.collection.binder.association)
                            Join o In ds.Tables("Relation").Select("field =" & _structure.field.identif.document) On r!value Equals o!object
                            Group By key = o!value Into c = Group
                            Select key, RelatedDocs = (From r In ds.Tables("Relation").Select("object =" & (From g In c Select g.o!object).Single)
                                                       Join n In ds.Tables("ShortText").Select("field =" & _structure.field.identif.name) On r!value Equals n!object
                                                       Select New Identity With {.id = r!value, .Name = n!value}).Where(Function(x) x.id <> key).ToList
                                ).CopyToDataTable


                Dim ld = (From r In dss.Tables("Relation").Select("object=" & _structure.element.document)
                          Select r!value).ToList


                Dim _attachmentss = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.Correspondence & If(info.Collection > 0, " and field=" & info.Collection, Nothing) & If(info.id > 0, " and value=" & info.id, Nothing))
                                     Join rp In ds.Tables("Shorttext").Select("field=" & _structure.field.filetype.file) On r!value Equals rp!object
                                     Select New SaveDto With {.Object = r!value,
                                                           .Field = rp!field,
                                                           .Value = rp!value
                                                           }).ToList


                Dim _attachmentsb = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.Correspondence & If(info.Collection > 0, " and field=" & info.Collection, Nothing) & If(info.id > 0, " and value=" & info.id, Nothing))
                                     Join at In ds.Tables("Binary") On r!value Equals at!object
                                     Select New SaveDto With {.Object = r!value,
                                                           .Field = at!field,
                                                           .Value = Nothing
                                                           }).ToList


                _attachmentss.AddRange(_attachmentsb)

                Dim _attachments = (From r In _attachmentss
                                    Group By key = r.Object Into c = Group
                                    Select key, Leafs = (From g In c Select New SaveDto With {.Object = g.Object,
                                                           .Field = g.Field,
                                                           .Value = g.Value
                                                           }).ToList).CopyToDataTable

                Dim correspondence = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.Correspondence & If(info.Collection > 0, " and field=" & info.Collection, Nothing) & If(info.id > 0, " and value=" & info.id, Nothing))
                                      Join n In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On r!value Equals n!object
                                      Join a In ds.Tables("Relation").Select("field=" & _structure.field.identif.account & If(IsNothing(info.Account), Nothing, " and value=" & info.Account.id)) On r!value Equals a!Object
                                      Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                                      Group Join t In ds.Tables("Relation").Select("Field=" & _structure.field.identif.template) On a!value Equals t!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                      Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.date) On r!value Equals d!object
                                      Join p In ds.Tables("Relation").Select("field=" & _structure.field.identif.recipient & If(info.Recipient > 0, " and value=" & info.Recipient, Nothing)) On r!value Equals p!object
                                      Join pn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On p!value Equals pn!object
                                      Join c In ds.Tables("Relation").Select("field=" & _structure.field.identif.sender & If(info.Sender > 0, " and value=" & info.Sender, Nothing)) On r!value Equals c!object
                                      Group Join e In ds.Tables("Relation").Select("Field=" & _structure.field.identif.person) On p!value Equals e!object Into ge = Group From ged In ge.DefaultIfEmpty
                                      Group Join l In ds.Tables("ShortText").Select("Field=" & _structure.field.desc.protocol) On r!value Equals l!object Into gl = Group From gld In gl.DefaultIfEmpty
                                      Group Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.desc.subject) On r!value Equals s!object Into gs = Group From gsd In gs.DefaultIfEmpty
                                      Group Join k In ds.Tables("LongText").Select("Field=" & _structure.field.desc.text) On r!value Equals k!object Into gn = Group From gnd In gn.DefaultIfEmpty
                                      Group Join x In ds.Tables("Integer").Select("Field=" & _structure.field.generic.detail) On a!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                                      Group Join i In ds.Tables("Relation") On r!value Equals i!object And If(IsNothing(gxd), Nothing, gxd!value) Equals i!field Into gi = Group From gid In gi.DefaultIfEmpty
                                      Group Join at In _attachments On r!value Equals at!key Into ga = Group From gad In ga.DefaultIfEmpty
                                      Group Join rl In _rel On r!value Equals rl!key Into gr = Group From grd In gr.DefaultIfEmpty
                                      Select New Correspondence With {.id = r!value,
                                              .Name = n!value,
                                              .Employee = If(IsNothing(ged), Nothing, New Employee With {.id = ged!value}),
                                              .detailid = If(IsNothing(gid), Nothing, gid!value),
                                              .Recipient = New Identity With {.id = p!value, .Name = pn!value},
                                              .Sender = New Identity With {.id = c!value, .Name = info.user.Company.Name},
                                              .Account = New Account With {.id = a!value,
                                                                           .StringId = an!value,
                                                                           .DetailField = If(IsNothing(gxd), Nothing, gxd!value),
                                                                           .Template = If(IsNothing(gtd), Nothing, gtd!value)
                                                                           },
                                              .[Date] = d!value,
                                              .Protocol = If(IsNothing(gld), Nothing, gld!value),
                                              .Subject = If(IsNothing(gsd), Nothing, gsd!value),
                                              .Text = If(IsNothing(gnd), Nothing, gnd!value),
                                              .Attachments = If(IsNothing(gad), Nothing, gad(1)),
                                              .Related = If(IsNothing(grd), Nothing, grd(1))
                                              }).ToList

                'If info.info And 1 Then
                '    For Each c In correspondence
                '        If c.detailid > 0 Then
                '            Select Case c.Account.DetailField
                '                Case _structure.field.document.contract
                '                    c.DetailObject = _contract.GetAll(New ContractDto With {.id = c.detailid, .ContractInfo = 31, .Redis = 2})
                '                Case _structure.field.document.leaves

                '                    c.DetailObject = _leave.GetAll(New LeaveDto With {.id = c.detailid, .Employee = New Objects.Employee, .Redis = 2})
                '            End Select
                '        End If
                '    Next
                'End If



                If info.Redis <> 2 Then
                    Dim ll = (From l In correspondence
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Correspondence")
                    RedisDb.HashSet(info.user.License + ":Correspondence", ll)
                End If

                Return correspondence


            End If

            If info.id > 0 Then
                Dim l As New List(Of Correspondence)
                l.Add(JsonSerializer.Deserialize(Of Correspondence)(RedisDb.hashget(info.user.License + ":Correspondence", info.id)))
                Return l

            Else
                Dim _docs As HashEntry() = RedisDb.hashgetall(info.user.License + ":Correspondence")
                Return _docs.Select(Function(x) JsonSerializer.Deserialize(Of Correspondence)(x.Value)).ToList

            End If
        End If

        Return Nothing

    End Function
    Shared Function AsTable(info As CorrespondenceGetDto) As DataTable

        Return (From r In GetAll(info)
                Group By key = r.id Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable

    End Function

    Shared Function GetDetails(ds As DataSet, detailfield As Integer, detailid As Integer)
        Select Case detailfield
            Case _structure.field.document.termination
                Return (From d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.dateend) Select d!value).SingleOrDefault
        End Select


        Return Nothing
    End Function

    Shared Function AsDataTable(info As CorrespondenceGetDto) As DataTable

        Dim Table As DataTable = _datatable.CreateTable("Documents List")

        Dim documents = GetAll(info)
        If Not IsNothing(documents) Then


            For Each p As Correspondence In documents
                Dim row As DataRow = Table.Rows.Add
                row("Name") = p.Name
                row("Date") = p.Date
                row("Sender") = p.Sender.Name
                row("Recipient") = p.Recipient.Name
                row("Subject") = p.Subject
            Next

            Return Table
        End If
        Return Nothing

    End Function
    Shared Function ReadAttachment(info As CorrespondenceReadDto)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            Dim qtxt As String
            qtxt = "select value from Binary where object=" + info.id.ToString + " and field=" + info.filetype.ToString
            Dim result = ReadData(qtxt, info.user)
            If Not IsNothing(result) Then

                Return Convert.ToBase64String(DirectCast(result, Byte()))

            End If
        End If

        Return Nothing
    End Function

    Shared Function CreateDoc(_info As CorrespondenceSetDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim _document As New Correspondence

            Dim myaccount = If(IsNothing(_info.Account.StringId), _info.Account.id, _account.Id(_info.Account.StringId, _info.user))


            If _info.Recipient = 0 Then
                If _info.Sender = 0 Then
                    _info.Recipient = _info.employee.Person.id
                Else
                    If _info.Sender.Identity(_info.user) = _structure.collection.Identity.person Then
                        _info.Recipient = _info.employee.Company.id
                    Else
                        If _info.Sender.Identity(_info.user) = _structure.collection.Identity.person Then
                            _info.Recipient = _info.employee.Person.id
                        End If
                    End If
                End If
            End If


            If _info.Sender = 0 Then
                If _info.Recipient = 0 Then
                    _info.Sender = _info.employee.Company.id
                Else
                    If _info.Recipient.Identity(_info.user) = _structure.collection.Identity.person Then
                        _info.Sender = _info.employee.Company.id
                    Else
                        _info.Sender = _info.employee.Person.id
                    End If
                End If

            End If


            If IsNothing(_info.employee) Then
                If _object.Identity(_info.Recipient, _info.user) = _structure.collection.identity.Person Then
                    Dim emp = _info.Recipient.GetEmployeeid(_info.user)
                    If Not IsNothing(emp) Then
                        _document.Employee = New Employee With {.id = emp, .Person = New Objects.Person With {.id = _info.Recipient}}

                    End If

                ElseIf _object.Identity(_info.Sender, _info.user) = _structure.collection.identity.Person Then
                    Dim emp = _info.Sender.GetEmployeeid(_info.user)
                    If Not IsNothing(emp) Then
                        _document.Employee = New Employee With {.id = emp, .Person = New Objects.Person With {.id = _info.Sender}}
                    End If
                End If
            Else
                _document.Employee = _info.employee
            End If

            If IsNothing(_document.Employee) Then
                Dim pers
                If _object.Identity(_info.Recipient, _info.user) = _structure.collection.identity.Person Then
                    pers = _info.Recipient
                Else
                    pers = _info.Sender
                End If

                If IsNothing(_info.Contract) Then
                    _info.Contract = New Objects.ContractSetDto With {.Account = New Account With {.id = _structure.contract.permanent}}
                End If

                _document.Employee = _employee.Create(New EmployeeSetDto With {.Person = New Objects.Person With {.id = pers},
                                                                               .Contract = _info.Contract,
                                                                               .Correspondence = New CorrespondenceSetDto With {.doc = _document}
                                                                              }
                                                     )

            End If

            _document.Date = If(IsNothing(_info.Date), Today.Date, _info.Date)
            _document.Account = New Account With {.id = If(IsNothing(_info.Account.StringId), _info.Account.id, _account.Id(_info.Account.StringId, _info.user)),
                                              .Name = .id.Name(_info.user),
                                              .DetailField = _account.Detail(.id, _info.user),
                                              .Collectionid = _account.Collection(.id, _info.user),
                                              .Format = _account.NameFormat(.id, _info.user)
                                              }
            _document.Sender = New Identity With {.id = _info.Sender, .Name = .id.Name(_info.user)}
            _document.Recipient = New Identity With {.id = _info.Recipient, .Name = _info.Recipient.Name(_info.user)}
            _document.Subject = _info.Subject
            _document.Reference = _info.Subject
            _document.Protocol = _info.Protocol
            _document.Name = If(IsNothing(_info.Name), _collection.LastName(_document, _info.user).NewNumber(1, _account.NameFormat(_document.Account, _info.user), False), _info.Name)

            If IsNothing(_document.Account.Collectionid) Then
                _document.Account.Collectionid = _structure.collection.correspondence.document
            End If

            _document.id = _data.Insert.NewObject(_info.user)

            Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}

            cmd.items.Add(New SetDataItem With {.Object = _structure.cluster.Correspondence, .Field = _document.Account.Collectionid, .Value = _document.id})
            cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.identif.name, .Value = _document.Name})
            cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.identif.account, .Value = _document.Account.id})
            cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.chrono.date, .Value = _document.Date})
            cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.identif.sender, .Value = _document.Sender.id})
            cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.identif.recipient, .Value = _document.Recipient.id})

            If Not IsNothing(_document.Protocol) Then
                cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.desc.protocol, .Value = _document.Protocol})
            End If

            cmd.items.Add(New SetDataItem With {.Object = _document.id, .Field = _structure.field.desc.subject, .Value = _document.Subject})

            _data.SaveMany(cmd)



            '-------------------------------------------------------------------Dossier

            cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}

            If Not IsNothing(_document.Employee) Then
                Dim Dossier = _dossier.Create(New DossierSetDto With {.Employee = _document.Employee, .doc = _document})
                Dossier.employeeid = _document.Employee.id

                If IsNothing(_document.Employee.Dossier) Then _document.Employee.Dossier = New List(Of Dossier)
                _document.Employee.Dossier.Add(Dossier)

                cmd.items.Add(New SetDataItem With {.Object = Dossier.id, .Field = _structure.field.identif.document, .Value = _document.id})
                _data.SaveMany(cmd)

            End If

            Dim details = _document.Account.DetailField '_account.Detail(_info.Account, _info.user)

            If _document.Account.DetailField > 0 Then
                '-------------------------------------------------------------------Contract
                Select Case _document.Account.DetailField
                    Case _structure.field.document.contract

                        Dim _cntrc As New ContractSetDto
                        _cntrc.Employee = _document.Employee
                        _cntrc.Account = New Account With {.id = _info.Contract.Account.id, .Name = .id.LName(_info.user)}
                        '_cntrc.collectionid = _document.collectionid
                        _cntrc.doc = _document
                        _cntrc.user = _info.user

                        'If IsNothing(_document.Employee.Contract) Then _document.Employee.Contract = New List(Of Contract)

                        Dim _cntr = _contract.Create(_cntrc)
                        If Not IsNothing(_cntr) Then
                            If IsNothing(_document.Employee.Contract) Then _document.Employee.Contract = New List(Of Contract)
                            If Not IsNothing(_cntr) Then
                                _document.Employee.Contract.Add(_cntr)
                                _document.Employee.Dossier.Last.Document.detailid = _cntr.id
                            End If
                        End If
                    Case _structure.field.document.reimbursement

                    Case _structure.field.document.Leaves


                End Select

            End If

            RedisDb.HashSet(_info.user.License + ":Correspondence", _document.id.ToString, System.Text.Json.JsonSerializer.Serialize(_document).ToString)
            RedisDb.HashSet(_info.user.License + ":Employee", _document.Employee.id.ToString, System.Text.Json.JsonSerializer.Serialize(_document.Employee).ToString)

            Return _document
        End If
        Return Nothing
    End Function

    Shared Function ImportDoc(info As SaveDto, _user As User)

        If IsNothing(_user) Then
            _user = User
        End If

        If Not IsNothing(_user.License) Then


            Dim svs As New List(Of SaveDto)
            Dim _file As New System.IO.FileInfo(info.Value)
            Dim filestream = New FileStream(_file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read)
            svs.Add(New SaveDto With {.Object = info.Object, .Field = info.Field, .BValue = filestream.StreamToByteArray, .Unique = True})
            _data.Save(svs, _user)

            Return info.Value

        End If
        Return Nothing

    End Function

    'Shared Function UpdateRedis(_correspondencce As Correspondence, _user As User)

    '    Dim _object = JsonSerializer.Deserialize(Of Correspondence)(RedisDb.HashGet(_user.License + ":Correspondence", _correspondencce.id.ToString))
    '    _object.Attachments(0).Field = _object.Field
    '    _object.Attachments(0).Value = _object.Value

    '    RedisDb.HashSet(_user.License + ":Correspondence", _object.Object.ToString, System.Text.Json.JsonSerializer.Serialize(_object).ToString)


    'End Function

    'Shared Function GetFileType(_file As System.IO.FileInfo)
    '    Select Case _file.Extension
    '        Case ".jpg", ".jpeg"
    '            Return _structure.field.filetype.jpg
    '        Case ".pdf"
    '            Return _structure.field.filetype.pdf
    '        Case ".doc", ".docx"
    '            Return _structure.field.filetype.word
    '    End Select
    '    Return Nothing
    'End Function



    Shared Function GetProperty(document, _field)

        Dim rfld = _field.Split(".")
        Dim t As PropertyInfo = Nothing
        If Not IsNothing(document) Then
            For Each f In rfld

                t = document.GetType.GetProperty(f)
                If Not IsNothing(t) Then
                    If rfld.length = 1 Then Return t.GetValue(document)

                    Return GetProperty(t.GetValue(document), If(rfld.length > 1, Mid(_field, Len(f) + 2), Nothing))
                End If
            Next


        End If
        Return Nothing
    End Function
End Class
