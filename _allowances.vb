Imports System.Data
Imports System.Runtime
Imports Objects

Public Class _allowances
    Shared Function GetAll(info As ContractDto) As List(Of Welfare)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)


            Return (From w In ds.Tables("Relation").Select("field=" & _structure.field.employment.welfare)
                    Join a In ds.Tables("Relation").Select("field=" & _structure.Field.Employment.Allowance) On w!value Equals a!object
                    Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                    Join r In ds.Tables("Relation").Select("field=" & _structure.field.document.contract) On w!object Equals r!value
                    Group Join x In ds.Tables("Relation").Select("field=" & _structure.field.generic.Scale) On w!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                    Group Join xv In ds.Tables("Decimal") On If(IsNothing(gxd), a!value, gxd!value) Equals xv!object Into gm = Group From gmd In gm.DefaultIfEmpty
                    Group Join xb In ds.Tables("Integer") On If(IsNothing(gxd), a!value, gxd!value) Equals xb!object Into gb = Group From gbd In gb.DefaultIfEmpty
                    Group Join xt In ds.Tables("Integer").Select("field=" & _structure.field.generic.taxable) On If(IsNothing(gxd), Nothing, gxd!value) Equals xt!object Into gt = Group From gtd In gt.DefaultIfEmpty
                    Group Join xn In ds.Tables("ShortText") On If(IsNothing(gxd), Nothing, gxd!value) Equals xn!object Into gn = Group From gnd In gn.DefaultIfEmpty
                    Select New Welfare With {.id = r!value,
                                           .Allowances = New Allowance With {.id = w!value,
                                                                              .Account = New Account With {.id = a!value, .Name = an!value},
                                                                              .Name = an!value & If(IsNothing(gnd), Nothing, " - " & gnd!value),
                                                                              .Value = If(IsNothing(gbd), 0, gmd!value),
                                                                              .Base = If(IsNothing(gbd), 0, gbd!value),
                                                                              .Amount = If(IsNothing(gmd), 0, gmd!value),
                                                                              .Taxable = If(IsNothing(gtd), 1, gtd!value)}
                                           }).ToList


        End If
        Return Nothing

    End Function

    Shared Function AsTable(info As ContractDto) As DataTable
        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then
            Return (From r In GetAll(info)
                    Group By key = r.id Into c = Group
                    Select key, Leafs = (From g In c Select g.Allowances).ToList).CopyToDataTable
        End If
        Return Nothing
    End Function

    Shared Sub Create(info As WelfareDto)

        If IsNothing(info.user) Then
            info.user = User
        End If
        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)

            Dim SaveList = New List(Of SaveDto)
            Dim newobject = _data.Insert.NewObject(info.user)

            Dim _allowance = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.Definition.Allowance)
                              Join a In ds.Tables("ShortText").Select("value='" & info.Name & "'") On r!value Equals a!object
                              Select r!value).SingleOrDefault

            If IsNothing(_allowance) Then
                SaveList.Add(New SaveDto With {.Object = _structure.cluster.definition, .Field = _structure.collection.Definition.Allowance, .Value = newobject})
                SaveList.Add(New SaveDto With {.Object = newobject, .Field = info.user.Language, .Value = info.Name})
                _data.SaveMany(SaveList, info.user)
                _allowance = newobject
            End If

            SaveList = New List(Of SaveDto)

            Dim _scale = (From r In ds.Tables("Relation").Select("object=" & _allowance & " and field=" & _structure.field.generic.Scale)
                          Join a In ds.Tables("ShortText").Select("value='" & info.Allowances.Scale & "'") On r!value Equals a!object
                          Select r!value).SingleOrDefault

            If IsNothing(_scale) Then
                _scale = _data.Insert.NewObject(info.user)

                SaveList.Add(New SaveDto With {.Object = _allowance, .Field = _structure.field.generic.Scale, .Value = _scale})
                SaveList.Add(New SaveDto With {.Object = _scale, .Field = _structure.field.quant.amount, .Value = info.Allowances.Amount})
                SaveList.Add(New SaveDto With {.Object = _scale, .Field = info.user.Language, .Value = info.Allowances.Scale})
                If info.Allowances.Taxable Then
                    SaveList.Add(New SaveDto With {.Object = _scale, .Field = _structure.field.generic.taxable, .Value = CInt(info.Allowances.Taxable)})
                End If
            End If

            Dim _exists = (From r In ds.Tables("Relation").Select("object=" & info.Contractid & " and field=" & _structure.field.employment.welfare & " and value=" & _allowance)
                           Select r!value).SingleOrDefault

            If Not _exists Then
                SaveList.Add(New SaveDto With {.Object = info.Contractid, .Field = _structure.field.employment.welfare, .Value = _allowance})
            End If

            _data.SaveMany(SaveList, info.user)
        End If
    End Sub

    Shared Function AllowancesGet(info As WelfareDto)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            ds = cds(info.user.License)


            Dim Scale = (From a In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.definition.allowance)
                         Group Join x In ds.Tables("Relation").Select("field=" & _structure.element.child) On a!value Equals x!object Into gx = Group From gxd In gx.DefaultIfEmpty
                         Group Join xv In ds.Tables("Decimal") On If(IsNothing(gxd), a!value, gxd!value) Equals xv!object Into gm = Group From gmd In gm.DefaultIfEmpty
                         Group Join xb In ds.Tables("Integer") On If(IsNothing(gxd), a!value, gxd!value) Equals xb!object Into gb = Group From gbd In gb.DefaultIfEmpty
                         Group Join xt In ds.Tables("Integer").Select("field=" & _structure.field.generic.taxable) On If(IsNothing(gxd), Nothing, gxd!value) Equals xt!object Into gt = Group From gtd In gt.DefaultIfEmpty
                         Group Join xn In ds.Tables("ShortText") On If(IsNothing(gxd), Nothing, gxd!value) Equals xn!object Into gn = Group From gnd In gn.DefaultIfEmpty
                         Group By key = a!value Into c = Group
                         Select key, Leafs = (From g In c Select New Allowance With {.id = If(IsNothing(g.gxd), 0, g.gxd!value),
                                                    .Name = If(IsNothing(g.gnd), 0, g.gnd!value),
                                                    .Value = If(IsNothing(g.gbd), 0, g.gmd!value),
                                                    .Base = If(IsNothing(g.gbd), 0, g.gbd!value),
                                                    .Amount = If(IsNothing(g.gmd), 0, g.gmd!value),
                                                    .Taxable = If(IsNothing(g.gtd), 1, g.gtd!value)
                                           }).ToList).CopyToDataTable


            Return (From a In ds.Tables("Relation").Select("object=" & _structure.cluster.definition & " and field=" & _structure.collection.definition.allowance)
                    Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                    Group Join x In Scale On x!key Equals a!value Into gx = Group From gxd In gx.DefaultIfEmpty
                    Select New Allowances With {.id = a!value,
                                                .Name = an!value,
                                                .Scale = If(Not IsNothing(gxd), gxd(1), Nothing)
                                           }).ToList


        End If
        Return Nothing

    End Function
End Class
