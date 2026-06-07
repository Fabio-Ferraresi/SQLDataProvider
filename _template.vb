Imports Objects
Imports ServiceStack
Imports StackExchange.Redis
Imports Syncfusion.DocIO
Imports Syncfusion.DocIO.DLS
Imports System.CodeDom
Imports System.ComponentModel.Design
Imports System.Data
Imports System.IO
Imports System.Reflection
Imports System.Reflection.Metadata
Imports System.Text.Json

Public Class _template

    Shared Function GetAll(_info As TemplateGetDto) As List(Of Objects.Template)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If Not (RedisDb.KeyExists(_info.user.License + ":Templates") And _info.Redis = 0) Then


                Dim Templ = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and Field=" & _structure.collection.definition.templates & If(_info.id > 0, " and value=" & _info.id, Nothing))
                             Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On r!value Equals s!object
                             Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!object
                             Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                             Group Join d In ds.Tables("ShortText").Select("Field=" & _structure.field.desc.description) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                             Select New Objects.Template With {.id = r!value,
                                                    .StringId = s!value,
                                                    .Description = If(IsNothing(gdd), Nothing, gdd!value),
                                                    .Account = New Account With {.id = a!value, .Name = an!value}
                                                    }).ToList

                If _info.Redis <> 2 Then
                    Dim ll = (From l In Templ
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Templates")
                    RedisDb.HashSet(_info.user.License + ":Templates", ll)
                End If

                Return Templ


            End If

            If _info.id > 0 Then
                Dim l As New List(Of Objects.Template)
                Dim _document = RedisDb.hashget(_info.user.License + ":Templates", _info.id)
                If Not _document.isnull Then
                    l.Add(JsonSerializer.Deserialize(Of Objects.Template)(RedisDb.hashget(_info.user.License + ":Templates", _info.id)))
                    Return l
                Else
                    _info.Redis = 2
                    _document = GetAll(_info).FirstOrDefault
                    If Not IsNothing(_document) Then
                        RedisDb.HashSet(_info.user.License + ":Templates", _document.id.ToString, System.Text.Json.JsonSerializer.Serialize(_document).ToString)
                    End If
                End If
            Else
                Dim _templates As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Templates")
                Return _templates.Select(Function(x) JsonSerializer.Deserialize(Of Objects.Template)(x.Value)).ToList

            End If



        End If

        Return Nothing

    End Function
    Shared Function AsTable(info As TemplateGetDto) As DataTable

        If IsNothing(info.user) Then
            info.user = User
        End If

        Return (From r In GetAll(info)
                Group By key = r.id Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
    End Function
    Shared Sub SaveTemplate(_info As TemplateSetDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If _info.String.IsBase64 Then

                Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}
                cmd.items.Add(New SetDataItem With {.Object = _info.id, .Field = _structure.field.filetype.word, .BValue = Convert.FromBase64String(_info.String)})

                _data.SaveMany(cmd)

            End If
        End If

    End Sub
    Shared Function ReadTemplate(_info As TemplateGetDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            Dim qtxt As String

            qtxt = "select value from Binary where object=" + _info.id.ToString + " and field=" + _structure.field.filetype.word.ToString
            Dim Template = ReadData(qtxt, _info.user)

            If Not IsNothing(Template) Then

                Dim ms = New MemoryStream(DirectCast(Template, Byte()))
                ms.Position = 0
                Dim _document As New WordDocument(ms, FormatType.Automatic)
                ms.Dispose()

                If Not IsNothing(_info.Document) Then
                    Dim Details = Nothing

                    'Select Case _info.Document.Account.DetailField
                    '    Case _structure.field.document.contract
                    '        Details = _contract.GetAll(New ContractDto With {.id = _info.Document.detailid, .ContractInfo = 31, .Redis = 2, .user = _info.user})
                    'End Select

                    If _info.Document.detailid > 0 Then
                        _info.Document.DetailObject = _data.FullData(_info.Document.detailid, _info.user, 31)
                    End If

                    If Not IsNothing(_info.Document.DetailObject) Then
                        Dim fieldNames As String() = _document.MailMerge.GetMergeFieldNames()
                        Dim fieldValues As New List(Of String)
                        For Each n In fieldNames
                            fieldValues.Add(GetProperty(_info.Document, n))
                        Next
                        _document.MailMerge.Execute(fieldNames, fieldValues.ToArray)
                    End If

                    ms = New MemoryStream()
                    _document.Save(ms, FormatType.Automatic)
                    _document.Close()

                    Return ms.ToBase64UrlSafe

                    'Dim ddoc = _document.GetText
                    'Dim qqq = 0
                    'Return Convert.ToBase64String(DirectCast(Template, Byte()))

                Else
                    Return Convert.ToBase64String(DirectCast(Template, Byte()))
                End If




            End If
        End If

        Return Nothing
    End Function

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
