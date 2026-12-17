Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Imports OpenCvSharp.ML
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




    Public Class RF_Experiment : Inherits TaskParent
        Dim ml As New ML_RandomForest
        Public Sub New()
            ml.alwaysTrainAndPredict = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Cursor.ai: Even bricks train; odd bricks are predicted from gray, depth, and location."
        End Sub
        Private Shared Sub AddBrick(samples As List(Of Single), r As cv.Rect)
            samples.Add(CSng(Mean(task.gray(r))(0)))
            Dim depthMean As Single = 0
            If task.pcSplit IsNot Nothing AndAlso task.pcSplit.Length > 2 AndAlso
               task.pcSplit(2) IsNot Nothing AndAlso task.pcSplit(2).Empty = False AndAlso
               task.depthmask IsNot Nothing AndAlso CountNonZero(task.depthmask(r)) > 0 Then
                depthMean = CSng(Mean(task.pcSplit(2)(r), task.depthmask(r))(0))
                If Single.IsFinite(depthMean) = False OrElse depthMean < 0 Then depthMean = 0
            End If
            samples.Add(depthMean)
            samples.Add(CSng(r.X))
            samples.Add(CSng(r.Y))
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim color8u = task.color8U.dst2
            Dim trainSamples As New List(Of Single)
            Dim responseList As New List(Of Single)
            Dim testSamples As New List(Of Single)
            Dim testRects As New List(Of cv.Rect)

            For i = 0 To task.grid.rects.Count - 1
                Dim r = task.grid.rects(i)
                Dim colorClass = CSng(color8u.Get(Of Byte)(r.Y, r.X))
                If i Mod 2 = 0 Then
                    AddBrick(trainSamples, r)
                    responseList.Add(colorClass)
                Else
                    AddBrick(testSamples, r)
                    testRects.Add(r)
                End If
            Next

            If responseList.Count = 0 OrElse testRects.Count = 0 Then
                dst2 = task.color8U.dst3.Clone
                SetTrueText("Not enough grid bricks for the RandomForest example.", 3)
                Exit Sub
            End If

            ml.trainMat = Mat.FromPixelData(responseList.Count, 4, MatType.CV_32F, trainSamples.ToArray).Clone
            ml.trainResponse = Mat.FromPixelData(responseList.Count, 1, MatType.CV_32F, responseList.ToArray).Clone
            ml.testMat = Mat.FromPixelData(testRects.Count, 4, MatType.CV_32F, testSamples.ToArray).Clone
            ml.predictions = New cv.Mat
            ml.Run(emptyMat)

            dst1 = task.color8U.dst3.Clone
            labels(1) = "color8U.dst2 classes. This is the RandomForest response."

            Dim predicted = color8u.Clone
            If ml.predictions.Rows = testRects.Count Then
                For i = 0 To testRects.Count - 1
                    Dim id = CInt(Math.Round(ml.predictions.Get(Of Single)(i, 0)))
                    If id < 0 Then id = 0
                    If id > 255 Then id = 255
                    predicted(testRects(i)).SetTo(CByte(id))
                Next
            End If

            dst2 = ApplyPal(predicted, 0)
            labels(2) = "Odd bricks are the RandomForest prediction. Features are gray mean, depth mean, x, y."
            strOut = "trainData " + CStr(ml.trainMat.Rows) + " x " + CStr(ml.trainMat.Cols) + " CV_32F" + vbCrLf +
                     "response is the color8U.dst2 class for each even brick" + vbCrLf +
                     "testData " + CStr(ml.testMat.Rows) + " x " + CStr(ml.testMat.Cols) + " CV_32F"
            SetTrueText(strOut, 3)
        End Sub
    End Class




    ' OpenCvSharp calls match the published RTrees example:
    ' https://www.programmersought.com/article/793210136974/
    ' The picture is the random-forest half of OpenCV's samples/cpp/points_classifier.cpp.
    Public Class RF_Example : Inherits TaskParent
        Dim rtrees As RTrees
        Dim trainPts As New List(Of cv.Point)
        Dim trainMarks As New List(Of Integer)
        Dim trained As Boolean
        Const testStep As Integer = 5
        ReadOnly classColor() As cv.Scalar = {New cv.Scalar(0, 255, 0), New cv.Scalar(0, 0, 255)}
        Public Sub New()
            rtrees = ML.RTrees.Create()
            rtrees.MaxDepth = 4
            rtrees.MinSampleCount = 2
            rtrees.RegressionAccuracy = 0
            rtrees.UseSurrogates = False
            rtrees.MaxCategories = 16
            rtrees.Priors = New Mat
            rtrees.CalculateVarImportance = True
            rtrees.ActiveVarCount = 0
            rtrees.TermCriteria = TermCriteria.Both(100, 0.01)
            desc = "RandomForest example: two classes of (x, y) points, then paint the decision boundary."
        End Sub
        Private Sub BuildPoints()
            Dim rnd As New Random(1)
            Dim w = dst2.Width
            Dim h = dst2.Height
            trainPts.Clear()
            trainMarks.Clear()
            For i = 0 To 24
                trainPts.Add(ClampPoint(w * 0.32 + (rnd.NextDouble() - 0.5) * w * 0.28,
                                        h * 0.35 + (rnd.NextDouble() - 0.5) * h * 0.28))
                trainMarks.Add(0)
                trainPts.Add(ClampPoint(w * 0.68 + (rnd.NextDouble() - 0.5) * w * 0.28,
                                        h * 0.65 + (rnd.NextDouble() - 0.5) * h * 0.28))
                trainMarks.Add(1)
            Next
        End Sub
        Private Function ClampPoint(x As Double, y As Double) As cv.Point
            Dim px = CInt(Math.Max(0, Math.Min(dst2.Width - 1, x)))
            Dim py = CInt(Math.Max(0, Math.Min(dst2.Height - 1, y)))
            Return New cv.Point(px, py)
        End Function
        Private Sub TrainForest()
            Dim samples(trainPts.Count * 2 - 1) As Single
            Dim labels(trainPts.Count - 1) As Integer
            For i = 0 To trainPts.Count - 1
                samples(i * 2) = CSng(trainPts(i).X)
                samples(i * 2 + 1) = CSng(trainPts(i).Y)
                labels(i) = trainMarks(i)
            Next
            Dim trainMat = Mat.FromPixelData(trainPts.Count, 2, MatType.CV_32F, samples)
            Dim response = Mat.FromPixelData(trainPts.Count, 1, MatType.CV_32S, labels)
            rtrees.Train(trainMat, SampleTypes.RowSample, response)
            trained = True
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If dst2.Width = 0 OrElse dst2.Height = 0 Then Exit Sub
            If trained = False OrElse task.optionsChanged Then
                BuildPoints()
                TrainForest()
            End If

            Dim gridX As New List(Of Integer)
            Dim gridY As New List(Of Integer)
            Dim queries As New List(Of Single)
            For y = 0 To dst2.Height - 1 Step testStep
                For x = 0 To dst2.Width - 1 Step testStep
                    queries.Add(CSng(x))
                    queries.Add(CSng(y))
                    gridX.Add(x)
                    gridY.Add(y)
                Next
            Next

            Dim testMat = Mat.FromPixelData(gridX.Count, 2, MatType.CV_32F, queries.ToArray)
            Dim results As New Mat
            rtrees.Predict(testMat, results)

            dst2.SetTo(0)
            For i = 0 To gridX.Count - 1
                Dim cls = CInt(Math.Round(If(results.Type = MatType.CV_32S, CSng(results.Get(Of Integer)(i, 0)), results.Get(Of Single)(i, 0))))
                If cls < 0 OrElse cls > 1 Then Continue For
                Dim r = New cv.Rect(gridX(i), gridY(i),
                                    Math.Min(testStep, dst2.Width - gridX(i)),
                                    Math.Min(testStep, dst2.Height - gridY(i)))
                dst2(r).SetTo(classColor(cls))
            Next

            For i = 0 To trainPts.Count - 1
                Circle(dst2, trainPts(i), 5, classColor(trainMarks(i)), -1, task.lineType)
                Circle(dst2, trainPts(i), 5, cv.Scalar.White, 1, task.lineType)
            Next

            Dim xImp As Single, yImp As Single
            Dim importance = rtrees.GetVarImportance()
            If importance IsNot Nothing AndAlso importance.Empty = False Then
                If importance.Rows >= 2 Then
                    xImp = importance.Get(Of Single)(0, 0)
                    yImp = importance.Get(Of Single)(1, 0)
                ElseIf importance.Cols >= 2 Then
                    xImp = importance.Get(Of Single)(0, 0)
                    yImp = importance.Get(Of Single)(0, 1)
                End If
            End If

            labels(2) = "Green and red are the two classes. The fill is the RandomForest decision boundary."
            strOut = "Train: RTrees.Train(samples, SampleTypes.RowSample, labels)" + vbCrLf +
                     "Each sample is (x, y). Labels are CV_32S class ids." + vbCrLf +
                     "Variable importance  x=" + xImp.ToString("0.00") + "  y=" + yImp.ToString("0.00")
            SetTrueText(strOut, 3)
        End Sub
        Protected Overrides Sub Finalize()
            If rtrees IsNot Nothing Then rtrees.Dispose()
        End Sub
    End Class




    Public Class RF_DepthPredict : Inherits TaskParent
        Dim ml As New ML_RandomForest
        Dim colorizer As New DepthColorizer_VB
        Public Sub New()
            ml.alwaysTrainAndPredict = True
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Learn depth from color, x, and y, then predict depth where the camera has none."
        End Sub
        Private Shared Sub AddColorXY(samples As List(Of Single), colorMean As cv.Scalar, r As cv.Rect)
            samples.Add(CSng(colorMean(0)))
            samples.Add(CSng(colorMean(1)))
            samples.Add(CSng(colorMean(2)))
            samples.Add(CSng(r.X))
            samples.Add(CSng(r.Y))
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.pcSplit Is Nothing OrElse task.pcSplit.Length < 3 OrElse
               task.pcSplit(2) Is Nothing OrElse task.pcSplit(2).Empty Then
                SetTrueText("Depth is not available, so there is nothing to learn.", 3)
                Exit Sub
            End If

            Dim colorSrc = If(src.Channels = 3, src, task.color)
            Dim trainSamples As New List(Of Single)
            Dim responseList As New List(Of Single)
            Dim testSamples As New List(Of Single)
            Dim testRects As New List(Of cv.Rect)

            For Each r In task.grid.rects
                Dim colorMean = Mean(colorSrc(r))
                Dim missing = task.noDepthMask IsNot Nothing AndAlso CountNonZero(task.noDepthMask(r)) > 0
                If missing Then
                    AddColorXY(testSamples, colorMean, r)
                    testRects.Add(r)
                ElseIf task.depthmask IsNot Nothing AndAlso CountNonZero(task.depthmask(r)) > 0 Then
                    Dim depthMean = CSng(Mean(task.pcSplit(2)(r), task.depthmask(r))(0))
                    If Single.IsFinite(depthMean) = False OrElse depthMean <= 0 Then Continue For
                    AddColorXY(trainSamples, colorMean, r)
                    responseList.Add(depthMean)
                End If
            Next

            Dim filled = task.pcSplit(2).Clone
            If responseList.Count > 0 AndAlso testRects.Count > 0 Then
                ml.trainMat = Mat.FromPixelData(responseList.Count, 5, MatType.CV_32F, trainSamples.ToArray).Clone
                ml.trainResponse = Mat.FromPixelData(responseList.Count, 1, MatType.CV_32F, responseList.ToArray).Clone
                ml.testMat = Mat.FromPixelData(testRects.Count, 5, MatType.CV_32F, testSamples.ToArray).Clone
                ml.predictions = New cv.Mat
                ml.Run(emptyMat)

                If ml.predictions.Rows = testRects.Count Then
                    For i = 0 To testRects.Count - 1
                        Dim depth = ml.predictions.Get(Of Single)(i, 0)
                        If Single.IsFinite(depth) = False OrElse depth < 0 Then depth = 0
                        If depth > task.MaxZmeters Then depth = task.MaxZmeters
                        filled(testRects(i)).SetTo(depth, task.noDepthMask(testRects(i)))
                    Next
                End If
            End If

            colorizer.Run(filled)
            dst2 = colorizer.dst2.Clone
            colorizer.Run(task.pcSplit(2))
            dst1 = colorizer.dst2.Clone
            If task.noDepthMask IsNot Nothing Then CvtColor(task.noDepthMask, dst3, ColorConversionCodes.GRAY2BGR)

            labels(1) = "Measured depth."
            labels(2) = "Measured depth plus RandomForest depth in the holes. Features are B, G, R, x, y."
            labels(3) = "Pixels with no measured depth."
            strOut = CStr(responseList.Count) + " bricks train the forest." + vbCrLf +
                     CStr(testRects.Count) + " bricks contain pixels with no depth." + vbCrLf +
                     "Predicted depth is written only into those pixels."
            SetTrueText(strOut, 3)
        End Sub
    End Class




    Public Class RF_StableDepth : Inherits TaskParent
        Dim rtrees As RTrees
        Dim colorizer As New DepthColorizer_VB
        Dim lastSamples() As Single
        Dim lastRects As New List(Of cv.Rect)
        Dim lastDepth As cv.Mat
        Dim trained As Boolean
        Const featureCount As Integer = 7
        Public Sub New()
            rtrees = ML.RTrees.Create()
            rtrees.MaxDepth = 4
            rtrees.MinSampleCount = 2
            rtrees.RegressionAccuracy = 0
            rtrees.UseSurrogates = False
            rtrees.MaxCategories = 16
            rtrees.Priors = New Mat
            rtrees.CalculateVarImportance = False
            rtrees.ActiveVarCount = featureCount
            rtrees.TermCriteria = TermCriteria.Both(5, 0)
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Show depth only where a random forest expects it to remain. Motion regions keep the raw depth."
        End Sub
        Private Shared Sub AddBrick(samples As List(Of Single), r As cv.Rect, colorSrc As cv.Mat, depthCount As Integer)
            Dim colorMean = Mean(colorSrc(r))
            Dim depthMean = CSng(Mean(task.pcSplit(2)(r), task.depthmask(r))(0))
            samples.Add(CSng(colorMean(0)))
            samples.Add(CSng(colorMean(1)))
            samples.Add(CSng(colorMean(2)))
            samples.Add(CSng(r.X))
            samples.Add(CSng(r.Y))
            samples.Add(depthMean)
            samples.Add(CSng(depthCount) / CSng(r.Width * r.Height))
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.pcSplit Is Nothing OrElse task.pcSplit.Length < 3 OrElse
               task.pcSplit(2) Is Nothing OrElse task.pcSplit(2).Empty OrElse task.depthmask Is Nothing Then
                SetTrueText("Depth is not available.", 3)
                Exit Sub
            End If

            Dim currentDepth = task.pcSplit(2)
            Dim colorSrc = If(src.Channels = 3, src, task.color)

            If lastSamples IsNot Nothing AndAlso lastRects.Count > 0 AndAlso lastSamples.Length = lastRects.Count * featureCount Then
                Dim response(lastRects.Count - 1) As Single
                For i = 0 To lastRects.Count - 1
                    response(i) = If(CountNonZero(task.depthmask(lastRects(i))) > 0, 1.0F, 0.0F)
                Next
                Dim trainMat = Mat.FromPixelData(lastRects.Count, featureCount, MatType.CV_32F, lastSamples)
                Dim responseMat = Mat.FromPixelData(lastRects.Count, 1, MatType.CV_32F, response)
                rtrees.Train(trainMat, SampleTypes.RowSample, responseMat)
                trained = True
            End If

            Dim samples As New List(Of Single)
            Dim rects As New List(Of cv.Rect)
            For Each r In task.grid.rects
                Dim depthCount = CountNonZero(task.depthmask(r))
                If depthCount = 0 Then Continue For
                Dim depthMean = CSng(Mean(task.pcSplit(2)(r), task.depthmask(r))(0))
                If Single.IsFinite(depthMean) = False OrElse depthMean <= 0 Then Continue For
                AddBrick(samples, r, colorSrc, depthCount)
                rects.Add(r)
            Next

            Dim showMask As New cv.Mat(currentDepth.Size, MatType.CV_8U, cv.Scalar.All(0))
            Dim kept = 0
            If trained AndAlso rects.Count > 0 Then
                Dim testMat = Mat.FromPixelData(rects.Count, featureCount, MatType.CV_32F, samples.ToArray)
                Dim predictions As New cv.Mat
                rtrees.Predict(testMat, predictions)
                If predictions.Rows = rects.Count Then
                    For i = 0 To rects.Count - 1
                        If predictions.Get(Of Single)(i, 0) >= 0.5F Then
                            task.depthmask(rects(i)).CopyTo(showMask(rects(i)))
                            kept += 1
                        End If
                    Next
                End If
            Else
                task.depthmask.CopyTo(showMask)
                kept = rects.Count
            End If

            Dim stable As New cv.Mat(currentDepth.Size, MatType.CV_32F, cv.Scalar.All(0))
            currentDepth.CopyTo(stable, showMask)
            If task.motion IsNot Nothing AndAlso task.motion.motionMask IsNot Nothing Then
                currentDepth.CopyTo(stable, task.motion.motionMask)
            End If

            Dim dropout As New cv.Mat(currentDepth.Size, MatType.CV_8U, cv.Scalar.All(0))
            If lastDepth IsNot Nothing AndAlso lastDepth.Size = currentDepth.Size Then
                Dim wasDepth As New cv.Mat
                Dim nowZero As New cv.Mat
                Compare(lastDepth, 0, wasDepth, CmpTypes.GT)
                Compare(currentDepth, 0, nowZero, CmpTypes.LE)
                BitwiseAnd(wasDepth, nowZero, dropout)
            End If

            colorizer.Run(stable)
            dst2 = colorizer.dst2.Clone
            colorizer.Run(currentDepth)
            dst1 = colorizer.dst2.Clone
            dst3.SetTo(0)
            dst3.SetTo(cv.Scalar.White, dropout)

            labels(1) = "Raw depth."
            labels(2) = "Depth expected to remain. Motion regions show the raw depth."
            labels(3) = "Depth that was present and is now zero."
            strOut = CStr(kept) + " of " + CStr(rects.Count) + " bricks with depth are expected to continue." + vbCrLf +
                     CStr(CountNonZero(dropout)) + " pixels went from depth to zero and are not shown." + vbCrLf +
                     "Features are B, G, R, x, y, depth, and how much of the brick has depth."
            SetTrueText(strOut, 3)

            lastSamples = samples.ToArray
            lastRects = New List(Of cv.Rect)(rects)
            lastDepth = currentDepth.Clone
        End Sub
        Protected Overrides Sub Finalize()
            If rtrees IsNot Nothing Then rtrees.Dispose()
        End Sub
    End Class
End Namespace
