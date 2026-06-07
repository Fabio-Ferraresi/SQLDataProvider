

Imports System.IO
Imports System.Net
Imports System.Text
Imports WatsonWebsocket

Public Class WebServer
    Public Shared WithEvents _Server As WatsonWsServer = Nothing
    Public Shared _LastGuid As Guid = Guid.Empty

    Public Sub New()
        InitializeServer
    End Sub

    Private Shared Sub InitializeServer()
        _Server = New WatsonWsServer("localhost", 9000, False)
        _Server.AcceptInvalidCertificates = True
        Console.WriteLine(_Server.Logger.GetValue)

    End Sub


    Private Shared Async Sub StartServer()
            Await _Server.StartAsync()
            Console.WriteLine("Server is listening: " & _Server.IsListening)
        End Sub

    'Private Shared Sub Logger(ByVal msg As String)
    '    Console.WriteLine(msg)
    'End Sub

    Private Shared Sub ClientConnected(ByVal sender As Object, ByVal args As ConnectionEventArgs) Handles _Server.ClientConnected
        Console.WriteLine("Client " & args.Client.ToString() & " connected using URL " + args.HttpRequest.RawUrl)
        _LastGuid = args.Client.Guid

        If args.HttpRequest.Cookies IsNot Nothing AndAlso args.HttpRequest.Cookies.Count > 0 Then
            Console.WriteLine(args.HttpRequest.Cookies.Count & " cookie(s) present:")

            For Each cookie As Cookie In args.HttpRequest.Cookies
                Console.WriteLine("| " & cookie.Name & ": " + cookie.Value)
            Next
        End If
    End Sub

    Private Shared Sub ClientDisconnected(ByVal sender As Object, ByVal args As DisconnectionEventArgs) Handles _Server.ClientDisconnected
        Console.WriteLine("Client disconnected: " & args.Client.ToString())
    End Sub

    Private Shared Sub MessageReceived(ByVal sender As Object, ByVal args As MessageReceivedEventArgs) Handles _Server.MessageReceived
        Dim msg As String = "(null)"
        If Not IsNothing(args.Data) AndAlso args.Data.Count > 0 Then msg = Encoding.UTF8.GetString(args.Data.Array, 0, args.Data.Count)
        Console.WriteLine(args.MessageType.ToString() & " from " + args.Client.ToString() & ": " & msg)
    End Sub

    Private Shared Sub HttpHandler(ByVal ctx As HttpListenerContext) Handles _Server.HttpHandler
        Dim req As HttpListenerRequest = ctx.Request
        Dim contents As String = Nothing

        Using stream As Stream = req.InputStream

            Using readStream As StreamReader = New StreamReader(stream, Encoding.UTF8)
                contents = readStream.ReadToEnd()
            End Using
        End Using

        Console.WriteLine("Non-websocket request received for: " & req.HttpMethod.ToString() & " " + req.RawUrl)

        If req.Headers IsNot Nothing AndAlso req.Headers.Count > 0 Then
            Console.WriteLine("Headers:")
            Dim items = req.Headers.AllKeys.SelectMany(Function(x) x.Select(Function(k, v) New With {.key = k, .value = v}))

            For Each item In items
                Console.WriteLine("  {0}: {1}", item.key, item.value)
            Next
        End If

        If Not String.IsNullOrEmpty(contents) Then
            Console.WriteLine("Request body:")
            Console.WriteLine(contents)
        End If
    End Sub

End Class
