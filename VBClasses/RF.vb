Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class RF_Basics : Inherits TaskParent
        Dim train As New RF_TrainData
        Dim test As New RF_TestData
        Dim ml As New ML_RandomForest
        Public Sub New()
            ml.alwaysTrainAndPredict = True
            desc = "Cursor.ai:Train a random forest on featureless-cell pixels and predict a cell ID for each unassigned pixel."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            train.Run(src)
            test.Run(src)
            dst3 = test.dst2

            ml.trainMat = train.trainData
            ml.trainResponse = train.response
            ml.testMat = test.testData
            ml.predictions = New cv.Mat
            ml.Run(emptyMat)

            Dim idMap = task.fLess.IDMap
            For i = 0 To test.pts.Cols - 1
                Dim pt = test.pts.Get(Of cv.Point)(0, i)
                Dim id = CInt(Math.Round(ml.predictions.Get(Of Single)(i, 0)))
                idMap.Set(Of Byte)(pt.Y, pt.X, CByte(id))
            Next

            dst2 = ApplyPal(idMap, 0)
            labels(2) = "RandomForest predicted " + CStr(test.pts.Cols) + " unassigned pixels from " +
                        CStr(train.trainData.Rows) + " training pixels."
            labels(3) = "trainData " + CStr(train.trainData.Rows) + " x " + CStr(train.trainData.Cols) +
                        " testData " + CStr(test.testData.Rows) + " x " + CStr(test.testData.Cols) +
                        " Predicted cell ID is painted on each unassigned pixel."
        End Sub
    End Class





    Friend Class RF_Features
        Public Shared Sub AddPixel(samples As List(Of Single), x As Integer, y As Integer)
            samples.Add(CSng(task.gray.Get(Of Byte)(y, x)))
            samples.Add(task.pcSplit(2).Get(Of Single)(y, x))
            samples.Add(CSng(x))
            samples.Add(CSng(y))
        End Sub
    End Class




    Public Class RF_TrainData : Inherits TaskParent
        Public trainData As New cv.Mat
        Public response As New cv.Mat
        Public Sub New()
            If task.fLess Is Nothing Then task.fLess = New FeatureLess_Basics
            desc = "Cursor.ai: Build a float trainData row for every pixel in each featureless cell: gray, depth when present, x, and y. The response is that cell's ID."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim samples As New List(Of Single)
            Dim responseList As New List(Of Single)

            For Each rc In task.fLess.rcList
                If rc.ID = 0 Then Continue For
                Dim pts As New cv.Mat
                FindNonZero(rc.mask, pts)
                For i = 0 To pts.Cols - 1
                    Dim pt = pts.Get(Of cv.Point)(i, 0)
                    Dim x = rc.rect.X + pt.X
                    Dim y = rc.rect.Y + pt.Y
                    RF_Features.AddPixel(samples, x, y)
                    responseList.Add(CSng(rc.ID))
                Next
            Next

            Dim rows = responseList.Count
            If rows = 0 Then
                trainData = New cv.Mat(0, 4, MatType.CV_32F)
                response = New cv.Mat(0, 1, MatType.CV_32F)
            Else
                trainData = Mat.FromPixelData(rows, 4, MatType.CV_32F, samples.ToArray).Clone
                response = Mat.FromPixelData(rows, 1, MatType.CV_32F, responseList.ToArray).Clone
            End If

            dst2 = task.fLess.dst2.Clone
            labels(2) = CStr(rows) + " pixels from " + CStr(Math.Max(0, task.fLess.rcList.Count - 1)) +
                        " featureless cells. trainData is " + CStr(trainData.Cols) + " floats: " +
                        "gray, depth, x, y" + "."
            strOut = "trainData " + CStr(trainData.Rows) + " x " + CStr(trainData.Cols) + " CV_32F" + vbCrLf +
                     "response is rc.ID for each pixel" + vbCrLf +
                     task.fLess.labels(3)
            SetTrueText(strOut, 3)
        End Sub
    End Class






    Public Class RF_TestData : Inherits TaskParent
        Public testData As New cv.Mat
        Public pts As New cv.Mat
        Public Sub New()
            If task.fLess Is Nothing Then task.fLess = New FeatureLess_Basics
            desc = "Cursor.ai: Build a float testData row for every pixel in task.fLess.unassigned that is 255, using the same features as trainData."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim samples As New List(Of Single)
            FindNonZero(task.fLess.unassigned, pts)
            For i = 0 To pts.Cols - 1
                Dim pt = pts.Get(Of cv.Point)(0, i)
                If task.fLess.unassigned.Get(Of Byte)(pt.Y, pt.X) <> 255 Then Continue For
                RF_Features.AddPixel(samples, pt.X, pt.Y)
            Next

            If samples.Count = 0 Then
                testData = New cv.Mat(0, 4, MatType.CV_32F)
            Else
                testData = Mat.FromPixelData(samples.Count \ 4, 4, MatType.CV_32F, samples.ToArray).Clone
            End If
            CvtColor(task.fLess.unassigned, dst2, ColorConversionCodes.GRAY2BGR)
            labels(2) = CStr(testData.Rows) + " unassigned pixels. testData is " + CStr(testData.Cols) +
                        " floats: gray, depth, x, y."
            strOut = "testData " + CStr(testData.Rows) + " x " + CStr(testData.Cols) + " CV_32F" + vbCrLf +
                     "Each row is a pixel where task.fLess.unassigned is 255."
            SetTrueText(strOut, 3)
        End Sub
    End Class
End Namespace
