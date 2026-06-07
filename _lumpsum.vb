Imports System.Data
Imports System.Security.Principal
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports StackExchange.Redis

Public Class _lumpsum
    Shared Function GetAll(info As LumpSumDto) As List(Of LumpSum)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(User.License + ":LumpSum") And info.Redis = 0) Then

                Dim _LumpSum = (From e In _correspondence.Getdoc(info.Employeeid, info.detailid)
                                Join a In ds.Tables("Relation").Select("field=" & _structure.field.identif.account) On e!detailid Equals a!Object
                                Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                                Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.Date) On e!documentid Equals d!object Where If(IsNothing(info.Period), True, d!value >= info.Period.DateStart And d!value <= info.Period.DateEnd)
                                Group Join m In ds.Tables("Decimal").Select("field=" & _structure.field.quant.amount) On e!detailid Equals m!object Into gm = Group From gmd In gm.DefaultIfEmpty
                                Group Join b In ds.Tables("Decimal").Select("field=" & _structure.field.generic.BaseField) On e!detailid Equals b!value Into gb = Group From gbd In gb.DefaultIfEmpty
                                Group Join t In ds.Tables("Integer").Select("field=" & _structure.field.generic.taxable) On e!detailid Equals t!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                Group Join q In ds.Tables("Integer").Select("field=" & _structure.field.quant.isDeduction) On a!value Equals q!object Into gq = Group From gqd In gq.DefaultIfEmpty
                                Group Join x In ds.Tables("Xml").Select("field=" & _structure.field.employment.Timesheet) On a!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                                Select New LumpSum With {.Employeeid = e!employeeid, .id = e!detailid,
                                               .Account = New Account With {.id = a!value, .Name = an!value, .DetailField = info.detailid, .isDeduction = If(IsNothing(gqd), False, gqd!value)},
                                               .Date = d!value,
                                               .Amount = If(IsNothing(gmd), 0, gmd!value),
                                               .Base = If(IsNothing(gbd), 0, gbd!value),
                                               .Taxable = If(IsNothing(gtd), 0, gtd!value),
                                               .Timesheet = If(IsNothing(gxd), 0, gxd!value)
                                               }).ToList


                If info.Redis <> 2 Then
                    Dim ll = (From l In _LumpSum
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":LumpSum")
                    RedisDb.HashSet(info.user.License + ":LumpSum", ll)
                End If

                Return _LumpSum


            End If

            If info.id > 0 Then
                Dim l As New List(Of LumpSum)
                l.Add(JsonSerializer.Deserialize(Of LumpSum)(RedisDb.hashget(info.user.License + ":LumpSum", info.id)))
                Return l

            Else
                Dim _LumpSum As HashEntry() = RedisDb.hashgetall(info.user.License + ":LumpSum")
                Return _LumpSum.Select(Function(x) JsonSerializer.Deserialize(Of LumpSum)(x.Value)).ToList

            End If


        End If

        Return Nothing

    End Function

    Shared Function AsTable(info As LumpSumDto) As DataTable
        If IsNothing(info.user) Then
            info.user = User
        End If
        Return (From r In GetAll(info)
                Group By key = r.Employeeid Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable

    End Function

    Shared Function CreateLumpsum(info As LumpSumDto)

        Dim svs As New List(Of SaveDto)
        Try

            Dim _lumpsum = New LumpSum
            _lumpsum.id = _data.Insert.NewObject(info.user)
            _lumpsum.Account = New Account With {.id = 11015, .Name = 11015.Name(info.user)}
            '_lumpsum.serial = _periods.Max(Function(x) x.serial) + 1


            'svs.Add(New SaveDto With {.[Object] = _structure.cluster.definition, .Field = _structure.collection.definition.period, .Value = _period.id})
            '    svs.Add(New SaveDto With {.[Object] = _period.id, .Field = _structure.field.chrono.datestart, .Value = _period.DateStart})
            '    svs.Add(New SaveDto With {.[Object] = _period.id, .Field = _structure.field.chrono.dateend, .Value = _period.DateEnd})
            '    svs.Add(New SaveDto With {.[Object] = _period.id, .Field = _structure.field.identif.account, .Value = _period.Account.id})
            '    svs.Add(New SaveDto With {.[Object] = _period.id, .Field = _user.Language, .Value = _period.Name})
            '    svs.Add(New SaveDto With {.[Object] = _period.id, .Field = _structure.field.identif.serial, .Value = _period.serial})

            _data.SaveMany(svs, info.user)

            'RedisDb.HashSet(_user.License + ":" + CInt(_object.collectionid).Name(_user), _object.id.ToString, System.Text.Json.JsonSerializer.Serialize(_object).ToString)

        Catch ex As Exception

        End Try


        Return Nothing
    End Function
End Class
