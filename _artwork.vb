Imports System.Data
Imports Objects
Public Class _artwork

    Shared Function GetArtwork(id As String) As Artwork

        Return New Artwork With {.Image = ReadData("SELECT file_stream FROM GraphicDesign where stream_id='" & id & "'", User)}
    End Function
End Class
