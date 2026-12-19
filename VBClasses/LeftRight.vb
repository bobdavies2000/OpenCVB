Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class LeftRight_Basics : Inherits TaskParent
        Public meanLeft As Double
        Public meanRight As Double
        Dim brightness = New Brightness_Basics
        Public Sub New()
            labels = {"", "", "Left camera image", "Right camera image"}
            desc = "Display the left and right views as they came from the camera."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.Settings.cameraName.Contains("StereoLabs") OrElse task.Settings.cameraName.StartsWith("Oak-") OrElse task.Settings.cameraName.Contains("Orbbec") Then
                dst2 = task.leftView.Clone
                dst3 = task.rightView.Clone
            Else
                brightness.run(task.leftView)
                Dim tmpLeft As Mat = brightness.dst2 ' input array conflict
                Normalize(tmpLeft, task.leftView, 100, 150, NormTypes.MinMax)
                If standaloneTest() Then dst2 = task.leftView

                brightness.run(task.rightView)
                Dim tmpRight As Mat = brightness.dst2 ' inputarray conflict
                Normalize(tmpRight, task.rightView, 100, 150, NormTypes.MinMax)
                If standaloneTest() Then dst3 = task.rightView
            End If
        End Sub
    End Class






    Public Class XR_LeftRight_RawLeft : Inherits TaskParent
        Public Sub New()
            task.drawRect = New cv.Rect(0, 0, dst2.Width, dst2.Height)
            desc = "Match the raw left image with the color image with a drawRect"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = src
            If task.drawRect.Width > 0 And task.drawRect.Height > 0 Then dst3 = src(task.drawRect)
        End Sub
    End Class





    Public Class XR_LeftRight_BRISK : Inherits TaskParent
        Dim brisk As New Feature_BRISK
        Dim options As New Options_Features
        Public Sub New()
            OptionParent.FindSlider("Min Distance").Value = 20
            labels = {"", "", "Left Image", "Right Image"}
            desc = "Find BRISK features in the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            brisk.Run(task.leftView)
            dst2 = brisk.dst2.Clone

            brisk.Run(task.rightView)
            dst3 = brisk.dst2.Clone
        End Sub
    End Class








    Public Class XR_LeftRight_RGBAlignLeft : Inherits TaskParent
        Dim options As New Options_RGBAlign
        Public Sub New()
            desc = "This is a crude method to align the left image with the RGB for the D435i camera only..."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.Settings.cameraName <> "Intel(R) RealSense(TM) Depth Camera 435i" Then
                SetTrueText("This is just a crude way to align the left and rgb images." + vbCrLf +
                            "The parameters are set for only the Intel D435i camera.")
                Exit Sub
            End If

            options.Run()

            Dim w = dst0.Width
            Dim h = dst0.Height
            Dim xD = options.xDisp
            Dim yD = options.yDisp
            Dim xS = options.xShift
            Dim yS = options.yShift
            Dim rect = New cv.Rect(xD + xS, yD + yS, w - xD * 2, h - yD * 2)
            Resize(task.leftView(rect), dst2, dst0.Size)

            dst3 = ShowAddweighted(dst2, src, labels(3))
        End Sub
    End Class







    Public Class XR_LeftRight_Edges : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            desc = "Display the edges in the left and right views"
            labels(2) = "Left Image"
            labels(3) = "Right Image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.leftView)
            dst2 = edges.dst2

            edges.Run(task.rightView)
            dst3 = edges.dst2
        End Sub
    End Class







    Public Class XR_LeftRight_EdgesColor : Inherits TaskParent
        Dim edges As New Edge_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst0.Checked = True
            desc = "Display the edges in the left, right, and color views"
            labels(2) = "Left Image"
            labels(3) = "Right Image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst0 = task.edges.dst2.Clone

            edges.Run(task.leftView)
            dst2 = edges.dst2.Clone

            edges.Run(task.rightView)
            dst3 = edges.dst2
        End Sub
    End Class






    Public Class LeftRight_Brightness : Inherits TaskParent
        Dim Options As New Options_BrightnessContrast
        Public Sub New()
            ' Oak mono images are dark infrared. A negative beta clips them to black
            ' before the contrast stretch, so leave the scale at 1 and the offset at 0.
            If task.Settings.cameraName.StartsWith("Oak-") Then
                OptionParent.FindSlider("Alpha (contrast)").Value = 500
                OptionParent.FindSlider("Beta (brightness)").Value = 0
            Else
                OptionParent.FindSlider("Alpha (contrast)").Value = 650
                OptionParent.FindSlider("Beta (brightness)").Value = -85
            End If
            desc = "Implement brightness/contrast for the grayscale left/right views"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Options.Run()

            ConvertScaleAbs(task.leftView, dst2, Options.brightness, Options.contrast)
            Normalize(dst2, dst2, 0, 255, NormTypes.MinMax)

            ConvertScaleAbs(task.rightView, dst3, Options.brightness, Options.contrast)
            Normalize(dst3, dst3, 0, 255, NormTypes.MinMax)

            labels(2) = "Left Image brightness/contrast = " + CStr(Options.brightness) + "/" + CStr(Options.contrast)
            labels(3) = "Right Image brightness/contrast = " + CStr(Options.brightness) + "/" + CStr(Options.contrast)
        End Sub
    End Class





    Public Class XR_LeftRight_Features : Inherits TaskParent
        Dim fless As New XR_FeatureLess_Color
        Public Sub New()
            desc = "Show the featureless areas of the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fless.Run(task.leftView)

            dst2 = task.leftView.Clone
            dst2.SetTo(0, fless.dst2)
            labels(2) = fless.labels(3)

            fless.Run(task.rightView)

            dst3 = task.rightView.Clone
            dst3.SetTo(0, fless.dst2)
            labels(3) = fless.labels(3)
        End Sub
    End Class





    Public Class LeftRight_Reduction : Inherits TaskParent
        Public reduction As New Reduction_Basics
        Public Sub New()
            task.fOptions.ReductionColor.Value = 50
            desc = "Add color to the 8-bit infrared images."
            labels(2) = "Left Image"
            labels(3) = "Right Image"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            reduction.Run(task.leftView)
            dst2 = ApplyPal(reduction.dst2.Clone)

            reduction.Run(task.rightView)
            dst3 = ApplyPal(reduction.dst2.Clone)
        End Sub
    End Class






    Public Class LeftRight_Stable : Inherits TaskParent
        Dim stableLeft As New StableGray_BasicsMax
        Dim motionRight As New Motion_Right
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Create StableGray_Basics output for left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            stableLeft.Run(task.leftView)
            dst2 = stableLeft.dst2
            labels(2) = "LeftView accumulated pixels after update for maximums and motion."

            motionRight.Run(task.rightView)

            Static lastRight As Mat = task.rightView.Clone
            if heartbeatx() then  lastRight = task.rightView.Clone

            Max(task.rightView, lastRight, dst3)
            task.rightView.CopyTo(dst3, motionRight.dst3)

            lastRight = dst3.Clone

            labels(3) = "RightView accumulated pixels after update for maximums and motion."
        End Sub
    End Class






    Public Class LeftRight_Lines : Inherits TaskParent
        Public leftList As New List(Of lpData)
        Public rightList As New List(Of lpData)
        Dim linesLeft As New Line_Core
        Dim linesRight As New Line_Core
        Dim stableLR As New StableGray_LeftRight
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            dst3 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Find the lines in the left and right images - use StableGray_LeftRight for left/right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            stableLR.Run(emptyMat)

            linesLeft.Run(stableLR.dst2)
            leftList = New List(Of lpData)(linesLeft.lpList)
            labels(2) = CStr(leftList.Count) + " lines were found in the left image shown in white "

            dst2 = task.leftView.Clone
            For Each lp In leftList
                Line(dst2, lp.p1, lp.p2, 255, task.lineWidth, task.lineType)
                SetTrueText(CStr(lp.age), New cv.Point(lp.ptCenter.X + 2, lp.ptCenter.Y + 2), 2)
            Next

            Dim lastList = New List(Of lpData)(rightList)
            linesRight.Run(stableLR.dst3)
            rightList = New List(Of lpData)(linesRight.lpList)
            labels(2) = CStr(rightList.Count) + " lines were found in the left image shown in white "

            dst3 = task.rightView
            For Each lp In linesRight.lpList
                Line(dst3, lp.p1, lp.p2, 255, task.lineWidth, task.lineType)
                SetTrueText(CStr(lp.age), New cv.Point(lp.ptCenter.X + 2, lp.ptCenter.Y + 2), 3)
            Next
        End Sub
    End Class





    Public Class LeftRight_Translated : Inherits TaskParent
        Dim linesLR As New LeftRight_Lines
        Public Sub New()
            desc = "Translate the right image lines into the left image using the disparity image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            linesLR.Run(emptyMat)

            dst2.SetTo(0)
            For Each lp In linesLR.leftList
                ' Line(dst2, lp.p1, lp.p2, task.highlight, task.lineWidth)
            Next

            For i = 0 To linesLR.rightList.Count - 1
                Dim lp = linesLR.rightList(i)
                Dim offset1 = task.disparity.Get(Of Single)(lp.p1.Y, lp.p1.X)
                If Single.IsNaN(offset1) Or offset1 = 0 Then Continue For
                Dim p1 = New cv.Point(lp.p1.X - offset1, lp.p1.Y)
                Dim offset2 = task.disparity.Get(Of Single)(lp.p2.Y, lp.p2.X)
                If Single.IsNaN(offset2) Or offset1 = 0 Then Continue For
                Dim p2 = New cv.Point(lp.p2.X - offset2, lp.p2.Y)
                p1 = validatePoint(p1)
                p2 = validatePoint(p2)
                If offset1 <> 0 And offset2 <> 0 Then Line(dst2, p1, p2, red, task.lineWidth)

                lp = linesLR.leftList(i)
                Line(dst2, lp.p1, lp.p2, task.highlight, task.lineWidth)
            Next
        End Sub
    End Class

End Namespace