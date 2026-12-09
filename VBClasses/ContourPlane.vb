Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    'Public Class XR_ContourPlane_Basics : Inherits TaskParent
    '    Dim contours As New XR_Contour_Finder
    '    Public Sub New()
    '        dst1 = New Mat(dst1.Size, MatType.CV_32F, 0)
    '        desc = "Construct a simple plane at the average depth for each of the top contours"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        contours.Run(src)
    '        dst2 = contours.dst2
    '        labels(2) = contours.labels(2)

    '        dst1.SetTo(0)
    '        For Each contour In contours.rcList
    '            Dim depth = Mean(task.pcSplit(2)(contour.rect), contour.mask)
    '            dst1(contour.rect).SetTo(depth, contour.mask)
    '        Next

    '        Merge({task.pcSplit(0), task.pcSplit(1), dst1}, dst3)
    '    End Sub
    'End Class






    'Public Class XR_ContourPlane_MaxDist : Inherits TaskParent
    '    Dim contours As New XR_Contour_Finder
    '    Public Sub New()
    '        desc = "Show the maxDist value in color (yellow) and in depth (blue)"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        contours.Run(src)
    '        dst2 = contours.dst2
    '        For Each contour In contours.rcList
    '            Dim maxDist = Distance_Basics.GetMaxDistDepth(contour.mask, contour.rect)
    '            Circle(dst2, maxDist, task.DotSize, task.highlight, -1, task.lineType)
    '            maxDist = Distance_Basics.GetMaxDist(contour.mask, contour.rect)
    '            Circle(dst2, maxDist, task.DotSize, blue, -1, task.lineType)
    '        Next
    '    End Sub
    'End Class






    'Public Class XR_ContourPlane_RectX : Inherits TaskParent
    '    Dim contours As New XR_Contour_Finder
    '    Public Sub New()
    '        desc = "Assume the plane in a contour in X"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        contours.Run(src)
    '        dst2 = contours.dst2
    '        labels(2) = contours.labels(2)
    '        For Each contour In contours.rcList
    '            Dim maxDist = Distance_Basics.GetMaxDistDepth(contour.mask, contour.rect)

    '            Dim rleft = contour.rect, rRight = contour.rect
    '            rleft.Width = maxDist.X - contour.rect.X
    '            rRight.X = rleft.X + rleft.Width
    '            rRight.Width = contour.rect.Width - rleft.Width

    '            Dim index = contours.rcList.IndexOf(contour)
    '            If index = 1 Then
    '                dst3 = src
    '                If task.toggleOn Then
    '                    rleft = ValidateRect(rleft)
    '                    Rectangle(dst2, rleft, task.highlight, task.lineWidth)
    '                    Dim maskLeft = contour.mask(New cv.Rect(0, 0, rleft.Width, rleft.Height))
    '                    maskLeft = maskLeft And task.depthmask(rleft)
    '                    dst3(rleft).SetTo(white, maskLeft)
    '                    Dim depth = Mean(task.pcSplit(2)(rleft), maskLeft)
    '                    labels(3) = "Showing the left rectangle of the largest contour with depth = " + depth(0).ToString(fmt3)
    '                Else
    '                    Rectangle(dst2, rRight, task.highlight, task.lineWidth)
    '                    Dim maskRight = contour.mask(New cv.Rect(maxDist.X - contour.rect.X, 0, rRight.Width, rRight.Height))
    '                    maskRight = maskRight And task.depthmask(rRight)
    '                    dst3(rRight).SetTo(white, maskRight)
    '                    Dim depth = Mean(task.pcSplit(2)(rRight), maskRight)
    '                    labels(3) = "Showing the right rectangle of the largest contour with depth = " + depth(0).ToString(fmt3)
    '                End If
    '                Circle(dst2, maxDist, task.DotSize, task.highlight, -1, task.lineType)
    '            End If
    '        Next
    '    End Sub
    'End Class






    Public Class XR_ContourPlane_X : Inherits TaskParent
        Dim contours As New Contour_Finder
        Public Sub New()
            desc = "Assume the plane in a contour in X"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            dst2 = contours.dst2
            For Each rc In contours.rcList
                Dim maxDist = Distance_Basics.GetMaxDistDepth(rc.mask, rc.rect)

                Dim rleft = rc.rect, rRight = rc.rect
                rleft.Width = maxDist.X - rc.rect.X
                rRight.X = rleft.X + rleft.Width
                rRight.Width = rc.rect.Width - rleft.Width
            Next
        End Sub
    End Class
End Namespace