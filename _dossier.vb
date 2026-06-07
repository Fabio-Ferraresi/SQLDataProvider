Imports System.Data
Imports System.Diagnostics.Contracts
Imports System.Drawing
Imports System.Reflection.Metadata
Imports System.Runtime.Intrinsics.X86
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports SkiaSharp
Imports StackExchange.Redis

Public Class _dossier
    Shared Function GetAll(info As DossierDto) As List(Of Dossier)

        If IsNothing(info.user) Then
            info.user = User
        End If

        ds = SetDB(info.user)

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(info.user.License + ":Dossier") And info.Redis = 0) Then


                Dim _act = New List(Of Integer)
                Dim _actn = New List(Of Integer)
                If Not IsNothing(info) Then
                    If Not IsNothing(info.Accounts) Then

                    End If
                End If

                Dim docs As New DataTable

                If 2 And info.DocumentInfo Then
                    Dim DocInfo As New CorrespondenceGetDto
                    DocInfo.Redis = 2
                    DocInfo.user = info.user
                    DocInfo.info = info.DocumentInfo
                    docs = _correspondence.AsTable(DocInfo)
                End If

                Dim _rel = New DataTable


                Dim _dossier = (From r In ds.Tables("Relation").Select("field=" & _structure.field.document.dossier)
                                Join e In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.employee & If(info.Employeeid > 0, " and value=" & info.Employeeid, Nothing)) On r!object Equals e!value
                                Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!Object Where If(IsNothing(info.Accounts), True, If(info.Accounts.Count > 0, info.Accounts.Contains(a!value), True))
                                Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                                Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.date) On r!value Equals d!object Where If(IsNothing(info.Period), True, d!value >= info.Period.DateStart And d!value <= info.Period.DateEnd)
                                Group Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.desc.note) On r!value Equals n!object Into gn = Group From gnd In gn.DefaultIfEmpty
                                Group Join x In ds.Tables("Relation").Select("Field=" & _structure.field.identif.document) On r!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                                Group Join doc In docs On If(IsNothing(gxd), Nothing, gxd!value) Equals doc!key Into gdc = Group From gdcd In gdc.DefaultIfEmpty
                                Group Join rl In _rel On r!value Equals rl!key Into gr = Group From grd In gr.DefaultIfEmpty
                                Select New Dossier With {.id = r!value,
                                                          .Employeeid = r!object,
                                                          .Document = If(IsNothing(gdcd), If(1 And info.DocumentInfo, If(IsNothing(gxd), Nothing, New Correspondence With {.id = gxd!value}), Nothing), gdcd(1)(0)),
                                                          .Note = If(IsNothing(gnd), If(IsNothing(.Document), Nothing, If(IsNothing(.Document.Subject), Nothing, .Document.Subject)), If(IsNothing(.Document), Nothing, Nothing) & gnd!value),
                                                          .Account = New Account With {.id = a!value, .StringId = an!value},
                                                          .[Date] = d!value,
                                                          .Related = If(IsNothing(grd), Nothing, grd(1))
                                                        }
                                                        ).OrderByDescending(Function(x) x.Date).OrderBy(Function(x) x.Date).ThenBy(Function(x) x.Account.id).ToList

                If info.Redis <> 2 Then
                    Dim pp = (From p In _dossier
                              Select New HashEntry(p.id, JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Dossier")
                    RedisDb.HashSet(info.user.License + ":Dossier", pp)
                End If

                Return _dossier


            End If

            Dim _rediscontracts As HashEntry() = RedisDb.hashgetall(info.user.License + ":Dossier")
            Return _rediscontracts.Select(Function(x) JsonSerializer.Deserialize(Of Dossier)(x.Value)).ToList

        End If

        Return Nothing
    End Function
    Shared Function AsTable(info As DossierDto) As DataTable
        If IsNothing(info.user) Then
            info.user = User
        End If

        Return (From r In GetAll(info)
                Join e In ds.Tables("Relation").Select("field=" & _structure.field.document.dossier) On r.id Equals e!value
                Group By key = e!object Into c = Group
                Select key, Leafs = (From g In c Select g.r).ToList).CopyToDataTable
    End Function

    Shared Function Create(_info As DossierSetDto) As Dossier
        If _info.user Is Nothing Then
            _info.user = User
        End If

        If _info.user.License IsNot Nothing AndAlso _info.Employee IsNot Nothing Then
            Dim Dossier As New Dossier With {
                .Date = _info.doc.Date,
                .Account = _info.doc.Account,
                .Note = _info.doc.Subject,
                .Document = New Correspondence With {
                    .id = _info.doc.id,
                    .Account = _info.doc.Account,
                    .Sender = _info.doc.Sender,
                    .Recipient = _info.doc.Recipient,
                    .Name = _info.doc.Name,
                    .Date = _info.doc.Date
                },
                .id = _data.Insert.NewObject(_info.user)
            }

            Dim svs As New List(Of SaveDto) From {
                New SaveDto With {.Object = _info.Employee.id, .Field = _structure.field.document.dossier, .Value = Dossier.id},
                New SaveDto With {.Object = Dossier.id, .Field = _structure.field.identif.account, .Value = Dossier.Account.id},
                New SaveDto With {.Object = Dossier.id, .Field = _structure.field.chrono.date, .Value = Dossier.Date}
            }

            _data.SaveMany(svs, _info.user)
            RedisDb.HashSet(_info.user.License + ":Dossier", Dossier.id.ToString, JsonSerializer.Serialize(Dossier).ToString)

            Return Dossier
        End If

        Return Nothing
    End Function

    Shared Function CreateAbsence(info As AbsenceDto)
        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            Dim _dossier As New Dossier

            Dim Absence = New List(Of Absence)

            For i = 0 To 1
                _dossier.id = _data.Insert.NewObject(info.user)

                Dim n = New Dossier
                'n.Employeeid = info.Employee.id
                n.Account = New Account With {.id = info.Accountid + i, .Name = .id.Name(info.user)}
                n.Date = If(i = 0, info.Period.DateStart, DateAdd(DateInterval.Day, 1, info.Period.DateEnd))
                n.Note = info.Note
                n.id = _dossier.id + 1
                'Absence.Add(n)
                If IsNothing(info.Employee.Dossier) Then info.Employee.Dossier = New List(Of Dossier)
                info.Employee.Dossier.Add(n)

                Dim svs = New List(Of SaveDto)
                svs.Add(New SaveDto With {.Object = info.Employee.id, .Field = _structure.field.document.dossier, .Value = _dossier.id})
                svs.Add(New SaveDto With {.Object = _dossier.id, .Field = _structure.field.identif.account, .Value = n.Account.id})
                svs.Add(New SaveDto With {.Object = _dossier.id, .Field = _structure.field.chrono.date, .Value = n.Date})
                svs.Add(New SaveDto With {.Object = _dossier.id, .Field = _structure.field.desc.note, .Value = n.Note})

                _data.SaveMany(svs, info.user)

                RedisDb.HashSet(info.user.License + ":Dossier", n.id, System.Text.Json.JsonSerializer.Serialize(n).ToString)


            Next


            Return info.Employee
        End If
        Return Nothing
    End Function
    'Shared Function Read(info As AbsenceDto)

    '    If IsNothing(info.user) Then
    '        info.user = User
    '    End If

    '    If Not IsNothing(info.user.License) Then
    '        Dim StartCount As New Date
    '        Dim StopCount As New Date
    '        Dim activity As New Integer


    '        Dim leaves As New List(Of Absences)
    '        'Dim leave As New Dictionary(Of Integer, Dictionary(Of Integer, List(Of Date)))

    '        Dim _dinfo = New DossierDto
    '        _dinfo.Employeeid = info.Employee.id
    '        _dinfo.Redis = 2
    '        _dinfo.Accounts = _group.Offsrings(_account.Id("_absences_", info.user), info.user, True).OrderBy(Function(x) x).ToList

    '        Dim _colors = (From r In ds.Tables("Shorttext").Select("field=" & _structure.Properties.Color)
    '                       Join c In _dinfo.Accounts On r!object Equals c Select r!object, r!value).ToDictionary(Function(x) x.object, Function(x) x.value)


    '        Dim _dossier = GetAll(_dinfo).GroupBy(Function(x) x.Employeeid).Select(Function(x) New With {.Key = x.Key, .value = x.Select(Function(y) y).ToList}).ToList.OrderBy(Function(y) y.Key).ToList


    '        For Each k In _dossier
    '            If k.value.First.Account.Name.Contains("reentry") Then
    '                k.value.Insert(0, New Dossier With {.Employeeid = k.Key, .Account = New Account With {.id = _account.Id("_leave.annual_", info.user), .Name = .id.Name(info.user)}, .[Date] = info.Period.DateStart})
    '            End If

    '            If Not k.value.Last.Account.Name.Contains("reentry") Then
    '                k.value.Insert(k.value.Count, New Dossier With {.Employeeid = k.Key, .Account = New Account With {.id = _account.Id("_leave.annual_", info.user) + 1, .Name = .id.Name(info.user)}, .[Date] = info.Period.DateEnd})
    '            End If

    '            Dim _absence = New Absences

    '            If k.value.Count Mod 2 = 0 Then
    '                Dim LeaveType = New Dictionary(Of Integer, List(Of Date))


    '                _absence.Employee = New Employee With {.id = k.Key}
    '                _absence.Employee = New Employee With {.id = k.Key}

    '                For v = 0 To k.value.Count - 1 Step 2
    '                    _absence = New Absences
    '                    _absence.Dates = New List(Of Date)
    '                    For d = 0 To DateDiff(DateInterval.Day, k.value(v).Date, k.value(v + 1).Date) - 1
    '                        _absence.Dates.Add(DateAdd(DateInterval.Day, d, k.value(v).Date))
    '                    Next

    '                    _absence.Account = New Account With {.id = k.value(v).Account.id, .StringId = k.value(v).Account.StringId, .Color = If(_colors.Count > 0, _colors(.id), GetRandomColor().ToString)}
    '                    _absence.days = _absence.Dates.Count

    '                    leaves.Add(_absence)
    '                Next

    '            End If
    '        Next

    '        Return leaves
    '    End If
    '    Return Nothing
    'End Function
    Public Shared Function GetRandomColor() As Color
        Dim rand As New Random()
        Dim r As Integer = rand.Next(0, 256) ' Random value for red (0-255)
        Dim g As Integer = rand.Next(0, 256) ' Random value for green (0-255)
        Dim b As Integer = rand.Next(0, 256) ' Random value for blue (0-255)
        Return Color.FromArgb(r, g, b)
    End Function
End Class

