Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class RedCC_Basics : Inherits TaskParent
        Dim redCloud As New RedCloud_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Create maps of the RedCloud_Basics and RedC_Basics"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            dst3 = task.redC.dst2
            labels(3) = task.redC.labels(2)
        End Sub
    End Class





    Public Class XR_RedCC_Basics : Inherits TaskParent
        Dim redNoDepth As New RedC_NoDepth
        Dim redCloud As New RedCloud_Basics
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            dst1 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            desc = "Combine the RedC_NoDepth with the RedCloud_Basics output."
        End Sub
        Public Shared Function rcFinder(myList As List(Of rcData), id As Integer) As rcData
            If id = 0 Then Return Nothing
            For Each rc In myList
                If rc.ID = id Then Return myList(rc.Index)
            Next
            Return Nothing
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            redCloud.Run(src)
            dst1.SetTo(0)
            For Each rc In redCloud.rcList
                DrawTour(dst1(rc.rect), rc.contoursEx, cv.Scalar.All(255), -1)
            Next

            redNoDepth.Run(src)

            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For Each rc In redNoDepth.rcList
                If rc.ID = 0 Then Continue For
                rc.Index = sortList.Count
                sortList.Add(rc.pixels, rc)
            Next

            For Each rc In redCloud.rcList
                If rc.ID <= 0 Then Continue For
                sortList.Add(rc.pixels, rc)
            Next

            Dim removeList As New List(Of Integer)
            For Each rc In sortList.Values
                Dim index = sortList.Values.IndexOf(rc)
                For i = index + 1 To sortList.Count - 1
                    If sortList.Values(i).depthMin = 0 Then Continue For
                    If rc.depthMin = sortList.Values(i).depthMin Then sortList.Values(i).Index = -1
                Next
            Next

            Dim rcSorted As New List(Of rcData)(sortList.Values)
            'For Each rc In sortList.Values
            '    If rc.index >= 0 Then rcSorted.Add(rc)
            'Next

            Dim tmp = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            Dim tmpList As New List(Of rcData)
            For Each rc In rcSorted
                If rc.Index < 0 Then Continue For
                Dim index = rcSorted.IndexOf(rc)
                For i = index + 1 To rcSorted.Count - 1
                    Dim rcNext = rcSorted(i)
                    If rcNext.Index < 0 Then Continue For
                    If rc.ID = rcNext.ID Then
                        Dim ID = rc.ID
                        Dim rect = rc.rect.Union(rcNext.rect)
                        tmp(rect).SetTo(0)
                        rc.mask.CopyTo(tmp(rc.rect))
                        rcNext.mask.CopyTo(tmp(rcNext.rect))
                        rc = New rcData(tmp(rect), rect, 255) With {.ID = ID}
                        rcSorted(i).Index = -1
                    End If
                Next
                tmpList.Add(rc)
            Next

            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In tmpList
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rc.Index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then SetTrueText(RedC_Basics.idClick(rcList, IDMap), 3)

            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                If rc.depthAvg > 0 Then SetTrueText(rc.depthMin.ToString(fmt3) + "m", rc.maxDStable, 2)
            Next

            labels(2) = CStr(rcList.Count) + " cells found from RedC.rcList/NoDepth.rcList: " + CStr(redCloud.rcList.Count) + "/" +
                        CStr(redNoDepth.rcList.Count)
        End Sub
    End Class





    Public Class XR_RedCC_BasicsOld : Inherits TaskParent
        Dim redNoDepth As New RedC_NoDepth
        Dim redCloud As New RedCloud_Basics
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            desc = "Combine the RedC_NoDepth with the RedCloud_Basics output."
        End Sub
        Public Shared Function rcFinder(myList As List(Of rcData), id As Integer) As rcData
            If id = 0 Then Return Nothing
            For Each rc In myList
                If rc.ID = id Then Return myList(rc.Index)
            Next
            Return Nothing
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            redNoDepth.Run(src)
            redCloud.Run(src)

            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For Each rc In redNoDepth.rcList
                If rc.ID = 0 Then Continue For
                sortList.Add(rc.pixels, rc)
            Next
            For Each rc In redCloud.rcList
                If rc.ID = 0 Then Continue For
                sortList.Add(rc.pixels, rc)
            Next

            Dim rcSorted As New List(Of rcData)(sortList.Values)
            For Each rc In sortList.Values
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rc.Index = rcSorted.Count
                rcSorted.Add(rc)
            Next

            Dim tmp = New cv.Mat(dst2.Size, cv.MatType.CV_8U)
            Dim tmpList As New List(Of rcData)
            For Each rc In rcSorted
                If rc.Index < 0 Then Continue For
                For i = rc.Index + 1 To rcSorted.Count - 1
                    Dim rcNext = rcSorted(i)
                    If rcNext.Index < 0 Then Continue For
                    If rc.ID = rcNext.ID Then
                        Dim ID = rc.ID
                        Dim rect = rc.rect.Union(rcNext.rect)
                        tmp(rect).SetTo(0)
                        rc.mask.CopyTo(tmp(rc.rect))
                        rcNext.mask.CopyTo(tmp(rcNext.rect))
                        rc = New rcData(tmp(rect), rect, 255) With {.ID = ID}
                        rcSorted(i).Index = -1
                    End If
                Next
                tmpList.Add(rc)
            Next

            ' sort the merged cells by size
            sortList.Clear()
            For Each rc In tmpList
                sortList.Add(rc.pixels, rc)
            Next

            rcList.Clear()
            rcList.Add(New rcData)
            IDMap.SetTo(0)
            For Each rc In sortList.Values
                If rc.Index < 0 Then Continue For
                rc.Index = rcList.Count
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then SetTrueText(RedC_Basics.idClick(rcList, IDMap), 3)

            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                If rc.depthAvg > 0 Then
                    SetTrueText(rc.depthMin.ToString(fmt3) + "m", rc.maxDStable, 2)
                    If rc.Index = 1 Then Rectangle(dst2, rc.rect, black, task.lineWidth)
                    ' Debug.WriteLine(CStr(rc.index) + ": " + rc.depthMin.ToString(fmt3))
                End If
            Next

            labels(2) = CStr(rcList.Count) + " cells found from RedC/NoDepth: " + CStr(redCloud.rcList.Count) + "/" +
                        CStr(redNoDepth.rcList.Count) + ".  Zero depths are not shown."
        End Sub
    End Class





    Public Class RedCC_Simple : Inherits TaskParent
        Dim redNoDepth As New RedC_NoDepth
        Dim redCloud As New RedCloud_Basics
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            dst1 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            desc = "Combine the RedC_NoDepth with the RedCloud_Basics output."
        End Sub
        Public Shared Function rcFinder(myList As List(Of rcData), id As Integer) As rcData
            If id = 0 Then Return Nothing
            For Each rc In myList
                If rc.ID = id Then Return myList(rc.Index)
            Next
            Return Nothing
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            redCloud.Run(src)
            dst1.SetTo(0)
            For Each rc In redCloud.rcList
                DrawTour(dst1(rc.rect), rc.contoursEx, cv.Scalar.All(255), -1)
            Next


            redNoDepth.Run(src)

            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For Each rc In redNoDepth.rcList
                If rc.ID = 0 Then Continue For
                sortList.Add(rc.pixels, rc)
            Next
            For Each rc In redCloud.rcList
                If rc.ID = 0 Then Continue For
                sortList.Add(rc.pixels, rc)
            Next

            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In sortList.Values
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rc.Index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then SetTrueText(RedC_Basics.idClick(rcList, IDMap), 3)

            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                If rc.depthAvg > 0 Then SetTrueText(rc.depthMin.ToString(fmt3) + "m", rc.maxDStable, 2)
            Next

            labels(2) = CStr(rcList.Count) + " cells found from RedC/NoDepth: " + CStr(redCloud.rcList.Count) + "/" +
                        CStr(redNoDepth.rcList.Count) + ".  Zero depths are not shown."
        End Sub
    End Class





    Public Class RedCC_Motion : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim rcListLast As New List(Of rcData)
        Dim rcMapLast As cv.Mat
        Dim rcLists As New List(Of List(Of Integer))
        Dim fLess As New FeatureLess_Basics
        Dim delaunayFless As New Delaunay_FeatureLess
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            If task.steadyCam Is Nothing Then task.steadyCam = New SteadyCam_Basics
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            labels(3) = "The heartbeat maxDStable is show. The line is travel distance to the current maxDStable."
            desc = "Track each cell and confirm with the cell's color.  Heartbeat updates colors."
        End Sub
        Public Shared Function rcFinder(inputList As List(Of rcData), id As Integer) As rcData
            If id = 0 Then Return Nothing
            For Each rc In inputList
                If rc.ID = id And rc.ID < inputList.Count Then Return inputList(rc.Index)
            Next
            Return Nothing
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)
            delaunayFless.Run(src)

            rcListLast = New List(Of rcData)(rcList)
            rcMapLast = IDMap.Clone

            rcLists.Clear()
            For i = 0 To fLess.rcList.Count - 1
                rcLists.Add(New List(Of Integer))
            Next

            For Each rc In task.redC.rcList
                Dim id = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                If id < rcLists.Count Then rcLists(id).Add(rc.Index)
            Next

            Dim mask As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For i = 1 To rcLists.Count - 1
                Dim rect As New cv.Rect
                mask.SetTo(0)
                For Each index In rcLists(i)
                    Dim rc = task.redC.rcList(index)
                    If rect.Width = 0 Then
                        rect = rc.rect
                        mask(rc.rect).SetTo(255, rc.mask)
                    Else
                        mask(rc.rect).SetTo(255, rc.mask)
                        rect = rect.Union(rc.rect)
                    End If
                Next
                If rect.Width > 0 Then
                    Dim rc = New rcData(mask(rect), rect, 255) With {.ID = i}
                    sortList.Add(rc.pixels, rc)
                End If
            Next

            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            IDMap.SetTo(0)
            dst3.SetTo(0)
            For Each rc In sortList.Values
                Dim val = IDMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                If val <> 0 Then Continue For ' already mapped...
                rc.Index = rcList.Count
                Dim rcLast = rcFinder(rcListLast, rc.ID)
                If rcLast IsNot Nothing Then
                    Dim rcSnap = rcFinder(delaunayFless.snapshotList, rc.ID)
                    If rcSnap IsNot Nothing Then
                        Dim ptx = WarpAffine_Basics.WarpPoint(rcSnap.maxDStable, task.steadyCam.inverseM)
                        If ptx = validatePoint(ptx) Then
                            Circle(dst3, rcSnap.maxDStable, task.DotSize + 1, white, -1)
                            Line(dst3, rcSnap.maxDStable, ptx, white, task.lineWidth)
                        End If
                    End If

                    Dim idLast = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                    If idLast = rc.ID Then
                        Dim val2 = dReference.dst2.Get(Of Byte)(rc.maxDStable.Y, rc.maxDStable.X)
                        If val2 <> idLast Then rc.maxDStable = rc.maxDist
                        rc.age = rcLast.age + 1
                        If rc.age >= 1000 Then rc.age = 10
                        rc.maxDStable = rcLast.maxDStable
                    End If
                End If
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            For Each rc In delaunayFless.snapshotList
                Dim pt = WarpAffine_Basics.WarpPoint(rc.maxDist, task.steadyCam.inverseM)
                Circle(dst2, pt, task.DotSize + 2, black, -1)
                Circle(dst2, pt, task.DotSize, task.highlight, -1)
                Dim rcCurr = rcFinder(rcList, rc.ID)
                If rcCurr IsNot Nothing Then SetTrueText(CStr(rcCurr.age), pt, 2)
            Next

            labels(2) = CStr(task.redC.rcList.Count) + " were mapped to " + CStr(rcList.Count) + " cells " +
                        "without using depth data."

            If task.firstPass Then If rcList.Count > 1 Then task.clickPoint = rcList(1).maxDist

            Dim rctmp = rcFinder(rcList, rcMapLast.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X))
            If rctmp IsNot Nothing Then
                If task.mouseClickFlag Then task.clickPoint = rctmp.maxDist
                task.rcD = rctmp
                Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
                SetTrueText(task.rcD.displayCell, 3)
            Else
                If rcList.Count > 1 Then task.rcD = rcList(1)
            End If

            WarpAffine(dst2, dst2, task.steadyCam.M, src.Size, InterpolationFlags.Linear, BorderTypes.Constant, black)
        End Sub
    End Class






    Public Class XR_RedCC_Basics1 : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim rcListLast As New List(Of rcData)
        Dim rcMapLast As cv.Mat
        Dim fLess As New FeatureLess_BasicsWithDelaunay
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            If task.steadyCam Is Nothing Then task.steadyCam = New SteadyCam_Basics
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Identify each cell using color"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            If heartbeatLTX() Then dst1 = dReference.dst2

            rcListLast = New List(Of rcData)(rcList)
            rcMapLast = IDMap.Clone

            IDMap.SetTo(0)
            dst3.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            For Each rc In task.redC.rcList
                Dim ptx = WarpAffine_Basics.WarpPoint(rc.maxDist, task.steadyCam.M)
                ptx = validatePoint(ptx)
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)

                Line(dst3, rc.maxDist, ptx, white, task.lineWidth)
                rcList.Add(rc)

                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            For Each rc In rcList
                Dim rcLast = XR_RedCC_Basics.rcFinder(rcListLast, rc.ID)
                rc.maxDStable = rc.maxDist
                If rcLast IsNot Nothing Then
                    If rcLast.motionPixels = 0 Then
                        rc.age = rcLast.age + 1
                        If rc.age >= 1000 Then rc.age = 10
                        rc.maxDStable = rcLast.maxDStable
                    End If
                End If
                SetTrueText(CStr(rc.age), rc.maxDist, 2)
            Next

            dst2 = ApplyPal(IDMap, 0)
            labels(2) = CStr(task.redC.rcList.Count) + " were mapped to " + CStr(fLess.delaunayFless.ptList.Count) + " cells"
            labels(3) = CStr(task.redC.rcList.Count) + " cells were found"

            Dim rctmp = XR_RedCC_Basics.rcFinder(rcList, rcMapLast.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X))
            If rctmp IsNot Nothing Then
                task.rcD = rctmp
                Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
                task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
                SetTrueText(task.rcD.displayCell, 3)
            Else
                If rcList.Count > 1 Then task.rcD = rcList(1)
            End If
        End Sub
    End Class






    Public Class XR_RedCC_CoreOld : Inherits TaskParent
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public rcList As New List(Of rcData) ' includes cloud data.
        Dim flood As New Flood_Basics
        Public Sub New()
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(3) = "IDMap version of cells."
            desc = "Segment the image based on color."
        End Sub
        Public Shared Function displayCell(rclist As List(Of rcData), clickIndex As Integer) As String
            Dim displayStr As String = "There is no cell defined for that point."
            For Each rc In rclist
                If rc.ID = clickIndex Or clickIndex < 0 Then
                    task.rcD = rc
                    task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
                    displayStr = task.rcD.displayCell
                    Exit For
                End If
            Next
            Return displayStr
        End Function
        Public Shared Function rcIndexFind(rclist As List(Of rcData), indexMap As Integer) As rcData
            For Each rc In rclist
                If rc.ID = indexMap Then Return rclist(rclist.IndexOf(rc))
            Next
            Return Nothing
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim rcListLast = New List(Of rcData)(rcList)
            Dim rcidMapLast = IDMap.Clone

            If src.Channels <> 1 Then src = task.color8U.dst2.Clone

            flood.Run(src)
            dst2 = flood.dst2
            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            For i = 0 To flood.rectList.Count - 1
                Dim floodVal = flood.indexList(i)
                Dim r = flood.rectList(i)
                Dim rc As New rcData(flood.mask(r), r, floodVal Mod 256) With {.ID = i + 1}
                rc.ID = i
                rc.Index = i
                rcList.Add(rc)
            Next

            IDMap.SetTo(0)
            For i = rcList.Count - 1 To 0 Step -1
                Dim rc = rcList(i)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            SetTrueText(displayCell(rcList, IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)), 1)

            If task.rcD IsNot Nothing Then
                Circle(dst2, task.rcD.maxDist, task.DotSize + 1, white, -1)
                Circle(dst2, task.rcD.maxDStable, task.DotSize + 1, black, -1)
                ' Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
            End If

            dst3 = ApplyPal(IDMap, 0)

            labels(2) = CStr(rcList.Count) + " cells were found "
        End Sub
    End Class






    Public Class XR_RedCC_MergeCells : Inherits TaskParent
        Dim nabe As New RedCC_NeighborHist
        Public merged As New rcData
        Public mergeList As New List(Of rcData)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Merge the selected cell with neighbors that are at about the same depth."
        End Sub
        Private Shared Function cellDepth(rc As rcData) As Single
            If rc Is Nothing OrElse rc.mask.Width <= 1 OrElse rc.pixels = 0 Then Return 0
            Dim depthMask As New Mat
            BitwiseAnd(rc.mask, task.depthmask(rc.rect), depthMask)
            If CountNonZero(depthMask) = 0 Then Return 0
            Return CSng(Mean(task.pcSplit(2)(rc.rect), depthMask)(0))
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            nabe.Run(src)
            dst1 = nabe.dst1
            dst2 = nabe.dst2
            labels(2) = nabe.labels(2)

            mergeList.Clear()
            Dim rcD = task.rcD
            If rcD Is Nothing OrElse nabe.redCloud.rcList.Count <= 1 Then
                dst3 = nabe.dst3
                labels(3) = "No selected cell to merge."
                Exit Sub
            End If

            Dim depth0 = cellDepth(rcD)
            mergeList.Add(rcD)
            For Each rc In nabe.neighbors
                Dim depth = cellDepth(rc)
                If depth0 > 0 AndAlso depth > 0 AndAlso Math.Abs(depth - depth0) <= task.depthDiffMeters Then
                    mergeList.Add(rc)
                End If
            Next

            Dim unionRect = mergeList(0).rect
            For i = 1 To mergeList.Count - 1
                unionRect = unionRect.Union(mergeList(i).rect)
            Next
            unionRect = ValidateRect(unionRect)

            Dim fullMask As New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            For Each rc In mergeList
                fullMask(rc.rect).SetTo(255, rc.mask)
            Next

            merged = New rcData() With {.rect = unionRect, .mask = fullMask(unionRect).Clone(),
                                        .maxDStable = merged.maxDist}
            dst3.SetTo(0)
            For Each rc In mergeList
                dst3(rc.rect).SetTo(task.scalarColors(rc.ID), rc.mask)
            Next
            dst3(merged.rect).SetTo(task.highlight, merged.mask)
            Rectangle(dst2, merged.rect, task.highlight, task.lineWidth)
            Rectangle(dst3, merged.rect, task.highlight, task.lineWidth)
            Circle(dst3, merged.maxDist, task.DotSize + 1, white, -1)

            SetTrueText(merged.displayCell() + vbCrLf +
                    "Selected depth = " + depth0.ToString(fmt2) + "m" + vbCrLf +
                    "Merged " + CStr(mergeList.Count) + " cells within " +
                    task.depthDiffMeters.ToString(fmt2) + "m", 1)

            labels(3) = CStr(mergeList.Count) + " of " + CStr(nabe.neighbors.Count) +
                    " neighbors merged (depth within " + task.depthDiffMeters.ToString(fmt2) + "m)"
        End Sub
    End Class





    Public Class RedCC_Depth : Inherits TaskParent
        Dim redC As New RedC_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst0 = New Mat(dst0.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Cursor.ai: Display the depth of each cell using the same colors as the DepthColorizer_Basics"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redC.Run(src)
            dst2 = redC.dst2

            dst0.SetTo(0)
            Dim depthCount As Integer
            For Each rc In redC.rcList
                Dim depth8u = CByte(Math.Min(255, rc.depthAvg * 255.0 / task.MaxZmeters))
                dst0(rc.rect).SetTo(depth8u, rc.mask)
                depthCount += 1
            Next

            ApplyColorMap(dst0, dst2, task.colorMapDepth)
            dst2.SetTo(0, task.noDepthMask)

            If redC.rcList.Count > 1 Then task.rcD = redC.rcList(1)
            If task.rcD Is Nothing Then
                SetTrueText(RedCC_Core.displayCell(redC.rcList, redC.IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)), 1)

                SetTrueText(task.rcD.displayCell() + vbCrLf + "Mean depth = " + task.rcD.depthAvg.ToString(fmt2) + "m", 1)
                task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
                dst2(task.rcD.rect).SetTo(task.highlight, task.rcD.mask)
                Rectangle(dst3, task.rcD.rect, task.highlight, task.lineWidth)
            End If

            labels(2) = CStr(depthCount) + " cells colored by mean depth (0-" + task.MaxZmeters.ToString(fmt0) +
                                           "m DepthColorizer palette)"
        End Sub
    End Class





    Public Class RedCC_CellLines : Inherits TaskParent
        Dim redCloud As New RedCC_Core
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            desc = "Find any lines connected to a cell contour."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.lines.lpList.Count = 0 Then Exit Sub

            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            Dim histogram As New Mat
            Dim bins = task.lines.lpList.Count
            Dim ranges = {New Rangef(0, bins)}
            Dim histArray(bins) As Single
            dst3 = dst2.Clone
            For Each rc In redCloud.rcList
                Dim tmp = task.lines.dst1(rc.rect).Clone
                CalcHist({tmp}, {0}, rc.mask, histogram, 1, {bins}, ranges)
                histogram.GetArray(Of Single)(histArray)
                Dim lpList As New List(Of Integer)
                For i = 1 To bins - 1
                    If histArray(i) > 0 Then lpList.Add(i)
                Next

                For Each index In lpList
                    Dim lp = task.lines.lpList(index - 1)
                    Line(dst3, lp.p1, lp.p2, task.highlight, task.lineWidth + 1, task.lineType)
                Next
            Next
        End Sub
    End Class







    Public Class XR_RedCC_DepthMerge : Inherits TaskParent
        Public redCloud As New RedCC_Core
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public Sub New()
            labels(3) = "IDMap version of cells"
            desc = "Cursor.ai: Merge neighboring RedC color cells when their min/max depths overlap."
        End Sub
        Private Shared Function cellDepthRange(rc As rcData) As mmData
            Dim mm As mmData
            If rc Is Nothing OrElse rc.mask.Width <= 1 OrElse rc.pixels = 0 Then Return mm
            Dim depthMask As New Mat
            BitwiseAnd(rc.mask, task.depthmask(rc.rect), depthMask)
            If CountNonZero(depthMask) = 0 Then Return mm
            Return GetMinMax(task.pcSplit(2)(rc.rect), depthMask)
        End Function
        Private Shared Function findRoot(parent() As Integer, i As Integer) As Integer
            If parent(i) <> i Then parent(i) = findRoot(parent, parent(i))
            Return parent(i)
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst2 = redCloud.dst2
            dst3 = redCloud.dst3
            labels(2) = redCloud.labels(2)
            labels(3) = redCloud.labels(3)
            Dim n = redCloud.rcList.Count
            If n = 0 Then Exit Sub

            IDMap = redCloud.IDMap
            dst3 = dst2.Clone
            Exit Sub

            Dim minZ(n - 1) As Single, maxZ(n - 1) As Single
            For i = 1 To n - 1
                Dim mmZ = cellDepthRange(redCloud.rcList(i))
                minZ(i) = CSng(mmZ.minVal)
                maxZ(i) = CSng(mmZ.maxVal)
            Next

            Dim nabes(n - 1) As HashSet(Of Integer)
            For i = 0 To n - 1
                nabes(i) = New HashSet(Of Integer)
            Next
            Dim w = redCloud.IDMap.Width, h = redCloud.IDMap.Height
            Dim mapData(w * h - 1) As Byte
            redCloud.IDMap.GetArray(Of Byte)(mapData)
            For y = 0 To h - 1
                Dim row = y * w
                For x = 0 To w - 1
                    Dim a = CInt(mapData(row + x))
                    If a <= 0 OrElse a >= n Then Continue For
                    If x + 1 < w Then
                        Dim b = CInt(mapData(row + x + 1))
                        If b > 0 AndAlso b < n AndAlso a <> b Then
                            nabes(a).Add(b)
                            nabes(b).Add(a)
                        End If
                    End If
                    If y + 1 < h Then
                        Dim b = CInt(mapData(row + w + x))
                        If b > 0 AndAlso b < n AndAlso a <> b Then
                            nabes(a).Add(b)
                            nabes(b).Add(a)
                        End If
                    End If
                Next
            Next

            Dim parent(n - 1) As Integer
            For i = 0 To n - 1
                parent(i) = i
            Next
            Dim slack = task.depthDiffMeters
            For i = 1 To n - 1
                If maxZ(i) <= 0 Then Continue For
                For Each j In nabes(i)
                    If j <= i OrElse maxZ(j) <= 0 Then Continue For
                    If minZ(i) <= maxZ(j) + slack AndAlso minZ(j) <= maxZ(i) + slack Then
                        Dim ra = findRoot(parent, i)
                        Dim rb = findRoot(parent, j)
                        If ra <> rb Then parent(ra) = rb
                    End If
                Next
            Next

            Dim groups As New Dictionary(Of Integer, List(Of rcData))
            For i = 1 To n - 1
                Dim root = findRoot(parent, i)
                If groups.ContainsKey(root) = False Then groups(root) = New List(Of rcData)
                groups(root).Add(redCloud.rcList(i))
            Next

            Dim sorted As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim fullMask As New Mat(dst2.Size, MatType.CV_8U, 0)
            For Each members In groups.Values
                fullMask.SetTo(0)
                Dim unionRect = members(0).rect
                Dim biggest = members(0)
                For Each rc In members
                    unionRect = unionRect.Union(rc.rect)
                    fullMask(rc.rect).SetTo(255, rc.mask)
                    If rc.pixels > biggest.pixels Then biggest = rc
                Next
                unionRect = ValidateRect(unionRect)
                Dim merged As New rcData(fullMask(unionRect), unionRect, -1)
                If merged.pixels > 0 Then sorted.Add(merged.pixels, merged)
            Next

            Dim mm = cellDepthRange(task.rcD)
            strOut = RedCC_Core.displayCell(redCloud.rcList, redCloud.IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X))
            SetTrueText(strOut + "Mean depth = " + task.rcD.depthAvg.ToString(fmt2) + "m" + vbCrLf +
                        "Depth range = " + mm.minVal.ToString(fmt2) + " to " +
                        mm.maxVal.ToString(fmt2) + "m", 1)

            Rectangle(dst3, task.rcD.rect, task.highlight, task.lineWidth)
            Circle(dst3, task.rcD.maxDist, task.DotSize + 1, white, -1)

            labels(3) = CStr(redCloud.rcList.Count) + " cells after merging neighbors of " +
                    CStr(n) + " color cells with overlapping depth"
        End Sub
    End Class




    Public Class RedCC_Features : Inherits TaskParent
        Dim feat As New Feature_Basics
        Dim redCloud As New RedCC_Core
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "Ages for the top X lines..."
            desc = "Find the features in a RedC cell."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            feat.Run(src)
            dst3 = feat.dst2
            labels(3) = feat.labels(2)

            For Each lp In task.lines.lpList
                Line(dst3, lp.p1, lp.p2, task.highlight, task.lineWidth, task.lineType)
                If lp.index < 10 Then SetTrueText(CStr(lp.age), lp.ptCenter, 1)
            Next
        End Sub
    End Class







    Public Class RedCC_NeighborHist : Inherits TaskParent
        Public redCloud As New XR_RedCC_Basics
        Public neighbors As New List(Of rcData)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Use rect intersections to find the neighbors."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim rcListLast = New List(Of rcData)(redCloud.rcList)

            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)
            If redCloud.rcList.Count = 0 Then Exit Sub
            If task.rcD Is Nothing Then task.rcD = redCloud.rcList(0)

            Dim index As Integer = redCloud.IDMap.Get(Of Byte)(task.rcD.maxDist.Y, task.rcD.maxDist.X)

            neighbors.Clear()
            For Each rc In redCloud.rcList
                If task.rcD.rect.IntersectsWith(rc.rect) Then neighbors.Add(rc)
            Next
            SetTrueText(task.rcD.displayCell() + vbCrLf, 1)

            dst3.SetTo(0)
            For i = 0 To neighbors.Count - 1
                dst3(neighbors(i).rect).SetTo(task.scalarColors(neighbors(i).Index Mod 255), neighbors(i).mask)
            Next

            dst3(task.rcD.rect).SetTo(task.highlight, task.rcD.mask)
            Rectangle(dst3, task.rcD.rect, task.highlight, task.lineWidth)
            Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
            labels(3) = CStr(neighbors.Count) + " neighbors were present."
        End Sub
    End Class






    Public Class RedCC_FloodToRC : Inherits TaskParent
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public rcList As New List(Of rcData) ' includes cloud data.
        Dim flood As New Flood_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Build an rcList from the flood data and present smalles to largest."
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

            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next
            labels(2) = CStr(sortList.Values.Count) + " cells were found "

            If task.rcD IsNot Nothing Then
                Circle(dst2, task.rcD.maxDist, task.DotSize + 1, white, -1)
                Circle(dst2, task.rcD.maxDStable, task.DotSize + 1, black, -1)
                ' Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
            End If

            dst3 = ApplyPal(IDMap, 0)
            labels(3) = CStr(rcList.Count - 1) + " cells found reordered and assigned an index."
        End Sub
    End Class







    Public Class RedCC_Core : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Use CalcHist on FeatureLess_Tracker cells to merge Color8U floodfill regions."
        End Sub
        Public Shared Function displayCell(rclist As List(Of rcData), clickIndex As Integer) As String
            Dim displayStr As String = "There is no cell defined for that point."
            For Each rc In rclist
                If rc.ID = clickIndex Or clickIndex < 0 Then
                    task.rcD = rc
                    task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
                    displayStr = task.rcD.displayCell
                    Exit For
                End If
            Next
            Return displayStr
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            Dim lastMap = IDMap.Clone

            Dim rc As rcData
            If standaloneTest() Then
                dst3 = task.redC.dst2.Clone
                For Each rc In fLess.rcList
                    If rc.ID = 0 Then Continue For
                    DrawTour(dst3(rc.rect), rc.contoursEx, task.highlight, task.lineWidth)
                Next
            End If

            Dim ranges() As Rangef = {New Rangef(0, task.redC.rcList.Count)}
            Dim histogram As New Mat

            Dim rcOwner(task.redC.rcList.Count - 1) As Integer
            Dim histArray() As Single = Nothing

            For Each rc In fLess.rcList
                If rc.ID = 0 Then Continue For

                CalcHist({task.redC.IDMap(rc.rect)}, {0}, rc.mask, histogram, 1, {task.redC.rcList.Count}, ranges)
                histogram.GetArray(Of Single)(histArray)

                For i = 1 To histArray.Length - 1
                    If histArray(i) > 0 And rcOwner(i) = 0 Then rcOwner(i) = rc.ID
                Next
            Next

            IDMap.SetTo(0)
            For Each rc In fLess.rcList
                If rc.ID = 0 Then Continue For
                For i = 1 To task.redC.rcList.Count - 1
                    If rcOwner(i) = 0 Then Continue For
                    If rcOwner(i) = rc.ID Then
                        Dim rcTuple = task.redC.rcList(i)
                        rc.rect = rc.rect.Union(rcTuple.rect)
                        IDMap(rcTuple.rect).SetTo(rcOwner(i), rcTuple.mask)
                    End If
                Next
            Next

            ' update all the rc.mask's with the merged cells.
            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            For Each rc In fLess.rcList
                If rc.ID = 0 Then Continue For
                InRange(IDMap(rc.rect), rc.ID, rc.ID, rc.mask)
                rc.contour = ContourBuild(rc.mask, cv.ContourApproximationModes.ApproxSimple)
                Dim val1 = IDMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                Dim val2 = IDMap.Get(Of Byte)(rc.maxDStable.Y, rc.maxDStable.X)
                If val1 <> val2 Then rc.maxDStable = rc.maxDist
                SetTrueText(CStr(rc.ID), rc.maxDist, 2)
                rc.Index = rcList.Count
                rcList.Add(rc)
            Next

            dst2 = ApplyPal(IDMap, 0)

            labels(2) = CStr(task.redC.rcList.Count) + " input cells merged into the " +
                        CStr(rcList.Count - 1) + " featureless cells."
        End Sub
    End Class




    Public Class XR_RedCC_FeatureLessTestSingle : Inherits TaskParent
        Dim flood As New RedCC_FloodToRC
        Dim redCloud As New XR_RedCC_Basics
        Public merged As New rcData
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Cursor.ai: Merge flood cells under the largest FeatureLess_ToList cell using CalcHist on IDMap."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            flood.Run(src)
            dst2 = flood.dst2
            labels(2) = flood.labels(2)

            redCloud.Run(src)
            dst3 = dst2.Clone

            If redCloud.rcList.Count = 0 OrElse flood.rcList.Count = 0 Then
                labels(3) = "No FeatureLess or flood cells to merge."
                Exit Sub
            End If

            Dim flRc = redCloud.rcList(1)
            Dim histogram As New Mat
            Dim ranges() As Rangef = {New Rangef(0, 256)}
            CalcHist({flood.IDMap(flRc.rect)}, {0}, flRc.mask, histogram, 1, {256}, ranges)
            Dim histArray(histogram.Rows - 1) As Single
            histogram.GetArray(Of Single)(histArray)

            Dim members As New List(Of rcData)
            For Each rc In flood.rcList
                Dim bin = rc.ID Mod 255
                If bin > 0 AndAlso bin < histArray.Length AndAlso histArray(bin) > 0 Then members.Add(rc)
            Next

            If members.Count = 0 Then
                labels(3) = "No flood cells under the largest FeatureLess cell."
                Exit Sub
            End If

            Dim unionRect = members(0).rect
            Dim fullMask As New Mat(dst2.Size, MatType.CV_8U, 0)
            For Each rc In members
                unionRect = unionRect.Union(rc.rect)
                fullMask(rc.rect).SetTo(255, rc.mask)
            Next
            unionRect = ValidateRect(unionRect)
            merged = New rcData(fullMask(unionRect), unionRect, 255)

            dst3(merged.rect).SetTo(task.highlight, merged.mask)
            Rectangle(dst3, merged.rect, task.highlight, task.lineWidth)
            Circle(dst3, merged.maxDist, task.DotSize + 1, white, -1)

            labels(3) = CStr(members.Count) + " flood cells merged from the largest FeatureLess cell"
            SetTrueText(merged.displayCell, 1)
        End Sub
    End Class





    Public Class RedCC_Neighbors : Inherits TaskParent
        Dim redCloud As New XR_RedCC_Basics
        Dim rcTarget As rcData
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Find all the cells that are likely neighbors of the selected cell."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static lastFrame As Integer = -1
            If lastFrame < task.frameCount Then
                redCloud.Run(task.gray)
                dst2 = ApplyPal(redCloud.IDMap, 0)
                labels(2) = redCloud.labels(2)
                rcTarget = task.rcD
            End If

            If rcTarget Is Nothing Then Exit Sub
            Dim histogram As New cv.Mat
            Dim ranges() As Rangef = {New Rangef(0, redCloud.rcList.Count)}
            Rectangle(dst2, rcTarget.rect, task.highlight, task.lineWidth)
            dst1.SetTo(0)
            dst2(rcTarget.rect).CopyTo(dst1(rcTarget.rect))
            CalcHist({redCloud.IDMap(rcTarget.rect)}, {0}, rcTarget.mask, histogram, 1,
                     {redCloud.rcList.Count}, ranges)
            Dim histArray(histogram.Rows - 1) As Single
            histogram.GetArray(Of Single)(histArray)

            dst3.SetTo(0)
            For i = 1 To histArray.Length - 1
                If histArray(i) > 0 Then
                    For Each rc In redCloud.rcList
                        If rc.ID = i Then
                            DrawTour(dst3(rc.rect), rc.contour, white, task.lineWidth)
                        End If
                    Next
                End If
            Next
        End Sub
    End Class




    Public Class RedCC_BasicsNew : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public indexMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            desc = "Cursor.ai: Build a RedColor cell for each connected region of a Color8U color class."
        End Sub
        Public Shared Function idClick(rcList As List(Of rcData), IDMap As cv.Mat) As String
            Dim rctmp = XR_RedCC_Basics.rcFinder(rcList, IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X))
            If rctmp IsNot Nothing Then
                task.clickPoint = rctmp.maxDist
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
            If index > 0 Then
                task.rcD = rclist(index)
                task.color(task.rcD.rect).SetTo(white, task.rcD.mask)
                Rectangle(task.color, task.rcD.rect, task.highlight, task.lineWidth)
                Return task.rcD.displayCell()
            End If
            Return ""
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            If src.Channels <> 1 Then src = task.color8U.dst2

            Dim histogram As New Mat
            Dim ranges() As Rangef = {New Rangef(0, 256)}
            CalcHist({src}, {0}, New Mat, histogram, 1, {256}, ranges)
            Dim histArray(histogram.Rows - 1) As Single
            histogram.GetArray(Of Single)(histArray)

            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim colorCount As Integer
            For color = 0 To histArray.Length - 1
                If histArray(color) < task.minCellSize Then Continue For

                Dim bin As New Mat
                InRange(src, color, color, bin)

                Dim ccLabels As New Mat
                Dim stats As New Mat
                Dim centroids As New Mat
                Dim count = ConnectedComponentsWithStats(bin, ccLabels, stats, centroids, PixelConnectivity.Connectivity4)
                Dim added As Boolean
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
                    added = True
                    If sortList.Count >= 254 Then Exit For
                Next
                If added Then colorCount += 1
                If sortList.Count >= 254 Then Exit For
            Next

            IDMap.SetTo(0)
            indexMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In sortList.Values
                rc.Index = rcList.Count
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                indexMap(rc.rect).SetTo(rc.Index, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)
            dst3 = IDMap

            If standaloneTest() Then
                Dim clickText = RedC_Basics.indexClick(rcList, indexMap)
                SetTrueText(clickText, 3)
            End If

            labels(2) = CStr(rcList.Count - 1) + " cells with " + CStr(colorCount) + " Color8U colors."
            labels(3) = task.color8U.labels(3)
        End Sub
    End Class
End Namespace
