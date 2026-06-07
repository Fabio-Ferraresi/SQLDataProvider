Imports Objects

Public Class _collection
    Shared Function LastName(_object As Object, _user As User) As String



        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Dim ResetDate = Nothing ' _settings.ResetDate(_object.Account.id, user)

        Dim collectionid = 0
        Dim _cluster = 0

        If TypeOf _object Is Integer Then
            collectionid = _object
            _cluster = Cluster(collectionid)
        Else
            collectionid = _object.collectionid
            _cluster = Cluster(_object.collectionid)
        End If

        If _cluster > 0 Then
            If collectionid = _structure.collection.identity.employee Or _structure.collection.definition.License Then
                Return (From r In ds.Tables("Relation").Select("object = " & _cluster & " And Field = " & collectionid)
                        Join s In ds.Tables("ShortText").Select("field = " & _structure.field.identif.Name) On r!value Equals s!object
                        Select s!value).Max
            Else
                Return (From r In ds.Tables("Relation").Select("object = " & _cluster & " And Field = " & collectionid)
                        Join a In ds.Tables("Relation").Select("field = " & _structure.field.identif.account & " and value=" & _object.account.id) On r!value Equals a!object
                        Join s In ds.Tables("ShortText").Select("field = " & _structure.field.identif.Name) On r!value Equals s!object
                        Select s!value).Max
            End If
        Else
            Console.WriteLine("account has not been assigned")
            Return Nothing
        End If

    End Function

    Shared Function LastSerial(_object As Object, _user As User) As String

        If IsNothing(_user) Then
            _user = User
        End If

        ds = cds(_user.License)

        Return (From r In ds.Tables("Relation").Select("object = " & Cluster(_object.collectionid) & " And Field = " & _object.collectionid)
                Join s In ds.Tables("ShortText").Select("field = " & _structure.field.identif.Name) On r!value Equals s!object
                Select s!value).Max


    End Function

    Shared Function Cluster(collectionid As Integer)


        Return (From r In dss.Tables("Relation").Select("field=" & _structure.element.child & " And value = " & collectionid)
                Select r!object).FirstOrDefault
    End Function
End Class
