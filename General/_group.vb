Imports System.Data
Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports Objects
Imports ServiceStack

Public Module _group

    <Extension>
    Function Ordered(_object As Group, _user As User)

        If IsNothing(_user.License) Then Return Nothing
        If Not (cds.containskey(_user.License)) Then Return Nothing

        ds = cds(_user.License)

        Dim lst = _group.OffsringsO(_object.id, _user,, True)

        Dim ol = (From o In ds.Tables("Relation").Select("object=" & _object.id & " and Field = " & _structure.element.OrderList) Select o!value).SingleOrDefault

        If IsNothing(ol) Then
            Return (From r In lst
                    Join s In ds.Tables("ShortText").Select("Field = " & _structure.field.identif.stringid) On r.id Equals s!object
                    Select New Group With {.StringId = s!value, .id = r.id, .isGroup = r.isGroup, .LoadChildren = _object.LoadChildren}).ToList
        Else
            Return (From r In lst
                    Join s In ds.Tables("ShortText").Select("Field = " & _structure.field.identif.stringid) On r.id Equals s!object
                    Group Join o In ds.Tables("Integer").Select("object=" & ol) On r.id Equals o!field Into go = Group From god In go.DefaultIfEmpty
                    Order By If(IsNothing(god), r.id, god!value)
                    Select New Group With {.StringId = s!value, .id = r.id, .isGroup = r.isGroup, .LoadChildren = _object.LoadChildren}).ToList
        End If

    End Function

    <Extension>
    Function Orderlist(objectid As Integer, _user As User)
        ds = cds(_user.License)
        Return (From r In ds.Tables("Relation").Select("Object = " & objectid & " And Field = " & _structure.element.OrderList) Select r!value).SingleOrDefault
    End Function

    <Extension>
    Function OffsringsO(_objectid As Integer, _user As User, Optional AccountsOnly As Boolean = True, Optional OnlyChildren As Boolean = False) As List(Of Group)

        Dim lc As New List(Of Group)


        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Dim d As DataSet = If(_objectid > 9999, ds, dss)

        Dim lg = (From r In d.Tables("Relation").Select("Object = " & _objectid & " And Field = " & _structure.element.Group)
                  Select New Group With {.id = r!value, .isGroup = If(r!field = _structure.element.Group, True, False)}).ToList
        'For Each n In lg
        '    If OnlyChildren Then Return lg
        '    If Not AccountsOnly Then lc.Add(n)
        'Next
        lg.AddRange((From r In d.Tables("Relation").Select("Object = " & _objectid & " And Field = " & _structure.element.Child)
                     Select New Group With {.id = r!value, .isGroup = False}).ToList)
        Return lg
    End Function

    <Extension>
    Function Offsrings(_objectid As Integer, _user As User, Optional AccountsOnly As Boolean = True, Optional OnlyChildren As Boolean = False) As List(Of Integer)

        Dim lc As New List(Of Integer)


        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Dim d As DataSet = If(_objectid > 9999, ds, dss)


        Dim lg = (From r In d.Tables("Relation").Select("Object = " & _objectid & " And Field = " & _structure.element.Group) Select CInt(r!value)).ToList
        For Each n In lg
            If OnlyChildren Then Return lg
            If Not AccountsOnly Then lc.Add(n)
        Next
        lc.AddRange((From r In d.Tables("Relation").Select("Object = " & _objectid & " And Field = " & _structure.element.Child) Select CInt(r!value)).ToList)
        Return lc
    End Function
    <Extension>
    Function Offsringsa(_objectid As Integer, _user As User, Optional AccountsOnly As Boolean = True) As List(Of Integer)
        'Dim ld = New List(Of DataSet) From {ds, dss}

        Dim lc As New List(Of Integer)

        If IsNothing(_user) Then
            _user = User
        End If

        lc.Add(_objectid)
        ds = cds(_user.License)

        For Each d In New List(Of DataTable) From {ds.Tables("Relation"), dss.Tables("Relation")}
            Dim lg = (From r In d.Select("Object = " & _objectid) Select CInt(r!value)).ToList

            lc.AddRange(lg)
            For Each n In lg
                lc.AddRange(CInt(n).Offsringsa(_user))
                If Not AccountsOnly Then lc.Add(n)
            Next
            'End If
        Next
        Return lc
    End Function

    Function Create(info As GroupDto) As Account
        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)

            If info.Parentid > 0 Then
                Dim _account As New Account
                _account.Name = info.Name
                _account.id = (From r In ds.Tables("Relation").Select("value > " & (Mid(info.Parentid, 1, 2) + 1) * 1000 & " And value < " & ((Mid(info.Parentid, 1, 2) + 1) * 1000) + 999) Select CInt(r!value)).Max + 1


                Dim svs = New List(Of SaveDto)

                svs.Add(New SaveDto With {.Object = info.Parentid, .Field = If(info.isChild, _structure.element.Child, _structure.element.group), .Value = _account.id})
                svs.Add(New SaveDto With {.Object = _account.id, .Field = info.user.Language, .Value = _account.Name})

                _data.SaveMany(svs, info.user)



                Return _account
            End If
        End If


        Return Nothing
    End Function
End Module
