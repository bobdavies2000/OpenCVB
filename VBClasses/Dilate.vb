Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Dilate_Basics : Inherits TaskParent
        Public options As New Options_Dilate
        Public Sub New()
            desc = "Dilate the image provided."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If options.noshape Or options.iterations = 0 Then dst2 = src Else Dilate(src, dst2, options.element, Nothing, options.iterations)

            If standaloneTest() Then
                Dilate(task.depthRGB, dst3, options.element, Nothing, options.iterations)
                labels(3) = "Dilated Depth " + CStr(options.iterations) + " times"
            End If
            labels(2) = "Dilated BGR " + CStr(options.iterations) + " times"
        End Sub
    End Class








    Public Class XR_Dilate_OpenClose : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            desc = "Erode and dilate with MorphologyEx on the BGR and Depth image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim openClose = If(options.iterations > 0, MorphTypes.Open, MorphTypes.Close)
            MorphologyEx(task.depthRGB, dst3, openClose, options.element)
            MorphologyEx(src, dst2, openClose, options.element)
        End Sub
    End Class









    Public Class XR_Dilate_Erode : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            desc = "Erode and dilate with MorphologyEx on the input image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            MorphologyEx(src, dst2, MorphTypes.Open, options.element)
            MorphologyEx(dst2, dst2, MorphTypes.Close, options.element)
        End Sub
    End Class





    Public Class Dilate_MaskDepth : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedCloud_Basics
            dst1 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Dilate a mask to capture the surrounding pixels."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If task.rcD Is Nothing Then Exit Sub
            Dim rc = task.rcD
            Dim rectPlus = ValidateRect(New cv.Rect(rc.rect.X - 1, rc.rect.Y - 1, rc.rect.Width + 2, rc.rect.Height + 2))
            If rectPlus.Width = 0 Then Exit Sub

            dst1(rectPlus).SetTo(0)
            dst1(rc.rect).SetTo(255, rc.mask)
            Cv2.Dilate(dst1(rectPlus), dst1(rectPlus), options.element)
            dst1(rc.rect).SetTo(0, rc.mask)

            If standaloneTest() Then
                dst2 = task.redC.dst2
                labels(2) = task.redC.labels(2)

                dst3.SetTo(0)
                dst3.SetTo(white, dst1)
            End If
        End Sub
    End Class





    Public Class Dilate_MaskColor : Inherits TaskParent
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redColor Is Nothing Then task.redColor = New RedColor_Basics
            dst1 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Dilate a mask to capture the surrounding pixels."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If task.rcD Is Nothing Then Exit Sub
            Dim rc = task.rcD
            Dim rectPlus = ValidateRect(New cv.Rect(rc.rect.X - 1, rc.rect.Y - 1, rc.rect.Width + 2, rc.rect.Height + 2))
            If rectPlus.Width = 0 Then Exit Sub

            dst1(rectPlus).SetTo(0)
            dst1(rc.rect).SetTo(255, rc.mask)
            Cv2.Dilate(dst1(rectPlus), dst1(rectPlus), options.element)
            dst1(rc.rect).SetTo(0, rc.mask)

            If standaloneTest() Then
                dst2 = task.redColor.dst2
                labels(2) = task.redColor.labels(2)

                dst3.SetTo(0)
                dst3(rc.rect).SetTo(white, dst1(rc.rect))
                Rectangle(dst2, rectPlus, task.highlight, task.lineWidth)
            End If
        End Sub
    End Class
End Namespace