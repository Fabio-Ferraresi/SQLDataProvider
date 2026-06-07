Imports objects
Imports ServiceStack

Public Class _account

    Shared Function NameFormat(id As Integer, _user As User) As String
        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Return (From r In ds.Tables("ShortText").Select("object = " & id & " And Field = " & _structure.field.desc.format)
                Select r!value).SingleOrDefault

    End Function
    Shared Function NameFormat(_account As Identity, _user As User) As String
        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Dim frmt = (From r In ds.Tables("ShortText").Select("object = " & _account.id & " And Field = " & _structure.field.desc.format)
                    Select r!value).SingleOrDefault

        If IsNothing(frmt) Then
            If Not IsNothing(_account.Name) Then
                Return _account.Name.ToUpper.abbreviation + ":[yyyy]:-:[00000]"
            End If
        Else
            Return frmt
        End If

        Return Nothing
    End Function

    Shared Function Detail(_accountid As Integer, _user As User)
        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Return (From r In ds.Tables("Integer").Select("object = " & _accountid & " And Field = " & _structure.field.Generic.Detail)
                Select r!value).SingleOrDefault

    End Function

    Shared Function Collection(_accountid As Integer, _user As User)
        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Return (From r In ds.Tables("Integer").Select("object = " & _accountid & " And Field = " & _structure.field.Generic.collection)
                Select r!value).SingleOrDefault

    End Function

    Shared Function Id(_account As String, _user As User) As Integer

        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Return (From r In ds.Tables("ShortText").Select("Field = " & _structure.field.identif.stringid & " And value = '" & _account & "'")
                Select r!object).SingleOrDefault

    End Function

End Class
