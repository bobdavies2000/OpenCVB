Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class RedCloud_Basics : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public indexMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public classCount As Integer = 10 ' can be set externally as well.
        Dim ranges() As Rangef = {New Rangef(0.1, task.MaxZmeters)}
        Dim contours As New Contour_Core
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            task.gOptions.HistBinBar.Value = classCount
            desc = "Create contours for each depth tier (default is 0.5m)."
        End Sub
        Public Function displayCell(rclist As List(Of rcData), indexMap As cv.Mat) As Integer
            Static saveClickPoint As cv.Point = task.clickPoint
            If task.mouseClickFlag Then saveClickPoint = task.clickPoint
            Dim id = IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
            Static saveID As Byte = id
            Dim index = indexMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
            If id <> saveID And task.mouseClickFlag = False Then task.clickPoint = saveClickPoint
            task.rcD = Nothing
            If index < rclist.Count And id > 0 Then
                task.rcD = rclist(index)
                InRange(contours.IDMap, task.rcD.ID, task.rcD.ID, dst3)
                task.color.SetTo(white, dst3)
                SetTrueText(task.rcD.displayCell, 1)
                ' task.clickPoint = task.rcD.maxDist
                strOut = task.rcD.displayCell()
                saveID = id
            End If
            If id = 0 Then
                labels(3) = "Cell with ID = 0 found..."
                InRange(dst1, 0, 0, dst3)
            Else
                labels(3) = "The cell with index " + CStr(index) + " is shown below. Above are the cell's details."
            End If
            Return index
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            Dim histogram = New Mat(New Size(1, classCount), MatType.CV_32F, 0)
            For i = 1 To classCount - 1
                histogram.Set(Of Single)(0, i, i + 1)
            Next

            CalcBackProject({src}, {0}, histogram, dst0, ranges)
            dst0.ConvertTo(dst1, MatType.CV_8U)
            dst2 = ApplyPal(dst1)

            contours.Run(dst1)
            rcList = New List(Of rcData)(contours.rcList)
            indexMap = contours.indexMap
            IDMap = contours.IDMap.Clone

            Dim index = displayCell(rcList, indexMap)
            If index = 0 Then dst3.SetTo(0)

            labels(2) = "Depth range: 0.1 to " + task.MaxZmeters.ToString(fmt0) + " with " +
                        CStr(classCount) + " depth tiers.  " + CStr(rcList.Count) + " cells found."
        End Sub
    End Class





    'Public Class RedCloud_BasicsOld : Inherits TaskParent
    '    Dim redC As New XR_RedC_BasicsMerge
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
    '    Public prepEdges As New RedPrep_Basics
    '    Dim fLess As New FeatureLess_Basics
    '    Public Sub New()
    '        task.gOptions.stableDepthRGB.Checked = True
    '        desc = "Restrict the floodfill for depth data to the featureless regions."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        fLess.Run(task.gray)

    '        prepEdges.Run(src)
    '        dst0 = prepEdges.dst2.Clone
    '        dst1 = task.depthmask.Clone
    '        dst1.SetTo(0, dst0)
    '        redC.floodMask = task.noDepthMask.Clone
    '        redC.Run(dst1)

    '        Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
    '        For Each rc In redC.rcList
    '            If rc.ID = 0 Then Continue For
    '            sortList.Add(rc.pixels, rc)
    '        Next

    '        rcList.Clear()
    '        rcList.Add(New rcData)
    '        IDMap.SetTo(0)
    '        For Each rc In sortList.Values
    '            rc.index = rcList.Count
    '            rcList.Add(rc)
    '            IDMap(rc.rect).SetTo(rc.ID, rc.mask)
    '            If rcList.Count >= fLess.rcList.Count Then Exit For
    '        Next
    '        labels(2) = CStr(rcList.Count) + " cells shown with average depth."
    '        IDMap.SetTo(0, task.noDepthMask)

    '        dst2 = ApplyPal(IDMap, 0)

    '        For Each rc In rcList
    '            ' If rc.ID > 0 Then SetTrueText(rc.depthAvg.ToString(fmt3) + "m", rc.maxDStable, 2)
    '            If rc.ID > 0 Then SetTrueText(CStr(rc.index), rc.maxDStable, 2)
    '        Next

    '        If standaloneTest() Then dst3 = task.color8U.dst3
    '    End Sub
    'End Class





    Public Class RedCloud_Contours : Inherits TaskParent
        Public redCore As New RedCloud_Core
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public options As New Options_RedCloud
        Dim reduction As New Reduction_BasicsParmInput
        Public runSelectCell As Boolean = True
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            reduction.reductionFactor = 50
            desc = "Build contours for each cell"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            redCore.Run(src)
            labels(3) = redCore.labels(3)

            rcList.Clear()
            For Each rc In redCore.rcList
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rc.Index = rcList.Count
                rcList.Add(rc)
            Next

            Dim tmp = New cv.Mat(dst2.Size, cv.MatType.CV_8U)
            Dim tmpList As New List(Of rcData)
            For Each rc In rcList
                If rc.ID < 0 Then Continue For
                For i = rc.Index + 1 To rcList.Count - 1
                    Dim rcNext = rcList(i)
                    If rcNext.Index < 0 Then Continue For
                    If rc.ID = rcNext.ID Or rc.rect.Contains(rcNext.rect) Then
                        Dim ID = rc.ID
                        Dim rect = rc.rect.Union(rcNext.rect)
                        tmp(rect).SetTo(0)
                        rc.mask.CopyTo(tmp(rc.rect))
                        rcNext.mask.CopyTo(tmp(rcNext.rect))
                        rc = New rcData(tmp(rect), rect, 255) With {.ID = ID}
                        rcList(i).Index = -1
                    End If
                Next
                tmpList.Add(rc)
            Next

            IDMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In tmpList
                If rc.Index < 0 Then Continue For
                rc.Index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If standalone Then
                Dim clickID = IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
                If clickID > 0 Then
                    Dim rctmp = XR_RedCC_Basics.rcFinder(rcList, clickID)
                    If rctmp IsNot Nothing Then
                        Rectangle(dst2, rctmp.rect, task.highlight, task.lineWidth)
                        SetTrueText(rctmp.displayCell(), 3)
                    End If
                End If
            End If

            labels(2) = CStr(rcList.Count) + " cells found "
            labels(3) = redCore.labels(3)
        End Sub
    End Class





    Public Class XR_RedCloud_BasicsTest : Inherits TaskParent
        Public redCore As New RedCloud_Core
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public options As New Options_RedCloud
        Dim reduction As New Reduction_BasicsParmInput
        Public runSelectCell As Boolean = True
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            reduction.reductionFactor = 50
            desc = "Build contours for each cell"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            If task.quarterBeat Then
                reduction.Run(task.gray)
                dst1 = reduction.dst2
            End If

            redCore.Run(src)
            labels(3) = redCore.labels(3)

            rcList.Clear()
            rcList.Add(New rcData)
            Dim matchCount As Integer
            Dim unMatched As Integer
            Dim matchAverage As Single
            Dim blackVec As New Vec3b
            For Each rc In redCore.rcList
                If rc.age = 1 Then unMatched += 1 Else matchCount += 1
                matchAverage += rc.age
                rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                rc.Index = rcList.Count
                If rc.pixels < task.minCellSize Then Continue For
                rcList.Add(rc)
            Next

            Dim depths As New SortedList(Of Single, Integer)(New compareAllowIdenticalSingle)
            Dim maxDepth As Single
            For Each rc In rcList
                depths.Add(rc.depthMin, rc.Index)
                If maxDepth < rc.depthMax Then maxDepth = rc.depthMax
            Next

            Dim usedTiers As New List(Of Integer)
            IDMap.SetTo(0)
            For Each index In depths.Values
                Dim rc = rcList(index)
                If rc.ID = 0 Then Continue For
                rc.ID = Math.Floor(task.histogramBins * rc.depthMin / Math.Ceiling(maxDepth)) + 1
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                rcList(index) = rc
                If usedTiers.Contains(rc.ID) = False Then usedTiers.Add(rc.ID)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If rcList.Count >= 255 Then
                MsgBox("RedCloud_Basics has exceeded the 8-bit max.  Increase task.minCellSize?")
            End If
            labels(2) = CStr(unMatched) + " were new cells and " + CStr(matchCount) + " were matched, " +
                                "average age: " + (matchAverage / rcList.Count).ToString(fmt1)
            labels(3) = redCore.labels(3)
        End Sub
    End Class





    Public Class XR_RedCloud_KNN : Inherits TaskParent
        Dim redCloud As New RedCloud_Basics
        Dim knn As New KNN_Basics
        Public hulls As New List(Of List(Of cv.Point))
        Public Sub New()
            desc = "Identify corners in contours using KNN with the rect corners."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            dst3.SetTo(0)
            hulls.Clear()
            Dim listOfPoints = New List(Of List(Of cv.Point))
            For Each rc In redCloud.rcList
                If rc.contour.Count = 0 Then Continue For
                knn.trainInput.Clear()
                For Each pt In rc.contour
                    knn.trainInput.Add(pt)
                Next
                knn.queries = New List(Of Point2f)({New Point2f(0, 0), New Point2f(rc.rect.Width, 0),
                                      New Point2f(rc.rect.Width, rc.rect.Height), New Point2f(0, rc.rect.Height)})
                knn.Run(Nothing)

                listOfPoints.Clear()
                Dim hullList As New List(Of cv.Point)
                For i = 0 To 3
                    Dim pt = knn.trainInput(knn.result(i, 0))
                    hullList.Add(pt + rc.rect.TopLeft)
                Next
                listOfPoints.Add(hullList)
                FillPoly(dst3, listOfPoints, task.scalarColors(rc.ID Mod 255))
            Next
        End Sub
    End Class




    Public Class XR_RedCloud_Matches : Inherits TaskParent
        Dim redCloud As New RedCloud_Contours
        Public rcList As New List(Of rcData)
        Public Sub New()
            task.fOptions.ReductionColor.Value = 120
            desc = "Display the RedCloud cells that matched to the previous frame."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            labels(2) = redCloud.labels(2).Replace("new cells", "new cells (white)")

            dst3.SetTo(0)
            dst2.SetTo(0)
            rcList.Clear()
            For Each rc In redCloud.rcList
                If rc.age >= redCloud.options.ageThreshold Or rc.age = task.frameCount Then
                    dst2(rc.rect).SetTo(task.scalarColors(rc.ID Mod 255), rc.mask)
                    dst3(rc.rect).SetTo(task.scalarColors(rc.ID Mod 255), rc.mask)
                    rcList.Add(rc)
                Else
                    dst2(rc.rect).SetTo(white, rc.mask)
                End If
            Next

            If task.rcD IsNot Nothing Then Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
            SetTrueText(redCloud.strOut, 3)
            labels(3) = CStr(rcList.Count) + " matched cells below with > " + CStr(redCloud.options.ageThreshold) + " age"
        End Sub
    End Class





    Public Class XR_RedCloud_MotionFilter : Inherits TaskParent
        Dim redCloud As New RedCloud_Basics
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
        Dim pcMotion As New Motion_CloudPixel
        Public Sub New()
            dst1 = New Mat(dst1.Size, MatType.CV_8U, 0)
            desc = "Filter changes to the RedCloud cells with motion."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pcMotion.Run(emptyMat)

            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            dst1.SetTo(0)
            dst0.CopyTo(dst1, pcMotion.dst2)

            Dim histogram As New Mat
            Dim ranges() As Rangef = New Rangef() {New Rangef(0, redCloud.rcList.Count + 1)}
            CalcHist({dst1}, {0}, New Mat, histogram, 1, {redCloud.rcList.Count}, ranges)

            Dim count = CountNonZero(histogram)
            SetTrueText(CStr(count) + " cells had motion.", 3)
            If count = 0 Then Exit Sub
            histogram.Set(Of Single)(0, 0, 0) ' remove the count for cell 0 - no cell information.

            Dim histArray(histogram.Rows - 1) As Single
            histogram.GetArray(Of Single)(histArray)

            Dim rcMotionCells As New List(Of Integer)
            For i = 1 To histArray.Length - 1
                Dim rc = redCloud.rcList(i - 1)
                If histArray(i) > rc.pixels / 10 Then rcMotionCells.Add(i)
            Next

            dst3.SetTo(0)
            IDMap.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData)
            For Each rc In redCloud.rcList
                If rc.age > 1 Then
                    If rcMotionCells.Contains(rc.ID) = False Then
                        dst3(rc.rect).SetTo(task.scalarColors(rc.ID), rc.mask)
                        IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                        rc.Index = rcList.Count
                        rcList.Add(rc)
                    End If
                End If
            Next
        End Sub
    End Class





    Public Class XR_RedCloud_Motion : Inherits TaskParent
        Dim redCloud As New RedCloud_Basics
        Dim addw As New AddWeighted_Basics
        Dim pcMotion As New Motion_CloudPixel
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(3) = "Pixels with changes in depth that are larger than the expected error at that distance."
            desc = "Mix the cloud motion and RedCloud output with AddWeighted."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pcMotion.Run(emptyMat)
            redCloud.Run(src)
            dst1 = redCloud.dst2
            labels(1) = redCloud.labels(2)

            dst3 = pcMotion.dst2

            addw.src2 = dst1
            addw.Run(dst3)
            dst2 = addw.dst2
        End Sub
    End Class




    Public Class RedCloud_Features : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst1.Size, MatType.CV_8U, 0)
        Dim rcListLast As New List(Of rcData)
        Public fLessBricks As New List(Of cv.Rect)
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            If task.steadyCam Is Nothing Then task.steadyCam = New SteadyCam_Basics
            desc = "Identify regions by depth."
        End Sub
        Public Shared Function MyFinder(myList As List(Of rcData), id As Integer) As rcData
            If id = 0 Then Return Nothing
            For Each rc In myList
                If rc.ID = id Then Return myList(rc.Index)
            Next
            Return Nothing
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            rcListLast = New List(Of rcData)(rcList)

            IDMap.SetTo(0)
            fLessBricks.Clear()
            For Each r In task.grid.rects
                If CountNonZero(task.edges.dst2(r)) > 0 Then Continue For
                If r.Height <> task.gridWH Or r.Width <> task.gridWH Then Continue For ' odd sizes.
                IDMap(r).SetTo(255)
                fLessBricks.Add(r)
            Next

            Dim rect As cv.Rect
            Dim mask = New Mat(New Size(IDMap.Width + 2, IDMap.Height + 2), MatType.CV_8U, 0)
            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim rc As rcData
            Dim index As Integer = 1
            Dim flags = FloodFillFlags.FixedRange Or (255 << 8)
            For Each r In fLessBricks
                If IDMap.Get(Of Byte)(r.Y, r.X) = 255 Then
                    Dim count = FloodFill(IDMap, mask, r.TopLeft, index, rect, 0, 0, flags)
                    rc = New rcData(IDMap(rect), rect, index)
                    sortList.Add(rc.pixels, rc)
                    index += 1
                End If
            Next

            rcList.Clear()
            rcList.Add(New rcData) ' placeholder for zero...
            IDMap.SetTo(0)
            For Each rc In sortList.Values
                rc.Index = rcList.Count
                Dim pt = WarpAffine_Basics.WarpPoint(rc.maxDist, task.steadyCam.inverseM)
                pt = validatePoint(pt)
                rc.ID = dReference.dst2.Get(Of Byte)(pt.Y, pt.X)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                rc.pixels = CountNonZero(rc.mask)
                rcList.Add(rc)
            Next

            For Each rc In rcList
                If rc.Index = 0 Then Continue For
                If rc.motionPixels = 0 Then
                    Dim rclast = MyFinder(rcListLast, rc.ID)
                    If rclast IsNot Nothing Then
                        rc.age = rclast.age + 1
                        If rc.age >= 1000 Then rc.age = 10
                        rc.maxDStable = rclast.maxDStable
                    End If
                End If
                ' SetTrueText(CStr(rc.age), rc.maxDStable)
            Next

            dst2 = ApplyPal(IDMap, 0)

            For Each rc In rcList
                If rc.Index = 0 Then Continue For
                SetTrueText(CStr(rc.ID), rc.maxDist)
            Next

            Dim rcNext = MyFinder(rcList, IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X))
            If rcNext IsNot Nothing Then
                task.rcD = rcNext
                Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)
                SetTrueText(task.rcD.displayCell, 3)
            Else
                If rcList.Count > 1 Then task.rcD = rcList(1)
            End If

            labels(2) = CStr(rcList.Count - 1) + " featureless regions found.  Age is shown."
        End Sub
    End Class





    Public Class XR_RedCloud_Delaunay : Inherits TaskParent
        Dim redCloud As New RedCloud_Basics
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim ptList As New List(Of cv.Point2f)
        Dim facetList As New List(Of List(Of cv.Point))
        Dim fLess As New FeatureLess_Basics
        Dim dReference As New Grid_ReferenceMap
        Public Sub New()
            task.MaxZmeters = 20
            task.gOptions.stableDepthRGB.Checked = True
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Create a Delaunay map using the RedCloud maxDist points."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dReference.Run(emptyMat)
            fLess.Run(task.gray)

            Static myHeartBeat As Boolean
            If heartbeatLTX() Then myHeartBeat = True
            If task.almostHeartBeat Or task.firstPass Then
                If myHeartBeat Then
                    myHeartBeat = False
                    redCloud.Run(src)
                    labels(2) = redCloud.labels(2)
                    rcList = New List(Of rcData)(redCloud.rcList)

                    ptList.Clear()
                    For Each rc In redCloud.rcList
                        ptList.Add(rc.maxDist)
                    Next

                    IDMap.SetTo(0)
                    facetList = Delaunay_Basics.buildFacets(ptList)
                    For i = 0 To facetList.Count - 1
                        Dim index = dReference.dst2.Get(Of Byte)(ptList(i).Y, ptList(i).X)
                        FillConvexPoly(IDMap, facetList(i), index, LineTypes.Link4)
                    Next

                    For Each rc In redCloud.rcList
                        If rc.contour.Count = 0 Then Continue For
                        DrawTour(dst2(rc.rect), rc.contoursEx, task.scalarColors(rc.ID), -1)
                        rc.ID = dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                        DrawTour(IDMap(rc.rect), rc.contoursEx, rc.ID, -1)
                        DrawTour(dst2(rc.rect), rc.contoursEx, black, task.lineWidth)
                    Next
                    IDMap.SetTo(0, task.edges.dst2)

                    dst2 = ApplyPal(IDMap, 0)

                    'For Each rc In redCloud.rcList
                    '    DrawTour(dst2(rc.rect), rc.contour, black, task.lineWidth)
                    'Next

                    For Each pt In ptList
                        Circle(dst2, pt, task.DotSize, white, -1)
                    Next

                    dst3 = redCloud.dst2
                End If
            End If
        End Sub
    End Class






    Public Class XR_RedCloud_CellHistogram2 : Inherits TaskParent
        Dim plot As New PlotBar_Basics
        Dim redCloud As New RedCC_Core
        Public Sub New()
            task.gOptions.setHistogramBins(100)
            plot.createHistogram = True
            plot.removeZeroEntry = True
            desc = "Display the histogram of the RedCloud cells."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)
            If task.rcD Is Nothing Then Exit Sub

            SetTrueText(redCloud.strOut, 1)

            labels(3) = "Select a RedCloud cell to see the histogram"

            Dim depth As Mat = task.pcSplit(2)(task.rcD.rect)
            depth.SetTo(0, task.noDepthMask(task.rcD.rect))
            plot.minRange = 0
            plot.maxRange = task.MaxZmeters
            plot.Run(depth)
            labels(3) = "0 meters to " + task.MaxZmeters.ToString(fmt0) + " meters - vertical lines every meter"

            Dim incr = dst2.Width / task.MaxZmeters
            For i = 1 To CInt(task.MaxZmeters - 1)
                Dim x = incr * i
                Line(dst3, New cv.Point(x, 0), New cv.Point(x, dst2.Height), Scalar.White, task.lineWidth, task.lineType)
            Next
            dst3 = plot.dst2
        End Sub
    End Class






    Public Class XR_RedCloud_CellHistogram1 : Inherits TaskParent
        Dim plot As New PlotBar_Basics
        Dim redCloud As New RedCloud_Basics
        Public Sub New()
            desc = "Display the histogram of the RedCloud cells."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            labels(2) = redCloud.labels(2)

            Dim depths(redCloud.rcList.Count - 1) As Single
            For i = 1 To redCloud.rcList.Count - 1
                depths(i) = redCloud.rcList(i).depthAvg
            Next
            Dim depthMat = Mat.FromPixelData(depths.Length, 1, MatType.CV_32F, depths)

            Dim histogram As New Mat
            Dim ranges = {New Rangef(0, task.MaxZmeters)}
            CalcHist({depthMat}, {0}, New Mat, histogram, 1, {task.histogramBins}, ranges)

            plot.minRange = 0
            plot.maxRange = task.MaxZmeters
            plot.Run(histogram)
            labels(3) = "0 meters to " + task.MaxZmeters.ToString(fmt0)

            dst3 = plot.dst2

            For Each rc In redCloud.rcList
                If rc.ID = 0 Then Continue For

            Next
        End Sub
    End Class






    Public Class RedCloud_DepthTiers : Inherits TaskParent
        Public IDMap As cv.Mat
        Public rcList = New List(Of rcData)
        Public redMap As New RedPrep_Map
        Public Sub New()
            task.gOptions.HistBinBar.Value = 32
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Classify the redC cells by their depth to create tiers."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim depths As New SortedList(Of Single, Integer)(New compareAllowIdenticalSingle)
            Dim maxDepth As Single
            For Each rc In task.redC.rcList
                depths.Add(rc.depthMin, rc.index)
                If maxDepth < rc.depthMin Then maxDepth = rc.depthMax
            Next
            maxDepth = task.MaxZmeters
            labels(2) = "Depth values range From 0 to " + CStr(Math.Ceiling(maxDepth)) + " meters"

            dst3 = task.redC.dst2

            Dim usedTiers As New List(Of Integer)
            For Each index In depths.Values
                Dim rc = task.redC.rcList(index)
                If rc.ID = 0 Then Continue For
                Dim ID = Math.Floor(task.histogramBins * rc.depthMin / Math.Ceiling(maxDepth)) + 1
                task.redC.rcList(index).ID = ID
                If usedTiers.Contains(ID) = False Then usedTiers.Add(ID)
            Next

            task.redC.IDMap.SetTo(0)
            For Each rc In task.redC.rcList
                If rc.ID = 0 Then Continue For
                DrawTour(task.redC.IDMap(rc.rect), rc.contoursEx, New cv.Scalar(rc.ID), -1)
                If rc.depthMin > 0 Then SetTrueText(rc.depthMin.ToString(fmt3) + "m", rc.maxDStable, 2)
            Next

            dst2 = ApplyPal(task.redC.IDMap, 0)
            labels(3) = CStr(usedTiers.Count) + " depth tiers"
        End Sub
    End Class






    Public Class XR_RedCloud_TierRanges : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Dim redCloud As New RedCloud_Basics
        Dim tiers As New List(Of Integer)
        Public Sub New()
            task.gOptions.HistBinBar.Value = 32
            desc = "Identify the ranges of the different layers of depth data."
        End Sub
        Private Function adjustTiers(depths As List(Of Integer), maxVal As Single) As List(Of Integer)
            Dim usedTiers As New List(Of Integer)
            For Each index In depths
                Dim rc = redCloud.rcList(index)
                If rc.ID = 0 Or maxVal = 0 Then Continue For
                Dim ID = Math.Floor(task.histogramBins * rc.depthAvg / maxVal) + 1
                redCloud.rcList(index).ID = ID
                If usedTiers.Contains(ID) = False Then usedTiers.Add(ID)
            Next
            Return usedTiers
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatLTX() Then
                redCloud.Run(src)
                labels(2) = redCloud.labels(2)

                Dim depths As New SortedList(Of Single, Integer)(New compareAllowIdenticalSingleInverted)
                Dim maxDepth As Single
                For Each rc In redCloud.rcList
                    depths.Add(rc.depthMin, rc.index)
                    If maxDepth < rc.depthMax Then maxDepth = rc.depthMax
                Next

                Dim depthValues = New List(Of Integer)(depths.Values)
                maxDepth = Math.Ceiling(maxDepth)
                While 1
                    tiers = adjustTiers(depthValues, maxDepth)
                    If tiers.Count >= 10 Then Exit While
                    If maxDepth <= 3 Then Exit While
                    maxDepth -= 1
                End While

                redCloud.IDMap.SetTo(0)
                For Each rc In redCloud.rcList
                    If rc.ID = 0 Then Continue For
                    DrawTour(redCloud.IDMap(rc.rect), rc.contoursEx, New cv.Scalar(rc.ID), -1)
                Next
                dst2 = ApplyPal(redCloud.IDMap, 0)
                labels(3) = CStr(tiers.Count) + " depth tiers"
            End If
        End Sub
    End Class






    'Public Class XR_RedCloud_TierRanges : Inherits TaskParent
    '    Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
    '    Dim redCloud As New RedCloud_Basics
    '    Dim redC As New RedC_Basics
    '    Public Sub New()
    '        task.gOptions.HistBinBar.Value = 32
    '        desc = "Identify the ranges of the different layers of depth data."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        redCloud.Run(src)
    '        labels(2) = redCloud.labels(2)

    '        Dim depthSorted As New SortedList(Of Single, Integer)(New compareAllowIdenticalSingle)
    '        Dim maxDepth As Single
    '        For Each rc In redCloud.rcList
    '            depthSorted.Add(rc.depthMin, rc.index)
    '            If maxDepth < rc.depthMax Then maxDepth = rc.depthMax
    '        Next

    '        Const desiredCount As Integer = 5
    '        Dim incr As Single = maxDepth / desiredCount
    '        Dim boundaryMin As New List(Of Single)
    '        Dim boundaryMax As New List(Of Single)
    '        Dim maxDesired = CInt(depthSorted.Keys.Count / 3)
    '        While boundaryMin.Count < desiredCount Or boundaryMin.Count > maxDesired
    '            boundaryMin.Clear()
    '            boundaryMax.Clear()
    '            Dim val1 = depthSorted.Keys(1) ' first value is always zero.
    '            For i = 0 To depthSorted.Keys.Count - 2
    '                Dim val2 = depthSorted.Keys(i + 1)
    '                If (val2 - val1) > incr Then
    '                    boundaryMin.Add(val1)
    '                    boundaryMax.Add(val2)
    '                    val1 = val2
    '                End If
    '            Next
    '            If boundaryMin.Count < desiredCount Then
    '                incr -= 0.05
    '            End If
    '            If boundaryMin.Count > maxDesired Then
    '                incr += 0.05
    '            End If
    '        End While

    '        strOut = "Ranges for tiers" + vbCrLf
    '        Dim minVal As Single, maxVal As Single

    '        IDMap.SetTo(0)
    '        Dim tmp As New cv.Mat
    '        For i = 0 To boundaryMin.Count - 2
    '            minVal = boundaryMin(i)
    '            maxVal = boundaryMax(i)
    '            Dim bestBound = maxVal + (boundaryMin(i + 1) - maxVal) / 2
    '            InRange(task.pcSplit(2), minVal, bestBound, tmp)
    '            IDMap.SetTo(i + 1, tmp)
    '        Next
    '        InRange(task.pcSplit(2), boundaryMax.Last, task.MaxZmeters, tmp)
    '        IDMap.SetTo(boundaryMin.Count, tmp)

    '        dst2 = ApplyPal(IDMap, 0)

    '        For Each rc In redCloud.rcList
    '            If rc.ID = 0 Then Continue For
    '            SetTrueText(rc.depthMin.ToString(fmt3) + "m", rc.maxDStable, 2)
    '        Next

    '        labels(3) = CStr(boundaryMin.Count) + " depth tiers"
    '    End Sub
    'End Class






    Public Class RedCloud_CellHistogram : Inherits TaskParent
        Dim plot As New PlotBar_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            task.gOptions.setHistogramBins(100)
            plot.createHistogram = True
            plot.removeZeroEntry = True
            desc = "Display the histogram of the depth values of the RedColor cells."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            If task.rcD Is Nothing Then Exit Sub

            Dim clickText = RedC_Basics.indexClick(task.redC.rcList, task.redC.indexMap)
            SetTrueText(clickText, 1)

            labels(3) = "Select a cell to see the histogram of the depth values for that cell."

            Dim depth As Mat = task.pcSplit(2)(task.rcD.rect)
            depth.SetTo(0, task.noDepthMask(task.rcD.rect))
            plot.minRange = 0
            plot.maxRange = task.MaxZmeters
            plot.Run(depth)
            labels(3) = "0 meters to " + task.MaxZmeters.ToString(fmt0) + " meters - vertical lines every meter"

            Dim incr = dst2.Width / task.MaxZmeters
            For i = 1 To CInt(task.MaxZmeters - 1)
                Dim x = incr * i
                Line(dst3, New cv.Point(x, 0), New cv.Point(x, dst2.Height), Scalar.White, task.lineWidth, task.lineType)
            Next
            dst3 = plot.dst2
        End Sub
    End Class





    Public Class RedCloud_Identify : Inherits TaskParent
        Dim rcListLast As New List(Of rcData)
        Dim rcMapLast As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim rcIndexLast As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public Sub New()
            If task.redCloud Is Nothing Then task.redCloud = New RedCloud_Basics
            desc = "Update the age and maxDStable fields."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone Then task.redCloud.Run(src)
            dst2 = task.redCloud.dst2
            labels(2) = task.redCloud.labels(2)

            For i = 0 To task.redCloud.rcList.Count - 1
                Dim rc = task.redCloud.rcList(i)
                Dim idLast = rcMapLast.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                If rc.ID = idLast Then
                    Dim indexLast = rcIndexLast.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                    If rc.motionPixels = 0 Then
                        rc = rcListLast(indexLast)
                        rc.age += 1
                    Else
                        rc.age = rcListLast(indexLast).age + 1
                        rc.maxDStable = rcListLast(indexLast).maxDStable
                    End If
                End If
                If rc.age > 999 Then rc.age = 100
                task.redCloud.rcList(i) = rc
            Next

            For Each rc In task.redCloud.rcList
                SetTrueText(CStr(rc.age), rc.maxDist, 2)
            Next

            rcListLast = New List(Of rcData)(task.redCloud.rcList)
            rcMapLast = task.redCloud.IDMap.Clone
            rcIndexLast = task.redCloud.indexMap.Clone
        End Sub
    End Class






    Public Class XR_RedCloud_CellHistogram : Inherits TaskParent
        Dim redCloud As New RedCloud_Basics
        Dim redC As New RedC_Basics
        Public Sub New()
            desc = "Display the histogram of the RedCloud cells."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redC.Run(src)

            redCloud.Run(src)
            labels(2) = redCloud.labels(2)

            Dim depths As New List(Of Single)
            For Each rc In redCloud.rcList
                depths.Add(rc.depthAvg)
            Next

            Dim maxval = depths.Max
            Static maxDepth = Math.Ceiling(maxval)
            maxDepth = Math.Ceiling(maxval)
            If maxDepth = 0 Then Exit Sub
            For Each rc In redCloud.rcList
                rc.ID = Math.Floor(task.histogramBins * rc.depthAvg / maxDepth)
            Next

            redCloud.IDMap.SetTo(0)
            For Each rc In redCloud.rcList
                If rc.ID = 0 Then Continue For
                DrawTour(redCloud.IDMap(rc.rect), rc.contoursEx, New cv.Scalar(rc.ID), -1)
            Next

            dst2 = ApplyPal(redCloud.IDMap, 0)
        End Sub
    End Class





    Public Class RedCloud_Histogram : Inherits TaskParent
        Public histogram As New cv.Mat
        Public sectionMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public ranges As New List(Of Rangef)
        Public Const sectionCount As Integer = 10
        Const histBins As Integer = 100
        Const gapFraction As Single = 0.02F ' bins under this fraction of the peak are empty gaps
        Dim plotHist As New PlotBar_Basics
        Private Structure DepthSpan
            Dim minDepth As Single
            Dim maxDepth As Single
            Dim startBin As Integer
            Dim endBin As Integer
            Sub New(startBin As Integer, endBin As Integer, minRange As Single, incr As Single)
                Me.startBin = startBin
                Me.endBin = endBin
                minDepth = minRange + startBin * incr
                maxDepth = minRange + (endBin + 1) * incr
            End Sub
        End Structure
        Public Sub New()
            plotHist.removeZeroEntry = False
            plotHist.addLabels = False
            labels(2) = "Depth divided into X sections"
            desc = "Cursor.ai: Build a histogram of the depth data and split it into X sections at the largest gaps."
        End Sub
        Private Shared Function SmoothHistogram(hist As Single()) As Single()
            Dim smooth(hist.Length - 1) As Single
            For i = 0 To hist.Length - 1
                Dim total = hist(i)
                Dim n = 1
                If i > 0 Then
                    total += hist(i - 1)
                    n += 1
                End If
                If i < hist.Length - 1 Then
                    total += hist(i + 1)
                    n += 1
                End If
                smooth(i) = total / n
            Next
            Return smooth
        End Function
        Private Shared Function BuildSpans(smooth As Single(), minRange As Single, incr As Single) As List(Of DepthSpan)
            Dim spans As New List(Of DepthSpan)
            Dim peak = smooth.Max()
            If peak <= 0 Then Return spans

            Dim floor = peak * gapFraction
            Dim inRun = False
            Dim runStart = 0
            For i = 0 To smooth.Length - 1
                If smooth(i) > floor Then
                    If Not inRun Then
                        inRun = True
                        runStart = i
                    End If
                ElseIf inRun Then
                    spans.Add(New DepthSpan(runStart, i - 1, minRange, incr))
                    inRun = False
                End If
            Next
            If inRun Then spans.Add(New DepthSpan(runStart, smooth.Length - 1, minRange, incr))
            If spans.Count = 0 Then spans.Add(New DepthSpan(0, smooth.Length - 1, minRange, incr))
            Return spans
        End Function
        Private Shared Function SplitSpan(span As DepthSpan, smooth As Single(), minRange As Single, incr As Single) As DepthSpan()
            Dim cutDepth = (span.minDepth + span.maxDepth) / 2
            Dim bestValley = -1
            Dim bestScore = 0.0F
            If span.endBin > span.startBin + 1 Then
                For b = span.startBin + 1 To span.endBin - 1
                    Dim leftMax = 0.0F
                    For j = span.startBin To b - 1
                        If smooth(j) > leftMax Then leftMax = smooth(j)
                    Next
                    Dim rightMax = 0.0F
                    For j = b + 1 To span.endBin
                        If smooth(j) > rightMax Then rightMax = smooth(j)
                    Next
                    Dim shoulder = Math.Min(leftMax, rightMax)
                    Dim score = shoulder - smooth(b)
                    If shoulder > 0 AndAlso score > bestScore AndAlso smooth(b) <= shoulder * 0.75F Then
                        bestScore = score
                        bestValley = b
                    End If
                Next
            End If
            If bestValley >= 0 Then cutDepth = minRange + (bestValley + 0.5F) * incr
            If cutDepth <= span.minDepth Or cutDepth >= span.maxDepth Then
                cutDepth = (span.minDepth + span.maxDepth) / 2
            End If

            Dim cutBin = CInt(Math.Floor((cutDepth - minRange) / incr))
            If cutBin < span.startBin Then cutBin = span.startBin
            If cutBin > span.endBin Then cutBin = span.endBin

            Dim left As DepthSpan
            left.minDepth = span.minDepth
            left.maxDepth = cutDepth
            left.startBin = span.startBin
            left.endBin = Math.Max(span.startBin, cutBin - 1)

            Dim right As DepthSpan
            right.minDepth = cutDepth
            right.maxDepth = span.maxDepth
            right.startBin = Math.Min(span.endBin, cutBin)
            right.endBin = span.endBin
            Return {left, right}
        End Function
        Private Shared Sub FitToCount(spans As List(Of DepthSpan), smooth As Single(), minRange As Single, incr As Single)
            While spans.Count > sectionCount
                Dim best = 0
                Dim bestGap = Single.MaxValue
                For i = 0 To spans.Count - 2
                    Dim gap = spans(i + 1).minDepth - spans(i).maxDepth
                    If gap < bestGap Then
                        bestGap = gap
                        best = i
                    End If
                Next
                Dim merged = spans(best)
                merged.maxDepth = spans(best + 1).maxDepth
                merged.endBin = spans(best + 1).endBin
                spans(best) = merged
                spans.RemoveAt(best + 1)
            End While

            Dim guard = 0
            While spans.Count < sectionCount And guard < sectionCount
                guard += 1
                Dim best = -1
                Dim bestWidth = 0.001F
                For i = 0 To spans.Count - 1
                    Dim width = spans(i).maxDepth - spans(i).minDepth
                    If width > bestWidth Then
                        bestWidth = width
                        best = i
                    End If
                Next
                If best < 0 Then Exit While
                Dim parts = SplitSpan(spans(best), smooth, minRange, incr)
                spans(best) = parts(0)
                spans.Insert(best + 1, parts(1))
            End While
        End Sub
        Private Shared Sub CloseGaps(spans As List(Of DepthSpan), minRange As Single, maxRange As Single)
            If spans.Count = 0 Then Exit Sub
            Dim first = spans(0)
            first.minDepth = minRange
            spans(0) = first
            For i = 0 To spans.Count - 2
                Dim mid = (spans(i).maxDepth + spans(i + 1).minDepth) / 2
                Dim left = spans(i)
                Dim right = spans(i + 1)
                left.maxDepth = mid
                right.minDepth = mid
                spans(i) = left
                spans(i + 1) = right
            Next
            Dim last = spans(spans.Count - 1)
            last.maxDepth = maxRange
            spans(spans.Count - 1) = last
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)
            If src Is Nothing OrElse src.Empty Then Exit Sub

            Dim maxZ = task.MaxZmeters
            If maxZ <= 0 Then Exit Sub

            ' Keep valid depth, and nothing farther than MaxZmeters.
            Dim withinMax As New cv.Mat
            InRange(src, 0, maxZ, withinMax)
            Dim histMask As New cv.Mat
            If task.depthmask IsNot Nothing AndAlso task.depthmask.Size = src.Size AndAlso
                CountNonZero(task.depthmask) > 0 Then
                BitwiseAnd(task.depthmask, withinMax, histMask)
            Else
                InRange(src, 0.001F, maxZ, histMask)
            End If
            If CountNonZero(histMask) = 0 Then Exit Sub

            Dim mm = GetMinMax(src, histMask)
            Dim minRange = CSng(mm.minVal)
            Dim maxRange = CSng(Math.Min(mm.maxVal, CDbl(maxZ)))
            If Single.IsNaN(minRange) OrElse Single.IsInfinity(minRange) Then Exit Sub
            If Single.IsNaN(maxRange) OrElse Single.IsInfinity(maxRange) Then Exit Sub
            If minRange >= maxZ OrElse maxRange - minRange < 0.001F Then Exit Sub

            Dim incr = (maxRange - minRange) / histBins
            CalcHist({src}, {0}, histMask, histogram, 1, {histBins}, {New Rangef(minRange, maxRange)})

            Dim histArray(histBins - 1) As Single
            histogram.GetArray(Of Single)(histArray)
            Dim smooth = SmoothHistogram(histArray)
            Dim spans = BuildSpans(smooth, minRange, incr)
            If spans.Count = 0 Then Exit Sub
            FitToCount(spans, smooth, minRange, incr)
            CloseGaps(spans, minRange, maxRange)

            ranges.Clear()
            sectionMap.SetTo(0)
            strOut = "Depth sections in meters" + vbCrLf
            For i = 0 To spans.Count - 1
                ranges.Add(New Rangef(spans(i).minDepth, spans(i).maxDepth))
                Dim mask As New cv.Mat
                InRange(src, spans(i).minDepth, spans(i).maxDepth, mask)
                sectionMap.SetTo(i + 1, mask)
                strOut += CStr(i + 1).PadLeft(2) + "  " + spans(i).minDepth.ToString(fmt2) + "m to " +
                          spans(i).maxDepth.ToString(fmt2) + "m" + vbCrLf
            Next
            If task.noDepthMask IsNot Nothing AndAlso task.noDepthMask.Size = sectionMap.Size Then
                sectionMap.SetTo(0, task.noDepthMask)
            End If
            dst2 = ApplyPal(sectionMap, 0)
            SetTrueText(strOut, 1)

            plotHist.Run(histogram)
            dst3 = plotHist.dst2.Clone()
            Dim depthSpan = maxRange - minRange
            For i = 0 To spans.Count - 2
                Dim x = CInt(dst3.Width * (spans(i).maxDepth - minRange) / depthSpan)
                x = Math.Max(0, Math.Min(dst3.Width - 1, x))
                Line(dst3, New cv.Point(x, 0), New cv.Point(x, dst3.Height), yellow, task.lineWidth)
            Next
            For i = 0 To spans.Count - 1
                Dim x0 = CInt(dst3.Width * (spans(i).minDepth - minRange) / depthSpan)
                Dim x1 = CInt(dst3.Width * (spans(i).maxDepth - minRange) / depthSpan)
                If x1 - x0 > 14 Then SetTrueText(CStr(i + 1), New cv.Point(Math.Max(0, x0 + 2), 4), 3)
            Next

            labels(2) = CStr(spans.Count) + " depth sections split at the largest histogram gaps"
            labels(3) = "Depth histogram " + minRange.ToString(fmt2) + "m to " + maxRange.ToString(fmt2) +
                        "m. Yellow lines are the section boundaries."
        End Sub
    End Class




    Public Class RedCloud_Instability : Inherits TaskParent
        Dim redCloud As New RedCloud_CellHistogram
        Dim diff As New Diff_Basics
        Dim accum As New AddWeighted_Accumulate
        Public Sub New()
            desc = "Identify the unstable cells in the RedCloud_CellHistogram"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst3 = redCloud.dst2
            labels(3) = redCloud.labels(2)

            CvtColor(redCloud.dst2, dst1, cv.ColorConversionCodes.BGR2GRAY)
            diff.Run(dst1)

            accum.Run(diff.dst2)
            dst2 = accum.dst2

            Threshold(dst2, dst0, 0, 255, cv.ThresholdTypes.Binary)
            dst3.SetTo(0, dst0)
        End Sub
    End Class




    Public Class RedCloud_BasicsNew : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public indexMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public classCount As Integer = 10 ' can be set externally as well.
        Dim ranges() As Rangef = {New Rangef(0.1, task.MaxZmeters)}
        Dim contours As New Contour_Core
        Dim refer As New Delaunay_ReferenceMap
        Public Sub New()
            task.gOptions.HistBinBar.Value = classCount
            desc = "Create contours for each depth tier (default is 0.5m)."
        End Sub
        Public Function displayCell(rclist As List(Of rcData), indexMap As cv.Mat) As Integer
            Static saveClickPoint As cv.Point = task.clickPoint
            If task.mouseClickFlag Then saveClickPoint = task.clickPoint
            Dim id = IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
            Static saveID As Byte = id
            Dim index = indexMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
            If id <> saveID And task.mouseClickFlag = False Then task.clickPoint = saveClickPoint
            task.rcD = Nothing
            If index < rclist.Count And id > 0 Then
                task.rcD = rclist(index)
                InRange(contours.IDMap, task.rcD.ID, task.rcD.ID, dst3)
                task.color.SetTo(white, dst3)
                SetTrueText(task.rcD.displayCell, 1)
                task.clickPoint = task.rcD.maxDist
                saveID = id
            End If
            If id = 0 Then
                labels(3) = "Cell with ID = 0 found..."
                InRange(dst1, 0, 0, dst3)
            Else
                labels(3) = "The cell with index " + CStr(index) + " is shown below. Above are the cell's details."
            End If
            Return index
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            Dim histogram = New Mat(New Size(1, classCount), MatType.CV_32F, 0)
            For i = 1 To classCount - 1
                histogram.Set(Of Single)(0, i, i + 1)
            Next

            CalcBackProject({src}, {0}, histogram, dst0, ranges)
            dst0.ConvertTo(dst1, MatType.CV_8U)
            dst2 = ApplyPal(dst1)

            contours.Run(dst1)
            rcList = New List(Of rcData)(contours.rcList)
            indexMap = contours.indexMap
            IDMap = contours.IDMap.Clone

            Dim index = displayCell(rcList, indexMap)
            If index = 0 Then dst3.SetTo(0)

            labels(2) = "Depth range: 0.1 to " + task.MaxZmeters.ToString(fmt0) + " with " +
                        CStr(classCount) + " depth tiers.  " + CStr(rcList.Count) + " cells found."
        End Sub
    End Class






    Public Class RedCloud_PointCloud : Inherits TaskParent
        Dim reduction As New Reduction_Basics
        Dim redC As New RedC_Basics
        Public Sub New()
            labels(2) = "8-bit reduced depth"
            task.gOptions.stableDepthRGB.Checked = True
            desc = "Use reduction to smooth depth data"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32FC3 Then src = task.pcSplit(2)

            src *= 255 / task.MaxZmeters
            src.ConvertTo(dst0, MatType.CV_32S)
            reduction.Run(dst0)
            reduction.dst2.ConvertTo(dst2, MatType.CV_32F)

            dst2.ConvertTo(dst2, MatType.CV_8U)
            dst2 += 1
            Dim mm = GetMinMax(dst2)

            redC.Run(dst2 * 255 / mm.maxVal)
            dst3 = redC.dst2
            labels(3) = redC.labels(2)
        End Sub
    End Class





    Public Class RedC_ViewLeft : Inherits TaskParent
        Dim redC As New RedC_Basics
        Dim color8U As New Color8U_Basics
        Public Sub New()
            dst2 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            desc = "Create a cell map for the left camera image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels = 1 Then color8U.Run(src) Else color8U.Run(task.leftView)
            redC.Run(color8U.dst2)
            dst2.SetTo(0)
            For Each rc In redC.rcList
                dst2(rc.rect).SetTo(rc.grayAvg, rc.mask)
            Next
            labels(2) = redC.labels(2)
        End Sub
    End Class





    Public Class RedC_ViewRight : Inherits TaskParent
        Dim redC As New RedC_Basics
        Dim color8U As New Color8U_Basics
        Public Sub New()
            dst2 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            desc = "Create a cell map for the right camera image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels = 1 Then color8U.Run(src) Else color8U.Run(task.rightView)
            redC.Run(color8U.dst2)
            dst2.SetTo(0)
            For Each rc In redC.rcList
                dst2(rc.rect).SetTo(rc.grayAvg, rc.mask)
            Next
            labels(2) = redC.labels(2)
        End Sub
    End Class




    Public Class RedC_ViewLR : Inherits TaskParent
        Dim redLeft As New RedC_ViewLeft
        Dim redRight As New RedC_ViewRight
        Public Sub New()
            desc = "Display both the left view cells and right view cells"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redLeft.Run(task.leftView)
            dst2 = redLeft.dst2
            labels(2) = "Left View: " + redLeft.labels(2)

            redRight.Run(task.rightView)
            dst3 = redRight.dst2
            labels(3) = "Right View: " + redRight.labels(2)
        End Sub
    End Class





    Public Class RedC_EdgesLR : Inherits TaskParent
        Dim edgesLR As New Edge_LeftRight
        Dim redLeft As New RedC_ViewLeft
        Dim redRight As New RedC_ViewRight
        Public Sub New()
            desc = "Get the cells for the EdgesLR images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edgesLR.Run(emptyMat)

            redLeft.Run(edgesLR.dst2)
            dst2 = redLeft.dst2
            labels(2) = "Left View" + redLeft.labels(2)

            redRight.Run(edgesLR.dst3)
            dst3 = redRight.dst2
            labels(3) = "Right View: " + redRight.labels(2)
        End Sub
    End Class




    Public Class RedCloud_Core : Inherits TaskParent
        Public prepEdges As New RedPrep_Edges
        Public rcList As New List(Of rcData)
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Find the biggest chunks of consistent depth data "
        End Sub
        Public Shared Function sweepImage(input As Mat) As List(Of rcData)
            Dim index As Integer = 1
            Dim rect As New cv.Rect
            Dim mask = New Mat(New Size(input.Width + 2, input.Height + 2), MatType.CV_8U, 0)
            Dim flags As FloodFillFlags = FloodFillFlags.Link4
            Dim rc As rcData
            Dim newList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For y = 0 To input.Height - 1 Step task.gridWH
                For x = 0 To input.Width - 1 Step task.gridWH
                    Dim pt = New cv.Point(x, y)
                    ' skip the regions with no depth or those that were already floodfilled.
                    If input.Get(Of Byte)(pt.Y, pt.X) = 0 Then
                        Dim count = FloodFill(input, mask, pt, index, rect, 0, 0, flags)
                        If rect.Width > 0 And rect.Height > 0 Then
                            If count >= task.minCellSize Then
                                rc = New rcData(input(rect), rect, index)
                                newList.Add(rc.pixels, rc)
                                index += 1
                                rc.ID = newList.Count
                            End If
                        End If
                    End If
                Next
            Next

            Return New List(Of rcData)(newList.Values)
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then
                prepEdges.Run(src)
                src = prepEdges.dst2.Clone
            End If

            rcList = sweepImage(src)
            If rcList.Count = 0 Then
                rcList.Add(New rcData(src, New cv.Rect(0, 0, src.Width, src.Height), 1))
                task.rcD = rcList(0)
            End If
            dst2.SetTo(0)
            For Each rc In rcList
                If rc.pixels < task.minCellSize Then Continue For
                dst2(rc.rect).SetTo(rc.ID, rc.mask)
            Next
            If rcList.Count >= 255 Then MsgBox("RedCloud_Core has exceeded the 8-bit max.  Increase task.minCellSize?")
            dst3 = ApplyPal(dst2, 0)
            labels(2) = "RedCloud cells identified: " + CStr(rcList.Count)
        End Sub
    End Class

End Namespace