Imports System.Data
Imports System.Text.Json
Imports Objects
Imports StackExchange.Redis

Public Class _loan

    Shared Function GetAll(info As LoanDto) As List(Of Loan)

        If IsNothing(info.user) Then
            info.user = User
        End If

        If Not IsNothing(info.user.License) Then

            If Not (RedisDb.KeyExists(info.user.License + ":Loans") And info.Redis = 0) Then

                Dim Repayments = New DataTable
                If 1 And info.LoanInfo Then

                    Repayments = (From r In ds.Tables("Relation").Select("field=" & _structure.field.document.repayment)
                                  Join m In ds.Tables("Decimal").Select("Field=" & _structure.field.quant.amount) On r!value Equals m!object
                                  Join d In ds.Tables("Relation").Select("Field=" & _structure.field.chrono.period) On r!value Equals d!object
                                  Join dn In ds.Tables("ShortText").Select("Field=" & info.user.Language) On d!value Equals dn!object
                                  Join ds In ds.Tables("Date").Select("Field=" & _structure.field.chrono.datestart) On d!value Equals ds!object
                                  Join de In ds.Tables("Date").Select("Field=" & _structure.field.chrono.dateend) On d!value Equals de!object
                                  Group By key = r!object Into c = Group
                                  Select key, Details = (From g In c Select New Payment With {.id = g.r!value,
                                                                                 .Period = New Period With {.id = g.d!value, .Name = g.dn!value, .DateStart = g.ds!value, .DateEnd = g.de!value},
                                                                                 .Amount = g.m!value
                                                                                 }).ToList.OrderBy(Function(x) x.Period.Name).ToList).CopyToDataTable

                End If
                'Dim Loanss = (From e In _correspondence.Getdoc(info.Employeeid, _structure.field.document.loan)
                '              Join n In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On e!documentid Equals n!object
                '              Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On e!documentid Equals a!object
                '              Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                '              Join l In ds.Tables("Relation").Select("Field=" & _structure.field.document.loan) On e!documentid Equals l!object
                '              Select e!documentid).ToList

                Dim Loans = (From e In _correspondence.Getdoc(info.Employeeid, _structure.field.document.loan)
                             Join a In ds.Tables("Relation").Select("Field=" & _structure.field.identif.account) On e!documentid Equals a!object
                             Join an In ds.Tables("ShortText").Select("Field=" & info.user.Language) On a!value Equals an!object
                             Join l In ds.Tables("Relation").Select("Field=" & _structure.field.document.loan) On e!documentid Equals l!object
                             Join ln In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.name) On l!value Equals ln!object
                             Join m In ds.Tables("Decimal").Select("Field=" & _structure.field.quant.amount) On l!value Equals m!object
                             Join d In ds.Tables("Date").Select("Field=" & _structure.field.chrono.DateStart) On l!value Equals d!object
                             Group Join t In ds.Tables("Integer").Select("Field=" & _structure.field.quant.tenure) On l!value Equals t!object Into gt = Group From gtd In gt.DefaultIfEmpty
                             Group Join p In ds.Tables("Decimal").Select("Field=" & _structure.field.quant.Percentage) On l!value Equals p!object Into gp = Group From gpd In gp.DefaultIfEmpty
                             Group Join rp In Repayments On l!value Equals rp!key Into gr = Group From grd In gr.DefaultIfEmpty
                             Select New Loan With {.id = l!value,
                                                .Employee = e!employeeid,
                                                .Name = ln!value,
                                                .DateStart = d!value,
                                                .Account = New Account With {.id = a!value, .Name = an!value},
                                                .Amount = m!value,
                                                .Tenure = If(IsNothing(gtd), Nothing, gtd(1)),
                                                .Percentage = If(IsNothing(gpd), Nothing, gpd!value),
                                                .Remain = If(IsNothing(grd), 0, grd(1).count),
                                                .Repayments = If(IsNothing(grd), Nothing, grd(1)),
                                                .Emi = If(IsNothing(gtd), Nothing, Math.Round(.Amount / .Tenure, 2)),
                                                .Paid = If(Not IsNothing(.Repayments), .Repayments.Sum(Function(x) x.Amount), Nothing),
                                                .Due = .Amount - .Paid
                                                }).ToList


                If info.Redis <> 2 Then
                    Dim ll = (From l In Loans
                              Select New HashEntry(l.id, System.Text.Json.JsonSerializer.Serialize(l).ToString)).ToArray()
                    RedisDb.KeyDelete(info.user.License + ":Loans")
                    RedisDb.HashSet(info.user.License + ":Loans", ll)
                End If

                Return Loans


            End If

            If info.Loanid > 0 Then
                Dim l As New List(Of Loan)
                l.Add(JsonSerializer.Deserialize(Of Loan)(RedisDb.hashget(info.user.License + ":Loans", info.Loanid)))
                Return l

            Else
                Dim _loans As HashEntry() = RedisDb.hashgetall(info.user.License + ":Loans")
                Return _loans.Select(Function(x) JsonSerializer.Deserialize(Of Loan)(x.Value)).ToList

            End If


        End If

        Return Nothing

    End Function
    Shared Function AsTable(info As LoanDto) As DataTable

        If IsNothing(info.user) Then
            info.user = User
        End If

        Return (From r In GetAll(info)
                Group By key = r.Employee Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
    End Function
    Shared Function AsDetailTable(info As LoanDto) As DataTable
        Return (From r In GetAll(info)
                Group By key = r.Employee Into c = Group
                Select key, Leafs = (From g In c Select g).ToList).CopyToDataTable
    End Function

End Class

