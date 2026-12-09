Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Neighbor_Basics : Inherits TaskParent
        Public rc As rcData
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(3) = "rcData details are for the selected cell only."
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Limit the definition of neighbor to cells that actually touch."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone Then
                dst2 = task.redC.dst2
                labels(2) = task.redC.labels(2)
                strOut = RedC_Basics.indexClick(task.redC.rcList, task.redC.indexMap)
                SetTrueText(strOut, 3)
                rc = task.rcD
            End If
            If rc Is Nothing Then Exit Sub

            Dim histogram As New Mat
            Dim bins = task.redC.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)} ' range excludes boundaries values.
            dst1(rc.rect).SetTo(0)
            DrawTour(dst1(rc.rect), rc.contour, white, task.lineWidth * 2)

            CalcHist({task.redC.indexMap(rc.rect)}, {0}, dst1(rc.rect), histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            For i = 1 To bins - 1
                If histArray(i) > 0 Then rc.nabeList.Add(i + 1)
            Next

            If standaloneTest() Then
                dst1.SetTo(0)
                For Each index In rc.nabeList
                    Dim rcNext = task.redC.rcList(index)
                    dst1(rcNext.rect).SetTo(255, rcNext.mask)
                Next

                dst3.SetTo(0)
                dst2.CopyTo(dst3, dst1)
                Rectangle(dst2, rc.rect, task.highlight, task.lineWidth)
                Rectangle(dst3, rc.rect, task.highlight, task.lineWidth)
                SetTrueText(task.redC.strOut, 3)
            End If
        End Sub
    End Class




    Public Class Neighbor_Color : Inherits TaskParent
        Dim options As New Options_Dilate
        Dim dilate As New Dilate_Color
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(3) = "rcData details are for the selected cell only."
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Limit the definition of neighbor to cells that actually touch."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)
            strOut = RedC_Basics.indexClick(task.redC.rcList, task.redC.indexMap)
            SetTrueText(strOut, 3)

            If task.rcD Is Nothing Then Exit Sub

            Dim rc = task.rcD
            Dim histogram As New Mat
            Dim bins = task.redC.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)} ' range excludes boundaries values.
            Dim rectPlus As cv.Rect = RedC_Basics.getRectPlus(rc)
            dilate.Run(rc.mask)

            CalcHist({task.redC.indexMap(rc.rect)}, {0}, dilate.dst1(rc.rect), histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            dst1.SetTo(0)
            For i = 1 To bins - 1
                If histArray(i) > 0 Then
                    Dim rcNext = task.redC.rcList(i + 1)
                    dst1(rcNext.rect).SetTo(255, rcNext.mask)
                End If
            Next

            If standaloneTest() Then
                dst3.SetTo(0)
                dst2.CopyTo(dst3, dst1)
                Rectangle(dst2, rc.rect, task.highlight, task.lineWidth)
                Rectangle(dst3, rc.rect, task.highlight, task.lineWidth)
                SetTrueText(task.redC.strOut, 3)
            End If
        End Sub
    End Class




    Public Class XR_Neighbor_BasicsRect : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(3) = "rcData details are for the selected cell only."
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find all the neighbors in color with CalcHist"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)
            strOut = RedC_Basics.indexClick(task.redC.rcList, task.redC.indexMap)
            SetTrueText(strOut, 3)

            If task.rcD Is Nothing Then Exit Sub

            Dim rc = task.rcD
            Dim histogram As New Mat
            Dim bins = task.redC.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)}
            Dim rectPlus As cv.Rect = RedC_Basics.getRectPlus(rc)
            CalcHist({task.redC.indexMap(rectPlus)}, {0}, emptyMat, histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            dst1.SetTo(0)

            Dim tmp As New cv.Mat
            InRange(task.redC.indexMap(rectPlus), 1, 1, tmp)
            If CountNonZero(tmp) Then
                Dim rcTest = task.redC.rcList(1)
                dst1(rcTest.rect).SetTo(255, rcTest.mask)
            End If

            For i = 1 To bins - 1
                If histArray(i) > 0 AndAlso i < task.redC.rcList.Count - 1 Then
                    Dim rcNext = task.redC.rcList(i + 1)
                    dst1(rcNext.rect).SetTo(255, rcNext.mask)
                End If
            Next

            If standaloneTest() Then
                dst3.SetTo(0)
                dst2.CopyTo(dst3, dst1)
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
                Rectangle(dst3, rectPlus, task.highlight, task.lineWidth)
                SetTrueText(task.redC.strOut, 3)
            End If
        End Sub
    End Class




    Public Class XR_Neighbor_Depth1 : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redCloud Is Nothing Then task.redCloud = New RedCloud_Basics
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find all the neighbors in depth with CalcHist"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.redCloud.dst2
            labels(2) = task.redCloud.labels(2)

            If task.rcD Is Nothing Then
                dst3.SetTo(0)
                SetTrueText("No neighbors found", 3)
                Exit Sub
            End If

            Dim rc = task.rcD
            Dim histogram As New Mat
            Dim bins = task.redCloud.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)}
            Dim rectPlus As cv.Rect = XR_Neighbor_DepthRect.getRectPlus(rc)
            CalcHist({task.redCloud.indexMap(rectPlus)}, {0}, emptyMat, histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            dst1.SetTo(0)

            Dim tmp As New cv.Mat
            InRange(task.redCloud.indexMap(rectPlus), 1, 1, tmp)
            If CountNonZero(tmp) Then
                Dim rcTest = task.redCloud.rcList(1)
                dst1(rcTest.rect).SetTo(255, rcTest.mask)
            End If

            For i = 1 To bins - 1
                If histArray(i) > 0 AndAlso i < task.redCloud.rcList.Count - 1 Then
                    Dim rcNext = task.redCloud.rcList(i + 1)
                    dst1(rcNext.rect).SetTo(rcNext.Index, rcNext.mask)
                End If
            Next

            If standaloneTest() Then
                dst3.SetTo(0)
                dst2.CopyTo(dst3, dst1)
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
                Rectangle(dst3, rectPlus, task.highlight, task.lineWidth)
                SetTrueText(task.redCloud.strOut, 3)
            End If
        End Sub
    End Class




    Public Class XR_Neighbor_Depth : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redCloud Is Nothing Then task.redCloud = New RedCloud_Basics
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find all the neighbors in depth with CalcHist"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.redCloud.dst2
            labels(2) = task.redCloud.labels(2)

            If task.rcD Is Nothing Then Exit Sub

            Dim rc = task.rcD
            Dim histogram As New Mat
            Dim bins = task.redCloud.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)}
            Dim rectPlus As cv.Rect = XR_Neighbor_DepthRect.getRectPlus(rc)
            CalcHist({task.redCloud.indexMap(rectPlus)}, {0}, emptyMat, histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            dst1.SetTo(0)

            For i = 1 To bins - 1
                If histArray(i) > 0 AndAlso i < task.redCloud.rcList.Count - 1 Then
                    Dim rcNext = task.redCloud.rcList(i + 1)
                    dst1(rcNext.rect).SetTo(rcNext.Index, rcNext.mask)
                End If
            Next

            If standaloneTest() Then
                dst3.SetTo(0)
                dst2.CopyTo(dst3, dst1)
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
                Rectangle(dst3, rectPlus, task.highlight, task.lineWidth)
                SetTrueText(task.redCloud.strOut, 3)
            End If
        End Sub
    End Class





    Public Class XR_Neighbor_Basics : Inherits TaskParent
        Public nabes As New List(Of Integer)
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Find all the neighbors with CalcHist and the neighborMask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            If task.rcD IsNot Nothing Then
                Dim rc = task.rcD
                Dim histogram As New Mat
                Dim bins = task.redC.rcList.Count
                Dim ranges = {New Rangef(0, bins + 1)}
                CalcHist({task.redC.IDMap(rc.rect)}, {0}, emptyMat, histogram, 1, {bins}, ranges)

                Dim histArray(bins) As Single
                histogram.GetArray(Of Single)(histArray)
                nabes.Clear()

                For i = 1 To bins - 1
                    If histArray(i) > 0 Then nabes.Add(i)
                Next

                strOut = ""
                For Each index In nabes
                    strOut += "cell " + CStr(index) + " is a neighbor" + vbCrLf
                Next
                SetTrueText(strOut, 3)
            End If
        End Sub
    End Class




    Public Class XR_Neighbor_DepthRect : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redCloud Is Nothing Then task.redCloud = New RedCloud_Basics
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find all the neighbors in depth rect intersection"
        End Sub
        Public Shared Function getRectPlus(rc As rcData) As cv.Rect
            Return ValidateRect(New cv.Rect(rc.rect.X - 2, rc.rect.Y - 2, rc.rect.Width + 4, rc.rect.Height + 4))
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.redCloud.dst2
            labels(2) = task.redCloud.labels(2)

            If task.rcD Is Nothing Then
                dst3.SetTo(0)
                SetTrueText("No neighbors found", 3)
                Exit Sub
            End If

            Dim rcList = New List(Of rcData)(task.redCloud.rcList)
            Static rectPlus As cv.Rect = XR_Neighbor_DepthRect.getRectPlus(task.rcD)
            If task.heartBeat Then rectPlus = XR_Neighbor_DepthRect.getRectPlus(task.rcD)

            dst1.SetTo(0)
            For Each rc In rcList
                If rc.rect.IntersectsWith(rectPlus) Then dst1(rc.rect).SetTo(255, rc.mask)
            Next

            If standaloneTest() Then
                dst3.SetTo(0)
                dst2.CopyTo(dst3, dst1)
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
                Rectangle(dst3, rectPlus, task.highlight, task.lineWidth)
                SetTrueText(task.redCloud.strOut, 3)
            End If
        End Sub
    End Class




    Public Class Neighbor_UpdateAll : Inherits TaskParent
        Dim neighbor As New Neighbor_Basics
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            labels(3) = "Click on any cell in the lower left to see their neighbors in the lower right."
            desc = "Update the list of neighbors in rcData"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            For Each rc In task.redC.rcList
                neighbor.rc = rc
                neighbor.Run(emptyMat)
            Next

            If standalone And task.rcD IsNot Nothing Then
                If heartbeatLTX() Then dst1.SetTo(0)
                For Each index In task.rcD.nabeList
                    Dim rcNext = task.redC.rcList(index)
                    dst1(rcNext.rect).SetTo(rcNext.ID, rcNext.mask)
                Next
                dst3 = ApplyPal(dst1)
            End If
        End Sub
    End Class
End Namespace