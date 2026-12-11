Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Filter_Basics : Inherits TaskParent
        Public filterList As String() = {"Original", "PhotoShop_HSV",
                                         "PhotoShop_SharpenDetail"}
        Dim filters(filterList.Count - 1) As Object
        Public grayFilter As New Filter_Basics_Gray
        Public Sub New()
            desc = "Filter the input for algorithm or set the defaults."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim filterIndex As Integer
            For Each cb In task.fOptions.colorCheckbox
                If cb.Checked Then
                    Select Case cb.Text
                        Case "Original"
                            dst2 = task.color.Clone
                        'Case "PhotoShop_WhiteBalance"
                        '    If filters(cb.Tag) Is Nothing Then filters(cb.Tag) = New PhotoShop_WhiteBalance
                        Case "PhotoShop_SharpenDetail"
                            If filters(cb.Tag) Is Nothing Then filters(cb.Tag) = New PhotoShop_SharpenDetail
                        Case "PhotoShop_HSV"
                            If filters(cb.Tag) Is Nothing Then filters(cb.Tag) = New PhotoShop_HSV
                    End Select
                    filterIndex = cb.Tag
                End If
            Next

            labels(2) = "Color input to all algorithms - " + task.fOptions.colorCheckbox(filterIndex).Text
            If filterIndex > 0 Then
                filters(filterIndex).run(dst2)
                dst2 = filters(filterIndex).dst2
            End If

            Dim _grayFilter_cvt As New Mat
            CvtColor(dst2, _grayFilter_cvt, ColorConversionCodes.BGR2GRAY)
            grayFilter.Run(_grayFilter_cvt)
            labels(3) = grayFilter.labels(2)
            dst3 = grayFilter.dst2

            task.color = dst2
        End Sub
    End Class





    Public Class Filter_Basics_Gray : Inherits TaskParent
        Public filterIndex As Integer = -1
        Public filterList As String() = {"Original", "Blur_Basics", "Dilate_Basics",
                                         "Erode_Basics", "Filter_Equalize",
                                         "Filter_Laplacian", "Intensity_Basics",
                                         "MeanSubtraction_Gray", "PhotoShop_Gamma"}
        Dim filters(filterList.Count - 1) As Object
        Public Sub New()
            desc = "Demo the RGB Filters selected in 'fOptions'.  If none selected, just the input is displayed."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = src
            If filterIndex < 0 Then
                For Each cb In task.fOptions.grayCheckbox
                    If cb.Checked Then
                        Select Case cb.Text
                            Case "Original"
                            Case "Blur_Basics"
                                filters(cb.Tag) = New Blur_Basics
                            Case "Dilate_Basics"
                                filters(cb.Tag) = New Dilate_Basics
                            Case "Erode_Basics"
                                filters(cb.Tag) = New Erode_Basics
                            Case "Filter_Equalize"
                                filters(cb.Tag) = New Filter_Equalize
                            Case "Filter_Laplacian"
                                filters(cb.Tag) = New Filter_Laplacian
                            Case "Intensity_Basics"
                                filters(cb.Tag) = New Intensity_Basics
                            Case "MeanSubtraction_Gray"
                                filters(cb.Tag) = New MeanSubtraction_Gray
                            Case "PhotoShop_Gamma"
                                filters(cb.Tag) = New PhotoShop_Gamma
                        End Select
                        filterIndex = cb.Tag
                        Exit For
                    End If
                Next
            End If

            labels(2) = "Grayscale input to all algorithms - " + task.fOptions.grayCheckbox(filterIndex).Text
            If filterIndex > 0 Then
                filters(filterIndex).Run(dst2)
                dst2 = filters(filterIndex).dst2
                If dst2.Channels <> 1 Then CvtColor(dst2, dst2, cv.ColorConversionCodes.BGR2GRAY)
            Else
                dst2 = src
            End If
        End Sub
    End Class





    ' https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/laplace_operator/laplace_operator.html
    Public Class Filter_Laplacian : Inherits TaskParent
        Public Sub New()
            labels(2) = "Sharpened image using Filter2D output"
            labels(3) = "Output of Filter2D (approximated Laplacian)"
            desc = "Use a filter to approximate the Laplacian derivative."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim imgLaplacian As New Mat
            Filter2D(src, imgLaplacian, MatType.CV_32F, Mat.FromPixelData(3, 3, MatType.CV_32FC1, New Single() {1, 1, 1, 1, -8, 1, 1, 1, 1}))
            src.ConvertTo(dst1, MatType.CV_32F)
            dst0 = (dst1 - imgLaplacian).ToMat
            dst0.ConvertTo(dst2, src.Type)
            imgLaplacian.ConvertTo(dst3, src.Type)
        End Sub
    End Class







    Public Class XR_Filter_NormalizedKernel : Inherits TaskParent
        Dim options As New Options_FilterNorm
        Public Sub New()
            desc = "Create a normalized kernel and use it."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim sum As Double
            For i = 0 To options.kernel.Width - 1
                sum += Math.Abs(options.kernel.Get(Of Single)(0, i))
            Next
            labels(2) = "kernel sum = " + sum.ToString(fmt3)

            Dim dst32f As New Mat
            Filter2D(src, dst32f, MatType.CV_32FC1, options.kernel, anchor:=New cv.Point(0, 0))
            dst32f.ConvertTo(dst2, MatType.CV_8UC3)
        End Sub
    End Class






    ' https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/filter_2d/filter_2d.html
    Public Class XR_Filter_Normalized2D : Inherits TaskParent
        Dim options As New Options_Filter
        Public Sub New()
            desc = "Create and apply a normalized kernel."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim kernelSize As Integer = If(standaloneTest(), (task.frameCount Mod 20) + 1, options.kernelSize)
            Dim kernel = New Mat(kernelSize, kernelSize, MatType.CV_32F).SetTo(1 / (kernelSize * kernelSize))
            Filter2D(src, dst2, -1, kernel)
            labels(2) = "Normalized KernelSize = " + CStr(kernelSize)
        End Sub
    End Class








    'https://www.cc.gatech.edu/classes/AY2015/cs4475_summer/documents/smoothing_separable.py
    Public Class XR_Filter_SepFilter2D : Inherits TaskParent
        Dim options As New Options_SepFilter2D
        Public Sub New()
            labels(2) = "Gaussian Blur result"
            desc = "Apply kernel X then kernel Y with OpenCV's SepFilter2D and compare to Gaussian blur"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim kernel = GetGaussianKernel(options.xDim, options.sigma)
            GaussianBlur(src, dst2, New Size(options.xDim, options.yDim), options.sigma)
            SepFilter2D(src, dst3, MatType.CV_8UC3, kernel, kernel)
            If options.diffCheck Then
                Dim graySep As New Mat
                CvtColor(dst3, graySep, ColorConversionCodes.BGR2GRAY)
                Dim grayGauss As New Mat
                CvtColor(dst2, grayGauss, ColorConversionCodes.BGR2GRAY)
                Threshold((graySep - grayGauss).ToMat, dst3, 0, 255, ThresholdTypes.Binary)
                labels(3) = "Gaussian - SepFilter2D " + CStr(CountNonZero(dst3)) + " pixels different."
            Else
                labels(3) = "SepFilter2D Result"
            End If
        End Sub
    End Class






    ' https://datamahadev.com/filters-in-image-processing-using-opencv/
    Public Class XR_Filter_Minimum : Inherits TaskParent
        Dim options As New Options_Filter
        Public Sub New()
            desc = "Implement the Minimum Filter - use minimum value in kernel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim kernelSize As Integer = If(standaloneTest(), (task.frameCount Mod 20) + 1, options.kernelSize)
            Dim element = GetStructuringElement(MorphShapes.Rect, New Size(kernelSize, kernelSize))
            Erode(src, dst2, element)
        End Sub
    End Class






    ' https://datamahadev.com/filters-in-image-processing-using-opencv/
    Public Class XR_Filter_Maximum : Inherits TaskParent
        Dim options As New Options_Filter
        Public Sub New()
            desc = "Implement the Maximum Filter - use maximum value in kernel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim kernelSize As Integer = If(standaloneTest(), (task.frameCount Mod 20) + 1, options.kernelSize)
            Dim element = GetStructuringElement(MorphShapes.Rect, New Size(kernelSize, kernelSize))
            Dilate(src, dst2, element)
        End Sub
    End Class






    ' https://datamahadev.com/filters-in-image-processing-using-opencv/
    Public Class XR_Filter_Mean : Inherits TaskParent
        Dim options As New Options_Filter
        Public Sub New()
            desc = "Implement the Mean Filter - use mean value in kernel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim kernelSize As Integer = If(standaloneTest(), (task.frameCount Mod 20) + 1, options.kernelSize)
            Dim kernel = (Mat.Ones(MatType.CV_32FC1, kernelSize, kernelSize) / (kernelSize * kernelSize)).ToMat
            Filter2D(src, dst2, -1, kernel)
        End Sub
    End Class






    ' https://datamahadev.com/filters-in-image-processing-using-opencv/
    Public Class XR_Filter_Median : Inherits TaskParent
        Dim options As New Options_Filter
        Public Sub New()
            desc = "Implement the Median Filter - use median value in kernel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim kernelSize As Integer = If(standaloneTest(), (task.frameCount Mod 20) + 1, options.kernelSize)
            If kernelSize Mod 2 = 0 Then kernelSize += 1
            MedianBlur(src, dst2, kernelSize)
        End Sub
    End Class













    'https://docs.opencvb.org/master/d1/db7/tutorial_py_Histogram_begins.html
    Public Class Filter_Equalize : Inherits TaskParent
        Public Sub New()
            labels(2) = "Equalized image"
            desc = "Create an equalized image of the grayscale input."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels = 1 Then EqualizeHist(src, dst2) Else EqualizeHist(task.gray, dst2)
        End Sub
    End Class





    Public Class Filter_Gradient : Inherits TaskParent
        Const gradientFloor As Single = 40
        Const sampleSpan As Integer = 2
        Private Shared Function ShiftImage(src As Mat, dx As Integer, dy As Integer) As Mat
            Dim shifted As New Mat
            Dim xform As New Mat(2, 3, MatType.CV_64FC1)
            xform.Set(Of Double)(0, 0, 1)
            xform.Set(Of Double)(0, 1, 0)
            xform.Set(Of Double)(0, 2, dx)
            xform.Set(Of Double)(1, 0, 0)
            xform.Set(Of Double)(1, 1, 1)
            xform.Set(Of Double)(1, 2, dy)
            WarpAffine(src, shifted, xform, src.Size, InterpolationFlags.Nearest, BorderTypes.Replicate)
            Return shifted
        End Function
        Private Shared Function ChannelChange(channel As Mat, dx As Integer, dy As Integer) As Mat
            Dim changed As New Mat
            Absdiff(ShiftImage(channel, dx, dy), ShiftImage(channel, -dx, -dy), changed)
            Return changed
        End Function
        Public Sub New()
            desc = "Cursor.ai: Remove lines caused by gradient changes that are not significant in color."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.color

            Dim gx As New Mat, gy As New Mat, mag As New Mat
            Sobel(task.gray, gx, MatType.CV_32F, 1, 0, 3)
            Sobel(task.gray, gy, MatType.CV_32F, 0, 1, 3)
            Magnitude(gx, gy, mag)

            ' Color significance is the change in Lab a/b. A lightness ramp with a stable hue is not a color edge.
            Dim lab As New Mat
            CvtColor(src, lab, ColorConversionCodes.BGR2Lab)
            Dim planes = Split(lab)
            Dim aH = ChannelChange(planes(1), sampleSpan, 0)
            Dim bH = ChannelChange(planes(2), sampleSpan, 0)
            Dim aV = ChannelChange(planes(1), 0, sampleSpan)
            Dim bV = ChannelChange(planes(2), 0, sampleSpan)
            Dim colorH As New Mat, colorV As New Mat
            Max(aH, bH, colorH)
            Max(aV, bV, colorV)

            Dim gx8 As New Mat, gy8 As New Mat, gxF As New Mat, gyF As New Mat, denom As New Mat
            ConvertScaleAbs(gx, gx8)
            ConvertScaleAbs(gy, gy8)
            gx8.ConvertTo(gxF, MatType.CV_32F)
            gy8.ConvertTo(gyF, MatType.CV_32F)
            Add(gxF, gyF, denom)
            Add(denom, 1, denom)

            Dim hF As New Mat, vF As New Mat, hx As New Mat, vy As New Mat, sum As New Mat, colorAcross As New Mat
            colorH.ConvertTo(hF, MatType.CV_32F)
            colorV.ConvertTo(vF, MatType.CV_32F)
            Multiply(gxF, hF, hx)
            Multiply(gyF, vF, vy)
            Add(hx, vy, sum)
            Divide(sum, denom, colorAcross)

            Dim gradientMask As New Mat, weakColor As New Mat, removeMask As New Mat
            Threshold(mag, gradientMask, gradientFloor, 255, ThresholdTypes.Binary)
            Threshold(colorAcross, weakColor, task.colorDiffThreshold, 255, ThresholdTypes.BinaryInv)
            gradientMask.ConvertTo(gradientMask, MatType.CV_8U)
            weakColor.ConvertTo(weakColor, MatType.CV_8U)
            BitwiseAnd(gradientMask, weakColor, removeMask)

            Dim element = GetStructuringElement(MorphShapes.Rect, New Size(3, 3))
            Dilate(removeMask, removeMask, element)

            Dim smooth As New Mat
            Blur(src, smooth, New Size(7, 7))
            dst2 = src.Clone
            smooth.CopyTo(dst2, removeMask)

            dst3.SetTo(0)
            dst3.SetTo(white, removeMask)
            labels(2) = "Gradient lines removed where Lab color change is below " + CStr(task.colorDiffThreshold)
            labels(3) = CStr(CountNonZero(removeMask)) + " pixels were shading, not a color change"
        End Sub
    End Class
End Namespace