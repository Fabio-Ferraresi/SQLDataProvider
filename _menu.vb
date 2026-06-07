Imports System.Data
Imports Objects

Public Class _menu
    Shared MunuesOrder As Dictionary(Of Integer, Object)

    Shared Function GetMenus(ByVal CntxtMenuId As Integer, _user As User) As Dictionary(Of String, Object)

        If IsNothing(_user) Then
            _user = User
        End If


        If Not IsNothing(_user.License) Then
            If Not IsNothing(_user) Then
                Dim CntxtMenu = _data.FullData(CntxtMenuId, _user, 11, True)

                If CntxtMenu IsNot Nothing Then
                    Return Domenu(CntxtMenu, _user)
                End If
                Return New Dictionary(Of String, Object)()
            End If
            Return Nothing
        End If
        Return Nothing
    End Function
    Shared Function Domenu(ByVal CntxtMenu As Object, _user As User) As Dictionary(Of String, Object)

        If IsNothing(_user) Then
            _user = User
        End If


        Dim cmenu As Dictionary(Of String, Object) = New Dictionary(Of String, Object)()

        If Not ((CntxtMenu Is Nothing)) Then

            For Each m In CType(_data.GetValue(CntxtMenu), Dictionary(Of Integer, Object))

                If CInt(_data.GetKey(m)) = _structure.MenuElements.CntxtMenuElements.CntxMenuObject Then
                    cmenu.Add(_data.GetKey(CntxtMenu).ToString(), Domenu(m.Value, _user))

                ElseIf CInt(_data.GetKey(m)) = _structure.MenuElements.CntxtMenuElements.CntxMenuItemType Then
                    cmenu.Add(_data.GetKey(CntxtMenu).ToString(), Domenu(m.Value, _user))

                    ElseIf CInt(_data.GetKey(m)) = _structure.Element.Group Then

                    For Each mii In CType(m.Value, Dictionary(Of Integer, Object))
                        Dim mi = mii.Value

                        If mi.ContainsKey(_user.Language) Then
                            cmenu.Add(mi(_user.Language).ToString(), (If((mi.ContainsKey(_structure.Element.Group) Or mi.ContainsKey(_structure.Element.Child)), Domenu(mii, _user), _data.GetKey(mii))))
                        Else
                            cmenu.Add(mi(_structure.field.identif.name).ToString(), Domenu(mii, _user))
                        End If
                    Next

                ElseIf CInt(_data.GetKey(m)) = _structure.Element.Child Then

                    For Each mii In CType(m.Value, Dictionary(Of Integer, Object))

                        Dim mi As Dictionary(Of Integer, Object) = CType(mii.Value, Dictionary(Of Integer, Object))

                        If mi.ContainsKey(_structure.MenuElements.CntxtMenuElements.CntxMenuAction) Or mi.ContainsKey(_structure.MenuElements.CntxtMenuElements.CntxMenuItemType) Then
                                If _data.GetKey(mi(_structure.MenuElements.CntxtMenuElements.CntxMenuAction)) = _structure.MenuElements.CntxtMenuElements.CntxMenuSeparator Then
                                    cmenu.Add(mi(_structure.Field.Identif.Name), _structure.MenuElements.CntxtMenuElements.CntxMenuSeparator)
                                Else
                                cmenu.Add(mi(User.Language).ToString(), Domenu(mii, _user))
                            End If
                            Else

                            If mi.ContainsKey(_user.Language) Then
                                    cmenu.Add(mi(_user.Language).ToString(), _data.GetKey(mii))
                                Else
                                    cmenu.Add(mi(_structure.Field.Identif.Name), _data.GetKey(mii))
                                End If
                            End If

                    Next
                        ElseIf CInt(_data.GetKey(m)) = _structure.MenuElements.CntxtMenuElements.CntxMenuAction Then
                    Dim gv As Dictionary(Of Integer, Object) = CType(_data.GetValue(m.Value), Dictionary(Of Integer, Object))
                    cmenu.Add(gv(_structure.Field.Identif.Name), _data.GetKey(m.Value))
                End If
            Next
        End If

        Return cmenu
    End Function

    Shared Function Selection(_objectid As Integer, _user As User)

        If IsNothing(_user) Then
            _user = User
        End If

        Try
            Dim Selements = _group.Offsringsa(_structure.root.sidebarelements, _user)
            If Selements.Contains(_objectid) Then
                Return (From r In ds.Tables("Relation").Select("field=" & _objectid)
                        Select New Identity With {.id = r!value, .Name = CInt(.id).Name(_user)}).ToList
            Else

                Return (From r In ds.Tables("Relation").Select("object=" & _objectid)
                        Join s In ds.Tables("Relation").Select("field=" & _structure.element.group & "or field=" & _structure.element.child) On r!value Equals s!object
                        Join n In ds.Tables("ShortText").Select("field=" & User.Language) On s!value Equals n!object
                        Select New Identity With {.id = s!value, .Name = n!value}).ToList
            End If
        Catch ex As Exception

        End Try




        Return Nothing
    End Function

End Class
