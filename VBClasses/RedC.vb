Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class RedC_Basics : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public classCount As Integer
        Public Sub New()
            labels(1) = "Thin lines are real edges.  Thick lines are the result of gradient shading."
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Cursor.ai: Build a RedColor cell for each connected region of a Color8U color class."
        End Sub
        Public Shared Function getRectPlus(rc As rcData) As cv.Rect
            Return ValidateRect(New cv.Rect(rc.rect.X - 2, rc.rect.Y - 2, rc.rect.Width + 4, rc.rect.Height + 4))
        End Function
        Public Shared Function idClick(rcList As List(Of rcData), map As cv.Mat) As String
            Dim rctmp = XR_RedCC_Basics.rcFinder(rcList, map.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X))
            If rctmp IsNot Nothing Then
                '  task.clickPoint = rctmp.maxDist
                task.rcD = rctmp
                ' Rectangle(task.color, task.rcD.rect, task.highlight, task.lineWidth)
                task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
                Return task.rcD.displayCell()
            Else
                If rcList.Count > 1 Then task.rcD = rcList(1)
            End If
            Return ""
        End Function
        Public Shared Function indexClick(rclist As List(Of rcData), indexMap As cv.Mat) As String
            Dim index = indexMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
            task.rcD = rclist(index)
            task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
            Rectangle(task.color, task.rcD.rect, task.highlight, task.lineWidth)
            Return task.rcD.displayCell()
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.color8U.dst2
            classCount = task.color8U.classCount + 2
            Dim histogram As New Mat
            Dim ranges() As Rangef = {New Rangef(0, classCount)}
            CalcHist({src}, {0}, New Mat, histogram, 1, {classCount}, ranges)
            Dim histArray(histogram.Rows - 1) As Single
            histogram.GetArray(Of Single)(histArray)

            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim zeroMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 255)
            For color = 0 To histArray.Length - 1
                If histArray(color) < task.minCellSize Then Continue For

                Dim bin As New Mat
                InRange(src, color, color, bin)

                Dim ccLabels As New Mat
                Dim stats As New Mat
                Dim centroids As New Mat
                Dim count = ConnectedComponentsWithStats(bin, ccLabels, stats, centroids, PixelConnectivity.Connectivity4)
                For i = 1 To count - 1
                    Dim area = stats.Get(Of Integer)(i, ConnectedComponentsTypes.Area)
                    If area < task.minCellSize Then Continue For

                    Dim rect = ValidateRect(New cv.Rect(
                        stats.Get(Of Integer)(i, ConnectedComponentsTypes.Left),
                        stats.Get(Of Integer)(i, ConnectedComponentsTypes.Top),
                        stats.Get(Of Integer)(i, ConnectedComponentsTypes.Width),
                        stats.Get(Of Integer)(i, ConnectedComponentsTypes.Height)))

                    Dim rc = New rcData(ccLabels(rect), rect, i)
                    sortList.Add(rc.pixels, rc)
                    zeroMap(rc.rect).SetTo(0, rc.mask)
                Next
                If sortList.Count >= 254 Then Exit For ' safety valve.  Should never happen.
            Next

            Dim rcZero As New rcData With {.pixels = CountNonZero(zeroMap), .mask = zeroMap.Clone,
                                           .rect = New cv.Rect(0, 0, dst2.Width, dst2.Height), .Index = 1}

            Dim contoursTmp As cv.Point()() = Nothing
            FindContours(rcZero.mask, contoursTmp, Nothing, cv.RetrievalModes.External,
                         cv.ContourApproximationModes.ApproxSimple)
            For i = 0 To contoursTmp.Length - 1
                If contoursTmp(i).Length > 1 Then rcZero.contoursEx.Add(contoursTmp(i).ToList)
            Next

            IDMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero.
            IDMap.SetTo(rcZero.Index, rcZero.mask)
            rcList.Add(rcZero)
            For i = 0 To sortList.Count - 1
                Dim rc = sortList.Values(i)
                rc.ID = task.color8U.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rc.index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                If rc.index < 5 Then SetTrueText(CStr(rc.index), rc.maxDist, 3)
            Next

            indexMap.SetTo(0)
            For i = sortList.Count - 1 To 0 Step -1
                Dim rc = sortList.Values(i)
                indexMap(rc.rect).SetTo(rc.index, rc.mask)
            Next

            dst2 = ApplyPal(IDMap)
            dst2.SetTo(0, rcList(1).mask)

            If standaloneTest() Then
                dst1.SetTo(0)
                For Each rc In rcList
                    DrawTour(dst1(rc.rect), rc.contour, white, task.lineWidth)
                Next
                SetTrueText(RedC_Basics.indexClick(rcList, indexMap), 3)
            End If

            labels(2) = "Below Is the color8u output With " + CStr(task.color8U.classCount) + " colors resulting In " +
                         CStr(rcList.Count) + " cells."
            labels(3) = task.color8U.labels(3)
        End Sub
    End Class





    Public Class XR_RedC_Consolidate : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Dim redC As New RedC_Basics
        Public Sub New()
            desc = "Cursor.ai: Consolidate RedC_Basics cells that share a class into one cell per class."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redC.Run(src)

            Dim classes As New SortedList(Of Integer, List(Of rcData))
            For Each rc In redC.rcList
                If rc.ID <= 0 Then Continue For
                If classes.ContainsKey(rc.ID) = False Then classes.Add(rc.ID, New List(Of rcData))
                classes(rc.ID).Add(rc)
            Next

            Dim mask As New Mat(dst2.Size, MatType.CV_8U, 0)
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For Each cells In classes.Values
                Dim rect = cells(0).rect
                Dim age = cells(0).age
                For i = 1 To cells.Count - 1
                    rect = rect.Union(cells(i).rect)
                    If cells(i).age > age Then age = cells(i).age
                Next
                rect = ValidateRect(rect)

                mask(rect).SetTo(0)
                For Each rc In cells
                    mask(rc.rect).SetTo(255, rc.mask)
                Next

                Dim merged = New rcData(mask(rect), rect, 255) With {.ID = cells(0).ID, .age = age}
                sortList.Add(merged.pixels, merged)
            Next

            IDMap.SetTo(0)
            indexMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In sortList.Values
                rc.Index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                indexMap(rc.rect).SetTo(rc.Index, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then SetTrueText(RedC_Basics.indexClick(rcList, indexMap), 3)

            labels(2) = CStr(redC.rcList.Count - 1) + " RedC_Basics cells consolidated into " +
                        CStr(rcList.Count - 1) + " classes."
            labels(3) = redC.labels(2)
        End Sub
    End Class





    Public Class XR_RedC_Basics2Step : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Dim floodAll As New XR_RedC_FloodMask
        Dim floodPart As New XR_RedC_FloodMask
        Dim fLess As New FeatureLess_Basics
        Public Sub New()
            desc = "FloodFill cells in the Color8U input and track them if above a minimum size."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            If src.Channels <> 1 Then src = task.color8U.dst2.Clone

            Dim rect As cv.Rect
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            If heartbeatX() Then
                floodAll.mask.SetTo(0)
                floodAll.Run(src)
                For Each rc In floodAll.rcList
                    sortList.Add(rc.pixels, rc)
                Next
                floodAll.rcList = New List(Of rcData)(sortList.Values)
                mask = floodAll.mask.Clone
            Else
                mask.SetTo(0)
                For Each rc In floodAll.rcList
                    If rc.ID = 0 Then Continue For
                    Dim flags = FloodFillFlags.FixedRange Or (rc.ID << 8)
                    Dim count = FloodFill(src, mask, rc.maxDist, 255, rect, 0, 0, flags)

                    If count > task.minCellSize Then
                        Dim rcNew = New rcData(src(rect), rect, 255) With {.ID = rc.ID}
                        sortList.Add(rcNew.pixels, rcNew)
                    End If
                Next

                Threshold(mask(task.maskRect), dst1, 1, 255, cv.ThresholdTypes.Binary)
                floodPart.mask.SetTo(0)
                floodPart.mask(task.maskRect).SetTo(255, dst1)
                floodPart.Run(src)

                For Each rc In floodPart.rcList
                    sortList.Add(rc.pixels, rc)
                    mask(task.maskRect)(rc.rect).SetTo(rc.ID, rc.mask)
                Next
            End If

            indexMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In sortList.Values
                rc.index = rcList.Count
                rcList.Add(rc)
                indexMap(rc.rect).SetTo(rc.index, rc.mask)
            Next

            dst3 = mask(task.maskRect).Clone
            IDMap = dst3.Clone

            If standaloneTest() Then
                dst2 = ApplyPal(dst3, 0)
                For Each rc In rcList
                    If rc.ID = 0 Then Continue For
                    SetTrueText(CStr(rc.ID), rc.maxDist, 3)
                Next
            End If

            If standalone Then SetTrueText(RedC_Basics.indexClick(rcList, indexMap), 3)

            labels(2) = CStr(sortList.Count) + " cells found."
            labels(3) = CStr(fLess.rcList.Count) + " cell classes.  CV_8U version of dst2 with cell ID's."
            If rcList.Count > 255 Then
                SetTrueText("Flood_RectMats needs to increase the minimum cell size - too many to fit in CV_8U!", 3)
            End If
        End Sub
    End Class





    Public Class XR_RedC_FloodMask : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_Basics
        Public Sub New()
            labels(3) = "CV_8U version of dst2.  Each cell's ID is displayed."
            desc = "FloodFill cells in the Color8U input and track them if above a minimum size."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            If standalone Or src.Channels <> 1 Then
                src = task.color8U.dst2
                mask.SetTo(0)
            End If

            Dim rect As cv.Rect
            Dim index As Integer = 1
            rcList.Clear()
            For y = 0 To dst2.Height - 1 Step task.gridWH
                For x = 0 To dst2.Width - 1 Step task.gridWH
                    Dim pt = New cv.Point(x, y)
                    If mask.Get(Of Byte)(y, x) = 0 Then

                        Dim flags = FloodFillFlags.FixedRange Or (index << 8)
                        Dim count = FloodFill(src, mask, pt, index, rect, 0, 0, flags)

                        If count > task.minCellSize Then
                            Dim rc = New rcData(src(rect), rect, index) With {.ID = index, .Index = index}
                            Dim ID = task.dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            mask(rect).SetTo(ID, rc.mask)
                            rc.ID = ID
                            rcList.Add(rc)
                            index += 1
                        End If
                    End If
                Next
            Next

            dst3 = mask(task.maskRect).Clone

            If standaloneTest() Then
                dst2 = ApplyPal(dst3, 0)
                For Each rc In rcList
                    SetTrueText(CStr(rc.ID), rc.maxDist, 3)
                Next
            End If

            labels(2) = CStr(rcList.Count) + " cells found."
        End Sub
    End Class






    Public Class XR_RedC_FloodToID : Inherits TaskParent
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public rcList As New List(Of rcData) ' includes cloud data.
        Dim flood As New Flood_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Build an rcList from the flood data and present smallest to largest."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim lastMap = IDMap.Clone
            If src.Channels <> 1 Then src = task.color8U.dst2.Clone

            flood.Run(src)
            dst2 = flood.dst2
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For i = 0 To flood.rectList.Count - 1
                Dim floodVal = flood.indexList(i)
                Dim r = flood.rectList(i)
                Dim rc As New rcData(flood.mask(r), r, floodVal)
                sortList.Add(rc.pixels, rc)
            Next

            rcList.Clear()
            rcList.Add(New rcData())
            IDMap.SetTo(0)
            For Each rc In sortList.Values
                rc.ID = rcList.Count
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                rcList.Add(rc)
            Next

            SetTrueText(RedCC_Core.displayCell(rcList, IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)), 1)

            For i = 0 To rcList.Count - 1
                Dim rc = rcList(i)
                rc.ID = i
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next
            labels(2) = CStr(sortList.Values.Count) + " cells were found "

            If task.rcD IsNot Nothing Then
                Circle(dst2, task.rcD.maxDist, task.DotSize + 1, white, -1)
                Circle(dst2, task.rcD.maxDStable, task.DotSize + 1, black, -1)
                ' Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
            End If

            dst3 = ApplyPal(IDMap, 0)
            labels(3) = CStr(rcList.Count - 1) + " cells found reordered and assigned index."
        End Sub
    End Class





    Public Class XR_RedC_GridRects : Inherits TaskParent
        Public rcGridMap As New Mat(dst2.Size, MatType.CV_8U, 0) ' map of rc data to grid map
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(3) = "RedColor output mapped into the gridRects."
            desc = "Create a triangle representation of the cv.Point cloud with RedCloud data"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            task.redC.Run(src)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            rcGridMap.SetTo(0)
            dst3.SetTo(0)
            For i = 0 To task.gridRects.Count - 1
                Dim r = task.gridRects(i)

                Dim center = New cv.Point(CInt(r.X + r.Width / 2), CInt(r.Y + r.Height / 2))
                Dim index As Integer = task.redC.IDMap.Get(Of Byte)(center.Y, center.X) - 1
                If index >= task.redC.rcList.Count Or index < 0 Then Continue For
                Dim rc = task.redC.rcList(index)
                dst3(r).SetTo(task.scalarColors(rc.ID Mod 255))
                rcGridMap(r).SetTo(rc.ID)
            Next
        End Sub
    End Class





    Public Class XR_RedC_InRange : Inherits TaskParent
        Public inputRemoved As New Mat
        Public showSelected As Boolean = True
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(3) = "The inputRemoved mask is used to limit how much of the image is processed."
            desc = "Use InRange to prepare an 8U input image for RedC_Basics"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            InRange(task.pcSplit(2), task.MaxZmeters, 1000, inputRemoved)
            ConvertScaleAbs(inputRemoved, inputRemoved)
            src = task.color8U.dst2

            src.SetTo(0, inputRemoved)

            task.redC.Run(src)
            labels(2) = task.redC.labels(2)
            dst2 = task.redC.dst2.SetTo(0, inputRemoved)

            labels(2) = $"{task.redC.rcList.Count} cells identified"

            If showSelected Then SetTrueText(task.redC.strOut, 3)
        End Sub
    End Class





    Public Class XR_RedC_Flippers : Inherits TaskParent
        Public Sub New()
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Find the cells which are flipping."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim lastList As New List(Of rcData)(task.redC.rcList)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            Dim usedList As New List(Of Byte)
            For Each rc In task.redC.rcList
                If rc.index = 0 Then Continue For
                Circle(dst2, rc.maxDist, task.DotSize, task.highlight, -1)
                If usedList.Contains(rc.ID) = False Then usedList.Add(rc.ID)
            Next

            dst1.SetTo(0)
            For Each rc In task.redC.rcList
                If rc.ID = 255 Then
                    dst1(rc.rect).SetTo(rc.ID, rc.mask)
                End If
            Next
            dst3 = ApplyPal(dst1, 0)
        End Sub
    End Class




    Public Class XR_RedC_Missing : Inherits TaskParent
        Dim fLess As New FeatureLess_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Find the cells which are missing."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            Dim lastList As New List(Of rcData)(task.redC.rcList)
            dst2 = task.redC.dst2
            dst3 = task.dReference.dst2
            labels(2) = task.redC.labels(2)

            Dim usedList As New SortedList(Of Integer, Byte)(New compareAllowIdenticalInteger)
            For Each rc In task.redC.rcList
                If usedList.ContainsKey(rc.ID) = False Then usedList.Add(rc.ID, rc.index)
            Next

            dst0.SetTo(0)
            Dim lastIndex As Integer = -1
            For i = 0 To usedList.Keys.Count - 1
                If usedList.Keys(i) <> lastIndex + 1 Then
                    Dim rc = task.redC.rcList(usedList.Values(i))
                    dst0(rc.rect).SetTo(rc.ID, rc.mask)
                    dst2(rc.rect).SetTo(rc.ID, rc.mask)
                End If
                lastIndex = usedList.Keys(i)
            Next

            dst1 = ApplyPal(dst0, 0)
        End Sub
    End Class




    'Public Class XR_RedC_FLessBasics : Inherits TaskParent
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat(dst2.Size, MatType.CV_32F, 0)
    '    Dim fLess As New FeatureLess_Basics
    '    Public Sub New()
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        labels(3) = "The output of FeatureLess_Basics.  Note that cell colors match the RedColor output."
    '        desc = "Use the FeatureLess regions to improve the RedColor output."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        fLess.Run(task.gray)

    '        If src.Channels <> 1 Then src = task.color8U.dst2.Clone

    '        Dim rect As cv.Rect
    '        Dim mask = New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
    '        Dim rectSorted As New SortedList(Of Integer, (count As Integer, r As cv.Rect))(New compareAllowIdenticalInteger)
    '        For Each r In fLess.fLessBricks
    '            Dim val = mask(r).Get(Of Byte)(0, 0)
    '            If val = 0 Then
    '                Dim index As Integer = fLess.dst1(r).Get(Of Byte)(0, 0)
    '                If index > 0 Then
    '                    Dim flags = FloodFillFlags.FixedRange Or FloodFillFlags.Link4 Or (index << 8)
    '                    Dim count = FloodFill(src, mask, r.TopLeft, index, rect, 0, 0, flags)
    '                    rectSorted.Add(index, (count, ValidateRect(rect)))
    '                End If
    '            End If
    '        Next

    '        Dim rcSizeSort As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
    '        For i = 0 To rectSorted.Count - 2
    '            Dim r1 = rectSorted.ElementAt(i).Value.r
    '            If rectSorted.ElementAt(i).Key = rectSorted.ElementAt(i + 1).Key Then
    '                For j = i To rectSorted.Count - 2
    '                    Dim r2 = rectSorted.ElementAt(j + 1).Value.r
    '                    If rectSorted.ElementAt(j).Key = rectSorted.ElementAt(j + 1).Key Then
    '                        r1 = r1.Union(r2)
    '                    Else
    '                        Dim rc As New rcData(src(r1), r1, rectSorted.ElementAt(j).Key)
    '                        rcSizeSort.Add(rectSorted.ElementAt(i).Value.count, rc)
    '                        i = j
    '                        Exit For
    '                    End If
    '                Next
    '            Else
    '                Dim rc As New rcData(src(r1), r1, rectSorted.ElementAt(i).Key)
    '                rcSizeSort.Add(rectSorted.ElementAt(i).Value.count, rc)
    '            End If
    '        Next

    '        IDMap.SetTo(0)
    '        rcList.Clear()
    '        rcList.Add(New rcData) ' placeholder for zero...
    '        For Each rc In rcSizeSort.Values
    '            rc.ID = rcList.Count
    '            rcList.Add(rc)
    '            IDMap(rc.rect).SetTo(rc.ID, rc.mask)
    '        Next

    '        dst2 = ApplyPal(IDMap, 0)
    '        dst3 = fLess.dst2

    '        labels(2) = CStr(rcList.Count) + " cells were identified."
    '    End Sub
    'End Class





    Public Class XR_RedC_MapHoles : Inherits TaskParent
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Display the holes in the RedColor IDMap output."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst3 = task.redC.dst2
            labels(3) = task.redC.labels(2)
            Threshold(task.redC.IDMap, dst2, 0, 255, ThresholdTypes.BinaryInv)
        End Sub
    End Class






    'Public Class XR_RedC_DepthBoundaries : Inherits TaskParent
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
    '    Dim redPrep As New RedPrep_Basics
    '    Dim redNoDepth As New RedC_NoDepth
    '    Public Sub New()
    '        If task.redC Is Nothing Then task.redC = New RedC_Basics
    '        desc = "Limit the floodfill of colors with the depth boundaries."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        redPrep.Run(src)

    '        dst3 = redPrep.dst2
    '        dst1 = Not dst3
    '        redNoDepth.Run(dst1)

    '        Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
    '        redNoDepth.rcList.RemoveAt(0) ' remove the placeholder - it is copied in below.
    '        For Each rc In redNoDepth.rcList
    '            sortList.Add(rc.pixels, rc)
    '        Next

    '        For Each rc In task.redC.rcList
    '            sortList.Add(rc.pixels, rc)

    '        Next

    '        rcList.Clear()

    '        For Each rc In sortList.Values
    '            rc.ID = rcList.Count
    '            rc.Index = rcList.Count
    '            rcList.Add(rc)
    '            IDMap(rc.rect).SetTo(rc.ID, rc.mask)
    '        Next

    '        dst2 = ApplyPal(IDMap, 0)

    '        labels(2) = CStr(rcList.Count) + " cells found from " + CStr(redNoDepth.rcList.Count) + " and " +
    '                    CStr(task.redC.rcList.Count) + " cells."
    '    End Sub
    'End Class





    Public Class XR_RedC_NoDepth : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Dim redC As New XR_RedC_BasicsMerge
        Public Sub New()
            task.gOptions.stableDepthRGB.Checked = True
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Limit the floodfill of colors to areas with no depth data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redC.floodMask = task.depthmask
            redC.Run(task.color8U.dst2)
            rcList = New List(Of rcData)(redC.rcList)
            IDMap = redC.IDMap
            dst2 = redC.dst2
            labels(2) = CStr(rcList.Count) + " cells were found where there was no depth."
        End Sub
    End Class




    Public Class RedC_NoDepth : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            task.gOptions.stableDepthRGB.Checked = True
            dst0 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Limit the floodfill of colors to areas with no depth data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            rcList = New List(Of rcData)(task.redC.rcList)
            dst0.SetTo(0)
            dst1.SetTo(0)
            Dim count As Integer
            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                If rc.depthAvg = 0 Then
                    dst0(rc.rect).SetTo(rc.ID, rc.mask)
                    count += 1
                Else
                    dst1(rc.rect).SetTo(rc.ID, rc.mask)
                End If
            Next

            dst2 = ApplyPal(dst0, 0)
            dst3 = ApplyPal(dst1, 0)

            If standaloneTest() Then
                Dim clickText = RedC_Basics.indexClick(rcList, task.redC.indexMap)
                SetTrueText(clickText, 2)
            End If

            labels(2) = CStr(count) + " cells were found where there was no depth."
            labels(3) = CStr(rcList.Count - count) + " cells were found with depth."
        End Sub
    End Class




    Public Class XR_RedC_LeftRight : Inherits TaskParent
        Dim redLeft As New RedC_Basics
        Dim redRight As New RedC_Basics
        Dim reduction As New Reduction_Basics
        Public Sub New()
            desc = "Display the RedC_Basics output For both the left And right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            reduction.Run(task.leftView)

            redLeft.Run(reduction.dst2)
            dst2 = ApplyPal(redLeft.dst2, 0)
            labels(2) = redLeft.labels(2) + " In the left image"

            reduction.Run(task.rightView)

            redRight.Run(reduction.dst2)
            dst3 = ApplyPal(redRight.dst2, 0)
            labels(3) = redRight.labels(2) + " In the right image"
        End Sub
    End Class





    Public Class XR_RedC_Phase1 : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            labels(3) = "CV_8U version of dst2."
            desc = "FloodFill cells in the Color8U input and track them if above a minimum size."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.color8U.dst2

            Dim rect As cv.Rect
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim index As Integer = 1
            mask.SetTo(0)
            For y = 0 To dst2.Height - 1 Step task.gridWH
                For x = 0 To dst2.Width - 1 Step task.gridWH
                    Dim pt = New cv.Point(x, y)
                    If mask.Get(Of Byte)(y, x) = 0 Then

                        Dim flags = FloodFillFlags.FixedRange Or (index << 8)
                        Dim count = FloodFill(src, mask, pt, index, rect, 0, 0, flags)

                        If count > task.minCellSize Then
                            Dim rc = New rcData(src(rect), rect, index) With {.ID = index, .Index = index}
                            rc.ID = task.dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            mask(rect).SetTo(rc.ID, rc.mask)
                            sortList.Add(rc.pixels, rc)
                            index += 1
                        End If
                    End If
                Next
            Next

            dst3 = mask(task.maskRect).Clone
            rcList = New List(Of rcData)(sortList.Values)
            IDMap = src.Clone

            If standaloneTest() Then
                dst2 = ApplyPal(dst3, 0)
                For Each rc In rcList
                    SetTrueText(CStr(rc.ID), rc.maxDist, 3)
                Next
            End If

            labels(2) = CStr(sortList.Count) + " cells found in phase 1 of isolating RedColor cells."
            If rcList.Count > 255 Then
                SetTrueText("Flood_RectMats needs to increase the minimum cell size - too many to fit in CV_8U!", 3)
            End If
        End Sub
    End Class





    Public Class XR_RedC_Phase2 : Inherits TaskParent
        Public inputList As New List(Of rcData)
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_BasicsWithDelaunay
        Public Sub New()
            desc = "FloodFill cells in the Color8U input and track them if above a minimum size."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            If standalone Then
                Static redC1 As New XR_RedC_Phase1
                redC1.Run(src)
                inputList = redC1.rcList
            End If

            Dim rcLastList = New List(Of rcData)(rcList)
            Dim rcMapLast = IDMap.Clone
            Dim rcIndexLast = indexMap.Clone

            Dim ranges() As Rangef = {New Rangef(0, fLess.delaunayFless.ptList.Count)}
            Dim histogram As New Mat
            Dim histArray() As Single = Nothing
            Dim matches As Integer
            rcList.Clear()
            IDMap.SetTo(0)
            indexMap.SetTo(0)
            If fLess.delaunayFless.ptList.Count > 0 Then
                With fLess.delaunayFless
                    For Each rc In inputList
                        Dim motionFlag = task.motion.motionMask.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X) > 0
                        Dim ID = IDMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                        If ID = 0 Or motionFlag Then
                            CalcHist({ .IDMap(rc.rect)}, {0}, rc.mask, histogram, 1, { .ptList.Count}, ranges)
                            histogram.GetArray(Of Single)(histArray)
                            Dim hList = histArray.ToList
                            rc.ID = hList.IndexOf(hList.Max) - 1
                        Else
                            Dim lastIndex = rcIndexLast.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            Dim rcLast = rcLastList(lastIndex)
                            Dim lastID = rcMapLast.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            If rcLast.ID = lastID Then
                                rc.age = rcLast.age + 1
                                rc.maxDStable = rcLast.maxDStable
                                rc.ID = ID
                                matches += 1
                            End If
                        End If
                        If rc.ID >= 0 Then
                            IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                            rc.Index = rcList.Count
                            indexMap(rc.rect).SetTo(rc.Index, rc.mask)
                            SetTrueText(CStr(rc.ID), rc.maxDStable, 2)
                            rcList.Add(rc)
                        End If
                    Next
                End With
            End If

            If standaloneTest() Then
                dst2 = ApplyPal(IDMap, 0)
                For Each rc In rcList
                    SetTrueText(CStr(rc.ID), rc.maxDist, 2)
                    SetTrueText(CStr(rc.ID), rc.maxDist, 3)
                Next
            End If

            labels(2) = CStr(inputList.Count) + " cells merged into " + CStr(rcList.Count) + " cells. Click any cell to see details."
            If rcList.Count >= 255 Then
                SetTrueText("Flood_RectMats needs to increase the minimum cell size - too many to fit in CV_8U!", 3)
            End If
        End Sub
    End Class






    Public Class XR_RedC_Phase3 : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Dim redC1 As New XR_RedC_Phase1
        Dim redC2 As New XR_RedC_Phase2
        Public Sub New()
            desc = "FloodFill cells in the Color8U input and track them if above a minimum size."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.color8U.dst2

            redC1.Run(src)
            Dim mask = redC1.mask(task.maskRect).Clone

            redC2.inputList = New List(Of rcData)(redC1.rcList)
            redC2.Run(src)

            Dim rc As rcData, rcNext As rcData

            IDMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            Dim rcListC2 As New List(Of rcData)(redC2.rcList)
            For i = 0 To rcListC2.Count - 1
                rc = rcListC2(i)
                If rc.ID < 0 Then Continue For
                For j = i + 1 To rcListC2.Count - 1
                    rcNext = rcListC2(j)
                    If rc.ID = rcNext.ID Then
                        Dim r = ValidateRect(rc.rect.Union(rcNext.rect))
                        mask(r).SetTo(0)
                        mask(rc.rect).SetTo(255, rc.mask)
                        mask(rcNext.rect).SetTo(255, rcNext.mask)
                        rc = New rcData(mask(r), r, 255) With {.ID = rcNext.ID}
                        rcNext.ID = -1
                        rc.age = rcListC2(i).age
                        rcListC2(j) = rcNext
                    End If
                Next
                rc.Index = rcList.Count
                indexMap(rc.rect).SetTo(rc.Index, rc.mask)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                SetTrueText(CStr(rc.Index), rc.maxDStable, 2)
                rcList.Add(rc)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then SetTrueText(RedC_Basics.idClick(rcList, IDMap), 3)

            labels(2) = CStr(rcListC2.Count) + " cells merged into " + CStr(rcList.Count) + ". "
            If rcList.Count > 255 Then
                SetTrueText("Flood_RectMats needs to increase the minimum cell size - too many to fit in CV_8U!", 3)
            End If
        End Sub
    End Class




    Public Class XR_RedC_Color8U : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            labels(3) = "CV_8U version of dst2."
            desc = "Use the color8U as the map of the classifications."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.color8U.dst2.Clone

            Dim rect As cv.Rect
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim index As Integer = 1
            mask.SetTo(0)
            For y = 0 To dst2.Height - 1 Step task.gridWH
                For x = 0 To dst2.Width - 1 Step task.gridWH
                    Dim pt = New cv.Point(x, y)
                    If mask.Get(Of Byte)(y, x) = 0 Then

                        Dim flags = FloodFillFlags.FixedRange Or (index << 8)
                        Dim count = FloodFill(src, mask, pt, index, rect, 0, 0, flags)

                        If count > task.minCellSize Then
                            Dim rc = New rcData(src(rect), rect, index) With {.ID = index, .Index = index}
                            rc.ID = task.color8U.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            mask(rect).SetTo(rc.ID, rc.mask)
                            sortList.Add(rc.pixels, rc)
                            index += 1
                        End If
                    End If
                Next
            Next

            dst3 = mask(task.maskRect).Clone
            rcList = New List(Of rcData)(sortList.Values)
            IDMap = src.Clone

            If standaloneTest() Then
                dst2 = ApplyPal(dst3, 0)
                For Each rc In rcList
                    SetTrueText(CStr(rc.ID), rc.maxDist, 3)
                Next
            End If

            labels(2) = CStr(sortList.Count) + " cells found in phase 1 of isolating RedColor cells."
            If rcList.Count > 255 Then
                SetTrueText("Flood_RectMats needs to increase the minimum cell size - too many to fit in CV_8U!", 3)
            End If
        End Sub
    End Class




    Public Class XR_RedC_BasicsMerge : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public floodMask As cv.Mat
        Dim fLess As New FeatureLess_Basics
        Public Sub New()
            labels(3) = "The highlights are regions too small to be cells (< " + CStr(task.minCellSize) + " pixels."
            desc = "FloodFill cells in the Color8U input and track them if above a minimum size."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            If src.Channels <> 1 Then src = task.color8U.dst2.Clone

            Dim rc As rcData, rcNext As rcData
            Dim rcLastList = New List(Of rcData)(rcList)
            Dim rcMapLast = IDMap.Clone

            Dim mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
            If floodMask IsNot Nothing Then floodMask.CopyTo(mask(task.maskRect))
            Dim rect As cv.Rect
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim index As Integer = 1
            For y = 0 To dst2.Height - 1 Step task.gridWH
                For x = 0 To dst2.Width - 1 Step task.gridWH
                    Dim pt = New cv.Point(x, y)
                    If mask.Get(Of Byte)(y, x) = 0 Then

                        Dim flags = FloodFillFlags.FixedRange Or (index << 8)
                        Dim count = FloodFill(src, mask, pt, index, rect, 0, 0, flags)

                        If count > task.minCellSize Then
                            rc = New rcData(mask(rect), rect, index) With {.Index = index}

                            Dim ID = task.color8U.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            If ID > 0 Then rc.ID = ID
                            sortList.Add(rc.pixels, rc)
                            index += 1
                        Else
                            If count > 0 Then mask(rect).SetTo(255, mask(rect))
                        End If
                    End If
                Next
            Next

            mask = mask(task.maskRect)
            If floodMask IsNot Nothing Then mask.SetTo(0, floodMask)
            dst3 = mask.Clone

            Dim ranges() As Rangef = {New Rangef(0, task.color8U.classCount + 1)}
            Dim histogram As New Mat
            Dim histArray() As Single = Nothing
            Dim colorList As New List(Of rcData)
            Dim matches As Integer
            If task.color8U.classCount > 0 Then
                For Each rc In sortList.Values
                    Dim motionFlag = task.motion.motionMask.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                    Dim ID = task.color8U.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                    Dim lastIndex = indexMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                    Dim rcLast = If(rcLastList.Count > 0 And lastIndex < rcLastList.Count, rcLastList(lastIndex), Nothing)
                    If ID = 0 Or motionFlag <> 0 Or rcLast Is Nothing Then
                        CalcHist({src(rc.rect)}, {0}, rc.mask, histogram, 1, {task.color8U.classCount}, ranges)
                        histogram.GetArray(Of Single)(histArray)
                        Dim hList = histArray.ToList
                        rc.ID = hList.IndexOf(hList.Max) - 1
                    Else
                        'If rc.motionPixels = 0 Then
                        '    rc = rcLast
                        '    rc.age += 1
                        '    matches += 1
                        'Else
                        Dim lastID = rcMapLast.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                        If rcLast.ID = lastID Then
                            rc.age = rcLast.age + 1
                            rc.maxDStable = rcLast.maxDStable
                            rc.ID = ID
                            matches += 1
                        End If
                        ' End If
                    End If
                    If rc.ID >= 0 Then colorList.Add(rc)
                Next
            End If

            IDMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            For i = 0 To colorList.Count - 1
                rc = colorList(i)
                If rc.ID < 0 Then Continue For
                For j = i + 1 To colorList.Count - 1
                    rcNext = colorList(j)
                    If rc.ID = rcNext.ID Then
                        Dim r = ValidateRect(rc.rect.Union(rcNext.rect))
                        mask(r).SetTo(0)
                        mask(rc.rect).SetTo(255, rc.mask)
                        mask(rcNext.rect).SetTo(255, rcNext.mask)
                        rc = New rcData(mask(r), r, 255) With {.ID = rcNext.ID}
                        rcNext.ID = -1
                        rc.age = colorList(i).age
                        colorList(j) = rcNext
                    End If
                Next
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                rc.Index = rcList.Count
                indexMap(rc.rect).SetTo(rc.Index, rc.mask)
                SetTrueText(CStr(rc.ID), rc.maxDStable, 2)
                rcList.Add(rc)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then SetTrueText(RedC_Basics.idClick(rcList, IDMap), 3)

            labels(2) = CStr(sortList.Count) + " cells merged into " + CStr(rcList.Count) + ". " + CStr(matches) +
                        " were matched to previous frame.  Click any cell to see details in dst3."
            If rcList.Count > 255 Then
                SetTrueText("Flood_RectMats needs to increase the minimum cell size - too many to fit in CV_8U!", 3)
            End If
        End Sub
    End Class




    Public Class RedC_PrepEdges : Inherits TaskParent
        Dim edges As New RedPrep_Edges
        Dim redC As New RedC_Basics
        Public Sub New()
            desc = "Cluster depth regions thru depth reduction and create cells with the result."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(src)
            Threshold(edges.dst2, dst0, 0, 255, cv.ThresholdTypes.Binary)
            redC.Run(Not dst0)
            dst2 = redC.dst2
            labels(2) = redC.labels(2)

            dst2.SetTo(0, edges.dst2)

            If standalone Then SetTrueText(RedC_Basics.indexClick(redC.rcList, redC.indexMap), 3)
        End Sub
    End Class



    Public Class RedC_MovingEdges : Inherits TaskParent
        Dim diff As New Diff_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            dst2 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find the edges that are moving - they are likely just gradients or shading."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Then dst2.SetTo(0)
            dst1.SetTo(0)
            For Each rc In task.redC.rcList
                DrawTour(dst1(rc.rect), rc.contour, white, task.lineWidth)
                DrawTour(dst2(rc.rect), rc.contour, white, task.lineWidth)
            Next

            diff.Run(dst1)
            dst3 = diff.dst2
        End Sub
    End Class






    Public Class RedC_Objects : Inherits TaskParent
        Dim redData As New RedC_Data
        Dim rclist As New List(Of rcData)
        Dim IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim indexMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public Sub New()
            desc = "Consolidate the neighbors into a single cell when appropriate."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redData.Run(src)
            labels(2) = redData.labels(2)

            Dim mask As New Mat(dst2.Size, MatType.CV_8U, 0)

            indexMap.SetTo(0)
            IDMap.SetTo(0)
            Dim usedList As New List(Of Integer)
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim val As Byte
            For Each rc In redData.rcList
                If rc.Index <= 1 Then Continue For
                If usedList.Contains(rc.Index) Then Continue For
                ' has this cell already been claimed.
                val = IDMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                If val > 0 Then Continue For
                usedList.Add(rc.Index)
                Dim rect = rc.rect
                For Each index In rc.nabeList
                    If usedList.Contains(index) Then Continue For
                    Dim rcNext = redData.rcList(index)

                    rect = rect.Union(rcNext.rect)
                    rc.age = Math.Min(rc.age, rcNext.age)
                Next
                rect = ValidateRect(rect)

                mask(rect).SetTo(0)
                mask(rc.rect).SetTo(255, rc.mask)
                For Each index In rc.nabeList
                    If usedList.Contains(index) Then Continue For
                    usedList.Add(index)
                    Dim rcNext = redData.rcList(index)
                    mask(rcNext.rect).SetTo(255, rcNext.mask)
                Next

                Dim merged As New rcData(mask(rect), rect, 255) With
                                      {.age = rc.age, .maxDStable = rc.maxDStable, .ID = rc.ID}

                sortList.Add(merged.pixels, merged)
                IDMap(merged.rect).SetTo(merged.ID, merged.mask)
            Next

            rclist = New List(Of rcData)(sortList.Values)
            rclist.Insert(0, redData.rcList(1))
            rclist.Insert(0, New rcData)

            For i = 0 To rclist.Count - 1
                rclist(i).Index = i
                indexMap(rclist(i).rect).SetTo(rclist(i).Index, rclist(i).mask)
            Next

            dst2 = ApplyPal(IDMap)
            dst2.SetTo(0, rclist(1).mask)

            If standalone Then SetTrueText(RedC_Basics.indexClick(rclist, indexMap), 3)

            If task.gOptions.DebugSlider.Value < rclist.Count Then
                Dim rcTest = rclist(Math.Abs(task.gOptions.DebugSlider.Value))
                dst3.SetTo(0)
                dst3(rcTest.rect).SetTo(255, rcTest.mask)
            End If

            labels(2) = "Below is the color8u output with " + CStr(task.color8U.classCount) + " colors resulting in " +
                        CStr(rclist.Count) + " cells."
        End Sub
    End Class




    Public Class RedC_Edges : Inherits TaskParent
        Dim edges As New Edge_Basics
        Dim redC As New RedC_Basics
        Public Sub New()
            desc = "Create cells for the regions based on edge detection"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(src)
            redC.Run(Not dst0)
            dst2 = redC.dst2
            labels(2) = redC.labels(2)

            dst2.SetTo(0, edges.dst2)

            If standalone Then SetTrueText(RedC_Basics.indexClick(redC.rcList, redC.indexMap), 3)
        End Sub
    End Class






    Public Class RedC_RGBLines1 : Inherits TaskParent
        Dim rgbLines As New Color8U_Lines
        Dim redC As New RedC_Basics
        Dim edges As New Edge_Basics
        Public Sub New()
            task.fOptions.EdgeMethods.SelectedItem = "Bin4Way_Sobel"
            desc = "Floodfill on the output of color8u_Lines"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            rgbLines.Run(src)

            redC.Run(rgbLines.dst0)
            dst2 = redC.dst2
            labels(2) = redC.labels(2)

            edges.Run(task.gray)
            dst2.SetTo(0, edges.dst2)
        End Sub
    End Class




    Public Class RedC_RGBLines : Inherits TaskParent
        Dim rgbLines As New Color8U_Lines
        Dim redC As New RedC_Basics
        Dim edges As New Edge_Basics
        Public Sub New()
            task.fOptions.grayCheckbox(0).Checked = True
            task.fOptions.EdgeMethods.SelectedItem = "Bin4Way_Sobel"
            desc = "Floodfill on the output of color8u_Lines"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            rgbLines.Run(src)
            edges.Run(task.gray)

            rgbLines.dst0.SetTo(255, edges.dst2)
            redC.Run(rgbLines.dst0)
            dst2 = redC.dst2
            labels(2) = redC.labels(2)

            dst2.SetTo(0, edges.dst2)
        End Sub
    End Class





    Public Class RedC_Data : Inherits TaskParent
        Dim diff As New Diff_Basics
        Public rcList As New List(Of rcData)
        Public indexMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim nabes As New Neighbor_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Update some fields (age, maxDStable, nabeList) in the rcData entries."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Then dst2.SetTo(0)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            CvtColor(dst2, dst1, cv.ColorConversionCodes.BGR2GRAY)
            diff.Run(dst1)

            Dim lastList = New List(Of rcData)(rcList)
            Dim lastIndex = indexMap.Clone

            rcList.Clear()
            indexMap.SetTo(0)
            For Each rc In task.redC.rcList
                If rc.Index > 0 Then
                    Dim val = diff.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                    If val = 0 Then
                        Dim indexLast = lastIndex.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                        If indexLast > 0 And indexLast < lastList.Count Then
                            Dim rcLast = lastList(indexLast)
                            rc.age = rcLast.age + 1
                            If rc.age > 99 Then rc.age = 99

                            Dim val1 = task.redC.indexMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                            Dim val2 = task.redC.indexMap.Get(Of Byte)(rcLast.maxDStable.Y, rcLast.maxDStable.X)
                            If val1 = val2 Then rc.maxDStable = rcLast.maxDStable
                            nabes.rc = rc
                            nabes.Run(emptyMat) ' updates the nabelist.
                        End If
                    End If
                End If
                rcList.Add(rc)
                indexMap(rc.rect).SetTo(rc.Index, rc.mask)
            Next

            If standalone Then SetTrueText(RedC_Basics.indexClick(rcList, indexMap), 3)
        End Sub
    End Class





End Namespace