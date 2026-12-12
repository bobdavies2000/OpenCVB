Imports System.Threading.Tasks
Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Color8U_Basics : Inherits TaskParent
        Public classCount As Integer
        Public classifier As Object
        Dim colorMethods(task.fOptions.colorMethods.Count) As Object
        Public Sub New()
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, 0)
            desc = "Classify pixels by color using a variety of techniques"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static saveColorMethod As String = task.fOptions.Color8USource.Text
            If task.optionsChanged Or classifier Is Nothing Then
                If saveColorMethod <> task.fOptions.Color8USource.Text Then classifier = Nothing
                saveColorMethod = task.fOptions.Color8USource.Text
                Dim index = task.fOptions.Color8USource.SelectedIndex
                Select Case task.fOptions.Color8USource.Text
                    Case "BinNWay_Basics"
                        If colorMethods(index) Is Nothing Then colorMethods(index) = New BinNWay_Basics
                    Case "Hist3DColor_Basics"
                        If colorMethods(index) Is Nothing Then colorMethods(index) = New Hist3Dcolor_Basics
                    Case "KMeans_Basics"
                        If colorMethods(index) Is Nothing Then colorMethods(index) = New KMeans_Basics
                    Case "LUT_Basics"
                        If colorMethods(index) Is Nothing Then colorMethods(index) = New LUT_Basics
                    Case "Reduction_Basics"
                        If colorMethods(index) Is Nothing Then colorMethods(index) = New Reduction_Basics
                End Select
                classifier = colorMethods(index)
            End If

            classifier.run(If(src.Type = MatType.CV_8U, src, task.gray))
            dst2 = classifier.dst2

            classCount = classifier.classCount

            dst3 = ApplyPal(dst2)
            labels(3) = "dst3 = ApplyPal(dst2) - " + task.fOptions.Color8USource.Text
            labels(2) = "Color8U_Basics: method = " + classifier.tracename + " produced " + CStr(classCount) + " pixel classifications"
        End Sub
    End Class






    Public Class XR_Color8U_Grayscale : Inherits TaskParent
        Dim options As New Options_Grayscale8U
        Public classCount = 255
        Public Sub New()
            labels = {"", "", "Color_Grayscale", ""}
            desc = "Manually create a grayscale image.  The only reason for this example is to show how slow it can be to do the work manually in VB.Net"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Channels = 1 Then
                dst2 = src ' nothing to do...
                dst3 = src ' nothing to do...
                Exit Sub
            End If

            If options.useOpenCV Then
                dst2 = task.gray
            Else
                dst2 = New Mat(src.Size(), MatType.CV_8U, Scalar.All(0))
                For y = 0 To src.Rows - 1
                    For x = 0 To src.Cols - 1
                        Dim cc = src.Get(Of Vec3b)(y, x)
                        dst2.Set(Of Byte)(y, x, CByte((cc(0) * 1140 + cc(1) * 5870 + cc(2) * 2989) / 10000))
                    Next
                Next
            End If
        End Sub
    End Class






    Public Class XR_Color8U_Depth : Inherits TaskParent
        Public reduction As New Reduction_Basics
        Public depth As New XR_Depth_InRange
        Public classCount As Integer
        Public Sub New()
            task.gOptions.LineType.SelectedIndex = 1 ' linetype = link4
            labels = {"", "", "Color Reduction Edges", "Depth Range Edges"}
            desc = "Add depth regions edges to the color Reduction image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            reduction.Run(src)
            dst2 = reduction.dst2
            classCount = reduction.classCount

            depth.Run(src)
            dst2.SetTo(0, depth.dst3)
            dst3.SetTo(0)
            dst3.SetTo(white, depth.dst3)
        End Sub
    End Class








    Public Class XR_Color8U_KMeans : Inherits TaskParent
        Public km0 As New KMeans_Basics
        Public km1 As New KMeans_Basics
        Public km2 As New KMeans_Basics
        Public colorFmt As New Color_Basics
        Public Sub New()
            If standaloneTest() Then task.gOptions.showMyDst1.Checked = True
            labels(0) = "Recombined channels in other images."
            desc = "Run KMeans on each of the 3 color channels"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            colorFmt.Run(src)
            dst0 = colorFmt.dst2

            Dim splitMats() As Mat = Split(dst0)

            km0.Run(splitMats(0))
            dst1 = km0.dst2 * 255 / km0.classCount

            km1.Run(splitMats(1))
            dst2 = km1.dst2 * 255 / km0.classCount

            km2.Run(splitMats(2))
            dst3 = km2.dst2 * 255 / km0.classCount

            For i = 1 To 3
                labels(i) = colorFmt.options.colorFormat + " channel " + CStr(i - 1)
            Next
        End Sub
    End Class









    Public Class XR_Color8U_RedHue : Inherits TaskParent
        Dim options As New Options_CamShift
        Public Sub New()
            labels = {"", "", "Pixels with red Hue", ""}
            desc = "Find all the reddish pixels in the image - indicate some life form."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim hsv As New Mat
            CvtColor(src, hsv, ColorConversionCodes.BGR2HSV)
            Dim mask As New Mat
            InRange(hsv, options.camSBins, New Scalar(180, 255, options.camMax), mask)
            dst2.SetTo(0)
            src.CopyTo(dst2, mask)
        End Sub
    End Class








    ' https://stackoverflow.com/questions/40233986/python-is-there-a-function-or-formula-to-find-the-complementary-colour-of-a-rgb
    Public Class Color8U_Complementary : Inherits TaskParent
        Public Sub New()
            labels = {"", "", "Current image in complementary colors", "HSV version of the current image but hue is flipped to complementary value."}
            desc = "Display the current image in complementary colors"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim hsv As New Mat
            CvtColor(src, hsv, ColorConversionCodes.BGR2HSV)
            Dim splitMats() As Mat = Split(hsv)
            splitMats(0) += 90 Mod 180
            Merge(splitMats, dst3)
            CvtColor(dst3, dst2, ColorConversionCodes.HSV2BGR)
        End Sub
    End Class








    ' https://stackoverflow.com/questions/40233986/python-is-there-a-function-or-formula-to-find-the-complementary-colour-of-a-rgb
    Public Class XR_Color8U_ComplementaryTest : Inherits TaskParent
        Dim images As New XR_Image_Basics
        Dim comp As New Color8U_Complementary
        Public Sub New()
            labels = {"", "", "Original Image", "Color_Complementary version looks identical to the correct version at the link above "}
            desc = "Create the complementary images for Gilles Tran's 'Glasses' image for comparison"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            images.options.fileNameForm.filename.Text = task.homeDir + "Data/Glasses by Gilles Tran.png"
            images.Run(src)
            dst2 = images.dst2

            comp.Run(dst2)
            dst3 = comp.dst2
        End Sub
    End Class







    ' https://github.com/BhanuPrakashNani/Image_Processing/tree/master/Est.%20Transformation
    Public Class XR_Color8U_InRange : Inherits TaskParent
        Public Sub New()
            labels = {"", "", "Original", "After InRange processing"}
            desc = "Use inRange to isolate colors from the background"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = ImRead(task.homeDir + "Data/1.jpg", ImreadModes.Grayscale)
            InRange(dst2, 105, 165, dst1) ' should make this a slider and experiment further...
            dst3 = dst2.Clone
            dst3.SetTo(0, dst1)
        End Sub
    End Class








    Public Class XR_Color8U_TopX : Inherits TaskParent
        Dim topX As New Hist3Dcolor_TopXColors
        Dim options As New Options_Color8UTopX
        Public Sub New()
            desc = "Classify every BGR pixel into some common colors"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            topX.mapTopX = options.topXcount
            topX.Run(src)

            Dim top As New List(Of Vec3b)
            For Each pt In topX.topXPixels
                top.Add(New Vec3b(pt.X, pt.Y, pt.Z))
            Next

            dst2 = src.Clone
            For y = 0 To src.Rows - 1
                For x = 0 To src.Cols - 1
                    Dim distances As New List(Of Single)
                    For Each pt In top
                        Dim vec = src.Get(Of Vec3b)(y, x)
                        distances.Add(Distance_Basics.distance3D(pt, New Vec3b(vec.Item0, vec.Item1, vec.Item2)))
                    Next
                    If distances.Count > 0 Then
                        Dim best = top(distances.IndexOf(distances.Min))
                        dst2.Set(Of Vec3b)(y, x, New Vec3b(best.Item0, best.Item1, best.Item2))
                    End If
                Next
            Next
            labels(2) = "The BGR image mapped to " + CStr(topX.mapTopX) + " colors"
        End Sub
    End Class







    ' https://github.com/AjinkyaChavan9/RGB-Color-Classifier-with-Deep-Learning-using-Keras-and-Tensorflow
    Public Class XR_Color8U_Common : Inherits TaskParent
        Dim common As New List(Of Vec3b)
        Dim commonScalar As List(Of Scalar) = {Scalar.Blue, Scalar.Green, Scalar.Red, Scalar.Yellow, Scalar.Pink, Scalar.Purple, Scalar.Brown,
                                                  Scalar.Gray, Scalar.Black, white}.ToList
        Public Sub New()
            For Each c In commonScalar
                common.Add(New Vec3b(c(0), c(1), c(2)))
            Next
            desc = "Classify every BGR pixel into some common colors"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            For y = 0 To src.Rows - 1
                For x = 0 To src.Cols - 1
                    Dim distances As New List(Of Single)
                    For Each pt In common
                        Dim vec = src.Get(Of Vec3b)(y, x)
                        distances.Add(Distance_Basics.distance3D(pt, New Vec3b(vec.Item0, vec.Item1, vec.Item2)))
                    Next
                    Dim best = common(distances.IndexOf(distances.Min))
                    dst2.Set(Of Vec3b)(y, x, New Vec3b(best.Item0, best.Item1, best.Item2))
                Next
            Next
            labels(2) = "The BGR image mapped to " + CStr(common.Count) + " common colors"
        End Sub
    End Class







    Public Class XR_Color8U_Smoothing : Inherits TaskParent
        Dim frames As New History_Basics
        Public Sub New()
            labels = {"", "", "Averaged BGR image over the last X frames", ""}
            dst0 = New Mat(dst0.Size(), MatType.CV_32FC3, 0)
            desc = "Merge that last X BGR frames to smooth out differences."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            frames.Run(src.Clone)
            frames.dst2.ConvertTo(dst2, MatType.CV_8UC3)
            labels(2) = "The image below is the average of " + CStr(frames.saveFrames.Count) + " the last BGR frames"
        End Sub
    End Class







    Public Class Color8U_Hue : Inherits TaskParent
        Public Sub New()
            desc = "Isolate those regions in the image that have a reddish hue."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim hsv As New Mat
            CvtColor(src, hsv, ColorConversionCodes.BGR2HSV)
            Dim loBins As New Scalar(0, 40, 32)
            Dim hiBins As New Scalar(180, 255, 255)
            InRange(hsv, loBins, hiBins, dst2)
        End Sub
    End Class







    Public Class XR_Color8U_BlackAndWhite : Inherits TaskParent
        Dim options As New Options_StdevGrid
        Public Sub New()
            labels = {"", "", "Mask to identify all 'black' regions", "Mask identifies all 'white' regions"}
            desc = "Create masks for black and white"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst1 = task.gray
            Threshold(dst1, dst2, options.minThreshold, 255, ThresholdTypes.BinaryInv)
            Threshold(dst1, dst3, options.maxThreshold, 255, ThresholdTypes.Binary)
        End Sub
    End Class






    Public Class Color8U_LeftRight : Inherits TaskParent
        Dim color8u As New Color8U_Basics
        Public Sub New()
            task.gOptions.stableDepthRGB.Checked = False
            desc = "Create a color transformation for both the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            color8u.Run(task.leftView)
            dst2 = color8u.dst3.Clone
            labels(2) = color8u.labels(2)

            color8u.Run(task.rightView)
            dst3 = color8u.dst3.Clone
            labels(3) = color8u.labels(2)
        End Sub
    End Class






    Public Class Color8U_Bricks : Inherits TaskParent
        Dim bricks As New Brick_Basics
        Public brickList As New List(Of brickData)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst0.Checked = True
            desc = "Attach a color8u class to each brick."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)
            dst0 = task.leftView
            dst2 = task.color8U.dst3

            Dim count As Integer
            dst1.SetTo(0)
            For Each brick As brickData In bricks.brickList
                If brick.rRect.Width > 0 Then
                    dst2(brick.lRect).CopyTo(dst1(brick.rRect))
                    brick.colorClass = task.color8U.dst2.Get(Of Byte)
                    count += 1
                End If
            Next

            dst3 = ShowAddweighted(dst1, task.rightView, labels(3))
            labels(3) += " " + CStr(count) + " bricks mapped into the right image."
        End Sub
    End Class





    Public Class Color8U_Edges : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "find fake edges between shades of the same color."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.color8U.dst3
            labels(2) = task.color8U.labels(2)

            Dim tmp As New cv.Mat
            CvtColor(dst2, tmp, cv.ColorConversionCodes.BGR2GRAY)
            edges.Run(tmp)
            dst3 = edges.dst2
            labels(3) = edges.labels(2)

            dst3.SetTo(0, task.edges.dst2)

            Static lastFrame As cv.Mat = dst3
            dst1 = dst3.Clone
            dst1.SetTo(0, lastFrame)

            lastFrame = dst3.Clone
        End Sub
    End Class





    Public Class Color8U_GrayHist : Inherits TaskParent
        Dim hist As New PlotMouse_Basics
        Public Sub New()
            hist.useDepthData = False
            hist.plotHist.maxRange = 255
            task.gOptions.HistBinBar.Value = 30
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Identify the average gray levels in the RedC cells."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            For Each rc In task.redC.rcList
                dst0(rc.rect).SetTo(rc.grayAvg, rc.mask)
            Next

            hist.Run(dst0)
            dst2 = hist.dst2
            labels(2) = hist.labels(2)

            dst3 = hist.dst3
            labels(3) = hist.labels(3)

            If task.gOptions.DebugCheckBox.Checked Then
                dst1.SetTo(0)
                task.gOptions.DebugCheckBox.Checked = False
            End If
            ' If heartbeatLTX() Then dst1.SetTo(0)
            dst1.SetTo(255, hist.mask)
        End Sub
    End Class





    Public Class Color8U_Views : Inherits TaskParent
        Dim color8URGB As New Color8U_Basics
        Dim color8ULeft As New Color8U_Basics
        Dim color8URight As New Color8U_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"", "RGB camera view", "Left View", "Right View"}
            desc = "Run Color8U_Basics for all 3 view (ZED has only 2.)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' Hist3DColor requires 3 channels so skip it...
            If task.fOptions.Color8USource.Text = "Hist3DColor_Basics" Then
                task.fOptions.Color8USource.Text = "LUT_Basics"
            End If

            color8URGB.Run(task.gray)
            dst1 = ApplyPal(color8URGB.dst2)

            color8ULeft.Run(task.leftView)
            dst2 = ApplyPal(color8ULeft.dst2)

            color8URight.Run(task.rightView)
            dst3 = ApplyPal(color8URight.dst2)
        End Sub
    End Class





    Public Class Color8U_RGB : Inherits TaskParent
        Dim color8U0 As New Color8U_Basics
        Dim color8U1 As New Color8U_Basics
        Dim color8U2 As New Color8U_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"", "Channel 0", "Channel 1", "Channel 2"}
            desc = "Run Color8U_Basics for all 3 view (ZED has only 2.)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' Hist3DColor requires 3 channels so skip it...
            If task.fOptions.Color8USource.Text = "Hist3DColor_Basics" Then
                task.fOptions.Color8USource.Text = "LUT_Basics"
            End If

            Dim splitMats() As cv.Mat = Split(task.color)
            color8U0.Run(splitMats(0))
            dst1 = ApplyPal(color8U0.dst2)

            color8U1.Run(splitMats(1))
            dst2 = ApplyPal(color8U1.dst2)

            color8U2.Run(splitMats(2))
            dst3 = ApplyPal(color8U2.dst2)
        End Sub
    End Class





    Public Class Color8U_HSV : Inherits TaskParent
        Dim color8U0 As New Color8U_Basics
        Dim color8U1 As New Color8U_Basics
        Dim color8U2 As New Color8U_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"", "Hue", "Saturation", "Value"}
            desc = "Run Color8U_Basics for all 3 view (ZED has only 2.)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' Hist3DColor requires 3 channels so skip it...
            If task.fOptions.Color8USource.Text = "Hist3DColor_Basics" Then
                task.fOptions.Color8USource.Text = "LUT_Basics"
            End If

            CvtColor(task.color, dst0, cv.ColorConversionCodes.BGR2HSV)
            Dim splitMats() As cv.Mat = Split(dst0)
            color8U0.Run(splitMats(0))
            dst1 = ApplyPal(color8U0.dst2)

            color8U1.Run(splitMats(1))
            dst2 = ApplyPal(color8U1.dst2)

            color8U2.Run(splitMats(2))
            dst3 = ApplyPal(color8U2.dst2)
        End Sub
    End Class




    Public Class Color8U_Lines : Inherits TaskParent
        Dim colorRGB As New Color8U_RGB
        Dim edges As New Edge_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst0.Checked = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Eliminate some lines by finding lines in R G and B separately"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            colorRGB.Run(emptyMat)

            CvtColor(colorRGB.dst1, dst0, cv.ColorConversionCodes.BGR2GRAY)
            edges.Run(dst0)
            dst1 = edges.dst2.Clone

            CvtColor(colorRGB.dst2, dst0, cv.ColorConversionCodes.BGR2GRAY)
            edges.Run(dst0)
            dst2 = edges.dst2.Clone

            CvtColor(colorRGB.dst3, dst0, cv.ColorConversionCodes.BGR2GRAY)
            edges.Run(dst0)
            dst3 = edges.dst2.Clone

            dst0 = (dst1 And dst2) And dst3
        End Sub
    End Class







    Public Class Color8U_LAB : Inherits TaskParent
        Dim color8U0 As New Color8U_Basics
        Dim color8U1 As New Color8U_Basics
        Dim color8U2 As New Color8U_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"", "LAB 0 ", "LAB 1", "LAB 2"}
            desc = "Run Color8U_Basics for all 3 view (ZED has only 2.)"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim lab As New cv.Mat
            CvtColor(src, lab, ColorConversionCodes.BGR2Lab)
            Dim splitMats() As cv.Mat = Split(lab)
            color8U0.Run(splitMats(0))
            dst1 = ApplyPal(color8U0.dst2)

            color8U1.Run(splitMats(1))
            dst2 = ApplyPal(color8U1.dst2)

            color8U2.Run(splitMats(2))
            dst3 = ApplyPal(color8U2.dst2)
        End Sub
    End Class




    Public Class Color8U_Ranges : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Use bricks to eliminate lines that are really just gradient noise."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.gray)
            dst2 = task.color8U.dst2.Clone
            dst3 = task.color8U.dst3.Clone
            dst1.SetTo(0)

            For Each r In task.gridRects
                Dim mm = GetMinMax(dst2(r))
                If mm.range <= 1 Then
                    dst3(r).SetTo(0)
                    src(r).CopyTo(dst1(r))
                End If
            Next
        End Sub
    End Class




    Public Class Color8U_FLess1 : Inherits TaskParent
        Dim fLess As New FeatureLess_Basics
        Public classCount As Integer
        Public Sub New()
            desc = "Use the featureLess regions to remove gradient edges and consolidate the color regions."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standaloneTest() Then
                dst2 = task.color8U.dst2.Clone
                dst3 = task.color8U.dst3.Clone
            End If

            fLess.Run(task.gray)

            classCount = task.color8U.classCount + 2
            Dim histogram As New Mat
            Dim ranges() As Rangef = {New Rangef(0, classCount)}
            Dim histArray(histogram.Rows - 1) As Single
            Dim mask As New Mat(New Size(dst2.Width + 2, dst2.Height + 2), MatType.CV_8U, 0)
            Dim rect As cv.Rect
            For Each rc In fLess.rcList
                If rc.Index = 0 Then Continue For
                CalcHist({dst2(rc.rect)}, {0}, New Mat, histogram, 1, {classCount}, ranges)
                histogram.GetArray(Of Single)(histArray)
                For i = 1 To histArray.Length - 1
                    If histArray(i) > 0 Then
                        Dim flags = FloodFillFlags.FixedRange Or (i << 8)
                        Dim count = FloodFill(dst2, mask, rc.maxDist, 255, rect, 0, 0, flags)
                    End If
                Next
                Exit For
            Next


            If standaloneTest() Then
                ' fLess.dst2.CopyTo(dst3, fLess.fLessMask)
            End If
        End Sub
    End Class
End Namespace