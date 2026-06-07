Imports Objects
Imports System.IO
Imports System.Drawing
Imports System.Formats.Asn1.AsnWriter
Imports Microsoft.Extensions.Options
Imports System.Security.Cryptography.X509Certificates
Imports System.Security.Cryptography
Imports System.Runtime.Intrinsics
Imports Syncfusion.Pdf

Module PrintModule
    Dim CurrentY As Single
    Dim Path As String

    Function SplitElement(el As XElement)
        If el.Value.Split(",").Length > 1 Then
            Return el.Value.Split(",").ToInt
        Else
            Return el.Value
        End If
    End Function

    Sub GetSize(element As XElement, el As Object)
        Dim elm = element.Element("Size")
        If Not IsNothing(elm) Then
            Dim e = SplitElement(elm)

            If TypeOf e Is Int32() Then

                If e(0) = 0 Then e(0) = el.Size.Width - el.Margins.left - el.Margins.right
                If e(1) = 0 Then e(1) = el.Size.Height - el.Margins.top - el.Margins.bottom

                el.Size = New Drawing.SizeF(e(0), e(1))
            Else
                If e = "A4" Then
                    el.Size = New Drawing.SizeF(210, 297)
                End If
            End If

            Dim _o = element.Element("Offset")
            If Not IsNothing(_o) Then
                Dim offset = SplitElement(_o)
                el.Offset.X = offset(0)
                el.Offset.y = offset(1)
            End If

            GetMargins(element, el)
            el.canvas = New SizeF(el.Size.Width - el.Margins.left - el.offset.x - el.Margins.right, el.Size.height - el.offset.y - el.Margins.top - el.Margins.bottom)

        End If
    End Sub

    Sub GetMargins(element As XElement, el As Object)
        Dim elm = element.Element("Margins")
        If Not IsNothing(elm) Then
            Dim e = SplitElement(elm)
            el.Margins.left = e(0)
            el.Margins.top = e(1)
            el.Margins.right = e(2)
            el.Margins.bottom = e(3)
        End If
    End Sub

    Sub GetLocation(element As XElement, Frame As Object, Page As Object, Optional Artwork As Artwork = Nothing)
        Dim elm = element.Element("Location")

        If Not IsNothing(elm) Then
            Dim e = SplitElement(elm)
            If element.Name.LocalName = "Frame" Then
                If Not TypeOf Frame Is Page Then
                    If Page.Scale <> 1 Then
                        Frame.Location = New Drawing.PointF((e(0) * Page.Scale) + Page.Offset.X, (e(1) * Page.Scale) + Page.Offset.Y)
                    Else
                        GetAlignment(element, Frame, Page)
                        Frame.Location = New Drawing.PointF(Frame.Location.x + e(0) + Page.Offset.X, Frame.Location.y + e(1) + Page.Offset.Y)
                        'Frame.offset = New PointF(Page.margins.left, Page.margins.top)
                    End If
                End If
            Else
                Artwork.Location = New Drawing.PointF((e(0) * Page.Scale) + Frame.Offset.X, (e(1) * Page.Scale) + Frame.Offset.Y)
            End If
        Else
            If element.Name.LocalName = "Frame" Then
                GetAlignment(element, Frame, Page)
            Else
                If Not TypeOf Frame Is Page Then
                    GetAlignment(element, Frame, Page, Artwork)
                    'Artwork.Location = New Drawing.PointF(Frame.location.X, Frame.location.Y)
                Else
                End If
            End If
        End If
    End Sub

    Sub GetAlignment(element As XElement, Frame As Object, Page As Object, Optional Artwork As Artwork = Nothing)

        Dim elm = element.Element("Alignment")
        If Not IsNothing(elm) Then

            Dim e = SplitElement(elm)
            Dim x = 0
            Dim y = 0

            Dim ao = New SizeF
            Dim anc = element.Element("Anchor")
            If Not IsNothing(anc) Then
                Dim ea = SplitElement(anc)
                If ea(0) = 1 Then
                    ao.Width = Frame.size.width / 2
                ElseIf ea(0) = 2 Then
                    ao.Width = Frame.size.width
                End If

                If ea(1) = 1 Then
                    ao.Height = Frame.size.Height / 2
                ElseIf ea(1) = 2 Then
                    ao.Height = Frame.size.Height
                End If

            End If

            GetSize(element, Frame)

            If Frame.size.width = 0 Then
                Frame.Size = New SizeF(Page.canvas.width, Frame.size.height)
            End If

            If Frame.size.height = 0 Then
                Frame.Size = New SizeF(Frame.size.width, Page.canvas.height)
            End If

            If Frame.size.width > Page.canvas.width Then
                Frame.Size = New SizeF(Page.canvas.width, Frame.size.height)
            End If

            If Frame.size.height > Page.canvas.height Then
                Frame.Size = New SizeF(Frame.size.width, Page.canvas.height)
            End If


            If element.Name.LocalName = "Frame" Then

                    If e(0) = 0 Then
                        x = Page.location.x

                        If Frame.size.x = 0 Then
                            Frame.size = Page.canvas 'Page.Size.Width - Page.Margins.left - Page.Margins.right
                        Else

                        End If

                    ElseIf e(0) = 1 Then
                        If TypeOf Page Is Frame Then
                            x = (Page.location.x + Page.size.width / 2) - ao.Width
                        Else
                            x = (Page.canvas.width / 2) - (Frame.size.width / 2)
                        End If

                    ElseIf e(0) = 2 Then
                        If TypeOf Page Is Frame Then
                            x = (Page.location.x + Page.size.width / 2) - ao.Width
                        Else
                            x = Page.Size.Width - Page.Margins.left - Page.Margins.right - Frame.size.width
                        End If

                    End If

                    If e(1) = 0 Then
                        y = Page.location.y

                    ElseIf e(1) = 1 Then
                        If TypeOf Page Is Frame Then
                            y = (Page.location.y + Page.size.height / 2) - ao.Height
                        Else
                            y = (Page.Size.Height / 2) - (Frame.size.height / 2)
                        End If

                    ElseIf e(1) = 2 Then
                        y = Page.Size.Height - Page.Margins.top - Page.Margins.bottom - Frame.size.height
                    End If

                Else
                    If element.Name.LocalName = "Text" Then

                        Artwork.Text = element.Element("Label").Value
                        Artwork.Points = CInt(element.Element("Points").Value)
                        Dim TextSize = Artwork.MeasureString

                        If e(0) = 0 Then
                            x = Frame.location.x + Frame.margins.left
                        ElseIf e(0) = 1 Then
                            x = Frame.location.x + (Frame.Size.Width / 2)
                        ElseIf e(0) = 2 Then
                            x = Frame.location.x + Frame.Size.Width - Frame.margins.right
                        End If

                        If e(1) = 0 Then
                            y = Frame.location.y + Frame.margins.top
                        ElseIf e(1) = 1 Then
                            y = Frame.location.y + (Frame.Size.height / 2)
                        ElseIf e(1) = 2 Then
                            y = Frame.location.y + Frame.Size.height - Frame.margins.bottom
                        End If
                    End If
                End If



                If IsNothing(Artwork) Then
                    Frame.Location = New PointF(x, y)
                Else
                    Artwork.Location = New PointF(x, y)
                End If

            End If
    End Sub

    Sub GetColor(element As XElement, el As Object)
        Dim elm = element.Element("Color")
        If Not IsNothing(elm) Then

            Dim e = SplitElement(elm)

            If Not TypeOf e Is Int32() Then
                el.Color = Color.FromName(e)
            ElseIf e.Length = 3 Then
                el.Color = CmykToRgb(e(0), e(1), e(2))
            ElseIf e.Length = 4 Then
                el.Color = CmykToRgb(e(0), e(1), e(2), e(3))
            End If
        End If
    End Sub
    Sub GetFill(element As XElement, el As Object)
        Dim elm = element.Element("Fill")
        If Not IsNothing(elm) Then

            Dim e = SplitElement(elm)
            If Not TypeOf e Is Int32() Then
                el.Fill = Color.FromName(e)
            ElseIf e.Length = 3 Then
                el.Fill = CmykToRgb(e(0), e(1), e(2))
            ElseIf e.Length = 4 Then
                el.Fill = CmykToRgb(e(0), e(1), e(2), e(3))
            End If
        End If
    End Sub
    Sub GetLineWidth(element As XElement, el As Object)
        Dim elm = element.Element("LineWidth")
        If Not IsNothing(elm) Then
            el.LineWidth = Single.Parse(elm.Value)
        End If
    End Sub

    Function GetArtwork(xel As XElement, Optional Page As Object = Nothing)

        Dim Pages = New List(Of Page)
        Dim Frame = Nothing
        Dim _el, el


        Dim _page = xel.Element("Page")
        If Not IsNothing(_page) Then
            Page = New Page
            Pages.Add(Page)
            GetSize(_page, Page)
            'GetMargins(_page, Page)
            _el = _page
            el = Page
        End If


        Dim _frame = xel.Element("Frame")

        If Not IsNothing(_frame) Then
            Frame = New Frame
            Page.Frames.Add(Frame)
            GetSize(_frame, Frame)
            'GetMargins(_frame, Frame)
            GetLocation(_frame, Frame, Page)
            'GetAlignment(_frame, Frame, Page)
            GetColor(_frame, Frame)
            GetFill(_frame, Frame)
            GetLineWidth(_frame, Frame)
            el = Frame
            _el = _frame
        End If



        Dim _blocks = _el.Element("Blocks")
        If Not IsNothing(_blocks) Then

            For Each bl In _blocks.Elements

                Select Case bl.Name.LocalName
                    Case "Frame"
                        Dim P = New XElement("Parent")
                        P.Add(bl)

                        GetArtwork(P, If(Not IsNothing(xel.Element("Frame")), Frame, Page))

                    Case Else


                        GetElements(bl, el, If(Not IsNothing(xel.Element("Frame")), Frame, Page))
                End Select
            Next
        End If

        Return Pages
    End Function

    Sub ResizeCols(ColumnsSet, Colheader, MyDataView)

        Dim w = Colheader.Width.value
        Dim wc As New Dictionary(Of Integer, Object)
        Dim col = 0

        For Each c In ColumnsSet
            If TypeOf c.value Is Dictionary(Of Integer, Object) Then
                If c.Value.containskey(MyDataView.Width) Then
                    If c.Value(MyDataView.Width) = 0 Then
                        wc.Add(col, c)
                    Else
                        Colheader.Cols(col).Width = Colheader.Width.value * c.Value(MyDataView.Width)
                        w -= Colheader.Cols(col).Width.value
                    End If
                Else
                    w -= Colheader.Cols(col).Width
                End If
                col += 1
            End If
        Next


        If wc.Count > 0 Then w = w / wc.Count
        For Each c In wc.Keys
            Colheader.Cols(c).Width = w
        Next
    End Sub

    'Function ReadArtwork(xel As XElement, Optional Page As Page = Nothing)

    '    Dim Pages = New List(Of Page)

    '    For Each xPage In xel.Elements

    '        Select Case xPage.Name.LocalName
    '            Case "Page", "Frame"

    '                Dim el

    '                If xPage.Name.LocalName = "Page" Then
    '                    Page = New Page
    '                    Pages.Add(Page)
    '                    el = Page
    '                Else

    '                    el = New Frame
    '                    Page.Frames.Add(el)

    '                End If

    '                For Each Element In xPage.Elements


    '                    Select Case Element.Name.LocalName
    '                        Case "Size"

    '                            Dim e = SplitElement(Element)

    '                            If TypeOf e Is Int32() Then 'Element.Value.Split(",").Length > 1 Then

    '                                If e(0) = 0 Then e(0) = Page.Size.Width - Page.Margins.left - Page.Margins.right
    '                                If e(1) = 0 Then e(1) = Page.Size.Height - Page.Margins.top - Page.Margins.bottom

    '                                el.Size = New Drawing.SizeF(e(0), e(1))
    '                            Else
    '                                If e = "A4" Then
    '                                    el.Size = New Drawing.SizeF(210, 297)
    '                                End If
    '                            End If

    '                        Case "Margins"
    '                            Dim e = SplitElement(Element)
    '                            el.Margins = {e(0), e(1), e(2), e(3)}

    '                        Case "Location"

    '                            Dim e = SplitElement(Element)
    '                            If Page.Scale <> 1 Then
    '                                el.Location = New Drawing.PointF((e(0) * Page.Scale) + Page.Offset.X, (e(1) * Page.Scale) + Page.Offset.Y)
    '                            Else
    '                                el.Location = New Drawing.PointF(e(0) + Page.Offset.X, e(1) + Page.Offset.Y)
    '                                el.offset = New PointF(el.Location.x + Page.Offset.X, el.Location.y + Page.Offset.Y)
    '                            End If

    '                        Case "Alignment"
    '                            Dim e = SplitElement(Element)
    '                            Dim x = 0
    '                            Dim y = 0
    '                            If e(0) = 1 Then
    '                                x = ((Page.Size.Width - Page.Margins.left - Page.Margins.right) / 2) - (el.size.width / 2) + Page.Margins.left
    '                            End If

    '                            If e(1) = 1 Then
    '                                y = ((Page.Size.Height - Page.Margins.top - Page.Margins.bottom) / 2) - (el.size.width / 2) + Page.Margins.top
    '                            End If

    '                            el.Location = New PointF(x, y)

    '                        Case "Blocks"

    '                            Dim Artwork = New Artwork
    '                            el.Artworks.Add(Artwork)

    '                            For Each bl In Element.Elements
    '                                Artwork.Block = bl.Name.LocalName

    '                                Select Case bl.Name.LocalName
    '                                    Case "Frame"
    '                                        ReadArtwork(bl.Parent, Page)

    '                                    Case Else
    '                                        GetElements(el, Artwork, bl)
    '                                End Select
    '                            Next

    '                        Case "Color"
    '                            Dim e = SplitElement(Element)
    '                            If Not TypeOf e Is Int32() Then
    '                                el.Color = Color.FromName(e)
    '                            ElseIf e.Length = 3 Then
    '                                el.Color = CmykToRgb(e(0), e(1), e(2))
    '                            ElseIf e.Length = 4 Then
    '                                el.Color = CmykToRgb(e(0), e(1), e(2), e(3))
    '                            End If

    '                        Case "Fill"
    '                            Dim e = SplitElement(Element)
    '                            If Not TypeOf e Is Int32() Then
    '                                el.Fill = Color.FromName(e)
    '                            ElseIf e.Length = 3 Then
    '                                el.Fill = CmykToRgb(e(0), e(1), e(2))
    '                            ElseIf e.Length = 4 Then
    '                                el.Fill = CmykToRgb(e(0), e(1), e(2), e(3))
    '                            End If

    '                    End Select
    '                Next
    '        End Select
    '    Next


    '    Return Pages
    'End Function
    Sub GetElements(bl As XElement, Frame As Object, Page As Object)

        Dim Artwork = New Artwork
        Frame.Artworks.Add(Artwork)
        Artwork.Block = bl.Name.LocalName

        GetLocation(bl, Frame, Page, Artwork)


        For Each el In bl.Elements

            Dim e = Nothing
            If el.Value.Split(",").Length > 1 Then
                e = el.Value.Split(",").ToInt
            Else
                e = el.Value
            End If

            Select Case el.Name.LocalName

                Case "Label"
                    Artwork.Text = e

                Case "Color"
                    If Not TypeOf e Is Int32() Then
                        Artwork.Color = Color.FromName(e)
                    ElseIf e.Length = 3 Then
                        Artwork.Color = CmykToRgb(e(0), e(1), e(2))
                    ElseIf e.Length = 4 Then
                        Artwork.Color = CmykToRgb(e(0), e(1), e(2), e(3))
                    End If

                Case "Font"
                    Artwork.Font = e

                Case "Points"

                    If CInt(e) = 0 Then e = 10 Else e = CSng(e)
                    If HasScale(el) Then
                        Artwork.Points = CSng(e * Page.Scale)
                    Else
                        Artwork.Points = CSng(e)
                    End If

                Case "LineWidth"
                    Artwork.LineWidth = Single.Parse(e(0))

                Case "TextAlign"
                    Artwork.TAlign = New Point(e(0), e(1))

                Case "Alignment"
                    Artwork.BAlign = New Point(e(0), e(1))

            End Select


        Next

    End Sub

    'Sub GetElements(Page As Object, Artwork As Artwork, bl As XElement)


    '    Artwork.Location = New Drawing.PointF(Page.Offset.X, Page.Offset.Y)

    '    For Each el In bl.Elements

    '        Dim e = Nothing
    '        If el.Value.Split(",").Length > 1 Then
    '            e = el.Value.Split(",").ToInt
    '        Else
    '            e = el.Value
    '        End If

    '        Select Case el.Name.LocalName

    '            Case "Label"
    '                Artwork.Text = e

    '            Case "Location"

    '                If Page.Scale <> 1 Then
    '                    Artwork.Location = New Drawing.PointF((Artwork.Location.X + e(0)) * Page.Scale, ((Artwork.Location.Y + e(1)) * Page.Scale))
    '                Else
    '                    Artwork.Location = New Drawing.PointF(Artwork.Location.X + e(0), Artwork.Location.Y + e(1))
    '                End If

    '            Case "BoxAlign"
    '                Dim align = {0, 0}
    '                If Not IsNothing(bl.Element("BoxAlign")) Then
    '                    align = bl.Element("BoxAlign").Value.Split(",").ToInt
    '                    Artwork.Location = New PointF(If(align(0) = 1, (Page.size.width / 2) + Artwork.Location.X, Artwork.Location.X), If(align(1) = 1, (Page.size.height / 2) + Artwork.Location.Y, Artwork.Location.Y))
    '                End If

    '            Case "Color"
    '                If Not TypeOf e Is Int32() Then
    '                    Artwork.Color = Color.FromName(e)
    '                ElseIf e.Length = 3 Then
    '                    Artwork.Color = CmykToRgb(e(0), e(1), e(2))
    '                ElseIf e.Length = 4 Then
    '                    Artwork.Color = CmykToRgb(e(0), e(1), e(2), e(3))
    '                End If

    '            Case "Font"
    '                Artwork.Font = e

    '            Case "Points"

    '                If CInt(e) = 0 Then e = 10 Else e = CSng(e)
    '                If HasScale(el) Then
    '                    Artwork.Points = CSng(e * Page.Scale)
    '                Else
    '                    Artwork.Points = CSng(e)
    '                End If

    '            Case "TextAlign"
    '                Artwork.TAlign = New Point(e(0), e(1))

    '            Case "BoxAlign"
    '                Artwork.BAlign = New Point(e(0), e(1))

    '            Case "LineWidth"
    '                Artwork.LineWidth = Single.Parse(e(0))

    '            Case "Alignment"
    '                Artwork.HAlign = CInt(e(0))
    '                Artwork.VAlign = CInt(e(1))

    '            Case "Size"
    '                If e(0) = 0 Then e(0) = Page.Size.width - Page.margins(0) - Page.margins(2)
    '                If e(1) = 0 Then e(1) = Page.Size.height - Page.margins(1) - Page.margins(3)
    '                Artwork.Size = New Drawing.SizeF(e(0), e(1))

    '        End Select
    '    Next

    'End Sub



    Function AdjustLocation(r As Artwork, Margins As Array)
        Dim Xl As Integer = r.Location.X
        Dim Yl As Integer = r.Location.Y


        If Not IsNothing(Margins) Then
            If r.Size.Width = 0 Then
                r.Size = New SizeF(r.Size.Width - CSng(Margins(0)) - CSng(Margins(2)), r.Size.Height)
            End If

            Xl = Xl + CSng(Margins(0))
            Yl = Yl + CSng(Margins(1))

        End If

        Select Case r.BAlign.X
            Case 1
                Xl = Xl - (r.Size.Width / 2)
            Case 2
                Xl = Xl - r.Size.Width
        End Select

        Select Case r.BAlign.Y
            Case 1
                Yl = Yl - (r.Size.Height / 2)
            Case 2
                Yl = Yl - r.Size.Height
        End Select

        Return New PointF(Xl, Yl)
    End Function
    'Sub FixLocation(doc As C1PrintDocument, _object As Object, r As Primary.Artwork)

    '    If r.Location.X < 0 Then
    '        _object.X = Math.Abs(r.Location.X)
    '    Else
    '        _object.X = doc.PageLayout.PageSettings.LeftMargin.Value + r.Location.X
    '    End If

    '    If r.LocationContinue Then
    '        _object.Y = r.Location.Y + CurrentY
    '    Else
    '        If r.Location.Y < 0 Then
    '            _object.Y = Math.Abs(r.Location.Y)
    '        Else
    '            _object.Y = doc.PageLayout.PageSettings.TopMargin.Value + r.Location.Y
    '        End If
    '    End If
    'End Sub

    'Function GetProportional(Size As SizeF, _object As Object)
    '    Dim ri = New RectangleF(New PointF(0, 0), _object.GetBounds(GraphicsUnit.Pixel).Size)

    '    Dim pratio = _object.Width / _object.Height
    '    Dim rratio = Size.Width / Size.Height

    '    If pratio <> rratio Then
    '        Return New SizeF(Size.Width, Size.Width / pratio)
    '    End If

    '    Return Size
    'End Function
    'Function GetField(_object As Object, Field As String)
    '    '  If Not IsNothing(xdoc.FirstChild("Data")) Then
    '    Dim fld = Field.Split("."c)
    '    Dim item = _objects.GetData(_object, fld)
    '    If IsNothing(item) Then
    '        If Field.Contains("Email") Then
    '            fld = "Contract.Department.Address.Email".Split("."c)
    '            item = _objects.GetData(_object, fld)
    '        End If
    '    End If
    '    If IsNothing(item) Then
    '        If Field.Contains("Email") Then
    '            fld = "Company.Email".Split("."c)
    '            item = _objects.GetData(_object, fld)
    '        End If
    '    End If
    '    Return item
    '    'End If
    '    'Return Nothing
    'End Function

    'Sub TableFromXML(_object As Object, doc As C1PrintDocument, r As Primary.Artwork)
    '    Dim Table As New RenderTable()

    '    For Each c In r.Columns
    '        If c.Value.containskey("Width") Then
    '            Table.Cols(c.Key).Width = CInt(c.Value("Width"))
    '        End If

    '        If r.Border = "All" Then
    '            Table.Style.GridLines.All = New LineDef(".10pt", Color.Black)
    '            Table.Style.GridLines.Top = LineDef.Default
    '            Table.Style.GridLines.Bottom = LineDef.Default
    '            Table.Style.GridLines.Left = LineDef.Default
    '            Table.Style.GridLines.Right = LineDef.Default
    '            Table.Width = CInt(c.Value("Width"))
    '        End If

    '        If c.Value.containskey("Border") Then
    '            Table.Cols(c.Key).Style.GridLines.All = New LineDef(".10pt", Color.Black)
    '            Table.Cols(c.Key).Style.GridLines.Top = LineDef.Default
    '            Table.Cols(c.Key).Style.GridLines.Bottom = LineDef.Default
    '            Table.Cols(c.Key).Style.GridLines.Left = LineDef.Default
    '            Table.Cols(c.Key).Style.GridLines.Right = LineDef.Default
    '            Table.Cols(c.Key).Width = CInt(c.Value("Width"))
    '        End If

    '        If c.Value.containskey("Points") Then
    '            Table.Cols(c.Key).Style.Font = New Font(r.Font, c.Value("Points"))
    '        Else
    '            Table.Cols(c.Key).Style.Font = New Font(r.Font, 8)
    '        End If
    '    Next


    '    Table.Style.Font = New Font(r.Font, r.Points)

    '    Table.CellStyle.Padding.All = 1

    '    Table.X = doc.PageLayout.PageSettings.LeftMargin.Value + r.Location.X
    '    Table.Y = doc.PageLayout.PageSettings.TopMargin.Value + r.Location.Y


    '    If r.Size.Width > 0 Then
    '        Table.Width = r.Size.Width
    '    Else
    '        If r.Width > 0 Then
    '            Table.Width = r.Width
    '        Else
    '            Table.Width = doc.PageLayout.PageSettings.Width.Value - doc.PageLayout.PageSettings.LeftMargin.Value - doc.PageLayout.PageSettings.RightMargin.Value
    '        End If
    '    End If
    '    If r.Size.Height > 0 Then
    '        Table.Height = r.Size.Height
    '    Else
    '        'Table.Height = 7
    '    End If


    '    For Each rr In r.Rows.Values
    '        Dim p = rr("Position").split(","c)

    '        Table.Rows(p(0)).Height = r.Height
    '        Table.Rows(p(0)).Style.TextAlignVert = r.VAlign
    '        Table.Cells(CInt(p(0)), CInt(p(1))).Style.Font = Table.Style.Font

    '        If rr.containskey("Points") Then
    '            Table.Cells(CInt(p(0)), CInt(p(1))).Style.Font = New System.Drawing.Font("Arial", rr("Points"))
    '        End If

    '        If rr.containskey("HorizontalAlignment") Then
    '            Table.Cells(CInt(p(0)), CInt(p(1))).Style.TextAlignHorz = CInt(rr("HorizontalAlignment"))
    '        End If

    '        If rr.containskey("Field") Then
    '            Dim mField = If(Not IsNothing(_object), GetField(_object, rr("Field")), 0)

    '            If rr.containskey("DataType") Then
    '                If rr("DataType") = "Decimal" Then
    '                    Table.Cells(CInt(p(0)), CInt(p(1))).Style.TextAlignHorz = AlignHorzEnum.Right
    '                    Table.Cells(CInt(p(0)), CInt(p(1))).Text = Format(mField, _settings.Formats.Decimals)
    '                End If

    '            Else
    '                Table.Cells(CInt(p(0)), CInt(p(1))).Text = mField
    '            End If

    '        ElseIf rr.containskey("Formula") Then
    '            Table.Cells(CInt(p(0)), CInt(p(1))).Style.TextAlignHorz = AlignHorzEnum.Right
    '            Table.Cells(CInt(p(0)), CInt(p(1))).Text = Format(rr("Formula"), _settings.Formats.Decimals)

    '        ElseIf rr.containskey("Text") Then
    '            Table.Cells(CInt(p(0)), CInt(p(1))).Text = rr("Text")
    '        End If

    '        If rr.containskey("Border") Then
    '            If rr("Border") = "All" Then
    '                Table.Rows(p(0)).Style.GridLines.All = New LineDef(".10pt", Color.Black)
    '                Table.Style.Borders.All = LineDef.Default
    '            ElseIf rr("Border") = "Bottom" Then
    '                Table.Rows(p(0)).Style.GridLines.Bottom = New LineDef(".10pt", Color.Black)
    '            End If
    '        End If
    '    Next

    '    doc.Body.Children.Add(Table)
    '    doc.Reflow()

    'End Sub
    'Private Function FontLengthInPixels(inputString As String, FontStyle As Font) As Integer

    '    ' Pick a large, arbitrary number for the width (500) in my case
    '    Dim bmap As New Bitmap(500, 100)
    '    Dim g As Graphics = Graphics.FromImage(bmap)
    '    g.FillRectangle(Brushes.Black, bmap.GetBounds(GraphicsUnit.Pixel))
    '    g.DrawString(inputString, FontStyle, Brushes.White, New Point(0, 0))


    '    ' Scan backwards to forwards, since we know the first pixel location is 0,0; we need to find the LAST and subtract
    '    ' the bitmap width from it to find the width.
    '    For x = -(bmap.Width - 1) To -1

    '        ' Scan from the 5th pixel to the 10th, we'll find something within that range!
    '        For y = 5 To 10

    '            Dim col As Color = bmap.GetPixel(Math.Abs(x), y)

    '            ' Look for white (ignore alpha)
    '            If col.R = 255 And col.G = 255 And col.B = 255 Then
    '                Return Math.Abs(x) ' We got it!
    '            End If
    '        Next
    '    Next

    '    ' Lets do this approx
    '    Return 0
    'End Function
    Function QrCodeInvoice(_object As Object)

        'Dim pInvoice As New pInvoice

        'pInvoice.Supplier.Name = User.Firm.Name
        'pInvoice.Supplier.Tin = User.Firm.Tin

        'pInvoice.Customer.Name = _object.Customer.Name
        'pInvoice.Customer.Tin = _object.Customer.Tin

        'pInvoice.Invoice.FSNumber = _object.Name
        'pInvoice.Invoice.Attachment = _object.Name
        'pInvoice.Invoice.Date = _object.Date
        'pInvoice.Invoice.Type = "Cash"
        'pInvoice.Invoice.Amount = _object.Amount
        'pInvoice.Invoice.Vat = _object.Vat

        'For Each r In _object.Details
        '    Dim i = New pInvoice.Detail
        '    i.Description = r.Description
        '    i.Price = r.Price
        '    i.Quantity = r.Quantity
        '    pInvoice.Invoice.Details.Add(i)
        'Next

        'Try
        '    Dim Text As String = Newtonsoft.Json.JsonConvert.SerializeObject(pInvoice, Newtonsoft.Json.Formatting.Indented)

        '    Dim qrGenerator As QRCodeGenerator = New QRCodeGenerator
        '    Dim qrCodeData As QRCodeData = qrGenerator.CreateQrCode(Text, QRCodeGenerator.ECCLevel.Q)
        '    Dim qrCode As QRCode = New QRCode(qrCodeData)
        '    Dim qrCodeImage As Bitmap = qrCode.GetGraphic(20)

        '    Return qrCodeImage
        'Catch ex As Exception
        '    Return Nothing
        'End Try

        Return Nothing
    End Function

    Function GetArtWork(_object As Object, Field As String)
        Select Case Field
            Case "Invoice"
                If Not IsNothing(_object) Then
                    Return QrCodeInvoice(_object)
                End If
            Case Else
                Return Nothing 'ToImage(_settings.Visuals.Logo(Field.ToLower)(MyField.Jpg))
        End Select
        Return Nothing
    End Function

    Function GetFile(member As XElement, element As Artwork, filename As String)
        If File.Exists(Path + filename) Then
            Select Case member.Name
                Case "Image"
                    'element.Image = Image.FromFile(Path + filename)
                Case "MetaFile"
                    'element.MetaFile = Metafile.FromFile(Path + filename)
                Case "Text"
                    element.Text = File.ReadAllText(Path + filename)
                Case "Rtf"
                    element.Text = File.ReadAllText(Path + filename)
            End Select
        Else
            MsgBox("File " + filename + " does not exist!")
        End If
        Return element
    End Function

    Function HasScale(member)
        If Not IsNothing(member.Element("Scale")) Then
            If member.Element("Scale").Value Then
                Return True
            End If
            Return False
        End If
        Return False
    End Function
End Module
