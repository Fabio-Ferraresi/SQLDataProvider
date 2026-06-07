Imports System.Data
Imports System.Runtime.CompilerServices
Imports System.Text.Json
Imports Objects
Imports ServiceStack
Imports ServiceStack.Diagnostics
Imports StackExchange.Redis
Imports Syncfusion.Pdf

Public Class _company
    Shared xdoc As New XDocument

    Shared Function GetAll(_info As CompanyDto) As List(Of Company)

        If IsNothing(_info.user) Then
            _info.user = User
        End If

        If Not IsNothing(_info.user.License) Then

            If Not (RedisDb.KeyExists(User.License + ":Companies") And _info.Redis = 0) Then

                ds = cds(_info.user.License)

                Dim documents = _documents.AsTable(New DocumentDto With {.user = _info.user, .Accountid = "_doc.company_"})


                Dim related = (From r In ds.Tables("Relation").Select("Field = " & _structure.field.identif.stakeholder)
                               Join i In ds.Tables("Relation") On r!object Equals i!value
                               Join ni In ds.Tables("ShortText").Select("field=" & _structure.field.identif.stringid) On i!field Equals ni!object
                               Join s In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On r!object Equals s!object
                               Join c In ds.Tables("Relation").Select("Field=" & _structure.field.identif.company & " and value=" & _info.user.Company.id) On r!object Equals c!object
                               Join n In ds.Tables("ShortText").Select("field=" & _structure.field.identif.name) On r!object Equals n!object
                               Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!object Equals a!object
                               Join an In ds.Tables("ShortText").Select("field=" & _structure.field.identif.stringid) On a!value Equals an!object
                               Join d In ds.Tables("date").Select("field=" & _structure.Field.chrono.Date) On r!object Equals d!object
                               Group By key = r!value Into c = Group
                               Select key, Invoice = (From g In c Select New Related With {.id = g.r!Object,
                                                                              .Date = g.d!value,
                                                                              .Name = g.n!value,
                                                                              .Collection = g.ni!value,
                                                                              .Account = g.an!value
                                                                             }
                                                   ).ToList
                 ).CopyToDataTable


                Dim Sections = (From r In ds.Tables("Relation").Select("field=" & _structure.field.companies.section)
                                Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals s!object
                                Group By key = r!object Into c = Group
                                Select key, Leafs = (From g In c Select New Identity With {.id = g.r!value,
                                                           .Name = g.s!value
                                                           }).ToList).CopyToDataTable



                Dim companies = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.identity & " and field=" & _structure.collection.identity.company & If(_info.id > 0, " and value=" & _info.id, Nothing))
                                 Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals s!object
                                 Group Join t In ds.Tables("ShortText").Select("Field=" & _structure.field.companies.tin) On r!value Equals t!object Into gt = Group From gtd In gt.DefaultIfEmpty
                                 Group Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.Acronym) On r!value Equals n!object Into gn = Group From gnd In gn.DefaultIfEmpty
                                 Group Join adr In ds.Tables("Xml").Select("field = " & _structure.field.identif.contacts) On r!value Equals adr!object Into ga = Group From gad In ga.DefaultIfEmpty
                                 Group Join stg In ds.Tables("Xml").Select("field = " & _structure.field.identif.settings) On r!value Equals stg!object Into gs = Group From gsd In gs.DefaultIfEmpty
                                 Group Join section In Sections On r!value Equals section!key Into gc = Group From gcd In gc.DefaultIfEmpty
                                 Group Join rel In related On r!value Equals rel!key Into gr = Group From grd In gr.DefaultIfEmpty
                                 Group Join x In ds.Tables("Xml").Select("field=" & _structure.field.identif.contacts) On r!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                                 Select New Company With {.id = r!value,
                                                          .Name = s!value,
                                                          .Tin = If(Not IsNothing(gtd), gtd!value, Nothing),
                                                          .Acronym = If(Not IsNothing(gnd), gnd!value, Nothing),
                                                          .Address = If(Not IsNothing(gad), gad!value, Nothing),
                                                          .Settings = If(Not IsNothing(gsd), XDocument.Parse(gsd!value), Nothing),
                                                          .Section = If(Not IsNothing(gcd), gcd(1), Nothing),
                                                          .Related = If(Not IsNothing(grd), grd(1), Nothing),
                                                          .Xml = If(Not IsNothing(gxd), gxd!value, Nothing)
                                                         }).ToList

                For Each cmp In companies

                    If IsNothing(cmp.Xml) Then Continue For
                    Dim xdoc = XDocument.Parse(cmp.Xml)

                    Dim _x = xdoc.Element("Profile")

                    _xml.Contacts(_x, cmp)

                    _xml.Documents(_x, cmp)
                Next

                If _info.Redis <> 2 Then
                    Dim ll = (From l In companies
                              Select New HashEntry(l.id, JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(_info.user.License + ":Companies")
                    RedisDb.HashSet(_info.user.License + ":Companies", ll)
                End If
                Return companies
            End If

            If _info.id > 0 Then
                Dim l As New List(Of Company)
                l.Add(JsonSerializer.Deserialize(Of Company)(RedisDb.hashget(_info.user.License + ":Companies", _info.id)))
                Return l

            Else
                Dim _companies As HashEntry() = RedisDb.hashgetall(_info.user.License + ":Companies")
                Return _companies.Select(Function(x) JsonSerializer.Deserialize(Of Company)(x.Value)).ToList

            End If


        End If

        Return Nothing
    End Function
    Shared Function AsTable(info As CompanyDto) As DataTable

        If IsNothing(info.user) Then
            info.user = User
        End If

        Return (From r In GetAll(info)
                Join e In ds.Tables("Relation").Select("field=" & _structure.field.identif.Company) On r.id Equals e!value
                Group By key = e!object Into c = Group
                Select key, Leafs = (From g In c Select g.r).ToList).CopyToDataTable
    End Function

    Shared Function Create(info As CompanyDto)

        If IsNothing(info.user) Then
            info.user = User
        End If


        If Not IsNothing(info.user.License) Then

            Dim svs = New List(Of SaveDto)

            Dim _company As New Company
            _company.Name = info.Name
            _company.id = _data.Insert.NewObject(info.user)

            svs.Add(New SaveDto With {.[Object] = _structure.cluster.identity, .Field = _structure.collection.identity.company, .Value = _company.id})
            svs.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.name, .Value = _company.Name})

            If Not IsNothing(info.Acronym) Then
                _company.Acronym = info.Acronym
                svs.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.Acronym, .Value = _company.Acronym})

            End If

            If Not IsNothing(info.AccessCode) Then
                _company.AccessCode = info.AccessCode
                svs.Add(New SaveDto With {.Object = _company.id, .Field = _structure.field.identif.AccessCode, .Value = _company.AccessCode})
            End If

            '_company.collectionid = _structure.collection.identity.company


            _data.SaveMany(svs, info.user)

            Return _company

        End If
        Return Nothing
    End Function
End Class
Module CompanyModule

    <Extension>
    Function GetCompanyid(_user As User)

        ds = cds(_user.License)

        Return (From c In ds.Tables("ShortText").Select("field=" & _structure.field.identif.guid & " and value='" & _user.Company.Guid & "'")
                Select c!object).SingleOrDefault

    End Function

End Module