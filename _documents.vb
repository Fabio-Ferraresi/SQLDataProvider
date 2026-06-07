Imports System.Data
Imports System.IO
Imports System.Text.Json
Imports Microsoft.Identity.Client
Imports Objects
Imports StackExchange.Redis
Imports Syncfusion.Pdf.Parsing



Public Class _documents
    Shared Function GetAll(_info As DocumentDto)


        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)

            If Not (RedisDb.KeyExists(_info.user.License + ":Documents") And _info.Redis = 0) Then


                Dim Documents = (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.definition & " And Field = " & _structure.collection.definition.Documentation & If(_info.id > 0, " and value=" & _info.id, Nothing))
                                 Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.stringid) On r!value Equals n!object
                                 Join a In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On r!value Equals a!object
                                 Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object Where If(String.IsNullOrEmpty(_info.Accountid), True, an!value = _info.Accountid)
                                 Select o = New Account With {
                                        .id = r!value,
                                        .Account = New Account With {.id = a!value, .StringId = an!value},
                                        .StringId = n!value
                                    }).ToList

                If _info.Redis <> 2 Then
                    Dim pp = (From p In Documents
                              Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Documents")
                    RedisDb.HashSet(_info.user.License + ":Documents", pp)
                End If
                Return Documents
            End If


            If _info.id > 0 Then
                Dim l As New List(Of Account)
                Dim e = RedisDb.hashget(_info.user.License + ":Documents", _info.id)
                If e.hasvalue Then
                    Dim _invoice = JsonSerializer.Deserialize(Of Account)(e)
                    l.Add(_invoice)
                    Return l
                End If
            Else
                Dim _invoice As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Documents")
                Return _invoice.Select(Function(x) JsonSerializer.Deserialize(Of JobOrder)(x.Value)).ToList
            End If

            Return Nothing
        End If

        Return Nothing
    End Function

    Shared Function AsTable(_info As DocumentDto) As DataTable

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)
            Return (From r In ds.Tables("Relation").Select("Field = " & _structure.field.document.Documentation)
                    Join a In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On r!value Equals a!object
                    Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object
                    Join c In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On a!value Equals c!object
                    Join cn In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On c!value Equals cn!object
                    Group Join m In ds.Tables("Decimal").Select("field = " & _structure.field.quant.amount) On r!value Equals m!object Into gm = Group From gmd In gm.DefaultIfEmpty
                    Group Join n In ds.Tables("ShortText").Select("field = " & _structure.field.identif.Name) On r!value Equals n!object Into gn = Group From gnd In gn.DefaultIfEmpty
                    Group Join d In ds.Tables("Date").Select("field = " & _structure.field.chrono.date) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                    Group Join b In ds.Tables("Binary").Select("field = " & _structure.field.filetype.pdf) On r!value Equals b!object Into gb = Group From gbd In gb.DefaultIfEmpty
                    Group By key = r!Object Into c = Group
                    Select key, (From g In c Select New DocumentFile With {
                                            .id = g.r!value,
                                            .Parentid = g.r!Object,
                                            .Name = If(g.gnd Is Nothing, Nothing, g.gnd!value),
                                            .[Date] = If(g.gdd Is Nothing, Nothing, g.gdd!value),
                                            .Account = New Account With {.id = g.a!value, .StringId = g.an!value, .Account = New Account With {.id = g.c!value, .StringId = g.cn!value}},
                                            .Amount = If(g.gmd Is Nothing, Nothing, g.gmd!value),
                                            .Status = If(g.gbd Is Nothing, False, True)
                                        }).ToList()
                        ).CopyToDataTable
        End If
        Return Nothing
    End Function





End Class
