Imports System.Data
Imports System.Data.SqlClient
Imports System.Dynamic
Imports System.IO
Imports System.Text.RegularExpressions
Imports Objects
Imports System.Text.Json
Imports StackExchange.Redis
Imports SQLitePCL


Module DataAccess

    Sub initialize(token)

        If IsNothing(RedisDb) Then RedisDb = RedisConnect(token)

        If IsNothing(RedisDb) Then
            Console.WriteLine("Redis not Running")
            Exit Sub
        End If


        Dim licence = GetClaimValue(token, "License")
        DbConnection(token)
        SystemStructure()
        ReadSql(licence)
    End Sub

    Function RedisConnect(token As String)

        Try

            Dim _redis = ConnectionMultiplexer.Connect(GetClaimValue(token, "Redis"))
            Console.WriteLine("Redis=" + _redis.ToString)
            Dim RedisDb As IDatabase = _redis.GetDatabase()
            Console.WriteLine("Redis Successfully connected")
            Return RedisDb
        Catch ex As Exception
            Console.WriteLine("Redis failed to start!")
        End Try

        Return Nothing
    End Function

    Sub SystemStructure()
        Dim _syspro = New SystemData.SystemProvider
        dss = _syspro.GetSystemData()

        For Each t As DataTable In dss.Tables
            'If Not RedisDb.KeyExists("dss:" + t.TableName) Then
            Dim _tb = (From r In t.AsEnumerable
                       Select New With {.[Object] = r![object], .Field = r!Field, .Value = r!Value}
                                  ).ToList()
            '    RedisDb.StringSet("dss:" + t.TableName, JsonSerializer.Serialize(_tb), TimeSpan.FromHours(18))
            'End If
        Next

        _structure = _system.MyStructure()


        Dim ObjType = (From r In dss.Tables("Relation").Select("field=1100")
                       Select r!object, r!value).ToDictionary(Function(k) k.object, Function(v) v.value)


        Dim str = (From r In dss.Tables("Relation").Select("object<" & _structure.element.cluster & " and field=" & _structure.element.Group & " or field=" & _structure.element.child)
                   Join i In dss.Tables("ShortText").Select(" field=" & _structure.Field.Name) On r!object Equals i!object
                   Join s In dss.Tables("ShortText").Select(" field=" & _structure.Field.Name) On r!value Equals s!object
                   Group Join p In dss.Tables("Relation").Select(" field=" & _structure.element.Group) On r!object Equals p!value Into gb = Group From gbd In gb.DefaultIfEmpty
                   Order By r!object
                   Select New sobj With {.o = i!value.ToString,
                               .f = s!value.ToString,
                               .v = CInt(s!object),
                               .Parent = If(IsNothing(gbd), Nothing, CInt(gbd!object).stringid)
                               }).ToList

        _structure = New ExpandoObject

        For Each s In str
            _structure = GetElement(_structure, s)
        Next

    End Sub
    Sub ReadSql(License As String)
        Dim MyTables = ReadTable("SELECT name FROM sys.tables WHERE is_filetable = 0", License)

        If Not IsNothing(MyTables) Then

            cds.add(License, New DataSet)

            For Each n In MyTables
                If cds(License).Tables.Contains(n(0)) Then
                    cds(License).Tables(n(0)).Merge(FoxTable("Select * from [" & n(0) & "]", License))
                Else
                    Dim a
                    'If n(0) = "Binary" Then
                    '    a = FoxTable("Select object,field from [" & n(0) & "]", License)
                    'Else
                    a = FoxTable("Select * from [" & n(0) & "]", License)
                    'End If

                    cds(License).Tables.Add(a)

                End If
            Next

            ds = CType(cds(License), DataSet)

            Console.WriteLine("Database Connected")
        End If
    End Sub

    Sub DbConnection(_token As String)
        If Not _token = String.Empty Then
            Dim License = GetClaimValue(_token, "License")
            _connections.remove(License)

            _connections.add(License, _token)

            Dim Server = GetClaimValue(_connections(License), "Server")
            Dim Database = GetClaimValue(_connections(License), "DataBase")
            Dim Password = GetClaimValue(_connections(License), "Password")
            Dim Redis = GetClaimValue(_connections(License), "Redis")

            Dim secure = If(IsNothing(Password) Or Password = String.Empty, "Integrated Security=True", "User Id=sa;Password=" & Password)

            Dim cn = New SqlConnection
            cn.ConnectionString = "Data Source=" & Server & ";Initial Catalog=" & Database & ";" & secure & ";" 'TrustServerCertificate=True"
            If Not _cn.containskey(License) Then _cn.add(License, cn)

            Console.WriteLine("Data Source=" & Server & ";Initial Catalog=" & Database)

        End If
    End Sub
    'Sub DbConnection(_user As User)
    '    If Not IsNothing(_user.Token) Then
    '        _connections.remove(_user.License)

    '        _connections.add(_user.License, _user.Token)

    '        Dim Server = GetClaimValue(_connections(_user.License), "Server")
    '        Dim Database = GetClaimValue(_connections(_user.License), "DataBase")
    '        Dim Password = GetClaimValue(_connections(_user.License), "Password")
    '        Dim Redis = GetClaimValue(_connections(_user.License), "Redis")

    '        Dim secure = If(IsNothing(Password) Or Password = String.Empty, "Integrated Security=True", "User Id=sa;Password=" & Password)

    '        Dim cn = New SqlConnection
    '        cn.ConnectionString = "Data Source=" & Server & ";Initial Catalog=" & Database & ";" & secure & " ;" 'TrustServerCertificate=True
    '        If Not _cn.containskey(_user.License) Then _cn.add(_user.License, cn)

    '    End If
    'End Sub





    Function FoxTable(qtxt As String, license As String, Optional cna As SqlConnection = Nothing) As DataTable

        Dim dtb As New DataTable
        Dim cnn = New SqlConnection

        If IsNothing(cna) Then

            If _cn(license).State = ConnectionState.Closed Then _cn(license).Open()
            cnn = _cn(license)
        Else
            If Not IsNothing(cna) Then
                If cna.State = ConnectionState.Closed Then cna.Open()
                cnn = cna
            End If
        End If

        Dim dad As New SqlDataAdapter(qtxt, cnn)
        dad.FillSchema(dtb, SchemaType.Source)
        dad.Fill(dtb)
        _cn(license).Close()

        If Not IsNothing(cna) Then
            cna.Close()
        End If

        Return dtb
    End Function
    Function ReadData(qtxt As String, cn As SqlConnection)

        If Not cn Is String.Empty Then
            If cn.State = ConnectionState.Closed Then cn.Open()
            Dim dc = New System.Data.SqlClient.SqlCommand(qtxt, cn)
            Dim dr = dc.ExecuteScalar
            cn.Close()

            Return dr
        End If
        Return Nothing
    End Function
    'Function ReadData(_info As SaveDto, _user As User)

    '    db = New DataContext("SqlServer", DbConnect(_user))

    '    If Not IsNothing(_user.License) Then
    '        Return (From r In db.GetTable(Of Binary) Where r.Object = _info.Object And r.Field = _info.Field Select r.Value).SingleOrDefault
    '    End If

    '    Return Nothing
    'End Function

    Function ReadData(qtxt As String, _user As User)

        If Not _cn(_user.License).ConnectionString Is String.Empty Then
            If _cn(_user.License).State = ConnectionState.Closed Then _cn(_user.License).Open()
            Dim dc = New System.Data.SqlClient.SqlCommand(qtxt, _cn(_user.License))
            Dim dr = dc.ExecuteScalar
            _cn(_user.License).Close()

            Return dr
        End If
        Return Nothing
    End Function

    Function ReadTable(qtxt As String, license As String)

        If _cn(license).State = ConnectionState.Closed Then
            If Not _cn(license).ConnectionString = String.Empty Then

                Try
                    _cn(license).Open()
                Catch ex As Exception
                    Console.WriteLine(ex.Message)
                    Return Nothing
                End Try
            Else
                Return Nothing
            End If
        End If

        If _cn(license).State = ConnectionState.Closed Then _cn(license).Open()
        Dim dc = New SqlClient.SqlCommand(qtxt, _cn(license))

        Dim dr = dc.ExecuteReader
        Dim rst As New List(Of Hashtable)
        While dr.Read
            Dim a As New Hashtable
            For i = 0 To dr.FieldCount - 1
                a.Add(i, dr.GetValue(i))
            Next
            rst.Add(a)
        End While
        Console.WriteLine("Table Retrived")
        _cn(license).Close()
        Return rst
    End Function

    Sub WriteDB(qtxt As String, _user As User, Optional Parameter As Object = Nothing)
        Dim dc As New Object
        Dim Param As New Object

        'Dim cn As SqlConnection = _connections(User.License)

        If _cn(_user.License).State = ConnectionState.Closed Then _cn(_user.License).Open()
        'qtxt = Replace(qtxt, "?", "@")

        dc = New System.Data.SqlClient.SqlCommand(qtxt, _cn(_user.License))
        If Parameter IsNot Nothing Then
            dc.Parameters.addwithvalue("@", Parameter)
        End If
        Try
            dc.ExecuteNonQuery()
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        _cn(_user.License).Close()
    End Sub

    Sub WriteDB(qtxt As String, cn As SqlConnection, Optional Parameter As Object = Nothing)
        Dim dc As New Object
        Dim Param As New Object

        If cn.State = ConnectionState.Closed Then cn.Open()
        dc = New System.Data.SqlClient.SqlCommand(qtxt, cn)
        If Parameter IsNot Nothing Then
            dc.Parameters.addwithvalue("@", Parameter)
        End If
        Try
            dc.ExecuteNonQuery()
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        End Try

        cn.Close()
    End Sub

    Public Function ConvertCSVtoDataTable(ByVal sCsvFilePath As String) As DataTable
        Dim dtTable As DataTable = New DataTable()
        Dim CSVParser As Regex = New Regex(",(?=(?:[^""]*""[^""]*"")*(?![^""]*""))")

        Using sr As StreamReader = New StreamReader(sCsvFilePath)
            Dim headers As String() = sr.ReadLine().Split(","c)

            For Each header As String In headers
                dtTable.Columns.Add(header)
            Next

            While Not sr.EndOfStream
                Dim rows As String() = CSVParser.Split(sr.ReadLine())
                Dim dr As DataRow = dtTable.NewRow()

                For i As Integer = 0 To headers.Length - 1
                    dr(i) = rows(i).Replace("""", String.Empty)
                Next

                dtTable.Rows.Add(dr)
            End While
        End Using

        Return dtTable
    End Function

    Public Function ConvertToDataTable(Table As String) As DataTable
        Dim tbl As DataTable = New DataTable(Table)

        Dim lines As String() = My.Resources.ResourceManager.GetObject(Table).Split(vbCrLf)

        tbl.Columns.Add(New DataColumn("object", Type.GetType("System.Int32")))
        tbl.Columns.Add(New DataColumn("field", Type.GetType("System.Int32")))
        tbl.Columns.Add(New DataColumn("value", If(Table = "ShortText", Type.GetType("System.String"), Type.GetType("System.Int32"))))




        For Each line As String In lines
            Dim cols = line.Split(","c)
            If cols.Length = 3 Then
                Dim dr As DataRow = tbl.NewRow()

                For Each c In tbl.Columns
                    dr(c.ordinal) = cols(c.ordinal)
                Next

                tbl.Rows.Add(dr)
            End If
        Next

        Return tbl
    End Function
End Module
