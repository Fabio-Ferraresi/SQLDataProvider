Imports LinqToDB.Reflection.Methods.LinqToDB.Insert
Imports Objects
Imports StackExchange.Redis
Imports System.Data
Imports System.Text.Json
Imports System.Dynamic
Public Class _job

    Shared Function GetJobs(info As JobDto)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(info.user.License + ":Job") And info.Redis = 0) Then


                Dim Jobs = (From r In ds.Tables("Relation").Select("field=" & _structure.field.employment.job)
                            Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On r!value Equals n!object
                            Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!object
                            Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                            Group Join d In ds.Tables("ShortText").Select("Field=" & _structure.field.desc.description) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                            Group Join w In ds.Tables("ShortText").Select("Field=" & _structure.field.employment.workschedule) On r!value Equals w!object Into gw = Group From gwd In gw.DefaultIfEmpty
                            Group By key = r!object Into c = Group
                            Select key, Leafs = (From g In c Select New Job With {.id = g.r!value,
                                                 .StringId = g.n!value,
                                                 .Description = If(IsNothing(g.gdd), Nothing, g.gdd!value),
                                                 .Account = New Account With {.id = g.a!value, .StringId = g.an!value},
                                                 .WorkShedule = If(IsNothing(g.gwd), Nothing, g.gwd!value)
                                                                            }).ToList).CopyToDataTable



                Return Jobs

            End If

        End If

        Return Nothing

    End Function

    Shared Function GetAll(info As JobDto) As List(Of Job)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(info.user.License + ":Job") And info.Redis = 0) Then


                Dim Jobs = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and Field=" & _structure.collection.definition.job)
                            Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On r!value Equals n!object
                            Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!object
                            Join an In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On a!value Equals an!object
                            Group Join d In ds.Tables("ShortText").Select("Field=" & _structure.field.desc.description) On r!value Equals d!object Into gd = Group From gdd In gd.DefaultIfEmpty
                            Group Join w In ds.Tables("ShortText").Select("Field=" & _structure.field.employment.workschedule) On r!value Equals w!object Into gw = Group From gwd In gw.DefaultIfEmpty
                            Select New Job With {.id = r!value,
                                                 .StringId = n!value,
                                                 .Description = If(IsNothing(gdd), Nothing, gdd!value),
                                                 .Account = New Account With {.id = a!value, .Name = an!value},
                                                 .WorkShedule = If(Not IsNothing(gwd), gwd!value, Nothing)
                                                }).ToList


                If info.Redis <> 2 Then
                    Dim ll = (From l In Jobs
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Job")
                    RedisDb.HashSet(info.user.License + ":Job", ll)
                End If

                Return Jobs

            End If

            If info.Id > 0 Then
                Dim l As New List(Of Job)
                l.Add(JsonSerializer.Deserialize(Of Job)(RedisDb.hashget(info.user.License + ":Job", info.Id)))
                Return l

            Else
                Dim _jobs As HashEntry() = RedisDb.hashgetall(info.user.License + ":Job")
                Return _jobs.Select(Function(x) JsonSerializer.Deserialize(Of Job)(x.Value)).ToList

            End If

        End If

        Return Nothing

    End Function
    Shared Function AsTable(info As JobDto) As DataTable

        If IsNothing(info.user) Then
            info.user = User
        End If

        Return (From r In GetAll(info)
                Group By key = r.id Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
    End Function

    Shared Sub JobSet(_info As TemplateSetDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If _info.String.IsBase64 Then

                Dim cmd = New SetData With {.items = New List(Of SetDataItem), .user = _info.user}
                cmd.items.Add(New SetDataItem With {.Object = _info.id, .Field = _structure.field.filetype.word, .BValue = Convert.FromBase64String(_info.String)})

                _data.SaveMany(cmd)

            End If
        End If

    End Sub
End Class
