
Imports System.Data
Imports System.Drawing.Printing
Imports System.IO
Imports System.Runtime.Intrinsics
Imports Objects
Imports Syncfusion.Drawing
Imports Syncfusion.Pdf
Imports Syncfusion.Pdf.ColorSpace
Imports Syncfusion.Pdf.Graphics
Imports Syncfusion.Pdf.Grid

Module PrintProcess
    Function DrawArtwork(Pages As List(Of Page), _object As Object)

        Dim ms As MemoryStream = New MemoryStream()
        Dim Document As PdfDocument = New PdfDocument()
        Dim PdfPage As PdfPage
        Dim g As PdfGraphics

        For Each Page In Pages

            Document.PageSettings.Size = New SizeF(Page.Size.Width, Page.Size.Height).ToPoints
            Document.PageSettings.Margins.Left = CInt(Page.Margins.left).ToPoints
            Document.PageSettings.Margins.Top = CInt(Page.Margins.top).ToPoints
            Document.PageSettings.Margins.Right = CInt(Page.Margins.right).ToPoints
            Document.PageSettings.Margins.Bottom = CInt(Page.Margins.bottom).ToPoints

            PdfPage = Document.Pages.Add()
            g = PdfPage.Graphics

            Dim pen = New PdfPen(New PdfSolidBrush(New PdfColor(Color.FromName("Grey"))), 0.1)
            Dim brush = Nothing

            g.DrawRectangle(pen, brush, New RectangleF(New PointF(0, 0), New SizeF(Page.Size.Width - Page.Margins.left - Page.Margins.right, Page.Size.Height - Page.Margins.top - Page.Margins.bottom).ToPoints))


            For Each Frame In Page.Frames

                DoFrame(Frame, g)

                'pen = New PdfPen(New PdfSolidBrush(New PdfColor(Frame.Color.R, Frame.Color.G, Frame.Color.B)), Frame.LineWidth)

                'brush = New PdfSolidBrush(New PdfColor(Color.FromArgb(0, Frame.Fill.R, Frame.Fill.G, Frame.Fill.B)))

                'g.DrawRectangle(pen, brush, New RectangleF(New PointF(Frame.Location.X.ToPoints, Frame.Location.Y.ToPoints), New SizeF(Frame.Size.Width, Frame.Size.Height).ToPoints))

                'DoBlock(Frame, g)

            Next
            DoBlock(Page, g)

            DoGrid(Document)


            Document.Save(ms)
            ms.Position = 0

            Dim File As FileStream = New FileStream("d:\\file.pdf", FileMode.Create, FileAccess.Write)
            ms.WriteTo(File)
            File.Close()

        Next
        Return ms

        Return Document
    End Function

    Sub DoGrid(Document As PdfDocument)
        Dim PdfGrid As New PdfGrid()


        'Dim info As New PersonDto
        'info.PersonInfo = 127
        'Dim dataTable = _person.AsDataTable(info)

        Dim info As New CorrespondenceGetDto
        'info.Collection = 3303
        'info.info = 0
        info.Redis = 2
        Dim dataTable = _correspondence.AsDataTable(info)

        If Not IsNothing(dataTable) Then

            Dim page As PdfPage = Document.Pages.Add()

        PdfGrid.DataSource = dataTable
        PdfGrid.AllowRowBreakAcrossPages = True
        Dim rowCollection As PdfGridRowCollection = PdfGrid.Rows
        rowCollection(0).Cells(0).Value = "Row Collection Sample"
        PdfGrid.Draw(page, New PointF(0, 10))
        End If


    End Sub
    Sub DoFrame(Frame As Frame, g As PdfGraphics)


        For Each f In Frame.Frames
            DoFrame(f, g)
        Next


        Dim Pen = New PdfPen(New PdfSolidBrush(New PdfColor(Frame.Color.R, Frame.Color.G, Frame.Color.B)), Frame.LineWidth)

        Dim Brush = New PdfSolidBrush(New PdfColor(Color.FromArgb(0, Frame.Fill.R, Frame.Fill.G, Frame.Fill.B)))

        g.DrawRectangle(Pen, Brush, New RectangleF(New PointF(Frame.Location.X.ToPoints, Frame.Location.Y.ToPoints), New SizeF(Frame.Size.Width, Frame.Size.Height).ToPoints))

        DoBlock(Frame, g)


    End Sub
    Sub DoBlock(Page As Object, g As PdfGraphics)
        For Each Artwork In Page.Artworks

            Select Case Artwork.Block


                Case "Text"
                    DoText(Page, Artwork, g)
            End Select


        Next
    End Sub

    Sub DoText(Page As Object, Art As Artwork, g As PdfGraphics)
        If Not (Art.Text = String.Empty) Then

            Dim brush = New PdfSolidBrush(New PdfColor(Art.Color.R, Art.Color.G, Art.Color.B))
            Dim Font = New PdfStandardFont(PdfFontFamily.Helvetica, Art.Points)
            Dim TxSize As SizeF = Font.MeasureString(Art.Text)

            Dim format As New PdfStringFormat()
            format.Alignment = Art.TAlign.X
            format.LineAlignment = Art.TAlign.Y
            format.EnableBaseline = True

            Dim TXLocation = New PointF(Art.Location.X.ToPoints, Art.Location.Y.ToPoints)
            Dim TxRectangle = New RectangleF(TXLocation, TxSize)


            'g.DrawRectangle(New PdfPen(brush, 0.8), TxRectangle)
            g.DrawEllipse(New PdfPen(brush, 0.8), New RectangleF(TXLocation, New SizeF(1, 1).ToPoints))

            g.DrawString(Art.Text, Font, brush, TXLocation, format)
        End If
    End Sub

    Public Function FontExists(ByVal fontFamilyName As String) As Boolean
        Dim result As Boolean

        Try

            Using family As Drawing.FontFamily = New Drawing.FontFamily(fontFamilyName)
                result = True
            End Using

        Catch __unusedArgumentException1__ As ArgumentException
            result = False
        End Try

        Return result
    End Function
End Module
