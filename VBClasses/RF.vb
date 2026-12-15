Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class RF_Basics : Inherits TaskParent
        Dim train As New RF_TrainData
        Dim test As New RF_TestData
        Dim ml As New ML_RandomForest
        Public Sub New()
            ml.alwaysTrainAndPredict = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Cursor.ai:Train a random forest on featureless-cell pixels and predict a cell ID for each unassigned pixel."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            train.Run(src)
            test.Run(src)
            dst1 = task.fLess.dst2

            ml.trainMat = train.trainData
            ml.trainResponse = train.response
            ml.testMat = test.testData
            ml.predictions = New cv.Mat
            ml.Run(emptyMat)

            Dim idMap = task.fLess.IDMap.Clone
            dst3.SetTo(0)
            For Each rc In test.boundary.rcList
                If rc.Index = 0 Then Continue For
                rc.ID = CInt(Math.Round(ml.predictions.Get(Of Single)(rc.Index, 0)))
                ' idMap(rc.rect).SetTo(rc.ID, rc.mask)
                dst3(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            If task.toggleOn Then task.fLess.IDMap.CopyTo(dst3, task.fLess.fLessMask)
            dst2 = ApplyPal(dst3, 0)
            labels(2) = "RandomForest predicted " + CStr(test.boundary.rcList.Count) + " unassigned cells from " +
                        CStr(train.trainData.Rows) + " training cells."
            labels(3) = "trainData " + CStr(train.trainData.Rows) + " x " + CStr(train.trainData.Cols) +
                        " testData " + CStr(test.testData.Rows) + " x " + CStr(test.testData.Cols) +
                        " Predicted cell ID is painted on each unassigned cell."
        End Sub
    End Class





    Friend Class RF_Features
        Public Shared Sub AddPixel(samples As List(Of Single), rc As rcData)
            samples.Add(CSng(rc.grayMin))
            samples.Add(CSng(rc.grayAvg))
            samples.Add(CSng(rc.grayMax))
            samples.Add(rc.depthMin)
            samples.Add(rc.depthAvg)
            samples.Add(rc.depthMax)
            samples.Add(CSng(rc.maxDist.X))
            samples.Add(CSng(rc.maxDist.Y))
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
                RF_Features.AddPixel(samples, rc)
                responseList.Add(CSng(rc.ID))
            Next

            Dim rows = task.fLess.rcList.Count
            trainData = Mat.FromPixelData(rows, 8, MatType.CV_32F, samples.ToArray).Clone
            response = Mat.FromPixelData(rows, 1, MatType.CV_32F, responseList.ToArray).Clone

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
        Public boundary As New FeatureLess_BoundaryFlood
        Public Sub New()
            If task.fLess Is Nothing Then task.fLess = New FeatureLess_Basics
            desc = "Cursor.ai: Build a float testData row for every pixel in task.fLess.unassigned that is 255, using the same features as trainData."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            boundary.Run(emptyMat)

            Dim samples As New List(Of Single)
            For Each rc In boundary.rcList
                RF_Features.AddPixel(samples, rc)
            Next

            testData = Mat.FromPixelData(samples.Count \ 8, 8, MatType.CV_32F, samples.ToArray).Clone
            CvtColor(task.fLess.unassigned, dst2, ColorConversionCodes.GRAY2BGR)
            labels(2) = CStr(testData.Rows) + " unassigned pixels. testData is " + CStr(testData.Cols) +
                        " floats: gray, depth, x, y."
            strOut = "testData " + CStr(testData.Rows) + " x " + CStr(testData.Cols) + " CV_32F" + vbCrLf +
                     "Each row is a pixel where task.fLess.unassigned is 255."
            SetTrueText(strOut, 3)
        End Sub
    End Class
End Namespace
