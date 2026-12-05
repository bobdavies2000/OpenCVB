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

            If task.rcD IsNot Nothing Then
                dst1.SetTo(0)
                dilate.Run(emptyMat) ' task.rcd is the input...

                Dim rc = task.rcD
                Dim histogram As New Mat
                Dim bins = task.redC.rcList.Count
                Dim ranges = {New Rangef(0, bins + 1)}
                Dim rectPlus = ValidateRect(New cv.Rect(rc.rect.X - 1, rc.rect.Y - 1, rc.rect.Width + 2, rc.rect.Height + 2))
                CalcHist({task.redC.rcMap(rectPlus)}, {0}, dilate.dst1(rectPlus), histogram, 1, {bins}, ranges)

                Dim histArray(bins) As Single
                histogram.GetArray(Of Single)(histArray)
                dst1(rc.rect).SetTo(rc.ID, rc.mask)
                For i = 1 To bins - 1
                    If histArray(i) > 0 Then
                        Dim rcNext = task.redC.rcList(i)
                        dst1(rcNext.rect).SetTo(rcNext.ID, rcNext.mask)
                    End If
                Next
            End If

            If standaloneTest() Then
                dst2 = task.redC.dst2
                labels(2) = task.redC.labels(2)
                dst3 = ApplyPal(dst1, 0)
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

            If task.rcD IsNot Nothing Then
                dst1.SetTo(0)
                dilate.Run(emptyMat) ' task.rcd is the input...

                Dim rc = task.rcD
                Dim histogram As New Mat
                Dim bins = task.redColor.rcList.Count
                Dim ranges = {New Rangef(0, bins + 1)}
                Dim rectPlus = ValidateRect(New cv.Rect(rc.rect.X - 1, rc.rect.Y - 1, rc.rect.Width + 2, rc.rect.Height + 2))
                CalcHist({task.redColor.rcMap(rectPlus)}, {0}, dilate.dst1(rectPlus), histogram, 1, {bins}, ranges)

                Dim histArray(bins) As Single
                histogram.GetArray(Of Single)(histArray)
                dst1(rc.rect).SetTo(rc.ID, rc.mask)
                For i = 1 To bins - 1
                    If histArray(i) > 0 Then
                        Dim rcNext = task.redColor.rcList(i)
                        dst1(rcNext.rect).SetTo(rcNext.ID, rcNext.mask)
                    End If
                Next
            End If

            If standaloneTest() Then
                Dim clickText = RedColor_Basics.indexClick(task.redColor.rcList, task.redColor.rcIndex)
                SetTrueText(clickText, 3)

                dst2 = task.redColor.dst2
                labels(2) = task.redColor.labels(2)
                dst3 = ApplyPal(dst1, 0)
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