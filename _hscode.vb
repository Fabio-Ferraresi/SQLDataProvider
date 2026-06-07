Imports Microsoft.Data.Sqlite
Imports Objects
Imports StackExchange.Redis
Imports System.Data
Imports System.IO
Imports System.Text.Json
Imports System.Xml.Serialization
Public Class _hscode

    Public Shared Function ParseChapters(ByVal xDoc As XDocument) As Chapters
            Dim chaptersElement As XElement = xDoc.Root
            If chaptersElement Is Nothing OrElse chaptersElement.Name <> "Chapters" Then
                Throw New InvalidOperationException("Invalid XML format for Chapters.")
            End If

            Dim chapters As New Chapters()
        chapters.ChapterList = (From ch In chaptersElement.Elements("Chapter")
                                Select New Chapter With {
                                    .Name = ch.Attribute("Name")?.Value,
                                    .Description = ch.Attribute("Description")?.Value,
                                    .Sections = (From sec In ch.Elements("Section")
                                                 Select New Section With {
                                                     .Name = sec.Attribute("Name")?.Value,
                                                     .Description = sec.Attribute("Description")?.Value,
                                                     .HSCodeList = (From hs In sec.Elements("HSCode")
                                                                    Select New HCode With {
                                                                        .Name = hs.Attribute("Name")?.Value,
                                                                        .Description = hs.Attribute("Description")?.Value,
                                                                        .ItemsList = ParseItems(hs)
                                                                    }).ToList()
                                                 }).ToList()
                                }).ToList()

        Return chapters
        End Function

        Private Shared Function ParseItems(ByVal hsElement As XElement) As List(Of Items)
            Dim itemsList As New List(Of Items)

            ' Case where <HSCode> contains <Items>
            Dim itemsElements = hsElement.Elements("Items")
            For Each itemsElement In itemsElements
                Dim newItems As New Items With {
                .Name = itemsElement.Attribute("Name")?.Value,
                .Description = itemsElement.Attribute("Description")?.Value,
                .ItemList = (From item In itemsElement.Elements("Item")
                             Select New Item With {
                                 .Name = item.Attribute("Name")?.Value,
                                 .Description = item.Attribute("Description")?.Value,
                                 .Unit = item.Attribute("Unit")?.Value,
                                 .DutyRate = ParseDecimal(item.Attribute("DutyRate")?.Value),
                                 .ExciseTaxRate = ParseDecimal(item.Attribute("ExciseTaxRate")?.Value)
                             }).ToList()
            }
                itemsList.Add(newItems)
            Next

            ' Case where <HSCode> contains <Item> directly
            Dim directItems = hsElement.Elements("Item").ToList()
            If directItems.Any() Then
                Dim newItems As New Items With {
                .Name = hsElement.Attribute("Name")?.Value & "-Items",
                .Description = "Items directly under HSCode",
                .ItemList = (From item In directItems
                             Select New Item With {
                                 .Name = item.Attribute("Name")?.Value,
                                 .Description = item.Attribute("Description")?.Value,
                                 .Unit = item.Attribute("Unit")?.Value,
                                 .DutyRate = ParseDecimal(item.Attribute("DutyRate")?.Value),
                                 .ExciseTaxRate = ParseDecimal(item.Attribute("ExciseTaxRate")?.Value)
                             }).ToList()
            }
                itemsList.Add(newItems)
            End If

            Return itemsList
        End Function

    Shared Function ParseDecimal(ByVal value As String) As Decimal
        If String.IsNullOrEmpty(value) OrElse value = "Free" Then
            Return 0
        End If
        If value.EndsWith("%") Then
            value = value.TrimEnd("%"c)
        End If
        Dim result As Decimal
        If Decimal.TryParse(value, result) Then
            Return result
        End If
        Return 0
    End Function

    Shared Function GetHSCode(_info As GeneralDto) As Chapters
        Dim xdoc = _xml.GetXDoc(New GeneralDto With {.Info = _structure.field.Transitor.HSGroup, .user = _info.user})

        If Not IsNothing(xdoc) Then
            Return ParseChapters(xdoc)
        End If
        Return Nothing

    End Function


    Shared Function GetAll(_info As GeneralDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

        ds = cds(_info.user.License)

        If Not (RedisDb.KeyExists(_info.user.License + ":HSCode") And _info.Redis = 0) Then

            Dim details = (From r In ds.Tables("Relation").Select("field = " & _structure.element.HSCodeDetails)
                           Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On r!value Equals n!object
                           Join t In ds.Tables("LongText").Select("field = " & _structure.Field.desc.text) On r!value Equals t!object
                           Join dx In ds.Tables("Decimal").Select("field = " & _structure.Field.quant.DutyRate) On r!value Equals dx!object
                           Join sx In ds.Tables("Decimal").Select("field = " & _structure.Field.quant.SurtaxRate) On r!value Equals sx!object
                           Join g In ds.Tables("Relation").Select("field = " & _structure.field.Transitor.HSGroup) On r!value Equals g!object
                           Join gn In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On g!value Equals gn!object
                           Join gt In ds.Tables("ShortText").Select("field = " & _structure.Field.desc.description) On g!value Equals gt!object
                           Group By key = r!Object Into c = Group
                           Select key, (From g In c Select New HSCodeDetail With {
                                        .id = g.r!value,
                                        .Name = g.n!value,
                                        .Description = g.t!value,
                                        .DutyRate = g.dx!value,
                                        .SurTaxRate = g.sx!value,
                                        .HSGroup = New HSCodeGroup With {.id = g.g!value, .Name = g.gn!value, .Description = g.gt!value}
                                }).ToList()
                        ).CopyToDataTable


            Dim HSCodes = (From r In ds.Tables("Relation").Select("object = " & _structure.cluster.definition & " And Field = " & _structure.collection.definition.HSCodes)
                           Join n In ds.Tables("ShortText").Select("field = " & _structure.Field.identif.name) On r!value Equals n!object
                           Join a In ds.Tables("Relation").Select("field = " & _structure.Field.identif.Account) On r!value Equals a!object
                           Join an In ds.Tables("ShortText").Select("field = " & _structure.field.identif.stringid) On a!value Equals an!object
                           Join d In ds.Tables("ShortText").Select("Field = " & _structure.Field.desc.description) On r!value Equals d!object
                           Join t In ds.Tables("LongText").Select("field = " & _structure.Field.desc.text) On r!value Equals t!object
                           Group Join Det In details On r!value Equals Det!key Into gd = Group From gdd In gd.DefaultIfEmpty
                           Order By n!value
                           Select o = New HSCode With {
                                        .id = r!value,
                                        .Description = d!value,
                                        .FullDescription = t!value,
                                        .Account = New Account With {.id = a!value, .StringId = an!value},
                                        .Name = n!value,
                                        .Details = If(gdd Is Nothing, Nothing, gdd(1))
                                    }).ToList



            If _info.Redis <> 2 Then
                Dim pp = (From p In HSCodes
                          Select New HashEntry(p.id, System.Text.Json.JsonSerializer.Serialize(p).ToString)).ToArray()
                RedisDb.KeyDelete(_info.user.License + ":HSCode")
                RedisDb.HashSet(_info.user.License + ":HSCode", pp)
            End If
            Return HSCodes
        End If


        If _info.id > 0 Then
            Dim l As New List(Of HSCode)
            Dim e = RedisDb.hashget(_info.user.License + ":HSCode", _info.id)
            If e.hasvalue Then
                Dim _invoice = JsonSerializer.Deserialize(Of HSCode)(e)
                l.Add(_invoice)
                Return l
            End If
        Else
            Dim _invoice As HashEntry() = RedisDb.hashgetall(_info.user.License + ":HSCode")
            Return _invoice.Select(Function(x) JsonSerializer.Deserialize(Of HSCode)(x.Value)).ToList
        End If

        Return Nothing
    End If

    Return Nothing
End Function
End Class
