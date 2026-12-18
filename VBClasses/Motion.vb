Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports OpenCvSharp.XFeatures2D
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Motion_Basics : Inherits TaskParent
        Public motionList As New List(Of Integer)
        Public diff As New Diff_Basics
        Public mask As New Mat(dst2.Size, MatType.CV_8U, 255)
        Public motionRightMask As New Mat(dst2.Size, MatType.CV_8U, 255) ' motion in the right image.
        Public Sub New()
            ' If standalone Then task.gOptions.showMyDst1.Checked = True
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            dst3 = New Mat(dst3.Size, MatType.CV_8U, 0)
            desc = "Find all the grid rects that had motion since the last frame."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            SetTrueText("Use the Feature Options 'Color Diff Threshold' or " + vbCrLf +
                        "the Feature Option 'Motion pixel threshold'." + vbCrLf +
                        " to adjust accuracy of accumulated image.", 3)

            If src.Channels <> 1 Then src = task.gray.Clone
            If task.optionsChanged Or heartbeatLTX() Then
                dst2 = src.Clone
                motionList.Clear()
                mask.SetTo(255)
                Exit Sub
            End If

            diff.lastFrame = dst2
            diff.Run(src)

            motionList.Clear()
            For i = 0 To task.grid.rects.Count - 1
                Dim diffCount = CountNonZero(diff.dst2(task.grid.rects(i)))
                If diffCount >= task.fOptions.MotionPixelSlider.Value Then motionList.Add(i)
            Next

            mask.SetTo(0)
            ' The following loop adds the neighbors - it is a just a way to reduce artifacts.
            Dim nabeList As New HashSet(Of Integer)
            For Each index In motionList
                For Each nabeIndex In task.grid.nabes(index)
                    If nabeList.Contains(nabeIndex) = False Then
                        nabeList.Add(nabeIndex)
                        Dim rect = task.grid.rects(nabeIndex)
                        src(rect).CopyTo(dst2(rect))
                        mask(rect).SetTo(255)
                    End If
                Next
            Next

            If motionList.Count / task.grid.rects.Count > 0.5 Then
                mask.SetTo(255)
                src.CopyTo(dst2)
                labels(2) = "Image below is accumulated using motion mask.  Grid rects with motion: all of them."
            Else
                dst3 = mask
                labels(2) = "Image below is accumulated using motion mask.  " +
                            "Grid rects with motion: " + CStr(nabeList.Count)
            End If

            'dst1 = task.rightView.Clone
            'motionRight.Run(task.rightView)
            'motionRightMask = motionRight.dst3
            'dst1.SetTo(255, motionRightMask)

            'motionRight.SetTo(0)
            'nabeList.Clear()
            'For Each index In motionList
            '    For Each nabeIndex In task.grid.nabes(index)
            '        If nabeList.Contains(nabeIndex) = False Then
            '            Dim rect = task.grid.rects(nabeIndex)
            '            Dim depth = task.pcSplit(2)(rect).Mean(task.depthmask(rect))(0)
            '            If depth = 0 Then
            '                ' must handle the case where there is no depth data...
            '                Continue For
            '            End If
            '            rect.X -= task.calibData.baseline * task.calibData.leftIntrinsics.fx / depth
            '            If rect.X >= 0 And rect.X + rect.Width < dst2.Width Then
            '                motionRight(rect).SetTo(255)
            '            End If
            '            nabeList.Add(nabeIndex)
            '        End If
            '    Next
            'Next
            'dst1.SetTo(255, motionRight)
        End Sub
    End Class




    Public Class Motion_Validate : Inherits TaskParent
        Dim diff As New Diff_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMotionMask.Checked = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "Current grayscale image"
            labels(2) = "Grayscale image constructed from previous images + motion updates."
            labels(3) = "Highlighted difference of task.gray and the one built with the motion data.  "
            desc = "Compare task.gray to constructed images to verify Motion_Basics is working"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst1 = task.gray
            dst2 = task.motion.dst2.Clone

            diff.lastFrame = dst2
            diff.Run(dst1)
            Threshold(diff.dst2, dst3, task.colorDiffThreshold, 255, ThresholdTypes.Binary)

            Dim count = CountNonZero(dst3)
            strOut = "Pixels different from camera image: " + CStr(count) + " (" +
                  (count / src.Total).ToString("0%") + ")" + vbCrLf +
                 "Grid rects with more than " + CStr(task.fOptions.MotionPixelSlider.Value) +
                 " pixels different: " + CStr(task.motion.motionList.Count)
            SetTrueText(strOut, 3)
        End Sub
    End Class




    Public Class XR_Motion_Basics : Inherits TaskParent
        Public motionSort As New List(Of Integer)
        Public diff As New Diff_Basics
        Public motionMask As New Mat(dst2.Size, MatType.CV_8U, 255)
        Public Sub New()
            If standalone Then task.gOptions.showMotionMask.Checked = True
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            labels(3) = "The motion mask"
            desc = "Find all the grid rects that had motion since the last frame."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.gray.Clone
            If task.optionsChanged Then dst2 = src.Clone

            diff.lastFrame = dst2
            diff.Run(src)

            Dim gridList As New SortedList(Of Integer, Integer)
            task.fOptions.MotionPixelSlider.Value = task.fOptions.MotionPixelSlider.Value
            For i = 0 To task.grid.rects.Count - 1
                Dim r = task.grid.rects(i)
                Dim diffCount = CountNonZero(diff.dst2(r))
                If diffCount >= task.fOptions.MotionPixelSlider.Value Then
                    For Each index In task.grid.nabes(i)
                        If gridList.ContainsKey(index) = False Then gridList.Add(index, index)
                    Next
                End If
            Next

            motionSort = New List(Of Integer)(gridList.Keys)
            motionMask.SetTo(0)
            For Each index In motionSort
                Dim rect = task.grid.rects(index)
                src(rect).CopyTo(dst2(rect))
                motionMask(rect).SetTo(255)
            Next
            dst3 = motionMask

            labels(2) = "Grid rects with motion: " + CStr(motionSort.Count)
        End Sub
    End Class






    Public Class Motion_ValidateColor : Inherits TaskParent
        Public Sub New()
            If standalone Then task.gOptions.showMotionMask.Checked = True
            labels(2) = "Current color image."
            labels(3) = "Accumulated color image."
            desc = "Compare visually task.color to the constructed images to verify motion mask."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.color
            If task.firstPass Then dst3 = task.color.Clone Else task.color.CopyTo(dst3, task.motion.mask)
        End Sub
    End Class






    Public Class XR_Motion_ValidateRight : Inherits TaskParent
        Dim diff As New Diff_Basics
        Dim motionRight As New Motion_Right
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "Current right image"
            labels(2) = "Right image constructed from previous images + motion updates."
            labels(3) = "Highlighted difference of task.rightView and the one built with the motion data."
            desc = "Validate that the right image motion mask (Motion_RightImage) is working properly."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            motionRight.Run(emptyMat)

            dst1 = task.rightView.Clone
            dst2 = motionRight.motion.dst2.Clone()

            diff.lastFrame = dst2
            diff.Run(dst1)
            Threshold(diff.dst3, dst3, task.fOptions.MotionPixelSlider.Value, 255, ThresholdTypes.Binary)

            SetTrueText("Pixels different from camera image: " + CStr(CountNonZero(diff.dst2)) + vbCrLf +
                        "Grid rects with more than " + CStr(task.fOptions.MotionPixelSlider.Value) +
                        " pixels different: " + CStr(motionRight.motion.motionList.Count), 3)

            For Each index In motionRight.motion.motionList
                Rectangle(dst1, task.grid.rects(index), Scalar.All(255), task.lineWidth)
            Next
        End Sub
    End Class





    Public Class Motion_CorrelationToLast : Inherits TaskParent
        Public cList As New List(Of Single)
        Public plotHist As New PlotBar_Basics
        Public lastFrame As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            plotHist.createHistogram = True
            plotHist.minRange = -1.01
            plotHist.maxRange = 1.01
            plotHist.shadeValues = False
            task.gOptions.HistBinBar.Value = task.gOptions.HistBinBar.Maximum
            desc = "Measure the correlation of grid elements that appear to have changed."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.gray.Clone

            If task.optionsChanged Then lastFrame = src.Clone

            dst2 = src
            Dim maxCorrelation As Single = task.fOptions.MatchCorrSlider.Value / 100

            Dim count As Integer
            Dim correlationMat As New Mat
            dst3 = src.Clone
            cList.Clear()
            For Each index In task.motion.motionList
                Dim r = task.grid.rects(index)
                MatchTemplate(dst2(r), lastFrame(r), correlationMat, TemplateMatchModes.CCoeffNormed)

                Dim corr = correlationMat.Get(Of Single)(0, 0)
                cList.Add(corr)

                If corr < maxCorrelation Then
                    Rectangle(dst3, r, white, task.lineWidth)
                    count += 1
                Else
                    Rectangle(dst3, r, black, task.lineWidth)
                End If
            Next

            lastFrame = src.Clone

            If cList.Count > 0 Then
                plotHist.Run(Mat.FromPixelData(cList.Count, 1, MatType.CV_32F, cList.ToArray))
                dst1 = plotHist.dst2

                labels(2) = "Min = " + cList.Min.ToString(fmt1) + ", Max = " + cList.Max.ToString(fmt1)
                labels(3) = CStr(count) + " had a correlation < " + maxCorrelation.ToString(fmt2) + " (" +
                                (count / cList.Count).ToString("0%") + ")" +
                                " The black squares have high correlation."
            End If
        End Sub
    End Class




    Public Class Motion_Correlation : Inherits TaskParent
        Public cList As New List(Of Single)
        Public plotHist As New PlotBar_Basics
        Public lastFrame As New Mat(dst2.Size, MatType.CV_8U, 0)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            plotHist.createHistogram = True
            plotHist.minRange = -1.01
            plotHist.maxRange = 1.01
            plotHist.shadeValues = False
            task.gOptions.HistBinBar.Value = task.gOptions.HistBinBar.Maximum
            desc = "Use correlation to determine differences at the grid level."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then src = task.gray.Clone

            If task.optionsChanged Then lastFrame = src.Clone

            dst2 = src
            Dim maxCorrelation As Single = task.fOptions.MatchCorrSlider.Value / 100

            Dim count As Integer
            Dim correlationMat As New Mat
            dst3 = src.Clone
            cList.Clear()
            For Each r In task.grid.rects
                MatchTemplate(dst2(r), lastFrame(r), correlationMat, TemplateMatchModes.CCoeffNormed)

                Dim corr = correlationMat.Get(Of Single)(0, 0)
                cList.Add(corr)

                If corr < maxCorrelation Then
                    Rectangle(dst3, r, white, task.lineWidth)
                    count += 1
                End If
            Next

            lastFrame = src.Clone

            plotHist.Run(Mat.FromPixelData(cList.Count, 1, MatType.CV_32F, cList.ToArray))
            dst1 = plotHist.dst2

            labels(2) = "Min = " + cList.Min.ToString(fmt1) + ", Max = " + cList.Max.ToString(fmt1)
            labels(3) = CStr(count) + " had a correlation < " + maxCorrelation.ToString(fmt2) + " (" +
                            (count / cList.Count).ToString("0%") + ")"

        End Sub
    End Class




    Public Class Motion_Throttle : Inherits TaskParent
        Dim motionPlot As New Motion_CorrelationToLast
        Public strList As New List(Of String)
        Const maxTrueTextLines As Integer = 18
        Public Sub New()
            task.gOptions.showMotionMask.Checked = True
            desc = "Adjust the color difference threshold based on the histogram of the grid rects."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then strList.Clear()

            ' only check no more than once a heartbeat..
            If heartbeatX() Then

                Dim nextMsg As String
                motionPlot.Run(task.gray.Clone)
                If motionPlot.plotHist.histArray Is Nothing Then Exit Sub

                Dim histArray = motionPlot.plotHist.histArray
                Dim identicals = histArray(histArray.Length - 1)

                dst3 = motionPlot.dst1

                ' Only update the slider when there is a lot of motion - more than X% ...
                If task.motion.motionList.Count / task.grid.rects.Count > 0.1 Then
                    Dim currThreshold = task.fOptions.ColorDiffSlider.Value
                    Dim identicalRatio = identicals / task.motion.motionList.Count
                    Dim increasing As Boolean
                    Dim decreasing As Boolean
                    If identicalRatio < 0.05 And currThreshold > 1 Then
                        task.fOptions.ColorDiffSlider.Value -= 1
                        decreasing = True
                    ElseIf identicalRatio > 0.01 And currThreshold < (task.fOptions.ColorDiffSlider.Maximum - 1) Then
                        task.fOptions.ColorDiffSlider.Value += 1
                        increasing = True
                    End If

                    nextMsg = CStr(task.motion.motionList.Count) + vbTab + vbTab + (1 - identicalRatio).ToString("0%") +
                                                    vbTab + vbTab + identicalRatio.ToString("0%")
                    If increasing Then
                        nextMsg += vbTab + vbTab + "Increasing to " + CStr(currThreshold + 1)
                    ElseIf decreasing Then
                        nextMsg += vbTab + vbTab + "Decreasing to " + CStr(currThreshold - 1)
                    Else
                        nextMsg += vbTab + vbTab + "Stable at " + CStr(currThreshold)
                    End If

                    If nextMsg.Trim.Length > 0 Then strList.Add(nextMsg)
                End If

                If strList.Count > maxTrueTextLines Then strList.RemoveAt(0)
            End If

            strOut = "Motion Cells" + vbTab + "%Motion" + vbTab + "%Identical" + vbTab +
                             "Increase/Decrease" + vbCrLf
            For Each nextStr In strList
                strOut += nextStr + vbCrLf
            Next
            SetTrueText(strOut, 2)
        End Sub
    End Class






    Public Class Motion_CloudGrid : Inherits TaskParent
        Public motionSort As New List(Of Integer)
        Dim options As New Options_MotionCloud
        Public Sub New()
            If standalone Then task.gOptions.showMotionMask.Checked = True

            dst2 = New Mat(dst2.Size, MatType.CV_8U, 255)
            desc = "Find all the grid rects that had motion since the last frame."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            ' assume the disparity can be off by options.pixelError pixels
            Dim disparityCoefficient = options.pixelError / (task.calibData.baseline * task.calibData.leftIntrinsics.fx)

            Static lastDepth As Mat = task.pcSplit(2).Clone
            Static lastMask As Mat = task.depthmask.Clone
            motionSort.Clear()
            dst2.SetTo(0)
            Dim index As Integer
            Dim motionRGB As New List(Of Integer)(task.motion.motionList)
            If motionRGB.Count = 0 Then motionRGB.Add(-1)
            For i = 0 To task.grid.rects.Count - 1
                Dim r = task.grid.rects(i)
                ' make sure the RGB motion is present as well
                If i = motionRGB(index) Then
                    motionSort.Add(i)
                    dst2(r).SetTo(255)
                    If index < motionRGB.Count - 1 Then index += 1
                    Continue For
                End If
                Dim depth = Mean(task.pcSplit(2)(r), task.depthmask(r)).Val0
                If depth > 0 Then
                    Dim depthError = disparityCoefficient * depth * depth
                    Dim depthLast = Mean(lastDepth(r), lastMask(r)).Val0
                    If Math.Abs(depth - depthLast) > depthError Then
                        dst2(r).SetTo(255)
                        motionSort.Add(i)
                    End If
                End If
            Next

            For Each index In task.motion.motionList
                If motionSort.Contains(index) = False Then
                    motionSort.Add(index)
                End If
            Next

            lastDepth = task.pcSplit(2).Clone
            lastMask = task.depthmask.Clone
            labels(2) = "PointCloud grid rects with motion: " + CStr(motionSort.Count)
        End Sub
    End Class





    Public Class Motion_CloudPixel : Inherits TaskParent
        Dim options As New Options_MotionCloud
        Dim optionsAccum As New Options_AddWeighted
        Public Sub New()
            dst0 = New Mat(dst0.Size, MatType.CV_32F, 0)
            OptionParent.FindSlider("Accumulation weight of each image X100").Value = 50
            desc = "Find pixels whose variability exceeds the error estimate."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            optionsAccum.Run()

            Static lastDepth As Mat = task.pcSplit(2).Clone

            ' assume the disparity can be off by options.pixelError pixels
            Dim disparityCoefficient As Single = options.pixelError / (task.calibData.baseline * task.calibData.leftIntrinsics.fx)

            Dim errorMat As New Mat
            Multiply(task.pcSplit(2), task.pcSplit(2), errorMat)
            errorMat *= disparityCoefficient

            Dim depthDelta As New Mat
            Absdiff(task.pcSplit(2), lastDepth, depthDelta)

            Subtract(depthDelta, errorMat, dst2)
            Threshold(dst2, dst2, 0, 255, ThresholdTypes.Binary)
            ' dst2.ConvertTo(dst2, MatType.CV_8U)

            AccumulateWeighted(dst2, dst0, optionsAccum.accumWeighted, New Mat)
            dst0.ConvertTo(dst2, MatType.CV_8U)
            Threshold(dst2, dst2, 0, 255, ThresholdTypes.Binary)

            lastDepth = task.pcSplit(2).Clone
        End Sub
    End Class




    Public Class Motion_Right : Inherits TaskParent
        Public motion As New Motion_Basics
        Public Sub New()
            desc = "Build the MotionMask for the right camera."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            motion.Run(task.rightView)
            dst2 = motion.dst2
            dst3 = motion.mask.Clone
            labels(2) = motion.labels(2)
            labels(3) = "The motion mask for the right image"
        End Sub
    End Class




    Public Class Motion_Left : Inherits TaskParent
        Public motion As New Motion_Basics
        Public Sub New()
            desc = "Build the MotionMask for the left camera."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            motion.Run(task.leftView)
            dst2 = motion.dst2
            dst3 = motion.mask.Clone
            labels(2) = motion.labels(2)
            labels(3) = "The motion mask for the left image "
        End Sub
    End Class





    Public Class Motion_LeftRight : Inherits TaskParent
        Dim motionR As New Motion_Basics
        Public Sub New()
            desc = "Capture the motion in the left image and confirm it in the right image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Then Exit Sub
            dst2 = task.leftView.Clone
            dst2.SetTo(white, task.motion.mask)
            dst3 = task.rightView.Clone

            For Each index In task.motion.motionList
                Dim r = task.grid.rects(index)
                Dim depth As Single = Mean(task.pcSplit(2)(r), task.depthmask(r))(0)
                If depth = 0 Then Continue For

                Dim rRect = r
                Dim shift As Single = task.calibData.baseline * task.calibData.leftIntrinsics.fx / depth
                rRect.X -= shift
                If rRect.X < 0 Or rRect.X + rRect.Width >= dst2.Width Then Continue For

                Rectangle(dst3, rRect, white, task.lineWidth)
                For i = 0 To 3
                    Dim rNext = rRect
                    Select Case i
                        Case 0
                            rNext.X -= rRect.Width
                        Case 1
                            rNext.Y -= rRect.Height
                        Case 2
                            rNext.X += rRect.Width
                        Case 3
                            rNext.X += rRect.Height
                    End Select
                    Rectangle(dst3, rNext, white, task.lineWidth)
                Next
            Next
        End Sub
    End Class





    Public Class Motion_RightLeft : Inherits TaskParent
        Dim motionR As New Motion_Basics
        Public Sub New()
            desc = "Capture the motion in the right image and confirm it in the leftimage."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Then Exit Sub
            dst2 = task.leftView.Clone
            dst2.SetTo(white, task.motion.mask)
            dst3 = task.rightView.Clone

            motionR.Run(dst3)
            'For Each index In motionR.motionList
            '    Dim r = task.grid.rects(index)
            '    'Dim depth As Single = Mean(task.pcSplit(2)(r), task.depthmask(r))(0)
            '    'If depth = 0 Then Continue For

            '    Dim lRect = r
            '    Dim shift As Single = task.calibData.baseline * task.calibData.leftIntrinsics.fx / depth
            '    rRect.X += shift
            '    If rRect.X < 0 Or rRect.X + rRect.Width >= dst2.Width Then Continue For

            '    Rectangle(dst3, rRect, white, task.lineWidth)
            '    For i = 0 To 3
            '        Dim rNext = rRect
            '        Select Case i
            '            Case 0
            '                rNext.X -= rRect.Width
            '            Case 1
            '                rNext.Y -= rRect.Height
            '            Case 2
            '                rNext.X += rRect.Width
            '            Case 3
            '                rNext.X += rRect.Height
            '        End Select
            '        Rectangle(dst3, rNext, white, task.lineWidth)
            '    Next
            'Next
        End Sub
    End Class

End Namespace