Imports System.Data
Imports Microsoft.Identity.Client.Cache
Imports Objects
Imports ServiceStack
Imports SkiaSharp


Public Class _sidebar

    Shared Function GetNodes(_user As User)

        If Not IsNothing(_user.License) Then
            ds = cds(_user.License)

            If Not IsNothing(_user.Role.Sidebar) Then

                Return (From r In ds.Tables("Relation").Select("Object = " & _user.Role.Sidebar & " And Field = " & _structure.field.user.node)
                        Join s In ds.Tables("ShortText").Select("Field=" & _structure.field.identif.stringid) On r!value Equals s!object
                        Group Join ol In ds.Tables("Relation").Select("Field = " & _structure.element.OrderList) On r!object Equals ol!object Into gl = Group From gld In gl.DefaultIfEmpty
                        Group Join o In ds.Tables("Integer") On If(IsNothing(gld), Nothing, gld!value) Equals o!object And o!field Equals r!value Into go = Group From gol In go.DefaultIfEmpty
                        Order By If(IsNothing(gol), r!value, gol!value)
                        Select id = r!value, stringid = s!value).ToDictionary(Function(x) x.id, Function(x) x.stringid)
            End If
        End If
        Return Nothing
    End Function
    Shared Function GetSidebar(user As User)

        If IsNothing(user.License) Then Return Nothing

        Dim nodes As New Nodes

        If Not IsNothing(_structure) Then

            For Each n In GetNodes(user)

                Dim xnd = _xml.Load(New XmlGetDto With {.objectid = n.key, .field = _structure.field.identif.sidebars, .user = user})

                If IsNothing(xnd) Then Continue For
                Dim nd = xnd.Element("Node")

                If Not IsNothing(nd) Then
                    Dim node As New Node With {.stringid = nd.Attribute("stringid")?.Value, .Id = n.key, .Xml = xnd.ToString}

                    If Not IsNothing(nd.Element("OnNode")) Then
                        node.OnNode = New OnNode With {.DataViewer = ParseDataViewer(nd.Element("OnNode")?.Element("DataViewer"))}
                    End If

                    If Not IsNothing(nd.Element("OnLeaf")) Then
                        node.OnLeaf = New OnLeaf With {.DataViewer = ParseDataViewer(nd.Element("OnLeaf")?.Element("DataViewer"))}
                    End If

                    If Not IsNothing(nd.Element("OnExpand")) Then
                        node.OnExpand = New OnExpand
                        If Not IsNothing(nd.Element("OnExpand").Element("Group")) Then
                            node.OnExpand.Group = New Group
                            node.OnExpand.Group.StringId = nd.Element("OnExpand")?.Element("Group")?.Attribute("id")?.Value
                            node.OnExpand.Group.id = nd.Element("OnExpand")?.Element("Group")?.Attribute("id")?.Value.stringidid
                            node.OnExpand.Group.Order = nd.Element("OnExpand")?.Element("Group")?.Attribute("order")?.Value.stringidid
                            node.OnExpand.Group.LoadChildren = Boolean.Parse(If(nd.Element("OnExpand")?.Element("Group")?.Attribute("loadchildren")?.Value, "True"))
                            If node.OnExpand.Group.id > 0 Then
                                node.OnExpand.Group.Children = node.OnExpand.Group.Ordered(user)
                                node.AccountId = node.OnExpand.Group.id
                                For Each child In node.OnExpand.Group.Children
                                    AddChildren(child)
                                Next
                            End If
                        End If

                        If Not IsNothing(nd.Element("OnExpand").Element("Items")) Then
                            For Each item In nd.Element("OnExpand").Element("Items").Elements
                                If IsNothing(node.OnExpand.Group.Children) Then node.OnExpand.Group.Children = New List(Of Group)
                                node.OnExpand.Group.Children.Add(New [Group] With {.id = item.Attribute("id").Value.stringidid})
                                Dim a = 0
                            Next
                        End If

                    End If
                    nodes.NodesList.Add(node)
                End If
            Next
        End If
        Return nodes
    End Function

    Shared Sub AddChildren(child As Group)
        For Each leaf In child.Ordered(User)
            If Not IsNothing(leaf) Then
                If IsNothing(child.Children) Then child.Children = New List(Of Group)
                If child.isGroup() = True OrElse (child.isGroup() = False AndAlso child.LoadChildren = True) Then
                    child.Children.Add(leaf)
                    AddChildren(leaf)
                End If
            End If
        Next
    End Sub
    Shared Function ParseDataViewer(dataViewerElem As XElement) As DataViewer
        Dim dataViewer As New DataViewer()

        If dataViewerElem IsNot Nothing Then

            If Not IsNothing(dataViewerElem.Element("DataSource")) Then
                dataViewer.Datasource = New DataSource With {
                .ObjectType = dataViewerElem.Element("DataSource").Attribute("objecttype")?.Value,
                .Endpoint = dataViewerElem.Element("DataSource").Attribute("endpoint")?.Value,
                .Period = dataViewerElem.Element("DataSource").Attribute("period")?.Value,
                .Payload = dataViewerElem.Element("DataSource").Attribute("payload")?.Value,
                .Namefrom = dataViewerElem.Element("DataSource").Attribute("namefrom")?.Value
                }

            End If
            If Not IsNothing(dataViewerElem.Element("Panels")) Then
                For Each panelElem As XElement In dataViewerElem.Element("Panels").Elements("Panel")
                    Dim panel As New Panel With {.Id = panelElem.Attribute("id")?.Value,
                                                 .Properties = New Objects.Properties With {
                                                 .Width = panelElem.Element("Properties")?.Attribute("width")?.Value
                    }
                }
                    If Not IsNothing(panelElem.Element("Component")) Then

                        For Each componentElem As XElement In panelElem.Elements("Component")
                            Dim component As New Component()
                            component.Id = componentElem.Attribute("id")?.Value
                            component.Type = componentElem.Attribute("type")?.Value
                            'component.Datasource = componentElem.Attribute("datasource")?.Value
                            component.Features = New Features()


                            Dim featuresElement As XElement = componentElem.Element("Features")
                            If Not IsNothing(featuresElement) Then
                                component.Features.Sorting = If(IsNothing(featuresElement.Attribute("sorting")), False, componentElem.Element("Features")?.Attribute("sorting"))
                                component.Features.Selection = If(IsNothing(featuresElement.Attribute("selection")), False, componentElem.Element("Features")?.Attribute("selection"))
                                component.Features.Checkbox = If(IsNothing(featuresElement.Attribute("checkbox")), False, componentElem.Element("Features")?.Attribute("checkbox"))
                                component.Features.Grouping = If(IsNothing(featuresElement.Attribute("grouping")), False, componentElem.Element("Features")?.Attribute("grouping"))
                                component.Features.Filtering = If(IsNothing(featuresElement.Attribute("filtering")), False, componentElem.Element("Features")?.Attribute("filtering"))
                                component.Features.Pdf = If(IsNothing(featuresElement.Attribute("pdf")), False, componentElem.Element("Features")?.Attribute("pdf"))
                                component.Features.Excel = If(IsNothing(featuresElement.Attribute("excel")), False, componentElem.Element("Features")?.Attribute("excel"))
                                component.Features.Gridlines = componentElem.Element("Features")?.Attribute("gridlines")?.Value
                            End If

                            If Not IsNothing(componentElem.Element("Columns")) Then
                                For Each colElem As XElement In componentElem.Element("Columns").Elements("Col")
                                    Dim column As New Column With {
                                                                    .Field = colElem.Attribute("field")?.Value,
                                                                    .Label = colElem.Attribute("label")?.Value,
                                                                    .Width = colElem.Attribute("width")?.Value,
                                                                    .Type = colElem.Attribute("type")?.Value,
                                                                    .Edit = colElem.Attribute("edit")?.Value,
                                                                    .Format = If(IsNothing(colElem.Attribute("format")), If(.Type = "decimal", "#,##0.00", If(.Type = "date", "dd MMM yy", Nothing)), colElem.Attribute("format").Value),
                                                                    .Align = If(IsNothing(colElem.Attribute("align")), If(.Type = "decimal", "right", If(.Type = "date", "center", Nothing)), colElem.Attribute("align").Value),
                                                                    .Sort = colElem.Attribute("sort")?.Value,
                                                                    .HasTemplate = If(colElem.Attribute("template")?.Value = "true", True, False)
                                                                }
                                    component.Columns.Add(column)
                                Next
                            End If

                            If Not IsNothing(componentElem.Element("Tabs")) Then
                                For Each tabElem As XElement In componentElem.Element("Tabs").Elements("Tab")
                                    Dim tabComponent = New Component
                                    If Not IsNothing(tabElem.Element("Component")) Then
                                        Dim tcomponent As XElement = tabElem.Element("Component")

                                        tabComponent.Features = New Features()

                                        Dim TabsfeaturesElement As XElement = tcomponent.Element("Features")
                                        If Not IsNothing(TabsfeaturesElement) Then
                                            tabComponent.Features.Sorting = If(IsNothing(TabsfeaturesElement.Attribute("sorting")), False, tcomponent.Element("Features")?.Attribute("sorting"))
                                            tabComponent.Features.Selection = If(IsNothing(TabsfeaturesElement.Attribute("selection")), False, tcomponent.Element("Features")?.Attribute("selection"))
                                            tabComponent.Features.Checkbox = If(IsNothing(TabsfeaturesElement.Attribute("checkbox")), False, tcomponent.Element("Features")?.Attribute("checkbox"))
                                            tabComponent.Features.Grouping = If(IsNothing(TabsfeaturesElement.Attribute("grouping")), False, tcomponent.Element("Features")?.Attribute("grouping"))
                                            tabComponent.Features.Filtering = If(IsNothing(TabsfeaturesElement.Attribute("filtering")), False, tcomponent.Element("Features")?.Attribute("filtering"))
                                            tabComponent.Features.Pdf = If(IsNothing(TabsfeaturesElement.Attribute("pdf")), False, tcomponent.Element("Features")?.Attribute("pdf"))
                                            tabComponent.Features.Excel = If(IsNothing(TabsfeaturesElement.Attribute("excel")), False, tcomponent.Element("Features")?.Attribute("excel"))
                                            tabComponent.Features.Gridlines = tcomponent.Element("Features")?.Attribute("gridlines")?.Value
                                        End If

                                        If Not IsNothing(tcomponent.Element("Columns")) Then
                                            For Each colElem As XElement In tcomponent.Element("Columns").Elements("Col")
                                                Dim column As New Column With {
                                                                                .Field = colElem.Attribute("field")?.Value,
                                                                                .Label = colElem.Attribute("label")?.Value,
                                                                                .Width = colElem.Attribute("width")?.Value,
                                                                                .Type = colElem.Attribute("type")?.Value,
                                                                                .Edit = colElem.Attribute("edit")?.Value,
                                                                                .Format = colElem.Attribute("format")?.Value,
                                                                                .Align = colElem.Attribute("align")?.Value,
                                                                                .Sort = colElem.Attribute("sort")?.Value,
                                                                                .HasTemplate = If(colElem.Attribute("template")?.Value = "true", True, False)
                                                                            }
                                                tabComponent.Columns.Add(column)
                                            Next
                                        End If

                                        If Not IsNothing(tcomponent.Element("Cards")) Then
                                            Dim card As New Card With {.Component = New Component}
                                            tabComponent.Cards.Add(card)
                                            For Each cardElem As XElement In tcomponent.Element("Cards").Elements
                                                If cardElem.Name.LocalName = "ContextMenu" Then
                                                    For Each itemElem As XElement In cardElem.Elements
                                                        Dim item As CntxtMenuItem = ParseContextMenuItem(itemElem)
                                                        card.Component.ContextMenu.Items.Add(item)
                                                    Next
                                                End If
                                            Next


                                        End If

                                        If Not IsNothing(tcomponent.Element("Forms")) Then
                                            For Each form As XElement In tcomponent.Element("Forms").Elements("Form")
                                                For Each colElem As XElement In tcomponent.Element("Forms").Elements("Form")
                                                    Dim column As New Column With {
                                                                                    .Field = colElem.Attribute("field")?.Value,
                                                                                    .Label = colElem.Attribute("label")?.Value,
                                                                                    .Width = colElem.Attribute("width")?.Value,
                                                                                    .Type = colElem.Attribute("type")?.Value,
                                                                                    .Edit = colElem.Attribute("edit")?.Value,
                                                                                    .Format = colElem.Attribute("format")?.Value,
                                                                                    .Align = colElem.Attribute("align")?.Value,
                                                                                    .Sort = colElem.Attribute("sort")?.Value,
                                                                                    .HasTemplate = If(colElem.Attribute("template")?.Value = "true", True, False)
                                                                                }
                                                    tabComponent.Columns.Add(column)
                                                Next
                                            Next
                                        End If

                                        If Not IsNothing(tcomponent.Element("ContextMenu")) Then
                                            Dim item As New CntxtMenuItem
                                            For Each itemElem As XElement In tcomponent.Element("ContextMenu").Elements
                                                If Not IsNothing(itemElem.Element("Items")) Then
                                                    item = ParseContextMenuGroup(itemElem)
                                                Else
                                                    item = ParseContextMenuItem(itemElem)
                                                End If
                                                tabComponent.ContextMenu.Items.Add(item)
                                            Next
                                        End If
                                        'panel.Component = component
                                    End If

                                    Dim tab As New Tab With {
                                                             .Label = tabElem.Attribute("label")?.Value,
                                                             .Component = tabComponent
                                                             }
                                    component.Tabs.Add(tab)

                                Next
                            End If

                            If Not IsNothing(componentElem.Element("ContextMenu")) Then
                                For Each itemElem As XElement In componentElem.Element("ContextMenu").Elements
                                    Dim item As CntxtMenuItem = ParseContextMenuItem(itemElem)
                                    component.ContextMenu.Items.Add(item)
                                Next
                            End If
                            panel.Component = component
                        Next
                    End If

                    dataViewer.Panels.Add(panel)
                Next
            End If
        End If
        Return dataViewer
    End Function
    Shared Function CntxMenu(menu As String)

        Dim xdoc = XDocument.Parse(menu)

        Dim ContextMenu = New CntxMenu
        If Not IsNothing(xdoc.Element("ContextMenu")) Then
            For Each itemElem As XElement In xdoc.Element("ContextMenu").Elements
                Dim item As CntxtMenuItem = ParseContextMenuItem(itemElem)
                ContextMenu.Items.Add(item)
            Next
            Return ContextMenu
        End If
    End Function
    Shared Function ParseContextMenuItem(itemElem As XElement) As CntxtMenuItem

        If (itemElem.Name.LocalName = "Item") Then
            Return MnuItem(itemElem)
        ElseIf (itemElem.Name.LocalName = "Group") Then
            Dim item = MnuItem(itemElem)
            For Each SubItem As XElement In itemElem.Elements
                Dim Sitem = ParseContextMenuItem(SubItem)
                item.Items.Add(Sitem)
            Next
            Return item
        End If
        Return Nothing
    End Function

    Shared Function ParseContextMenuGroup(itemElem As XElement) As CntxtMenuItem

        Dim item = MnuItem(itemElem)

        Dim submenuid = itemElem.Element("Items").Attribute("group").Value.stringidid
        Dim submitems = _group.Offsrings(submenuid, User)
        For Each SubItem In submitems
            Dim Sitem As New CntxtMenuItem
            Sitem.Label = CInt(SubItem).getstringid
            Sitem.Action = itemElem.Element("Items").Attribute("action")?.Value + ":" + SubItem.ToString
            Sitem.Id = SubItem
            item.Items.Add(sitem)
        Next

        Return item
    End Function
    Shared Function MnuItem(itemElem As XElement) As CntxtMenuItem
        Dim item As New CntxtMenuItem
        item.Label = itemElem.Attribute("label")?.Value
        item.Action = itemElem.Attribute("action")?.Value
        item.Icon = itemElem.Attribute("icon")?.Value
        item.Check = Boolean.Parse(If(itemElem.Attribute("check")?.Value, "false"))
        item.Id = itemElem.Attribute("id")?.Value
        Return item
    End Function

End Class



