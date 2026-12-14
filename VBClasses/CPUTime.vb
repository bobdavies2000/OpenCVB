Imports System.Windows.Documents

Namespace VBClasses
    Public Class CPUTime
        ' TreeView and trace Data.
        Public callTrace As New List(Of String)
        Public algorithm_msMain As New List(Of Single)
        Public algorithmNamesMain As New List(Of String)
        Public algorithm_ms As New List(Of Single)
        Public algorithmNames As New List(Of String)
        Public algorithmTimes As New List(Of DateTime)
        Public algorithmStack As New Stack()
        Public paintTime As Single
        Public displayObjectName As String
        Public displayObjectIndex As Integer
        Public activeObjects As New List(Of Object)
        Dim lastMeasureTime As DateTime = Now
        Public Sub startRun(algName As String)
            algorithmNames.Clear()
            algorithm_ms.Clear()
            algorithmTimes.Clear()

            algorithmNames.Add("Wait For Input")
            algorithm_ms.Add(0)
            algorithmTimes.Add(Now)

            algorithmNames.Add(algName)
            algorithm_ms.Add(0)
            algorithmTimes.Add(Now)

            algorithmStack = New Stack()
            algorithmStack.Push(0)
            algorithmStack.Push(1)
        End Sub
        Public Sub measureStartRun(algName As String)
            Dim nextTime = Now
            If algorithmNames.Contains(algName) = False Then
                algorithmNames.Add(algName)
                algorithm_ms.Add(0)
                algorithmTimes.Add(nextTime)
            End If

            ' Credit elapsed time to the parent currently on the stack (if any).
            If algorithmStack.Count > 0 Then
                Dim parentIndex = CInt(algorithmStack.Peek)
                Dim elapsedTicks = nextTime.Ticks - algorithmTimes(parentIndex).Ticks
                Dim span = New TimeSpan(elapsedTicks)
                algorithm_ms(parentIndex) += span.Ticks / TimeSpan.TicksPerMillisecond
            End If

            ' Always push so measureEndRun has a matching frame to pop.
            Dim index = algorithmNames.IndexOf(algName)
            If index < 0 Then Return
            algorithmTimes(index) = nextTime
            algorithmStack.Push(index)
        End Sub
        Public Sub measureEndRun()
            If algorithmStack.Count = 0 Then Return

            Dim nextTime = Now
            Dim index = CInt(algorithmStack.Pop())
            Dim elapsedTicks = nextTime.Ticks - algorithmTimes(index).Ticks
            Dim span = New TimeSpan(elapsedTicks)
            algorithm_ms(index) += span.Ticks / TimeSpan.TicksPerMillisecond

            ' Resume timing the parent frame when one remains.
            If algorithmStack.Count > 1 Then algorithmTimes(CInt(algorithmStack.Peek)) = nextTime
        End Sub
        Public Function PrepareReport(treeData As List(Of String)) As String
            Static percentTime As String = ""
            Dim nextMeasureTime As DateTime = Now

            Dim elapsedWaitTicks = nextMeasureTime.Ticks - lastMeasureTime.Ticks
            Dim spanWait = New TimeSpan(elapsedWaitTicks)
            lastMeasureTime = nextMeasureTime

            ' measureSpan is the number of milliseconds since last call
            Dim measureSpan = spanWait.Ticks / TimeSpan.TicksPerMillisecond

            Dim algorithm_ms = New List(Of Single)(task.cpu.algorithm_ms)
            Dim sumTime = algorithm_ms.Sum()
            If sumTime = 0 Then Return percentTime
            For i = 0 To algorithm_ms.Count - 1
                task.cpu.algorithm_ms(i) = 0
            Next

            algorithm_ms(0) = measureSpan - sumTime
            Dim PercentTimes As New SortedList(Of Single, String)(New compareAllowIdenticalSingleInverted)
            Dim percentStr As String = ""
            For i = 0 To algorithm_ms.Count - 1
                algorithm_ms(i) /= measureSpan
                If algorithm_ms(i) < 0 Then algorithm_ms(i) = 0
                Dim str = algorithm_ms(i).ToString("00.0%") + " " + task.cpu.algorithmNames(i)
                If task.cpu.displayObjectName IsNot Nothing Then
                    If task.cpu.displayObjectName.Length > 0 Then
                        Dim algName = str.Split(" "c)
                        If task.cpu.displayObjectName.Contains(algName(1)) Then percentStr = str
                    End If
                End If
                PercentTimes.Add(algorithm_ms(i), str)
            Next


            Dim paintStr = task.cpu.paintTime.ToString(fmt1) + " ms paint time / second"
            task.cpu.paintTime = 0

            Dim otherTimes As New List(Of Single)
            For Each percent In PercentTimes.Keys
                If percent < 0.01 Then otherTimes.Add(percent)
            Next

            percentTime = "Click on an algorithm to see more info. " + vbCrLf + vbCrLf
            percentTime += "Algorithm FPS = " + task.fpsAlgorithm.ToString(fmt0) + vbCrLf
            percentTime += "Camera FPS = " + task.fpsCamera.ToString(fmt0) + vbCrLf
            If task.Settings.paintFrequency < 0 Then
                percentTime += "Paint Frequency: every heart beat" + vbCrLf + vbCrLf
            ElseIf task.Settings.paintFrequency = 0 Then
                percentTime += "Paint Freq: long-term heart beat" + vbCrLf + vbCrLf
            Else
                percentTime += "Paint Frequency: " + CStr(task.Settings.paintFrequency) + vbCrLf + vbCrLf
            End If

            Dim timeDataTree As New List(Of String)(treeData)
            percentTime += paintStr + vbCrLf + vbCrLf
            For i = 0 To PercentTimes.Count - 1
                If PercentTimes.ElementAt(i).Key > 0.01 Then
                    Dim str = PercentTimes.ElementAt(i).Value
                    Dim index = treeData.IndexOf(str.AsSpan(6).ToString())
                    percentTime += str + vbCrLf
                    If index >= 0 Then timeDataTree(index) = String.Concat(str.AsSpan(0, 5), " ".AsSpan(), timeDataTree(index).AsSpan())
                End If
            Next

            percentTime += otherTimes.Sum.ToString("00.0%") + " " + CStr(otherTimes.Count) + " algorithms each < 1.0%" +
                                                vbCrLf + vbCrLf + "Click tree at left to see it below:" + vbCrLf + vbCrLf

            percentTime += If(percentStr = "", "Inactive algorithm selected", percentStr)
            Return percentTime
        End Function
    End Class
End Namespace
