Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class TrueText
        Public text As String
        Public picTag = 2
        Public pt As cv.Point
        Private Sub setup(_text As String, _pt As cv.Point, camPicIndex As Integer)
            text = _text
            pt = _pt
            picTag = camPicIndex
        End Sub
        Public Sub New(_text As String, _pt As cv.Point, camPicIndex As Integer)
            setup(_text, _pt, camPicIndex)
        End Sub
        Public Sub New(_text As String, _pt As cv.Point)
            setup(_text, _pt, 2)
        End Sub
    End Class
    Public Class TaskParent : Implements IDisposable
        ' these variables are specific to each algorithm
        Public check As New OptionsCheckbox
        Public combo As New OptionsCombo
        Public radio As New OptionsRadioButtons
        Public sliders As New OptionsSliders
        Public standalone As Boolean
        Public dst0 As Mat, dst1 As Mat, dst2 As Mat, dst3 As Mat
        Public labels() As String = {"", "", "", ""}
        Public traceName As String
        Public desc As String
        Public cPtr As IntPtr
        Public trueData As New List(Of TrueText)
        Public strOut As String
        Public emptyMat As New Mat
        Public emptyRect As New cv.Rect
        Public newPoint As New cv.Point
        Public Sub New()
            traceName = Me.GetType.Name

            If task.cpu.callTrace.Count = 0 Then
                task.cpu.callTrace.Add(task.Settings.algorithm + "\")
                task.cpu.activeObjects.Add(Nothing)
            End If

            Dim stackTrace = Environment.StackTrace
            Dim lines() = stackTrace.Split(vbCrLf)
            Dim callStack As String = ""
            For i = 0 To lines.Length - 1
                If lines(i).Contains("  at System.Environment") Then Continue For
                If lines(i).Contains("  at TaskParent") Then Continue For
                If lines(i).Contains("InvokeStub") Then Continue For
                lines(i) = Trim(lines(i))
                lines(i) = lines(i).Replace("at VBClasses.", "")
                lines(i) = lines(i).Substring(0, InStr(lines(i), ".") - 1)
                If lines(i).StartsWith("at AlgorithmTask") Then Exit For
                If lines(i).StartsWith("at Microsoft") Then Continue For
                If lines(i).StartsWith("at System") Then Continue For
                If lines(i).StartsWith("at Main") Then Continue For
                If lines(i).StartsWith("at Startup") Then Continue For
                If lines(i).StartsWith("at Windows") Then Continue For
                If lines(i).StartsWith("TaskParent") Then Continue For
                If lines(i).StartsWith("at ") Then lines(i) = lines(i).Replace("at ", "")
                callStack = lines(i) + "\" + callStack
            Next
            If callStack.StartsWith("AlgorithmTask") Then callStack = callStack.Replace("AlgorithmTask\", "")

            dst0 = New Mat(task.workRes, MatType.CV_8UC3, 0)
            dst1 = New Mat(task.workRes, MatType.CV_8UC3, 0)
            dst2 = New Mat(task.workRes, MatType.CV_8UC3, 0)
            dst3 = New Mat(task.workRes, MatType.CV_8UC3, 0)

            standalone = traceName = task.Settings.algorithm
            callStack = callStack.Replace("at Startup\", "")
            callStack = callStack.Replace("at Windows\", "")

            If callStack = task.Settings.algorithm + "\" Then
                task.cpu.callTrace(0) = callStack
                task.cpu.activeObjects(0) = Me
            Else
                task.cpu.activeObjects.Add(Me)
                task.cpu.callTrace.Add(callStack)
            End If

            labels = {"", "", traceName, ""}
            For i = 0 To task.cpu.callTrace.Count - 1
                Dim td = task.cpu.callTrace(i)
                If td.StartsWith(task.Settings.algorithm) = False Then
                    td = task.Settings.algorithm + "\" + td
                End If
                task.cpu.callTrace(i) = td
            Next
            If standalone Then task.cpu.initialize(traceName)
        End Sub
        Public Sub SetTrueText(text As String, pt As cv.Point, Optional picTag As Integer = 2)
            SetTrueTextBase(text, pt, picTag)
        End Sub
        Public Sub SetTrueText(text As String, Optional picTag As Integer = 2)
            SetTrueTextBase(text, New cv.Point(0, 0), picTag)
        End Sub
        Public Sub SetTrueTextBase(text As String, pt As cv.Point, picTag As Integer)
            If text Is Nothing Then Return
            Dim strnext As New TrueText(text, pt, picTag)
            trueData.Add(strnext)
        End Sub
        Public Function standaloneTest() As Boolean
            If standalone Or task.cpu.displayObjectName = traceName Or
                task.gOptions.DebugCheckBox.Checked Then Return True
            Return False
        End Function
        Public Shared Function heartbeatLTX() As Boolean
            If task.heartBeatLT And task.gOptions.DebugCheckBox.Checked = False Or
                task.optionsChanged Then Return True
            Return False
        End Function
        Public Shared Function heartbeatX() As Boolean
            If task.heartBeat And task.gOptions.DebugCheckBox.Checked = False Or
                task.optionsChanged Then Return True
            Return False
        End Function
        Public Shared Function ApplyPal(input As Mat, Optional firstEntry As Byte = 1) As Mat
            Dim output As New Mat
            'ApplyColorMap(input, output, Palette_Basics.palettes(task.paletteIndex))

            task.colorMap.Set(Of Vec3b)(0, 0, If(firstEntry = 0, New Vec3b(0, 0, 0), task.vecColors(0)))

            If input.Type <> MatType.CV_8U Then
                Dim input8u As New Mat
                input.ConvertTo(input8u, MatType.CV_8U)
                ApplyColorMap(input8u, output, task.colorMap)
                Return output
            End If
            ApplyColorMap(input, output, task.colorMap)
            Return output
        End Function
        Public Shared Function ShowAddweighted(src1 As Mat, src2 As Mat, ByRef label As String) As Mat
            Static addw As New AddWeighted_Basics With {.src2 = src2}
            addw.Run(src1)
            Dim wt = addw.options.addWeighted
            label = "AddWeighted: src1 = " + wt.ToString("0%") + " vs. src2 = " + (1 - wt).ToString("0%")
            Return addw.dst2
        End Function
        Public Shared Sub DrawTour(dst As Mat, contour As List(Of cv.Point), color As Scalar,
                                   Optional lineWidth As Integer = -1,
                                   Optional lineType As LineTypes = LineTypes.Link8)
            If contour Is Nothing Then Exit Sub
            If contour.Count < 3 Then Exit Sub ' this is not enough to draw.
            Dim listOfPoints = New List(Of List(Of cv.Point))({contour})
            DrawContours(dst, listOfPoints, 0, color, lineWidth, lineType)
        End Sub
        Public Shared Sub DrawTour(dst As Mat, contoursEx As List(Of List(Of cv.Point)), color As Scalar,
                                   Optional lineWidth As Integer = -1,
                                   Optional lineType As LineTypes = LineTypes.Link8)
            If contoursEx Is Nothing Then Exit Sub
            DrawContours(dst, contoursEx, -1, color, lineWidth, lineType)
        End Sub
        Public Sub Run(src As cv.Mat)
            task.cpu.measureStartRun(traceName)

            trueData.Clear()
            'Try
            RunAlg(src)
            'Catch ex As Exception
            '    Debug.WriteLine($"Exception in {traceName}: {ex.Message}")
            '    Debug.WriteLine($"Stack trace: {ex.StackTrace}")
            '    Debugger.Break()
            'End Try

            task.cpu.measureEndRun()
        End Sub
        Public Overridable Sub RunAlg(src As cv.Mat)
            ' every algorithm overrides this Sub 
        End Sub
        Public Sub Dispose() Implements IDisposable.Dispose
            GC.SuppressFinalize(Me)
        End Sub
    End Class
End Namespace