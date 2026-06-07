Imports Objects
Imports SkiaSharp
Imports SkiaSharp.QrCode
Imports SkiaSharp.QrCode.Image
Imports Syncfusion.Drawing
Imports Syncfusion.Pdf
Imports Syncfusion.Pdf.Graphics

Imports System.IO
Imports System.Reflection.Emit
Imports System.Reflection.Metadata

Public Class _qrcode





    Shared Function CreateQr(content As String)

        Dim generator = New QRCodeGenerator()
        Dim qr = generator.CreateQrCode(content, ECCLevel.L)

        Dim info = New SKImageInfo(90, 90)
        Dim surface = SKSurface.Create(info)
        Dim canvas = surface.Canvas
        canvas.Render(qr, info.Width, info.Height)
        Dim Image = surface.Snapshot()

        'Dim data = 

        'Document.Save(ms)
        'ms.Position = 0
        'Dim File As FileStream = New FileStream("d:\\qrfile.png", FileMode.Create, FileAccess.Write)
        'ms.WriteTo(File)
        'File.Close()

        'Dim stream = File.OpenWrite("d:\\qrfile.png")
        'data.SaveTo(stream)

        Return Image.Encode(SKEncodedImageFormat.Png, 100)


    End Function
    Shared Function DrawQrCode(cStart As Integer, cEnd As Integer)

        Dim ms As MemoryStream = New MemoryStream()
        Dim Document As PdfDocument = New PdfDocument()
        Dim PdfPage As PdfPage
        Dim g As PdfGraphics

        PdfPage = Document.Pages.Add()
        g = PdfPage.Graphics

        Dim pen = New PdfPen(New PdfSolidBrush(New PdfColor(Color.FromName("Grey"))), 0.1)
        Dim brush = Nothing


        Dim x = 0
        Dim Y = 0

        For n = cStart To cEnd

            Dim Stream As Stream = CreateQr(n).AsStream()
            Dim img = PdfImage.FromStream(Stream)

            If x > PdfPage.Size.Width Then
                x = 0
                Y = Y + (img.Height * 0.75) + 2.ToPoints

            End If

            If Y + (img.Height * 0.75) > PdfPage.Size.Height - (img.Height * 0.75) Then
                PdfPage = Document.Pages.Add()
                g = PdfPage.Graphics
                x = 0
                Y = 0
            End If

            g.DrawImage(img, New Point(x, Y))

            x = x + (img.Width * 0.75) + 2.ToPoints

        Next

        Document.Save(ms)
        ms.Position = 0

        Dim File As FileStream = New FileStream("d:\\qrfile.pdf", FileMode.Create, FileAccess.Write)
        ms.WriteTo(File)
        File.Close()


        Return Document
    End Function

End Class
