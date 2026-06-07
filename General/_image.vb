Imports System.Drawing
Imports System.IO
Imports System.Net
Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports Google.Apis.Auth.OAuth2
Imports Google.Apis.Drive.v3
Imports Google.Apis.Services
Imports LinqToDB
Imports Objects
Imports ServiceStack
Imports Syncfusion.Pdf.Lists

Module _Image
    <Extension>
    Function Upload(info As SaveDto, _user As User) As String

        If IsNothing(_user) Then
            _user = User
        End If

        If Not IsNothing(_user.License) Then
            ds = cds(_user.License)

            Try
                Dim svs As New List(Of SaveDto)
                Dim _file As New System.IO.FileInfo(info.Value)
                Dim filestream = New FileStream(_file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read)
                svs.Add(New SaveDto With {.Object = info.Object, .Field = info.Field, .BValue = filestream.StreamToByteArray, .Unique = True})

                _data.Save(svs, _user)
            Catch ex As Exception

            End Try

        End If
        Return Nothing

    End Function

    <Extension>
    Sub [Set](info As SetData)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then


            'Dim svs As New SetDataItem
            'If Not IsNothing(info.items.First.Value) Then
            '    Dim img = System.Convert.FromBase64String(info.items.First.Value)
            '    svs = New SetDataItem With {.Object = info.items.First.Object, .Field = info.items.First.Field, .BValue = img}
            'Else
            '    Dim img As Byte() = Encoding.ASCII.GetBytes(info.items.First.Value.ToString)
            '    svs = New SetDataItem With {.Object = info.items.First.Object, .Field = info.items.First.Field, .BValue = img}
            'End If

            _data.SaveMany(info)
        End If

    End Sub

    <Extension>
    Function [Get](info As SetData, Optional bmap As Boolean = False)

        If IsNothing(info.user) Then
            info.user = User
        End If


        If Not IsNothing(info.user.License) Then


            ds = cds(info.user.License)
            If Not IsNothing(info.items) Then

                Dim qtxt As String
                qtxt = "select value from Binary where object=" + info.items.First.Object.ToString + " and field=" + info.items.First.Field.ToString

                Dim result = ReadData(qtxt, info.user)
                If bmap Then Return result
                If Not IsNothing(result) Then Return Convert.ToBase64String(DirectCast(result, Byte()))

            End If
        End If

            Return Nothing
    End Function
    Function GetCredential(_info As SaveDto)

        SetDB(_info.user)

        If Not IsNothing(_info.user.License) Then
            If Not IsNothing(_info.Value) Then
                Dim Scopes As String() = {DriveService.Scope.Drive}
                Dim GoogleDrive = _object.GetValue(New SaveDto With {.Object = User.Company.id, .Field = _structure.Field.Identif.Repository}, User)
                Dim credential = GoogleCredential.FromJson(GoogleDrive).CreateScoped(Scopes)

                Return credential
            End If
        End If
        Return Nothing
    End Function
    Async Function RepositoryGet(_info As SaveDto) As Task(Of String)

        SetDB(_info.user)

        If Not IsNothing(_info.user.License) Then
            If Not IsNothing(_info.Value) Then

                Dim service = New DriveService(New BaseClientService.Initializer() With {.HttpClientInitializer = GetCredential(_info)})
                Dim request As FilesResource.GetRequest = service.Files.Get(_info.Value)
                Dim stream As MemoryStream = New MemoryStream()

                Await request.DownloadAsync(stream)

                Return Convert.ToBase64String(stream.ToArray())
            End If
        End If
        Return Nothing
    End Function

    Async Function RepositorySet(_info As SaveDto) As Task(Of String)


        SetDB(_info.user)

        If Not IsNothing(_info.user.License) Then
            If Not IsNothing(_info.Value) Then


                Dim body = New Google.Apis.Drive.v3.Data.File()
                body.Description = ""
                body.MimeType = _info.File.ContentType
                body.Parents = New List(Of String) From {_object.GetValue(New SaveDto With {.Object = _info.user.Company.id, .Field = _structure.Field.Identif.Folder}, _info.user)}
                body.Name = _info.Object.Name(_info.user) & ".pdf"

                Dim stream As MemoryStream = New MemoryStream()

                _info.File.CopyTo(stream)
                Dim service = New DriveService(New BaseClientService.Initializer() With {.HttpClientInitializer = GetCredential(_info)})

                Dim listRequest As FilesResource.ListRequest = service.Files.List()
                listRequest.Q = "name='fileName'"
                Dim files = listRequest.Execute()


                Dim request As FilesResource.CreateMediaUpload = service.Files.Create(body, stream, _info.File.ContentType)

                Await request.UploadAsync(CancellationToken.None)

                Dim svs As New List(Of SaveDto)
                svs.Add(New SaveDto With {.Object = _info.Object, .Field = _info.Field, .Value = request.ResponseBody.Id})
                _data.Save(svs, _info.user)

                Dim _doc = JsonSerializer.Deserialize(Of Correspondence)(RedisDb.HashGet(_info.user.License + ":Correspondence", _info.Object.ToString))

                _doc.Attachments(0).Field = _info.Field
                _doc.Attachments(0).Value = _info.Value

                RedisDb.HashSet(_info.user.License + ":" + CInt(_doc.collectionid).Name(_info.user), _doc.id.ToString, System.Text.Json.JsonSerializer.Serialize(_doc).ToString)


                Return request.ResponseBody.Id.ToString

            End If
        End If
        Return Nothing

    End Function


    Public Function ResizeAndFitImageToCanvas(ByVal originalImage As Image) As Image
        ' Target canvas size (500x500)
        Dim targetWidth As Integer = 500
        Dim targetHeight As Integer = 500

        ' Create a new blank canvas
        Dim canvas As New Bitmap(targetWidth, targetHeight)

        ' Calculate the scale to fit the image within the square canvas
        Dim scale As Double = Math.Min(targetWidth / originalImage.Width, targetHeight / originalImage.Height)

        ' Calculate the size of the resized image
        Dim resizedWidth As Integer = CInt(originalImage.Width * scale)
        Dim resizedHeight As Integer = CInt(originalImage.Height * scale)

        ' Calculate position to center the image
        Dim offsetX As Integer = (targetWidth - resizedWidth) \ 2
        Dim offsetY As Integer = (targetHeight - resizedHeight) \ 2

        ' Draw the resized image on the canvas
        Using g As Graphics = Graphics.FromImage(canvas)
            ' Set high-quality resizing and smoothing modes
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.Clear(Color.White) ' Set the background color (white)

            ' Draw the image with calculated offsets
            g.DrawImage(originalImage, offsetX, offsetY, resizedWidth, resizedHeight)
        End Using

        ' Return the new resized image within the canvas
        Return canvas
    End Function

End Module
