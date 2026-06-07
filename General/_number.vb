Imports System.Runtime.CompilerServices
Module _number
    <Extension>
    Function IsOdd(ByVal number As Integer) As Boolean
        Return IsEven(number) = False
    End Function
    <Extension>
    Function IsEven(ByVal number As Integer) As Boolean
        Return number Mod 2 = 0
    End Function
End Module
