Imports System.Runtime.InteropServices : Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Flood_Basics : Inherits TaskParent
        Public rectList As New List(Of cv.Rect)
        Public indexList As New List(Of Integer)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "FloodFill the input and create a list of rect's sorted by pixel count."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = If(src.Channels = 1, src.Clone, task.color8U.dst2.Clone)
            dst2 = ApplyPal(dst1, 0)

            Dim sortList As New SortedList(Of Integer, cv.Rect)(New compareAllowIdenticalIntegerInverted)
            Dim sortIndexList As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
            Dim rect As cv.Rect
            mask.SetTo(0)
            For y = 0 To src.Height - 1
                For x = 0 To src.Width - 1
                    If mask.Get(Of Byte)(y, x) = 0 Then
                        Dim index = sortList.Count + 1
                        Dim flags = FloodFillFlags.FixedRange Or (index << 8)
                        Dim count = FloodFill(dst1, mask, New cv.Point(x, y), index, rect, 0, 0, flags)
                        If count >= task.minCellSize Then
                            sortList.Add(count, ValidateRect(rect))
                            sortIndexList.Add(count, index)
                        End If
                    End If
                Next
            Next

            rectList = New List(Of cv.Rect)(sortList.Values)
            indexList = New List(Of Integer)(sortIndexList.Values)
            labels(2) = CStr(rectList.Count) + " regions found, sorted by size"
        End Sub
    End Class






    'Public Class XR_Flood_Original : Inherits TaskParent
    '    Implements IDisposable
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
    '    Public fLess As New XR_FeatureLess_DepthFull
    '    Dim lastCenters As New HashSet(Of cv.Rect)
    '    Public Sub New()
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        cPtr = RedFlood_Open()
    '        desc = "Match the previous featureLess regions as best as possible."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        fLess.Run(task.grayOriginal.Clone)
    '        dst1 = fLess.dst1

    '        Dim imagePtr As IntPtr
    '        Dim inputData(src.Total - 1) As Byte
    '        dst1.GetArray(Of Byte)(inputData)
    '        Dim handleInput = GCHandle.Alloc(inputData, GCHandleType.Pinned)

    '        Dim minSize = task.gridWH * task.gridWH
    '        imagePtr = RedFlood_Run(cPtr, handleInput.AddrOfPinnedObject(), dst2.Rows, dst2.Cols, minSize)
    '        handleInput.Free()

    '        Dim mask = Mat.FromPixelData(dst2.Rows + 2, dst2.Cols + 2, MatType.CV_8U, imagePtr)
    '        dst0 = mask(task.maskRect).Clone

    '        Dim classCount = RedFlood_Count(cPtr)
    '        If classCount = 0 Then Exit Sub ' no data to process.

    '        Dim rectData = Mat.FromPixelData(classCount, 1, MatType.CV_32SC4, RedFlood_Rects(cPtr))
    '        Dim rects(classCount - 1) As cv.Rect
    '        rectData.GetArray(Of cv.Rect)(rects)

    '        Dim rcLastList = New List(Of rcData)(rcList)

    '        rcList.Clear()
    '        rcList.Add(New rcData) ' placeholder for zero...
    '        IDMap.SetTo(0)
    '        dst2.SetTo(0)
    '        Dim gRectSize = New cv.Size(task.gridWH, task.gridWH)
    '        For Each r In rects
    '            ' skip the cells that are just one gridRect.
    '            If r.Size <> gRectSize Then
    '                Dim rc = New rcData(dst0(r), r, rcList.Count)
    '                If rc.pixels > 0 Then
    '                    For i = 0 To lastCenters.Count - 1
    '                        Dim rect = lastCenters(i)
    '                        If rect.Contains(rc.maxDist) Then
    '                            rc.age = rcLastList(i).age + 1
    '                            Exit For
    '                        End If
    '                    Next
    '                    rc.ID = rcList.Count
    '                    rc.index = rcList.Count
    '                    rcList.Add(rc)
    '                    dst2(rc.rect).SetTo(task.scalarColors(rc.ID Mod 255), rc.mask)
    '                    IDMap(rc.rect).SetTo(rc.ID, rc.mask)
    '                End If
    '            End If
    '        Next

    '        lastCenters.Clear()
    '        For Each rc In rcList
    '            lastCenters.Add(task.gridNabeRects(rc.ID))
    '        Next

    '        labels(2) = CStr(rcList.Count) + " cells found. "
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = RedFlood_Close(cPtr)
    '    End Sub
    'End Class






    'Public Class Flood_OriginalDemo : Inherits TaskParent
    '    Dim flood As New XR_Flood_Original
    '    Public Sub New()
    '        If task.edges Is Nothing Then task.edges = New Edge_Basics
    '        labels(3) = "Edge_Canny output"
    '        desc = "Use color to connect FCS cells - visualize the data mostly."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        flood.Run(src)
    '        dst2 = flood.dst2

    '        dst1 = src.Clone

    '        CvtColor(task.edges.dst2, dst3, ColorConversionCodes.GRAY2BGR)

    '        dst2.SetTo(white, dst3)
    '    End Sub
    'End Class







    Public Class XR_Flood_Tiers : Inherits TaskParent
        Dim flood As New Flood_OriginalMask
        Dim tiers As New XR_Depth_Tiers
        Public Sub New()
            task.gOptions.showMyDst1.Checked = True
            desc = "Subdivide the Flood_Original cells using depth tiers."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim tier = task.gOptions.DebugSlider.Value
            tiers.Run(src)

            If tier >= tiers.classCount Then tier = 0

            If tier = 0 Then
                InRange(tiers.dst2, 0, 1, dst0)
                dst0 = Not dst0
            Else
                InRange(tiers.dst2, tier, tier, dst0)
                dst0 = Not dst0
            End If

            labels(2) = tiers.labels(2) + " in tier " + CStr(tier) + ".  Use the global options 'DebugSlider' to select different tiers."

            flood.inputRemoved = dst0
            flood.Run(task.color8U.dst2)

            dst2 = flood.dst2
            dst3 = flood.dst3

            SetTrueText(task.redC.strOut, 1)
        End Sub
    End Class





    'Public Class XR_Flood_Minimal : Inherits TaskParent
    '    Dim prep As New RedPrep_Basics
    '    Public Sub New()
    '        dst1 = New Mat(dst1.Size, MatType.CV_8U, 0)
    '        labels(2) = "Output is from RedPrep_Core. Click any region to floodfill it."
    '        labels(3) = "Mask resulting region selected by the click."
    '        desc = "Floodfill the selected segment of the RedPrep image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        prep.Run(src)
    '        dst2 = prep.dst1

    '        If task.mouseClickFlag Then
    '            Dim rect As New cv.Rect
    '            Dim pt = task.clickPoint
    '            Dim mask = New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
    '            Dim flags = FloodFillFlags.FixedRange Or (255 << 8) Or FloodFillFlags.MaskOnly
    '            Dim count = FloodFill(dst2, mask, pt, 255, rect, 0, 0, flags)
    '            dst1.SetTo(0)
    '            dst3 = mask(task.maskRect).Clone
    '            Rectangle(dst1, rect, Scalar.All(255), task.lineWidth)
    '        End If
    '    End Sub
    'End Class






    'Public Class Flood_Edges : Inherits TaskParent
    '    Public Sub New()
    '        If task.edges Is Nothing Then task.edges = New Edge_Basics
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        desc = "Floodfill the selected segment of the RedPrep image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        dst3 = task.edges.dst2
    '        labels(3) = task.edges.labels(2)

    '        Dim rcList = RedCloud_Core.sweepImage(dst3)

    '        Static indexMap As Integer
    '        dst1.SetTo(0)
    '        If indexMap >= rcList.Count Then indexMap = 0
    '        Dim rc = rcList(indexMap)
    '        dst1(rc.rect).SetTo(task.scalarColors(rc.ID), rc.mask)
    '        If heartbeatLTX() Then
    '            indexMap += 1
    '            If indexMap >= rcList.Count Then indexMap = 0
    '        End If

    '        dst2.SetTo(0)
    '        For Each rc In rcList
    '            dst2(rc.rect).SetTo(task.scalarColors(rc.ID), rc.mask)
    '        Next

    '        labels(2) = CStr(rcList.Count) + " cells were found."
    '    End Sub
    'End Class






    Public Class Flood_OriginalMask : Inherits TaskParent
        Public inputRemoved As New Mat
        Public showSelected As Boolean = True
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(3) = "The inputRemoved mask is used to limit how much of the image is processed."
            desc = "Floodfill by color as usual."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            InRange(task.pcSplit(2), task.MaxZmeters, 1000, inputRemoved)
            ConvertScaleAbs(inputRemoved, inputRemoved)
            src = task.color8U.dst2

            src.SetTo(0, inputRemoved)

            labels(2) = task.redC.labels(2)
            dst2 = task.redC.dst2.SetTo(0, inputRemoved)

            labels(2) = $"{task.redC.rcList.Count} cells identified"

            If showSelected Then SetTrueText(task.redC.strOut, 3)
        End Sub
    End Class




    Public Class XR_Flood_FeatureLess : Inherits TaskParent
        Dim fLess As New XR_FeatureLess_DepthFull
        Dim edges As New Edge_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Match flooded cells with FeatureLess clusters"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)
            dst2 = fLess.dst2
            labels(2) = fLess.labels(2)

            dst3 = task.redC.dst2
            labels(3) = task.redC.labels(2)

            Dim _edges_cvt As New Mat
            CvtColor(dst2, _edges_cvt, ColorConversionCodes.BGR2GRAY)
            edges.Run(_edges_cvt)
            dst3.SetTo(white, edges.dst2)

            SetTrueText(task.redC.strOut, 1)
        End Sub
    End Class




    Public Class Flood_UpLoDiff : Inherits TaskParent
        Public rectList As New List(Of cv.Rect)
        Public indexList As New List(Of Integer)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            If sliders.Setup(traceName) Then
                sliders.setupTrackBar("lo Diff", 0, 100, 2)
                sliders.setupTrackBar("up Diff", 0, 100, 2)
            End If
            desc = "FloodFill the input with an upDiff and loDiff to create a list of rect's sorted by pixel count."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static upSlider = OptionParent.FindSlider("up Diff")
            Static loSlider = OptionParent.FindSlider("lo Diff")

            Dim upDiff = cv.Scalar.All(upSlider.value)
            Dim loDiff = cv.Scalar.All(loSlider.value)

            dst1 = If(src.Channels = 1, src.Clone, task.color8U.dst2.Clone)

            Dim sortList As New SortedList(Of Integer, cv.Rect)(New compareAllowIdenticalIntegerInverted)
            Dim sortIndexList As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
            Dim rect As cv.Rect
            mask.SetTo(0)
            For y = 0 To src.Height - 1
                For x = 0 To src.Width - 1
                    If mask.Get(Of Byte)(y, x) = 0 Then
                        Dim index = sortList.Count + 1
                        Dim flags As FloodFillFlags = FloodFillFlags.Link4 Or FloodFillFlags.FixedRange Or
                                                      CType(index << 8, FloodFillFlags)
                        Dim count = FloodFill(dst1, mask, New cv.Point(x, y), index, rect, loDiff, upDiff, flags)
                        If count >= task.minCellSize Then
                            sortList.Add(count, ValidateRect(rect))
                            sortIndexList.Add(count, index)
                        End If
                    End If
                Next
            Next

            Dim tmp = mask(task.maskRect)
            dst2 = ApplyPal(tmp, 0)

            rectList = New List(Of cv.Rect)(sortList.Values)
            indexList = New List(Of Integer)(sortIndexList.Values)
            labels(2) = CStr(rectList.Count) + " regions found, sorted by size"
        End Sub
    End Class



    Public Class Flood_UpLoDiffColor : Inherits TaskParent
        Public rectList As New List(Of cv.Rect)
        Public indexList As New List(Of Integer)
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            If sliders.Setup(traceName) Then
                sliders.setupTrackBar("lo Diff", 0, 100, 15)
                sliders.setupTrackBar("up Diff", 0, 100, 15)
            End If
            desc = "FloodFill the input with an upDiff and loDiff to create a list of rect's sorted by pixel count."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static upSlider = OptionParent.FindSlider("up Diff")
            Static loSlider = OptionParent.FindSlider("lo Diff")

            Dim upDiff = cv.Scalar.All(upSlider.value)
            Dim loDiff = cv.Scalar.All(loSlider.value)

            If src.Channels <> 3 Then dst1 = task.color.Clone Else dst1 = src.Clone

            Dim sortList As New SortedList(Of Integer, cv.Rect)(New compareAllowIdenticalIntegerInverted)
            Dim sortIndexList As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
            Dim rect As cv.Rect
            mask.SetTo(0)
            For y = 0 To src.Height - 1
                For x = 0 To src.Width - 1
                    If mask.Get(Of Byte)(y, x) = 0 Then
                        Dim index = sortList.Count + 1
                        Dim flags As FloodFillFlags = FloodFillFlags.Link4 Or FloodFillFlags.FixedRange Or
                                                      CType(index << 8, FloodFillFlags)
                        Dim count = FloodFill(dst1, mask, New cv.Point(x, y), index, rect, loDiff, upDiff, flags)
                        If count >= task.minCellSize Then
                            sortList.Add(count, ValidateRect(rect))
                            sortIndexList.Add(count, index)
                        End If
                    End If
                Next
            Next

            Dim tmp = mask(task.maskRect)
            dst2 = ApplyPal(tmp, 0)

            rectList = New List(Of cv.Rect)(sortList.Values)
            indexList = New List(Of Integer)(sortIndexList.Values)
            labels(2) = CStr(rectList.Count) + " regions found, sorted by size"
        End Sub
    End Class




    Public Class Flood_LUT : Inherits TaskParent
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "FloodFill the input and create a list of rect's sorted by pixel count."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = If(src.Channels = 1, src.Clone, task.color8U.dst2.Clone)

            Dim rectList As New List(Of cv.Rect)
            Dim floodPoints As New List(Of cv.Point)
            Dim rect As cv.Rect
            mask.SetTo(0)
            Dim sortList As New SortedList(Of Integer, Integer)(New compareAllowIdenticalInteger)
            Dim flags = FloodFillFlags.FixedRange Or (255 << 8)
            Dim index As Integer
            For y = 0 To src.Height - 1 Step task.gridWH
                For x = 0 To src.Width - 1 Step task.gridWH
                    If mask.Get(Of Byte)(y, x) = 0 Then
                        index = rectList.Count + 1
                        Dim pt = New cv.Point(x, y)
                        Dim count = FloodFill(dst1, mask, pt, index, rect, 0, 0, flags)
                        If count >= task.minCellSize Then
                            rectList.Add(ValidateRect(rect))
                            floodPoints.Add(pt)
                            sortList.Add(task.gray.Get(Of Byte)(pt.Y, pt.X), index)
                        End If
                    End If
                Next
            Next

            Dim combos(255) As Byte
            Dim firstOldVal As Byte = 255, firstNewVal As Byte
            Dim oldVal As Byte, newVal As Byte
            For Each keyVal In sortList
                oldVal = keyVal.Value
                newVal = keyVal.Key
                combos(oldVal) = newVal

                If firstOldVal = 255 Then
                    firstOldVal = oldVal
                    firstNewVal = newVal
                End If
            Next

            Dim lutTable(255) As Byte
            Dim cIndex As Integer
            For i = 0 To 255
                If lutTable(i) = 0 Then
                    index = sortList.Keys(cIndex)
                    oldVal = sortList.Values(cIndex)
                    For j = i To index
                        lutTable(j) = oldVal
                    Next
                    newVal = index
                    lutTable(newVal) = oldVal
                    cIndex += 1
                    If cIndex >= sortList.Count Then
                        For j = index + 1 To 255
                            lutTable(j) = newVal
                        Next
                        Exit For
                    End If
                End If
            Next

            Dim lut As New cv.Mat(1, 256, cv.MatType.CV_8UC1)
            Marshal.Copy(lutTable, 0, lut.Data, lutTable.Length)

            Cv2.LUT(dst1, lut, dst2)
            dst3 = ApplyPal(dst1, 0)

            labels(2) = CStr(rectList.Count) + " regions found "
        End Sub
    End Class




    Public Class Flood_Gray : Inherits TaskParent
        Public mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
        Public Sub New()
            If sliders.Setup(traceName) Then
                sliders.setupTrackBar("lo Diff", 0, 100, 10)
                sliders.setupTrackBar("up Diff", 0, 100, 10)
            End If
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "FloodFill the input and create a list of rect's sorted by pixel count."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.gray
            dst1 = src.Clone

            Static upSlider = OptionParent.FindSlider("up Diff")
            Static loSlider = OptionParent.FindSlider("lo Diff")

            Dim upDiff = cv.Scalar.All(upSlider.value)
            Dim loDiff = cv.Scalar.All(loSlider.value)

            Dim rectList As New List(Of cv.Rect)
            Dim grayPoints As New List(Of Byte)
            Dim indexList As New List(Of Integer)
            Dim rect As cv.Rect
            mask.SetTo(0)
            Dim sortList As New SortedList(Of Integer, Integer)(New compareAllowIdenticalInteger)
            For y = 0 To src.Height - 1 Step task.gridWH
                For x = 0 To src.Width - 1 Step task.gridWH
                    If mask.Get(Of Byte)(y, x) = 0 Then
                        Dim index = rectList.Count + 1
                        Dim flags = FloodFillFlags.FixedRange Or (255 << 8)
                        Dim pt = New cv.Point(x, y)
                        Dim count = FloodFill(dst1, mask, pt, index, rect, loDiff, upDiff, flags)
                        If count >= task.minCellSize Then
                            rectList.Add(ValidateRect(rect))
                            Dim val = src.Get(Of Byte)(pt.Y, pt.X)
                            grayPoints.Add(val)
                            sortList.Add(val, index)
                            indexList.Add(index)
                        End If
                    End If
                Next
            Next

            dst2 = ApplyPal(dst1, 0)

            Dim lutTable(255) As Byte
            For i = 0 To sortList.Count - 1
                Dim oldVal As Byte = sortList.Keys(i)
                Dim newVal As Byte = sortList.Values(i)
                lutTable(oldVal) = newVal
            Next

            Dim lut As New cv.Mat(1, 256, cv.MatType.CV_8UC1)
            Marshal.Copy(lutTable, 0, lut.Data, lutTable.Length)

            Cv2.LUT(dst2, lut, dst0)
            dst3 = ApplyPal(dst0, 0)

            Dim overlaps As New List(Of cv.Rect)
            For i = 0 To rectList.Count - 1
                Dim r1 = rectList(i)
                For j = i + 1 To rectList.Count - 1
                    Dim r2 = rectList(j)
                    If r1.IntersectsWith(r2) Then
                        Rectangle(dst2, r1.Union(r2), task.highlight, task.lineWidth)
                        overlaps.Add(r1)
                    End If
                Next
            Next

            labels(2) = CStr(rectList.Count) + " regions found"
        End Sub
    End Class




    Public Class Flood_Color8U : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public Sub New()
            desc = "FloodFill the color8u input and keep the color about the same as the flooded cell."
        End Sub
        Public Shared Function floodAll(ByRef input As cv.Mat) As List(Of rcData)
            Dim mask As New Mat(New cv.Size(CInt(input.Width + 2), CInt(input.Height + 2)), MatType.CV_8U, 0)
            Dim rcList As New List(Of rcData)
            Dim rect As cv.Rect
            Dim flags = FloodFillFlags.FixedRange Or (255 << 8)
            For y As Integer = 0 To input.Height - 1 Step task.gridWH
                For x = 0 To input.Width - 1 Step task.gridWH
                    If mask.Get(Of Byte)(y, x) = 0 Then
                        Dim pt = New cv.Point(x, y)
                        Dim grayByte = task.gray.Get(Of Byte)(pt.Y, pt.X)
                        Dim count = FloodFill(input, mask, pt, grayByte, rect, 0, 0, flags)
                        If count >= task.minCellSize Then
                            rect = ValidateRect(rect)
                            Dim rc = New rcData(input(rect), rect, grayByte)
                            rcList.Add(rc)
                        End If
                    End If
                Next
            Next
            Return rcList
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.color8U.dst2.Clone
            rcList.Clear()
            rcList = New List(Of rcData)(floodAll(dst2))

            labels(2) = CStr(rcList.Count) + " regions found "
        End Sub
    End Class




    Public Class Flood_MaxDist : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Dim flood As New Flood_Color8U
        Public Sub New()
            desc = "Flood_Color8U on the heartbeat and flood maxdist otherwise."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Then
                flood.Run(src)
                labels(2) = flood.labels(2)
            Else
                Dim rect As cv.Rect
                Dim mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
                Dim flags = FloodFillFlags.FixedRange Or (255 << 8)
                rcList.Clear()
                For Each rc In flood.rcList

                    Dim meanVal As Scalar = Cv2.Mean(task.gray(rc.rect), rc.mask)
                    Dim grayByte = CByte(meanVal(0))
                    Dim count = FloodFill(task.color8U.dst2, mask, rc.maxDist, grayByte, rect, 0, 0, flags)
                    If count >= task.minCellSize Then
                        rect = ValidateRect(rect)
                        Dim rcNew = New rcData(task.color8U.dst2(rect), rect, grayByte)
                        rcList.Add(rcNew)
                    End If
                Next

                Dim newList = Flood_Color8U.floodAll(task.color8U.dst2)

                For Each rc In newList
                    rcList.Add(rc)
                Next

                dst2.SetTo(0)
                For Each rc In rcList
                    Dim meanVal As Scalar = Cv2.Mean(flood.dst2(rc.rect), rc.mask)
                    Dim grayByte = CByte(meanVal(0))
                    dst2(rc.rect).SetTo(grayByte, rc.mask)
                Next
            End If
        End Sub
    End Class
End Namespace

