Imports System.Data
Imports System.Runtime.CompilerServices

Public Class ObjectShredder(Of T)
    ' Fields 
    Private _fi As System.Reflection.FieldInfo()
    Private _ordinalMap As Dictionary(Of String, Integer)
    Private _pi As System.Reflection.PropertyInfo()
    Private _type As Type

    ' Constructor  
    Public Sub New()
        Me._type = GetType(T)
        Me._fi = Me._type.GetFields
        Me._pi = Me._type.GetProperties
        Me._ordinalMap = New Dictionary(Of String, Integer)
    End Sub

    Public Function ShredObject(ByVal table As DataTable, ByVal instance As T) As Object()
        Dim fi As System.Reflection.FieldInfo() = Me._fi
        Dim pi As System.Reflection.PropertyInfo() = Me._pi
        If (Not instance.GetType Is GetType(T)) Then
            ' If the instance is derived from T, extend the table schema 
            ' and get the properties and fields. 
            Me.ExtendTable(table, instance.GetType)
            fi = instance.GetType.GetFields
            pi = instance.GetType.GetProperties
        End If

        ' Add the property and field values of the instance to an array. 
        Dim values As Object() = New Object(table.Columns.Count - 1) {}
        Dim f As System.Reflection.FieldInfo
        For Each f In fi
            values(Me._ordinalMap.Item(f.Name)) = f.GetValue(instance)
        Next
        Dim p As System.Reflection.PropertyInfo
        For Each p In pi
            values(Me._ordinalMap.Item(p.Name)) = p.GetValue(instance, Nothing)
        Next

        ' Return the property and field values of the instance. 
        Return values
    End Function


    ' Summary:           Loads a DataTable from a sequence of objects. 
    ' source parameter:  The sequence of objects to load into the DataTable.</param> 
    ' table parameter:   The input table. The schema of the table must match that  
    '                    the type T.  If the table is null, a new table is created   
    '                    with a schema created from the public properties and fields  
    '                    of the type T. 
    ' options parameter: Specifies how values from the source sequence will be applied to  
    '                    existing rows in the table. 
    ' Returns:           A DataTable created from the source sequence. 

    Public Function Shred(ByVal source As IEnumerable(Of T), ByVal table As DataTable, ByVal options As LoadOption?) As DataTable

        ' Load the table from the scalar sequence if T is a primitive type. 
        If GetType(T).IsPrimitive Then
            Return Me.ShredPrimitive(source, table, options)
        End If

        ' Create a new table if the input table is null. 
        If (table Is Nothing) Then
            table = New DataTable(GetType(T).Name)
        End If

        ' Initialize the ordinal map and extend the table schema based on type T.
        table = Me.ExtendTable(table, GetType(T))

        ' Enumerate the source sequence and load the object values into rows.
        table.BeginLoadData()
        Using e As IEnumerator(Of T) = source.GetEnumerator
            Do While e.MoveNext
                If options.HasValue Then
                    table.LoadDataRow(Me.ShredObject(table, e.Current), options.Value)
                Else
                    table.LoadDataRow(Me.ShredObject(table, e.Current), True)
                End If
            Loop
        End Using
        table.EndLoadData()

        ' Return the table. 
        Return table
    End Function


    Public Function ShredPrimitive(ByVal source As IEnumerable(Of T), ByVal table As DataTable, ByVal options As LoadOption?) As DataTable
        ' Create a new table if the input table is null. 
        If (table Is Nothing) Then
            table = New DataTable(GetType(T).Name)
        End If
        If Not table.Columns.Contains("Value") Then
            table.Columns.Add("Value", GetType(T))
        End If

        ' Enumerate the source sequence and load the scalar values into rows.
        table.BeginLoadData()
        Using e As IEnumerator(Of T) = source.GetEnumerator
            Dim values As Object() = New Object(table.Columns.Count - 1) {}
            Do While e.MoveNext
                values(table.Columns.Item("Value").Ordinal) = e.Current
                If options.HasValue Then
                    table.LoadDataRow(values, options.Value)
                Else
                    table.LoadDataRow(values, True)
                End If
            Loop
        End Using
        table.EndLoadData()

        ' Return the table. 
        Return table
    End Function

    Public Function ExtendTable(ByVal table As DataTable, ByVal type As Type) As DataTable
        ' Extend the table schema if the input table was null or if the value  
        ' in the sequence is derived from type T. 
        Dim f As System.Reflection.FieldInfo
        Dim p As System.Reflection.PropertyInfo

        For Each f In type.GetFields
            If Not Me._ordinalMap.ContainsKey(f.Name) Then
                Dim dc As DataColumn

                ' Add the field as a column in the table if it doesn't exist 
                ' already.
                dc = IIf(table.Columns.Contains(f.Name), table.Columns.Item(f.Name), table.Columns.Add(f.Name, f.FieldType))

                ' Add the field to the ordinal map. 
                Me._ordinalMap.Add(f.Name, dc.Ordinal)
            End If

        Next

        For Each p In type.GetProperties
            If Not Me._ordinalMap.ContainsKey(p.Name) Then
                ' Add the property as a column in the table if it doesn't exist 
                ' already. 
                Dim dc As DataColumn
                dc = IIf(table.Columns.Contains(p.Name), table.Columns.Item(p.Name), table.Columns.Add(p.Name, p.PropertyType))

                ' Add the property to the ordinal map. 
                Me._ordinalMap.Add(p.Name, dc.Ordinal)
            End If
        Next

        ' Return the table. 
        Return table
    End Function

End Class
Public Module CustomLINQtoDataSetMethods
    <Extension()>
    Public Function CopyToDataTable(Of T)(ByVal source As IEnumerable(Of T)) As DataTable
        Return New ObjectShredder(Of T)().Shred(source, Nothing, Nothing)
    End Function

    <Extension()>
    Public Function CopyToDataTable(Of T)(ByVal source As IEnumerable(Of T), ByVal table As DataTable, ByVal options As LoadOption?) As DataTable
        Return New ObjectShredder(Of T)().Shred(source, table, options)
    End Function


End Module
Public Class Extensions
    'invoice|date|customer|invaccount|finance|account|amount|

    Public Enum PivotAction
        Sum = 1
        Min = 2
        Max = 3
        Count = 4
    End Enum
    Public Shared Function Pivot(ByVal SourceTable As DataTable,
                          ByVal Cols() As String,
                          ByVal PrimaryKeyColumn As String,
                          ByVal PivotNameColumn As String,
                          ByVal PivotValueColumn As String,
                          ByVal PivotAction As PivotAction,
                          Optional Sum As Boolean = False) As DataTable

        'We're checking if our Column names match the SourceTable
        If (IsNothing(SourceTable.Columns(PrimaryKeyColumn)) Or
                     IsNothing(SourceTable.Columns(PivotNameColumn)) Or
                     IsNothing(SourceTable.Columns(PivotValueColumn))) Then
            'Some or all Columns are missing
            Throw New Exception("Columns specified in the parameters list are missing!")
            Return Nothing
        End If

        Dim dt As New DataTable
        Dim Dv = SourceTable.DefaultView
        Dv.Sort = PivotNameColumn
        Dim keys(0) As DataColumn




        Dim PrimaryColType As Type = SourceTable.Columns(PrimaryKeyColumn).DataType
        dt.Columns.Add(New DataColumn(PrimaryKeyColumn, PrimaryColType))

        For Each c In Cols
            Dim colstype As Type = SourceTable.Columns(c).DataType
            dt.Columns.Add(New DataColumn(c, colstype))
        Next



        For i As Integer = 0 To Dv.Count - 1
            If Not dt.Columns.Contains(Dv.Item(i).Row.Item(PivotNameColumn).ToString) Then ' (dt.Columns(Dv.Item(i).Item(PivotNameColumn)) Is Nothing) Then
                dt.Columns.Add(New DataColumn(Dv.Item(i).Row.Item(PivotNameColumn).ToString, SourceTable.Columns(PivotValueColumn).DataType))
            End If
        Next


        keys(0) = dt.Columns(0)
        dt.PrimaryKey = keys

        Dim dr As DataRow

        For i = 0 To SourceTable.DefaultView.Count - 1
            If (dt.Rows.Find(SourceTable.DefaultView(i).Item(PrimaryKeyColumn)) Is Nothing) Then
                'If the DataRow with specified Column Does Not exist, we must add it
                dr = dt.NewRow
                dr.Item(PrimaryKeyColumn) = SourceTable.DefaultView(i).Item(PrimaryKeyColumn)

                For Each c In Cols
                    If c.ToLower = "serial" Then
                        If SourceTable.DefaultView(i).Item(c) > 0 Then
                            dr.Item(c) = SourceTable.DefaultView(i).Item(c)
                        Else
                            'dr.Item(c) = CInt(SourceTable.DefaultView(i).Item(PrimaryKeyColumn)).Serial 'New _object(CInt(SourceTable.DefaultView(i).Item(PrimaryKeyColumn))).GetSerial
                        End If
                    Else
                        dr.Item(c) = SourceTable.DefaultView(i).Item(c)
                    End If

                Next

                dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn).ToString) = SourceTable.DefaultView(i).Item(PivotValueColumn)
                dt.Rows.Add(dr)
            Else

                'We retrieve the DataRow in question and update/insert pivoted values
                dr = dt.Rows.Find(SourceTable.DefaultView(i).Item(PrimaryKeyColumn))

                If dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn).ToString) Is DBNull.Value Then
                    'This is the first time we write to a cell
                    Select Case PivotAction
                        Case PivotAction.Count
                            dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn)) = 1
                        Case Else
                            dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn).ToString) = SourceTable.DefaultView(i).Item(PivotValueColumn)

                    End Select
                Else
                    'This is not the first time we write to a cell, so we update the values
                    'according to the PivotAction specified
                    Select Case PivotAction
                        Case PivotAction.Count
                            dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn)) = dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn)) + 1
                        Case PivotAction.Max
                            If (SourceTable.DefaultView(i).Item(PivotValueColumn) > dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn))) Then
                                dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn)) = SourceTable.DefaultView(i).Item(PivotValueColumn)
                            End If
                        Case PivotAction.Min
                            If (SourceTable.DefaultView(i).Item(PivotValueColumn) < dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn))) Then
                                dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn)) = SourceTable.DefaultView(i).Item(PivotValueColumn)
                            End If
                        Case PivotAction.Sum
                            dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn).ToString) += SourceTable.DefaultView(i).Item(PivotValueColumn)
                        Case Else
                            dr.Item(SourceTable.DefaultView(i).Item(PivotNameColumn).ToString) = SourceTable.DefaultView(i).Item(PivotValueColumn)
                    End Select
                End If
            End If
        Next

        If Sum Then
            dt.Columns.Add(New DataColumn("Sum", SourceTable.Columns(PivotValueColumn).DataType))
            Dim S As Decimal = 0
            For i As Integer = 0 To dt.Rows.Count - 1
                S = 0
                For j As Integer = 0 To dt.Columns.Count - 2
                    If dt.Columns(j).ColumnName = PrimaryKeyColumn Or dt.Columns(j).ColumnName = "Sum" Or Cols.ToList.Contains(dt.Columns(j).ColumnName) Then
                        'do nothing
                    Else
                        If (dt.Rows(i).Item(j) Is DBNull.Value) Then
                            S = S + 0
                        Else
                            S = S + CDbl(dt.Rows(i).Item(j))
                        End If

                    End If
                Next
                dt.Rows(i).Item("Sum") = S
            Next
        End If
        Return dt



    End Function



End Class