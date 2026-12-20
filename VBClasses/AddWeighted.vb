Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class AddWeighted_Accumulate : Inherits TaskParent
        Public options As New Options_AddWeighted
        Public Sub New()
            dst1 = New Mat(dst2.Size, MatType.CV_32F, 0)
            labels(3) = "Current task.gray image"
            desc = "Update a running average of the image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If src.Channels <> 1 Then src = task.gray
            If src.Type <> MatType.CV_32F Then src.ConvertTo(dst3, MatType.CV_32F) Else dst3 = src
            AccumulateWeighted(dst3, dst1, options.accumWeighted, New Mat)
            dst1.ConvertTo(dst2, MatType.CV_8U)
            labels(2) = "Accumulated gray scale image"
        End Sub
    End Class






    Public Class AddWeighted_Basics : Inherits TaskParent
        Public src2 As Mat  ' user normally provides src2! 
        Public options As New Options_AddWeighted
        Public weight As Double
        Public Sub New()
            desc = "Add 2 images with specified weights."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If standalone Then src2 = task.depthRGB
            If src2.Type <> src.Type Then
                If src.Type <> MatType.CV_8UC3 Or src2.Type <> MatType.CV_8UC3 Then
                    If src.Type = MatType.CV_32FC1 Then src = Mat_Convert.Mat_32f_To_8UC3(src)
                    If src2.Type = MatType.CV_32FC1 Then src2 = Mat_Convert.Mat_32f_To_8UC3(src2)
                    If src.Type <> MatType.CV_8UC3 Then CvtColor(src, src, ColorConversionCodes.GRAY2BGR)
                    If src2.Type <> MatType.CV_8UC3 Then CvtColor(src2, src2, ColorConversionCodes.GRAY2BGR)
                End If
            End If

            weight = options.addWeighted
            AddWeighted(src, weight, src2, 1.0 - weight, 0, dst2)
            labels(2) = $"Depth %: {100 - weight * 100} BGR %: {CInt(weight * 100)}"
        End Sub
    End Class




    Public Class AddWeighted_LastPlus : Inherits TaskParent
        Dim lastGray As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public Sub New()
            desc = "Add the current task.gray image to the last task.gray image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Add(task.gray, lastGray, dst2)
            lastGray = task.gray.Clone
            labels(2) = "Current + last task.gray"
        End Sub
    End Class





    Public Class XR_AddWeighted_DepthAccumulate : Inherits TaskParent
        ReadOnly options As New Options_AddWeighted
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_32F, 0)
            desc = "Update a running average of the image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            AccumulateWeighted(task.pcSplit(2) * 1000, dst2, CDbl(options.accumWeighted), New Mat)
        End Sub
    End Class









    Public Class XR_AddWeighted_InfraRed : Inherits TaskParent
        Public Sub New()
            desc = "Align the depth data with the left or right view.  Oak-D is aligned with the right image.  Some cameras are not close to aligned."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.toggleOn Then
                dst1 = task.leftView
                labels(2) = "Left view combined with depthRGB"
            Else
                dst1 = task.rightView
                labels(2) = "Right view combined with depthRGB"
            End If

            dst2 = ShowAddweighted(dst1, task.depthRGB, labels(3))
        End Sub
    End Class







    Public Class XR_AddWeighted_Edges : Inherits TaskParent
        Public Sub New()
            desc = "Add in the edges separating light and dark to the color image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.edges.dst2
            labels(2) = task.edges.labels(2)

            Dim _cvtEdges As New Mat
            CvtColor(task.edges.dst2, _cvtEdges, ColorConversionCodes.GRAY2BGR)
            dst3 = ShowAddweighted(_cvtEdges, src, labels(3))
        End Sub
    End Class







    Public Class XR_AddWeighted_LeftRight : Inherits TaskParent
        Public Sub New()
            desc = "Use AddWeighted to add the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = ShowAddweighted(task.rightView, task.leftView, labels(2))
        End Sub
    End Class
End Namespace