Imports System.IO : Imports System.Runtime.InteropServices
Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Edge_Basics : Inherits TaskParent
        Dim canny As Edge_Canny
        Dim binRed As Edge_BinarizedReduction
        Dim binSobel As Bin4Way_Sobel
        Dim sobel As Edge_Sobel
        Dim Laplacian As Edge_Laplacian
        Dim edges As Object
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Different edge algorithms but only after motion isolation."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static saveSelection As String = ""
            If saveSelection <> task.fOptions.EdgeMethods.Text Then
                saveSelection = task.fOptions.EdgeMethods.Text
                Select Case task.fOptions.EdgeMethods.Text
                    Case "Bin4Way_Sobel"
                        edges = New Bin4Way_Sobel
                    Case "Edge_BinarizedReduction"
                        edges = New Edge_BinarizedReduction
                    Case "Edge_Canny"
                        edges = New Edge_Canny
                    Case "Edge_Laplacian"
                        edges = New Edge_Laplacian
                    Case "Edge_Sobel"
                        edges = New Edge_Sobel
                End Select
            End If

            If src.Channels <> 1 Then src = task.gray

            edges.run(src)
            dst2 = edges.dst2
            labels(2) = traceName + " - selection = " + task.fOptions.EdgeMethods.Text
        End Sub
    End Class





    'Public Class XR_Edge_MotionFree : Inherits TaskParent
    '    Dim canny As New Edge_Canny
    '    Dim scharr As XR_Edge_Scharr
    '    Dim binRed As Edge_BinarizedReduction
    '    Dim binSobel As Bin4Way_Sobel
    '    Dim sobel As Edge_SobelNaive
    '    Dim colorGap As XR_Edge_ColorGap_CPP
    '    Dim deriche As Edge_Deriche_CPP
    '    Dim Laplacian As Edge_Laplacian
    '    Dim resizeAdd As Edge_ResizeAdd
    '    Dim edges As Object
    '    Public Sub New()
    '        desc = "Use Radio Buttons to select the different edge algorithms."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Static saveSelection As String = ""
    '        If saveSelection <> task.fOptions.EdgeMethods.Text Then
    '            saveSelection = task.fOptions.EdgeMethods.Text
    '            Select Case task.fOptions.EdgeMethods.Text
    '                Case "Edge_Canny"
    '                    edges = New Edge_Canny
    '                Case "Scharr"
    '                    edges = New XR_Edge_Scharr
    '                Case "Edge_BinarizedReduction"
    '                    edges = New Edge_BinarizedReduction
    '                Case "Bin4Way_Sobel"
    '                    edges = New Bin4Way_Sobel
    '                Case "Edge_Sobel"
    '                    edges = New Edge_Sobel
    '                Case "EdgeLine_Basics"
    '                    edges = New EdgeLine_Basics
    '                Case "Edge_Laplacian"
    '                    edges = New Edge_Laplacian
    '            End Select
    '        End If
    '        edges.run(src)
    '        dst2 = edges.dst2

    '        If dst2.Channels <> 1 Then CvtColor(dst2, dst2, ColorConversionCodes.BGR2GRAY)
    '        If dst2.Type <> MatType.CV_8UC1 Then dst2.ConvertTo(dst2, MatType.CV_8U)
    '        labels(2) = traceName + " - selection = " + task.fOptions.EdgeMethods.Text
    '    End Sub
    'End Class






    Public Class XR_Edge_DepthAndColor : Inherits TaskParent
        Dim shadow As New XR_Depth_Holes
        Dim dilate As New Dilate_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            OptionParent.findRadio("Dilate shape: Rect").Checked = True

            desc = "Find all the edges in an image include Canny from the grayscale image and edges of depth shadow."
            labels(2) = "Edges in color and depth after dilate"
            labels(3) = "Edges in color and depth no dilate"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            shadow.Run(src)

            If shadow.dst3.Channels <> 1 Then
                CvtColor(shadow.dst3, dst3, ColorConversionCodes.BGR2GRAY)
            Else
                dst3 = shadow.dst3.Clone
            End If
            dst3 += Threshold(task.edges.dst2, task.edges.dst2, 1, 255, ThresholdTypes.Binary)

            dilate.Run(dst3)
            dilate.dst2.SetTo(0, shadow.dst2)
            dst2 = dilate.dst2
            labels(2) = dilate.labels(2)
        End Sub
    End Class




    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class XR_Edge_Scharr : Inherits TaskParent
        Dim options As New Options_Edges
        Public Sub New()
            labels(3) = "x field + y field in CV_32F format"
            desc = "Scharr is most accurate with 3x3 kernel."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Channels <> 1 Then src = task.gray
            Dim xField As New Mat
            Scharr(src, xField, MatType.CV_32FC1, 1, 0)
            Dim yField As New Mat
            Scharr(src, yField, MatType.CV_32FC1, 0, 1)
            Add(xField, yField, dst3)
            dst3.ConvertTo(dst2, MatType.CV_8U, options.scharrMultiplier)
        End Sub
    End Class






    ' https://www.learnopencvb.com/non-photorealistic-rendering-using-opencv-python-c/
    Public Class XR_Edge_Preserving : Inherits TaskParent
        Dim options As New Options_Edges
        Public Sub New()
            labels(3) = "Edge preserving blur for BGR depth image above"
            desc = "OpenCV's edge preserving filter."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If options.recurseCheck Then
                EdgePreservingFilter(src, dst2, EdgePreservingMethods.RecursFilter, options.EP_Sigma_s, options.EP_Sigma_r)
            Else
                EdgePreservingFilter(src, dst2, EdgePreservingMethods.NormconvFilter, options.EP_Sigma_s, options.EP_Sigma_r)
            End If
            If options.recurseCheck Then
                EdgePreservingFilter(task.depthRGB, dst3, EdgePreservingMethods.RecursFilter, options.EP_Sigma_s, options.EP_Sigma_r)
            Else
                EdgePreservingFilter(task.depthRGB, dst3, EdgePreservingMethods.NormconvFilter, options.EP_Sigma_s, options.EP_Sigma_r)
            End If
        End Sub
    End Class







    '  https://docs.opencvb.org/3.1.0/d0/da5/tutorial_ximgproc_prediction.html
    'Public Class XR_Edge_RandomForest_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Dim rgbData() As Vec3b
    '    Dim options As New Options_Edges2
    '    Public Sub New()
    '        desc = "Detect edges using structured forests - Opencv Contrib"
    '        ReDim rgbData(dst2.Total - 1)
    '        labels(3) = "Thresholded Edge Mask (use slider to adjust)"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        If standalone And task.testAllRunning Then
    '            SetTrueText("The RandomForest edge detection takes so long " +
    '                        "that it is not tested during 'Test All' overnight runs.")
    '            Exit Sub
    '        End If
    '        options.Run()

    '        If task.fOptions.FrameHistoryCount.Value < 100 Then SetTrueText("On the first call only, it takes a few seconds to load the randomForest model.", New cv.Point(10, 100))

    '        ' why not do this in the constructor?  Because the message is held up by the lengthy process of loading the model.
    '        If task.fOptions.FrameHistoryCount.Value = 5 Then
    '            Dim modelInfo = New FileInfo(task.homeDir + "Data/model.yml.gz")
    '            cPtr = Edge_RandomForest_Open(modelInfo.FullName)
    '        End If
    '        If task.fOptions.FrameHistoryCount.Value > 5 Then ' the first images are skipped so the message above can be displayed.
    '            src.GetArray(Of Vec3b)(rgbData)
    '            Dim handleRGB = GCHandle.Alloc(rgbData, GCHandleType.Pinned)
    '            Dim imagePtr = Edge_RandomForest_Run(cPtr, handleRGB.AddrOfPinnedObject(), src.Rows, src.Cols)
    '            handleRGB.Free()

    '            Threshold(Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8U, imagePtr), dst3, options.edgeRFthreshold, 255, ThresholdTypes.Binary)
    '        End If
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = Edge_RandomForest_Close(cPtr)
    '    End Sub
    'End Class








    Public Class XR_Edge_DCTfrequency : Inherits TaskParent
        Dim options As New Options_Edges2
        Public Sub New()
            labels(3) = "Mask for the isolated frequencies"
            desc = "Find edges by removing all the highest frequencies."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim frequencies As New Mat
            Dim src32f As New Mat
            task.gray.ConvertTo(src32f, MatType.CV_32F, 1 / 255)
            Dct(src32f, frequencies, DctFlags.None)

            Dim roi As New cv.Rect(0, 0, options.removeFrequencies, src32f.Height)
            If roi.Width > 0 Then frequencies(roi).SetTo(0)
            labels(2) = "Highest " + CStr(options.removeFrequencies) + " frequencies removed from RGBDepth"

            Dct(frequencies, src32f, DctFlags.Inverse)
            src32f.ConvertTo(dst2, MatType.CV_8UC1, 255)
            Threshold(dst2, dst3, options.dctThreshold, 255, ThresholdTypes.Binary)
        End Sub
    End Class







    Public Class XR_Edge_DCTinput : Inherits TaskParent
        Dim edges As New Edge_Basics
        Dim dct As New DCT_FeatureLess
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            labels(2) = "Canny edges produced from original grayscale image"
            labels(3) = "Edges produced with featureless regions cleared"
            desc = "Use the featureless regions to enhance the edge detection"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.edges.dst2.Clone
            labels(2) = task.edges.labels(2)

            dct.Run(src)
            dst1 = src.SetTo(white, dct.dst2)
            edges.Run(dst1)
            dst3 = edges.dst2
            labels(3) = edges.labels(2)
        End Sub
    End Class







    Public Class XR_Edge_Consistent : Inherits TaskParent
        Dim saveFrames As New List(Of Mat)
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Edges that are consistent for x number of frames"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then saveFrames = New List(Of Mat)

            dst1 = task.edges.dst2.Clone
            saveFrames.Add(dst1)
            If saveFrames.Count > task.fOptions.FrameHistoryCount.Value Then saveFrames.RemoveAt(0)

            dst2 = saveFrames(0)
            labels(2) = task.edges.labels(2)
            For i = 1 To saveFrames.Count - 1
                dst2 = saveFrames(i) And dst2
            Next

            dst3 = src
            dst3.SetTo(Scalar.Black, dst2)
        End Sub
    End Class






    Public Class Edge_BinarizedReduction : Inherits TaskParent
        Dim edges As New Bin4Way_Sobel
        Dim reduction As New Reduction_Basics
        Public Sub New()
            desc = "Visualize the impact of reduction on Edge_BinarizeSobel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            reduction.Run(task.gray)
            dst3 = reduction.dst2
            edges.Run(dst3)
            dst2 = edges.mats.mat(0)
        End Sub
    End Class








    Public Class XR_Edge_BinarizedBrightness : Inherits TaskParent
        Dim edges As New Edge_Basics
        Dim bright As New Brightness_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            labels(2) = "Edges for the same image before brightness."
            desc = "Visualize the impact of brightness on Edge Detection"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.edges.dst2
            labels(2) = task.edges.labels(2)

            bright.Run(src)
            edges.Run(bright.dst2)
            dst3 = edges.dst2
            labels(3) = edges.labels(2)
        End Sub
    End Class










    Public Class XR_Edge_SobelLRBinarized : Inherits TaskParent
        Dim edges As New Bin4Way_Sobel
        Public Sub New()
            labels = {"", "", "Horizontal Sobel - Left View", "Horizontal Sobel - Right View"}
            desc = "Isolate edges in the left and right views."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.mouseClickFlag Then task.mouseClickFlag = False ' preempt use of quadrants.

            edges.Run(task.leftView)
            dst2 = If(standaloneTest(), ShowAddweighted(edges.dst2, task.leftView, labels(2)), edges.dst2)

            edges.Run(task.rightView)
            dst3 = If(standaloneTest(), ShowAddweighted(edges.dst2, task.rightView, labels(3)), edges.dst2)
        End Sub
    End Class








    Public Class XR_Edge_Matching : Inherits TaskParent
        Dim match As New Match_Basics
        Dim redRects As New List(Of Integer)
        Dim options As New Options_EdgeMatching
        Public Sub New()
            task.gOptions.GridSlider.Value = 16
            desc = "Match edges in the left and right views to determine distance"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.leftView
            dst3 = task.rightView

            Dim maxLocs(task.grid.rects.Count - 1) As Integer
            Dim highlights As New List(Of Integer)
            For i = 0 To task.grid.rects.Count - 1
                Dim r = task.grid.rects(i)
                Dim width = If(r.X + r.Width + options.searchDepth < dst2.Width,
                                          r.Width + options.searchDepth, dst2.Width - r.X - 1)
                Dim searchgr = New cv.Rect(r.X, r.Y, width, r.Height)
                match.template = dst3(r)
                match.Run(dst2(searchgr))

                maxLocs(i) = match.newRect.X
                If match.correlation > options.threshold Or redRects.Contains(i) Then
                    highlights.Add(i)
                    SetTrueText(match.correlation.ToString(fmt2), New cv.Point(r.X, r.Y), 3)
                End If
            Next

            If options.overlayChecked Then
                dst2.SetTo(Scalar.All(255), task.grid.Mask)
                dst3.SetTo(Scalar.All(255), task.grid.Mask)
            End If

            Dim _cvtInline As New Mat
            CvtColor(dst2, _cvtInline, ColorConversionCodes.GRAY2BGR)
            dst2 = If(dst2.Channels() = 3, dst2, _cvtInline)
            CvtColor(dst3, _cvtInline, ColorConversionCodes.GRAY2BGR)
            dst3 = If(dst3.Channels() = 3, dst3, _cvtInline)
            If options.highlightChecked Then
                labels(2) = "Matched grid segments in dst3 with disparity"
                For Each i In highlights
                    Dim r = task.grid.rects(i)
                    Rectangle(dst3, r, Scalar.Red, 2)
                    r.X += maxLocs(i)
                    Rectangle(dst2, r, Scalar.Red, 2)
                    SetTrueText(CStr(maxLocs(i)), New cv.Point(r.X, r.Y), 2)
                Next
            Else
                labels(2) = "Click in dst3 to highlight segment in dst2"
                If options.clearChecked Then
                    redRects.Clear()
                    task.gridROIclicked = 0
                    options.clearChecked = False
                End If
                If task.gridROIclicked Then
                    If redRects.Contains(task.gridROIclicked) = False Then redRects.Add(task.gridROIclicked)
                    For Each i In redRects
                        Dim r = task.grid.rects(i)
                        Rectangle(dst3, r, Scalar.Red, 2)
                        r.X += maxLocs(i)
                        Rectangle(dst2, r, Scalar.Red, 2)
                        SetTrueText(CStr(maxLocs(i)), New cv.Point(r.X, r.Y), 2)
                    Next
                End If
            End If
            labels(3) = "Grid segments > " + options.threshold.ToString("#0%") + " correlation coefficient"
        End Sub
    End Class








    ' https://scikit-image.org/docs/dev/auto_examples/color_exposure/plot_adapt_rgb.html#sphx-glr-auto-examples-color-exposure-plot-adapt-rgb-py
    Public Class Edge_RGB : Inherits TaskParent
        Dim sobel As New Edge_Sobel
        Public Sub New()
            desc = "Combine the edges from all 3 channels"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim img32f As New Mat
            src.ConvertTo(img32f, MatType.CV_32FC3)
            Dim splitMats() As Mat = Split(img32f)
            For i = 0 To 3 - 1
                Normalize(splitMats(i), splitMats(i), 0, 255, NormTypes.MinMax)
            Next
            Merge(splitMats, img32f)
            img32f.ConvertTo(dst2, MatType.CV_8UC3)
            For i = 0 To 3 - 1
                sobel.Run(splitMats(i))
                splitMats(i) = 255 - sobel.dst2
            Next
            Merge(splitMats, dst2)
        End Sub
    End Class







    ' https://scikit-image.org/docs/dev/auto_examples/color_exposure/plot_adapt_rgb.html#sphx-glr-auto-examples-color-exposure-plot-adapt-rgb-py
    Public Class XR_Edge_HSV : Inherits TaskParent
        Dim edges As New Edge_RGB
        Public Sub New()
            desc = "Combine the edges from all 3 HSV channels"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim hsv As New Mat
            CvtColor(src, hsv, ColorConversionCodes.BGR2HSV)
            edges.Run(hsv)
            dst2 = edges.dst2
        End Sub
    End Class





    'Public Class XR_Edge_ColorGap_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Dim gap As New Edge_ColorGap_VB
    '    Public Sub New()
    '        cPtr = Edge_ColorGap_Open()
    '        desc = "Using grayscale image to identify color gaps which imply an edge - C++ version"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Static distanceSlider = OptionParent.FindSlider("Input pixel distance")
    '        Static diffSlider = OptionParent.FindSlider("Input pixel difference")
    '        Dim diff = diffSlider.Value

    '        If src.Channels() <> 1 Then src = task.gray

    '        Dim dataSrc(src.Total * src.ElemSize) As Byte
    '        src.GetArray(Of Byte)(dataSrc)
    '        Dim handleSrc = GCHandle.Alloc(dataSrc, GCHandleType.Pinned)
    '        Dim imagePtr = Edge_ColorGap_Run(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, distanceSlider.Value And 254, diff)
    '        handleSrc.Free()

    '        If imagePtr <> 0 Then dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8U, imagePtr).Clone
    '        dst3.SetTo(0)
    '        src.CopyTo(dst3, Not dst2)
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = Edge_ColorGap_Close(cPtr)
    '    End Sub
    'End Class










    Public Class Edge_ColorGap_VB : Inherits TaskParent
        Dim options As New Options_Edges3
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True

            labels = {"", "Vertical and Horizontal edges", "Vertical edges", "Horizontal edges"}
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            dst3 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Using grayscale image to identify color gaps which imply an edge - VB edition"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Channels() <> 1 Then src = task.gray
            dst2.SetTo(0)
            Dim half = options.gapDistance / 2
            Dim pix1 As Integer, pix2 As Integer
            For y = 0 To dst1.Height - 1
                For x = options.gapDistance To dst1.Width - options.gapDistance - 1
                    pix1 = src.Get(Of Byte)(y, x)
                    pix2 = src.Get(Of Byte)(y, x + options.gapDistance)
                    If Math.Abs(pix1 - pix2) >= options.gapdiff Then dst2.Set(Of Byte)(y, x + half, 255)
                Next
            Next

            dst3.SetTo(0)
            For y = options.gapDistance To dst1.Height - options.gapDistance - 1
                For x = 0 To dst1.Width - 1
                    pix1 = src.Get(Of Byte)(y, x)
                    pix2 = src.Get(Of Byte)(y + options.gapDistance, x)
                    If Math.Abs(pix1 - pix2) >= options.gapdiff Then dst3.Set(Of Byte)(y + half, x, 255)
                Next
            Next

            dst1 = dst2 Or dst3
        End Sub
    End Class





    Public Class XR_Edge_Reduction : Inherits TaskParent
        Dim reduction As New Reduction_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            task.fOptions.ReductionColor.Value = 1
            desc = "Find edges in the reduction image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            reduction.Run(src)
            dst3 = reduction.dst2
            labels(3) = reduction.labels(2)

            dst2 = task.edges.dst2
            labels(2) = task.edges.labels(2)
        End Sub
    End Class







    Public Class XR_Edge_DepthTiers : Inherits TaskParent
        Dim edge As New Edge_Basics
        Dim tiers As New XR_Depth_Tiers
        Public Sub New()
            labels = {"", "", "Edge_Canny output for the depth regions", "Identified regions "}
            desc = "Find the edges for the depth tiers."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            tiers.Run(src)
            dst3 = tiers.dst3

            Dim _edge_cvt As New Mat
            CvtColor(dst3, _edge_cvt, ColorConversionCodes.BGR2GRAY)
            edge.Run(_edge_cvt)
            dst2 = edge.dst2
        End Sub
    End Class








    'https://docs.opencvb.org/3.1.0/da/d22/tutorial_py_canny.html
    Public Class Edge_CannyHistory : Inherits TaskParent
        Dim options As New Options_Canny
        Public Sub New()
            labels = {"", "", "Canny using L1 Norm", ""}
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            dst3 = New Mat(dst3.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Show canny edge over the last X frame (see global option 'FrameHistory')"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If src.Channels() <> 1 Then src = task.gray

            Canny(src, dst2, options.threshold1, options.threshold2, options.aperture, True)
            Static frameList As New List(Of Mat)
            If task.optionsChanged Then frameList.Clear()
            frameList.Add(dst2)
            dst3.SetTo(0)
            For Each m In frameList
                dst3 = dst3 Or m
            Next
            If frameList.Count >= task.fOptions.FrameHistoryCount.Value Then frameList.RemoveAt(0)
        End Sub
    End Class






    Public Class Edge_ResizeAdd : Inherits TaskParent
        Dim options As New Options_Edges4
        Dim options1 As New Options_Diff
        Public Sub New()
            desc = "Find edges using a resize, subtract, and threshold."
            labels(2) = "Edges found with just resizing"
            labels(3) = "Found edges added to grayscale image source."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            options1.Run()

            Dim gray = src
            If src.Channels() <> 1 Then gray = task.gray
            Dim newFrame = gray(New Range(options.vertPixels, gray.Rows - options.vertPixels),
                                New Range(options.horizPixels, gray.Cols - options.horizPixels))
            Resize(newFrame, newFrame, gray.Size(), 0, 0, InterpolationFlags.Nearest)
            Absdiff(gray, newFrame, dst2)
            Threshold(dst2, dst2, options1.pixelDiffThreshold, 255, ThresholdTypes.Binary)
            Add(gray, dst2, dst3)
        End Sub
    End Class







    Public Class XR_Edge_CannyCombined : Inherits TaskParent
        Dim canny As New Edge_CannyHistory
        Dim edges As New Edge_ResizeAdd
        Public Sub New()
            desc = "Combine the results of Edge_ResizeAdd and Canny"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            canny.Run(src)
            edges.Run(canny.dst2)
            dst2 = canny.dst2 Or edges.dst2
        End Sub
    End Class






    Public Class Edge_SobelCustomV : Inherits TaskParent
        Public Sub New()
            labels = {"", "", "Sobel Custom 1", "Sobel Custom 2"}
            desc = "Show Sobel edge detection a custom vertical kernel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Filter2D(src, dst1, MatType.CV_32F, Mat.FromPixelData(3, 3, MatType.CV_32FC1, New Single() {1, 0, -1, 2, 0, -2, 1, 0, -1}))
            dst1.ConvertTo(dst2, src.Type)
            Filter2D(src, dst1, MatType.CV_32F, Mat.FromPixelData(3, 3, MatType.CV_32FC1, New Single() {3, 0, -3, 10, 0, -10, 3, 0, -3}))
            dst1.ConvertTo(dst3, src.Type)
        End Sub
    End Class







    Public Class Edge_SobelCustomH : Inherits TaskParent
        Public Sub New()
            labels = {"", "", "Sobel Custom 1", "Sobel Custom 2"}
            desc = "Show Sobel edge detection a custom horizontal kernel"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Filter2D(src, dst1, MatType.CV_32F, Mat.FromPixelData(3, 3, MatType.CV_32FC1, New Single() {1, 2, 1, 0, 0, 0, -1, -2, -1}))
            dst1.ConvertTo(dst2, src.Type)
            Filter2D(src, dst1, MatType.CV_32F, Mat.FromPixelData(3, 3, MatType.CV_32FC1, New Single() {3, 10, 3, 0, 0, 0, -3, -10, -3}))
            dst1.ConvertTo(dst3, src.Type)
        End Sub
    End Class








    Public Class Edge_SobelCustom : Inherits TaskParent
        Dim edgesV As New Edge_SobelCustomV
        Dim edgesH As New Edge_SobelCustomH
        Dim options As New Options_Edges4
        Public Sub New()
            labels = {"", "", "Sobel Custom 1", "Sobel Custom 2"}
            desc = "Show Sobel edge detection with custom horizont and vertical kernels"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If options.horizonCheck Then
                edgesH.Run(src)
                dst2 = edgesH.dst2
                dst3 = edgesH.dst3
            End If

            If options.verticalCheck Then edgesV.Run(src)

            If options.horizonCheck And options.verticalCheck Then
                dst2 = ShowAddweighted(edgesV.dst2, dst2, labels(2))
                labels(2) += " vertical Sobel"
                dst3 = ShowAddweighted(edgesV.dst3, dst3, labels(3))
                labels(2) += " horizontal Sobel"
            ElseIf options.verticalCheck Then
                dst2 = edgesV.dst2.Clone
                dst3 = edgesV.dst3.Clone
            End If
        End Sub
    End Class








    Public Class XR_Edge_SobelCustomLeftRight : Inherits TaskParent
        Dim custom As New Edge_SobelCustom
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"Left Image Custom 1", "Left Image Custom 2", "Right Image Custom 1", "Right Image Custom 2"}
            desc = "Show Sobel edge detection for both left and right images"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            custom.Run(task.leftView)
            dst0 = custom.dst2.Clone
            dst1 = custom.dst3.Clone

            custom.Run(task.rightView)
            dst2 = custom.dst2
            dst3 = custom.dst3
        End Sub
    End Class








    Public Class XR_Edge_Projection : Inherits TaskParent
        Dim valley As New HistValley_OptionsAuto
        Dim edges As New Edge_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            labels(3) = "Canny edges (red) and edges in back projection (blue)"
            desc = "Find the edges in the HistValley_FromPeaks backprojection"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = task.edges.dst2

            valley.Run(src)
            dst2 = valley.dst1

            edges.Run(dst1)

            Dim offset = 1
            Dim r1 = New cv.Rect(offset, offset, dst2.Width - offset - 1, dst2.Height - offset - 1)
            Dim r2 = New cv.Rect(0, 0, dst2.Width - offset - 1, dst2.Height - offset - 1)
            dst3.SetTo(white)
            dst3(r1).SetTo(Scalar.Blue, edges.dst2(r2))
            dst3.SetTo(Scalar.Red, dst1)
            labels(2) = valley.labels(3)
        End Sub
    End Class






    Public Class XR_Edge_RedC : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public mats As New Mat_4Click
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            labels(2) = "Canny Edges (0), RedCloud output (1), RedCloud Edges(2), 0 And'd with 2"
            labels(3) = "Cell boundaries that are also real edges."
            desc = "Identify cell boundaries that are also edges."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            mats.mat(0) = task.edges.dst2

            edges.Run(task.redC.dst2)
            mats.mat(1) = edges.dst2
            labels(3) = task.redC.labels(2)

            Dim _edges_cvt As New Mat
            CvtColor(task.redC.dst2, _edges_cvt, ColorConversionCodes.BGR2GRAY)
            edges.Run(_edges_cvt)
            mats.mat(2) = edges.dst2

            mats.mat(3) = mats.mat(2).SetTo(0, Not mats.mat(0))

            mats.Run(emptyMat)
            dst2 = mats.dst2
            dst3 = mats.dst3
        End Sub
    End Class







    Public Class Edge_CannyAccum : Inherits TaskParent
        Dim accum As New AddWeighted_Accumulate
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            labels(2) = "Accumulated canny edges."
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Accumulate Canny edges to highlight all real edges better."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            accum.Run(task.edges.dst2)
            dst2 = accum.dst2
        End Sub
    End Class





    Public Class XR_Edge_CloudSegments : Inherits TaskParent
        Dim segments As New Histogram_CloudSegments
        Dim edges As New Edge_Sobel
        Public Sub New()
            desc = "Build edges from the cv.Point cloud segments from Histogram_Cloud - simplistic approach"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            segments.Run(src)
            dst3 = segments.dst3
            edges.Run(dst3)
            dst2 = segments.dst3
        End Sub
    End Class




    'Public Class Edge_DiffX_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public segments As New Histogram_CloudSegments
    '    Public Sub New()
    '        cPtr = Edge_DiffX_Open()
    '        desc = "Ignore edges with zero - in C++ because it needs to be optimized."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        segments.Run(task.pcSplit(0))
    '        src = segments.dst1 ' the byte version of the segmented image.

    '        Dim cppData(src.Total * src.ElemSize - 1) As Byte
    '        src.GetArray(Of Byte)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = Edge_DiffX_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, src.Channels)
    '        handleSrc.Free()

    '        dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC1, imagePtr)
    '        dst3 = segments.dst3
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        Edge_DiffX_Close(cPtr)
    '    End Sub
    'End Class





    'Public Class Edge_DiffY_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public segments As New Histogram_CloudSegments
    '    Public Sub New()
    '        cPtr = Edge_DiffY_Open()
    '        desc = "Ignore edges with zero - in C++ because it needs to be optimized."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        segments.Run(task.pcSplit(1))
    '        src = segments.dst1 ' the byte version of the segmented image.

    '        Dim cppData(src.Total * src.ElemSize - 1) As Byte
    '        src.GetArray(Of Byte)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = Edge_DiffY_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, src.Channels)
    '        handleSrc.Free()

    '        dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC1, imagePtr)
    '        dst3 = segments.dst3
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        Edge_DiffY_Close(cPtr)
    '    End Sub
    'End Class





    'Public Class Edge_DiffZ_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public segments As New Histogram_CloudSegments
    '    Public Sub New()
    '        cPtr = Edge_DiffY_Open()
    '        desc = "Ignore edges with zero - in C++ because it needs to be optimized."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        segments.Run(task.pcSplit(2))
    '        src = segments.dst1 ' the byte version of the segmented image.

    '        Dim cppData(src.Total * src.ElemSize - 1) As Byte
    '        src.GetArray(Of Byte)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = Edge_DiffY_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, src.Channels)
    '        handleSrc.Free()

    '        dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC1, imagePtr)
    '        dst3 = segments.dst3
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        Edge_DiffY_Close(cPtr)
    '    End Sub
    'End Class







    'Public Class XR_Edge_DiffXYZ : Inherits TaskParent
    '    Dim diffX As New Edge_DiffX_CPP
    '    Dim diffY As New Edge_DiffY_CPP
    '    Dim diffZ As New Edge_DiffZ_CPP
    '    Dim mats As New Mat_4Click
    '    Public Sub New()
    '        desc = "Combine the edges found in Edge_DiffX/Y/Z and Edge_DiffY of the cloud XY values"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        diffX.Run(src)
    '        mats.mat(0) = diffX.dst3

    '        diffY.Run(src)
    '        mats.mat(1) = diffY.dst3

    '        diffZ.Run(src)
    '        mats.mat(2) = diffZ.dst3

    '        mats.mat(3) = diffX.dst2 Or diffY.dst2 ' diffz is too much...

    '        mats.Run(emptyMat)
    '        dst2 = mats.dst2
    '        dst3 = mats.dst3
    '    End Sub
    'End Class







    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/laplace_operator/laplace_operator.html
    Public Class XR_Edge_LaplacianColor : Inherits TaskParent
        Dim options As New Options_LaplacianKernels
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            If standalone Then labels(3) = "Laplacian of DepthRGB"
            desc = "Show Laplacian edge detection with varying kernel sizes"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            GaussianBlur(dst2, dst2, New Size(options.gaussiankernelSize, options.gaussiankernelSize), 0, 0)
            Laplacian(dst2, dst2, MatType.CV_8U, options.LaplaciankernelSize, 1, 0)
            ConvertScaleAbs(dst2, dst2)
            Threshold(dst2, dst2, options.threshold, 255, ThresholdTypes.Binary)
        End Sub
    End Class







    Public Class Edge_Laplacian : Inherits TaskParent
        Dim options As New Options_LaplacianKernels
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Show Laplacian edge detection with varying kernel sizes"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If src.Channels <> 1 Then src = task.gray
            Laplacian(src, dst2, MatType.CV_8U, options.LaplaciankernelSize, 1, 0)
            ConvertScaleAbs(dst2, dst2)
            Threshold(dst2, dst2, options.threshold, 255, ThresholdTypes.Binary)
        End Sub
    End Class






    Public Class XR_Edge_Sweep : Inherits TaskParent
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Sweep through the various edge algorithms"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static frm = OptionParent.FindFrm("Options_Edge_Basics Radio Buttons")

            If heartbeatLTX() Then
                Dim index = task.fOptions.EdgeMethods.SelectedIndex + 1
                If index >= task.fOptions.EdgeMethods.Items.Count Then index = 0
                task.fOptions.EdgeMethods.SelectedIndex = index
            End If

            dst2 = task.edges.dst2

            labels(2) = task.edges.labels(2)
            labels(2) = strOut
        End Sub
    End Class







    ' https://github.com/opencv/opencv_contrib/blob/master/modules/ximgproc/samples/dericheSample.py
    'Public Class Edge_Deriche_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public options As New Options_Edges3
    '    Public Sub New()
    '        cPtr = Edge_Deriche_Open()
    '        labels(3) = "Image enhanced with Deriche results"
    '        desc = "Edge detection using the Deriche X and Y gradients"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        options.Run()
    '        If src.Channels <> 3 Then src = task.color.Clone

    '        Dim dataSrc(src.Total - 1) As Vec3b
    '        src.GetArray(Of Vec3b)(dataSrc)
    '        Dim handleSrc = GCHandle.Alloc(dataSrc, GCHandleType.Pinned)
    '        Dim imagePtr = Edge_Deriche_Run(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, options.alpha, options.omega)
    '        handleSrc.Free()

    '        dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC3, imagePtr).Clone
    '        dst3 = src Or dst2
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = Edge_Deriche_Close(cPtr)
    '    End Sub
    'End Class






    'Public Class XR_Edge_DericheFiltered : Inherits TaskParent
    '    Dim deriche As New Edge_Deriche_CPP
    '    Public Sub New()
    '        desc = "Filter the data from the Deriche algorithm to highlight the edges."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        deriche.Run(src)
    '        dst3 = deriche.dst2
    '        labels(3) = deriche.labels(2)

    '        CvtColor(dst3, dst1, ColorConversionCodes.BGR2GRAY)
    '        Threshold(dst1, dst2, deriche.options.threshold, 255, ThresholdTypes.Binary)

    '        labels(2) = "All edges above the " + CStr(deriche.options.threshold) + " threshold in the grayscale copy of dst2"
    '    End Sub
    'End Class





    Public Class XR_Edge_MeanSubtraction : Inherits TaskParent
        Dim canny As New Edge_Canny
        Dim LRMeanSub As New MeanSubtraction_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Use canny on the left image of the meanSubtraction task algorithm."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            LRMeanSub.Run(src)

            canny.Run(LRMeanSub.dst2)

            If task.optionsChanged Then
                dst2 = canny.dst2.Clone
            Else
                canny.dst2.CopyTo(dst2, task.motion.motionMask)
            End If

            If standaloneTest() Then
                dst3 = task.edges.dst2 - dst2
                labels(3) = "Diff of mean subtraction canny image and normal canny"
            End If
        End Sub
    End Class






    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class XR_Edge_SobelQT : Inherits TaskParent
        Public Sub New()
            desc = "Show Sobel vertical and horizontal edge detection no options."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Sobel(task.gray, dst0, MatType.CV_32F, 1, 0, 3)
            Sobel(task.gray, dst1, MatType.CV_32F, 0, 1, 3)

            Dim diagonal As New Mat
            Sobel(task.gray, diagonal, MatType.CV_32F, 1, 1, 3)

            dst2 = (dst1 + dst0 + diagonal).ToMat
            ConvertScaleAbs(dst2, dst2)
        End Sub
    End Class





    Public Class XR_Edge_NoDepth : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"", "", "All edges available", "Below - edges without depth, Above - edges with depth (color from contour.)"}
            desc = "Find the edges where there is depth and no depth."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.gray)
            dst2 = edges.dst2

            dst3.SetTo(0)
            dst2.CopyTo(dst3, task.noDepthMask)

            dst1.SetTo(0)
            dst2.CopyTo(dst1, task.depthmask)
        End Sub
    End Class





    Public Class XR_Edge_CloudData : Inherits TaskParent
        Dim prep As New RedPrep_Core
        Dim edges As New Edge_Basics
        Public Sub New()
            desc = "Find the lines in the RedPrep_Core output"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            prep.Run(src)
            dst2 = prep.dst2

            edges.Run(dst2)
            dst3 = edges.dst2
        End Sub
    End Class







    Public Class XR_Edge_Stability : Inherits TaskParent
        Dim gEdges As New XR_Brick_EdgeFlips
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            desc = "Measure the stability of edges in each grid Rect"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            gEdges.Run(src)
            dst2 = task.edges.dst2

            Dim popSorted As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
            Dim pops As New List(Of Integer)
            For i = 0 To gEdges.featureRects.Count - 1
                Dim roi = gEdges.featureRects(i)
                Dim pop = CountNonZero(dst2(roi))
                pops.Add(pop)
                popSorted.Add(pop, i)
                Rectangle(dst2, roi, Scalar.All(255), task.lineWidth)
            Next

            Dim popAverage = If(pops.Count > 0, pops.Average, 0)
            Dim popMin = If(pops.Count > 0, pops.Min, 0)
            Dim popMax = If(pops.Count > 0, pops.Max, 0)
            labels(2) = CStr(gEdges.featureRects.Count) + " feature rects with an average population of " +
                                 popAverage.ToString(fmt1) + " and with min = " + CStr(popMin) +
                                 " and max = " + CStr(popMax) + ".  Circled cell has max features."
            If pops.Count > 0 Then
                Dim index = pops.IndexOf(pops.Max)
                Dim gSize = task.gridWH
                Dim pt = New cv.Point(gEdges.featureRects(index).X + gSize / 2, gEdges.featureRects(index).Y + gSize / 2)
                Circle(dst2, pt, gSize * 1.5, 255, task.lineWidth * 2)

                dst3.SetTo(0)
                Circle(dst3, pt, gSize * 1.5, 255, task.lineWidth * 2)
                Dim count As Integer
                For Each index In popSorted.Values
                    Rectangle(dst3, gEdges.featureRects(index), white, task.lineWidth)
                    count += 1
                    If count >= 20 Then Exit For
                Next
            End If
        End Sub
    End Class






    Public Class XR_Edge_LeftRightDepth : Inherits TaskParent
        Dim edgesLR As New Edge_LeftRight
        Public ptLeft As New List(Of cv.Point)
        Public ptRight As New List(Of cv.Point)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(2) = "Move mouse to confirm edges are in both images "
            dst1 = New Mat(dst0.Size, MatType.CV_8U, 0)
            desc = "Confirm that any edges under the mouse is in both the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edgesLR.Run(emptyMat)
            dst2 = edgesLR.dst2
            dst3 = edgesLR.dst3

            Dim lp = New lpData(New cv.Point(0, task.mouseMovePoint.Y),
                                New cv.Point(dst2.Width, task.mouseMovePoint.Y))

            Dim r = New cv.Rect(lp.p1.X, lp.p1.Y, dst2.Width, 1)
            Dim tmp As New Mat
            FindNonZero(dst2(r), tmp)

            ptLeft.Clear()
            For i = 0 To tmp.Rows - 1
                Dim pt = tmp.Get(Of cv.Point)(i, 0)
                Dim depth = task.pcSplit(2).Get(Of Single)(pt.Y, pt.X)
                If depth > 0 Then
                    ptLeft.Add(pt)
                    SetTrueText(depth.ToString(fmt1), pt, 1)
                End If
            Next

            FindNonZero(dst2(r), tmp)

            ptRight.Clear()
            For i = 0 To tmp.Rows - 1
                Dim pt = tmp.Get(Of cv.Point)(i, 0)
                Dim depth = task.pcSplit(2).Get(Of Single)(pt.Y, pt.X)
                If depth > 0 Then
                    ptRight.Add(pt)
                    SetTrueText(depth.ToString(fmt1), New cv.Point(pt.X, task.mouseMovePoint.Y), 1)
                End If
            Next
            labels(2) = CStr(ptLeft.Count) + " points were found in the left view"
            labels(3) = CStr(ptRight.Count) + " points were found in the left view"
        End Sub
    End Class




    Public Class XR_Edge_LeftRightBrick : Inherits TaskParent
        Dim bricks As New Brick_Basics
        Dim edgesLR As New Edge_LeftRight
        Public means As New List(Of Single)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Translate bricks with edges and depth from the left to the right view."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)
            edgesLR.Run(emptyMat)
            dst2 = edgesLR.dst2
            dst3 = edgesLR.dst3

            Dim count As Integer
            Dim brick As brickData
            For Each brick In bricks.brickList
                If brick.depth = 0 Then Continue For
                If brick.rRect.X < 0 Or brick.rRect.X + brick.rRect.Width >= dst2.Width Then Continue For
                If brick.rRect.Width = 0 Or brick.rRect.Height = 0 Then Continue For
                If CountNonZero(dst2(brick.lRect)) And CountNonZero(dst3(brick.rRect)) Then
                    Rectangle(dst2, brick.lRect, white, task.lineWidth)
                    Rectangle(dst3, brick.rRect, white, task.lineWidth)
                    count += 1
                End If
            Next

            CvtColor(dst2, dst2, ColorConversionCodes.GRAY2BGR)
            CvtColor(dst3, dst3, ColorConversionCodes.GRAY2BGR)

            Dim index = task.grid.map.Get(Of Integer)(task.mouseMovePoint.Y, task.mouseMovePoint.X)
            brick = bricks.brickList(index)
            SetTrueText(brick.displayCell, 1)
            Rectangle(dst2, brick.lRect, task.highlight, task.lineWidth + 1)
            Rectangle(dst3, brick.rRect, task.highlight, task.lineWidth + 1)
            Rectangle(task.color, brick.lRect, task.highlight, task.lineWidth)

            labels(2) = CStr(count) + " (of " + CStr(bricks.brickList.Count) +
                            ") bricks had edges and depth in the left image.  " +
                            "Move the mouse around to highlight partners.  Below right is right view."
        End Sub
    End Class







    Public Class XR_Edge_CannyMin : Inherits TaskParent
        Dim canny As New Edge_Canny
        Public Sub New()
            OptionParent.FindSlider("Canny threshold1").Value = 200
            OptionParent.FindSlider("Canny threshold2").Value = 200
            desc = "Set the max thresholds for Canny to get the minimum number of edge pixels"
            labels(2) = "Essential lines in the image - minimum number of pixels in Canny output"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            canny.Run(src)
            dst2 = canny.dst2
        End Sub
    End Class





    Public Class XR_Edge_CannyLeftRight : Inherits TaskParent
        Dim canny As New Edge_Canny
        Public Sub New()
            OptionParent.FindSlider("Canny threshold1").Value = 200
            OptionParent.FindSlider("Canny threshold2").Value = 200
            labels = {"", "", "Essential lines in the left image", "Essential lines in the right image"}
            desc = "Set the max thresholds for Canny to get the minimum number of edge pixels for the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            canny.Run(task.leftView)
            dst2 = canny.dst2.Clone

            canny.Run(task.rightView)
            dst3 = canny.dst2
        End Sub
    End Class




    Public Class Edge_LeftRight : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            desc = "A general view of the different edge algorithms applied to the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.leftView)
            dst2 = edges.dst2.Clone
            labels(2) = "Left image " + edges.labels(2)

            edges.Run(task.rightView)
            dst3 = edges.dst2.Clone
            labels(2) = "Right image " + edges.labels(2)
        End Sub
    End Class





    Public Class XR_Edge_MotionFrames : Inherits TaskParent
        Dim frames As New History_Basics
        Dim diff As New Diff_Basics
        Public Sub New()
            If task.edges Is Nothing Then task.edges = New Edge_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "The Edge_Canny output for the current frame"
            labels(3) = "The difference from the current edges and the accumulated edges"
            desc = "Collect edges over several frames controlled with global frame history"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = task.edges.dst2

            frames.Run(dst1)
            dst2 = frames.dst2

            diff.lastFrame = dst2
            diff.Run(dst1)
            dst3 = diff.dst2

            labels(2) = "Accumulated edges over " + CStr(task.fOptions.FrameHistoryCount.Value) + " frames."
        End Sub
    End Class






    Public Class Edge_StableLeftRight : Inherits TaskParent
        Dim stableLR As New StableGray_LeftRight
        Dim edges As New Edge_Basics
        Public Sub New()
            desc = "Show the edges of the stableLeft/Right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            stableLR.Run(emptyMat)

            edges.Run(stableLR.dst2)
            dst2 = edges.dst2.Clone
            labels(2) = edges.labels(2)

            edges.Run(stableLR.dst3)
            dst3 = edges.dst2.Clone
            labels(3) = edges.labels(2)
        End Sub
    End Class





    'https://docs.opencvb.org/3.1.0/da/d22/tutorial_py_canny.html
    Public Class Edge_Canny : Inherits TaskParent
        Dim options As New Options_Canny
        Public Sub New()
            labels = {"", "", "Canny using L1 Norm", "Canny using L2 Norm"}
            desc = "Show canny edge detection with varying thresholds"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If src.Channels() <> 1 Then src = task.gray
            If src.Type() <> MatType.CV_8UC1 Then src.ConvertTo(src, MatType.CV_8U)
            Canny(src, dst2, options.threshold1, options.threshold2, options.aperture, True)

            If standaloneTest() Then
                dst3.SetTo(0)
                src.CopyTo(dst3, dst2)
            End If
        End Sub
    End Class





    Public Class Edge_CannyDilated : Inherits TaskParent
        Dim canny As New Edge_Canny
        Dim dilate As New Dilate_Basics
        Public Sub New()
            labels = {"", "", "Canny edges after dilation", "Edge_Canny output"}
            desc = "Cursor.ai: Run Edge_Canny then dilate dst2."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            canny.Run(src)
            dst3 = canny.dst2
            dilate.Run(canny.dst2)
            dst2 = dilate.dst2
            labels(2) = dilate.labels(2)
        End Sub
    End Class







    Public Class XR_Edge_SobelLR : Inherits TaskParent
        Dim sobel As New Edge_SobelNaive
        Public Sub New()
            OptionParent.FindSlider("Sobel kernel Size").Value = 3
            desc = "Find the edges in the LeftViewimages."
            labels = {"", "", "Edges in Left Image", "Edges in Right Image (except on Kinect 4 Azure)"}
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            sobel.Run(task.rightView)
            dst3 = sobel.dst2.Clone()

            sobel.Run(task.leftView)
            dst2 = sobel.dst2
        End Sub
    End Class





    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class Edge_SobelNaive : Inherits TaskParent
        Public options As New Options_Sobel
        Public Sub New()
            dst0 = New Mat(dst0.Size, MatType.CV_32F, 0)
            dst1 = New Mat(dst1.Size, MatType.CV_32F, 0)
            desc = "Show Sobel edge detection with varying kernel sizes"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If src.Channels() <> 1 Then src = task.gray
            dst0.SetTo(0)
            dst1.SetTo(0)

            If options.horizontalDerivative Then Sobel(src, dst0, MatType.CV_32F, 0, 1, options.kernelSize)
            If options.verticalDerivative Then Sobel(src, dst1, MatType.CV_32F, 1, 0, options.kernelSize)

            dst2 = (dst1 + dst0).ToMat
            ConvertScaleAbs(dst2, dst2)
            Threshold(dst2, dst3, 50, 255, ThresholdTypes.Binary)
        End Sub
    End Class





    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class XR_Edge_SobelHorizontal : Inherits TaskParent
        Dim edges As New Edge_SobelNaive
        Public Sub New()
            OptionParent.FindCheckBox("Vertical Derivative").Checked = False
            desc = "Find edges with Sobel only in the horizontal direction"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static thresholdSlider = OptionParent.FindSlider("Sobel Intensity Threshold")
            edges.Run(src)

            Threshold(edges.dst2, dst2, thresholdSlider.Value, 255, ThresholdTypes.Binary)
        End Sub
    End Class



    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class XR_Edge_SobelVertical : Inherits TaskParent
        Dim edges As New Edge_SobelNaive
        Public Sub New()
            OptionParent.FindCheckBox("Horizontal Derivative").Checked = False
            desc = "Find edges with Sobel only in the horizontal direction"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static thresholdSlider = OptionParent.FindSlider("Sobel Intensity Threshold")
            edges.Run(src)

            Threshold(edges.dst2, dst2, thresholdSlider.Value, 255, ThresholdTypes.Binary)
        End Sub
    End Class





    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class Edge_SobelH : Inherits TaskParent
        Public Sub New()
            desc = "Find edges with Sobel only in the horizontal direction"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray
            Sobel(src, dst2, MatType.CV_32F, 1, 0, 3)
            ConvertScaleAbs(dst2, dst2)
            Threshold(dst2, dst3, 50, 255, ThresholdTypes.Binary)
        End Sub
    End Class



    'https://docs.opencvb.org/2.4/doc/tutorials/imgproc/imgtrans/sobel_derivatives/sobel_derivatives.html
    Public Class Edge_SobelV : Inherits TaskParent
        Public Sub New()
            desc = "Find edges with Sobel only in the vertical direction"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray
            Sobel(src, dst2, MatType.CV_32F, 1, 0, 3)
            ConvertScaleAbs(dst2, dst2)
            Threshold(dst2, dst3, 50, 255, ThresholdTypes.Binary)
        End Sub
    End Class




    Public Class Edge_Sobel : Inherits TaskParent
        Public kernelSize As Integer = 3
        Public Sub New()
            desc = "Combine the horizontal and vertical Sobel outputs"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray
            Sobel(src, dst0, MatType.CV_32F, 1, 0, kernelSize)
            ConvertScaleAbs(dst0, dst0)
            Threshold(dst0, dst2, 50, 255, ThresholdTypes.Binary)

            Sobel(src, dst0, MatType.CV_32F, 0, 1, kernelSize)
            ConvertScaleAbs(dst0, dst0)
            Threshold(dst2 Or dst0, dst2, 50, 255, ThresholdTypes.Binary)
        End Sub
    End Class





    Public Class XR_Edge_Color8U : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            labels(2) = "Input to edges algorithm"
            desc = "Find edges in a variety of Color8U algorithms then find the edges common to all."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.color8U.dst2 * 255 / task.color8U.classCount)
            dst2 = edges.dst2
            labels(2) = edges.labels(2)
        End Sub
    End Class





    Public Class Edge_EndPoints : Inherits TaskParent
        Dim edges As New Edge_Laplacian
        Public ptList As New List(Of cv.Point)
        Public Sub New()
            labels = {"", "", "Canny edges", "End points of the Canny lines"}
            desc = "Run Edge_Canny, then apply a 3x3 binary filter to each FindNonZero point"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.grayOriginal

            edges.Run(src)
            dst2 = edges.dst2.Clone
            Threshold(dst2, dst2, 0, 255, ThresholdTypes.Binary)

            Dim binary As New cv.Mat
            Threshold(dst2, binary, 0, 1, ThresholdTypes.Binary)
            Dim kernel = New Mat(3, 3, MatType.CV_32F).SetTo(1)

            Dim filtered As New cv.Mat
            Filter2D(binary, filtered, MatType.CV_32F, kernel)

            ptList.Clear()
            Dim points As New cv.Mat
            FindNonZero(dst2, points)
            Dim n = Math.Max(points.Rows, points.Cols)
            For i = 0 To n - 1
                Dim pt = If(points.Cols > 1, points.Get(Of cv.Point)(0, i), points.Get(Of cv.Point)(i, 0))
                If filtered.Get(Of Single)(pt.Y, pt.X) = 2 Then ptList.Add(pt)
            Next

            dst3 = task.color.Clone
            For Each pt In ptList
                Circle(dst3, pt, task.DotSize + 1, task.highlight, -1, task.lineType)
            Next
            labels(3) = CStr(ptList.Count) + " end points found"
        End Sub
    End Class





    Public Class Edge_RedCloud : Inherits TaskParent
        Public Sub New()
            If task.redCloud Is Nothing Then task.redCloud = New RedCloud_Basics
            labels(3) = "CV_8U image of edges in the rcList."
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            dst2 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            dst3 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            desc = "Get the edges from the RedCloud output"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = dst2.Clone

            dst2.SetTo(0)
            For Each rc In task.redCloud.rcList
                DrawTour(dst2, rc.contour, white, task.lineWidth)
            Next

            dst3.SetTo(0)
            dst3 = dst2 And dst1
            labels(2) = task.redCloud.labels(2)
        End Sub
    End Class





    Public Class Edge_SplitMean : Inherits TaskParent
        Dim binary As New Bin4Way_SplitMean
        Dim edges As New Edge_Basics
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "find the edges in a 4-way color split of the image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            binary.Run(src)

            dst2.SetTo(0)
            For i = 0 To binary.mats.mat.Length - 1
                edges.Run(binary.mats.mat(i))
                dst2 = dst2 Or edges.dst2
            Next
            edges.Run(src)
            dst3 = edges.dst2
        End Sub
    End Class
End Namespace