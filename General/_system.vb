Imports System.Data
Imports System.Dynamic


Public Class _system
    Shared Function MyStructure()

        Dim str = (From r In dss.Tables("ShortText")
                   Join i In dss.Tables("Relation") On r!object Equals i!value
                   Join s In dss.Tables("ShortText") On i!object Equals s!object
                   Order By r!object
                   Select Parent = s!value, child = r!value, value = r!object).ToList

        Dim Gr As System.Dynamic.ExpandoObject = New System.Dynamic.ExpandoObject()
        Dim Vl As System.Dynamic.ExpandoObject = New System.Dynamic.ExpandoObject()

        For Each s In str

            Vl.TryAdd(s.child.ToString, CInt(s.value))

            If CType(Gr, IDictionary(Of String, Object)).ContainsKey((s.Parent.ToString)) Then
            Else
                Gr.TryAdd(s.Parent.ToString, Vl)
            End If
        Next

        Return Gr
    End Function
    Shared Function AsXml()
        If Not IsNothing(_structure) Then
            Dim Xdoc As New XDocument

            Dim xe As XElement = New XElement("Structure")
            Xdoc.Add(xe)
            Dim xp As XElement = Nothing
            Dim xl As XElement = Nothing
            Dim xt As XElement = Nothing

            For Each n In _structure
                If Not IsNothing(xp) AndAlso xe.Elements(n.key.ToString).Count > 0 Then
                    xp = xe.Descendants(n.key.ToString).First
                Else
                    xp = xe.Element(n.key.ToString)

                    If IsNothing(xp) Then
                        xp = New XElement(n.key.ToString)
                        xe.Add(xp)
                    End If
                End If

                For Each s In n.value

                    If TypeOf s.value Is ExpandoObject Then
                        xl = xp.Element(s.key.ToString)

                        If IsNothing(xl) AndAlso xp.Elements(s.key.ToString).Count > 0 Then
                            xl = xp.Elements(s.key.ToString).First
                        Else
                            xl = xp.Element(s.key.ToString)

                            If IsNothing(xl) Then
                                xl = New XElement(s.key.ToString)
                                xp.Add(xl)
                            End If
                        End If

                        For Each t In s.value
                            If TypeOf t.value Is ExpandoObject Then
                                xt = xl.Element(t.key.ToString)

                                If IsNothing(xt) AndAlso xl.Elements(t.key.ToString).Count > 0 Then
                                    xt = xl.Elements(t.key.ToString).First
                                Else
                                    xt = xl.Element(t.key.ToString)

                                    If IsNothing(xt) Then
                                        xt = New XElement(t.key.ToString)
                                        xl.Add(xt)
                                    End If
                                End If
                            Else
                                Dim xa = New XAttribute("id", t.value)
                                xt = New XElement(t.key.ToString)
                                xt.Add(xa)
                                xl.Add(xt)
                            End If
                        Next
                    Else
                        Dim xa = New XAttribute("id", s.value)
                        xl = New XElement(s.key.ToString)
                        xl.Add(xa)
                        xp.Add(xl)
                    End If
                Next

            Next
            Return Xdoc
        End If
        Return Nothing


    End Function

End Class
