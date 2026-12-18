Imports System.Threading.Tasks
Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    ' https://stackoverflow.com/questions/19093728/rotate-image-around-x-y-z-axis-in-opencv
    ' https://stackoverflow.com/questions/7019407/translating-and-rotating-an-image-in-3d-using-opencv
    Public Class Depth_Basics : Inherits TaskParent
        Public Sub New()
            desc = "Colorize the depth data into task.depthRGB"
        End Sub
        Public Shared Function displayGridRect(depthData As cv.Mat, depthMask As cv.Mat) As String
            Dim gridIndex = task.grid.map.Get(Of Integer)(task.mouseMovePoint.Y, task.mouseMovePoint.X)
            Dim r = task.grid.rects(gridIndex)
            Dim depthGrid = depthData(r)
            Dim brickDepth = Mean(depthGrid, depthMask(r))(0)
            Dim mm = GetMinMax(depthGrid, depthMask(r))
            Return CStr(gridIndex) + "    Brick Depth/Min/Max" + vbCrLf + "    " + brickDepth.ToString(fmt3) + "m / " +
                    mm.minVal.ToString(fmt3) + "m / " + mm.maxVal.ToString(fmt3) + "m"
        End Function
        Public Shared Function ErrorEstimate(depth As Single) As Single
            Dim depthError = 0.02 * depth / 2
            Return depthError
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.pcSplit(2)

            Threshold(task.pcSplit(2), task.pcSplit(2), task.MaxZmeters, task.MaxZmeters, ThresholdTypes.Trunc)
            SetTrueText(task.gravityMatrix.strOut, 3)
        End Sub
    End Class





    Public Class XR_Depth_Display : Inherits TaskParent
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"task.pcSplit(2)", "task.pointcloud", "task.depthMask", "task.noDepthMask"}
            desc = "Display the task.pcSplit(2), task.pointcloud, task.depthMask, and task.noDepthMask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst0 = task.pcSplit(2)
            dst1 = task.pointCloud
            dst2 = task.depthmask
            dst3 = task.noDepthMask
        End Sub
    End Class







    Public Class XR_Depth_FirstLastDistance : Inherits TaskParent
        Public Sub New()
            desc = "Monitor the first and last depth distances"
        End Sub
        Private Sub identifyMinMax(pt As cv.Point, text As String)
            Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            SetTrueText(text, pt, 2)

            Circle(dst3, pt, task.DotSize, task.highlight, -1, task.lineType)
            SetTrueText(text, pt, 3)
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim mm As mmData = GetMinMax(task.pcSplit(2), task.depthmask)
            task.depthRGB.CopyTo(dst2)

            If heartbeatX() Then dst3.SetTo(0)
            labels(2) = "Min Depth " + mm.minVal.ToString(fmt1) + "m"
            identifyMinMax(mm.minLoc, labels(2))

            labels(3) = "Max Depth " + mm.maxVal.ToString(fmt1) + "m"
            identifyMinMax(mm.maxLoc, labels(3))
        End Sub
    End Class







    Public Class XR_Depth_HolesRect : Inherits TaskParent
        Dim shadow As New XR_Depth_Holes
        Public Sub New()
            labels(2) = "The 10 largest contours in the depth holes."
            desc = "Identify the minimum rectangles of contours of the depth shadow"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            shadow.Run(src)

            Dim contours As cv.Point()()
            If shadow.dst3.Channels() = 3 Then CvtColor(shadow.dst3, shadow.dst3, ColorConversionCodes.BGR2GRAY)
            contours = FindContoursAsArray(shadow.dst3, RetrievalModes.Tree, ContourApproximationModes.ApproxSimple)

            Dim sortlist As New SortedList(Of Integer, List(Of cv.Point))(New compareAllowIdenticalIntegerInverted)
            For Each c In contours
                sortlist.Add(c.Length, c.ToList)
            Next
            dst3.SetTo(0)
            For i = 0 To Math.Min(sortlist.Count, 10) - 1
                Dim contour = sortlist.ElementAt(i).Value
                Dim minRect = MinAreaRect(contour)
                Dim nextColor = New Scalar(task.vecColors(i Mod 256)(0), task.vecColors(i Mod 256)(1), task.vecColors(i Mod 256)(2))
                Rectangle_Basics.DrawRotatedRect(minRect, dst2, nextColor)
                DrawTour(dst3, contour.ToList, white, task.lineWidth)
            Next
            AddWeighted(dst2, 0.5, task.depthRGB, 0.5, 0, dst2)
        End Sub
    End Class





    Public Class XR_Depth_MeanStdevPlot : Inherits TaskParent
        Dim plot1 As New PlotTime_Single
        Dim plot2 As New PlotTime_Single
        Public Sub New()
            desc = "Plot the mean and stdev of the depth image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim mean As Scalar, stdev As Scalar
            Dim depthMask As Mat = task.depthmask
            MeanStdDev(task.pcSplit(2), mean, stdev, depthMask)

            plot1.plotData = mean(0)
            plot1.Run(src)
            dst2 = plot1.dst2

            plot2.plotData = stdev(0)
            plot2.Run(src)
            dst3 = plot2.dst2

            labels(2) = "Plot of mean depth = " + mean(0).ToString(fmt1) + " min = " + plot1.min.ToString(fmt2) + " max = " + plot1.max.ToString(fmt2)
            labels(3) = "Plot of depth stdev = " + stdev(0).ToString(fmt1) + " min = " + plot2.min.ToString(fmt2) + " max = " + plot2.max.ToString(fmt2)
        End Sub
    End Class





    Public Class XR_Depth_LocalMinMax_MT : Inherits TaskParent
        Public minPoint(0) As Point2f
        Public maxPoint(0) As Point2f
        Public Sub New()
            labels = {"", "", "Highlight (usually yellow) is min distance, red is max distance",
                      "Highlight is min, red is max.  Lines would indicate planes are present."}
            desc = "Find min and max depth in each segment."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standaloneTest() Then
                src.CopyTo(dst2)
                dst2.SetTo(white, task.grid.mask)
            End If

            If minPoint.Length <> task.grid.rects.Count Then
                ReDim minPoint(task.grid.rects.Count - 1)
                ReDim maxPoint(task.grid.rects.Count - 1)
            End If

            If heartbeatX() Then dst3.SetTo(0)
            For i = 0 To task.grid.rects.Count - 1
                Dim r = task.grid.rects(i)
                Dim mm As mmData = GetMinMax(task.pcSplit(2)(r), task.depthmask(r))
                If mm.minLoc.X < 0 Or mm.minLoc.Y < 0 Then mm.minLoc = New Point2f(0, 0)
                minPoint(i) = mm.minLoc + r.TopLeft
                maxPoint(i) = mm.maxLoc + r.TopLeft

                Circle(dst2(r), mm.minLoc, task.DotSize, task.highlight, -1, task.lineType)
                Circle(dst2(r), mm.maxLoc, task.DotSize, Scalar.Red, -1, task.lineType)

                Dim p1 = mm.minLoc + r.TopLeft
                Dim p2 = mm.maxLoc + r.TopLeft
                Circle(dst3, p1, task.DotSize, task.highlight, -1, task.lineType)
                Circle(dst3, p2, task.DotSize, Scalar.Red, -1, task.lineType)
            Next
        End Sub
    End Class






    Public Class XR_Depth_ColorMap : Inherits TaskParent
        Dim options As New Options_DepthColor
        Public Sub New()
            desc = "Display the depth as a color map"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            ConvertScaleAbs(task.pcSplit(2) * 1000, dst1, options.alpha, options.beta)
            dst1 += 1
            dst2 = ApplyPal(dst1)
            dst2.SetTo(0, task.noDepthMask)
        End Sub
    End Class






    'Public Class XR_Depth_NotMissing : Inherits TaskParent
    '    Public bgSub As New BGSubtract_Basics
    '    Public Sub New()
    '        labels(3) = "Stable (non-zero) Depth"
    '        desc = "Collect X frames, compute stable depth using the BGR and Depth image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        If standaloneTest() Then src = task.depthRGB
    '        bgSub.Run(src)
    '        dst2 = bgSub.dst2
    '        dst3 = Not bgSub.dst2
    '        labels(2) = "Unstable Depth" + " using " + bgSub.options.methodDesc + " method"
    '        dst3.SetTo(0, task.noDepthMask)
    '    End Sub
    'End Class





    Public Class XR_Depth_Median : Inherits TaskParent
        Dim median As New Math_Median_CDF
        Public Sub New()
            median.rangeMax = task.MaxZmeters
            median.rangeMin = 0
            desc = "Divide the depth image ahead and behind the median."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            median.Run(task.pcSplit(2))

            Dim mask As Mat
            mask = task.pcSplit(2).LessThan(median.medianVal)
            task.pcSplit(2).CopyTo(dst2, mask)

            dst2.SetTo(0, task.noDepthMask)

            labels(2) = "Median Depth < " + median.medianVal.ToString(fmt1)

            dst3.SetTo(0)
            task.depthRGB.CopyTo(dst3, Not mask)
            dst3.SetTo(0, task.noDepthMask)
            labels(3) = "Median Depth > " + median.medianVal.ToString(fmt1)
        End Sub
    End Class






    Public Class XR_Depth_SmoothingMat : Inherits TaskParent
        Dim options As New Options_Depth
        Public Sub New()
            labels(3) = "Depth pixels after smoothing"
            desc = "Use depth rate of change to smooth the depth values in close range"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Static lastDepth As Mat = task.pcSplit(2)

            If standaloneTest() Then src = task.pcSplit(2)
            Dim rect = If(task.drawRect.Width <> 0, task.drawRect, New cv.Rect(0, 0, src.Width, src.Height))

            Subtract(lastDepth, task.pcSplit(2), dst2)

            Threshold(dst2, dst2, options.mmThreshold, 0, ThresholdTypes.TozeroInv)
            Threshold(dst2, dst2, -options.mmThreshold, 0, ThresholdTypes.Tozero)
            Add(task.pcSplit(2), dst2, dst3)
            lastDepth = task.pcSplit(2)

            labels(2) = "Smoothing Mat: range to " + CStr(task.MaxZmeters) + " meters"
        End Sub
    End Class





    Public Class XR_Depth_Smoothing : Inherits TaskParent
        Dim smooth As New XR_Depth_SmoothingMat
        Dim reduction As New Reduction_Basics
        Public reducedDepth As New Mat
        Public mats As New Mat_4to1
        Public colorize As New XR_Depth_ColorMap
        Public Sub New()
            labels(3) = "Mask of depth that is smooth"
            desc = "This attempt to get the depth data to 'calm' down is not working well enough to be useful - needs more work"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            smooth.Run(task.pcSplit(2))
            Dim input As New Mat
            Normalize(smooth.dst2, input, 0, 255, NormTypes.MinMax)
            input.ConvertTo(mats.mat(0), MatType.CV_8UC1)
            Dim tmp As New Mat
            Add(smooth.dst3, smooth.dst2, tmp)
            Normalize(tmp, mats.mat(1), 0, 255, NormTypes.MinMax)

            reduction.Run(task.pcSplit(2))
            reduction.dst2.ConvertTo(reducedDepth, MatType.CV_32F)
            colorize.Run(reducedDepth)
            dst2 = colorize.dst2
            mats.Run(emptyMat)
            dst3 = mats.dst2
            labels(2) = smooth.labels(2)
        End Sub
    End Class







    Public Class XR_Depth_HolesOverTime : Inherits TaskParent
        Dim images As New List(Of Mat)
        Public Sub New()
            dst0 = New Mat(dst0.Size(), MatType.CV_8U, Scalar.All(0))
            dst1 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            labels(3) = "Latest hole mask"
            desc = "Integrate memory holes over time to identify unstable depth"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then
                images.Clear()
                dst0.SetTo(0)
            End If

            dst3 = task.noDepthMask
            Threshold(dst3, dst1, 0, 1, ThresholdTypes.Binary)
            images.Add(dst1)

            dst0 += dst1
            Threshold(dst0, dst2, 0, 255, ThresholdTypes.Binary)

            labels(2) = "Depth holes integrated over the past " + CStr(images.Count) + " images"
            If images.Count >= task.fOptions.FrameHistoryCount.Value Then
                dst0 -= images(0)
                images.RemoveAt(0)
            End If
        End Sub
    End Class






    Public Class XR_Depth_Holes : Inherits TaskParent
        Dim element As New Mat
        Public Sub New()
            If sliders.Setup(traceName) Then
                sliders.setupTrackBar("Amount of dilation of borderMask", 1, 10, 1)
                sliders.setupTrackBar("Amount of dilation of holeMask", 0, 10, 0)
            End If
            labels(3) = "Shadow Edges (use sliders to expand)"
            element = GetStructuringElement(MorphShapes.Rect, New Size(5, 5))
            desc = "Identify holes in the depth image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static borderSlider = OptionParent.FindSlider("Amount of dilation of borderMask")
            Static holeSlider = OptionParent.FindSlider("Amount of dilation of holeMask")
            Dim _thr2 As New Mat
            Threshold(task.pcSplit(2), _thr2, 0.01, 255, ThresholdTypes.BinaryInv)
            ConvertScaleAbs(_thr2, dst2, 255)
            Dilate(dst2, dst2, element, Nothing, holeSlider.Value)
            Dilate(dst2, dst3, element, Nothing, borderSlider.Value)
            dst3 = dst3 Xor dst2
            If standaloneTest() Then task.depthRGB.CopyTo(dst3, dst3)
        End Sub
    End Class






    Public Class XR_Depth_Dilate : Inherits TaskParent
        Dim dilate As New Dilate_Basics
        Public Sub New()
            desc = "Dilate the depth data to fill holes."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dilate.Run(task.pcSplit(2))
            dst2 = dilate.dst2
        End Sub
    End Class






    Public Class XR_Depth_ForegroundHead : Inherits TaskParent
        Dim fgnd As New XR_Depth_ForegroundBlob
        Public trustedRect As cv.Rect
        Public trustworthy As Boolean
        Dim kalman As New Kalman_Basics
        Public Sub New()
            labels(2) = "Blue is current, red is kalman, green is trusted"
            desc = "Use XR_Depth_Foreground to find the foreground blob.  Then find the probable head of the person in front of the camera."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fgnd.Run(src)

            trustworthy = False
            If CountNonZero(fgnd.dst2) And fgnd.maxIndex >= 0 Then
                Dim rectSize = 50
                If src.Width > 1000 Then rectSize = 250
                Dim xx = fgnd.blobLocation(fgnd.maxIndex).X - rectSize / 2
                Dim yy = fgnd.blobLocation(fgnd.maxIndex).Y
                If xx < 0 Then xx = 0
                If xx + rectSize / 2 > src.Width Then xx = src.Width - rectSize
                CvtColor(fgnd.dst2, dst2, ColorConversionCodes.GRAY2BGR)

                kalman.kInput = {xx, yy, rectSize, rectSize}
                kalman.Run(emptyMat)
                Dim nextRect = New cv.Rect(xx, yy, rectSize, rectSize)
                Dim kRect = New cv.Rect(kalman.kOutput(0), kalman.kOutput(1), kalman.kOutput(2), kalman.kOutput(3))
                Rectangle(dst2, kRect, Scalar.Red, 2)
                Rectangle(dst2, nextRect, Scalar.Blue, 2)
                If Math.Abs(kRect.X - nextRect.X) < rectSize / 4 And Math.Abs(kRect.Y - nextRect.Y) < rectSize / 4 Then
                    trustedRect = ValidateRect(kRect)
                    trustworthy = True
                    Rectangle(dst2, trustedRect, Scalar.Green, 5)
                End If
            End If
        End Sub
    End Class





    Public Class XR_Depth_RGBShadow : Inherits TaskParent
        Public Sub New()
            desc = "Merge the BGR and Depth Shadow"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = src
            dst2.SetTo(0, task.noDepthMask)
        End Sub
    End Class






    'Public Class XR_Depth_BGSubtract : Inherits TaskParent
    '    Dim bgSub As New BGSubtract_Basics
    '    Public Sub New()
    '        labels = {"", "", "Latest task.noDepthMask", "BGSubtract output for the task.noDepthMask"}
    '        desc = "Create a mask for the missing depth across multiple frame"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        dst2 = task.noDepthMask

    '        bgSub.Run(dst2)
    '        dst3 = bgSub.dst2
    '    End Sub
    'End Class






    Public Class XR_Depth_MaxMask : Inherits TaskParent
        Dim contour As New Contour_Regions
        Public Sub New()
            labels = {"", "", "Depth that is too far", "Contour of depth that is too far..."}
            desc = "Display the task.depthClippedMask and its contour containing depth that is greater than maxdepth (global setting)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = src

            dst2.SetTo(white, task.depthClippedMask)
            contour.Run(task.depthClippedMask)
            dst3.SetTo(0)
            For Each c In contour.tourList
                Dim hull = ConvexHull(c, True).ToList
                DrawTour(dst3, hull, white, -1)
            Next
        End Sub
    End Class







    Public Class XR_Depth_ForegroundOverTime : Inherits TaskParent
        Dim options As New Options_ForeGround
        Dim fore As New XR_Depth_Foreground
        Dim contours As New Contour_LargestSimple
        Dim lastFrames As New List(Of Mat)
        Public Sub New()
            labels = {"", "", "Foreground objects", "Edges for the Foreground Objects"}
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            dst3 = New Mat(dst3.Size(), MatType.CV_8U, Scalar.All(0))
            task.fOptions.FrameHistoryCount.Value = 5
            desc = "Create a fused foreground mask over x number of frames (task.fOptions.FrameHistoryCount.Value )"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If task.optionsChanged Then lastFrames.Clear()

            fore.Run(src)
            lastFrames.Add(fore.dst3)
            dst2.SetTo(0)
            For Each m In lastFrames
                dst2 += m
            Next
            If lastFrames.Count >= task.fOptions.FrameHistoryCount.Value Then lastFrames.RemoveAt(0)

            contours.Run(dst2)
            dst2.SetTo(0)
            dst3.SetTo(0)
            For Each ctr In contours.allContours
                If ctr.Length >= options.minSizeContour Then
                    DrawTour(dst2, ctr.ToList, white, -1)
                    DrawTour(dst3, ctr.ToList, white)
                End If
            Next
        End Sub
    End Class





    Public Class XR_Depth_ForegroundBlob : Inherits TaskParent
        Dim options As New Options_ForeGround
        Public blobLocation As New List(Of cv.Point)
        Public maxIndex As Integer
        Public Sub New()
            labels(2) = "Mask for the largest foreground blob"
            desc = "Use InRange to define foreground and find the largest blob in the foreground"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            InRange(task.pcSplit(2), 0.01, options.maxForegroundDepthInMeters, dst2)
            dst3 = dst2.Clone

            ' find the largest blob and use that to define the foreground object.
            Dim blobSize As New List(Of Integer)
            blobLocation.Clear()

            For y = 0 To dst2.Height - 1
                For x = 0 To dst2.Width - 1
                    Dim nextByte = dst2.Get(Of Byte)(y, x)
                    If nextByte <> 0 Then
                        Dim count = FloodFill(dst2, New cv.Point(x, y), 0)
                        If count > 10 Then
                            blobSize.Add(count)
                            blobLocation.Add(New cv.Point(x, y))
                        End If
                    End If
                Next
            Next
            If blobSize.Count > 0 Then
                Dim maxBlob As Integer
                maxIndex = -1
                For i = 0 To blobSize.Count - 1
                    If maxBlob < blobSize(i) Then
                        maxBlob = blobSize(i)
                        maxIndex = i
                    End If
                Next
                FloodFill(dst3, blobLocation(maxIndex), 250)
                InRange(dst3, 250, 250, dst2)
                dst2.SetTo(0, task.noDepthMask)
                labels(3) = "Mask of all depth pixels < " + options.maxForegroundDepthInMeters.ToString("0.0") + "m"
            End If
        End Sub
    End Class






    Public Class XR_Depth_Foreground : Inherits TaskParent
        Dim options As New Options_ForeGround
        Dim contours As New Contour_LargestSimple
        Public Sub New()
            labels(2) = "Foreground objects"
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            dst3 = New Mat(dst3.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Create a mask for the objects in the foreground"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Threshold(task.pcSplit(2), dst1, options.maxForegroundDepthInMeters, 255, ThresholdTypes.BinaryInv)
            ConvertScaleAbs(dst1, dst1)
            dst1.SetTo(0, task.noDepthMask)

            contours.Run(dst1)
            dst2.SetTo(0)
            dst3.SetTo(0)
            For Each ctr In contours.allContours
                If ctr.Length >= options.minSizeContour Then
                    DrawTour(dst2, ctr.ToList, white, -1)
                    DrawTour(dst3, ctr.ToList, white)
                End If
            Next
        End Sub
    End Class




    Public Class XR_Depth_Regions : Inherits TaskParent
        Public classCount As Integer = 5
        Public Sub New()
            desc = "Separate the scene into a specified number of regions by depth"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Threshold(task.pcSplit(2), dst1, task.MaxZmeters, task.MaxZmeters, ThresholdTypes.Binary)
            dst0 = (task.pcSplit(2) / task.MaxZmeters) * 255 / classCount
            dst0.ConvertTo(dst2, MatType.CV_8U)
            dst2.SetTo(0, task.noDepthMask)

            If standaloneTest() Then dst3 = ApplyPal(dst2)
            labels(2) = CStr(classCount) + " regions defined in the depth data"
        End Sub
    End Class





    Public Class XR_Depth_Colorizer_VB : Inherits TaskParent
        Dim nearColor = Scalar.Yellow
        Dim farColor = Scalar.Blue
        Public Sub New()
            desc = "Colorize the depth based on the near and far colors."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            dst2.SetTo(0)
            For y = 0 To src.Rows - 1
                For x = 0 To src.Cols - 1
                    Dim pixel = src.Get(Of Single)(y, x)
                    If pixel > 0 And pixel <= task.MaxZmeters Then
                        Dim t = pixel / task.MaxZmeters
                        Dim color = New Vec3b(((1 - t) * nearColor(0) + t * farColor(0)),
                                                  ((1 - t) * nearColor(1) + t * farColor(1)),
                                                  ((1 - t) * nearColor(2) + t * farColor(2)))
                        dst2.Set(Of Vec3b)(y, x, color)
                    End If
                Next
            Next
        End Sub
    End Class




    Public Class XR_Depth_PunchIncreasing : Inherits TaskParent
        Public depth As New XR_Depth_PunchDecreasing
        Public Sub New()
            depth.Increasing = True
            desc = "Identify where depth is increasing - retreating from the camera."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            depth.Run(src)
            dst2 = depth.dst2
        End Sub
    End Class




    Public Class XR_Depth_PunchDecreasing : Inherits TaskParent
        Public Increasing As Boolean
        Dim fore As New XR_Depth_Foreground
        Public Sub New()
            If sliders.Setup(traceName) Then sliders.setupTrackBar("Threshold in millimeters", 0, 1000, 8)
            dst1 = New Mat(dst1.Size(), MatType.CV_32F, Scalar.All(0))
            desc = "Identify where depth is decreasing - coming toward the camera."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fore.Run(src)
            dst1.SetTo(0)
            task.pcSplit(2).CopyTo(dst1, fore.dst2)

            Static lastDepth As Mat = dst1
            Static mmSlider = OptionParent.FindSlider("Threshold in millimeters")
            Dim mmThreshold = mmSlider.Value / 1000
            If Increasing Then
                Subtract(dst1, lastDepth, dst2)
            Else
                Subtract(lastDepth, dst1, dst2)
            End If
            Threshold(dst2, dst2, mmThreshold, 0, ThresholdTypes.Tozero)
            Threshold(dst2, dst2, 0, 255, ThresholdTypes.Binary)
            lastDepth = dst1.Clone
        End Sub
    End Class





    Public Class XR_Depth_Contour : Inherits TaskParent
        Dim contour As New Contour_Regions
        Public Sub New()
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            labels(2) = "task.depthMask contour"
            desc = "Create and display the task.depthMask output as a contour."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contour.Run(task.depthmask)

            dst2.SetTo(0)
            For Each tour In contour.tourList
                DrawTour(dst2, tour.ToList, 255, -1)
            Next
        End Sub
    End Class






    Public Class XR_Depth_StableAverage : Inherits TaskParent
        Dim dAvg As New DepthColorizer_Mean
        Dim extrema As New XR_Depth_StableMinMax
        Public Sub New()
            OptionParent.findRadio("Use farthest distance").Checked = True
            desc = "Use XR_Depth_StableMinMax to remove the artifacts from the depth averaging"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static unchangedRadio = OptionParent.findRadio("Use unchanged depth input")
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)
            extrema.Run(src)

            If unchangedRadio.checked Then
                dst2 = extrema.dst2
                dst3 = extrema.dst3
            Else
                dAvg.Run(extrema.dst3)
                dst2 = dAvg.dst2
                dst3 = dAvg.dst3
            End If
        End Sub
    End Class





    Public Class XR_Depth_StableMinMax : Inherits TaskParent
        Public dMin As New StableDepth_Basics
        Public dMax As New StableDepth_Max
        Public options As New Options_MinMaxNone
        Public Sub New()
            labels(2) = "Depth map colorized"
            labels(3) = "32-bit StableDepth"
            desc = "To reduce z-Jitter, use the closest or farthest cv.Point as long as the camera is stable"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Type <> MatType.CV_32FC1 Then src = task.pcSplit(2)
            If task.optionsChanged Then dst3 = task.pcSplit(2)

            If options.useMax Then
                dMax.Run(src)
                dst3 = dMax.pcsplit(2)
                dst2 = dMax.dst2
            ElseIf options.useMin Then
                dMin.Run(src)
                dst3 = dMin.pcSplit(2)
                dst2 = dMin.dst2
            ElseIf options.useNone Then
                dst3 = task.pcSplit(2)
                dst2 = task.depthRGB
            End If
        End Sub
    End Class





    Public Class XR_Depth_Flatland : Inherits TaskParent
        Dim options As New Options_FlatLand
        Public Sub New()
            labels(3) = "Grayscale version"
            desc = "Attempt to stabilize the depth image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.depthRGB / options.reductionFactor
            dst2 *= options.reductionFactor
            CvtColor(dst2, dst3, ColorConversionCodes.BGR2GRAY)
            CvtColor(dst3, dst3, ColorConversionCodes.GRAY2BGR)
        End Sub
    End Class






    Public Class XR_Depth_MinMaxNone : Inherits TaskParent
        Public options As New Options_MinMaxNone
        Dim filtered As Integer
        Public Sub New()
            desc = "To reduce z-Jitter, use the closest or farthest cv.Point as long as the camera is stable"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            Dim splitMats() As Mat
            If src.Type = MatType.CV_32FC3 Then splitMats = Split(src) Else splitMats = task.pcSplit

            If heartbeatX() Then
                dst3 = splitMats(2)
                filtered = 0
            End If
            labels(2) = "Point cloud unchanged"
            If options.useMax Then
                labels(2) = "Point cloud maximum values at each pixel"
                Max(splitMats(2), dst3, splitMats(2))
            End If
            If options.useMin Then
                labels(2) = "Point cloud minimum values at each pixel"
                Dim saveMat = splitMats(2).Clone
                Min(splitMats(2), dst3, splitMats(2))
                Dim mask As New Mat
                InRange(splitMats(2), 0, 0.1, mask)
                saveMat.CopyTo(splitMats(2), mask)
            End If
            Merge(splitMats, dst2)
            dst3 = splitMats(2)
            filtered += 1
            labels(2) += " after " + CStr(filtered) + " images"
        End Sub
    End Class






    Public Class XR_Depth_InfinityCheck : Inherits TaskParent
        Public Sub New()
            desc = "Check the pointcloud depth for infinities"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static plane As Integer = 0
            Static warnings As New List(Of String)
            Static infWarnings As Integer
            If heartbeatLTX() Then
                plane += 1
                If plane > 2 Then plane = 0
            End If

            If task.gOptions.DebugCheckBox.Checked Then
                Dim mask As New Mat
                InRange(task.pcSplit(plane), -100, 100, mask)
                task.pcSplit(plane).SetTo(0, Not mask)
            End If

            Dim infCount As Integer
            For y = 0 To task.pcSplit(plane).Rows - 1
                For x = 0 To task.pcSplit(plane).Cols - 1
                    Dim val = task.pcSplit(plane).Get(Of Single)(y, x)
                    If Single.IsInfinity(val) Or Single.IsNegativeInfinity(val) Then infCount += 1
                Next
            Next
            dst2 = task.pcSplit(plane)
            Dim planeName = Choose(plane + 1, "X ", "Y ", "Z ")
            labels(2) = CStr(infCount) + " infinite values encountered in the " + planeName + " plane"

            Dim mm = GetMinMax(task.pcSplit(plane))
            labels(3) = "min val = " + CStr(mm.minVal) + " max val = " + CStr(mm.maxVal)
            If infCount > 0 Then
                infWarnings += 1
                warnings.Add(labels(2) + " " + labels(3))
                If warnings.Count > 20 Then warnings.RemoveAt(0)
            End If

            strOut = "Infinity count was not corrected " + vbCrLf
            For i = 0 To warnings.Count - 1
                strOut += warnings(i) + vbCrLf
            Next
            strOut += CStr(infWarnings) + " warnings encountered."
            SetTrueText(strOut, 3)
        End Sub
    End Class





    Public Class XR_Depth_ColorizerOld : Inherits TaskParent
        Dim customColorMap As Mat
        Dim gColor As New Gradient_Color
        Public Sub New()
            desc = "Use a palette to display depth from the raw depth data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' couldn't do this in the constructor because it uses Gradient_Color and is called in task.
            If customColorMap Is Nothing Then
                gColor.gradientWidth = 255
                gColor.Run(src)
                customColorMap = Mat.FromPixelData(256, 1, MatType.CV_8UC3, gColor.gradient.Data())
                customColorMap.Set(Of Vec3b)(0, 0, black.ToVec3b)
            End If
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)
            Dim depthNorm As Mat = (src * 255 / task.MaxZmeters)
            depthNorm.ConvertTo(depthNorm, MatType.CV_8U)
            ApplyColorMap(depthNorm, dst2, customColorMap)
        End Sub
    End Class






    Public Class XR_Depth_CellTiers : Inherits TaskParent
        Public valley As New HistValley_Count
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Find the number of valleys (tiers) in a RedCloud cell."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            valley.standaloneFlag = standalone
            For i = 0 To Math.Min(10, task.redC.rcList.Count - 1)
                Dim rc = task.redC.rcList(i)
                Dim depthData = task.pcSplit(2)(rc.rect).Clone
                depthData.SetTo(0, Not rc.mask)

                valley.Run(depthData)
                If i = task.gOptions.DebugSlider.Value And standalone Then
                    dst3 = valley.dst2.Clone
                    labels(3) = valley.strOut
                    task.clickPoint = rc.maxDist
                    SetTrueText(task.redC.strOut, 3)
                End If
                If heartbeatX() Then
                    If valley.classCount <= 1 Then
                        SetTrueText(CStr(valley.classCount) + " class", rc.maxDist)
                    Else
                        SetTrueText(CStr(valley.classCount) + " classes", rc.maxDist)
                    End If
                End If
            Next

            Static saveTrueText As New List(Of TrueText)
            If heartbeatX() Then saveTrueText = New List(Of TrueText)(trueData)
            trueData = New List(Of TrueText)(saveTrueText)
        End Sub
    End Class





    Public Class XR_Depth_MinMaxToVoronoi : Inherits TaskParent
        Dim bricks As New Brick_Basics
        Dim kalman As New Kalman_Basics
        Public Sub New()
            ReDim kalman.kInput(task.grid.rects.Count * 4 - 1)
            labels = {"", "", "red is min distance, blue is max distance", "Voronoi representation of min cv.Point (only) for each cell."}
            desc = "Find min and max depth in each roi and create a voronoi representation using the min and max points."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)
            Dim subdiv As New Subdiv2D(New cv.Rect(0, 0, src.Width, src.Height))

            dst1 = src.Clone()
            dst1.SetTo(white, task.grid.mask)
            For Each brick In bricks.brickList
                Dim pt = brick.mm.minLoc
                subdiv.Insert(pt + brick.rect.TopLeft)
                Circle(dst1(brick.rect), brick.mm.minLoc, task.DotSize, Scalar.Red, -1, task.lineType)
                Circle(dst1(brick.rect), brick.mm.maxLoc, task.DotSize, Scalar.Blue, -1, task.lineType)
            Next

            If task.optionsChanged Then dst2 = dst1.Clone Else dst1.CopyTo(dst2, task.motion.mask)

            Dim facets = New Point2f()() {Nothing}
            Dim centers() As Point2f = Nothing
            subdiv.GetVoronoiFacetList(New List(Of Integer)(), facets, centers)

            Dim ifacet() As cv.Point
            Dim ifacets = New cv.Point()() {Nothing}

            For i = 0 To facets.Length - 1
                ReDim ifacet(facets(i).Length - 1)
                For j = 0 To facets(i).Length - 1
                    ifacet(j) = New cv.Point(Math.Round(facets(i)(j).X), Math.Round(facets(i)(j).Y))
                Next
                ifacets(0) = ifacet
                FillConvexPoly(dst3, ifacet, task.scalarColors(i Mod task.scalarColors.Length), task.lineType)
                Polylines(dst3, ifacets, True, Scalar.Black, task.lineWidth, task.lineType, 0)
            Next
        End Sub
    End Class




    Public Class XR_Depth_WorldXYMT : Inherits TaskParent
        Dim bricks As New Brick_Basics
        Public depthUnitsMeters = False
        Public Sub New()
            labels(3) = "dst3 = pointcloud"
            desc = "Create OpenGL cv.Point cloud from depth data (slow)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)
            If src.Type <> MatType.CV_32FC1 Then src = task.pcSplit(2)

            dst3 = New Mat(src.Size(), MatType.CV_32FC3, 0)
            If depthUnitsMeters = False Then src = (src * 0.001).ToMat
            Dim multX = task.pointCloud.Width / src.Width
            Dim multY = task.pointCloud.Height / src.Height
            For Each roi In task.grid.rects
                Dim xy As New Point3f
                For y = roi.Y To roi.Y + roi.Height - 1
                    For x = roi.X To roi.X + roi.Width - 1
                        xy.X = x * multX
                        xy.Y = y * multY
                        xy.Z = src.Get(Of Single)(y, x)
                        If xy.Z <> 0 Then
                            Dim xyz = Cloud_Basics.worldCoordinates(xy)
                            dst3.Set(Of Point3f)(y, x, xyz)
                        End If
                    Next
                Next
            Next
            SetTrueText("OpenGL data prepared.")
        End Sub
    End Class





    Public Class XR_Depth_World : Inherits TaskParent
        Dim template As New Math_Intrinsics
        Dim colorizer As New DepthColorizer_VB
        Public Sub New()
            labels = {"", "", "Merged templates and depth32f - should be similar to upper right image", ""}
            desc = "Build the (approximate) cv.Point cloud using camera intrinsics - see CameraOakD.vb for comparable calculations"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            Multiply(template.dst2, src, dst0)
            dst0 *= Scalar.All(1 / task.calibData.leftIntrinsics.fx)

            Multiply(template.dst3, src, dst1)
            dst1 *= Scalar.All(1 / task.calibData.leftIntrinsics.fy)

            Merge({dst0, dst1, src}, dst2)
            colorizer.Run(dst2)
            dst3 = colorizer.dst2
        End Sub
    End Class






    Public Class XR_Depth_StableMaxMotion : Inherits TaskParent
        Public stableMax As Mat
        Dim colorize As New DepthColorizer_VB
        Dim pcMotion As New Motion_CloudPixel
        Public Sub New()
            desc = "Accumulate the farthest depth value at each pixel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pcMotion.Run(emptyMat)
            If task.optionsChanged Then stableMax = task.pcSplit(2).Clone

            task.pcSplit(2).CopyTo(stableMax, pcMotion.dst2)
            Max(task.pcSplit(2), stableMax, stableMax)

            colorize.Run(stableMax)
            dst2 = colorize.dst2
        End Sub
    End Class





    Public Class XR_Depth_StableMinMotion : Inherits TaskParent
        Public stableMin As Mat
        Dim colorize As New DepthColorizer_VB
        Dim pcMotion As New Motion_CloudPixel
        Public Sub New()
            labels = {"", "", "InRange depth with low quality depth removed.", "Motion in the BGR image. Depth updated in rectangle."}
            desc = "Accumulate the farthest depth value at each pixel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pcMotion.Run(emptyMat)
            If task.optionsChanged Then
                stableMin = task.pcSplit(2).Clone
                dst1 = stableMin.Clone
            End If

            Static lastDepthMask As Mat = task.noDepthMask.Clone
            task.pcSplit(2).CopyTo(stableMin, lastDepthMask) ' preserve depth where there was no depth last frame.
            task.pcSplit(2).CopyTo(stableMin, pcMotion.dst2)

            Min(task.pcSplit(2), stableMin, stableMin)

            colorize.Run(stableMin)
            dst2 = colorize.dst2

            lastDepthMask = task.noDepthMask.Clone
        End Sub
    End Class






    Public Class XR_Depth_StableMax : Inherits TaskParent
        Public stableDepth As Mat
        Dim colorize As New DepthColorizer_VB
        Public Sub New()
            labels(2) = "Collected maximum values at each depth pixel.  Updated using RGB motion."
            desc = "Stabilize the depth data by updating the depth with the maximum value."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static maxDepth As Mat = task.pcSplit(2).Clone
            If heartbeatX() Then
                maxDepth = task.pcSplit(2).Clone
            Else
                task.pcSplit(2).CopyTo(maxDepth, task.motion.mask)
                maxDepth.CopyTo(task.pcSplit(2), task.noDepthMask)
                Min(task.pcSplit(2), maxDepth, maxDepth)
            End If

            colorize.Run(maxDepth)
            dst2 = colorize.dst2

            stableDepth = maxDepth
        End Sub
    End Class






    Public Class XR_Depth_StableMin : Inherits TaskParent
        Public stableDepth As Mat
        Dim colorize As New DepthColorizer_VB
        Public Sub New()
            labels(2) = "Collected minimum values at each depth pixel.  Updated using RGB motion."
            desc = "Stabilize the depth data by updating the depth with the minimum value."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static minDepth As Mat = task.pcSplit(2).Clone
            If heartbeatX() Then
                minDepth = task.pcSplit(2).Clone
            Else
                task.pcSplit(2).CopyTo(minDepth, task.motion.mask)
                minDepth.CopyTo(task.pcSplit(2), task.noDepthMask)
                Min(task.pcSplit(2), minDepth, minDepth)
            End If

            colorize.Run(minDepth)
            dst2 = colorize.dst2

            stableDepth = minDepth
        End Sub
    End Class





    Public Class XR_Depth_TiersOld : Inherits TaskParent
        Public classCount As Integer
        Dim options As New Options_DepthTiers
        Public Sub New()
            desc = "Create a reduced image of the depth data to define tiers of similar values"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)
            dst1 = (src * 100 / options.cmPerTier).ToMat
            dst1.ConvertTo(dst2, MatType.CV_8U)

            Dim mm = GetMinMax(src)
            If Not Single.IsInfinity(mm.minVal) And Not Single.IsInfinity(mm.maxVal) Then
                If mm.maxVal < 1000 And mm.minVal < 1000 Then
                    classCount = (mm.maxVal - mm.minVal) * 100 / options.cmPerTier + 1
                End If
            End If

            dst3 = ApplyPal(dst2)
            labels(2) = $"{classCount} regions found."
        End Sub
    End Class





    Public Class XR_Depth_TierCount : Inherits TaskParent
        Public valley As New HistValley_Depth1
        Public classCount As Integer
        Dim kValues As New List(Of Integer)
        Public Sub New()
            labels = {"", "Histogram of the depth data with instantaneous valley lines", "", ""}
            desc = "Determine the 'K' value for the best number of clusters for the depth"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            valley.Run(src)
            dst2 = valley.dst2

            kValues.Add(valley.valleyOrder.Count)

            classCount = CInt(kValues.Average)
            If kValues.Count > task.fOptions.FrameHistoryCount.Value * 10 Then kValues.RemoveAt(0)

            SetTrueText("'K' value = " + CStr(classCount) + " after averaging.  Instanteous value = " +
                        CStr(valley.valleyOrder.Count), 3)
            labels(2) = "There are " + CStr(classCount)
        End Sub
    End Class




    Public Class XR_Depth_ReliableLines1 : Inherits TaskParent
        Dim rightPoints As New List(Of cv.Point)
        Dim bricks As New Brick_Basics
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            desc = "Find the lines that are consistent in both the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)

            If task.Settings.cameraName.StartsWith("StereoLabs") = False Then
                SetTrueText("The " + traceName + " algorithm is currently only working for StereoLabs cameras.")
                Exit Sub
            End If
            dst2 = src
            CvtColor(task.rightView, dst3, ColorConversionCodes.GRAY2BGR) ' so we can show the red line...

            Dim count As Integer
            Dim lastPoints As New List(Of cv.Point)(rightPoints)
            rightPoints.Clear()
            For Each lp In task.lines.lpList
                Dim p1GridIndex = task.grid.map.Get(Of Integer)(lp.p1.Y, lp.p1.X)
                Dim p2GridIndex = task.grid.map.Get(Of Integer)(lp.p2.Y, lp.p2.X)
                Dim brick1 = bricks.brickList(p1GridIndex)
                Dim brick2 = bricks.brickList(p2GridIndex)
                Line(dst2, lp.p1, lp.p2, lp.color, task.lineWidth + 1, task.lineType)

                Dim p1 = lp.p1 ' avoid updating list of lines.
                Dim p2 = lp.p2
                If brick1.depth > 0 And brick2.depth > 0 Then
                    p1.X -= task.calibData.baseline * task.calibData.leftIntrinsics.fx / brick1.depth
                    p2.X -= task.calibData.baseline * task.calibData.leftIntrinsics.fx / brick2.depth

                    Dim pt1 = New cv.Point(CInt(p1.X), CInt(p1.Y))
                    Dim pt2 = New cv.Point(CInt(p2.X), CInt(p2.Y))

                    Dim found1 = rightPoints.Contains(pt1)
                    Dim found2 = rightPoints.Contains(pt2)

                    If found1 = False Then rightPoints.Add(pt1)
                    If found2 = False Then rightPoints.Add(pt2)

                    If found1 And lastPoints.Contains(pt1) And found2 And lastPoints.Contains(pt2) Then
                        Line(dst3, p1, p2, lp.color, task.lineWidth + 1, task.lineType)
                        rightPoints.Add(p1)
                        rightPoints.Add(p2)
                    Else
                        count += 1
                    End If
                Else
                    count += 1
                End If
            Next

            If heartbeatX() Then
                labels(2) = task.lines.labels(2)
                labels(3) = CStr(count) + " were not consistently present after translation."
            End If
        End Sub
    End Class





    Public Class XR_Depth_ReliableLines : Inherits TaskParent
        Dim linesLR As New LeftRight_Lines
        Dim knn As New KNN_Basics
        Dim pTest As New Math_CrossProduct2D
        Public Sub New()
            desc = "Find the lines that are consistent in both the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            linesLR.Run(emptyMat)
            CvtColor(linesLR.dst2, dst2, ColorConversionCodes.GRAY2BGR)
            For Each lp In linesLR.rightList
                Line(dst2, lp.p1, lp.p2, task.scalarColors(lp.index Mod 256), task.lineWidth, LineTypes.AntiAlias)
            Next
            labels(2) = linesLR.labels(2)

            knn.queries.Clear()
            For Each lp In linesLR.leftList
                knn.queries.Add(New Point2f(lp.angle, lp.slope))
            Next

            knn.trainInput.Clear()
            For Each lp In linesLR.rightList
                knn.trainInput.Add(New Point2f(lp.angle, lp.slope))
            Next

            If knn.queries.Count = 0 Or knn.trainInput.Count = 0 Then Exit Sub
            knn.Run(emptyMat)

            dst3.SetTo(0)
            Dim count As Integer
            For i = 0 To knn.result.GetLength(0) - 1
                pTest.lp1 = linesLR.leftList(i)
                pTest.lp2 = linesLR.rightList(knn.result(i, 0))

                pTest.Run(emptyMat)
                If pTest.parallelResult Then
                    Line(dst3, pTest.lp2.p1, pTest.lp2.p2, task.scalarColors(pTest.lp2.index Mod 256), task.lineWidth, LineTypes.AntiAlias)
                    count += 1
                End If
            Next
            labels(3) = "There were " + CStr(count) + " lines that appear parallel using the cross product"
        End Sub
    End Class





    Public Class XR_Depth_InRange : Inherits TaskParent
        Dim contours As New Contour_LargestSimple
        Public classCount As Integer = 1
        Public Sub New()
            labels = {"", "", "Looks empty! But the values are there - 0 to classcount.  Run standaloneTest() to see the palette output for this", "Edges between the depth regions."}
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst3 = New Mat(dst0.Size(), MatType.CV_8U)
            desc = "Create the selected number of depth ranges "
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim regMats As New List(Of Mat)
            Dim numRegions = 10
            Dim depthPerRegion = 0.5 ' half meter per tier.
            For i = 0 To numRegions - 1
                Dim upperBound = (i + 1) * depthPerRegion
                Dim lowerBound = i * depthPerRegion
                If i = numRegions - 1 Then upperBound = task.MaxZmeters
                Dim regMat As New Mat
                InRange(task.pcSplit(2), lowerBound, upperBound, regMat)
                regMats.Add(regMat)
            Next
            'regMats(0).SetTo(0, task.noDepthMask)

            dst2 = New Mat(dst0.Size(), MatType.CV_8U, Scalar.All(0))
            classCount = 1
            Dim minSizeContour = 20
            For i = 0 To regMats.Count - 1
                contours.Run(regMats(i))
                For Each ctr In contours.allContours
                    If ctr.Length >= minSizeContour Then
                        DrawTour(dst2, ctr.ToList, classCount, -1)
                        classCount += 1
                    End If
                Next
            Next

            dst0 = src.Clone
            dst0.SetTo(white, dst3)

            If standaloneTest() Then dst2 = ApplyPal(dst2)
            labels(2) = classCount.ToString("000") + " regions were found"
        End Sub
    End Class




    Public Class XR_Depth_InRange1 : Inherits TaskParent
        Dim options As New Options_ForeGround
        Dim contours As New Contour_LargestSimple
        Public classCount As Integer = 1
        Public Sub New()
            labels = {"", "", "Looks empty! But the values are there - 0 to classcount.  Run standaloneTest() to see the palette output for this", "Edges between the depth regions."}
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst3 = New Mat(dst0.Size(), MatType.CV_8U)
            desc = "Create the selected number of depth ranges "
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim regMats As New List(Of Mat)
            For i = 0 To options.numberOfRegions - 1
                Dim upperBound = (i + 1) * options.depthPerRegion
                If i = options.numberOfRegions - 1 Then upperBound = 1000
                Dim regMat As New Mat
                InRange(task.pcSplit(2), i * options.depthPerRegion, upperBound, regMat)
                regMats.Add(regMat)
                If i = 0 Then regMats(0).SetTo(0, task.noDepthMask)
            Next

            dst2 = New Mat(dst0.Size(), MatType.CV_8U, Scalar.All(0))
            dst3.SetTo(0)
            classCount = 1
            For i = 0 To regMats.Count - 1
                contours.Run(regMats(i))
                For Each ctr In contours.allContours
                    If ctr.Length >= options.minSizeContour Then
                        DrawTour(dst2, ctr.ToList, classCount, -1)
                        classCount += 1
                        DrawTour(dst3, ctr.ToList, white)
                    End If
                Next
            Next

            dst0 = src.Clone
            dst0.SetTo(white, dst3)

            If standaloneTest() Then dst2 = ApplyPal(dst2)
            labels(2) = classCount.ToString("000") + " regions were found"
        End Sub
    End Class




    Public Class XR_Depth_InRange2 : Inherits TaskParent
        Dim contours As New Contour_LargestSimple
        Public classCount As Integer = 1
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst0.Size(), cv.MatType.CV_8U, 0)
        Public indexMap As New cv.Mat(dst0.Size(), cv.MatType.CV_8U, 0)
        Public Sub New()
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Create the selected number of depth ranges and remove noise level depth."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim numRegions = 10
            Dim depthPerRegion As Integer = task.MaxZmeters / numRegions

            Dim rcMapLast = IDMap.Clone
            Dim rcIndexLast = indexMap.Clone
            Dim rcListLast = New List(Of rcData)(rcList)

            classCount = 1
            IDMap.SetTo(0)
            Dim sortlist As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            For i = 0 To numRegions - 1
                Dim upperBound = (i + 1) * depthPerRegion
                Dim lowerBound = i * depthPerRegion
                If i = numRegions - 1 Then upperBound = task.MaxZmeters
                Dim regMat As New Mat
                InRange(task.pcSplit(2), lowerBound, upperBound, regMat)
                contours.Run(regMat)
                Dim rect As cv.Rect = BoundingRect(contours.bestContour)
                DrawTour(IDMap, contours.bestContour, classCount, -1)
                Dim rc = New rcData(IDMap(rect), rect, classCount) With {.ID = classCount}
                If rc.pixels >= task.minCellSize Then
                    sortlist.Add(rc.pixels, rc)
                    classCount += 1
                End If
            Next

            Dim matched As Integer
            dst1.SetTo(0)
            rcList.Clear()
            rcList.Add(New rcData)
            For i = 0 To sortlist.Values.Count - 1
                Dim rc = sortlist.Values(i)
                Dim index = rcIndexLast.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                If index < rcListLast.Count Then
                    Dim rcLast = rcListLast(index)
                    If rc.motionPixels = 0 Then
                        rc = rcLast
                        rc.age += 1
                        rc.maxDStable = sortlist.Values(i).maxDStable
                    Else
                        rc.ID = rcLast.ID
                        rc.age = rcLast.age + 1
                        rc.maxDStable = rcLast.maxDStable
                    End If
                    If rc.age > 999 Then rc.age = 100
                End If
                dst1(rc.rect).SetTo(rc.ID, rc.mask)

                rc.Index = rcList.Count
                rcList.Add(rc)
            Next
            dst3 = ApplyPal(dst1)

            IDMap.SetTo(0)
            indexMap.SetTo(0)
            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                If rc.age > 1 Then matched += 1
                Circle(dst3, rc.maxDist, task.DotSize, task.highlight, -1)
                SetTrueText(CStr(rc.ID), rc.maxDStable, 3)
                indexMap(rc.rect).SetTo(rc.Index, rc.mask)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next
            dst2 = ApplyPal(IDMap)

            'If standaloneTest() Then
            '    Dim index = IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
            '    If index > 0 Then InRange(dst1, index, index, dst3)
            'End If
            labels(2) = "Regions found: " + CStr(classCount)
            labels(3) = "Regions matched: " + CStr(matched)
        End Sub
    End Class





    Public Class Depth_Outline : Inherits TaskParent
        Dim contour As New Contour_Regions
        Public Sub New()
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            dst3 = New Mat(dst3.Size(), MatType.CV_8U, Scalar.All(0))
            labels(2) = "Contour separating depth from no depth"
            desc = "Create edges in the depth data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standaloneTest() Then src = task.depthmask
            contour.Run(src)

            dst2.SetTo(0)
            For Each tour In contour.tourList
                DrawTour(dst2, tour.ToList, 255, task.lineWidth)
            Next

            If standaloneTest() Then
                If heartbeatX() Then dst3.SetTo(0)
                dst3 = dst3 Or dst2
            End If
        End Sub
    End Class




    Public Class Depth_WorldXYZ : Inherits TaskParent
        Public depthUnitsMeters = False
        Public Sub New()
            labels(3) = "dst3 = pointcloud"
            desc = "Create 32-bit XYZ format from depth data (to slow to be useful.)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32FC1 Then src = task.pcSplit(2)
            If depthUnitsMeters = False Then src = (src * 0.001).ToMat
            dst2 = New Mat(src.Size(), MatType.CV_32FC3, 0)
            Dim xy As New Point3f
            For xy.Y = 0 To dst2.Height - 1
                For xy.X = 0 To dst2.Width - 1
                    xy.Z = src.Get(Of Single)(xy.Y, xy.X)
                    If xy.Z <> 0 Then
                        Dim xyz = Cloud_Basics.worldCoordinates(xy)
                        dst2.Set(Of Point3f)(xy.Y, xy.X, xyz)
                    End If
                Next
            Next
            SetTrueText("OpenGL data prepared and in dst2.", 3)
        End Sub
    End Class





    ' https://docs.opencv.org/4.x/da/d17/group__ximgproc__filters.html
    Public Class Depth_GuidedFilter : Inherits TaskParent
        Dim colorizer As New DepthColorizer_VB
        Public Sub New()
            If sliders.Setup(traceName) Then
                sliders.setupTrackBar("Guided filter radius", 1, 64, 8)
                sliders.setupTrackBar("Guided filter eps X10000", 1, 1000, 100)
            End If
            labels(2) = "Prepared floating-point depth"
            labels(3) = "Colorized guided-filter depth"
            desc = "Cursor.ai: Enhance depth with ximgproc guidedFilter, using the color image as the guide."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static radiusSlider = OptionParent.FindSlider("Guided filter radius")
            Static epsSlider = OptionParent.FindSlider("Guided filter eps X10000")
            Dim radius As Integer = radiusSlider.Value
            Dim eps As Double = epsSlider.Value / 10000.0

            Dim depth32f = task.pcSplit(2).Clone()

            ' Guide is normalized to 0..1 so eps stays on the same scale as the color image.
            Dim guideSrc As Mat = src
            If guideSrc.Channels() <> 3 Then guideSrc = task.color
            Dim guide As New Mat
            guideSrc.ConvertTo(guide, MatType.CV_32FC3, 1.0 / 255.0)
            If guide.Size <> depth32f.Size Then Resize(guide, guide, depth32f.Size)

            Dim filtered As New Mat
            XImgProc.GuidedFilter(guide, depth32f, filtered, radius, eps, -1)
            Threshold(filtered, filtered, 0, 0, ThresholdTypes.Tozero)
            Threshold(filtered, filtered, task.MaxZmeters, task.MaxZmeters, ThresholdTypes.Trunc)

            dst2 = filtered
            colorizer.Run(filtered)
            dst3 = colorizer.dst2
            labels(2) = "Prepared 32F depth  radius=" + CStr(radius) + "  eps=" + eps.ToString(fmt3)
        End Sub
    End Class



    Public Class XR_Depth_Tiers : Inherits TaskParent
        Public classCount As Integer = 10 ' can be set externally as well.
        Dim ranges() As Rangef = {New Rangef(0.1, task.MaxZmeters)}
        Public Sub New()
            task.gOptions.HistBinBar.Value = classCount
            desc = "Trim the depth to increase the size of each bin."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            Dim histogram = New Mat(New Size(1, classCount), MatType.CV_32F, 0)
            For i = 0 To classCount - 1
                histogram.Set(Of Single)(0, i, i + 1)
            Next
            labels(2) = "CV_8U backprojection with " + CStr(classCount) + " bins"

            CalcBackProject({src}, {0}, histogram, dst1, ranges)
            dst1.ConvertTo(dst2, MatType.CV_8U)
            dst3 = ApplyPal(dst2)
            labels(3) = "Depth range: 0.1 to " + task.MaxZmeters.ToString(fmt0) + " with " +
                        CStr(classCount) + " bins"
        End Sub
    End Class



    Public Class XR_Depth_TierContours : Inherits TaskParent
        Dim tiers As New XR_Depth_Tiers
        Dim contours As New Contour_Core
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Create contours from the back projection of the depth tiers."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            tiers.Run(src)
            dst2 = tiers.dst3

            contours.Run(tiers.dst2)
            dst1 = contours.dst1

            If standaloneTest() Then
                Dim index = contours.indexMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
                If index < contours.rcList.Count Then
                    Dim rc = contours.rcList(index)
                    InRange(dst1, rc.ID, rc.ID, dst3)
                    SetTrueText(rc.displayCell, 1)
                End If
                labels(3) = "The cells with index " + CStr(index) + " is shown below. Above are the cell's details."
            End If
            labels(2) = tiers.labels(3) + ".  " + CStr(contours.rcList.Count) + " cells found."
        End Sub
    End Class





    Public Class Depth_StabilizerBrick : Inherits TaskParent
        Public Sub New()
            task.fOptions.FrameHistoryCount.Value = 30
            desc = "Stabilize depth using bricks that have depth for X% of the brick."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2.SetTo(0)
            Dim maxPixels = task.gridWH * task.gridWH * 0.9
            For Each r In task.grid.rects
                Dim count = CountNonZero(task.pcSplit(2)(r))
                If count > maxPixels Then
                    task.depthRGB(r).CopyTo(dst2(r))
                Else
                    dst2(r).SetTo(0)
                End If
            Next
        End Sub
    End Class





    Public Class Depth_MaskStable : Inherits TaskParent
        Dim maps As New List(Of cv.Mat)
        Dim mapX As New List(Of cv.Mat)
        Dim mapY As New List(Of cv.Mat)
        Dim mapZ As New List(Of cv.Mat)
        Dim X As New cv.Mat(dst2.Size, cv.MatType.CV_32F, 0)
        Dim Y As New cv.Mat(dst2.Size, cv.MatType.CV_32F, 0)
        Public Z As New cv.Mat(dst2.Size, cv.MatType.CV_32F, 0)
        Dim colorizer As New DepthColorizer_VB
        Dim pointcloud As New cv.Mat
        Public Sub New()
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_32F, 0)
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            task.fOptions.FrameHistoryCount.Value = 100
            desc = "Stabilize depth by only keeping depth pixels that have been present for history count."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' If task.frameCount Mod 2 = 0 Then Exit Sub

            Dim history = task.fOptions.FrameHistoryCount.Value
            Threshold(task.pcSplit(2), dst1, 0, 255, cv.ThresholdTypes.Binary)
            dst1.ConvertTo(dst3, cv.MatType.CV_8U)

            For i = 0 To maps.Count - 1
                dst3 = dst3 And maps(i)
                X += mapX(i)
                Y += mapY(i)
                Z += mapZ(i)
            Next

            maps.Add(dst3)
            If maps.Count >= history Then maps.RemoveAt(0)
            mapX.Add(task.pcSplit(0).Clone)
            If mapX.Count >= history Then mapX.RemoveAt(0)
            mapY.Add(task.pcSplit(1).Clone)
            If mapY.Count >= history Then mapY.RemoveAt(0)
            mapZ.Add(task.pcSplit(2).Clone)
            If mapZ.Count >= history Then mapZ.RemoveAt(0)
            X *= 1 / maps.Count
            Y *= 1 / maps.Count
            Z *= 1 / maps.Count

            cv.Cv2.Merge(New cv.Mat() {X, Y, Z}, pointcloud)

            dst0.SetTo(0)
            Z.CopyTo(dst0, dst3)
            colorizer.Run(dst0)
            dst2 = colorizer.dst2
            labels(2) = "Depth which has been around for " + CStr(history) + " frames."
        End Sub
    End Class





    Public Class Depth_MaskUnstable : Inherits TaskParent
        Dim sDepth As New Depth_MaskStable
        Dim lastDepth As New cv.Mat(dst2.Size, cv.MatType.CV_32F, 0)
        Public Sub New()
            dst1 = New cv.Mat(dst3.Size, cv.MatType.CV_32F, 0)
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_32F, 0)
            desc = "Preserve the last depth value at pixels that are occasionally zero."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            sDepth.Run(src)
            labels(2) = sDepth.labels(2)

            If heartbeatLTX() Or task.optionsChanged Then dst3.SetTo(0)

            Max(task.pcSplit(2), lastDepth, dst1)
            dst1.SetTo(0, sDepth.dst3)
            dst1.ConvertTo(dst0, cv.MatType.CV_8U)
            dst1.CopyTo(dst3, dst0)
            dst3.ConvertTo(dst2, cv.MatType.CV_8U)
            Threshold(dst2, dst2, 0, 255, cv.ThresholdTypes.Binary)
            dst2.SetTo(0, sDepth.dst3)

            If task.toggleOn Then task.depthRGB = sDepth.dst2

            Static savePoint As cv.Point
            If heartbeatX() Or savePoint <> task.mouseMovePoint Then
                savePoint = task.mouseMovePoint
                strOut = Depth_Basics.displayGridRect(task.pcSplit(2), task.depthmask)
                labels(3) = Trim(strOut.Replace(vbCrLf, ""))
            End If
            SetTrueText(strOut, task.mouseMovePoint, 3)
            lastDepth = task.pcSplit(2).Clone
        End Sub
    End Class





    Public Class XR_Depth_ErrorEstimate : Inherits TaskParent
        Dim bricks As New Brick_Basics
        Public Sub New()
            dst1 = New Mat(dst2.Size, MatType.CV_32F)
            labels(2) = "Colorized depth error estimate for the current image"
            desc = "Provide an estimate of the error based on the depth - a linear estimate based on the '2% at 2 meters' statement."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)
            dst1.SetTo(0)
            For Each brick In bricks.brickList
                Dim testError = Depth_Basics.ErrorEstimate(brick.depth)
                dst1(brick.rect).SetTo(testError)
            Next

            Dim mm = GetMinMax(dst1)
            dst2 = ApplyPal(dst1)
            ' dst2.SetTo(0, task.noDepthMask)
            labels(3) = "Error estimates vary from " + mm.minVal.ToString(fmt3) + " to " + mm.maxVal.ToString(fmt3)
            If task.brickD Is Nothing Then Exit Sub
            SetTrueText(Depth_Basics.ErrorEstimate(task.brickD.depth).ToString(fmt3) + " estimated error" + vbCrLf + task.brickD.depth.ToString(fmt3) + "m",
                        task.mouseMovePoint, 3)
        End Sub
    End Class




    Public Class Depth_ErrorEstimate : Inherits TaskParent
        Public estimates As New List(Of Single)
        Public Sub New()
            dst1 = New Mat(dst2.Size, MatType.CV_32F, 0)
            desc = "Cursor.ai: Estimate the depth error in each grid rect from its mean depth. Error is 2% at 2 meters."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1.SetTo(0)
            estimates.Clear()
            For Each r In task.grid.rects
                If CountNonZero(task.depthmask(r)) = 0 Then Continue For
                Dim estError = Depth_Basics.ErrorEstimate(Mean(task.pcSplit(2)(r), task.depthmask(r))(0))
                estimates.Add(estError)
                dst1(r).SetTo(estError, task.depthmask(r))
            Next

            Normalize(dst1, dst2, 0, 255, NormTypes.MinMax, MatType.CV_8U)
            dst2.SetTo(0, task.noDepthMask)

            Dim mm = GetMinMax(dst1, task.depthmask)

            If task.grid.rects.Count = 0 OrElse task.grid.map.Empty Then Exit Sub
            Dim pt = task.mouseMovePoint
            If pt.X < 0 OrElse pt.Y < 0 OrElse pt.X >= task.grid.map.Width OrElse pt.Y >= task.grid.map.Height Then Exit Sub
            Dim gridIndex = task.grid.map.Get(Of Integer)(pt.Y, pt.X)
            If gridIndex < 0 OrElse gridIndex >= task.grid.rects.Count Then Exit Sub
            Dim gr = task.grid.rects(gridIndex)
            Dim brickDepth As Single = 0
            If CountNonZero(task.depthmask(gr)) > 0 Then
                brickDepth = CSng(Mean(task.pcSplit(2)(gr), task.depthmask(gr))(0))
            End If
            Dim err = Depth_Basics.ErrorEstimate(brickDepth)
            SetTrueText(err.ToString(fmt3) + "m error" + vbCrLf + brickDepth.ToString(fmt3) + "m depth", pt, 3)
            labels(2) = "Depth error per grid rect, " + mm.minVal.ToString(fmt3) + "m to " +
                        mm.maxVal.ToString(fmt3) + "m.  Brighter means larger error."
        End Sub
    End Class





    Public Class Depth_Edges : Inherits TaskParent
        Dim grid As New Grid_Private
        Dim depthStable As New Depth_MaskStable
        Public Sub New()
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            task.gOptions.DebugSlider.Value = 83
            labels(3) = "Use the global options 'Debug' trackbar to change the grid layout."
            desc = "Run RandomForest for each gridrect training on min/max depth values."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            grid.Run(task.gray)
            depthStable.Run(emptyMat)

            dst3 = task.depthmask.Clone
            Dim allContours As cv.Point()() = Nothing
            FindContours(dst3, allContours, Nothing, RetrievalModes.External, cv.ContourApproximationModes.ApproxNone)
            dst3.SetTo(0)
            DrawContours(dst3, allContours, 0, cv.Scalar.All(255), -1, cv.LineTypes.Link4)

            dst2 = depthStable.dst2
            For Each r In grid.rects
                Dim mm = GetMinMax(depthStable.Z(r), task.depthmask)
                If mm.maxVal > 0 Then
                    Line(dst2(r), mm.minLoc, mm.maxLoc, grayColor, task.lineWidth)
                    Circle(dst2(r), mm.maxLoc, task.DotSize * 3, task.highlight, -1)
                    Circle(dst2(r), mm.minLoc, task.DotSize * 3, white, -1)
                End If
            Next

            dst2.SetTo(white, grid.mask)
        End Sub
    End Class





    Public Class Depth_CoefficientOfVariation : Inherits TaskParent
        Dim grid As New Grid_Private
        Public Sub New()
            labels(3) = "Use the global options 'Debug' trackbar to change the grid layout."
            task.gOptions.DebugSlider.Value = 30
            labels(2) = "GridRects with cv > X% are "
            desc = "Find the coefficient of variation in depth values."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            grid.Run(task.gray)
            dst2 = task.depthRGB.Clone
            dst2.SetTo(white, grid.mask)

            Dim mean As Scalar, stdev As Scalar
            Dim cvList As New List(Of (Single, cv.Rect))
            Dim sigma As Double = 1.0
            Dim rangeMask As New cv.Mat
            For Each r In grid.rects
                Dim tmp = task.pcSplit(2)(r)
                cv.Cv2.MeanStdDev(tmp, mean, stdev, task.depthmask(r))
                If mean(0) = 0 Then Continue For
                Dim low = mean(0) - sigma * stdev(0)
                Dim high = mean(0) + sigma * stdev(0)
                Dim mm1 = GetMinMax(tmp, task.depthmask(r))
                InRange(tmp, New cv.Scalar(low), New cv.Scalar(high), rangeMask)
                Dim mm = GetMinMax(tmp, rangeMask)

                cv.Cv2.MeanStdDev(tmp, mean, stdev, task.depthmask(r))
                If mean(0) = 0 Then Continue For
                Dim cvar = stdev(0) / mean(0)

                If cvar > 0.05 Then
                    cvList.Add((cvar, r))
                    SetTrueText(cvar.ToString(fmt2) + vbCrLf + mm.minVal.ToString(fmt2) + vbCrLf +
                                mm.maxVal.ToString(fmt2), r.TopLeft, 2)
                End If
            Next
        End Sub
    End Class







    Public Class Depth_SigmaLimited : Inherits TaskParent
        Dim options As New Options_SigmaLimited
        Public Sub New()
            desc = "Remove depth pixels outside sigmaLimit of each grid-rect mean."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim depth = task.pcSplit(2).Clone
            Dim removeMask As New cv.Mat(depth.Size, cv.MatType.CV_8U, cv.Scalar.All(0))
            Dim mean As Scalar, stdev As Scalar
            Dim keepMask As New cv.Mat
            Dim outliers As New cv.Mat

            For Each r In task.grid.rects
                Dim tmp = depth(r)
                Dim mask = task.depthmask(r)
                If CountNonZero(mask) = 0 Then Continue For

                MeanStdDev(tmp, mean, stdev, mask)
                If mean(0) = 0 OrElse stdev(0) = 0 Then Continue For

                Dim low = mean(0) - options.sigmaLimit * stdev(0)
                Dim high = mean(0) + options.sigmaLimit * stdev(0)
                InRange(tmp, New cv.Scalar(low), New cv.Scalar(high), keepMask)
                BitwiseAnd(keepMask, mask, keepMask)
                BitwiseNot(keepMask, outliers)
                BitwiseAnd(outliers, mask, outliers)
                outliers.CopyTo(removeMask(r))
                tmp.SetTo(0, outliers)
            Next

            dst1 = depth
            dst2 = task.depthRGB.Clone
            dst2.SetTo(0, removeMask)
            dst2.SetTo(white, task.grid.mask)

            dst3 = task.depthRGB.Clone
            dst3.SetTo(white, removeMask)
            dst3.SetTo(white, task.grid.mask)

            Dim removed = CountNonZero(removeMask)
            labels(2) = "Depth with outliers removed (sigmaLimit=" + CStr(options.sigmaLimit) + ")"
            labels(3) = CStr(removed) + " depth pixels outside " + CStr(options.sigmaLimit) +
                        " sigma of the grid-rect mean"
        End Sub
    End Class



    Public Class Depth_Sigma : Inherits TaskParent
        Dim options As New Options_Sigma
        Public Sub New()
            desc = "Remove depth pixels outside sigmaLimit of each grid-rect mean."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst3 = task.pcSplit(2).Clone

            Dim removeMask As New cv.Mat(dst3.Size, cv.MatType.CV_8U, cv.Scalar.All(0))
            Dim mean As Scalar, stdev As Scalar
            Dim keepMask As New cv.Mat
            Dim outliers As New cv.Mat

            For Each r In task.grid.rects
                Dim tmp = dst3(r)
                Dim mask = task.depthmask(r)
                If CountNonZero(mask) = 0 Then Continue For

                MeanStdDev(tmp, mean, stdev, mask)
                If mean(0) = 0 OrElse stdev(0) = 0 Then Continue For

                Dim low = mean(0) - options.sigmaLimit * stdev(0)
                Dim high = mean(0) + options.sigmaLimit * stdev(0)
                InRange(tmp, New cv.Scalar(low), New cv.Scalar(high), keepMask)
                BitwiseAnd(keepMask, mask, keepMask)
                BitwiseNot(keepMask, outliers)
                BitwiseAnd(outliers, mask, outliers)
                outliers.CopyTo(removeMask(r))
                tmp.SetTo(0, outliers)
            Next

            dst2 = task.depthRGB.Clone
            dst2.SetTo(0, removeMask)

            Static savePoint As cv.Point
            If heartbeatX() Or savePoint <> task.mouseMovePoint Then
                savePoint = task.mouseMovePoint
                dst1 = task.depthmask.Clone
                dst1.SetTo(0, removeMask)
                strOut = Depth_Basics.displayGridRect(dst3, dst1)
                labels(3) = Trim(strOut.Replace(vbCrLf, ""))
            End If
            Dim ptOffset = New cv.Point(task.mouseMovePoint.X + task.lineWidth * 3,
                                        task.mouseMovePoint.Y + task.lineWidth * 3)
            SetTrueText(strOut, ptOffset, 3)

            Dim removed = CountNonZero(removeMask)
            labels(2) = CStr(removed) + " depth pixels outside " + options.sigmaLimit.ToString(fmt1) +
                        " sigma of the grid-rect mean"
        End Sub
    End Class

End Namespace