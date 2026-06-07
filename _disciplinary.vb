Imports System.Data
Imports Objects

Public Class _disciplinary
    Shared Function GetAll(info As CorrespondenceGetDto) As List(Of Disciplinary)


        'Dim offences = (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.Document & " and field=" & _structure.collection.document.disciplinary)
        '                Join o In ds.Tables("Relation").Select("Field=" & _structure.field.identif.offence) On r!value Equals o!object
        '                Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On o!value Equals a!Object
        '                Join an In ds.Tables("ShortText").Select("Field=" & _language) On a!value Equals an!object
        '                Join t In ds.Tables("LongText").Select("Field=" & _structure.field.Desc.text) On o!value Equals t!object
        '                Group By key = r!value Into c = Group
        '                Select key, Leafs = (From g In c Select New Offence With {.id = key,
        '                                                   .Account = New Identity With {.id = g.a!value, .Name = g.an!value},
        '                                                   .Description = g.t!value
        '                                                   }).ToList).CopyToDataTable


        'Return (From r In ds.Tables("Relation").Select("object=" & _structure.cluster.Document & " and field=" & _structure.collection.document.disciplinary & If(info.id > 0, " and value=" & info.id, Nothing))
        '        Join rn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On r!value Equals rn!object
        '        Join e In ds.Tables("Relation").Select("field=" & _structure.field.identif.employee & If(info.Employeeid > 0, " and value=" & info.Employeeid, Nothing)) On r!value Equals e!object
        '        Join en In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On e!value Equals en!object
        '        Join p In ds.Tables("Relation").Select("field=" & _structure.field.identif.person & If(info.Personid > 0, " and value=" & info.Personid, Nothing)) On e!value Equals p!object
        '        Join pn In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On p!value Equals pn!object
        '        Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On r!value Equals a!Object
        '        Join an In ds.Tables("ShortText").Select("Field=" & _language) On a!value Equals an!object
        '        Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.date) On r!value Equals d!object
        '        Group Join n In offences On r!value Equals n!key Into gn = Group From gnd In gn.DefaultIfEmpty
        '        Select New Disciplinary With {.id = r!value,
        '                                  .Name = rn!value,
        '                                  .Employee = New Employee With {.id = e!value, .Name = en!value, .Person = New Person With {.id = p!value, .Name = pn!value}},
        '                                  .Account = New Identity With {.id = a!value, .Name = an!value},
        '                                  .[Date] = d!value,
        '                                  .Offences = If(IsNothing(gnd), Nothing, gnd(1))
        '                                  }).ToList

        Return Nothing
    End Function
End Class
