
Public Class OrthodoxEaster
    Public Shared Function Gregorian(Year As Integer)
        Dim dt = FromYear(Year)
        Return DateSerial(dt(0), dt(1), dt(2))
    End Function

    Public Shared Function FromYear(year As Integer) As Integer()
        Dim a = year Mod 19
        Dim b = year Mod 7
        Dim c = year Mod 4

        Dim d = (19 * a + 16) Mod 30
        Dim e = (2 * c + 4 * b + 6 * d) Mod 7
        Dim f = (19 * a + 16) Mod 30

        Dim key = f + e + 3
        Dim month = If(key > 30, 5, 4)
        Dim day = If(key > 30, key - 30, key)

        Return {year, month, day}
    End Function
End Class

