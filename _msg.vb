Imports System.Data
Imports System.Data.SqlClient

Imports System.Runtime.CompilerServices
Imports Microsoft.Data.Sqlite
Imports Objects
Imports StackExchange.Redis
Public Module _msg

    Private llst As Dictionary(Of String, Dictionary(Of Integer, String)) = New Dictionary(Of String, Dictionary(Of Integer, String))

    <Extension>
    Function GetName(language As Integer, code As String)
        If llst.Count = 0 Then Getlabel()
        Return llst(code)(language)
    End Function


    <Extension>
    Function GetMsg(language As Integer, code As Integer)

        If Not IsNothing(_structure) Then

            Dim lst = New Dictionary(Of Integer, String)
            Dim llst = New Dictionary(Of Integer, Dictionary(Of Integer, String))

            Dim connectionString As String = "Data Source=./Data/Sqlite/strings.db"

            Using connection As New SqliteConnection(connectionString)
                Try
                    connection.Open()
                    Console.WriteLine("Successfully connected to the database.")

                    Dim query As String = "Select ShortText.Object, ShortText.Field, ShortText.Value FROM ShortText" & If(language > 0, " WHERE  (ShortText.Field = " & language & ")" + If(code > 0, " AND (ShortText.object = " & code & ")", String.Empty), String.Empty)

                    Using command As New SqliteCommand(query, connection)
                        Using reader As SqliteDataReader = command.ExecuteReader
                            While reader.Read()
                                If language > 0 Then
                                    If language > 0 And code > 0 Then
                                        Return reader.GetValue(2)
                                    Else
                                        If Not IsDBNull(reader.GetValue(0)) AndAlso Not IsDBNull(reader.GetValue(2)) Then
                                            lst.Add(reader.GetValue(0), reader.GetValue(2))
                                        End If
                                    End If
                                Else
                                    If Not IsDBNull(reader.GetValue(0)) AndAlso Not IsDBNull(reader.GetValue(1)) Then

                                        If llst.ContainsKey(reader.GetValue(1)) Then
                                            llst(reader.GetValue(1)).Add(reader.GetValue(0), reader.GetValue(2))
                                        Else
                                            Dim nlst = New Dictionary(Of Integer, String)
                                            nlst.Add(reader.GetValue(0), reader.GetValue(2))
                                            llst.Add(reader.GetValue(1), nlst)
                                        End If
                                    End If
                                End If
                            End While
                        End Using
                    End Using

                    If language > 0 Then
                        Return System.Text.Json.JsonSerializer.Serialize(lst).ToString
                    Else
                        Return System.Text.Json.JsonSerializer.Serialize(llst).ToString
                    End If

                Catch ex As SqliteException
                    Console.WriteLine($"Error connecting to the database: {ex.Message}")
                    Return Nothing
                Finally
                    connection.Close()
                    Console.WriteLine("Database connection closed.")
                End Try
            End Using
        End If
        Return Nothing
    End Function

    Function Getlabel()

        If Not IsNothing(_structure) Then

            Dim lst = New Dictionary(Of Integer, String)
            llst = New Dictionary(Of String, Dictionary(Of Integer, String))

            Dim connectionString As String = "Data Source=./Data/Sqlite/strings.db"

            Using connection As New SqliteConnection(connectionString)
                Try
                    connection.Open()
                    Console.WriteLine("Successfully connected to the database.")

                    Dim query As String = "SELECT ShortText.Object, ShortText.Field, ShortText.Value, ShortText_1.Field AS Expr1, ShortText_1.Value AS Expr2
                                           FROM ShortText INNER JOIN
                                           (select * from ShortText where field<>" & _structure.field.identif.Stringid & ")AS ShortText_1 ON ShortText.Object = ShortText_1.Object
                                           WHERE  (ShortText.Field = " & _structure.field.identif.Stringid & ")"

                    Using command As New SqliteCommand(query, connection)
                        Using reader As SqliteDataReader = command.ExecuteReader
                            While reader.Read()
                                'If Not IsDBNull(reader.GetValue(2)) AndAlso Not IsDBNull(reader.GetValue(1)) Then

                                If llst.ContainsKey(reader.GetValue(2)) Then
                                    llst(reader.GetValue(2)).Add(reader.GetValue(3), reader.GetValue(4))
                                Else
                                    Dim nlst = New Dictionary(Of Integer, String)
                                    nlst.Add(reader.GetValue(3), reader.GetValue(4))
                                    llst.Add(reader.GetValue(2), nlst)
                                End If
                                'End If
                            End While
                        End Using
                    End Using

                    Return System.Text.Json.JsonSerializer.Serialize(llst).ToString


                Catch ex As SqliteException
                    Console.WriteLine($"Error connecting to the database: {ex.Message}")
                    Return Nothing
                Finally
                    connection.Close()
                    Console.WriteLine("Database connection closed.")
                End Try
            End Using
        End If
        Return Nothing
    End Function
End Module

