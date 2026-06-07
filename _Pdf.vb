Imports System.IO
Imports Syncfusion.Pdf.Parsing
Imports System.Drawing
Imports Objects
Imports LinqToDB.Reflection.Methods.LinqToDB.Insert
Imports Syncfusion.Pdf
Imports Newtonsoft.Json.Linq



Public Class _pdf
    Shared Function GetDocumentImage(_info As ImageSetDto)

        If IsNothing(_info.user) Then
            _info.user = User

        End If

        Dim doc

        Select Case _info.collection
            'Case "xmlguid"
            '    doc = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.binder & " and field=" & _structure.collection.binder.xmlref)
            '           Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.filetype.file) On r!value Equals n!object
            '           Select r!value).SingleOrDefault
            Case "cv"
                doc = (From r In ds.Tables("ShortText").Select("field=" & _structure.field.filetype.file & " and value='" & _info.guid & "'")
                       Select r!object).SingleOrDefault
            Case "id"

                doc = (From r In ds.Tables("Relation").Select("object=" & _info.id & " and field=" & _structure.field.personal.document)
                       Join u In ds.Tables("ShortText").Select("field=" & _structure.field.filetype.file & " and value='" & _info.guid & "'") On r!value Equals u!object
                       Select r!value).SingleOrDefault()



        End Select

        If Not IsNothing(doc) Then

            Dim qtxt As String
            qtxt = "select value from Binary where object=" + doc.ToString + " and field=" + _info.filetype.ToString

            Dim result = ReadData(qtxt, _info.user)

            If Not IsNothing(result) Then Return Convert.ToBase64String(DirectCast(result, Byte()))
        End If

        Return Nothing
    End Function
    Shared Function SetDocumentImage(_info As ImageSetDto)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then



            Dim svs = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}

            Select Case _info.collection
                Case "id"

                    Dim _xml = (From r In ds.Tables("xml").Select("object=" & _info.id & " and field=" & _structure.field.identif.Contacts)
                                Select r!value).SingleOrDefault

                    Dim xdoc = XDocument.Parse(_xml)

                    Dim e = xdoc.Element("Profile").Element("Documents").Elements.Where(Function(x) x.Attribute("id").Value = _info.xid).SingleOrDefault

                    Dim _id = (From r In ds.Tables("ShortText").Select("field=" & _structure.field.filetype.file & " and value='" & _info.guid & "'")
                               Select r!object).SingleOrDefault

                    If IsNothing(_id) Then
                        _id = _data.Insert.iNewObject(_info.user)
                        svs.items.Add(New SetDataItem With {.[Object] = _info.id, .Field = _structure.field.personal.document, .Value = _id, .Unique = False})
                        svs.items.Add(New SetDataItem With {.[Object] = _id, .Field = _structure.field.filetype.file, .Value = _info.guid})
                    End If

                    svs.items.Add(New SetDataItem With {.[Object] = _id, .Field = _info.filetype, .BValue = Convert.FromBase64String(_info.data)})

                    If IsNothing(e.Attribute("guid")) Then
                        e.Add(New XAttribute("guid", _info.guid))
                        svs.items.Add(New SetDataItem With {.Object = _info.id, .Field = _structure.field.identif.Contacts, .Value = xdoc.ToString})
                    End If

                    '_data.SaveMany(svs)


                Case "cv"
                    svs.items.Add(New SetDataItem With {.[Object] = _info.id, .Field = _structure.field.filetype.file, .Value = _info.guid})
                    svs.items.Add(New SetDataItem With {.[Object] = _info.id, .Field = _info.filetype, .BValue = Convert.FromBase64String(_info.data)})

            End Select



            _data.SaveMany(svs)

            Return New KeyValue With {.id = _info.id, .Value = _info.guid}
        End If
        Return Nothing
    End Function


    Shared Function GetPdf()

        Dim xdoc = XDocument.Load("D:/Rep.xml")

        Dim Art = GetArtwork(xdoc.Elements.First) 'ReadArtwork(xdoc.Elements.First)

        DrawArtwork(Art, Nothing)
        Try

            'Dim document As PdfDocument = New PdfDocument()
            'Dim page As PdfPage = document.Pages.Add()
            'Dim g As PdfGraphics = page.Graphics
            'Dim brush As PdfBrush = New PdfSolidBrush(New PdfColor(0, 0, 0))
            'Dim font As PdfFont = New PdfStandardFont(PdfFontFamily.Helvetica, 36)
            '        g.DrawString("Hello world!", font, brush, New PointF(20, 20))
            '        Dim ms As MemoryStream = New MemoryStream()
            '        document.Save(ms)
            '        ms.Position = 0


            '        Dim File As FileStream = New FileStream("d:\\file.pdf", FileMode.Create, FileAccess.Write)
            '        ms.WriteTo(File)
            '        File.Close()

            '        Return ms

        Catch ex As Exception
            WriteLine(ex.Message)
        End Try

        Return Nothing
    End Function


End Class

