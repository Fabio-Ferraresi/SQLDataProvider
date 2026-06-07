Imports System.IO
Imports System.Runtime.CompilerServices
Imports FxResources.System
Imports Objects
Imports Syncfusion.Drawing

Module _conversion
    '-----------------------------------------------------------------------------------------numeric
    <Extension>
    Function Tomm(_object As Object)
        If TypeOf _object Is SizeF Then
            Dim Size As SizeF = _object
            Return New SizeF(Size.Width.Tomm, Size.Height.Tomm)

        ElseIf TypeOf _object Is PointF Then
            Dim Point As PointF = _object
            Return New PointF(Point.X.Tomm, Point.Y.Tomm)

        ElseIf TypeOf _object Is RectangleF Then
            Dim Rectangle As RectangleF = _object
            Return New RectangleF(Rectangle.X.Tomm, Rectangle.Y.Tomm, Rectangle.Width.Tomm, Rectangle.Height.Tomm)

        ElseIf TypeOf _object Is Int32 Or TypeOf _object Is Single Then
            Return _object / 2.83465
        End If
        Return Nothing
    End Function


    <Extension>
    Function ToInt(_object As Object)
        If _object.length = 1 AndAlso Not IsNumeric(_object) Then Return _object(0)

        Dim a As New List(Of Integer)
        If TypeOf _object Is String() Then
            For Each n In _object
                a.Add(CInt(n))
            Next
        End If
        Return a.ToArray
    End Function
    <Extension>
    Function ToPoints(_object As Object)
        If TypeOf _object Is SizeF Then
            Dim Size As SizeF = _object
            Return New SizeF(Size.Width.ToPoints, Size.Height.ToPoints)

        ElseIf TypeOf _object Is Drawing.PointF Then
            Dim Point As PointF = _object
            Return New PointF(Point.X.ToPoints, Point.Y.ToPoints)

        ElseIf TypeOf _object Is RectangleF Then
            Dim Rectangle As RectangleF = _object
            Return New RectangleF(Rectangle.X.ToPoints, Rectangle.Y.ToPoints, Rectangle.Width.ToPoints, Rectangle.Height.ToPoints)
        Else

            Return CInt(_object) * 2.83465
        End If
        Return Nothing
    End Function
    <Extension>
    Function ToPoints(_object As Integer)
        Return CInt(_object) * 2.83465
    End Function

    '--------------------------------------------------------------------------------------------images
    <Extension>
    Public Function ToImage(ByVal byteArrayIn As Byte()) As Image
        If Not IsNothing(byteArrayIn) Then
            Using ms = New MemoryStream(byteArrayIn)
                ms.Position = 0
                Return Image.FromStream(ms)
            End Using
        End If
        Return Nothing
    End Function
    <Extension>
    Public Function StreamToByteArray(_file As FileStream) As Byte()
        Try
            Dim bytes As Byte() = New Byte(_file.Length - 1) {}
            Using ms As MemoryStream = New MemoryStream()
                _file.Read(bytes, 0, CInt(_file.Length))
                ms.Write(bytes, 0, CInt(_file.Length))
            End Using

            Return bytes

        Catch ex As Exception

        End Try
        Return Nothing

    End Function

    '--------------------------------------------------------------------------------------------colors
    Function CmykToRgb(clr As String) As RGB
        Dim cyan As Double
        Dim magenta As Double
        Dim yellow As Double
        Dim black As Double

        Dim cl = clr.Split(",")
        cyan = CDbl(cl(0)) / 100
        magenta = CDbl(cl(1)) / 100
        yellow = CDbl(cl(2)) / 100
        black = CDbl(cl(3)) / 100

        Dim c As RGB
        c.R = Convert.ToByte((1 - Math.Min(1, cyan * (1 - black) + black)) * 255)
        c.G = Convert.ToByte((1 - Math.Min(1, magenta * (1 - black) + black)) * 255)
        c.B = Convert.ToByte((1 - Math.Min(1, yellow * (1 - black) + black)) * 255)

        Return c 'Color.FromArgb(c.R, c.G, c.B)
    End Function

    Structure RGB
        Dim R As Double
        Dim G As Double
        Dim B As Double
    End Structure
    Function CmykToRgb(ByVal red As Double, ByVal green As Double, ByVal blue As Double) As System.Drawing.Color
        Return System.Drawing.Color.FromArgb(red, green, blue)
    End Function
    Function CmykToRgb(ByVal cyan As Double, ByVal magenta As Double, ByVal yellow As Double, ByVal black As Double) As System.Drawing.Color
        cyan = cyan / 100
        magenta = magenta / 100
        yellow = yellow / 100
        black = black / 100

        Dim red As Byte = Convert.ToByte((1 - Math.Min(1, cyan * (1 - black) + black)) * 255)
        Dim green As Byte = Convert.ToByte((1 - Math.Min(1, magenta * (1 - black) + black)) * 255)
        Dim blue As Byte = Convert.ToByte((1 - Math.Min(1, yellow * (1 - black) + black)) * 255)
        Return System.Drawing.Color.FromArgb(red, green, blue)
    End Function



    Function RgbToCmyk(ByVal red As Byte, ByVal green As Byte, ByVal blue As Byte) As Double()
        Dim black As Double = Math.Min(1.0 - red / 255.0, Math.Min(1.0 - green / 255.0, 1.0 - blue / 255.0))
        Dim cyan As Double = (1.0 - (red / 255.0) - black) / (1.0 - black)
        Dim magenta As Double = (1.0 - (green / 255.0) - black) / (1.0 - black)
        Dim yellow As Double = (1.0 - (blue / 255.0) - black) / (1.0 - black)
        Return {cyan, magenta, yellow, black}
    End Function
End Module
