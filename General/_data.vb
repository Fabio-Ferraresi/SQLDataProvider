Imports System.Data
Imports System.Data.SqlClient
Imports System.Dynamic
Imports System.IdentityModel.Tokens.Jwt
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports System.Runtime.Serialization
Imports System.Security
Imports System.Security.Claims
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Nodes
Imports LinqToDB
Imports Microsoft.IdentityModel.Tokens
Imports Objects
Imports ServiceStack
Imports SkiaSharp
Imports SQLDataProvider._token
Imports StackExchange.Redis

Public Module _data

    Friend _structure
    Friend DBTablesBoolValue As Dictionary(Of String, Integer)
    Friend cds = New Dictionary(Of String, DataSet)


    Friend RedisDb

    'Friend Users As New Dictionary(Of String, User)
    Friend User As New User

    Friend ds As DataSet
    Friend dss As DataSet

    Friend db As DataContext

    Friend _cn = New Dictionary(Of String, SqlConnection)
    'Friend cn = New SqlConnection
    'Friend cna = New SqlConnection
    Friend _connections = New Dictionary(Of String, String)

    Friend lg As List(Of Integer)
    Friend names As Dictionary(Of Integer, String)

    Friend visitors = "dab14f92-2aeb-4294-b58f-675a266665b9"

    Friend Function GetPrincipalFromToken(ByVal token As String) As ClaimsPrincipal
        Dim securityToken As SecurityToken = Nothing
        Dim JwtSecurityToken = Nothing
        Try
            Dim tokenValidationParameters = New TokenValidationParameters With {
                        .ValidateAudience = False,
                        .ValidateIssuer = False,
                        .ValidateIssuerSigningKey = True,
                        .IssuerSigningKey = New SymmetricSecurityKey(Encoding.UTF8.GetBytes("246271a6-4603-405f-bf9b-18c200b5f5f5")),
                        .ValidateLifetime = False
                        }
            Dim tokenHandler = New JwtSecurityTokenHandler()
            Dim principal = tokenHandler.ValidateToken(token, tokenValidationParameters, securityToken)
            Return principal
        Catch ex As Exception
            Console.Write(ex.ToString())
            Return Nothing
        End Try
    End Function
    Public Function GetClaimValue(ByVal token As String, ByVal claimtype As String) As String
        'Try
        Dim principal = GetPrincipalFromToken(token)
        If principal IsNot Nothing Then
            Dim claims = (CType(principal.Identity, System.Security.Claims.ClaimsIdentity)).Claims
            Return claims.AsEnumerable().Where(Function(x) x.Type = claimtype).[Select](Function(x) x.Value).FirstOrDefault()
        End If

        Return Nothing
        'Catch ex As Exception
        '        Console.Write(ex.ToString())
        '        Return ""
        '    End Try
    End Function

    Function SearchAll(_info As SearchDto)
        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            ds = cds(_info.user.License)

            If _info.Text <> String.Empty Then
                If _info.Text.Contains("*"c) Then
                    _info.Text = _info.Text.Replace("*"c, "%"c)
                    Return (From n In ds.Tables("ShortText").Select("value like '" & _info.Text & "'")
                            Join r In ds.Tables("Relation") On r!value Equals n!object
                            Select New Search With {.field = r!field, .id = n!object, .name = n!value}).ToList
                Else
                    Return (From n In ds.Tables("ShortText").Select("value = '" & _info.Text & "'")
                            Join r In ds.Tables("Relation") On r!value Equals n!object
                            Select New Search With {.field = r!field, .id = n!object, .name = n!value}).ToList
                End If
            End If
        End If
        Return Nothing
    End Function
    Public Function GetElementData(DataObject As Dictionary(Of Integer, Object), ObjectType As Integer, ObjectId As Integer)
        Dim ObjectData As New Dictionary(Of Integer, Object)
        For Each e In DataObject.Values

            If e.ContainsKey(ObjectType) Then

                If TypeOf e(ObjectType) Is IDictionary Then
                    If e(ObjectType).containskey(ObjectId) Then
                        Return e(_structure.privileges.SubModules)
                    End If
                Else
                    If e(ObjectType) = ObjectId Then
                        Return e
                    End If
                End If

            Else
                For Each o In DataObject.Values
                    If TypeOf o Is IDictionary Then
                        For Each s In o.values
                            If TypeOf s Is IDictionary Then
                                ObjectData = GetElementData(s, ObjectType, ObjectId)
                            End If
                        Next
                    End If
                Next
            End If

        Next
        Return ObjectData
    End Function

    Function SetDB(ByRef _user As User)

        If IsNothing(_user) Then
            _user = User
        End If

        If Not IsNothing(_user.License) Then Return cds(_user.License)

        Return Nothing
    End Function
    Function GetConstants(stringid As String) As List(Of Constants)

        Return (From r In ds.Tables("ShortText").Select("field=" & _structure.field.identif.stringid & " and value = '" & stringid & "'")
                Join e In ds.Tables("Relation") On r!object Equals e!object
                Join a In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On e!value Equals a!object
                Select New Constants With {.id = e!value, .stringid = a!value, .value = Nothing}).ToList
    End Function
    'Function GetConstants(stringid As String, language As Integer) As Dictionary(Of Integer, String)

    '    Return (From r In ds.Tables("ShortText").Select("field=" & _structure.field.identif.stringid & " and value = '" & stringid & "'")
    '            Join e In ds.Tables("Relation") On r!object Equals e!object
    '            Join a In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On e!value Equals a!object
    '            Select id = e!value, value = GetName(language, a!value)).ToDictionary(Of Integer, String)(Function(x) x.id, Function(x) x.value)
    'End Function

    <Extension>
    Function LinqData(_objectid As Integer, _user As User, Optional extended As Integer = 0, Optional valueonly As Boolean = False)

        Dim HashTable As DataSet = ObjectDataTable(_objectid, _user, extended)
        If Not IsNothing(HashTable) Then
            Dim list As New Dictionary(Of Integer, Object)

            For Each d As DataTable In HashTable.Tables
                For Each r In d.Rows
                    If list.ContainsKey(r!Object) Then
                        Dim ssublist As New Dictionary(Of Integer, Object)
                        If d.TableName = "Relation" Then
                            ssublist.Add(r!value, "r")
                            If list(r!Object).containskey(r!field) Then
                                Try
                                    If list(r!Object)(r!Field).containskey(r!value) Then
                                    Else
                                        list(r!Object)(r!Field).add(r!value, "r")
                                    End If
                                Catch

                                End Try
                            Else
                                list(r!Object).add(r!Field, ssublist)
                            End If

                        Else
                            list(r!Object).add(r!Field, r!value)
                        End If
                    Else
                        Dim sublist As New Dictionary(Of Integer, Object)
                        Dim ssublist As New Dictionary(Of Integer, Object)
                        If d.TableName = "Relation" Then
                            ssublist.Add(r!value, "r")
                            sublist.Add(r!field, ssublist)
                        Else
                            sublist.Add(r!field, r!value)
                        End If
                        list.Add(r!object, sublist)
                    End If

                Next
            Next
            If valueonly Then
                Return GetValue(list)
            Else
                Return list
            End If
        End If
        Return Nothing
    End Function

    <Extension>
    Function FullData(_objectid As Integer, _user As User, Optional extended As Integer = 0, Optional IncludeGroup As Boolean = False)

        If IsNothing(_user) Then
            _user = User
        End If

        Dim DbData As New Dictionary(Of Integer, Object)
        Dim SubDbData As New Dictionary(Of Integer, Object)
        Dim SD As New Dictionary(Of Integer, Object)

        If Not If(IncludeGroup, False, _objectid.isGroup(_user)) Then
            SubDbData = _objectid.LinqData(_user, extended, True)
        End If

        If SubDbData IsNot Nothing Then
            For Each e In SubDbData

                If TypeOf e.Value Is IDictionary Then
                    Dim SubSD As New Dictionary(Of Integer, Object)
                    SubSD.Add(e.Key, New Dictionary(Of Integer, Object))

                    If DbData.ContainsKey(_objectid) Then
                        DbData(_objectid).add(SubSD.GetKey, SubSD.GetValue)
                    Else
                        DbData.Add(_objectid, SubSD)
                    End If

                    If e.Key = If(IncludeGroup, False, (e.Key = _structure.Element.Group Or e.Key = _structure.Element.child)) Or e.Key = _structure.Element.OrderList Or e.Key = _structure.field.identif.template Then
                        DbData(_objectid)(e.Key) = e.Value
                    Else
                        For Each se In e.Value
                            If TypeOf se Is KeyValuePair(Of Integer, Object) AndAlso se.value = "r" Then
                                If Not (If(IncludeGroup, False, _objectid.isGroup(_user))) Then
                                    SD = CInt(se.key).FullData(_user, extended, IncludeGroup)

                                    If SD.Count = 0 Then SD = CInt(se.key).LinqData(_user, extended, True)
                                    If Not IsNothing(SD) Then

                                        If DbData(_objectid).ContainsKey(e.Key) Then
                                            DbData(_objectid)(e.Key).add(SD.GetKey, GetValue(SD))
                                        Else
                                            DbData(_objectid).Add(e.Key, SD)
                                        End If
                                    End If
                                Else
                                    SD = New Dictionary(Of Integer, Object)
                                    SD.Add(se.Key, se.Value)
                                    DbData(_objectid)(e.Key) = SD
                                End If

                            End If
                        Next
                    End If
                Else
                    SD = New Dictionary(Of Integer, Object)
                    SD.Add(e.Key, e.Value)
                    If DbData.ContainsKey(_objectid) Then
                        DbData(_objectid).add(SD.GetKey, SD.GetValue)
                    Else
                        DbData.Add(_objectid, SD)
                    End If
                End If
            Next
        End If
        Return DbData

    End Function
    <Extension>
    Function ObjectDataTable(objectid As Integer, _user As User, Optional Extended As Integer = 0)

        If IsNothing(_user) Then
            _user = User
        End If

        If Not IsNothing(_user.License) Then

            ds = cds(_user.License)

            If Not IsNothing(_user) Then
                Dim OrderId = objectid.HasOrderList(_user)


                Dim dst As New DataSet

                For Each d As DataTable In If(objectid >= 8999, ds.Tables, dss.Tables)

                    If DBTablesBoolValue.ContainsKey(d.TableName) Then
                        If Extended And DBTablesBoolValue(d.TableName) Or Extended = 0 Then
                            Dim dt As New DataTable()

                            If Not IsNothing(OrderId) Then

                                If d.TableName.ToLower = "relation" Then

                                    dt = (From r In d.Select("object=" & objectid & " AND Field <> " & _structure.Element.OrderList & " ")
                                          Join o In d.Select("Field = " & _structure.Element.OrderList & " ") On o!Object Equals r!Object
                                          Group Join i In ds.Tables("Integer").Select("object=" & OrderId) On o!value Equals i!Object And r!Value Equals i!Field Into gi = Group From gid In gi.DefaultIfEmpty
                                          Order By r!Object, If(IsNothing(gid), 0, gid!value)
                                          Select New With {
                                              .object = r!object,
                                              .field = r!field,
                                              .value = If(IsNothing(gid), r!Value, gid!field)
                                              }).CopyToDataTable()

                                ElseIf d.TableName.ToLower = "integer" Then

                                    dt = (From r In d.Select("object=" & objectid)
                                          Group Join i In d.Select("object=" & OrderId) On r!value Equals i!Field Into gi = Group From gid In gi.DefaultIfEmpty
                                          Order By If(IsNothing(gid), 0, gid!value)
                                          Select r!object, r!field, r!Value).CopyToDataTable()
                                End If
                            End If


                            If d.TableName.ToLower = "shorttext" And (objectid > 8999) Then

                                dt = (From r In d.Select("object=" & objectid)
                                      Group Join s In ds.Tables(d.TableName).Select("field=" & _structure.field.identif.name) On r!object Equals s!object Into gs = Group From gsd In gs.DefaultIfEmpty
                                      Group Join n In ds.Tables(d.TableName).Select("field=" & _structure.field.identif.stringid) On r!object Equals n!object Into gn = Group From gnd In gn.DefaultIfEmpty
                                      Select r!object, field = r!field, value = If(IsNothing(gsd), If(IsNothing(gnd), Nothing, gnd!Value), gsd!Value)).CopyToDataTable()


                                'dt = (From r In d.Select("object=" & objectid)
                                '      Group Join s In ds.Tables(d.TableName).Select("field=" & _structure.field.identif.name) On r!object Equals s!object Into gs = Group From gsd In gs.DefaultIfEmpty
                                '      Group Join n In ds.Tables(d.TableName).Select("field=" & _structure.field.identif.stringid) On r!object Equals n!object Into gn = Group From gnd In gn.DefaultIfEmpty
                                '      Select r!object, field = If(r!field = _structure.field.identif.stringid, _structure.field.identif.name, r!field), value = If(IsNothing(gsd), Nothing, gsd!Value)).CopyToDataTable()
                            Else

                                dt = (From r In d.Select("object=" & objectid) Select r!object, r!field, r!Value).OrderBy(Function(x) x.object).CopyToDataTable()
                            End If

                            dt.TableName = d.TableName
                            dst.Tables.Add(dt)
                        End If
                    End If
                Next

                Return dst
            End If
            Return Nothing
        End If
        Return Nothing
    End Function

    <Extension>
    Function GetKey(hashdata)
        If TypeOf hashdata Is IDictionary Then
            For Each key In hashdata.keys
                Return key
            Next
        ElseIf TypeOf hashdata Is KeyValuePair(Of Integer, Object) Then
            Return hashdata.key
        End If
        Return Nothing
    End Function

    <Extension>
    Function GetValue(hashdata)
        If TypeOf hashdata Is IDictionary Then
            For Each key In hashdata.keys
                Return hashdata(key)
            Next
        ElseIf TypeOf hashdata Is KeyValuePair(Of Integer, Object) Or TypeOf hashdata Is DictionaryEntry Then
            Return hashdata.value
        End If
        Return Nothing
    End Function

    Function BoolValue()

        Return (From r In dss.Tables("Relation").Select("object =" & _structure.system.DataTable & " And field = " & _structure.Element.child)
                Join i In dss.Tables("Integer").Select("field = " & _structure.DataProperty.DBTableBoolValue) On r!value Equals i!object
                Join s In dss.Tables("ShortText").Select("field = " & _structure.field.identif.Name) On r!value Equals s!object
                Select TableName = s!value.ToString, Value = CInt(i!value)).ToDictionary(Function(x) x.TableName, Function(x) x.Value)
    End Function

    'Public Sub DeleteList(_user As User)

    '    Dim objReader As New System.IO.StreamReader("D:\Aruti\contractsold.csv")
    '    Do While objReader.Peek() <> -1
    '        Edit.Delete(CInt(objReader.ReadLine()), _user, False)
    '    Loop
    '    objReader.Close()
    'End Sub
    <Extension>
    Public Function GetFieldType(Field As Integer)
        If CInt(Field).isCollection Then
            Return _structure.datatable.relation
        Else
            Dim fldtype = (From r In dss.Tables("Relation").Select("object =" & Field & " And field = " & _structure.system.datatable)
                           Select r!value).SingleOrDefault

            If fldtype = Nothing Then
                Return _structure.DataType.relation
            Else
                Return fldtype
            End If
        End If
        Return Nothing
    End Function
    Function GetElements(section As String) As Dictionary(Of Integer, String)
        Dim struct As XDocument = _system.AsXml
        Dim l = New Dictionary(Of Integer, String)
        For Each el In struct.Element("Structure").Element(section).Elements
            l.Add(CInt(el.Attribute("id").Value), el.Name.LocalName)
        Next
        Return l
    End Function
    Public Class Change
        Public Shared Sub ObjectId(oldId, newId, _user)



            For Each n In ReadTable("SELECT name FROM sys.tables WHERE is_filetable = 0", _user)


                WriteDB("UPDATE [" & n(0) & "] SET [" & n(0) & "].[Object] = " & newId & " WHERE ((([" & n(0) & "].Object)=" & oldId & "));", _user)
                WriteDB("UPDATE [" & n(0) & "] SET [" & n(0) & "].[field] = " & newId & " WHERE ((([" & n(0) & "].field)=" & oldId & "));", _user)

                If n(0) = "Relation" Then
                    WriteDB("UPDATE [" & n(0) & "] SET [" & n(0) & "].[field] = " & newId & " WHERE ((([" & n(0) & "].field)=" & oldId & "));", _user)
                    WriteDB("UPDATE [" & n(0) & "] SET [" & n(0) & "].[value] = " & newId & " WHERE ((([" & n(0) & "].value)=" & oldId & "));", _user)
                End If

                If n(0) = "Integer" Then
                    WriteDB("UPDATE [" & n(0) & "]  SET [" & n(0) & "].field=" & newId & " WHERE ((([" & n(0) & "].value)=" & oldId & "));", _user)
                End If

            Next

        End Sub
    End Class
    Public Function Save(_object As List(Of SaveDto), _user As User)

        If IsNothing(_user) Then
            _user = User
        End If

        If Not IsNothing(_user.License) Then

            ds = cds(_user.License)
            Try

                Dim _objectid = 0
                For Each n In _object

                    n.Table = CInt(_data.GetFieldType(n.Field)).stringid
                    If _objectid > 0 Then
                        Dim SubObjectid = (From r In ds.Tables("Relation").Select("object=" & _user.Company.id & " and field=" & _structure.field.identif.settings) Select r!value).SingleOrDefault
                        If Not IsNothing(SubObjectid) Then
                            n.Object = SubObjectid
                        Else
                            n.Object = _data.Insert.NewObject(_user)
                        End If



                    End If

                    If n.Unique = True Then
                        If n.Table = "Xml" Or n.Table = "Binary" Then
                            Insert.Value(n, _user)
                        Else
                            _objectid = Insert.Relation(n, _user)
                        End If

                    Else

                        If Not IsNothing(n.Table) Then
                            Insert.Value(n, _user)
                        Else
                            Return "Invalid Field type"
                        End If

                    End If
                Next
            Catch ex As Exception
                Return ex.Message
            End Try


            Return "ok"
        End If
        Return Nothing
    End Function
    Public Function SaveMany(_object As List(Of SaveDto), _user As User)

        If IsNothing(_user) Then
            _user = User
        End If

        If Not IsNothing(_user.License) Then
            Dim tbls = SortTBL(_object, _user)

            For Each t In tbls

                Dim values = String.Empty

                For Each r In t.Value

                    r.Table = t.Key

                    If Not IsNothing(r.bvalue) Then
                        If t.Key = "Binary" Then Insert.Value(r, _user)

                    ElseIf Not IsNothing(r.value) Then
                        If Not (r.Object = 0 Or r.Field = 0) Then

                            r.Table = t.Key

                            If RowExists(r, _user) Is Nothing Then
                                If Not values = String.Empty Then values = values + ","
                                values = values + "(" + r.Object.ToString + "," + r.field.ToString + ",'" + r.value.ToString + "')"
                            End If
                            If t.key = "Relation" Then
                                Insert.Memory.Relation(r.Object, r.field, r.value, t.Key, _user)
                            Else
                                Insert.Memory.Value(r.Object, r.field, r.value, t.Key, _user)
                            End If
                            'Insert.Memory.Relation(r.Object, r.field, r.value, t.Key, _user)
                        End If
                    End If

                Next
                If Not values = String.Empty Then

                    Dim qtxt = "INSERT INTO [" + t.Key + "]([Object], [Field], [Value]) VALUES " + values
                    WriteDB(qtxt, _user, values)

                    UpdateRedis(t.Key.ToString, _user)
                End If
            Next
        End If
        Return "ok"
    End Function

    Public Function SaveMany(data As SetData)

        If IsNothing(_data.User) Then
            data.user = User
        End If

        Dim newid = 0

        If Not IsNothing(_data.User.License) Then
            Dim tbls = SortTables(data)

            For Each t In tbls

                Dim values = String.Empty

                For Each r In t.Value

                    If t.Key = "Binary" Then

                        If IsNothing(r.bvalue) Then
                            Dim base64Data As String = r.value.ToString.Substring(r.value.ToString.IndexOf(",") + 1)
                            r.Bvalue = Convert.FromBase64String(base64Data)
                        End If

                        Insert.Value(r, t.key, data.user)

                    ElseIf Not IsNothing(r.value) Then

                        If Not (r.Object = 0 Or r.Field = 0) Then
                            If t.key = "Relation" Then
                                If r.value.ToString = "new" Then
                                    r.value = _data.Insert.iNewObject(data.user)
                                    newid = r.value
                                End If
                            Else
                            End If

                            If RowExists(r, t.key, data.user) Is Nothing Then
                                If Not values = String.Empty Then values = values + ","
                                values = values + "(" + r.Object.ToString + "," + r.field.ToString + ",'" + r.value.ToString + "')"
                            End If
                        Else
                            r.Object = _data.Insert.iNewObject(data.user)
                        End If

                        If t.key = "Relation" Then
                            Insert.Relation(r, "Relation", data.user)
                            'Insert.Memory.Relation(r.Object, r.field, r.value, t.Key, data.user)
                        Else
                            Insert.Value(r, t.key, data.user)
                            'Insert.Memory.Value(r.Object, r.field, r.value, t.Key, data.user)
                        End If
                    End If

                Next
                'If Not values = String.Empty Then

                '    Dim qtxt = "INSERT INTO [" + t.Key + "]([Object], [Field], [Value]) VALUES " + values
                '    WriteDB(qtxt, data.user, values)

                '    UpdateRedis(t.Key.ToString, data.user)
                'End If
            Next
        End If
        Return newid
    End Function
    Function SortTBL(_object As List(Of SaveDto), _user As User)
        Dim DbTypes = _object.GroupBy(Function(x) x.Field).ToDictionary(Function(g) g.Key, Function(g) g.ToList)
        Dim FldTypes As New Dictionary(Of Integer, Integer)
        For Each k In DbTypes
            FldTypes.Add(k.Key, CInt(_data.GetFieldType(k.Key)))
        Next

        Return (From n In DbTypes
                Join t In FldTypes On n.Key Equals t.Key
                Group By key = t.Value Into c = Group
                Select key, values = (From g In c Select g.n.Value).ToList).ToDictionary(Function(x) CInt(x.key).Name(_user), Function(x) x.values.SelectMany(Function(y) y).ToList)
    End Function
    Function SortTables(_object As SetData)
        Dim DbTypes = _object.items.GroupBy(Function(x) x.Field).ToDictionary(Function(g) g.Key, Function(g) g.ToList)
        Dim FldTypes As New Dictionary(Of Integer, Integer)

        For Each k In DbTypes
            FldTypes.Add(k.Key, CInt(_data.GetFieldType(k.Key)))
        Next

        Return (From n In DbTypes
                Join t In FldTypes On n.Key Equals t.Key
                Group By key = t.Value Into c = Group
                Select key, values = (From g In c Select g.n.Value).ToList).ToDictionary(Function(x) CInt(x.key).Name(_object.user), Function(x) x.values.SelectMany(Function(y) y).ToList)

    End Function


    Function Upload(info As XmlUploadDto)

        Dim xdoc As New XDocument
        If Not IsNothing(info.user.License) Then
            xdoc = XDocument.Load(info.Filename)
            Dim cmp As New List(Of SaveDto)
            cmp.Add(New SaveDto With {.[Object] = info.id, .Field = info.Field, .Value = xdoc.ToString, .Table = _structure.DataType.Xml, .Unique = True})
            _data.Save(cmp, info.user)
            'End If
        End If
        Return xdoc
    End Function
    Function RowExists(SaveObj As SetDataItem, Table As String, _user As User)

        'If IsNothing(row.Table) Then row.Table = CInt(_data.GetFieldType(row.Field)).stringid

        Dim r

        If Table = "Relation" Then

            If SaveObj.Unique Then
                r = ReadData("SELECT [Object], [Field], [Value] FROM [" & Table & "] WHERE [Object] = " & SaveObj.Object & " AND [Field] = " & SaveObj.Field, _user)
            Else
                r = ReadData("SELECT [Object], [Field], [Value] FROM [" & Table & "] WHERE [Object] = " & SaveObj.Object & " AND [Field] = " & SaveObj.Field & " AND [Value] = " & CInt(SaveObj.Value.ToString), _user)
            End If

        Else
            r = ReadData("SELECT [Object], [Field], [Value] FROM [" & Table & "] WHERE [Object] = " & SaveObj.Object & " AND [Field] = " & SaveObj.Field, _user)

        End If


        Return r
    End Function
    Function RowExists(SaveObj As SaveDto, _user As User)

        'If IsNothing(row.Table) Then row.Table = CInt(_data.GetFieldType(row.Field)).stringid

        Dim r

        If SaveObj.Table = "Relation" Then

            If SaveObj.Unique Then
                r = ReadData("SELECT [Object], [Field], [Value] FROM [" & SaveObj.Table & "] WHERE [Object] = " & SaveObj.Object & " AND [Field] = " & SaveObj.Field, _user)

            Else
                r = ReadData("SELECT [Object], [Field], [Value] FROM [" & SaveObj.Table & "] WHERE [Object] = " & SaveObj.Object & " AND [Field] = " & SaveObj.Field & " AND [Value] = " & CInt(SaveObj.Value.ToString), _user)

            End If

        Else
            r = ReadData("SELECT [Object], [Field], [Value] FROM [" & SaveObj.Table & "] WHERE [Object] = " & SaveObj.Object & " AND [Field] = " & SaveObj.Field, _user)

        End If


        Return r
    End Function

    Friend Sub UpdateRedis(_id As Integer, _user As User)

        Dim _object = JsonSerializer.Deserialize(Of Correspondence)(RedisDb.HashGet(_user.License + ":Correspondence", _id.ToString))

        _object.Attachments(0).Field = _object.Field
        _object.Attachments(0).Value = _object.Value

        RedisDb.HashSet(_user.License + ":" + CInt(_object.collectionid).Name(_user), _object.id.ToString, System.Text.Json.JsonSerializer.Serialize(_object).ToString)

    End Sub

    Friend Sub UpdateRedis(_object As Object, _user As User)
        'RedisDb.HashSet(_user.License + ":Correspondence", _object.Object.ToString, System.Text.Json.JsonSerializer.Serialize(_object).ToString)

        RedisDb.HashSet(_user.License + ":" + CInt(_object.collectionid).Name(_user), _object.id.ToString, System.Text.Json.JsonSerializer.Serialize(_object).ToString)

    End Sub

    Friend Sub UpdateRedis(_table As String, _user As User)

        ds = cds(_user.License)

        Try
            'If _table <> "Binary" Then
            Dim _tb = (From t In ds.Tables(_table)
                       Select New With {.[Object] = t![object], .Field = t!Field, .Value = t!Value}
                                      ).ToList()

            RedisDb.StringSet(_user.License + ":" + _table, JsonSerializer.Serialize(_tb), TimeSpan.FromHours(18))

            'End If

        Catch ex As Exception

        End Try

    End Sub
    Public Class Insert

        Public Shared Function NewMemObject(_user As User) As Long
            ds = cds(_user.License)

            Dim result = (From r In ds.Tables("Relation") Select r!value).Max

            If result < 100000 Then result = 100000

            Return result + 1
        End Function
        Public Shared Function NewObject(_user As User) As Long

            'ds = cds(_user.License)

            Dim result = ReadData("SELECT max(value) FROM [Relation]", _user)

            If result < 100000 Then result = 100000

            Return result + 1
        End Function
        Public Shared Function NewObject(cn As SqlConnection) As Long

            'ds = cds(_user.License)

            Dim result = ReadData("SELECT max(value) FROM [Relation]", cn)

            If result < 100000 Then result = 100000

            Return result + 1
        End Function

        Public Shared Function iNewObject(_user As User) As Long

            ds = cds(_user.License)

            Dim a = (From r In ds.Tables("Relation").Select("value>100100") Group By key = r!value Into g = First Select key).ToArray
            Dim lid = a(0)
            For i As Long = 1 To a.Length
                If a(i) - lid > 1 Then
                    Return lid + 1
                End If
                lid = a(i)
            Next
            Return 0
        End Function
        Public Shared Function Relation(_object As SetDataItem, Table As String, _user As User)

            If Not (_object.Object = 0 Or _object.Field = 0) Then

                Dim exist = RowExists(_object, Table, _user)
                'Dim vlue As String

                If _object.Value.GetType.Name = "JsonElement" Then
                    Select Case _object.Value.valuekind
                        Case 2
                            _object.Value = _object.Value.GetInt32()
                        Case 4
                            _object.Value = _object.Value.ToString
                    End Select
                End If

                If exist Is Nothing Then

                    Dim qtxt = "INSERT INTO [" & Table & "]([Object], [Field], [Value]) VALUES(" & _object.Object & "," & _object.Field & "," & _object.Value & ")"
                    WriteDB(qtxt, _user)

                    Memory.Relation(_object.Object, _object.Field, _object.Value, Table, _user)
                    UpdateRedis(Table, _user)

                Else

                    Dim qtxt = "UPDATE [" & Table & "] Set [Value] = @ WHERE [Object] = " & _object.Object & " And [Field] = " & _object.Field
                    WriteDB(qtxt, _user, If(Table = "Binary", _object.BValue, _object.Value))

                    Memory.Relation(_object.Object, _object.Field, _object.Value, Table, _user)
                    UpdateRedis(Table, _user)


                End If
                Return _object.Object
            End If
            Return Nothing
        End Function
        Public Shared Function Relation(_object As SaveDto, _user As User)

            If Not (_object.Object = 0 Or _object.Field = 0) Then
                Dim exist = RowExists(_object, _user)

                If exist Is Nothing Then

                    Dim qtxt = "INSERT INTO [" & _object.Table & "]([Object], [Field], [Value]) VALUES(" & _object.Object & "," & _object.Field & "," & _object.Value & ")"
                    WriteDB(qtxt, _user)

                    Memory.Value(_object.Object, _object.Field, _object.Value, _object.Table, _user)
                    UpdateRedis(_object.Table, _user)

                Else

                    Dim qtxt = "UPDATE [" & _object.Table & "] Set [Value] = @ WHERE [Object] = " & _object.Object & " And [Field] = " & _object.Field
                    WriteDB(qtxt, _user, If(_object.Table = "Binary", _object.BValue, _object.Value))

                    Memory.Value(_object.Object, _object.Field, _object.Value, _object.Table, _user, True)
                    UpdateRedis(_object.Table, _user)


                End If
                Return _object.Object
            End If
            Return Nothing
        End Function


        Public Shared Sub Value(_object As SetDataItem, Table As String, _user As User, Optional IsSystem As Boolean = False)

            If Not IsSystem Then
                If (_object.Object = 0 Or _object.Field = 0) Then
                    Exit Sub
                End If
            End If

            If TypeOf _object.Value() Is JsonObject Then
                If Not IsNothing(_object.Value) Then
                    Select Case _object.Value.valuekind
                        Case 3
                            _object.Value = _object.Value.ToString
                    End Select
                End If
            End If

            Dim exist = RowExists(_object, Table, _user)

            If IsNothing(exist) Then

                Dim qtxt = "INSERT INTO [" & Table & "]([Object], [Field], [Value]) VALUES(" & _object.Object & "," & _object.Field & ",@)"
                WriteDB(qtxt, _user, If(Table = "Binary", _object.BValue, _object.Value))

                Memory.Value(_object.Object, _object.Field, _object.Value, Table, _user)

                UpdateRedis(Table, _user)


            Else
                If Not IsNothing(_object.Value) Then
                    If _object.Value.GetType.Name = "JsonElement" Then
                        Select Case _object.Value.valuekind
                            Case 2
                                _object.Value = _object.Value.GetInt32()
                            Case 4, 3
                                _object.Value = _object.Value.ToString
                        End Select
                    End If
                End If

                Dim qtxt = "UPDATE [" & Table & "] Set [Value] = @ WHERE [Object] = " & _object.Object & " And [Field] = " & _object.Field
                    WriteDB(qtxt, _user, If(Table = "Binary", _object.BValue, _object.Value))

                    Memory.Value(_object.Object, _object.Field, If(Table = "Binary", _object.BValue, _object.Value), Table, _user, True)
                    UpdateRedis(Table, _user)

                End If


        End Sub


        Public Shared Sub Value(_object As SaveDto, _user As User, Optional IsSystem As Boolean = False)

            If Not IsSystem Then
                If (_object.Object = 0 Or _object.Field = 0) Then
                    Exit Sub
                End If
            End If


            Dim tType As String = String.Empty

            'If Not IsNothing(_object.Value) Or Not IsNothing(_object.BValue) Then
            '_object.Table = CInt(_object.Table).stringid

            Dim exist = RowExists(_object, _user)

            If IsNothing(exist) Then

                Dim qtxt = "INSERT INTO [" & _object.Table & "]([Object], [Field], [Value]) VALUES(" & _object.Object & "," & _object.Field & ",@)"
                WriteDB(qtxt, _user, If(_object.Table = "Binary", _object.BValue, _object.Value))

                Memory.Value(_object.Object, _object.Field, _object.Value, _object.Table, _user)

                UpdateRedis(_object.Table, _user)


            Else

                Dim qtxt = "UPDATE [" & _object.Table & "] Set [Value] = @ WHERE [Object] = " & _object.Object & " And [Field] = " & _object.Field
                WriteDB(qtxt, _user, If(_object.Table = "Binary", _object.BValue, _object.Value))

                Memory.Value(_object.Object, _object.Field, _object.Value, _object.Table, _user, True)
                UpdateRedis(_object.Table, _user)

            End If

            'End If



        End Sub
        Public Class Memory

            Public Shared Sub Relation(newobject As Integer, newfield As Integer, newvalue As Object, mytype As String, _user As User)

                ds = cds(_user.License)

                If Not IsNothing(newvalue) Then

                    If newvalue.ToString.Length > 0 Then
                        Dim r As DataRow = ds.Tables(mytype).NewRow
                        r("object") = newobject
                        r("field") = newfield
                        r("value") = Integer.Parse(newvalue.ToString())

                        ds.Tables(mytype).Rows.Add(r)

                    End If
                End If

                ds.Tables("Relation").GetChanges()

            End Sub

            Public Shared Sub Value(newobject As Integer, newfield As Integer, newvalue As Object, mytype As String, _user As User, Optional update As Boolean = False)

                ds = cds(_user.License)

                If mytype <> "Binary" Then 'And mytype <> "Xml"
                    If update Then
                        Dim rec = ds.Tables(mytype).Select("object=" & newobject & " and field=" & newfield).SingleOrDefault
                        rec("value") = newvalue
                        ds.AcceptChanges()
                    Else

                        Dim vle = newvalue

                    If (newfield = _structure.field.chrono.date) Then
                            newvalue = newvalue
                        End If

                    ds.Tables(mytype).Rows.Add(newobject, newfield, newvalue)
                    End If

                End If
            End Sub
        End Class


    End Class
    Public Class Edit

        Shared Sub DeleteValue(objectid As Integer, fieldid As Integer, ByRef _user As User)

            If IsNothing(_user) Then
                _user = User
            End If

            Dim _table = CInt(_data.GetFieldType(fieldid)).stringid



            ds = cds(_user.License)

            If objectid > 0 Then
                Dim delobject = ds.Tables(_table).Select("object=" & objectid & " and field=" & fieldid)
                For Each n In delobject
                    ds.Tables(_table).Rows.Remove(n)
                Next
                WriteDB("delete from [" & _table & "]  WHERE ((([" & _table & "].object)=" & objectid & ")) AND ((([" & _table & "].field)=" & fieldid & "));", _user)
            End If
        End Sub

        Shared Sub DeleteObject(objectid As Integer, _user As User)

            If IsNothing(_user) Then
                _user = User
            End If

            If objectid > 0 Then

                Dim delobj = objectid.LinqData(_user)
                If Not IsNothing(delobj) Then
                    For Each n In delobj

                        'If n.key.isDetail Then
                        For Each i In n.value.keys
                            DeleteFromDB(i, _user)
                        Next

                    Next
                End If

                Memory.Delete(objectid, _user)
                DeleteFromDB(objectid, _user)

            End If
        End Sub


        Shared Sub DeleteFromDB(objectid As Integer, _user As User)

            ds = cds(_user.License)

            If objectid > 0 Then
                For Each n In ds.Tables
                    WriteDB("delete from [" & n.tablename & "]  WHERE ((([" & n.tablename & "].Object)=" & objectid & "));", _user)
                    If n.tablename = "Integer" Then
                        WriteDB("delete from [" & n.tablename & "]  WHERE ((([" & n.tablename & "].field)=" & objectid & "));", _user)
                    End If
                Next
                WriteDB("delete from [Relation]  WHERE ((([Relation].value)=" & objectid & "));", _user)
                WriteDB("delete from [Relation]  WHERE ((([Relation].field)=" & objectid & "));", _user)
            End If
        End Sub

        Shared Sub Unrelate(Objectid As Integer, Fieldid As Integer, _user As User, Optional Valueid As Object = Nothing)

            ds = cds(_user.License)

            Dim a = ds.Tables("Relation").Select("Object=" & Objectid & " and  Field=" & Fieldid & If(Valueid IsNot Nothing, " and value=" & Valueid, ""))

            If a.Count > 0 Then ds.Tables("Relation").Rows.Remove(a(0))

            Dim qtxt = "DELETE FROM Relation WHERE (((Relation.Object)=" & Objectid & ") AND ((Relation.Field)=" & Fieldid & ") " &
                        If(Valueid IsNot Nothing, "AND ((Relation.Value)=" & Valueid & "))", ")")

            WriteDB(qtxt, _user)


        End Sub
        Public Class Memory
            Public Shared Sub Delete(newobject As Integer, newfield As Integer, newvalue As Object, mytype As String, _user As User)

                ds = cds(_user.License)

                Dim r As DataRow()
                If mytype = "Relation" Then
                    r = ds.Tables(mytype).Select("[Object] = " & newobject & " AND [Field] = " & newfield & " AND [Value] = " & newvalue)
                Else
                    r = ds.Tables(mytype).Select("[Object] = " & newobject & " AND [Field] = " & newfield)
                End If

                If r.Length > 0 Then
                    For Each n In r
                        ds.Tables(mytype).Rows.Remove(n)
                        ds.Tables(mytype).GetChanges(0)
                    Next
                End If
            End Sub

            Shared Sub Delete(objectid As Integer, _user As User)

                ds = cds(_user.License)

                If objectid > 0 Then
                    For Each T As DataTable In ds.Tables
                        Dim r As DataRow() = T.Select("object=" & objectid)

                        If r.Length > 0 Then
                            For Each n In r
                                T.Rows.Remove(n)
                            Next
                        End If

                        If T.TableName = "Integer" Or T.TableName = "Relation" Then
                            r = T.Select("field=" & objectid)
                            If r.Length > 0 Then
                                For Each n In r
                                    T.Rows.Remove(n)
                                Next
                            End If

                            If T.TableName = "Relation" Then
                                r = T.Select("value=" & objectid)
                                If r.Length > 0 Then
                                    For Each n In r
                                        T.Rows.Remove(n)
                                    Next
                                End If
                            End If
                        End If
                    Next
                End If
            End Sub

        End Class
    End Class
End Module
