Imports System.Data
Imports Objects

Public Class _branding
    Shared Function GetNavMenu()
        Dim st As New Artwork

        Dim _user As New User
        _user.Employee = New Employee With {.id = 111111, .Company = New Company With {.id = 100002}}

        Return GetAll(100003, _user)

    End Function

    Shared Alist As List(Of Hashtable)
    Shared Function GetAll(objectid As Integer, _user As User, Optional _Objectid As Integer = 0)
        Dim TargetFolder = "GraphicDesign"
        Alist = ReadTable("SELECT stream_id,file_stream FROM " & TargetFolder & " where file_type='svg'", _user.License)

        Dim NavMenu = New List(Of Artwork)


        Dim Streamid = (From r In ds.Tables("ShortText").Select("object=" & objectid & " and field=" & _structure.field.identif.Folder) Select r!value).SingleOrDefault

        If Not IsNothing(Streamid) Then
            Dim rst As List(Of Hashtable) = ReadTable("Select c.is_directory , convert(varchar(64),c.stream_id), filetablerootpath()+c.file_stream.GetFileNamespacePath(), c.name, c.file_type,  CONVERT(varchar(64), d.stream_id) AS Parent FROM GraphicDesign As p INNER JOIN GraphicDesign AS c ON convert(char(64),p.stream_id) = '" & Streamid & "' AND p.path_locator.GetLevel() = 1 AND c.path_locator.IsDescendantOf(p.path_locator) = 1  LEFT OUTER JOIN  GraphicDesign AS d ON c.parent_path_locator = d.path_locator", _user.License)

            If Not IsNothing(rst) Then

                Dim rsts = (From r In rst Select New FileTable With {
                                              .isFolder = r(0),
                                              .FileId = r(1),
                                              .Name = r(3),
                                              .Extension = If(IsDBNull(r(4)), Nothing, r(4)),
                                              .Path = r(2),
                                              .Parent = If(IsDBNull(r(5)), Nothing, r(5))
                }).ToList

                Dim sb = New Dictionary(Of String, Object)
                Dim pos = 0

                For Each r In rsts
                    If pos = 0 Then
                        Dim prnts = r.Path.Split("\")
                        For Each p In prnts
                            If p = TargetFolder Then
                                Exit For
                            End If
                            pos += 1
                        Next
                    End If
                Next

                For Each r In rsts.Where(Function(x) x.isFolder And x.Path.Split("\").Length = pos + 1).ToList
                    Dim sbs = GetChildren(rsts, pos + 1, r.Name)
                    sb.Add(r.Name, sbs)
                Next

                Return sb
            End If
        End If

        Return Nothing

    End Function
    Shared Function GetChildren(rsts As List(Of FileTable), pos As Integer, Name As String)
        Dim sb = New Dictionary(Of String, Object)
        Dim subs = rsts.Where(Function(x) x.isFolder And x.Path.Split("\").Length > pos And x.Path.Split("\").Length <= pos + 1).Where(Function(x) x.Path.Split("\")(pos - 1) = Name).ToList
        For Each r In subs
            Dim sbs = GetChildren(rsts, pos + 1, r.Name)
            If sbs.count = 0 Then
                sbs = rsts.Where(Function(x) Not x.isFolder And x.Path.Split("\").Length > pos).Where(Function(x) x.Path.Split("\")(pos - 1) = Name And x.Path.Split("\")(pos) = r.Name).GroupBy(Function(x) x.Name.Replace("." & x.Extension, String.Empty)).Select(Function(x) x).ToDictionary(Function(x) x.Key, Function(x) x.Select(Function(y) y).ToDictionary(Function(z) z.Extension, Function(z) z.FileId)).ToList
            End If
            If Not sb.ContainsKey(Name) Then sb.Add(r.Name, sbs)
        Next
        Return sb
    End Function

    Shared Function Toxml(rst)
        Dim Root = rst(0)(2)
        Dim xml As New XElement("Menu")
        Dim xa As XAttribute
        Dim xName As String
        Dim xx As XElement

        Dim path = Root
        Dim Cmp = Root.split("\")

        For Each r In rst
            Dim dr = r(2).replace(Root, String.Empty).split("\")
            dr(0) = Cmp(Cmp.length - 1)
            If Not IsDBNull(r(5)) Then
                xx = xml.Descendants("id-" + r(5).ToString).First
            Else
                xx = xml
            End If

            If Not IsNothing(xx) Then
                Dim xl = Nothing

                If r(0) Then
                    xName = "id-" + r(1).ToString
                    xa = New XAttribute("Name", r(3).ToString)
                    xl = New XElement(xName.ToString)
                    xl.add(xa)
                    xx.Add(xl)

                Else

                    If Not IsNothing(xx) Then
                        If Not IsDBNull(r(4)) Then
                            Dim Name = (r(3).ToString.Remove(r(3).length - r(4).length - 1, r(4).length + 1))
                            Dim rname = Name.Split("-")
                            If rname(rname.Length - 1) = "RGB" Or rname(rname.Length - 1) = "CMYK" Then
                                Name = Name.Replace("-" + rname(rname.Length - 1), "")
                            End If

                            xName = "id-" + r(1).ToString

                            Dim nd = xx.Elements.Where(Function(x) x.Attribute("Name").Value = Name).FirstOrDefault

                            If Not IsNothing(nd) Then
                                GetFileType(r, nd)
                                nd.Add(xl)
                            Else
                                xa = New XAttribute("Name", Name)
                                xl = New XElement(xName.ToString)
                                xl.add(xa)

                                GetFileType(r, xl)
                                xx.Add(xl)
                            End If

                        End If
                    End If
                End If
            End If
        Next

        Return xml
    End Function
    Shared Sub GetFileType(r As Hashtable, xl As XElement)
        Dim xfa = New XAttribute("Name", "." + r(4).ToString)
        Dim xfl = New XElement("id-" + r(1).ToString)
        xfl.Add(xfa)
        xl.Add(xfl)
    End Sub
End Class
