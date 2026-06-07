Imports Objects
Imports System.Data
Public Class _input

    Shared Function GetInputs(user As User)

        If IsNothing(_structure) Then Return Nothing

        If IsNothing(user.License) Then Return Nothing

        Dim xdoc = _settings.GetDBSettings(New XmlGetDto With {.Companyid = user.Company.id, .field = _structure.field.identif.InputTemplate, .user = user})
                If IsNothing(xdoc) Then Return Nothing
        Dim inputs As New Dictionary(Of String, List(Of Inputs))

        For Each n In xdoc.Element("InputTemplates").Descendants()
            For Each i In n.Descendants()
                Dim field As New Inputs With {
                                            .control = i.Attribute("control").Value,
                                            .field = i.Attribute("field").Value,
                                            .label = i.Attribute("label").Value
                                              }
                Dim lst As List(Of Inputs)
                ' Use TryGetValue to check and add more cleanly
                If inputs.TryGetValue(n.Attribute("name").Value, lst) Then
                    lst.Add(field)
                Else
                    inputs(n.Attribute("name").Value) = New List(Of Inputs) From {field}
                End If
            Next
        Next
        Return inputs

    End Function
End Class
