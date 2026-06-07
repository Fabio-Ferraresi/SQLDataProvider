Public Class CatholicEaster

    Public Shared Function Gregorian(Year As Integer)
        Dim dt = FromYear(Year)
        Return DateSerial(dt(0), dt(1), dt(2))
    End Function



    Shared Function FromYear(year As Integer) As Integer()
        Dim Y As Integer = year
        Dim a As Integer = Y Mod 19
        Dim b As Integer = Y \ 100
        Dim c As Integer = Y Mod 100
        Dim d As Integer = b \ 4
        Dim e As Integer = b Mod 4
        Dim f As Integer = (b + 8) \ 25
        Dim g As Integer = (b - f + 1) \ 3
        Dim h As Integer = (19 * a + b - d - g + 15) Mod 30
        Dim i As Integer = c \ 4
        Dim k As Integer = c Mod 4
        Dim L As Integer = (32 + 2 * e + 2 * i - h - k) Mod 7
        Dim m As Integer = (a + 11 * h + 22 * L) \ 451
        Dim month As Integer = (h + L - 7 * m + 114) \ 31
        Dim day As Integer = ((h + L - 7 * m + 114) Mod 31) + 1
        Return {year, month, day}
    End Function
End Class
