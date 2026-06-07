Imports System.Data
Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports objects
Imports ServiceStack
Imports StackExchange.Redis

Module _object



    <Extension>
    Function ObjectType(_objectid As Integer, OType As Integer, _user As User) As Boolean

        ds = cds(_user.License)

        Return (From r In ds.Tables("Relation").Select("field =" & OType & " And value =" & _objectid)
                Group By r!value Into c = Count(r!value)
                Select c > 0).SingleOrDefault
    End Function
    <Extension>
    Function isCollection(_objectid As Integer)

        Return (From r In dss.Tables("Relation").Select("value =" & _objectid)
                Join p In dss.Tables("Relation").Select("Object =" & _structure.root.cluster) On r!Object Equals p!value
                Select p!value > 0).SingleOrDefault
    End Function
    <Extension>
    Function isGroup(_objectid As Integer, _user As User)
        Return _objectid.ObjectType(_structure.Element.Group, _user)
    End Function

    '<Extension>
    'Function isonCollection(_objectid As Integer)
    '    Return _objectid = _structure.Element.Collection
    'End Function
    <Extension>
    Function isDetail(_objectid As Integer, _user As User)
        Return _objectid.ObjectType(_structure.Element.Detail, _user)
    End Function
    <Extension>
    Function isChild(_objectid As Integer, _user As User)
        Return _objectid.ObjectType(_structure.Element.Child, _user)
    End Function

    <Extension>
    Function Parent(_objectid As Integer, _user As User)
        Return (From r In ds.Tables("Relation").Select("Value=" & _objectid & " And (Field = " & _structure.element.Group & " or Field = " & _structure.element.Child & ")") Select r!object).SingleOrDefault
    End Function

    <Extension>
    Function HasOrderList(_objectid As Integer, _user As User)

        If Not IsNothing(_user.License) Then

            ds = cds(_user.License)

            If ds.Tables.Count > 0 Then
                If ds.Tables.Contains("Relation") Then
                    Try
                        If _objectid > 0 Then
                            Return (From r In ds.Tables("Relation").Select("Object=" & _objectid & " And Field = " & _structure.element.OrderList) Select r!value).SingleOrDefault
                        End If
                    Catch ex As Exception

                    End Try
                End If
            End If
        End If
        Return Nothing
    End Function

    <Extension>
    Function Serial(_objectid As Integer, _user As User)

        ds = SetDB(_user)

        Return (From r In ds.Tables("Relation").Select("Object=" & _objectid & " And Field = " & _structure.Field.Account)
                Join i In ds.Tables("Integer").Select("field=" & _structure.Account.AccountsOrder) On r!value Equals i!field
                Select i!value).SingleOrDefault
    End Function

    <Extension>
    Function DataType(_objectid As Integer)

        If CInt(_objectid).isCollection Then Return _structure.datatype.relation

        Return (From r In dss.Tables("Relation").Select("Object=" & _objectid & " And Field = " & _structure.system.DataType)
                Select r!value).SingleOrDefault
    End Function
    <Extension>
    Function stringid(_objectid As Integer)
        Return (From r In dss.Tables("ShortText").Select("Object=" & _objectid)
                Select r!value).FirstOrDefault
    End Function
    <Extension>
    Function getstringid(_objectid As Integer)
        Return (From r In ds.Tables("ShortText").Select("Object=" & _objectid)
                Select r!value).FirstOrDefault
    End Function
    <Extension>
    Function stringidid(_objectid As String)
        Return (From r In ds.Tables("ShortText").Select("value='" & _objectid & "'")
                Select r!object).FirstOrDefault
    End Function


    <Extension>
    Function Name(_objectid As Integer, _user As User)

        Dim nm As String = String.Empty

        ds = SetDB(_user)



        For Each d In New List(Of DataTable) From {ds.Tables("ShortText"), dss.Tables("ShortText")}
            nm = (From r In d.Select("object=" & _objectid & " and (field=" & _structure.field.identif.name & " or field=" & _user.Language & ")") Select r!value).SingleOrDefault
            If Not IsNothing(nm) Then Return nm
        Next

        If nm = String.Empty Then
            Return "-"
        Else Return nm
        End If

    End Function
    <Extension>
    Function LName(_objectid As Integer, _user As User)

        Dim nm As String = String.Empty

        ds = SetDB(_user)

        Return (From r In ds.Tables("ShortText").Select("object=" & _objectid & " and (field=" & User.Language & ")") Select r!value).SingleOrDefault


    End Function
    <Extension>
    Function Name(role As Dictionary(Of Integer, Object))
        Return _data.GetValue(role)(_structure.field.identif.name)
    End Function

    <Extension()>
    Function ToHashEntries(ByVal obj As Object) As HashEntry()
        Dim properties As PropertyInfo() = obj.[GetType]().GetProperties()
        Return properties.Where(Function(x) x.GetValue(obj) IsNot Nothing).[Select](Function([property]) New HashEntry([property].Name, [property].GetValue(obj).ToString())).ToArray()
    End Function


    <Extension()>
    Function Person(employeeid As Integer, ByRef _user As User)

        ds = SetDB(_user)

        Return (From r In ds.Tables("Relation").Select("object=" & employeeid & " And Field = " & _structure.Field.identif.person)
                Select r!value).SingleOrDefault
    End Function



    <Extension()>
    Function Identity(id As Integer, ByRef _user As User)

        ds = SetDB(_user)

        Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " And value = " & id)
                Select r!field).SingleOrDefault
    End Function

    <Extension()>
    Function GetValue(info As SaveDto, ByRef _user As User)

        Try
            ds = SetDB(_user)

            Dim Table = CInt(_data.GetFieldType(info.Field)).stringid

            Return (From r In ds.Tables(Table.ToString).Select("object=" & info.Object & " And field = " & info.Field)
                    Select r!value).SingleOrDefault
        Catch ex As Exception

        End Try


        Return Nothing
    End Function

End Module
