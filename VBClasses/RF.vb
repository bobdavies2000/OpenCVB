Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Friend Class RF_Features
        Public Shared Function UseDepth() As Boolean
            Return task.pcSplit IsNot Nothing AndAlso task.pcSplit.Length > 2 AndAlso
                   task.pcSplit(2) IsNot Nothing AndAlso task.pcSplit(2).Empty = False
        End Function
        Public Shared Function FeatureNames(useDepth As Boolean) As String
            Return If(useDepth, "gray, depth, x, y", "gray, x, y")
        End Function
        Public Shared Sub AddPixel(samples As List(Of Single), x As Integer, y As Integer, useDepth As Boolean)
            samples.Add(CSng(task.gray.Get(Of Byte)(y, x)))
            If useDepth Then
                Dim depth As Single = 0
                If task.depthmask IsNot Nothing AndAlso task.depthmask.Get(Of Byte)(y, x) <> 0 Then
                    depth = task.pcSplit(2).Get(Of Single)(y, x)
                    If Single.IsFinite(depth) = False OrElse depth < 0 Then depth = 0
                End If
                samples.Add(depth)
            End If
            samples.Add(CSng(x))
            samples.Add(CSng(y))
        End Sub
        Public Shared Function ToMat(samples As List(Of Single), useDepth As Boolean) As cv.Mat
            Dim cols = If(useDepth, 4, 3)
            Dim rows = If(cols = 0, 0, samples.Count \ cols)
            If rows = 0 Then Return New cv.Mat(0, cols, MatType.CV_32F)
            Return Mat.FromPixelData(rows, cols, MatType.CV_32F, samples.ToArray).Clone
        End Function
    End Class




    Public Class RF_TrainData : Inherits TaskParent
        Dim fLess As New FeatureLess_Basics
        Public trainData As New cv.Mat
        Public response As New cv.Mat
        Public Sub New()
            desc = "Build a float trainData row for every pixel in each featureless cell: gray, depth when present, x, and y. The response is that cell's ID."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            Dim useDepth = RF_Features.UseDepth()
            Dim samples As New List(Of Single)
            Dim responseList As New List(Of Single)

            For Each rc In fLess.rcList
                If rc.ID = 0 Then Continue For
                Dim pts As New cv.Mat
                FindNonZero(rc.mask, pts)
                For i = 0 To pts.Rows - 1
                    Dim pt = pts.Get(Of cv.Point)(i, 0)
                    Dim x = rc.rect.X + pt.X
                    Dim y = rc.rect.Y + pt.Y
                    If x < 0 OrElse y < 0 OrElse x >= task.gray.Width OrElse y >= task.gray.Height Then Continue For

                    RF_Features.AddPixel(samples, x, y, useDepth)
                    responseList.Add(CSng(rc.ID))
                Next
            Next

            trainData = RF_Features.ToMat(samples, useDepth)
            Dim rows = responseList.Count
            If rows = 0 Then
                response = New cv.Mat(0, 1, MatType.CV_32F)
            Else
                response = Mat.FromPixelData(rows, 1, MatType.CV_32F, responseList.ToArray).Clone
            End If

            dst2 = fLess.dst2.Clone
            labels(2) = CStr(rows) + " pixels from " + CStr(Math.Max(0, fLess.rcList.Count - 1)) +
                        " featureless cells. trainData is " + CStr(trainData.Cols) + " floats: " +
                        RF_Features.FeatureNames(useDepth) + "."
            strOut = "trainData " + CStr(trainData.Rows) + " x " + CStr(trainData.Cols) + " CV_32F" + vbCrLf +
                     "response is rc.ID for each pixel" + vbCrLf +
                     fLess.labels(3)
            SetTrueText(strOut, 3)
        End Sub
    End Class






    Public Class RF_TestData : Inherits TaskParent
        Dim fLess As New FeatureLess_Basics
        Public testData As New cv.Mat
        Public Sub New()
            desc = "Cursor.ai: Build a float testData row for every pixel in fLess.unassigned that is 255, using the same features as trainData."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            fLess.Run(task.gray)

            Dim useDepth = RF_Features.UseDepth()
            Dim samples As New List(Of Single)
            Dim pts As New cv.Mat
            FindNonZero(fLess.unassigned, pts)
            For i = 0 To pts.Rows - 1
                Dim pt = pts.Get(Of cv.Point)(i, 0)
                If pt.X < 0 OrElse pt.Y < 0 OrElse pt.X >= task.gray.Width OrElse pt.Y >= task.gray.Height Then Continue For
                If fLess.unassigned.Get(Of Byte)(pt.Y, pt.X) <> 255 Then Continue For
                RF_Features.AddPixel(samples, pt.X, pt.Y, useDepth)
            Next

            testData = RF_Features.ToMat(samples, useDepth)
            CvtColor(fLess.unassigned, dst2, ColorConversionCodes.GRAY2BGR)
            labels(2) = CStr(testData.Rows) + " unassigned pixels. testData is " + CStr(testData.Cols) +
                        " floats: " + RF_Features.FeatureNames(useDepth) + "."
            strOut = "testData " + CStr(testData.Rows) + " x " + CStr(testData.Cols) + " CV_32F" + vbCrLf +
                     "Each row is a pixel where fLess.unassigned is 255."
            SetTrueText(strOut, 3)
        End Sub
    End Class
End Namespace
