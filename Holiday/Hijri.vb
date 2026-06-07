Imports System.Globalization

Public Class Hijri




    ' Calculate Eid dates
    '    Dim eidAlFitrDate As Date = Calculate(gregorianYear, 10, 1) 'Eid al-Fitr 1st of Shawwal
    '    Dim eidAlAdhaDate As Date = Calculate(gregorianYear, 12, 10) 'Eid al-Adha 10th of Dhul-Hijjah
    '    Dim mawlidDate As Date = Calculate(gregorianYear, 3, 12) 'Mawlid  12th of Rabi' al-Awwal


    Shared Function GetGregorianDate(gregorianYear As Integer, hijriMonth As Integer, hijriDay As Integer) As Date
        ' Create an instance of the Hijri calendar
        Dim hijriCalendar As New HijriCalendar()

        ' Determine the approximate Hijri year corresponding to the Gregorian year
        Dim startOfGregorianYear As Date = New Date(gregorianYear, 1, 1)
        Dim hijriYear As Integer = hijriCalendar.GetYear(startOfGregorianYear)

        ' Try to convert the Hijri date (12th Rabi' al-Awwal) to a Gregorian date
        Try
            Dim mawlidDate As Date = hijriCalendar.ToDateTime(hijriYear, hijriMonth, hijriDay, 0, 0, 0, 0)

            ' Ensure the Gregorian date falls within the specified Gregorian year
            If mawlidDate.Year = gregorianYear Then
                Return mawlidDate
            End If

            ' If not, adjust the Hijri year (it could fall in the previous or next Gregorian year)
            mawlidDate = hijriCalendar.ToDateTime(hijriYear + 1, hijriMonth, hijriDay, 0, 0, 0, 0)
            If mawlidDate.Year = gregorianYear Then
                Return mawlidDate
            End If
        Catch ex As Exception
            ' Handle invalid date conversions
        End Try

        Throw New Exception("Unable to calculate Mawlid al-Nabi date for the specified Gregorian year.")
    End Function
End Class
