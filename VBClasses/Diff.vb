Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Diff_Basics : Inherits TaskParent
        Public changedPixels As Integer
        Public lastFrame As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public Sub New()
            labels(3) = "AbsDiff output"
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Capture an image and compare it to previous frame using absDiff and threshold"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray

            Absdiff(src, lastFrame, dst1)

            Threshold(dst1, dst2, task.colorDiffThreshold, 255, ThresholdTypes.Binary)

            changedPixels = CountNonZero(dst2)
            lastFrame = src.Clone

            labels(2) = CStr(changedPixels) + " pixels changed with threshold " + CStr(task.colorDiffThreshold)
        End Sub
    End Class




    Public Class Diff_BasicsAbs : Inherits TaskParent
        Public changedPixels As Integer
        Public lastFrame As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public diffLimit As Integer = 1
        Public Sub New()
            labels = {"", "", "Highlighting the changed pixels ", "AbsDiff output"}
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Capture an image and compare it to previous frame using absDiff and threshold"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray

            Absdiff(src, lastFrame, dst1)
            Threshold(dst1, dst2, diffLimit, 255, ThresholdTypes.Binary)

            changedPixels = CountNonZero(dst2)
            lastFrame = src.Clone

            labels(2) = CStr(changedPixels) + " pixels changed with threshold " + CStr(task.colorDiffThreshold)
            If standaloneTest() Then dst3 = ApplyPal(dst1, 0)
        End Sub
    End Class





    Public Class Diff_Color : Inherits TaskParent
        Public diff As New Diff_Basics
        Public Sub New()
            labels = {"", "", "Each channel displays the channel's difference", "Mask with all differences"}
            desc = "Use Diff_Basics with a color image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.firstPass Then diff.lastFrame = src.Reshape(1, src.Rows * 3)
            diff.Run(src.Reshape(1, src.Rows * 3))
            dst2 = diff.dst2.Reshape(3, src.Rows)
            CvtColor(dst2, dst3, ColorConversionCodes.BGR2GRAY)
        End Sub
    End Class





    'Public Class Diff_UnstableDepthAndColor : Inherits TaskParent
    '    Public diff As New Diff_Basics
    '    Public depth As New XR_Depth_NotMissing
    '    Public Sub New()
    '        labels = {"", "", "Stable depth and color", "Unstable depth/color mask"}
    '        desc = "Build a mask for any pixels that have either unstable depth or color"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        diff.Run(src)
    '        Dim unstableGray = diff.dst2.Clone()
    '        depth.Run(task.depthRGB)
    '        Dim unstableDepth As Mat
    '        Dim mask As Mat
    '        unstableDepth = Not depth.dst3
    '        If unstableGray.Channels() = 3 Then CvtColor(unstableGray, unstableGray, ColorConversionCodes.BGR2GRAY)
    '        mask = unstableGray Or unstableDepth
    '        dst2 = src.Clone()
    '        dst2.SetTo(0, mask)
    '        dst3 = mask
    '    End Sub
    'End Class






    Public Class Diff_RGBAccum : Inherits TaskParent
        Dim diff As New Diff_Basics
        Dim history As New List(Of Mat)
        Public Sub New()
            labels = {"", "", "Accumulated BGR image", "Mask of changed pixels"}
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Run Diff_Basics and accumulate BGR diff data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then history.Clear()

            diff.Run(src)
            history.Add(diff.dst2)
            If history.Count > task.fOptions.FrameHistoryCount.Value Then history.RemoveAt(0)

            dst2.SetTo(0)
            For Each m In history
                dst2 = dst2 Or m
            Next
        End Sub
    End Class





    Public Class XR_Diff_Identical : Inherits TaskParent
        Dim diffColor As New Diff_Color
        Dim noMotionFrames As Integer
        Dim flowText As New List(Of String)
        Public Sub New()
            desc = "Count frames that are identical to the previous - a driver issue.  The interrupt is triggered by something other than an RGB image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            diffColor.Run(src)
            dst2 = diffColor.dst2
            If diffColor.diff.changedPixels = 0 Then noMotionFrames += 1

            if heartbeatx() then 
                labels(2) = CStr(noMotionFrames) + " frames since the last heartbeat with no motion " +
                            " or " + (noMotionFrames / task.fpsAlgorithm).ToString("0%")
                flowText.Add(labels(2))
                noMotionFrames = 0
                If flowText.Count > 20 Then flowText.RemoveAt(0)
                strOut = ""
                For Each txt In flowText
                    strOut += txt + vbCrLf
                Next
            End If
            SetTrueText(strOut, 3)
        End Sub
    End Class




    Public Class Diff_RGB : Inherits TaskParent
        Dim diff(2) As Diff_Basics
        Dim mats As New Mat_4Click
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            For i = 0 To diff.Length - 1
                diff(i) = New Diff_Basics
            Next
            labels(3) = "This is the diff of the grayscale image."
            desc = "Create a mask that shows when R, G, and B are different.  Compare it to diff for grayscale."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim splitMats() As Mat = Split(src)
            dst2.SetTo(0)
            For i = 0 To 2
                diff(i).Run(splitMats(i))
                mats.mat(i) = diff(i).dst2
                mats.mat(i).SetTo(1, mats.mat(i))
                dst2 += mats.mat(i)
            Next

            Threshold(dst2, dst2, 2, 255, ThresholdTypes.Binary)
            dst3 = task.motion.dst2

            if heartbeatx() then 
                labels(2) = "Diff of RGB.split has " + CStr(CountNonZero(dst2)) + " while gray has " + CStr(CountNonZero(dst3))
            End If
        End Sub
    End Class





    Public Class Diff_Simple : Inherits TaskParent
        Public changedPixels As Integer
        Public lastFrame As New Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public Sub New()
            desc = "Simple diff of lastFrame and current src."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 1 Then src = task.gray

            If task.firstPass Then lastFrame.SetTo(0)

            Absdiff(src, lastFrame, dst3)

            changedPixels = CountNonZero(dst3)
            If changedPixels > 0 Then
                lastFrame = src.Clone
                strOut = CStr(changedPixels) + " pixels changed."
            End If
        End Sub
    End Class




    Public Class Diff_Depth32f : Inherits TaskParent
        Public lastFrame As Mat
        Public options As New Options_DiffDepth
        Public Sub New()
            desc = "Where is the depth difference between frames greater than X centimeters."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2).Clone

            If task.optionsChanged Then lastFrame = src.Clone

            Absdiff(src, lastFrame, dst1)

            Threshold(dst1, dst2, options.meters, 255, ThresholdTypes.Binary)

            lastFrame = src.Clone
            if heartbeatx() then 
                labels(2) = "Depth difference from accumulated frame is > " + CStr(options.millimeters) + " mm's"
                Dim count = CountNonZero(dst2)
                labels(3) = CStr(count) + " pixels (" + (count / CountNonZero(task.depthmask)).ToString("0%") +
                            " of all depth pixels) were different by more than " + CStr(options.millimeters) + " mm's"
            End If
        End Sub
    End Class





    Public Class Diff_DepthGrid : Inherits TaskParent
        Public lastFrame As Mat
        Public options As New Options_DiffDepth
        Dim depthList(task.grid.rects.Count - 1) As Single
        Dim motionSort As New List(Of cv.Rect)
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Where is the depth difference between frames greater than X centimeters."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If task.optionsChanged Then ReDim depthList(task.grid.rects.Count - 1)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2).Clone

            Dim nextList(task.grid.rects.Count - 1) As Single
            For i = 0 To task.grid.rects.Count - 1
                Dim r = task.grid.rects(i)
                nextList(i) = Mean(src(r), task.depthmask(r)).Val0
            Next

            dst2.SetTo(0)
            motionSort.Clear()
            For i = 0 To task.grid.rects.Count - 1
                If Math.Abs(nextList(i) - depthList(i)) > options.meters Then
                    Dim r = task.grid.rects(i)
                    dst2(r).SetTo(255, task.depthmask(r))
                    motionSort.Add(r)
                    depthList(i) = nextList(i)
                End If
            Next

            labels(2) = "Depth difference from accumulated brick data > " + CStr(options.millimeters) + " mm's"
            labels(3) = CStr(motionSort.Count) + " bricks different by more than " + CStr(options.millimeters) + " mm's"
        End Sub
    End Class




    Public Class Diff_HSV : Inherits TaskParent
        Public changedPixels As Integer
        Public lastFrame As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public Sub New()
            labels = {"", "", "Highlighting the changed pixels ", "AbsDiff output"}
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "HSV is better for diff because lighting effect can be removed from hue."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels() <> 3 Then src = task.color.Clone

            Dim hsv As New cv.Mat
            CvtColor(src, hsv, cv.ColorConversionCodes.BGR2HSV)

            Cv2.ExtractChannel(hsv, dst1, 0)
            Cv2.ExtractChannel(hsv, dst2, 1)
            Cv2.ExtractChannel(hsv, dst3, 2)

            Absdiff(dst3, lastFrame, dst0)
            Threshold(dst0, dst2, task.colorDiffThreshold, 255, ThresholdTypes.Binary)
            lastFrame = dst3.Clone
            strOut = "Motion detected - " + CStr(CountNonZero(dst2)) + " pixels changed.  Threshold = " + CStr(task.colorDiffThreshold)
            SetTrueText(strOut, 2)
        End Sub
    End Class

End Namespace
