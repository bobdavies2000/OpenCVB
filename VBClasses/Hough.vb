Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    ' https://docs.opencvb.org/3.1.0/d6/d10/tutorial_py_houghlines.html
    ' https://github.com/JiphuTzu/opencvsharp/blob/master/sample/SamplesVB/Samples/HoughLinesSample.vb
    Public Class Hough_Basics : Inherits TaskParent
        Public segments() As LineSegmentPolar
        Public options As New Options_Hough
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Use Houghlines to find lines in the image."
        End Sub
        Public Shared Sub houghShowLines(dst As Mat, segments() As LineSegmentPolar, desiredCount As Integer)
            For i = 0 To Math.Min(segments.Length, desiredCount) - 1
                Dim rho As Single = segments(i).Rho
                Dim theta As Single = segments(i).Theta

                Dim a As Double = Math.Cos(theta)
                Dim b As Double = Math.Sin(theta)
                Dim x As Double = a * rho
                Dim y As Double = b * rho

                Dim pt1 As cv.Point = New cv.Point(x + 1000 * -b, y + 1000 * a)
                Dim pt2 As cv.Point = New cv.Point(x - 1000 * -b, y - 1000 * a)
                Line(dst, pt1, pt2, Scalar.red, task.lineWidth + 1, task.lineType, 0)
            Next
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            segments = HoughLines(task.edges.dst2, options.rho, options.theta, options.threshold)
            labels(2) = "Found " + CStr(segments.Length) + " Lines"

            If standaloneTest() Then
                src.CopyTo(dst2)
                dst2.SetTo(white, task.edges.dst2)
                src.CopyTo(dst3)
                houghShowLines(dst2, segments, options.lineCount)
                Dim probSegments = HoughLinesP(task.edges.dst2, options.rho, options.theta, options.threshold)
                For i = 0 To Math.Min(probSegments.Length, options.lineCount) - 1
                    Dim lineX As LineSegmentPoint = probSegments(i)
                    Line(dst3, lineX.P1, lineX.P2, Scalar.red, task.lineWidth + 2, task.lineType)
                Next
                labels(3) = "Probablistic lines = " + CStr(probSegments.Length)
            End If
        End Sub
    End Class






    Public Class XR_Hough_Sudoku : Inherits TaskParent
        Dim hough As New Hough_Basics
        Public Sub New()
            OptionParent.FindSlider("Hough rho").Value = 1
            OptionParent.FindSlider("Hough theta").Value = 1000 * PI / 180
            OptionParent.FindSlider("Hough threshold").Value = 150
            desc = "Successful use of Hough to find lines in Sudoku grid."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Resize(ImRead(task.homeDir + "opencv/Samples/Data/sudoku.png"), dst2, dst2.Size)
            dst3 = dst2.Clone
            hough.Run(dst2)
            Hough_Basics.houghShowLines(dst3, hough.segments, hough.options.lineCount)
        End Sub
    End Class







    ' https://docs.opencvb.org/3.1.0/d6/d10/tutorial_py_houghlines.html
    Public Class XR_Hough_Circles : Inherits TaskParent
        Dim circles As New Draw_Circles
        Dim method As Integer = 3
        Public Sub New()
            OptionParent.FindSlider("DrawCount").Value = 3
            labels(2) = "Input circles to Hough"
            labels(3) = "Hough Circles found"
            desc = "Find circles using HoughCircles."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            circles.Run(src)
            dst2 = circles.dst2
            CvtColor(dst2, dst3, ColorConversionCodes.BGR2GRAY)
            Dim cFound = HoughCircles(dst3, method, 1, dst2.Rows / 4, 100, 10, 1, 200)
            Dim foundColor = New Scalar(0, 0, 255)
            dst2.CopyTo(dst3)
            For i = 0 To cFound.Length - 1
                Dim pt = New cv.Point(CInt(cFound(i).Center.X), CInt(cFound(i).Center.Y))
                Circle(dst3, pt, cFound(i).Radius, foundColor, 5, task.lineType)
            Next
            labels(3) = CStr(cFound.Length) + " circles were identified"
        End Sub
    End Class









    Public Class Hough_Lines_MT : Inherits TaskParent
        Dim options As New Options_Hough
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            labels(2) = "Output of the Canny Edge algorithm (no Hough lines)"
            labels(3) = "Hough Lines for each threaded cell or if no lines, the featureless cell depth data."
            desc = "Multithread Houghlines to find lines in image fragments."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = task.edges.dst2

            Dim depth8uC3 = task.depthRGB
            For Each roi In task.gridRects
                Dim segments() = HoughLines(dst2(roi), options.rho, options.theta, options.threshold)
                If segments.Length = 0 Then
                    dst3(roi) = depth8uC3(roi)
                    Continue For
                End If
                dst3(roi).SetTo(0)
                Hough_Basics.houghShowLines(dst3(roi), segments, 1)
            Next
        End Sub
    End Class













    Public Class Hough_Featureless : Inherits TaskParent
        Public noDepthCount() As Integer
        Public options As New Options_Hough
        Public roiColor() As Vec3b
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            task.gOptions.GridSlider.Value = 10
            labels(2) = "Featureless mask"
            desc = "Multithread Houghlines to find featureless regions in an image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2.SetTo(0)
            Dim regionCount As Integer
            ReDim noDepthCount(task.gridRects.Count - 1)
            ReDim roiColor(task.gridRects.Count - 1)

            For Each roi In task.gridRects
                Dim segments() = HoughLines(task.edges.dst2(roi), options.rho, options.theta, options.threshold)
                If CountNonZero(task.edges.dst2(roi)) = 0 Then
                    regionCount += 1
                    dst2(roi).SetTo(255)
                End If
            Next

            dst3.SetTo(0)
            src.CopyTo(dst3, dst2)
            labels(2) = "FeatureLess Regions = " + CStr(regionCount)
            labels(3) = "Of the " + CStr(task.gridRects.Count) + " grid elements, " + CStr(regionCount) + " had no edge or hough features present"
        End Sub
    End Class








    Public Class Hough_FeatureLessTopX : Inherits TaskParent
        Public options As New Options_Hough
        Public maskFless As Mat
        Public maskFeat As Mat
        Public maskPredict As Mat
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            task.gOptions.GridSlider.Value = 10
            maskFless = New Mat(dst2.Size(), MatType.CV_8U)
            maskFeat = New Mat(dst2.Size(), MatType.CV_8U)
            maskPredict = New Mat(dst2.Size(), MatType.CV_8U)
            labels = {"", "", "Areas without features", "Areas with features"}
            desc = "Multithread Houghlines to find featureless regions in an image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Static segSlider = OptionParent.FindSlider("Minimum feature pixels")
            Dim minSegments = segSlider.Value

            src.CopyTo(dst2)
            maskFless.SetTo(0)
            maskFeat.SetTo(0)
            For Each roi In task.gridRects
                Dim segments() = HoughLines(task.edges.dst2(roi), options.rho, options.theta, options.threshold)
                If segments.Length = 0 Then maskFless(roi).SetTo(255)
                If CountNonZero(task.edges.dst2(roi)) >= minSegments Then maskFeat(roi).SetTo(255)
            Next

            maskPredict.SetTo(255)
            maskPredict.SetTo(0, maskFless)
            maskPredict.SetTo(0, maskFeat)

            dst1.SetTo(0)
            src.CopyTo(dst1, maskPredict)
            Dim pCount = CountNonZero(maskPredict)
            labels(1) = (pCount / dst1.Total).ToString("0%") + " are inbetween feature and featureless"

            dst2.SetTo(0)
            src.CopyTo(dst2, maskFless)
            dst3.SetTo(0)
            src.CopyTo(dst3, maskFeat)
        End Sub
    End Class








    Public Class Hough_LaneFinder : Inherits TaskParent
        Dim hls As New LaneFinder_HLSColor
        Public segments As LineSegmentPoint()
        Public mask As Mat
        Public laneLineMinY As Integer
        Public Sub New()
            labels = {"Original video image", "Mask to isolate lane regions", "Combined yellow and white masks", "HoughLines output"}
            desc = "Use Hough to isolate features in the mask of the road."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            hls.Run(src)
            If task.optionsChanged Then
                Dim w = hls.input.video.dst2.Width
                Dim h = hls.input.video.dst2.Height

                Dim bl = New cv.Point(w * 0.1, h * 0.95)
                Dim tl = New cv.Point(w * 0.4, h * 0.6)
                Dim br = New cv.Point(w * 0.95, h * 0.95)
                Dim tr = New cv.Point(w * 0.6, h * 0.6)

                Dim pList() As cv.Point = {bl, tl, tr, br}
                mask = New Mat(New Size(w, h), MatType.CV_8U, Scalar.All(0))
                FillConvexPoly(mask, pList, white, task.lineType)
            End If
            dst1 = mask.Clone

            dst0 = hls.dst0
            dst2 = New Mat(mask.Size(), MatType.CV_8U, Scalar.All(0))
            hls.dst3.CopyTo(dst2, mask)

            Dim rho = 1
            Dim theta = PI / 180
            Dim threshold = 20
            Dim minLineLength = 20
            Dim maxLineGap = 300
            segments = HoughLinesP(dst2.Clone, rho, theta, threshold, minLineLength, maxLineGap)
            dst3 = New Mat(mask.Size(), MatType.CV_8UC3, Scalar.All(0))
            laneLineMinY = dst2.Height
            For i = 0 To segments.Length - 1
                If laneLineMinY > segments(i).P1.Y Then laneLineMinY = segments(i).P1.Y
                If laneLineMinY > segments(i).P2.Y Then laneLineMinY = segments(i).P2.Y
                Line(dst3, segments(i).P1, segments(i).P2, task.highlight, task.lineWidth, task.lineType)
            Next
        End Sub
    End Class





    Public Class Hough_Lines : Inherits TaskParent
        Dim options As New Options_Hough
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            task.gOptions.GridSlider.Value = 30
            labels(2) = "Output of the Canny Edge algorithm (no Hough lines)"
            labels(3) = "Hough Lines for each cell"
            desc = "Use Houghlines to find lines in image fragments."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            CvtColor(task.edges.dst2, dst2, ColorConversionCodes.GRAY2BGR)

            dst3.SetTo(0)
            For Each roi In task.gridRects
                Dim segments = HoughLines(task.edges.dst2(roi), options.rho, options.theta, options.threshold)
                If segments.Length = 0 Then Continue For
                Hough_Basics.houghShowLines(dst2(roi), segments, 2)
                Hough_Basics.houghShowLines(dst3(roi), segments, 2)
            Next
        End Sub
    End Class





    Public Class XR_Hough_FullImage : Inherits TaskParent
        Public segments() As LineSegmentPolar
        Public options As New Options_Hough
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Use Houghlines to find lines in the image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim segments = HoughLines(task.edges.dst2, options.rho, options.theta, options.threshold)
            labels(2) = "Found " + CStr(segments.Length) + " Lines"

            If standaloneTest() Then
                src.CopyTo(dst2)
                dst2.SetTo(white, task.edges.dst2)
                Hough_Basics.houghShowLines(dst2, segments, options.lineCount)

                dst3.SetTo(0)
                Hough_Basics.houghShowLines(dst3, segments, options.lineCount)
                dst3.SetTo(white, task.edges.dst2)
            End If
        End Sub
    End Class






    Public Class XR_Hough_Probabilistic : Inherits TaskParent
        Public segments() As LineSegmentPolar
        Public options As New Options_Hough
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            task.gOptions.GridSlider.Value = 30
            desc = "Use Houghlines to find lines in the image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Static segments As LineSegmentPoint()
            src.CopyTo(dst2)
            dst2.SetTo(white, task.edges.dst2)
            dst3.SetTo(0)
            segments = HoughLinesP(task.edges.dst2, options.rho, options.theta, options.threshold)
            For i = 0 To Math.Min(segments.Length, options.lineCount) - 1
                Dim lineX As LineSegmentPoint = segments(i)
                Line(dst3, lineX.P1, lineX.P2, Scalar.red, task.lineWidth + 2, task.lineType)
            Next
            labels(3) = "Probablistic lines = " + CStr(segments.Length)
        End Sub
    End Class





    Public Class XR_Hough_Structural : Inherits TaskParent
        Public options As New Options_Hough
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Gemini generated: find the structural lines (stable, long lines) in the image using Hough"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.edges.dst2
            labels(2) = task.edges.labels(2)

            ' Standard Hough Line Transform (The "Structural Choice")
            ' 
            ' Returns an array of LineSegmentPolar (Rho and Theta)
            ' Rho: Distance from (0,0) in pixels
            ' Theta: Angle in radians (Math.PI / 180 = 1 degree resolution)
            ' Threshold: Minimum "votes" to be considered a line
            Dim lines As LineSegmentPolar() = Cv2.HoughLines(dst2, 1, Math.PI / 180, 150)

            ' Convert Polar to Cartesian and Draw
            '
            ' We project a long line segment based on the detected angle
            dst3 = src.Clone
            For i = 0 To lines.Length - 1
                Dim rho As Single = lines(i).Rho
                Dim theta As Single = lines(i).Theta

                Dim a As Double = Math.Cos(theta)
                Dim b As Double = Math.Sin(theta)
                Dim x0 As Double = a * rho
                Dim y0 As Double = b * rho

                ' We use 1000 as a large multiplier to ensure the line spans the view
                Dim pt1 As New cv.Point(CInt(Math.Round(x0 + 1000 * (-b))), CInt(Math.Round(y0 + 1000 * (a))))
                Dim pt2 As New cv.Point(CInt(Math.Round(x0 - 1000 * (-b))), CInt(Math.Round(y0 - 1000 * (a))))

                Line(dst3, pt1, pt2, task.highlight, task.lineWidth, task.lineType)
            Next

            labels(3) = CStr(lines.Length) + " lines were found."
        End Sub
    End Class
End Namespace
