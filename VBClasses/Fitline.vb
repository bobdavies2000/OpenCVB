Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class FitLine_Basics : Inherits TaskParent
        Public ptList As New List(Of Point2f)
        Public lp As New lpData
        Public Sub New()
            desc = "Use FitEllipse to build the FitLine solution."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone And task.heartBeatLT Then
                Static noisyLine As New Eigen_Input
                noisyLine.Run(src)
                ptList = New List(Of Point2f)(noisyLine.PointList)
                dst2 = noisyLine.dst2
            End If

            Dim rect = FitEllipse(ptList)
            Dim v = rect.Points()

            Dim p1 = New cv.Point((v(0).X + v(3).X) / 2, (v(0).Y + v(3).Y) / 2)
            Dim p2 = New cv.Point((v(1).X + v(2).X) / 2, (v(1).Y + v(2).Y) / 2)
            lp = New lpData(p1, p2)
            Line(dst2, lp.p1, lp.p2, 255, task.lineWidth, task.lineType)
        End Sub
    End Class






    Public Class FitLine_Conventional : Inherits TaskParent
        Public lp As lpData
        Public ptList As New List(Of Point2f)
        Public center As Point2f
        Public Sub New()
            desc = "Show how Fitline API works with simple data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone And task.heartBeatLT Then
                Static noisyLine As New Eigen_Input
                noisyLine.Run(src)
                ptList = New List(Of Point2f)(noisyLine.PointList)
                dst2 = noisyLine.dst2
            End If

            Dim line2d = FitLine(ptList, DistanceTypes.L2, 0, 0, 0)
            center = New Point2f(line2d.X1, line2d.Y1)
            Dim slope = line2d.Vy / line2d.Vx
            Dim leftY = Math.Round(-line2d.X1 * slope + line2d.Y1)
            Dim rightY = Math.Round((src.Cols - line2d.X1) * slope + line2d.Y1)
            lp = New lpData(New cv.Point(0, leftY), New cv.Point(src.Cols - 1, rightY))
            If standaloneTest() Then
                dst2.SetTo(0)
                Line(dst2, lp.p1, lp.p2, Scalar.red, task.lineWidth, task.lineType)
            End If
        End Sub
    End Class






    ' https://docs.opencvb.org/3.4/js_contour_features_fitLine.html
    Public Class XR_FitLine_Lines : Inherits TaskParent
        Dim options As New Options_FitLine
        Public draw As New Draw_Lines
        Public lines As New List(Of cv.Point)
        Public Sub New()
            OptionParent.FindSlider("DrawCount").Value = 2
            labels(2) = "If the contours overlap, then one line the trendline for both is found.  Otherwise, 2 lines are found."
            labels(3) = "FitLine_Basics contour input - if they overlap, a trendline will be found."
            desc = "Show how Fitline API works.  When the lines overlap the image has a single contour " +
                   "and the lines are occasionally not found."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If Not task.heartBeatLT Then Exit Sub
            options.Run()

            If standaloneTest() Then
                draw.Run(src)
                Dim _cvt1 As New Mat
                CvtColor(draw.dst2, _cvt1, ColorConversionCodes.BGR2GRAY)
                Threshold(_cvt1, dst3, 1, 255, ThresholdTypes.Binary)
                CvtColor(dst3, dst2, ColorConversionCodes.GRAY2BGR)
            Else
                lines.Clear()
            End If

            Dim contours As cv.Point()()
            contours = FindContoursAsArray(dst3, RetrievalModes.Tree, contourApproximationModes.ApproxSimple)
            For i = 0 To contours.Length - 1
                Dim cnt = contours(i)
                Dim line2d = FitLine(cnt, DistanceTypes.L2, 0, options.radiusAccuracy, options.angleAccuracy)
                Dim slope = line2d.Vy / line2d.Vx
                Dim leftY = Math.Round(-line2d.X1 * slope + line2d.Y1)
                Dim rightY = Math.Round((src.Cols - line2d.X1) * slope + line2d.Y1)
                Dim p1 = New cv.Point(0, leftY)
                Dim p2 = New cv.Point(src.Cols - 1, rightY)
                If standaloneTest() Then
                    lines.Add(p1)
                    lines.Add(p2)
                End If
                Line(dst2, p1, p2, Scalar.red, task.lineWidth, task.lineType)
            Next
        End Sub
    End Class






    Public Class XR_FitLine_Simple3D : Inherits TaskParent
        Public ptList As New List(Of Point3f)
        Public lpResult As lpData
        Public center As Point2f
        Dim options As New Options_FitLine
        Public Sub New()
            labels(2) = "With only a few points, resulting vector can be anywhere but it will be horizontal with uniformly distributed points."
            desc = "A simple demo of using fitline with uniformly distributed 3D points."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If standalone Then
                Static random As New Random_Basics3D
                If task.firstPass Then OptionParent.FindSlider("Random Pixel Count").Value = 200
                random.Run(src)
                dst2.SetTo(0)
                ptList.Clear()
                For Each pt In random.PointList
                    Circle(dst2, New Point2f(pt.X, pt.Y), task.DotSize, Scalar.Yellow, -1, task.lineType)
                    ptList.Add(pt)
                Next
            End If

            ' Fit a line to the 3D points
            Dim line = FitLine(ptList.ToArray, DistanceTypes.L2, 0, 0, 0)
            center = New Point2f(line.X1, line.Y1)

            Dim p2 = New cv.Point(dst2.Width, -dst2.Width * line.Vy / line.Vx + center.Y)
            Dim lp = New lpData(center, p2)
            lpResult = findEdgePoints(lp)
            Cv2.Line(dst2, lpResult.p1, lpResult.p2, task.highlight, task.lineWidth, task.lineType)
            Circle(dst2, center, task.DotSize + 2, Scalar.Blue, -1)
        End Sub
    End Class






    Public Class XR_FitLine_Example2D : Inherits TaskParent
        Dim noisyLine As New Eigen_Input
        Dim fitLine As New FitLine_Conventional
        Public Sub New()
            desc = "A way to test the fitline using 3D data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone And heartbeatX() = False Then Exit Sub
            noisyLine.Run(src)
            dst2 = noisyLine.dst2

            fitLine.ptList.Clear()
            For Each pt In noisyLine.PointList
                fitLine.ptList.Add(New Point2f(pt.X, pt.Y))
            Next
            fitLine.Run(src)

            Line(dst2, fitLine.lp.p1, fitLine.lp.p2, task.highlight, task.lineWidth, task.lineType)
            Circle(dst2, fitLine.center, task.DotSize + 2, Scalar.Blue, -1)
        End Sub
    End Class





    Public Class XR_FitLine_BasicsOld_TA3D : Inherits TaskParent
        Public ptList As New List(Of Point3f)
        Public lp As lpData
        Public center As Point2f
        Public Sub New()
            labels(2) = "The input is a noisy trendline but the result should track pretty well."
            desc = "Use fitline to find the trendline in the input data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone Then
                Static noisyLine As New Eigen_Input3D
                If heartbeatX() = False Then Exit Sub
                noisyLine.Run(src)
                dst2.SetTo(0)
                ptList.Clear()
                For Each pt In noisyLine.PointList
                    Circle(dst2, New Point2f(pt.X, pt.Y), task.DotSize, task.highlight, -1, task.lineType)
                    ptList.Add(pt)
                Next
            End If

            ' Fit a line to the 3D points
            Dim line = FitLine(ptList.ToArray, DistanceTypes.L2, 0, 0, 0)
            Dim m = line.Vy / line.Vx
            Dim bb = line.Y1 - m * line.X1
            Dim p1 = New cv.Point(line.X1, line.Y1)
            Dim p2 = New cv.Point(src.Width, line.Vy / line.Vx * src.Width + bb)

            lp = findEdgePoints(New lpData(p1, p2))
            Cv2.Line(dst2, lp.p1, lp.p2, task.highlight, task.lineWidth, task.lineType)
            Circle(dst2, New Point2f(line.X1, line.Y1), task.DotSize + 2, Scalar.Blue, -1)
        End Sub
    End Class






    Public Class XR_FitLine_Grid : Inherits TaskParent
        Dim nZero As New FindNonZero_Basics
        Dim fitline As New FitLine_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            dst3 = New Mat(dst3.Size, MatType.CV_8U, 0)
            desc = "Find lines within each r."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.edges.dst2
            labels(2) = task.edges.labels(2)

            dst3.SetTo(0)
            For Each rect In task.grid.rects
                If CountNonZero(dst2(rect)) >= 5 Then
                    nZero.Run(dst2(rect))

                    fitline.ptList.Clear()
                    For i = 0 To nZero.ptMat.Cols - 1
                        fitline.ptList.Add(nZero.ptMat.Get(Of cv.Point)(i, 0))
                    Next

                    fitline.Run(dst2(rect))
                    Line(dst3(rect), fitline.lp.p1, fitline.lp.p2, 255, task.lineWidth, task.lineType)
                End If
            Next
        End Sub
    End Class






    Public Class XR_FitLine_Simple : Inherits TaskParent
        Public Sub New()
            desc = "Simple test of the Fitline interface"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim points As New List(Of Point2f) From {
                 New Point2f(1, 1.1F),
                 New Point2f(2, 2.0F),
                 New Point2f(3, 2.9F),
                 New Point2f(4, 4.1F),
                 New Point2f(5, 5.0F),
                 New Point2f(6, 6.1F),
                 New Point2f(7, 7.2F),
                 New Point2f(8, 8.1F),
                 New Point2f(9, 20.0F) ' Outlier
             }

            ' Convert to Mat
            Dim pointMat As New Mat(points.Count, 1, MatType.CV_32FC2)
            For i = 0 To points.Count - 1
                pointMat.Set(Of Point2f)(i, 0, points(i))
            Next

            ' Fit line using CV_DIST_L2 (least squares), with robust method
            Dim lineParams = FitLine(points.ToArray, DistanceTypes.L2, 0, 0.01, 0.01)

            ' Extract line parameters
            Dim vx As Single = lineParams.Vx
            Dim vy As Single = lineParams.Vy
            Dim x1 As Single = lineParams.X1
            Dim y1 As Single = lineParams.Y1

            'Compute slope And intercept
            Dim slope As Single = vy / vx
            Dim intercept As Single = y1 - slope * x1

            SetTrueText($"Line equation: y = {slope:F2}x + {intercept:F2}")
        End Sub
    End Class
End Namespace