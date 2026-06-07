Imports System.IO
Imports System.Collections
Imports System.Runtime.Serialization.Formatters.Binary
Imports System.Runtime.Serialization
Imports System.Data.SqlClient

Public Class _bitmap

    Shared Function ReadBitMap()
        Try
            Dim dc As New Object
            Dim cn As New SqlConnection("Data Source=FOXSERVER\APAYROLL; Initial Catalog=tran_Aruti_Jan2022_Dec2022; Integrated Security=True")
            Dim qtxt As String = "select filename,file_data from hrdocuments_tran"
            cn.Open()
            dc = New System.Data.SqlClient.SqlCommand(qtxt, cn)
            Dim dr = dc.ExecuteReader

            If dr.HasRows Then
                Dim data = New List(Of String)
                For Each d In dr
                    'd(1).Read()
                    Dim memory As New MemoryStream()
                    data.Add(d(0))
                    If Not IsDBNull(d(1)) Then
                        If Not File.Exists("D:/ArutiFiles/" + d(0)) Then
                            Dim ms As New MemoryStream(DirectCast(d(1), Byte()))
                            Dim fs As New FileStream("D:/ArutiFiles/" + d(0), FileMode.Create)
                            ms.CopyTo(fs)
                        End If
                    End If
                Next
                Return data
                'how to code to Retrieving Data and open file ????
                cn.Close()
                Return Nothing
            End If
        Catch ex As Exception

        End Try
        Return Nothing
    End Function

End Class

