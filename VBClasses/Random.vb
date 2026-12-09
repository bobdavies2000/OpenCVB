Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Random_Basics : Inherits TaskParent
        Public PointList As New List(Of Point2f)
        Public range As cv.Rect
        Public options As New Options_Random
        Public Sub New()
            range = New cv.Rect(0, 0, dst2.Cols, dst2.Rows)
            desc = "Create a uniform random mask with a specificied number of pixels."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim sizeRequest = options.count
            PointList.Clear()
            While PointList.Count < sizeRequest
                PointList.Add(New Point2f(task.msRNG.Next(range.X, range.X + range.Width),
                                                          task.msRNG.Next(range.Y, range.Y + range.Height)))
            End While
            If standaloneTest() Then
                dst2.SetTo(0)
                For Each pt In PointList
                    Circle(dst2, pt, task.DotSize, Scalar.Yellow, -1, task.lineType)
                Next
            End If
        End Sub
    End Class





    Public Class Random_Point2d : Inherits TaskParent
        Public PointList As New List(Of Point2d)
        Public range As cv.Rect
        Dim options As New Options_Random
        Public Sub New()
            range = New cv.Rect(0, 0, dst2.Cols, dst2.Rows)
            desc = "Create a uniform random mask with a specificied number of pixels."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            PointList.Clear()
            For i = 0 To options.count - 1
                PointList.Add(New Point2d(task.msRNG.Next(range.X, range.X + range.Width), task.msRNG.Next(range.Y, range.Y + range.Height)))
            Next
            If standaloneTest() Then
                dst2.SetTo(0)
                For Each pt In PointList
                    Circle(dst2, New Point2f(pt.X, pt.Y), task.DotSize, task.highlight, -1, task.lineType)
                Next
            End If
        End Sub
    End Class






    Public Class Random_Enumerable : Inherits TaskParent
        Public options As New Options_Random
        Public points() As Point2f
        Public Sub New()
            OptionParent.FindSlider("Random Pixel Count").Value = 100
            desc = "Create an enumerable list of points using a lambda function"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            points = Enumerable.Range(0, options.count).Select(Of Point2f)(
                Function(i)
                    Return New Point2f(task.msRNG.Next(0, dst2.Width), task.msRNG.Next(0, dst2.Height))
                End Function).ToArray
            dst2.SetTo(0)
            For Each pt In points
                Circle(dst2, pt, task.DotSize, Scalar.Yellow, -1, task.lineType)
            Next
        End Sub
    End Class





    Public Class Random_Basics3D : Inherits TaskParent
        Public Points3f() As Point3f
        Dim options As New Options_Random
        Public PointList As New List(Of Point3f)
        Public ranges() As Single = {0, dst2.Width, 0, dst2.Height, 0, task.MaxZmeters}
        Public Sub New()
            OptionParent.FindSlider("Random Pixel Count").Value = 20
            OptionParent.FindSlider("Random Pixel Count").Maximum = dst2.Cols * dst2.Rows
            desc = "Create a uniform random mask with a specificied number of pixels."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            PointList.Clear()
            For i = 0 To options.count - 1
                PointList.Add(New Point3f(task.msRNG.Next(ranges(0), ranges(1)), task.msRNG.Next(ranges(2), ranges(3)), task.msRNG.Next(ranges(4), ranges(5))))
            Next
            If standaloneTest() Then
                dst2.SetTo(0)
                For Each pt In PointList
                    Circle(dst2, New Point2f(pt.X, pt.Y), task.DotSize, Scalar.Yellow, -1, task.lineType)
                Next
            End If
            Points3f = PointList.ToArray
        End Sub
    End Class






    Public Class Random_Basics4D : Inherits TaskParent
        Public vec4f() As Vec4f
        Public PointList As New List(Of Vec4f)
        Public ranges() As Single = {0, dst2.Width, 0, dst2.Height, 0, task.MaxZmeters, 0, task.MaxZmeters}
        Dim options As New Options_Random
        Dim countSlider As System.Windows.Forms.TrackBar
        Public Sub New()
            desc = "Create a uniform random mask with a specificied number of pixels."
            countSlider = OptionParent.FindSlider("Random Pixel Count")
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            PointList.Clear()
            Dim count = countSlider.Value
            For i = 0 To count - 1
                PointList.Add(New Vec4f(task.msRNG.Next(ranges(0), ranges(1)), task.msRNG.Next(ranges(2), ranges(3)),
                                               task.msRNG.Next(ranges(4), ranges(5)), task.msRNG.Next(ranges(6), ranges(7))))
            Next
            If standaloneTest() Then
                dst2.SetTo(0)
                For Each v In PointList
                    Circle(dst2, New Point2f(v(0), v(1)), task.DotSize, Scalar.Yellow, -1, task.lineType)
                Next
            End If
            vec4f = PointList.ToArray
        End Sub
    End Class





    Public Class XR_Random_Shuffle : Inherits TaskParent
        Dim myRNG As New RNG
        Public Sub New()
            desc = "Use randomShuffle to reorder an image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            src.CopyTo(dst2)
            RandShuffle(dst2, 1.0, myRNG) ' don't remove that myRNG!  It will fail in RandShuffle.
            labels(2) = "Random_shuffle - wave at camera"
        End Sub
    End Class






    Public Class XR_Random_LUTMask : Inherits TaskParent
        Dim random As New Random_Basics
        Dim km As New KMeans_Image
        Dim lutMat As Mat
        Public Sub New()
            desc = "Use a random Look-Up-Table to modify few colors in a kmeans image."
            labels(3) = "kmeans run to get colors"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Or task.frameCount < 10 Then
                random.Run(src)
                lutMat = New Mat(New Size(1, 256), MatType.CV_8UC3, Scalar.All(0))
                Dim lutIndex = 0
                km.Run(src)
                dst2 = km.dst2
                For Each pt In random.PointList
                    lutMat.Set(lutIndex, 0, dst2.Get(Of Vec3b)(pt.Y, pt.X))
                    lutIndex += 1
                    If lutIndex >= lutMat.Rows Then Exit For
                Next
            End If

            LUT(src, lutMat, dst3)
            labels(2) = "Using kmeans colors with interpolation"
        End Sub
    End Class






    Public Class Random_UniformDist : Inherits TaskParent
        Dim minVal As Double = 0, maxVal As Double = 255
        Public Sub New()
            desc = "Create a uniform distribution."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            Randu(dst2, minVal, maxVal)
        End Sub
    End Class






    Public Class Random_NormalDist : Inherits TaskParent
        Dim options As New Options_NormalDist
        Public Sub New()
            desc = "Create a normal distribution in all 3 colors with a variable standard deviation."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If options.grayChecked And dst2.Channels() <> 1 Then dst2 = New Mat(dst2.Size(), MatType.CV_8U)
            Randn(dst2, New Scalar(options.blueVal, options.greenVal, options.redVal), Scalar.All(options.stdev))
        End Sub
    End Class






    Public Class XR_Random_CheckUniformSmoothed : Inherits TaskParent
        Dim histogram As New Histogram_Basics
        Dim rUniform As New Random_UniformDist
        Public Sub New()
            desc = "Display the smoothed histogram for a uniform distribution."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            rUniform.Run(src)
            dst2 = rUniform.dst2
            histogram.plotHist.maxRange = 255
            histogram.Run(dst2)
            dst3 = histogram.dst2
        End Sub
    End Class






    Public Class XR_Random_CheckUniformDist : Inherits TaskParent
        Dim histogram As New Histogram_Graph
        Dim rUniform As New Random_UniformDist
        Public Sub New()
            desc = "Display the histogram for a uniform distribution."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            rUniform.Run(src)
            dst2 = rUniform.dst2
            histogram.plotRequested = True
            histogram.Run(dst2)
            dst3 = histogram.dst2
        End Sub
    End Class






    Public Class XR_Random_CheckNormalDist : Inherits TaskParent
        Dim histogram As New Histogram_Graph
        Dim normalDist As New Random_NormalDist
        Public Sub New()
            desc = "Display the histogram for a Normal distribution."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            normalDist.Run(src)
            dst3 = normalDist.dst2
            histogram.plotRequested = True
            histogram.Run(dst3)
            dst2 = histogram.dst2
        End Sub
    End Class





    Public Class XR_Random_CheckNormalDistSmoothed : Inherits TaskParent
        Dim histogram As New Histogram_Basics
        Dim normalDist As New Random_NormalDist
        Public Sub New()
            histogram.plotHist.minRange = 1
            desc = "Display the histogram for a Normal distribution."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            normalDist.Run(src)
            dst3 = normalDist.dst2
            histogram.Run(dst3)
            dst2 = histogram.dst2
        End Sub
    End Class







    'Public Class XR_Random_PatternGenerator_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public Sub New()
    '        cPtr = Random_PatternGenerator_Open()
    '        desc = "Generate random patterns for use with 'Random Pattern Calibration'"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Dim dataSrc(src.Total - 1) As Vec3b
    '        src.GetArray(Of Vec3b)(dataSrc)
    '        Dim imagePtr = Random_PatternGenerator_Run(cPtr, src.Rows, src.Cols)
    '        dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC1, imagePtr).Clone
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = Random_PatternGenerator_Close(cPtr)
    '    End Sub
    'End Class








    Public Class Random_CustomDistribution : Inherits TaskParent
        Public inputCDF As New Mat ' place a cumulative distribution function here (or just put the histogram that reflects the desired random number distribution)
        Public outputRandom = New Mat(10000, 1, MatType.CV_32S, Scalar.All(0)) ' allocate the desired number of random numbers - size can be just one to get the next random value
        Public outputHistogram As Mat
        Public plot As New PlotBar_Basics
        Public Sub New()
            Dim loadedDice() As Single = {1, 3, 0.5, 0.5, 0.75, 0.25}
            inputCDF = Mat.FromPixelData(loadedDice.Length, 1, MatType.CV_32F, loadedDice)
            desc = "Create a custom random number distribution from any histogram"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If inputCDF.Rows = 0 Then
                SetTrueText("The inputCDF was not provided.", 3)
                Exit Sub
            End If
            Dim lastValue = inputCDF.Get(Of Single)(inputCDF.Rows - 1, 0)
            If Not (lastValue > 0.99 And lastValue <= 1.0) Then ' convert the input histogram to a cdf.
                inputCDF *= 1 / Sum(inputCDF)(0)
                For i = 1 To inputCDF.Rows - 1
                    inputCDF.Set(Of Single)(i, 0, inputCDF.Get(Of Single)(i - 1, 0) + inputCDF.Get(Of Single)(i, 0))
                Next
            End If
            outputHistogram = New Mat(inputCDF.Size(), MatType.CV_32F, Scalar.All(0))
            Dim size = outputHistogram.Rows
            For i = 0 To outputRandom.rows - 1
                Dim uniformR1 = task.msRNG.NextDouble()
                For j = 0 To size - 1
                    If uniformR1 < inputCDF.Get(Of Single)(j, 0) Then
                        outputHistogram.Set(Of Single)(j, 0, outputHistogram.Get(Of Single)(j, 0) + 1)
                        outputRandom.set(Of Integer)(i, 0, j) ' the output is an integer reflecting a bin in the histogram.
                        Exit For
                    End If
                Next
            Next

            plot.Run(outputHistogram)
            dst2 = plot.dst2
        End Sub
    End Class






    ' https://www.khanacademy.org/computing/computer-programming/programming-natural-simulations/programming-randomness/a/custom-distribution-of-random-numbers
    Public Class XR_Random_MonteCarlo : Inherits TaskParent
        Public plot As New PlotBar_Basics
        Dim options As New Options_MonteCarlo
        Public outputRandom = New Mat(New Size(1, 4000), MatType.CV_32S, 0) ' allocate the desired number of random numbers - size can be just one to get the next random value
        Public Sub New()
            plot.maxRange = 100
            desc = "Generate random numbers but prefer higher values - a linearly increasing random distribution"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim histogram = New Mat(options.dimension, 1, MatType.CV_32F, Scalar.All(0))
            For i = 0 To outputRandom.rows - 1
                While (1)
                    Dim r1 = task.msRNG.NextDouble()
                    Dim r2 = task.msRNG.NextDouble()
                    If r2 < r1 Then
                        Dim index = CInt(options.dimension * r1)
                        histogram.Set(Of Single)(index, 0, histogram.Get(Of Single)(index, 0) + 1)
                        outputRandom.set(Of Integer)(i, 0, index)
                        Exit While
                    End If
                End While
            Next

            If standaloneTest() Then
                plot.Run(histogram)
                dst2 = plot.dst2
            End If
        End Sub
    End Class






    Public Class XR_Random_CustomHistogram : Inherits TaskParent
        Public random As New Random_CustomDistribution
        Public hist As New Histogram_Simple
        Public saveHist As Mat
        Public Sub New()
            random.outputRandom = New Mat(1000, 1, MatType.CV_32S, Scalar.All(0))

            labels(2) = "Histogram of the grayscale image"
            labels(3) = "Custom random distribution that reflects dst2 image"
            desc = "Create a random number distribution that reflects histogram of a grayscale image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray

            hist.plotHist.maxRange = 0 ' we are sharing the plot with the code below...
            hist.Run(src)
            dst2 = hist.dst2.Clone()
            saveHist = hist.plotHist.histogram.Clone()

            random.inputCDF = saveHist ' it will convert the histogram into a cdf where the last value must be near one.
            random.Run(src)

            If saveHist.Rows = 0 Then
                SetTrueText("The histogram is missing - probably identical values.", 3)
                Exit Sub
            End If
            If standaloneTest() And random.outputHistogram IsNot Nothing Then
                hist.plotHist.maxRange = 100
                hist.plotHist.Run(random.outputHistogram)
                dst3 = hist.plotHist.dst2
            End If
        End Sub
    End Class







    ' https://github.com/spmallick/learnopencv/tree/master/
    Public Class Random_StaticTV : Inherits TaskParent
        Dim options As New Options_StaticTV
        Public Sub New()
            task.drawRect = New cv.Rect(10, 10, 50, 50)
            labels(2) = "Draw anywhere to select a test region"
            labels(3) = "Resized selection rectangle in dst2"
            desc = "Imitate an old TV appearance using randomness."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.gray
            dst3 = dst2(task.drawRect)
            For y = 0 To dst3.Height - 1
                For x = 0 To dst3.Width - 1
                    If 255 * Rnd() <= options.threshPercent Then
                        Dim v = dst3.Get(Of Byte)(y, x)
                        dst3.Set(Of Byte)(y, x, If(2 * Rnd() = 0, Math.Min(v + (options.rangeVal + 1) * Rnd(), 255),
                                                                  Math.Max(v - (options.rangeVal + 1) * Rnd(), 0)))
                    End If
                Next
            Next
        End Sub
    End Class






    ' https://github.com/spmallick/learnopencv/tree/master/
    Public Class XR_Random_StaticTVFaster : Inherits TaskParent
        Dim random As New Random_UniformDist
        Dim mats As New Mat_4to1
        Dim options As New Random_StaticTV
        Public Sub New()
            labels(3) = "Changed pixels, add/sub mask, plusMask, minusMask"
            desc = "A faster way to apply noise to imitate an old TV appearance using randomness and thresholding."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static valSlider = OptionParent.FindSlider("Range of noise to apply (from 0 to this value)")
            Static percentSlider = OptionParent.FindSlider("Percentage of pixels to include noise")

            dst2 = task.gray

            random.Run(src)
            Threshold(random.dst2, mats.mat(0), 255 - percentSlider.Value * 255 / 100, 255, ThresholdTypes.Binary)
            Dim nochangeMask As New Mat
            Threshold(random.dst2, nochangeMask, 255 - percentSlider.Value * 255 / 100, 255, ThresholdTypes.BinaryInv)

            Dim valMat As New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            Randu(valMat, Scalar.All(0), Scalar.All(valSlider.Value))
            valMat.SetTo(0, nochangeMask)

            random.Run(src)
            Dim plusMask As New Mat
            Threshold(random.dst2, plusMask, 128, 255, ThresholdTypes.Binary)
            Dim minusMask As New Mat
            Threshold(random.dst2, minusMask, 128, 255, ThresholdTypes.BinaryInv)

            mats.mat(2) = plusMask
            mats.mat(3) = minusMask
            mats.mat(1) = (plusMask + minusMask).ToMat.SetTo(0, nochangeMask)

            Add(dst2, valMat, dst2, plusMask)
            Subtract(dst2, valMat, dst2, minusMask)
            mats.Run(emptyMat)
            dst3 = mats.dst2
        End Sub
    End Class







    ' https://github.com/spmallick/learnopencv/tree/master/
    Public Class XR_Random_StaticTVFastSimple : Inherits TaskParent
        Dim random As New Random_UniformDist
        Dim options As New Random_StaticTV
        Public Sub New()
            desc = "Remove diagnostics from the faster algorithm to simplify code."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static valSlider = OptionParent.FindSlider("Range of noise to apply (from 0 to this value)")
            Static percentSlider = OptionParent.FindSlider("Percentage of pixels to include noise")

            dst2 = task.gray

            random.Run(src)
            Dim nochangeMask As New Mat
            Threshold(random.dst2, nochangeMask, 255 - percentSlider.Value * 255 / 100, 255, ThresholdTypes.BinaryInv)

            dst3 = New Mat(dst2.Size(), MatType.CV_8U)
            Randu(dst3, Scalar.All(0), Scalar.All(valSlider.Value))
            dst3.SetTo(0, nochangeMask)

            Dim tmp As New Mat(dst2.Size(), MatType.CV_8U)
            Randu(tmp, 0, 255)
            Dim plusMask As New Mat
            Threshold(tmp, plusMask, 128, 255, ThresholdTypes.Binary)
            Dim minusMask As New Mat
            Threshold(tmp, minusMask, 128, 255, ThresholdTypes.BinaryInv)

            Add(dst2, dst3, dst2, plusMask)
            Subtract(dst2, dst3, dst2, minusMask)
            labels(3) = "Mat of random values < " + CStr(valSlider.Value)
        End Sub
    End Class






    Public Class XR_Random_KalmanPoints : Inherits TaskParent
        Dim random As New Random_Basics
        Dim targetSet As New List(Of Point2f)
        Dim currSet As New List(Of Point2f)
        Dim refreshPoints As Boolean = True
        Dim kalman As New Kalman_Basics
        Public Sub New()
            Dim offset = dst2.Width / 5
            random.range = New cv.Rect(offset, offset, Math.Abs(dst2.Width - offset * 2), Math.Abs(dst2.Height - offset * 2))
            OptionParent.FindSlider("Random Pixel Count").Value = 10
            desc = "Smoothly transition a random cv.Point from location to location."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If refreshPoints Then
                random.Run(src)
                targetSet = New List(Of Point2f)(random.PointList)
                currSet = New List(Of Point2f)(random.PointList) ' just to get the updated size
                refreshPoints = False

                If targetSet.Count * 2 <> kalman.kInput.Length Then ReDim kalman.kInput(targetSet.Count * 2 - 1)

            End If

            For i = 0 To targetSet.Count - 1
                Dim pt As cv.Point = targetSet(i)
                kalman.kInput(i * 2) = pt.X
                kalman.kInput(i * 2 + 1) = pt.Y
            Next

            kalman.Run(emptyMat)
            For i = 0 To kalman.kOutput.Length - 1 Step 2
                currSet(i / 2) = New cv.Point(kalman.kOutput(i), kalman.kOutput(i + 1))
            Next

            dst2.SetTo(0)
            For i = 0 To currSet.Count - 1
                Circle(dst2, currSet(i), task.DotSize + 2, Scalar.Yellow, -1, task.lineType)
                Circle(dst2, targetSet(i), task.DotSize + 2, Scalar.red, -1, task.lineType)
            Next

            Dim noChanges As Boolean = True
            For i = 0 To currSet.Count - 1
                Dim pt = currSet(i)
                If Math.Abs(targetSet(i).X - pt.X) > 1 And Math.Abs(targetSet(i).Y - pt.Y) > 1 Then noChanges = False
            Next
            If noChanges Then refreshPoints = True
        End Sub
    End Class









    Public Class Random_Clusters : Inherits TaskParent
        Public clusterLabels As New List(Of List(Of Integer))
        Public clusters As New List(Of List(Of Point2f))
        Dim options As New Options_Clusters
        Public Sub New()
            task.scalarColors(0) = Scalar.Yellow
            task.scalarColors(1) = Scalar.Blue
            task.scalarColors(2) = Scalar.red
            labels = {"", "", "Colorized sets", ""}
            desc = "Use OpenCV's randN API to create a cluster around a random mean with a requested stdev"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If Not heartbeatX() Then Exit Sub
            options.Run()

            Dim ptMat As New Mat(1, 1, MatType.CV_32FC2)
            dst2.SetTo(0)
            clusters.Clear()
            clusterLabels.Clear()
            For i = 0 To options.numClusters - 1
                Dim mean = New Scalar(task.msRNG.Next(dst2.Width / 8, dst2.Width * 7 / 8), task.msRNG.Next(dst2.Height / 8, dst2.Height * 7 / 8), 0)
                Dim cList As New List(Of Point2f)
                Dim labelList As New List(Of Integer)
                For j = 0 To options.numPoints - 1
                    Randn(ptMat, mean, Scalar.All(options.stdev))
                    Dim pt = ptMat.Get(Of Point2f)(0, 0)
                    If pt.X < 0 Then pt.X = 0
                    If pt.X >= dst2.Width Then pt.X = dst2.Width - 1
                    If pt.Y < 0 Then pt.Y = 0
                    If pt.Y >= dst2.Height Then pt.Y = dst2.Height - 1
                    Circle(dst2, pt, task.DotSize, task.scalarColors(i Mod 256), -1, task.lineType)

                    cList.Add(pt)
                    labelList.Add(i)
                Next
                clusterLabels.Add(labelList)
                clusters.Add(cList)
            Next
        End Sub
    End Class
End Namespace
