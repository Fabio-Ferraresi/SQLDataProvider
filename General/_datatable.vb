Imports System.Data

Public Class _datatable
    Shared Function CreateTable(Table As String)

        Select Case Table
            Case "Persons List"
                Dim t As New DataTable
                t.Columns.Add("Name", Type.GetType("System.String"))
                t.Columns.Add("Birth Date", Type.GetType("System.DateTime"))
                t.Columns.Add("Mobile", Type.GetType("System.String"))
                t.Columns.Add("Domicile", Type.GetType("System.String"))
                t.Columns.Add("Education", Type.GetType("System.String"))
                Return t

            Case "Documents List"
                Dim t As New DataTable
                t.Columns.Add("Name", Type.GetType("System.String"))
                t.Columns.Add("Date", Type.GetType("System.DateTime"))
                t.Columns.Add("Sender", Type.GetType("System.String"))
                t.Columns.Add("Recipient", Type.GetType("System.String"))
                t.Columns.Add("Subject", Type.GetType("System.String"))
                Return t


        End Select
        Return Nothing
    End Function
End Class
