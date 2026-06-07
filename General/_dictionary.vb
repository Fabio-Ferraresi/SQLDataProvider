Imports System.Runtime.CompilerServices
Imports objects
Imports StackExchange.Redis

Module _dictionary

    <Extension>
    Sub dAdd(sd, key, ssd)

        If TypeOf ssd Is IDictionary Then
            If ssd.Count > 0 Then

                If sd.ContainsKey(key) Then
                    For Each n In ssd
                        sd(key).Add(n.Key, n.Value)
                    Next
                Else

                    sd.Add(key, ssd)

                End If

            End If

        ElseIf TypeOf ssd Is IList Then
            If sd.ContainsKey(key) Then
                For Each n In ssd
                    sd(key).Add(n)
                Next
            Else
                sd.Add(key, ssd)
            End If

        End If

    End Sub
End Module
