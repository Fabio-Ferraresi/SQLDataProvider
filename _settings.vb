Imports System.Data
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports Objects
Imports StackExchange.Redis

Public Class _settings
    'Shared xdoc As New XDocument

    Shared Sub Import(info As SettingsImportDto)


        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            Dim xdoc = XDocument.Load(info.Filename)

            Dim Settingid = (From r In ds.Tables("Relation").Select("object=" & info.user.Company.id & " and field=" & _structure.field.identif.settings)
                             Select r!value).SingleOrDefault

            Dim cmp As New List(Of SaveDto)

            If IsNothing(Settingid) Then
                Settingid = _data.Insert.NewObject(info.user)
                cmp.Add(New SaveDto With {.[Object] = info.user.Company.id, .Field = _structure.field.identif.settings, .Value = Settingid})
            End If

            cmp.Add(New SaveDto With {.[Object] = Settingid, .Field = _structure.field.identif.setup, .Value = xdoc.ToString, .Table = _structure.DataType.Xml})
            _data.Save(cmp, info.user)
        End If
    End Sub

    Shared Function GetDBSettings(info As XmlGetDto) As XDocument


        If IsNothing(info.user.License) Then Return Nothing
        If Not (cds.containskey(info.user.License)) Then Return Nothing
        ds = cds(info.user.License)

        Dim s = (From r In ds.Tables("Relation").Select("object=" & info.user.Company.id & " and field=" & _structure.field.identif.settings)
                 Select r!value).SingleOrDefault


        Return Load(New XmlGetDto With {.objectid = s, .field = info.field, .user = info.user})

    End Function

    Shared Function FilterSettings(sset As XElement, period As Period)

        Dim _ws = New Dictionary(Of String, Object)

        For Each r As XElement In sset.Elements

            If r.Name.LocalName = "Set" Then
                If r.Attribute("date").Value = "FirstDate" Then r.Attribute("date").Value = Format(Date.MinValue, "yyyy-MM-dd")
                If period.DateStart >= Date.ParseExact(r.Attribute("date").Value.Trim, "yyyy-MM-dd", Nothing) Then
                    If Not IsNothing(r.Parent.Element("Set")) Then
                        For Each h In r.Parent.Element("Set").Elements
                            If h.HasAttributes AndAlso Not IsNothing(h.Attribute("isTax")) Then
                                _ws.Add(h.Attribute("name").Value, If(IsNothing(h.Attributes("isTax").SingleOrDefault), Nothing, h.Attribute("isTax").Value))
                            Else
                                _ws.Add(h.Attribute("name").Value, If(IsNothing(h.Attributes("value").SingleOrDefault), Nothing, h.Attribute("value").Value))
                            End If
                        Next
                    Else
                        Return sset.Value
                    End If
                End If
            End If
        Next
        Return _ws
    End Function

    Shared Function GetSetting(info As XmlGetDto)


        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(info.user.License + ":Settings") And info.Redis = 0) Then


                Dim _settings = GetDBSettings(info)

                If IsNothing(_settings) Then Return Nothing

                If Not IsNothing(info.period) Then
                    If info.period.DateStart = DateTime.MinValue Then info.period.DateStart = Today
                Else
                    info.period = New Period With {.DateStart = Today}
                End If

                Dim SSet = _settings.Descendants(info.type).Where(Function(x) x.Attribute("name") = info.name).Elements.Where(Function(x) x.Attribute("name") = info.set)

                Dim _ws = New Dictionary(Of String, String)

                For Each r As XElement In SSet.Elements
                    If r.Name.LocalName = "Set" Then
                        If r.Attribute("date").Value = "FirstDate" Then r.Attribute("date").Value = Format(Date.MinValue, "yyyy-MM-dd")

                        If info.period.DateStart >= Date.ParseExact(r.Attribute("date").Value.Trim, "yyyy-MM-dd", Nothing) Then
                            _ws = New Dictionary(Of String, String)
                            If Not IsNothing(r.Parent.Element("Set")) Then
                                For Each h In r.Parent.Element("Set").Elements
                                    If h.HasAttributes AndAlso Not IsNothing(h.Attribute("isTax")) Then
                                        _ws.Add(h.Attribute("name").Value, If(IsNothing(h.Attributes("isTax").SingleOrDefault), Nothing, h.Attribute("isTax").Value))

                                    ElseIf h.HasAttributes AndAlso Not IsNothing(h.Attribute("value")) Then
                                        _ws.Add(h.Attribute("name").Value, If(IsNothing(h.Attributes("value").SingleOrDefault), Nothing, h.Attribute("value").Value))

                                    ElseIf h.HasAttributes AndAlso Not IsNothing(h.Attribute("id")) Then
                                        _ws.Add(h.Attribute("name").Value, If(IsNothing(h.Attributes("id").SingleOrDefault), Nothing, h.Attribute("id").Value))
                                    End If
                                Next
                            Else
                                Return SSet.Value
                            End If
                        End If
                    End If
                Next

                If info.type = "Contribution" Then Return _ws

                If info.Flat Then
                    If info.type = "WorkShedule" Then
                        Dim cal As New List(Of DateTime)
                        Dim lw As Array = {64, 1, 2, 4, 8, 16, 32}
                        For d = 0 To DateDiff(DateInterval.Day, info.period.DateStart, info.period.DateEnd)
                            Dim dd = DateAdd(DateInterval.Day, d, info.period.DateStart)
                            For Each w In _ws
                                If lw(dd.DayOfWeek) And w.Value Then
                                    Dim ddd = Date.ParseExact(Format(dd, "yyyy-MM-dd") & " " & Format(CDate(w.Key), "HH:mm tt"), "yyyy-MM-dd HH:mm tt", Nothing)
                                    cal.Add(ddd)
                                Else
                                    cal.Add(dd)
                                    Exit For
                                End If
                            Next
                        Next
                        Return cal

                    ElseIf info.type = "Attendance" Then
                        Return _ws.ToDictionary(Function(x) x.Key, Function(x) x.Value.ToString)
                    End If

                End If

                Return JsonSerializer.Serialize(_ws)
            End If



        End If
        'If info.Loanid > 0 Then
        '    Dim l As New List(Of Loan)
        '    l.Add(JsonSerializer.Deserialize(Of Loan)(RedisDb.hashget(User.License + ":Loans", info.Loanid)))
        '    Return l

        'Else
        '    Dim _loans As HashEntry() = RedisDb.hashgetall(User.License + ":Loans")
        '    Return _loans.Select(Function(x) JsonSerializer.Deserialize(Of Loan)(x.Value)).ToList

        'End If
        Return Nothing
    End Function


    'Shared Function Import(info As SettingsImportDto)
    '    If xdoc.Elements.Count = 0 Then
    '        Upload("D:\FoxData\Settings.xml")
    '        xdoc = XDocument.Parse(GetDBSettings(User.Company.id))
    '    End If
    '    Return xdoc.Element(info.name).Element(info.Group).Element(info.Item).Value

    'End Function
End Class
