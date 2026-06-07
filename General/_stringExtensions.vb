Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Xml
Imports Objects

Imports ServiceStack.Script
Imports Syncfusion.DocIO.DLS
Imports Syncfusion.Pdf.Graphics

Module _stringExtensions
    <Extension>
    Function MeasureString(Artwork As Artwork)

        Dim _font = New PdfStandardFont(PdfFontFamily.Helvetica, Artwork.Points)
        Dim TxSize As Syncfusion.Drawing.SizeF = _font.MeasureString(Artwork.Text).Tomm
        Return TxSize
    End Function


    <Extension()>
    Function Words(ByVal MyValue As Decimal) As String
        Dim Birr As String = ""
        Dim Cents As String = ""
        Dim Temp As String = ""
        Dim DecimalPlace As Integer, Count As Integer = 1
        Dim TempValue As String = MyValue
        Dim Place(9) As String
        Place(2) = " Thousand "
        Place(3) = " Million "
        Place(4) = " Billion "
        Place(5) = " Trillion "

        ' String representation of amount.
        TempValue = Trim(Str(TempValue))

        ' Position of decimal place 0 if none.
        DecimalPlace = InStr(TempValue, ".")

        ' Convert cents and set MyNumber to dollar amount.
        If DecimalPlace > 0 Then
            Cents = GetTens(Left(Mid(TempValue, DecimalPlace + 1) & "00", 2))
            TempValue = Trim(Left(TempValue, DecimalPlace - 1))
        End If

        Count = 1

        Do While TempValue <> ""
            Temp = GetHundreds(Right(TempValue, 3))
            If Temp <> "" Then Birr = Temp & Place(Count) & Birr
            If Len(TempValue) > 3 Then
                TempValue = Left(TempValue, Len(TempValue) - 3)
            Else
                TempValue = ""
            End If
            Count = Count + 1
        Loop

        Select Case Birr
            Case ""
                Birr = "No Birr"
            Case "One"
                Birr = "One Birr"
            Case Else
                Birr = Birr & " Birr"
        End Select

        Select Case Cents
            Case ""
                Cents = " and No Cents"
            Case "One"
                Cents = " and One Cent"
            Case Else
                Cents = " and " & Cents & " Cents"
        End Select

        Return Birr & Cents
    End Function

    ' Converts a number from 100-999 into text 
    Function GetHundreds(ByVal MyNumber As String) As String
        Dim Result As String = Nothing

        If Val(MyNumber) = 0 Then Return Nothing

        MyNumber = Right("000" & MyNumber, 3)

        ' Convert the hundreds place.
        If Mid(MyNumber, 1, 1) <> "0" Then
            Result = GetDigit(Mid(MyNumber, 1, 1)) & " Hundred "
        End If

        ' Convert the tens and ones place.
        If Mid(MyNumber, 2, 1) <> "0" Then
            Result = Result & GetTens(Mid(MyNumber, 2))
        Else
            Result = Result & GetDigit(Mid(MyNumber, 3))
        End If

        GetHundreds = Result
    End Function

    ' Converts a number from 10 to 99 into text. 
    Function GetTens(ByVal TensText As String) As String
        Dim Result As String = Nothing

        If Val(Left(TensText, 1)) = 1 Then   ' If value between 10-19...
            Select Case Val(TensText)
                Case 10 : Result = "Ten"
                Case 11 : Result = "Eleven"
                Case 12 : Result = "Twelve"
                Case 13 : Result = "Thirteen"
                Case 14 : Result = "Fourteen"
                Case 15 : Result = "Fifteen"
                Case 16 : Result = "Sixteen"
                Case 17 : Result = "Seventeen"
                Case 18 : Result = "Eighteen"
                Case 19 : Result = "Nineteen"
                Case Else
            End Select
        Else                                 ' If value between 20-99...
            Select Case Val(Left(TensText, 1))
                Case 2 : Result = "Twenty "
                Case 3 : Result = "Thirty "
                Case 4 : Result = "Forty "
                Case 5 : Result = "Fifty "
                Case 6 : Result = "Sixty "
                Case 7 : Result = "Seventy "
                Case 8 : Result = "Eighty "
                Case 9 : Result = "Ninety "
                Case Else
            End Select

            Result = Result & GetDigit(Right(TensText, 1))  ' Retrieve ones place.
        End If

        GetTens = Result
    End Function

    ' Converts a number from 1 to 9 into text. 
    Function GetDigit(ByVal Digit As String) As String
        Select Case Val(Digit)
            Case 1 : GetDigit = "One"
            Case 2 : GetDigit = "Two"
            Case 3 : GetDigit = "Three"
            Case 4 : GetDigit = "Four"
            Case 5 : GetDigit = "Five"
            Case 6 : GetDigit = "Six"
            Case 7 : GetDigit = "Seven"
            Case 8 : GetDigit = "Eight"
            Case 9 : GetDigit = "Nine"
            Case Else : GetDigit = ""
        End Select
    End Function

    <Extension>
    Function Size(Text As String)
        Try
            Dim st = FixString(Text & "|").trim.split
            Dim sz = New Size()
            Select Case st(4)
                Case "m"
                    Return New Size(CDec(st(1)) * 1000, CDec(st(3)) * 1000)
                Case "cm"
                    Return New Size(CDec(st(1)) * 10, CDec(st(3)) * 10)
                Case "mm"
                    Return New Size(CInt(st(1)), CInt(st(3)))
            End Select
        Catch ex As Exception

        End Try

        Return Nothing
    End Function



    Function FixString(ByVal value As String)
        Dim n As String = String.Empty
        Dim op As String = String.Empty
        Dim s As String = String.Empty
        Dim cn As String = String.Empty

        If Not IsNothing(value) Then
            Dim myChars() As Char = value.ToCharArray()

            For Each ch As Char In myChars
                If Char.IsDigit(ch) Or Char.IsPunctuation(ch) Then
                    cn = True
                    n = n & ch
                ElseIf ch = " " Then
                Else
                    If cn Then
                        s = s & op & " " & n & " "
                        n = String.Empty
                        cn = False
                        op = ""
                    End If
                    If ch = "|" Then
                        s = s & op
                    Else
                        op = op & ch
                    End If


                End If

            Next
        End If
        Return s


    End Function

    <Extension>
    Function NextNumber(no As String, Optional increment As Integer = 1, Optional formatstring As String = "", Optional reset As Boolean = True)


        If formatstring.Contains("Name") Then

            Return no & Mid(formatstring, 5, Len(formatstring))

        End If


        Dim c As New Integer
        Dim PrePrefix = ""
        If formatstring.Contains("*") Then
            For Each n In formatstring
                If n = "*" Then c += 1
            Next
            PrePrefix = Mid(no, 1, c)
            no = Mid(no, c + 1, no.Length)
            formatstring = Mid(formatstring, c + 1, no.Length)

        End If

        Dim serial = Nothing
        Dim prefix = Nothing
        Dim suffix = Nothing
        Dim separator = Nothing
        Dim separatorpos = 0
        Dim nohead = Nothing
        Dim pos = 0



        If Not IsNothing(no) Then

            Dim brk As Boolean = False
            For Each n In no
                pos += 1
                If IsNumeric(n) Then
                    brk = True
                    serial = serial & n
                Else
                    If brk = False Then
                        prefix = prefix & n
                    Else
                        If n = "-" Then
                            separator = "-"
                            nohead = serial
                            serial = Nothing
                            separatorpos = pos
                        Else
                            suffix = suffix & n
                        End If
                    End If
                End If
            Next

            serial = CLng(serial) + increment

            If formatstring.Contains("-") Then

            End If

            If formatstring.Contains("yyyy") Then
                If reset Then
                    If nohead = Year(Today) Then
                        Return prefix + Year(Today).ToString + separator + String.Format(serial, Mid(formatstring, separatorpos + 1, Len(formatstring)))
                    Else
                        Return prefix + Year(Today).ToString + separator + String.Format(1, Mid(formatstring, separatorpos + 1, Len(formatstring)))
                    End If
                Else
                    Return prefix + nohead.ToString + separator + String.Format(serial, Mid(formatstring, separatorpos + 1, Len(formatstring)))
                End If
            Else
                If Not IsNothing(separator) Then
                    Return prefix + nohead.ToString + separator + String.Format(serial, Mid(formatstring, separatorpos + 1, Len(formatstring)))
                End If
            End If

            Select Case formatstring
                Case "yyyy"
                    If serial > 12 Then
                        serial = 1
                        nohead = CInt(nohead) + increment
                    End If

                Case "yyyy-mm"
                    If serial > 12 Then
                        serial = 1
                        nohead = CInt(nohead) + increment
                    End If

                    serial = nohead & separator & serial

                Case formatstring.Contains("yyyy-")


                Case Else
                    If formatstring = "" Then formatstring = no
                    'Adds 0 infront of no to get the desired number of digits
                    Do Until Len(prefix) + Len(CStr(nohead)) + Len(CStr(serial)) + Len(suffix) >= formatstring.Length
                        serial = "0" & CStr(serial)
                    Loop
            End Select



            '
        End If


        Return PrePrefix & prefix & serial & suffix
    End Function
    <Extension>
    Function NewNumber(no As String, Optional increment As Integer = 1, Optional formatstring As String = "", Optional reset As Boolean = False)

        If IsNothing(formatstring) Then

            Return Nothing

        End If



        Dim s = formatstring.Split(":"c)
        Dim _name = String.Empty
        Dim Prefix = String.Empty

        If IsNothing(no) Then
            no = formatstring.Replace("[", "").Replace("]", "").Replace(":", "")
            'no = Format(CInt(Mid(str, Len(_name) + 1, Len(str) - Len(_name))) + increment, 1)
        End If


        For Each n In s
            If n.Contains("[") Then
                Dim sn = n.Replace("[", "").Replace("]", "")



                If sn = "yyyy" Then
                    n = Year(Today)

                ElseIf sn = "Name" Then
                    _name = no.Split("-").First
                    n = String.Empty

                ElseIf IsNumeric(sn) Then
                    'If IsNothing(no) Then
                    '    Dim str = formatstring.Replace("[", "").Replace("]", "").Replace(":", "")
                    '    n = Format(CInt(Mid(str, Len(_name) + 1, Len(str) - Len(_name))) + increment, sn)
                    'Else
                    n = Strings.Format(CInt(Mid(no, Len(_name) + 1, Len(no))) + increment, sn)
                    'End If

                End If
            Else

            End If
            _name = _name + n
        Next

        Return _name
    End Function
    <Extension>
    Function abbreviation(input As String, Optional delimiter As String = " ")
        Dim result = New StringBuilder()
        input.Split(delimiter) _
        .ToList() _
        .ForEach(Sub(word As String)
                     result.Append(word.Substring(0, 1).ToUpper())
                 End Sub)
        Return result.ToString()

    End Function

    <Extension>
    Function Unformat(ByVal MyText)
        Return MyText.Replace(",", "")
    End Function

    <Extension>
    Function ExtractNumber(ByVal value As String) As Integer
        If Not IsNothing(value) Then
            Dim myChars() As Char = value.ToCharArray()
            Dim n As String = ""
            For Each ch As Char In myChars
                If Char.IsDigit(ch) Or Char.IsPunctuation(ch) Then
                    n = n & ch
                End If
            Next
            If n.Length > 0 Then
                Return n
            Else
                Return 0
            End If
        Else
            Return 0
        End If

    End Function
    <Extension>
    Function FormatPhoneNumber(phoneNum As String, phoneFormat As String) As String

        If Not phoneNum = String.Empty Then
            If phoneFormat = "" Then
                ' Default format is (###) ###-####
                phoneFormat = "### ### ####"
            End If

            ' First, remove everything except of numbers
            Dim regexObj As Regex = New Regex("[^\d]")
            phoneNum = regexObj.Replace(phoneNum, "")

            ' Second, format numbers to phone string
            If phoneNum.Length > 0 Then
                phoneNum = Convert.ToInt64(phoneNum).ToString(phoneFormat)
            End If
        End If
        Return phoneNum
    End Function
    '<Extension>
    'Function Justify(Text As String, Font As Font, Width As Integer)
    '    If Not IsNothing(Text) Then
    '        Dim lines() As String = Text.Split({vbCrLf}, StringSplitOptions.None).Select(Function(l) l.Trim()).ToArray()

    '        Dim result As New List(Of String)()

    '        For Each line As String In lines
    '            result.Add(StretchToWidth(line, Font, Width))
    '        Next line

    '        Return result(0)
    '    End If
    '    Return Nothing
    'End Function

    'Function StretchToWidth(ByVal text As String, Font As Font, Width As Integer) As String
    '    If text.Length < 2 Then
    '        Return text
    '    End If

    '    ' A hair space is the smallest possible non-visible character we can insert
    '    Const hairspace As Char = ChrW(&H200A)

    '    ' If we measure just the width of the space we might get too much because of added paddings so we have to do it a bit differently
    '    Dim basewidth As Double = TextRenderer.MeasureText(text, Font).Width
    '    Dim doublewidth As Double = TextRenderer.MeasureText(text & text, Font).Width
    '    Dim doublewidthplusspace As Double = TextRenderer.MeasureText(text & hairspace & text, Font).Width
    '    Dim spacewidth As Double = doublewidthplusspace - doublewidth

    '    'The space we have to fill up with spaces is whatever is left
    '    Dim leftoverspace As Double = Width - basewidth

    '    'Calculate the amount of spaces we need to insert
    '    Dim approximateInserts As Integer = Math.Max(0, CInt(Math.Truncate(Math.Floor(leftoverspace / spacewidth))))

    '    'Insert spaces
    '    Return InsertFillerChar(hairspace, text, approximateInserts)
    'End Function

    Function InsertFillerChar(ByVal filler As Char, ByVal text As String, ByVal inserts As Integer) As String
        Dim result As String = ""
        Dim inserted As Integer = 0

        For i As Integer = 0 To text.Length - 1
            'Add one character of the original text
            result &= text.Chars(i)

            'Only add spaces between characters, not at the end
            If i >= text.Length - 1 Then
                Continue For
            End If

            'Determine how many characters should have been inserted so far
            Dim shouldbeinserted As Integer = CInt(Math.Truncate(inserts * (i + 1) / (text.Length - 1.0)))
            Dim insertnow As Integer = shouldbeinserted - inserted
            For j As Integer = 0 To insertnow - 1
                result &= filler
            Next j
            inserted += insertnow
        Next i

        Return result
    End Function

    Public Function GetDateSpanText(fromDate As DateTime, Optional toDate As DateTime = Nothing) As String
        Try
            Dim years As Integer = 0, months As Integer = 0, days As Integer = 0
            If toDate = Nothing Then toDate = DateTime.Now

            Do Until toDate.AddYears(-1) < fromDate
                years += 1
                toDate = toDate.AddYears(-1)
            Loop

            Do Until toDate.AddMonths(-1) < fromDate
                months += 1
                toDate = toDate.AddMonths(-1)
            Loop

            Do Until toDate.AddDays(-1) < fromDate
                days += 1
                toDate = toDate.AddDays(-1)
            Loop
            If days > 0 Then
                Return String.Format("{0} Months {1} Days", (years * 12) + months, days)
            Else
                Return String.Format("{0} Months", (years * 12) + months)
            End If

        Catch ex As Exception
            Return "Error"
        End Try
    End Function

    Public ReadOnly _base64RegexPattern As Regex = New Regex(BASE64_REGEX_STRING, RegexOptions.Compiled)
    Private Const BASE64_REGEX_STRING As String = "^[a-zA-Z0-9\+/]*={0,3}$"

    <Extension()>
    Function IsBase64(ByVal base64String As String) As Boolean
        Dim rs = (Not String.IsNullOrEmpty(base64String) AndAlso Not String.IsNullOrWhiteSpace(base64String) AndAlso base64String.Length <> 0 AndAlso base64String.Length Mod 4 = 0 AndAlso Not base64String.Contains(" ") AndAlso Not base64String.Contains(vbTab) AndAlso Not base64String.Contains(vbCr) AndAlso Not base64String.Contains(vbLf)) AndAlso (base64String.Length Mod 4 = 0 AndAlso _base64RegexPattern.Match(base64String, 0).Success)
        Return rs
    End Function

    <Extension()>
    Function ParseCsv(fileBytes As Byte() _
                , Optional delimiters As String = ",") As List(Of List(Of String))
        Dim results = New List(Of List(Of String))
        Using stream = New System.IO.MemoryStream(fileBytes)
            Using parser = New Microsoft.VisualBasic.FileIO.TextFieldParser(stream)
                parser.TextFieldType = Microsoft.VisualBasic.FileIO.FieldType.Delimited
                parser.Delimiters = delimiters.Select(Function(letter) letter.ToString).ToArray
                parser.HasFieldsEnclosedInQuotes = True

                ' Parse each line in the file
                While Not parser.EndOfData
                    Dim currentLine = parser.ReadFields
                    results.Add(currentLine.ToList)
                End While
            End Using
        End Using
        Return results
    End Function

    Function GetCode(Codestring As String, digits As Integer) As String
        Dim pass As String = String.Empty
        Dim AllowedChars() As String = {Codestring, digits}
        Dim rnd = New Random()
        While pass.Length < digits
            Dim rndSet As Integer = rnd.Next(0, AllowedChars.Length)
            pass &= AllowedChars(rndSet).Substring(rnd.Next(0, AllowedChars(rndSet).Length), 1)
        End While
        Return pass
    End Function
End Module
