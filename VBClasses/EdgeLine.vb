Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCVSharp
Imports System.Runtime.InteropServices
Namespace VBClasses
    'Public Class EdgeLine_Basics : Inherits TaskParent
    '    Implements IDisposable
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat
    '    Public classCount As Integer
    '    Dim fless As New FeatureLess_Basics
    '    Public Sub New()
    '        cPtr = EdgeLineRaw_Open()
    '        dst2 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
    '        If standalone Then task.gOptions.showMotionMask.Checked = True
    '        desc = "Use EdgeLines to find edges/lines but without using motionMask directly"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        fless.Run(task.gray)
    '        If src.Channels <> 1 Then src = task.gray

    '        Dim cppData(src.Total - 1) As Byte
    '        src.GetArray(Of Byte)(cppData)
    '        Dim handlesrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = EdgeLineRaw_RunCPP(cPtr, handlesrc.AddrOfPinnedObject(), src.Rows, src.Cols, task.lineWidth)
    '        handlesrc.Free()
    '        Dim tmp = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_32S, imagePtr)
    '        tmp.ConvertTo(IDMap, cv.MatType.CV_8U)

    '        Dim rectPtr = EdgeLineRaw_Rects(cPtr)
    '        If rectPtr = IntPtr.Zero Then Exit Sub ' no rects

    '        classCount = EdgeLineRaw_GetSegCount(cPtr)
    '        If classCount = 0 Then Exit Sub ' nothing to work with....

    '        Dim rects(classCount - 1) As cv.Rect
    '        Dim rectData = Mat.FromPixelData(classCount, 1, MatType.CV_32SC4, rectPtr)
    '        rectData.GetArray(Of cv.Rect)(rects)

    '        dst2.SetTo(0)
    '        rcList.Clear()
    '        rcList.Add(New rcData) ' placeholder for zero...
    '        For i = 0 To classCount - 1
    '            Dim index = rcList.Count
    '            Dim r = ValidateRect(rects(i))
    '            Dim mask = IDMap(r)
    '            Dim rc = New rcData(mask, r, index) With {.index = rcList.Count}
    '            rc.ID = task.dReference.dst2.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
    '            rcList.Add(rc)
    '            dst2(rc.rect).SetTo(task.scalarColors(rc.ID), rc.mask)
    '        Next

    '        labels(2) = CStr(classCount) + " line segments were found with motion threshold of " +
    '                    CStr(task.motionThreshold) + " pixels changed in a grid rect."
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        EdgeLineRaw_Close(cPtr)
    '    End Sub
    'End Class





    'Public Class EdgeLine_Motion : Inherits TaskParent
    '    Dim edges As New Edge_Basics
    '    Public rcList As New List(Of rcData)
    '    Public classCount As Integer
    '    Public Sub New()
    '        If standalone Then task.gOptions.showMotionMask.Checked = True
    '        labels(1) = "CV_8U edges - input to PalleteBlackZero"
    '        dst2 = New Mat(dst2.Size, MatType.CV_32F, 0)
    '        desc = "Retain edges where there was no motion."
    '    End Sub
    '    Private Sub rcDataDraw(rc As rcData)
    '        Static nextList = New List(Of List(Of cv.Point))
    '        Dim n = rc.contour.Count - 1
    '        nextList.Clear()
    '        nextList.Add(rc.contour)
    '        Polylines(dst2(rc.rect), nextList, False, Scalar.All(rc.ID), task.lineWidth, task.lineType)
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Dim histogram As New Mat
    '        Dim histarray(0) As Single
    '        If task.motion.motionSort.Count = 0 Then Exit Sub ' no change!

    '        Dim newList As New List(Of rcData)({New rcData})
    '        dst2.SetTo(0)
    '        If edges.rcList.Count Then
    '            Dim ranges1 = New Rangef() {New Rangef(0, edges.rcList.Count)}
    '            CalcHist({dst2}, {0}, task.motion.motionMask, histogram, 1, {edges.rcList.Count}, ranges1)
    '            histogram.GetArray(Of Single)(histarray)

    '            For i = 1 To histarray.Length - 1
    '                If histarray(i) = 0 Then
    '                    Dim rc = edges.rcList(i)
    '                    rc.index = newList.Count
    '                    newList.Add(rc)

    '                    rcDataDraw(rc)
    '                End If
    '            Next
    '        End If
    '        Dim removed = edges.rcList.Count - newList.Count
    '        If removed < 0 Then removed = 0

    '        edges.Run(src)
    '        If edges.classCount = 0 Then Exit Sub

    '        Dim ranges2 = New Rangef() {New Rangef(0, edges.classCount)}
    '        CalcHist({edges.dst2}, {0}, task.motion.motionMask, histogram, 1, {edges.classCount}, ranges2)
    '        histogram.GetArray(Of Single)(histarray)

    '        Dim count As Integer
    '        For Each rc In edges.rcList
    '            If rc.index < histarray.Length Then
    '                If histarray(rc.index) > 0 And rc.contour.Count > 0 Then
    '                    count += 1
    '                    rc.index = newList.Count
    '                    newList.Add(rc)

    '                    rcDataDraw(rc)
    '                End If
    '            End If
    '        Next

    '        dst2.ConvertTo(dst1, MatType.CV_8U)
    '        dst3 = ApplyPal(dst1, 0)

    '        rcList = New List(Of rcData)(newList)
    '        classCount = rcList.Count

    '        labels(2) = CStr(edgeLine.classCount) + " lines found. " +
    '                    CStr(removed) + " removed and " + CStr(count) + " added " +
    '                    " to rcList after filtering for motion."
    '    End Sub
    'End Class






    'Public Class XR_EdgeLine_Simple : Inherits TaskParent
    '    Implements IDisposable
    '    Public classCount As Integer
    '    Public Sub New()
    '        cPtr = EdgeLineSimple_Open()
    '        desc = "Retain the existing edge/lines and add the edge/lines where motion occurred."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Dim input = If(src.Channels() = 1, src.Clone, task.gray)

    '        Dim cppData(input.Total - 1) As Byte
    '        input.GetArray(Of Byte)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = EdgeLineSimple_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), input.Rows, input.Cols, task.lineWidth * 2)
    '        handleSrc.Free()

    '        dst2 = Mat.FromPixelData(input.Rows, input.Cols, MatType.CV_8U, imagePtr).Clone
    '        Dim mm = GetMinMax(dst2)
    '        classCount = mm.maxVal

    '        Dim imageEdgeWidth = 2
    '        If dst2.Width >= 1280 Then imageEdgeWidth = 4
    '        Rectangle(dst2, New cv.Rect(0, 0, dst2.Width - 1, dst2.Height - 1), Scalar.All(255), imageEdgeWidth) ' prevent leaks at the image boundary...
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        EdgeLineSimple_Close(cPtr)
    '    End Sub
    'End Class









    Public Class XR_EdgeLine_SplitMean : Inherits TaskParent
        Dim binary As New Bin4Way_SplitMean
        Dim edges As New Edge_Basics
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "find the edges in a 4-way color split of the image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            binary.Run(src)

            dst2.SetTo(0)
            For i = 0 To binary.mats.mat.Length - 1
                edges.Run(binary.mats.mat(i))
                dst2 = dst2 Or edges.dst2
            Next
            edges.Run(src)
            dst3 = edges.dst2
        End Sub
    End Class





    'Public Class XR_EdgeLine_Segments : Inherits TaskParent
    '    Implements IDisposable
    '    Public segments As New List(Of List(Of cv.Point))
    '    Public Sub New()
    '        cPtr = EdgeLineRaw_Open()
    '        desc = "Get the segments from the EdgeDraw C++ algorithm - the list of points for each line in the output."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        If src.Channels() <> 1 Then src = task.gray

    '        Dim cppData(src.Total - 1) As Byte
    '        src.GetArray(Of Byte)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = EdgeLineRaw_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, task.lineWidth)
    '        handleSrc.Free()
    '        If imagePtr <> 0 Then dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_32S, imagePtr)

    '        Dim segCount = EdgeLineRaw_GetSegCount(cPtr)
    '        segments.Clear()
    '        For i = 0 To segCount - 1
    '            Dim len = EdgeLineRaw_NextLength(cPtr)
    '            Dim nextSeg(len - 1) As Integer
    '            Dim segPtr = EdgeLineRaw_NextSegment(cPtr)
    '            Marshal.Copy(segPtr, nextSeg, 0, nextSeg.Length)

    '            Dim segment As New List(Of cv.Point)
    '            For j = 0 To nextSeg.Length - 2 Step 2
    '                segment.Add(New cv.Point(nextSeg(j), nextSeg(j + 1)))
    '            Next
    '            segments.Add(segment)
    '        Next

    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        EdgeLineRaw_Close(cPtr)
    '    End Sub
    'End Class







    'Public Class XR_EdgeLine_SimpleMotion : Inherits TaskParent
    '    Implements IDisposable
    '    Public edgeList As New List(Of List(Of cv.Point))
    '    Public Sub New()
    '        cPtr = EdgeLine_Open()
    '        desc = "Native C++ version to find edges/lines using motion."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Dim input = If(src.Channels() = 1, src.Clone, task.gray.Clone)

    '        Dim cppData(input.Total - 1) As Byte
    '        input.GetArray(Of Byte)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)

    '        Dim maskData(task.motion.motionMask.Total - 1) As Byte
    '        task.motion.motionMask.GetArray(Of Byte)(maskData)
    '        Dim handleMask = GCHandle.Alloc(maskData, GCHandleType.Pinned)

    '        Dim imagePtr = EdgeLine_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), handleMask.AddrOfPinnedObject(), input.Rows, input.Cols,
    '                                        task.lineWidth)
    '        handleSrc.Free()
    '        handleMask.Free()

    '        dst2 = Mat.FromPixelData(input.Rows, input.Cols, MatType.CV_8U, imagePtr)
    '        If heartbeatX() Then
    '            labels(2) = "There were " + CStr(EdgeLine_GetEdgeLength(cPtr)) + " edge/lines found while " +
    '                                        CStr(EdgeLine_GetSegCount(cPtr)) + " edge/lines were found on the current image."
    '            labels(3) = "There were " + CStr(EdgeLine_UnchangedCount(cPtr)) + " edge/lines retained from the previous image."
    '        End If
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        EdgeLine_Close(cPtr)
    '    End Sub
    'End Class






    'Public Class XR_EdgeLine_BrickPoints : Inherits TaskParent
    '    Dim bPoint As New BrickPoint_Basics
    '    Public classCount As Integer
    '    Dim edges As New Edge_Basics
    '    Public Sub New()
    '        dst1 = New Mat(dst1.Size, MatType.CV_8U, 0)
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        labels(1) = "EdgeLine segments displayed one for each frame starting with the longest."
    '        desc = "Find lines using the rect points"
    '    End Sub
    '    Public Sub showSegment(dst As Mat)
    '        If task.quarterBeat Then
    '            Static debugSegment As Scalar = Scalar.All(0)
    '            debugSegment(0) += 1
    '            edges.Run(task.gray)
    '            If debugSegment(0) >= edges.classCount Then
    '                debugSegment(0) = 0
    '                dst.SetTo(0)
    '            End If
    '            If debugSegment(0) >= edges.classCount Then debugSegment = 0
    '            If debugSegment(0) Then
    '                InRange(edges.dst2, debugSegment, debugSegment, edges.dst1)
    '                edges.dst1.CopyTo(dst, edges.dst1)
    '            End If

    '            debugSegment(0) += 1
    '        End If
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        edges.Run(task.gray)
    '        bPoint.Run(src)
    '        labels(2) = bPoint.labels(2)

    '        dst2 = edges.dst2
    '        dst3 = ApplyPal(edges.dst2, 0)

    '        Dim segments(edges.classCount) As List(Of Point2f)
    '        Dim brickCount As Integer, segmentCount As Integer
    '        For Each pt In bPoint.ptList
    '            Dim val = edges.dst2.Get(Of Byte)(pt.Y, pt.X)
    '            If val > 0 And val < edges.classCount Then
    '                If segments(val) Is Nothing Then
    '                    segments(val) = New List(Of Point2f)
    '                    segmentCount += 1
    '                End If
    '                segments(val).Add(pt)
    '                brickCount += 1
    '            End If
    '        Next

    '        labels(3) = CStr(edgeline.classCount) + " segments were found and " + CStr(segmentCount) + " contained grid square points"
    '        labels(3) += " " + CStr(brickCount) + " bricks were part of a segment"

    '        classCount = 0
    '        For Each segment In segments
    '            If segment Is Nothing Then Continue For
    '            classCount += 1
    '            Dim p1 As cv.Point2f
    '            For Each p2 In segment
    '                Circle(dst3, p2, task.DotSize, task.highlight, -1, task.lineType)
    '                p1 = p2
    '            Next
    '        Next

    '        If standaloneTest() Then showSegment(dst1)
    '    End Sub
    'End Class





    'Public Class XR_EdgeLine_DepthSegments : Inherits TaskParent
    '    Public segments As New List(Of List(Of cv.Point))
    '    Dim edges As New Edge_Basics
    '    Public Sub New()
    '        labels(3) = "Highlighting the individual line segments one by one."
    '        desc = "Break up any edgeline segments that cross depth boundaries."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        edges.Run(task.gray)
    '        dst2 = edges.dst2

    '        segments.Clear()
    '        For Each rc In edges.rcList
    '            If rc.contour Is Nothing Then Continue For
    '            Dim nextSeg As New List(Of cv.Point)
    '            Dim lastDepth = -1
    '            For Each pt In rc.contour
    '                Dim depth = task.pcSplit(2).Get(Of Single)(pt.Y, pt.X)
    '                If lastDepth > 0 And Math.Abs(lastDepth - depth) > 1 Then
    '                    If nextSeg.Count > 0 Then
    '                        segments.Add(nextSeg)
    '                        nextSeg.Clear()
    '                    End If
    '                End If

    '                If depth > 0 Then nextSeg.Add(pt)
    '                lastDepth = depth
    '            Next
    '            If nextSeg.Count > 0 Then segments.Add(nextSeg)
    '        Next

    '        Threshold(dst2, dst3, 0, 255, ThresholdTypes.Binary)
    '        Dim r = New cv.Rect(0, 0, dst2.Width, dst2.Height)
    '        Rectangle(dst3, r, black, 4)
    '        If task.toggleOn Then
    '            SetTrueText("Segments without depth removed.", 3)
    '        Else
    '            dst3.SetTo(0, task.noDepthMask)
    '            SetTrueText("Segments with depth removed.", 3)
    '        End If
    '        labels(3) = "After using depth to isolate segments there are " + CStr(segments.Count) + " segments"
    '    End Sub
    'End Class




    Public Class EdgeLine_LeftRightMotion : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            labels(3) = "Right View: Note it is updated on every frame - it cannot use the motion mask."
            desc = "Build the left and right edge lines."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.leftView)
            dst2 = edges.dst2.Clone

            edges.Run(task.rightView)
            dst3 = edges.dst2.Clone
        End Sub
    End Class






    Public Class EdgeLine_Compare : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "The output of EdgeLine_basics after using task.edges.dst2 to zero out overlap."
            desc = "Compare EdgeLine with Edge_Basics - edgeline is cleaner with more straight lines."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.gray)
            Threshold(edges.dst2, dst2, 0, 255, ThresholdTypes.Binary)
            labels(2) = edges.labels(2)

            dst3 = task.edges.dst2
            labels(3) = task.edges.labels(2)

            dst1 = dst2.Clone
            dst1.SetTo(0, dst3)
        End Sub
    End Class




    'Public Class EdgeLine_KeyColorOnly : Inherits TaskParent
    '    Implements IDisposable
    '    Public keyList As New List(Of keyData)
    '    Public Sub New()
    '        cPtr = EdgeLineRaw_Open()
    '        labels(3) = "Palette version of dst2"
    '        desc = "Use EdgeLines to get a mask and rect for each region."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        If src.Channels <> 1 Then src = task.gray

    '        Dim cppData(src.Total - 1) As Byte
    '        src.GetArray(Of Byte)(cppData)
    '        Dim handlesrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = EdgeLineRaw_RunCPP(cPtr, handlesrc.AddrOfPinnedObject(), src.Rows, src.Cols, task.lineWidth)
    '        handlesrc.Free()
    '        Dim IDMap = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_32S, imagePtr)
    '        IDMap.ConvertTo(dst2, MatType.CV_8U)

    '        Dim imageEdgeWidth = If(dst2.Width >= 1280, 4, 2)

    '        ' prevent leaks at the image boundary...
    '        Rectangle(dst2, New cv.Rect(0, 0, dst2.Width - 1, dst2.Height - 1), Scalar.All(255), imageEdgeWidth)

    '        Dim rectPtr = EdgeLineRaw_Rects(cPtr)
    '        If rectPtr = IntPtr.Zero Then Exit Sub ' no rects

    '        Dim classCount = Math.Min(EdgeLineRaw_GetSegCount(cPtr), 255)
    '        If classCount = 0 Then Exit Sub ' nothing to work with....

    '        Dim rects(classCount - 1) As cv.Rect
    '        Dim rectData = Mat.FromPixelData(classCount, 1, MatType.CV_32SC4, rectPtr)
    '        rectData.GetArray(Of cv.Rect)(rects)

    '        dst3.SetTo(0)
    '        keyList.Clear()
    '        For i = 0 To classCount - 1
    '            Dim key As New keyData With {.rect = rects(i), .mask = IDMap(rects(i))}
    '            keyList.Add(key)
    '        Next

    '        labels(2) = CStr(classCount) + " line segments were found with motion threshold of " +
    '                        CStr(task.motionThreshold) + " pixels changed in a grid rect."
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        EdgeLineRaw_Close(cPtr)
    '    End Sub
    'End Class

End Namespace