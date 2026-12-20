Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    ' disparity = B * f / Z  (Z = depth in meters)
    Public Class Disparity_Basics : Inherits TaskParent
        Public Sub New()
            dst1 = New Mat(dst2.Size, MatType.CV_32F, 0)
            desc = "Cursor.ai: Create a disparity map from depth for each depth pixel (disparity = baseline * fx / Z)."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim depth = task.pcSplit(2)
            Dim scale = task.calibData.baseline * task.calibData.leftIntrinsics.fx
            dst1 = New Mat(depth.Size, MatType.CV_32F, New Scalar(scale))
            Divide(dst1, depth, dst1)
            dst1.SetTo(0, task.noDepthMask)

            Normalize(dst1, dst2, 0, 255, NormTypes.MinMax, MatType.CV_8U)
            dst2.SetTo(0, task.noDepthMask)

            Dim mm = GetMinMax(dst1, task.depthmask)
            labels(2) = "Disparity map pixels range from" + mm.minVal.ToString(fmt1) + " to " +
                        mm.maxVal.ToString(fmt1) + " px. Brighter = larger disparity (closer)."

            Dim pt = task.mouseMovePoint
            If pt.X >= 0 AndAlso pt.Y >= 0 AndAlso pt.X < dst1.Width AndAlso pt.Y < dst1.Height Then
                Dim z = depth.Get(Of Single)(pt.Y, pt.X)
                Dim d = dst1.Get(Of Single)(pt.Y, pt.X)
                SetTrueText(d.ToString(fmt1) + " px disparity" + vbCrLf + z.ToString(fmt3) + "m depth", pt, 3)
            End If
        End Sub
    End Class





    Public Class Disparity_MotionMerge : Inherits TaskParent
        Dim disparity As New Disparity_Basics
        Dim diffLeft As New Diff_Basics
        Dim diffRight As New Diff_Basics
        Dim mapX As Mat
        Dim mapY As Mat
        Dim leftList As New List(Of Integer)
        Dim rightList As New List(Of Integer)
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Cusor.ai: Diff left/right views; warp right motion into left via disparity; merge (right=128, left=255)."
        End Sub
        Private Shared Function surveyRects(diffMat As cv.Mat) As List(Of Integer)
            Dim indexList As New List(Of Integer)
            For i = 0 To task.grid.rects.Count - 1
                Dim diffCount = CountNonZero(diffMat(task.grid.rects(i)))
                If diffCount >= task.fOptions.MotionPixelSlider.Value Then indexList.Add(i)
            Next
            Return indexList
        End Function

        Public Overrides Sub RunAlg(src As cv.Mat)
            disparity.Run(emptyMat)

            diffRight.Run(task.rightView)
            rightList = New List(Of Integer)(surveyRects(diffRight.dst2))

            diffLeft.Run(task.leftView)
            leftList = New List(Of Integer)(surveyRects(diffLeft.dst2))

            'Dim disp = disparity.dst1
            'If mapX Is Nothing OrElse mapX.Size <> disp.Size OrElse task.optionsChanged Then
            '    mapX = New Mat(disp.Size, MatType.CV_32F)
            '    mapY = New Mat(disp.Size, MatType.CV_32F)
            '    Dim xRow = New Mat(1, disp.Width, MatType.CV_32F)
            '    Dim yCol = New Mat(disp.Height, 1, MatType.CV_32F)
            '    For i = 0 To disp.Width - 1
            '        xRow.Set(Of Single)(0, i, i)
            '    Next
            '    For i = 0 To disp.Height - 1
            '        yCol.Set(Of Single)(i, 0, i)
            '    Next
            '    Repeat(xRow, disp.Height, 1, mapX)
            '    Repeat(yCol, 1, disp.Width, mapY)
            'End If

            '' Remap right->left: sample right at (x - disparity, y)
            'Dim mapXuse As New Mat
            'Subtract(mapX, disp, mapXuse)

            'Dim warpedRight As New Mat
            'Remap(diffRight.dst2, warpedRight, mapXuse, mapY, InterpolationFlags.Nearest,
            '      BorderTypes.Constant, Scalar.All(0))

            'dst2.SetTo(0)
            'dst2.SetTo(128, warpedRight)
            'dst2.SetTo(255, diffLeft.dst2)

            'dst3 = task.leftView.Clone
            'If dst3.Channels() = 1 Then CvtColor(dst3, dst3, ColorConversionCodes.GRAY2BGR)
            'Dim overlay As New Mat
            'CvtColor(dst2, overlay, ColorConversionCodes.GRAY2BGR)
            'AddWeighted(dst3, 0.6, overlay, 0.4, 0, dst3)

            'Dim leftCount = CountNonZero(diffLeft.dst2)
            'Dim rightCount = CountNonZero(warpedRight)
            'labels(2) = "Merged motion - left=255 (" + CStr(leftCount) + " px), right-warped=128 (" +
            '            CStr(rightCount) + " px)"
            'labels(3) = "Left view with merged motion overlay"
        End Sub
    End Class




    Public Class Disparity_LeftToRight : Inherits TaskParent
        Dim match As New Match_Basics
        Public rightView As Mat
        Public rect As cv.Rect
        Public matchRect As cv.Rect
        Public Sub New()
            desc = "Given a r, find the match in the right view image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.color.Clone

            Dim index As Integer = task.grid.map.Get(Of Integer)(task.mouseMovePoint.Y, task.mouseMovePoint.X)
            Static saveIndex As Integer = index
            Static saveCorrelations As New List(Of Single)
            Static bestRect As cv.Rect
            If saveIndex <> index Then
                saveCorrelations.Clear()
                saveIndex = index
            End If
            rect = task.grid.rects(index)

            match.template = task.leftView(rect)
            Dim maxDisparity As Integer = 128
            Dim searchRect = New cv.Rect(Math.Max(0, rect.X - maxDisparity), rect.Y,
                                     rect.BottomRight.X - rect.X + maxDisparity, rect.Height)

            rightView = task.rightView

            Rectangle(dst2, rect, black, task.lineWidth)
            match.Run(rightView(searchRect))
            dst3 = rightView
            matchRect = match.newRect

            Rectangle(dst3, searchRect, black, task.lineWidth)
            '  dst3.Rectangle(match.newRect, black, task.lineWidth)
            saveCorrelations.Add(match.correlation)

            Dim min = saveCorrelations.Min
            Dim max = saveCorrelations.Max

            If max = match.correlation And max > 0.8 Then
                bestRect = match.newRect
                bestRect.Y = searchRect.Y
            End If
            Rectangle(dst3, bestRect, white, task.lineWidth)

            If saveCorrelations.Count > 100 Then saveCorrelations.RemoveAt(0)

            labels(3) = "Correlation Min/Max = " + min.ToString(fmt3) + "/" + max.ToString(fmt3)
        End Sub
    End Class







    Public Class XR_Disparity_Edges : Inherits TaskParent
        Dim disparity As New Disparity_LeftToRight
        Dim edges As New Edge_Basics
        Public Sub New()
            desc = "Use features in bricks to confirm depth."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            edges.Run(task.leftView)
            dst2 = edges.dst2.Clone

            edges.Run(task.rightView)
            dst3 = edges.dst2.Clone

            disparity.rightView = dst3
            disparity.Run(dst2)
            dst2 = disparity.dst2
            dst3 = disparity.dst3
            labels = disparity.labels
        End Sub
    End Class








    Public Class XR_Disparity_Validate : Inherits TaskParent
        Dim disparity As New Disparity_LeftToRight
        Public Sub New()
            dst3 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "To validate Disparity_LeftToRight, build the right view from the left view.  Should always match."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim w = dst2.Width / 5
            Dim r1 = New cv.Rect(w, 0, dst2.Width - w, dst2.Height)
            Dim r2 = New cv.Rect(0, 0, r1.Width, dst2.Height)
            dst3.SetTo(0)
            task.leftView(r1).CopyTo(dst3(r2))
            disparity.rightView = dst3
            disparity.Run(task.leftView)
            dst2 = disparity.dst2
            dst3 = disparity.dst3
            labels = disparity.labels
        End Sub
    End Class






    'Z = B * f / disparity  - we are using here: disparity = B * f / Z
    'where:

    ' Z Is the depth in meters
    ' B Is the baseline in meters
    ' f Is the focal length in pixels
    ' disparity Is the disparity in pixels
    ' The baseline Is the distance between the two cameras in a stereo setup.
    ' The focal length Is the distance between the camera's lens and the sensor. The disparity is the difference in the x-coordinates of the same cv.Point in the left and right images.

    ' For example, if the baseline Is 0.5 meters, the focal length Is 1000 pixels, And the disparity Is 100 pixels, then the depth Is

    ' Z = 0.5 * 1000 / 100 = 5 meters
    ' The Function() relating depth To disparity Is only valid For a calibrated stereo setup.
    Public Class XR_Disparity_Inverse : Inherits TaskParent
        Public Sub New()
            task.drawRect = New cv.Rect(dst2.Width / 2 - 10, dst2.Height / 2 - 10, 20, 20)
            desc = "Use the depth to find the disparity"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.leftView
            dst3 = task.rightView
            ' assuming StereoLabs Zed 2i camera for now.
            ' disparity = B * f / depth
            Dim camInfo = task.calibData
            If task.drawRect.Width > 0 Then
                Dim white As New Vec3b(255, 255, 255)
                For y = 0 To task.drawRect.Height - 1
                    For x = 0 To task.drawRect.Width - 1
                        Dim depth = task.pcSplit(2)(task.drawRect).Get(Of Single)(y, x)
                        If depth > 0 Then
                            Dim disp = camInfo.baseline * camInfo.leftIntrinsics.fx / depth
                            dst3(task.drawRect).Set(Of Vec3b)(y, x - disp, white)
                        End If
                    Next
                Next
            End If
        End Sub
    End Class








    Public Class XR_Disparity_Color8u : Inherits TaskParent
        Dim color8u As New Color8U_LeftRight
        Dim disparity As New Disparity_LeftToRight
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Measure the impact of the color8u transforms on the bricks."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = task.rightView.Clone
            color8u.Run(src)

            dst2 = src.Clone
            disparity.rightView = color8u.dst3
            disparity.Run(color8u.dst2)
            dst3 = disparity.dst3
            labels = disparity.labels

            Rectangle(task.color, disparity.rect, Scalar.All(255), task.lineWidth)
            Rectangle(dst1, disparity.matchRect, Scalar.All(255), task.lineWidth)

            Dim index As Integer = task.grid.map.Get(Of Integer)(task.clickPoint.Y, task.clickPoint.X)
            Dim rect = task.grid.rects(index)
            Rectangle(dst2, rect, Scalar.All(255), task.lineWidth)
        End Sub
    End Class




    'Public Class Disparity_PlotError : Inherits TaskParent
    '    Dim plot As New PlotOpenCV_CPP
    '    Dim options As New Options_MotionCloud
    '    Public Sub New()
    '        desc = "Plot the error as a function of distance."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        options.Run()

    '        ' assume the disparity can be off by options.pixelError pixels
    '        Dim disparityCoefficient = options.pixelError / (task.calibData.baseline * task.calibData.leftIntrinsics.fx)

    '        plot.srcX.Clear()
    '        plot.srcY.Clear()

    '        Dim x As Double
    '        Dim y As Double
    '        Dim maxDepth = 20 ' meters * 4 = 5 meters
    '        For i = 0 To maxDepth - 1
    '            x += 0.25
    '            y = disparityCoefficient * x * x
    '            plot.srcX.Add(x)
    '            plot.srcY.Add(y)
    '        Next

    '        plot.Run(src)
    '        dst2 = plot.dst2
    '        labels(2) = "Depth (x) varies from 0 to " + x.ToString(fmt1) + " meters while error (y) varies from 0 to " +
    '                         (plot.srcY.Last * 100).ToString(fmt1) + " cm's"

    '        SetTrueText("Error = " + disparityCoefficient.ToString("0.000000") + " * depth * depth", 3)
    '    End Sub
    'End Class





    Public Class Disparity_LeftRightOverlay : Inherits TaskParent
        Dim computed As New Disparity_Basics
        Dim mapX As Mat
        Dim mapY As Mat
        Public Sub New()
            desc = "Translate the right image into the left image using task.disparity where depth is present."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.leftView.Clone
            dst3 = task.rightView.Clone

            Dim disp32 As New Mat
            If task.disparity Is Nothing OrElse task.disparity.Empty Then
                computed.Run(emptyMat)
                disp32 = computed.dst1
            ElseIf task.disparity.Type = MatType.CV_32F Then
                disp32 = task.disparity
            Else
                task.disparity.ConvertTo(disp32, MatType.CV_32F)
            End If
            If disp32.Size <> dst2.Size Then Resize(disp32, disp32, dst2.Size)

            Dim dispAbs As New Mat
            Absdiff(disp32, Scalar.All(0), dispAbs)

            If mapX Is Nothing OrElse mapX.Size <> dispAbs.Size OrElse task.optionsChanged Then
                mapX = New Mat(dispAbs.Size, MatType.CV_32F)
                mapY = New Mat(dispAbs.Size, MatType.CV_32F)
                Dim xRow = New Mat(1, dispAbs.Width, MatType.CV_32F)
                Dim yCol = New Mat(dispAbs.Height, 1, MatType.CV_32F)
                For i = 0 To dispAbs.Width - 1
                    xRow.Set(Of Single)(0, i, i)
                Next
                For i = 0 To dispAbs.Height - 1
                    yCol.Set(Of Single)(i, 0, i)
                Next
                Repeat(xRow, dispAbs.Height, 1, mapX)
                Repeat(yCol, 1, dispAbs.Width, mapY)
            End If

            ' Left-aligned disparity: right pixel for left (x,y) is at (x - disparity, y)
            Dim mapXuse As New Mat
            Subtract(mapX, dispAbs, mapXuse)

            Dim warpedRight As New Mat
            Remap(task.rightView, warpedRight, mapXuse, mapY, InterpolationFlags.Nearest,
                  BorderTypes.Constant, Scalar.All(0))

            warpedRight.CopyTo(dst2, task.depthmask)

            labels(2) = "Left view with right-image pixels overlaid where depth is present"
            labels(3) = "Right view"
            If standaloneTest() Then dst2 = ShowAddweighted(task.leftView, dst2, labels(2))
        End Sub
    End Class
End Namespace