Imports System.Threading
Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    ' https://answers.opencvb.org/question/122331/how-to-subtract-a-constant-from-a-3-channel-mat/
    Public Class XR_Math_Subtract : Inherits TaskParent
        Dim options As New Options_Colors
        Public Sub New()
            desc = "Subtract a Mat using a scalar.  Set scalar to zero to see pixels saturate to zero."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim bgr = New Scalar(options.blueS, options.greenS, options.redS)
            Subtract(bgr, src, dst2) ' or dst2 = bgr - src
            dst3 = src - bgr

            Dim scalar = "(" + CStr(bgr(0)) + "," + CStr(bgr(1)) + "," + CStr(bgr(2)) + ")"
            labels(2) = "Subtract Mat from scalar " + scalar
            labels(3) = "Subtract scalar " + scalar + " from Mat "
        End Sub
    End Class
    Module Math_Functions
        Public Sub CPP_Test()
            MessageBox.Show("testing")
        End Sub
        Public Function computeMedian(src As Mat, mask As Mat, totalPixels As Integer, bins As Integer, rangeMin As Single, rangeMax As Single) As Double
            Dim hist As New Mat()
            CalcHist({src}, {0}, mask, hist, 1, {bins}, {New Rangef(rangeMin, rangeMax)})
            Dim halfPixels = totalPixels / 2

            Dim median As Double
            Dim cdfVal As Double = hist.Get(Of Single)(0)
            For i = 1 To bins - 1
                cdfVal += hist.Get(Of Single)(i)
                If cdfVal >= halfPixels Then
                    median = (rangeMax - rangeMin) * i / bins
                    Exit For
                End If
            Next
            Return median
        End Function
    End Module



    Public Class Math_Median_CDF : Inherits TaskParent
        Public medianVal As Double
        Public rangeMin As Integer = 0
        Public rangeMax As Integer = 255
        Public Sub New()
            desc = "Compute the src image median"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray
            medianVal = computeMedian(src, New Mat, src.Total, task.histogramBins, rangeMin, rangeMax)

            If standaloneTest() Then
                Dim mask = src.GreaterThan(medianVal)

                dst2.SetTo(0)
                src.CopyTo(dst2, mask)
                labels(2) = "Grayscale pixels > " + medianVal.ToString(fmt1)

                dst3.SetTo(0)
                src.CopyTo(dst3, Not mask) ' show the other half.
                labels(3) = "Grayscale pixels < " + medianVal.ToString(fmt1)
            End If
        End Sub
    End Class





    'Public Class XR_Math_DepthMeanStdev : Inherits TaskParent
    '    Dim minMax As New XR_Depth_NotMissing
    '    Public Sub New()
    '        desc = "This algorithm shows that just using the max depth at each pixel does not improve quality of measurement"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        minMax.Run(src)
    '        Dim mean As Single, stdev As Single
    '        Dim mask = minMax.dst3 ' the mask for stable depth.
    '        dst3.SetTo(0)
    '        task.depthRGB.CopyTo(dst3, mask)
    '        If mask.Type <> MatType.CV_8U Then CvtColor(mask, mask, ColorConversionCodes.BGR2GRAY)
    '        MeanStdDev(task.pcSplit(2), mean, stdev, mask)
    '        labels(3) = "stablized depth mean=" + mean.ToString(fmt1) + " stdev=" + stdev.ToString(fmt1)

    '        dst2 = task.depthRGB
    '        MeanStdDev(task.pcSplit(2), mean, stdev)
    '        labels(2) = "raw depth mean=" + mean.ToString(fmt1) + " stdev=" + stdev.ToString(fmt1)
    '    End Sub
    'End Class








    Public Class XR_Math_RGBCorrelation : Inherits TaskParent
        Dim flow As New Font_FlowText
        Dim match As New Match_Basics
        Dim options As New Options_Features
        Public Sub New()
            flow.parentData = Me
            desc = "Compute the correlation coefficient of red-Green and red-Blue and Green-Blue"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim splitMats() As Mat = Split(src)
            match.template = splitMats(0)
            match.Run(splitMats(1))
            Dim blueGreenCorrelation = "Blue-Green " + match.labels(2)

            match.template = splitMats(1)
            match.Run(splitMats(1))
            Dim redGreenCorrelation = "red-Green " + match.labels(2)

            match.template = splitMats(2)
            match.Run(splitMats(0))
            Dim redBlueCorrelation = "red-Blue " + match.labels(2)

            flow.nextMsg = blueGreenCorrelation + " " + redGreenCorrelation + " " + redBlueCorrelation
            flow.Run(src)
            labels(2) = "Log of correlations"
        End Sub
    End Class









    Public Class XR_Math_StdevBoundary : Inherits TaskParent
        Dim stdev As New Math_Stdev
        Public Sub New()
            labels(2) = "Low stdev regions.  Gaps filled with OTSU results"
            labels(3) = "High stdev segments after the first pass"
            desc = "Explore how to get a better boundary on the low stdev mask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            stdev.Run(src)
            dst2 = stdev.dst2
            stdev.saveFrame.CopyTo(dst3)

            Static stdevSlider = OptionParent.FindSlider("Stdev Threshold")
            Dim stdevThreshold = CSng(stdevSlider.Value)

            For Each roi In task.grid.rects
                If roi.X + roi.Width < dst3.Width Then
                    Dim m1 = dst2.Get(Of Byte)(roi.Y, roi.X)
                    Dim m2 = dst2.Get(Of Byte)(roi.Y, roi.X + roi.Width)
                    If m1 = 0 And m2 <> 0 Then
                        Dim meanScalar = Mean(dst3(roi))
                        Dim tmp As New Mat
                        Threshold(dst3(roi), tmp, meanScalar(0), 255, ThresholdTypes.Otsu)
                        dst3(roi).CopyTo(dst2(roi), tmp)
                    End If
                    If m1 > 0 And m2 = 0 Then
                        Dim newROI = ValidateRect(New cv.Rect(roi.X + roi.Width, roi.Y, roi.Width, roi.Height))
                        If newROI.X + newROI.Width >= dst2.Width Then newROI.Width = dst2.Width - newROI.X - 1
                        If newROI.Y + newROI.Height >= dst2.Height Then newROI.Height = dst2.Height - newROI.Y - 1
                        Dim meanScalar = Mean(dst3(newROI))
                        Dim tmp As New Mat
                        Threshold(dst3(newROI), tmp, meanScalar(0), 255, ThresholdTypes.Otsu)
                        dst3(newROI).CopyTo(dst2(newROI), tmp)
                    End If
                End If
                If roi.Y + roi.Height < dst3.Height Then
                    Dim m1 = dst2.Get(Of Byte)(roi.Y, roi.X)
                    Dim m2 = dst2.Get(Of Byte)(roi.Y + roi.Height, roi.X)
                    If m1 = 0 And m2 <> 0 Then
                        Dim meanScalar = Mean(dst3(roi))
                        Dim tmp As New Mat
                        Threshold(dst3(roi), tmp, meanScalar(0), 255, ThresholdTypes.Otsu)
                        dst3(roi).CopyTo(dst2(roi), tmp)
                    End If
                    If m1 > 0 And m2 = 0 Then
                        Dim newROI = ValidateRect(New cv.Rect(roi.X, roi.Y + roi.Height, roi.Width, roi.Height))
                        If newROI.Y + newROI.Height >= dst3.Height Then newROI.Height = dst3.Height - newROI.Y
                        Dim meanScalar = Mean(dst3(newROI))
                        Dim tmp As New Mat
                        Threshold(dst3(newROI), tmp, meanScalar(0), 255, ThresholdTypes.Otsu)
                        dst3(newROI).CopyTo(dst2(newROI), tmp)
                    End If
                End If
            Next
            dst3.SetTo(0, stdev.lowStdevMask)
        End Sub
    End Class







    Public Class Math_Intrinsics : Inherits TaskParent
        Public Sub New()
            dst2 = New Mat(dst2.Size(), MatType.CV_32F, 0)
            dst3 = New Mat(dst3.Size(), MatType.CV_32F, 0)

            For i = 0 To dst2.Width - 1
                dst2.Set(Of Single)(0, i, i) ' row with 0, 1, 2, 3....
            Next

            For i = 1 To dst2.Height - 1
                dst2.Row(0).CopyTo(dst2.Row(i)) ' duplicate above row
                dst3.Set(Of Single)(i, 0, i) ' col with 0, 1, 2, 3...
            Next

            For i = 1 To dst2.Width - 1
                dst3.Col(0).CopyTo(dst3.Col(i)) ' duplicate above col
            Next

            dst2 = dst2.Subtract(Scalar.All(task.calibData.leftIntrinsics.ppx))
            dst3 = dst3.Subtract(Scalar.All(task.calibData.leftIntrinsics.ppx))

            labels = {"", "", "Input Template showing columns", "Input Template showing rows"}
            desc = "Build a template for use with computing the cv.Point cloud"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            labels(2) = "All the work for " + traceName + " is completed in the constructor"
        End Sub
    End Class







    Public Class Math_ImageAverage : Inherits TaskParent
        Dim images As New List(Of Mat)
        Public Sub New()
            desc = "Create an image that is the mean of x number of previous images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then images.Clear()
            dst3 = src.Clone
            If dst3.Type <> MatType.CV_32F Then
                If dst3.Channels() <> 1 Then dst3.ConvertTo(dst3, MatType.CV_32FC3) Else dst3.ConvertTo(dst3, MatType.CV_32F)
            End If
            Multiply(dst3, Scalar.All(1 / (images.Count + 1)), dst3)
            images.Add(dst3.Clone)
            If images.Count > task.fOptions.FrameHistoryCount.Value Then images.RemoveAt(0)

            dst3.SetTo(0)
            For Each img In images
                dst3 += img
            Next
            If dst3.Type <> src.Type Then dst3.ConvertTo(dst2, src.Type) Else dst2 = dst3.Clone
            dst3 = Mat_Convert.Mat_32f_To_8UC3(dst3)
            labels(2) = "Average image over previous " + CStr(task.fOptions.FrameHistoryCount.Value) + " images"
        End Sub
    End Class







    Public Class XR_Math_ImageMaskedAverage : Inherits TaskParent
        Dim images As New List(Of Mat)
        Public Sub New()
            desc = "Mask off pixels where the difference is great and create an image that is the mean of x number of previous images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then images.Clear()
            Dim nextImage As New Mat
            If src.Type <> MatType.CV_32F Then src.ConvertTo(nextImage, MatType.CV_32F) Else nextImage = src
            Multiply(nextImage, Scalar.All(1 / task.fOptions.FrameHistoryCount.Value), nextImage)
            images.Add(nextImage.Clone())
            If images.Count > task.fOptions.FrameHistoryCount.Value Then images.RemoveAt(0)

            nextImage.SetTo(0)
            For Each img In images
                nextImage += img
            Next
            If nextImage.Type <> src.Type Then nextImage.ConvertTo(dst2, src.Type) Else dst2 = nextImage
            labels(2) = "Average image over previous " + CStr(task.fOptions.FrameHistoryCount.Value) + " images"
        End Sub
    End Class







    Public Class Math_Stdev : Inherits TaskParent
        Public highStdevMask As Mat
        Public lowStdevMask As Mat
        Public saveFrame As Mat
        Dim options As New Options_Math
        Dim optionsMatch As New Options_Match
        Dim stdevSlider As New System.Windows.Forms.TrackBar
        Public Sub New()
            stdevSlider = OptionParent.FindSlider("Stdev Threshold")
            task.gOptions.GridSlider.Value = 16

            highStdevMask = New Mat(dst2.Size(), MatType.CV_8U)
            lowStdevMask = New Mat(dst2.Size(), MatType.CV_8U)
            desc = "Compute the standard deviation in each segment"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim updateCount As Integer
            lowStdevMask.SetTo(0)
            highStdevMask.SetTo(0)

            dst2 = src.Clone
            If dst2.Channels() = 3 Then CvtColor(dst2, dst2, ColorConversionCodes.BGR2GRAY)

            Static lastFrame As Mat = dst2.Clone()
            saveFrame = dst2.Clone
            For Each roi In task.grid.rects
                Dim mean As Single, stdev As Single
                MeanStdDev(dst2(roi), mean, stdev)
                If stdev < optionsMatch.stdevThreshold Then
                    Interlocked.Increment(updateCount)
                    Dim pt = New cv.Point(CInt(roi.X + 2), CInt(roi.Y + 10))
                    If options.showMean Then SetTrueText(mean.ToString(fmt0), pt, 2)
                    If options.showStdev Then SetTrueText(stdev.ToString(fmt2), pt, 2)
                    lowStdevMask(roi).SetTo(255)
                Else
                    highStdevMask(roi).SetTo(255)
                    dst2(roi).SetTo(0)
                End If
            Next
            If task.gOptions.getShowGrid() Then dst2.SetTo(255, task.grid.Mask)
            dst3.SetTo(0)
            saveFrame.CopyTo(dst3, highStdevMask)
            lastFrame = saveFrame
            Dim stdevPercent = " stdev " + stdevSlider.Value.ToString("0.0")
            labels(2) = CStr(updateCount) + " of " + CStr(task.grid.rects.Count) + " segments with < " + stdevPercent
            labels(3) = CStr(task.grid.rects.Count - updateCount) + " out of " + CStr(task.grid.rects.Count) + " had stdev > " + stdevSlider.Value.ToString("0.0")
        End Sub
    End Class







    ' https://stackoverflow.com/questions/7572640/how-do-i-know-if-two-vectors-are-near-parallel
    'Public Class Math_DotProduct3D : Inherits TaskParent
    '    Public v1 = New Point3f(1, 0, 0)
    '    Public v2 = New Point3f(5, 0, 0)
    '    Public showWork As Boolean = True
    '    Public Sub New()
    '        labels = {"", "", "Parallel Test Output", ""}
    '        desc = "Test if 2 vectors are parallel"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        v1 *= 1 / Math.Sqrt(v1.X * v1.X + v1.Y * v1.Y + v1.Z * v1.Z) ' normalize the input
    '        v2 *= 1 / Math.Sqrt(v2.X * v2.X + v2.Y * v2.Y + v2.Z * v2.Z)
    '        Dim n1 = Plane_Basics.dotProduct3D(v1, v2)

    '        If showWork Then
    '            strOut = "Input: " + vbCrLf
    '            strOut += "normalized v1" + " = " + v1.X.ToString(fmt3) + ", " + v1.Y.ToString(fmt3) + ", " + v1.Z.ToString(fmt3) + vbCrLf
    '            strOut += "normalized v2" + " = " + v2.X.ToString(fmt3) + ", " + v2.Y.ToString(fmt3) + ", " + v2.Z.ToString(fmt3) + vbCrLf

    '            strOut += "Dot Product = " + n1.ToString(fmt3) + " - if close to 1, the vectors are parallel" + vbCrLf
    '            SetTrueText(strOut, 2)
    '        End If
    '    End Sub
    'End Class







    ' https://stackoverflow.com/questions/7572640/how-do-i-know-if-two-vectors-are-near-parallel
    Public Class Math_CrossProduct2D : Inherits TaskParent
        Public lp1 As New lpData
        Public lp2 As New lpData
        Public parallelResult As Boolean
        Public showWork As Boolean = True
        Public Sub New()
            labels = {"", "", "Parallel Test Output", ""}
            desc = "Test if 2 vectors are parallel using their cross product with result close to 0."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' Line 1 defined by two points
            Dim p1 = lp1.p1
            Dim p2 = lp1.p2

            ' Line 2 defined by two points (Parallel to Line 1, just shifted)
            Dim p3 = lp2.p1
            Dim p4 = lp2.p2

            ' 1. Calculate direction vectors
            Dim vectorA As New Point2f(p2.X - p1.X, p2.Y - p1.Y)
            Dim vectorB As New Point2f(p4.X - p3.X, p4.Y - p3.Y)

            ' 2. Normalize the vectors so length doesn't skew the threshold
            Dim normA As New Point2f(vectorA.X / lp1.length, vectorA.Y / lp1.length)
            Dim normB As New Point2f(vectorB.X / lp2.length, vectorB.Y / lp2.length)

            ' 3. Compute 2D Cross Product of normalized vectors
            Dim crossProduct As Single = (normA.X * normB.Y) - (normA.Y * normB.X)

            ' 4. Check against a small tolerance threshold (e.g., 0.001)
            Dim tolerance As Single = 0.01F
            parallelResult = Math.Abs(crossProduct) < tolerance
        End Sub
    End Class
End Namespace