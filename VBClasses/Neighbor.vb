Imports System.Windows.Documents
Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Neighbor_Basics : Inherits TaskParent
        Dim options As New Options_Dilate
        Dim dilate As New Dilate_MaskDepth
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedCloud_Basics
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find all the neighbors in depth with CalcHist"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            If task.rcD Is Nothing Then Exit Sub
            dst1.SetTo(0)
            dilate.Run(emptyMat) ' task.rcd is the input...

            Dim rc = task.rcD
            Dim histogram As New Mat
            Dim bins = task.redC.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)}
            Dim rectPlus As cv.Rect = RedCloud_Basics.getRectPlus(rc)
            CalcHist({task.redC.rcIndex(rectPlus)}, {0}, dilate.dst1(rectPlus), histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            Debug.WriteLine("-----------------")
            For i = 1 To bins - 1
                If histArray(i) > 0 AndAlso i < task.redC.rcList.Count - 1 Then
                    Dim rcNext = task.redC.rcList(i + 1)
                    dst1(rcNext.rect).SetTo(rcNext.index, rcNext.mask)
                    Debug.WriteLine(CStr(rcNext.index) + " and " + CStr(rc.ID))
                End If
            Next

            If standaloneTest() Then
                dst3 = ApplyPal(dst1, 0)
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
                Rectangle(dst3, rectPlus, task.highlight, task.lineWidth)
                SetTrueText(task.redC.strOut, 3)
            End If
        End Sub
    End Class




    Public Class Neighbor_Color : Inherits TaskParent
        Dim options As New Options_Dilate
        Dim dilate As New Dilate_MaskColor
        Public Sub New()
            If task.redColor Is Nothing Then task.redColor = New RedColor_Basics
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Find all the neighbors in color with CalcHist"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.redColor.dst2
            labels(2) = task.redColor.labels(2)
            strOut = RedColor_Basics.indexClick(task.redColor.rcList, task.redColor.rcIndex)
            SetTrueText(strOut, 3)

            If task.rcD Is Nothing Then Exit Sub
            dst1.SetTo(0)
            dilate.Run(emptyMat) ' task.rcd is the input...

            Dim rc = task.rcD
            Dim histogram As New Mat
            Dim bins = task.redColor.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)}
            Dim rectPlus As cv.Rect = RedColor_Basics.getRectPlus(rc)
            CalcHist({task.redColor.rcIndex(rectPlus)}, {0}, dilate.dst1(rectPlus), histogram, 1, {bins}, ranges)

            Dim histArray(bins) As Single
            histogram.GetArray(Of Single)(histArray)
            For i = 1 To bins - 1
                If histArray(i) > 0 AndAlso i < task.redColor.rcList.Count - 1 Then
                    Dim rcNext = task.redColor.rcList(i + 1)
                    dst1(rcNext.rect).SetTo(rcNext.index, rcNext.mask)
                End If
            Next

            If standaloneTest() Then
                dst3 = ApplyPal(dst1, 0)
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
                Rectangle(dst3, rectPlus, task.highlight, task.lineWidth)
                SetTrueText(task.redColor.strOut, 3)
            End If
        End Sub
    End Class



    Public Class Neighbor_BasicsOld : Inherits TaskParent
        Public nabes As New List(Of Integer)
        Public Sub New()
            If task.redColor Is Nothing Then task.redColor = New RedColor_Basics
            desc = "Find all the neighbors with CalcHist and the neighborMask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redColor.dst2
            labels(2) = task.redColor.labels(2)

            If task.rcD IsNot Nothing Then
                Dim rc = task.rcD
                Dim histogram As New Mat
                Dim bins = task.redColor.rcList.Count
                Dim ranges = {New Rangef(0, bins + 1)}
                CalcHist({task.redColor.rcMap(rc.rect)}, {0}, New cv.Mat, histogram, 1, {bins}, ranges)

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
End Namespace