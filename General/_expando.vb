Imports System.Dynamic
Module _expando
    Dim ex As ExpandoObject
    Dim ev As ExpandoObject
    Function GetElement(exo As ExpandoObject, prop As sobj) As ExpandoObject

        If Not IsNothing(prop.Parent) Then

            If IsNothing(exo.Where(Function(x) x.Key = prop.Parent).FirstOrDefault.Key) Then
                ex = New Dynamic.ExpandoObject
                ev = New Dynamic.ExpandoObject
                ex.TryAdd(prop.f, prop.v)
                ev.TryAdd(prop.o, ex)
                exo.TryAdd(prop.Parent, ev)
            Else
                If IsNothing(ev.Where(Function(x) x.Key = prop.o).FirstOrDefault.Key) Then
                    ex = New Dynamic.ExpandoObject
                    ex.TryAdd(prop.f, prop.v)
                    ev.TryAdd(prop.o, ex)
                Else
                    ex.TryAdd(prop.f, prop.v)
                End If
            End If
        Else
            If exo.Count = 0 Or IsNothing(exo.Where(Function(x) x.Key = prop.o).FirstOrDefault.Key) Then 'IsNothing(qx) Then
                ex = New Dynamic.ExpandoObject
                ex.TryAdd(prop.f.ToString, CInt(prop.v))
                exo.TryAdd(prop.o, ex)
            Else
                ex.TryAdd(prop.f, prop.v)
            End If
        End If
        Return exo
    End Function



End Module
