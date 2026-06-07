Imports Objects
Imports System.Linq

Public Module _date


    Function BusinessDays(Period As Period)

        Dim workingDays As Integer = 0

        While Period.DateStart < Period.DateEnd

            If Period.DateStart.DayOfWeek <> DayOfWeek.Saturday AndAlso Period.DateStart.DayOfWeek <> DayOfWeek.Sunday Then
                workingDays += 1
            End If

            Period.DateStart = Period.DateStart.AddDays(1)
        End While

        Return workingDays
    End Function

    Function LastDayofMonth(dt As Date)
        Return DateSerial(dt.Year, dt.Month, DateTime.DaysInMonth(dt.Year, dt.Month))
    End Function



    Public Function FindDatesBetween(dates As List(Of Date), givenDate As Date) As (Date?, Date?)
        ' Ensure the list is sorted
        dates.Sort()

        ' Find the two dates where the given date falls between them
        Dim result = dates.
            Select(Function(d, index) New With {Key .date = d, Key .index = index}).
            Where(Function(x) x.index < dates.Count - 1 AndAlso x.date <= givenDate AndAlso dates(x.index + 1) >= givenDate).
            Select(Function(x) (CType(x.date, Date?), CType(dates(x.index + 1), Date?))).
            FirstOrDefault()

        Return result
    End Function

    Public Function FindIndexBetween(dates As List(Of Date), givenDate As Date) As (Integer?, Integer?)
        ' Ensure the list is sorted
        dates.Sort()

        ' Find the two dates where the given date falls between them
        Dim result = dates.
        Select(Function(d, index) New With {Key .date = d, Key .index = index}).
        Where(Function(x) x.index < dates.Count - 1 AndAlso x.date <= givenDate AndAlso dates(x.index + 1) >= givenDate).
        Select(Function(x) (CType(x.index, Integer?), CType(x.index + 1, Integer?))).
        FirstOrDefault()

        Return result
    End Function

End Module
