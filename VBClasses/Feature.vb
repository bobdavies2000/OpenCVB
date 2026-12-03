Imports System.Runtime.InteropServices : Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Feature_Basics : Inherits TaskParent
        Implements IDisposable
        Public options As New Options_Features
        Public ptlist As New List(Of cv.Point)
        Public lastFeatures As New List(Of cv.Point)
        Public Sub New()
            desc = "Gather features from a list of sources - GoodFeatures, Agast, Brisk..."
        End Sub
        Public Shared Function ToCvPoints(ptList As List(Of cv.Point)) As List(Of cv.Point)
            Dim pts As New List(Of cv.Point)
            For Each pt In ptList
                pts.Add(New cv.Point(CInt(pt.X), CInt(pt.Y)))
            Next
            Return pts
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = src.Clone

            If src.Channels <> 1 Then src = task.gray

            Dim ptLatest As New List(Of cv.Point2f)
            Select Case task.fOptions.FeatureMethod.Text
                Case "AGAST"
                    If cPtr = 0 Then cPtr = Agast_Open()
                    src = task.color.Clone
                    Dim dataSrc(src.Total - 1) As Vec3b
                    src.GetArray(Of Vec3b)(dataSrc)

                    Dim handleSrc = GCHandle.Alloc(dataSrc, GCHandleType.Pinned)
                    Dim imagePtr = Agast_Run(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, options.agastThreshold)
                    handleSrc.Free()

                    Dim ptMat = Mat.FromPixelData(Agast_Count(cPtr), 1, MatType.CV_32FC2, imagePtr).Clone
                    For i = 0 To ptMat.Rows - 1
                        Dim pt = ptMat.Get(Of cv.Point2f)(i, 0)
                        ptLatest.Add(pt)
                        If standaloneTest() Then Circle(dst2, pt, task.DotSize, white, -1, task.lineType)
                    Next

                    strOut = "AGAST produced " + CStr(ptLatest.Count) + " features"
                Case "AKAZE"
                    Static kaze As XFeatures2D.AKAZE = XFeatures2D.AKAZE.Create()
                    Dim kazeKeyPoints As KeyPoint() = Nothing
                    Dim kazeDescriptors As New Mat()
                    kaze.DetectAndCompute(src, Nothing, kazeKeyPoints, kazeDescriptors)
                    For i = 0 To kazeKeyPoints.Length - 1
                        ptLatest.Add(kazeKeyPoints(i).Pt)
                    Next
                Case "BrickPoint_Basics"
                    Static bPoint As New BrickPoint_Basics
                    bPoint.Run(src)
                    For Each pt In bPoint.ptList
                        ptLatest.Add(pt)
                    Next
                    strOut = bPoint.labels(2)
                Case "Feature_BRISK"
                    Static brisk As New Feature_BRISK
                    brisk.Run(src)
                    ptLatest = brisk.features
                    strOut = "BRISK produced " + CStr(ptLatest.Count) + " features"
                Case "Corner_Basics"
                    Static FAST As New Corner_Basics
                    FAST.Run(src)
                    ptLatest = FAST.features
                    strOut = "FAST produced " + CStr(ptLatest.Count) + " features"
                Case "GoodFeatures"
                    ptLatest = GoodFeaturesToTrack(src, task.fOptions.FeatureSizeSlider.Value, options.quality,
                                                      options.minDistance, New Mat,
                                                      options.blockSize, True, options.k).ToList
                    strOut = "GoodFeatures produced " + CStr(ptLatest.Count) + " features"
                Case "Corner_HarrisDetector_CPP"
                    Static harris As New Corner_HarrisDetector_CPP
                    harris.Run(src)
                    ptLatest = harris.features
                    strOut = "Harris Detector produced " + CStr(ptLatest.Count) + " features"
                Case "LineInput"
                    If task.lines Is Nothing Then
                        task.lines = New Line_Basics
                        task.lines.Run(src)
                    End If
                    For Each lp In task.lines.lpList
                        ptLatest.Add(lp.ptCenter)
                    Next
            End Select

            lastFeatures = New List(Of cv.Point)(ptlist)
            Dim ptNext As New List(Of cv.Point)
            For Each pt In ptlist
                Dim val = task.motion.motionMask.Get(Of Byte)(pt.Y, pt.X)
                If val = 0 Then ptNext.Add(pt)
            Next

            For Each pt In ptLatest
                Dim val = task.motion.motionMask.Get(Of Byte)(pt.Y, pt.X)
                If val <> 0 Then ptNext.Add(pt)
            Next

            If ptNext.Count <= 3 Then
                For Each pt In ptLatest
                    ptNext.Add(pt)
                Next
            End If

            ptlist = New List(Of cv.Point)(ptNext)

            dst3.SetTo(0)
            For Each pt In ptlist
                If lastFeatures.Contains(pt) Then
                    Circle(dst2, pt, task.DotSize + 1, white, -1, task.lineType)
                    Circle(dst2, pt, task.DotSize, black, -1, task.lineType)
                    Circle(dst3, pt, task.DotSize, white, -1, task.lineType)
                End If
            Next

            If ptlist.Count = 0 Then ptlist = New List(Of cv.Point)(ptNext)

            labels(2) = strOut
        End Sub
        Protected Overrides Sub Finalize()
            If cPtr <> 0 Then cPtr = Agast_Close(cPtr)
        End Sub
    End Class





    Public Class XR_Feature_AKaze : Inherits TaskParent
        Implements IDisposable
        Dim kazeKeyPoints As KeyPoint() = Nothing
        Dim kaze As XFeatures2D.AKAZE
        Public Sub New()
            labels(2) = "AKAZE key points"
            desc = "Find keypoints using AKAZE algorithm."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = src.Clone()
            If src.Channels() <> 1 Then src = task.gray
            If kaze Is Nothing Then kaze = XFeatures2D.AKAZE.Create()
            Dim kazeDescriptors As New Mat()
            kaze.DetectAndCompute(src, Nothing, kazeKeyPoints, kazeDescriptors)
            For i = 0 To kazeKeyPoints.Length - 1
                Circle(dst2, kazeKeyPoints(i).Pt, task.DotSize, task.highlight, -1, task.lineType)
            Next
        End Sub
        Protected Overrides Sub Finalize()
            If kaze IsNot Nothing Then kaze.Dispose()
        End Sub
    End Class





    Public Class XR_Feature_GoodFeatures : Inherits TaskParent
        Public options As New Options_Features
        Public features As New List(Of cv.Point)
        Public Sub New()
            task.fOptions.FeatureSizeSlider.Value = 50
            labels(2) = "Good features found with GoodFeaturesToTrack"
            desc = "Cursor.ai: Find good features in the image using OpenCV GoodFeaturesToTrack."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim gray = If(src.Channels() = 1, src, task.gray)
            Dim points = GoodFeaturesToTrack(gray, task.fOptions.FeatureSizeSlider.Value, options.quality,
                                         options.minDistance, New Mat,
                                         options.blockSize, False, options.k)

            features.Clear()
            dst2 = If(src.Channels() = 1, task.color.Clone, src.Clone)
            For Each pt In points
                Dim feature = New cv.Point(CInt(pt.X), CInt(pt.Y))
                features.Add(feature)
                Circle(dst2, feature, task.DotSize, task.highlight, -1, task.lineType)
            Next

            labels(2) = CStr(features.Count) + " good features found; " +
                    CStr(task.fOptions.FeatureSizeSlider.Value) + " requested."
        End Sub
    End Class





    Public Class XR_Feature_Basics : Inherits TaskParent
        Implements IDisposable
        Public options As New Options_Features
        Public features As New List(Of Point2f)
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            desc = "Gather features from a list of sources - GoodFeatures, Agast, Brisk..."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Channels <> 1 Then src = task.gray

            dst2 = task.color.Clone

            Dim ptNew As New List(Of Point2f)


            strOut = ""
            Dim ptLatest As New List(Of Point2f)
            Select Case task.fOptions.FeatureMethod.Text
                Case "GoodFeatures"
                    ptLatest = GoodFeaturesToTrack(src, task.fOptions.FrameHistoryCount.Value, options.quality,
                                                      options.minDistance, New Mat,
                                                      options.blockSize, True, options.k).ToList
                    strOut = "GoodFeatures produced " + CStr(ptLatest.Count) + " features"
                Case "AGAST"
                    If cPtr = 0 Then cPtr = Agast_Open()
                    src = task.color.Clone
                    Dim dataSrc(src.Total - 1) As Vec3b
                    src.GetArray(Of Vec3b)(dataSrc)

                    Dim handleSrc = GCHandle.Alloc(dataSrc, GCHandleType.Pinned)
                    Dim imagePtr = Agast_Run(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, options.agastThreshold)
                    handleSrc.Free()

                    Dim ptMat = Mat.FromPixelData(Agast_Count(cPtr), 1, MatType.CV_32FC2, imagePtr).Clone
                    For i = 0 To ptMat.Rows - 1
                        Dim pt = ptMat.Get(Of Point2f)(i, 0)
                        ptLatest.Add(pt)
                        If standaloneTest() Then Circle(dst2, pt, task.DotSize, white, -1, task.lineType)
                    Next

                    strOut = "GoodFeatures produced " + CStr(ptLatest.Count) + " features"
                Case "BRISK"
                    Static brisk As New Feature_BRISK
                    brisk.Run(src)
                    ptLatest = brisk.features
                    strOut = "GoodFeatures produced " + CStr(ptLatest.Count) + " features"
                Case "Harris"
                    Static harris As New Corner_HarrisDetector_CPP
                    harris.Run(src)
                    ptLatest = harris.features
                    strOut = "Harris Detector produced " + CStr(ptLatest.Count) + " features"
                Case "FAST"
                    Static FAST As New Corner_Basics
                    FAST.Run(src)
                    ptLatest = FAST.features
                    strOut = "FAST produced " + CStr(ptLatest.Count) + " features"
                Case "LineInput"
                    For Each lp In task.lines.lpList
                        ptLatest.Add(lp.ptCenter)
                    Next
                Case "BrickPoint"
                    Static bPoint As New BrickPoint_Basics
                    bPoint.Run(src)
                    For Each pt In bPoint.ptList
                        ptLatest.Add(pt)
                    Next
                    strOut = bPoint.labels(2)
            End Select

            If task.optionsChanged Or ptNew.Count = 0 Then
                For Each pt In ptLatest
                    ptNew.Add(pt)
                Next
            Else
                For Each pt In ptLatest
                    Dim val = task.motion.motionMask.Get(Of Byte)(pt.Y, pt.X)
                    If val = 255 Then ptNew.Add(pt)
                Next
            End If

            Dim sortByGrid As New SortedList(Of Single, Point2f)(New compareAllowIdenticalSingle)
            For Each pt In ptNew
                Dim index = task.gridMap.Get(Of Integer)(pt.Y, pt.X)
                sortByGrid.Add(index, pt)
            Next

            features = New List(Of Point2f)(sortByGrid.Values)

            For Each pt In features
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            labels(2) = strOut
        End Sub
        Protected Overrides Sub Finalize()
            If cPtr <> 0 Then cPtr = Agast_Close(cPtr)
        End Sub
    End Class






    Public Class Feature_Bricks : Inherits TaskParent
        Public ptList As New List(Of cv.Point)
        Public feature2f As New List(Of Point2f)
        Dim bPoint As New XR_BrickPoint_MaxSobel
        Public Sub New()
            desc = "Gather features from the sobel grid square points and preserve those representing lines."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim lastFeatures As New List(Of cv.Point)(bPoint.ptList)
            bPoint.Run(src)

            dst2 = src.Clone
            feature2f.Clear()
            For Each pt In bPoint.ptList
                Dim index = lastFeatures.IndexOf(pt)
                If index >= 0 Then feature2f.Add(New Point2f(pt.X, pt.Y))
            Next

            ptList.Clear()
            For Each pt In feature2f
                ptList.Add(New cv.Point(CInt(pt.X), CInt(pt.Y)))
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            strOut = CStr(ptList.Count) + " features found ('BrickPoints' method). " +
                         CStr(bPoint.ptList.Count - feature2f.Count) + " dropped."
            labels(2) = strOut
        End Sub
    End Class




    Public Class Feature_Delaunay : Inherits TaskParent
        Public delaunay As New Delaunay_Contours
        Public feat As New Feature_Basics
        Dim options As New Options_Features
        Public Sub New()
            OptionParent.FindSlider("Min Distance").Value = 10
            desc = "Divide the image into contours with Delaunay using features"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            feat.Run(src)
            labels(2) = feat.labels(2)

            dst2 = src
            For Each pt In feat.ptlist
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            delaunay.ptList.Clear()
            For Each pt In feat.ptlist
                delaunay.ptList.Add(New cv.Point2f(pt.X, pt.Y))
            Next
            delaunay.Run(src)
            dst3 = delaunay.dst2
            For Each pt In delaunay.ptList
                Circle(dst3, pt, task.DotSize, white, -1, task.lineType)
            Next
            labels(3) = "There were " + CStr(feat.ptlist.Count) + " Delaunay contours"
        End Sub
    End Class







    ' https://docs.opencv.org/3.4/d7/d8b/tutorial_py_lucas_kanade.html
    Public Class XR_Feature_NoMotionTest : Inherits TaskParent
        Public options As New Options_Features
        Dim feat As New Feature_Basics
        Public Sub New()
            desc = "Find good features to track in a BGR image without using correlation coefficients which produce more consistent sharedResults.images.."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            dst2 = src.Clone

            feat.Run(src)

            For Each pt In feat.ptlist
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            labels(2) = feat.labels(2)
        End Sub
    End Class








    Public Class XR_Feature_TraceDelaunay : Inherits TaskParent
        Dim features As New Feature_Delaunay
        Public goodList As New List(Of List(Of Point2f)) ' stable points only
        Public Sub New()
            labels = {"Stable points highlighted", "", "", "Delaunay map of regions defined by the feature points"}
            desc = "Trace the GoodFeatures points using only Delaunay - no KNN or RedCloud or Matching."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            features.Run(src)
            dst3 = features.dst3

            If task.optionsChanged Then goodList.Clear()

            Dim ptList As New List(Of Point2f)
            For Each pt In features.feat.ptlist
                ptList.Add(pt)
            Next
            goodList.Add(ptList)

            If goodList.Count >= task.fOptions.FrameHistoryCount.Value Then goodList.RemoveAt(0)

            dst2.SetTo(0)
            For Each ptList In goodList
                For Each pt In ptList
                    Circle(task.color, pt, task.DotSize, task.highlight, -1, task.lineType)
                    Dim c = dst3.Get(Of Vec3b)(pt.Y, pt.X)
                    Circle(dst2, pt, task.DotSize + 1, c, -1, task.lineType)
                Next
            Next
            labels(2) = CStr(ptList.Count) + " features were identified in the image."
        End Sub
    End Class






    Public Class XR_Feature_ShiTomasi : Inherits TaskParent
        Dim harris As New Corner_HarrisDetector_CPP
        Dim shiTomasi As New Corner_ShiTomasi_CPP
        Dim options As New Options_ShiTomasi
        Public Sub New()
            OptionParent.FindSlider("Corner normalize threshold").Value = 15
            labels = {"", "", "Features in the left camera image", "Features in the right camera image"}
            desc = "Identify feature points in the left And right views"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If options.useShiTomasi Then
                dst2 = task.leftView
                dst3 = task.rightView
                shiTomasi.Run(task.leftView)
                Dim _cvtInline As New Mat
                CvtColor(shiTomasi.dst3, _cvtInline, ColorConversionCodes.BGR2GRAY)
                dst2.SetTo(Scalar.White, _cvtInline)

                shiTomasi.Run(task.rightView)
                CvtColor(shiTomasi.dst3, _cvtInline, ColorConversionCodes.BGR2GRAY)
                dst3.SetTo(task.highlight, _cvtInline)
            Else
                harris.Run(task.leftView)
                dst2 = harris.dst2.Clone
                harris.Run(task.rightView)
                dst3 = harris.dst2
            End If
        End Sub
    End Class






    Public Class XR_Feature_Generations : Inherits TaskParent
        Dim features As New List(Of cv.Point)
        Dim gens As New List(Of Integer)
        Dim feat As New Feature_Basics
        Public Sub New()
            desc = "Find feature age maximum and average."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            feat.Run(task.gray)

            Dim newfeatures As New SortedList(Of Integer, cv.Point)(New compareAllowIdenticalIntegerInverted)
            For Each pt In feat.ptlist
                Dim index = features.IndexOf(pt)
                If index >= 0 Then newfeatures.Add(gens(index) + 1, pt) Else newfeatures.Add(1, pt)
            Next

            If heartbeatX() Then
                features.Clear()
                gens.Clear()
            End If

            features = New List(Of cv.Point)(newfeatures.Values)
            gens = New List(Of Integer)(newfeatures.Keys)

            dst2 = src
            For i = 0 To features.Count - 1
                If gens(i) = 1 Then Exit For
                Dim pt = features(i)
                Circle(dst2, pt, task.DotSize, white, -1, task.lineType)
            Next

            If heartbeatX() And gens.Count > 0 Then
                labels(2) = CStr(features.Count) + " features found with max/average " + CStr(gens(0)) + "/" + gens.Average.ToString(fmt0) + " generations"
            End If
        End Sub
    End Class




    ' https://docs.opencv.org/3.4/d7/d8b/tutorial_py_lucas_kanade.html
    Public Class XR_Feature_History : Inherits TaskParent
        Public features As New List(Of cv.Point)
        Dim featureHistory As New List(Of List(Of cv.Point))
        Dim gens As New List(Of Integer)
        Dim feat As New Feature_Basics
        Public Sub New()
            desc = "Find good features across multiple frames."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            feat.Run(task.gray)

            dst2 = src.Clone

            featureHistory.Add(New List(Of cv.Point)(feat.ptlist))

            Dim newFeatures As New List(Of cv.Point)
            gens.Clear()
            For Each cList In featureHistory
                For Each pt In cList
                    Dim index = newFeatures.IndexOf(pt)
                    If index >= 0 Then
                        gens(index) += 1
                    Else
                        newFeatures.Add(pt)
                        gens.Add(1)
                    End If
                Next
            Next

            Dim threshold = If(task.fOptions.FrameHistoryCount.Value = 1, 0, 1)
            features.Clear()
            Dim whiteCount As Integer
            For i = 0 To newFeatures.Count - 1
                If gens(i) > threshold Then
                    Dim pt = newFeatures(i)
                    features.Add(pt)
                    If gens(i) < task.fOptions.FrameHistoryCount.Value Then
                        Circle(dst2, pt, task.DotSize + 2, Scalar.Red, -1, task.lineType)
                    Else
                        whiteCount += 1
                        Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
                    End If
                End If
            Next

            If featureHistory.Count > task.fOptions.FrameHistoryCount.Value Then featureHistory.RemoveAt(0)
            If heartbeatX() Then
                labels(2) = CStr(features.Count) + "/" + CStr(whiteCount) + " present/present on every frame" +
                            " red is a recent addition, yellow is present on previous " +
                            CStr(task.fOptions.FrameHistoryCount.Value) + " frames"
            End If
        End Sub
    End Class






    Public Class XR_Feature_RedC : Inherits TaskParent
        Dim feat As New Feature_Basics
        Public Sub New()
            If task.redColor Is Nothing Then task.redColor = New RedColor_Basics
            desc = "Show the feature points in the RedC output."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            feat.Run(src)

            dst2 = task.redColor.dst2
            labels(2) = task.redColor.labels(2)

            For Each pt In feat.ptlist
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next
        End Sub
    End Class






    Public Class XR_Feature_WithDepth : Inherits TaskParent
        Dim bricks As New Brick_Basics
        Dim feat As New Feature_Basics
        Public Sub New()
            desc = "Show the feature points that have depth."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)
            feat.Run(task.gray)

            dst2 = src
            Dim depthCount As Integer
            For Each pt In feat.ptlist
                Dim index = task.gridMap.Get(Of Integer)(pt.Y, pt.X)
                If bricks.brickList(index).depth > 0 Then
                    Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
                    depthCount += 1
                End If
            Next
            labels(2) = CStr(depthCount) + " features had depth or " + (depthCount / feat.ptlist.Count).ToString("0%")
        End Sub
    End Class







    Public Class XR_Feature_SteadyCam1 : Inherits TaskParent
        Public options As New Options_Features
        Dim feat As New Feature_Basics
        Public Sub New()
            OptionParent.FindSlider("Threshold Percent for Resync").Value = 50
            desc = "Track features using correlation without the motion mask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            feat.Run(task.gray)

            Static features As New List(Of cv.Point)(feat.ptlist)
            Static lastSrc As Mat = src.Clone

            Dim resync = features.Count / feat.ptlist.Count < options.resyncThreshold
            If heartbeatX() Or resync Then
                features = New List(Of cv.Point)(feat.ptlist)
            End If

            Dim ptList = New List(Of cv.Point)(features)
            Dim correlationMat As New Mat
            Dim mode = TemplateMatchModes.CCoeffNormed
            features.Clear()
            For Each pt In ptList
                Dim index As Integer = task.gridMap.Get(Of Integer)(pt.Y, pt.X)
                Dim r = task.gridRects(index)
                MatchTemplate(src(r), lastSrc(r), correlationMat, mode)
                If correlationMat.Get(Of Single)(0, 0) >= task.fCorrThreshold Then
                    features.Add(pt)
                End If
            Next

            dst2 = src
            For Each pt In features
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            lastSrc = src.Clone
            labels(2) = CStr(features.Count) + " features were validated by the correlation coefficient"
        End Sub
    End Class






    Public Class XR_Feature_Agast : Inherits TaskParent
        Implements IDisposable
        Dim agastFD As XFeatures2D.AgastFeatureDetector
        Dim stablePoints As New List(Of Point2f)
        Dim options As New Options_Agast
        Public Sub New()
            desc = "Use the Agast Feature Detector in the OpenCV Contrib."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If task.optionsChanged Then
                If agastFD IsNot Nothing Then agastFD.Dispose()
                agastFD = XFeatures2D.AgastFeatureDetector.Create(options.agastThreshold, options.useNonMaxSuppression,
                                                         XFeatures2D.AgastFeatureDetector.DetectorType.OAST_9_16)
            End If

            Dim keypoints As KeyPoint() = agastFD.Detect(src)

            Dim currPoints As New List(Of Point2f)
            For Each kpt As KeyPoint In keypoints
                currPoints.Add(kpt.Pt)
            Next

            Dim newList As New List(Of Point2f)
            For Each pt In stablePoints
                Dim val = task.motion.motionMask.Get(Of Byte)(pt.Y, pt.X)
                If val = 0 Then newList.Add(pt)
            Next

            For Each pt In currPoints
                Dim val = task.motion.motionMask.Get(Of Byte)(pt.Y, pt.X)
                If val <> 0 Then newList.Add(pt)
            Next

            stablePoints = New List(Of Point2f)(newList)
            dst2 = src
            For Each pt In stablePoints
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next
            labels(2) = $"Found {keypoints.Length} features with agast"
        End Sub
        Protected Overrides Sub Finalize()
            If agastFD IsNot Nothing Then agastFD.Dispose()
        End Sub
    End Class






    Public Class XR_Feature_BrickLine : Inherits TaskParent
        Public features As New List(Of cv.Point)
        Dim feat As New Feature_Bricks
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            task.gOptions.LineWidth.Value = 3
            desc = "Find the lines implied in the grid square points."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim sortByGrid As New SortedList(Of Integer, cv.Point)(New compareAllowIdenticalInteger)
            For Each pt In feat.ptList
                Dim lineIndex = task.lines.dst1.Get(Of Byte)(pt.Y, pt.X)
                If lineIndex = 0 Then Continue For
                Dim gridindex = task.gridMap.Get(Of Integer)(pt.Y, pt.X)
                sortByGrid.Add(gridindex, pt)
            Next

            Dim brickLines(task.lines.lpList.Count - 1) As List(Of cv.Point)
            dst3.SetTo(0)
            features.Clear()
            For Each pt In sortByGrid.Values
                Dim lineIndex = task.lines.dst1.Get(Of Byte)(pt.Y, pt.X) - 1
                If brickLines(lineIndex) Is Nothing Then
                    brickLines(lineIndex) = New List(Of cv.Point)({pt})
                Else
                    brickLines(lineIndex).Add(pt)
                End If

                features.Add(pt)
            Next

            dst2 = src.Clone
            For i = 0 To brickLines.Length - 1
                If brickLines(i) Is Nothing Then Continue For
                If brickLines.Length = 1 Then Continue For
                Dim pt = brickLines(i)(0)
                If pt = brickLines(i).Last Then Continue For
                Dim color = vecToScalar(task.lines.dst2.Get(Of Vec3b)(pt.Y, pt.X))
                Circle(dst3, pt, task.DotSize, color, -1, task.lineType)
                Line(dst2, pt, brickLines(i).Last, color, task.lineWidth, task.lineType)
                Line(dst3, pt, brickLines(i).Last, color, task.lineWidth, task.lineType)
            Next
        End Sub
    End Class






    ' https://docs.opencv.org/3.4/d7/d8b/tutorial_py_lucas_kanade.html
    Public Class Feature_KNN : Inherits TaskParent
        Dim knn As New KNN_Basics
        Public feat As New Feature_Basics
        Public Sub New()
            dst3 = New Mat(dst3.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Find good features to track in the image but use the same cv.Point if closer than a threshold"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            feat.Run(task.gray)

            knn.ptListQuery = New List(Of cv.Point)(feat.ptlist)
            If knn.ptListTrain.Count = 0 Or task.gOptions.DebugCheckBox.Checked Then
                knn.ptListTrain = New List(Of cv.Point)(knn.ptListQuery)
                task.gOptions.DebugCheckBox.Checked = False
            End If

            knn.Run(src)

            For i = 0 To knn.queries.Count - 1
                Dim trainIndex = knn.result(i, 0) ' index of the matched train input
                Dim pt = knn.ptListTrain(trainIndex)
                Dim qPt = feat.ptlist(i)
                If pt.DistanceTo(qPt) > 2 Then knn.ptListTrain(trainIndex) = feat.ptlist(i)
            Next

            src.CopyTo(dst2)
            dst3.SetTo(0)
            For Each pt In feat.ptlist
                Circle(dst2, pt, task.DotSize + 2, white, -1, task.lineType)
                Circle(dst3, pt, task.DotSize + 2, white, -1, task.lineType)
            Next

            labels(2) = feat.labels(2)
            labels(3) = feat.labels(2)
        End Sub
    End Class





    Public Class XR_Feature_LeftRight : Inherits TaskParent
        Dim pyrLeft As New Feature_Basics
        Dim pyrRight As New Feature_Basics
        Public ptList As New List(Of cv.Point)
        Public lastFeatures As New List(Of cv.Point)
        Public Sub New()
            desc = "Find features in both the left and right images."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pyrLeft.Run(task.leftView)
            pyrRight.Run(task.rightView)

            Dim ptLeft As New List(Of cv.Point)
            CvtColor(task.leftView, dst2, ColorConversionCodes.GRAY2BGR)
            Dim rightMatches As New List(Of cv.Point)
            For i = 0 To pyrLeft.ptlist.Count - 1
                Dim pt = pyrLeft.ptlist(i)
                Dim depth = task.pcSplit(2).Get(Of Single)(pt.Y, pt.X)
                If depth > 0 Then
                    ptLeft.Add(New cv.Point(pt.X, pt.Y))
                    Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
                    Dim ptRight = pt
                    ptRight.X -= task.calibData.baseline * task.calibData.leftIntrinsics.fx / depth
                    rightMatches.Add(ptRight)
                End If
            Next

            CvtColor(task.rightView, dst3, ColorConversionCodes.GRAY2BGR)
            lastFeatures = New List(Of cv.Point)(ptList)
            Dim newFeatures As New List(Of cv.Point)
            For Each pt In pyrRight.ptlist
                Dim index = rightMatches.IndexOf(pt)
                If index >= 0 Then
                    newFeatures.Add(ptLeft(index))
                    Circle(dst2, ptLeft(index), task.DotSize + 2, task.highlight, -1, task.lineType)
                    Circle(dst3, pt, task.DotSize + 2, task.highlight, -1, task.lineType)
                End If
            Next

            If lastFeatures.Count > 0 Then
                ptList.Clear()
                For Each pt In newFeatures
                    If lastFeatures.Contains(pt) = False Then ptList.Add(pt)
                Next
            Else
                ptList = New List(Of cv.Point)(newFeatures)
                lastFeatures = New List(Of cv.Point)(ptList)
            End If

            If task.quarterBeat Then
                labels(2) = CStr(ptLeft.Count) + " features found in the left image."
                labels(3) = CStr(ptList.Count) + " were confirmed present for 2 frames in both the left and right images."
            End If
        End Sub
    End Class






    Public Class XR_Feature_LeftRightCorrelation : Inherits TaskParent
        Dim feat As New Feature_Basics
        Public features As New List(Of cv.Point)
        Public lastFeatures As New List(Of cv.Point)
        Dim match As New Match_Basics
        Public Sub New()
            task.fOptions.MatchCorrSlider.Value = 75
            desc = "Find features in the left image and verify them with correlation."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim maxCorr = task.fOptions.MatchCorrSlider.Value / 100
            feat.Run(task.leftView)

            lastFeatures = New List(Of cv.Point)(features)
            features.Clear()
            dst2 = task.color.Clone
            dst3 = task.color.Clone
            Dim countNoDepth As Integer, countNoCorr As Integer
            For Each pt In feat.ptlist
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
                Dim depth = task.pcSplit(2).Get(Of Single)(pt.Y, pt.X)
                If depth > 0 Then
                    Dim rect = task.gridRects(task.gridMap.Get(Of Integer)(pt.Y, pt.X))
                    match.template = task.leftView(rect)
                    rect.X -= task.calibData.baseline * task.calibData.leftIntrinsics.fx / depth
                    rect = ValidateRect(rect)
                    match.Run(task.rightView(rect))
                    If match.correlation > maxCorr Then
                        features.Add(New cv.Point(pt.X, pt.Y))
                        Circle(dst2, pt, task.DotSize + 2, task.highlight, -1, task.lineType)
                        Circle(dst3, pt, task.DotSize + 1, task.highlight, -1, task.lineType)
                    Else
                        countNoCorr += 1
                    End If
                Else
                    countNoDepth += 1
                End If
            Next

            If task.quarterBeat Then
                labels(2) = CStr(features.Count) + " of " + CStr(feat.ptlist.Count) +
                        " features had depth and high correlation to the right image."
                labels(3) = CStr(countNoDepth) + " features had no depth and " +
                        CStr(countNoCorr) + " missed the correlation threshold of " + maxCorr.ToString(fmt2)
            End If
        End Sub
    End Class






    Public Class XR_Feature_Matching : Inherits TaskParent
        Public features As New List(Of cv.Point)
        Public motionPoints As New List(Of cv.Point)
        Dim match As New Match_Basics
        Dim feat As New Feature_Basics
        Public Sub New()
            task.fOptions.FeatureSizeSlider.Value = 150
            desc = "Use correlation coefficient to keep features from frame to frame."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static fpLastSrc = src.Clone

            Dim matched As New List(Of cv.Point)
            motionPoints.Clear()
            For Each pt In features
                Dim val = task.motion.motionMask.Get(Of Byte)(pt.Y, pt.X)
                If val = 0 Then
                    Dim index As Integer = task.gridMap.Get(Of Integer)(pt.Y, pt.X)
                    Dim r = task.gridRects(index)
                    match.template = fpLastSrc(r)
                    match.Run(src(r))
                    If match.correlation > task.fCorrThreshold Then matched.Add(pt)
                Else
                    motionPoints.Add(pt)
                End If
            Next

            labels(2) = "There were " + CStr(features.Count) + " features identified and " + CStr(matched.Count) +
                    " were matched to the previous frame"

            If matched.Count < task.fOptions.FeatureSizeSlider.Value / 2 Then
                feat.Run(src)
                features = feat.ptlist
            Else
                features = New List(Of cv.Point)(matched)
            End If

            dst2 = src.Clone
            For Each pt In features
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            fpLastSrc = src.Clone
        End Sub
    End Class




    Public Class Feature_BRISK : Inherits TaskParent
        Implements IDisposable
        Dim brisk As XFeatures2D.BRISK
        Public features As New List(Of Point2f)
        Dim options As New Options_Features
        Public Sub New()
            brisk = XFeatures2D.BRISK.Create()
            desc = "Detect features with BRISK"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            src.CopyTo(dst2)

            Dim keyPoints = brisk.Detect(src)

            features.Clear()
            For Each pt In keyPoints
                If pt.Size > options.minDistance Then
                    features.Add(New Point2f(pt.Pt.X, pt.Pt.Y))
                    Circle(dst2, pt.Pt, task.DotSize + 1, task.highlight, -1, task.lineType)
                End If
            Next
            labels(2) = CStr(features.Count) + " features found with BRISK"
        End Sub
        Protected Overrides Sub Finalize()
            brisk.Dispose()
        End Sub
    End Class





    Public Class Feature_CheckAll : Inherits TaskParent
        Dim featAgast As New Feature_Basics
        Dim featAkaze As New Feature_Basics
        Public ptList As New List(Of cv.Point)
        Public Sub New()
            desc = "Cursor.ai: Run Feature_Basics with AGAST and AKAZE and keep points found in both."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim saveMethod = task.fOptions.FeatureMethod.SelectedItem
            Dim saveChanged = task.optionsChanged

            task.fOptions.FeatureMethod.SelectedItem = "AGAST"
            featAgast.Run(src)
            Dim agastPts = Feature_Basics.ToCvPoints(featAgast.ptlist)

            task.fOptions.FeatureMethod.SelectedItem = "AKAZE"
            featAkaze.Run(src)
            Dim akazePts = Feature_Basics.ToCvPoints(featAkaze.ptlist)

            If saveMethod IsNot Nothing Then task.fOptions.FeatureMethod.SelectedItem = saveMethod
            task.optionsChanged = saveChanged

            Dim akazeSet As New HashSet(Of cv.Point)(akazePts)

            ptList.Clear()
            For Each pt In agastPts
                If akazeSet.Contains(pt) Then
                    If ptList.Contains(pt) = False Then ptList.Add(pt)
                End If
            Next

            dst2 = If(src.Channels() = 1, task.color.Clone, src.Clone)
            For Each pt In ptList
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            labels(2) = CStr(ptList.Count) + " points found in both AGAST and AKAZE"
            labels(3) = "AGAST " + CStr(agastPts.Count) + ", AKAZE " + CStr(akazePts.Count)
        End Sub
    End Class





    Public Class Feature_LeftRight : Inherits TaskParent
        Dim featLeft As New Feature_Basics
        Dim featRight As New Feature_Basics
        Public ptList As New List(Of cv.Point)
        Public lastFeatures As New List(Of cv.Point)
        Public Sub New()
            task.gOptions.showMyDst0.Checked = True
            task.gOptions.showMyDst1.Checked = True
            labels(0) = "Left view - highlights are the best points in the left view."
            labels(1) = "Right view - highlights are the best points in the right view."
            desc = "Cursor.ai: Find Feature_Basics points in the left image and match each to the nearest feature in the right image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            featLeft.Run(task.leftView)
            featRight.Run(task.rightView)
            If featLeft.ptlist.Count = 0 Or featRight.ptlist.Count = 0 Then Exit Sub

            If task.leftView.Channels() = 1 Then
                CvtColor(task.leftView, dst2, ColorConversionCodes.GRAY2BGR)
            Else
                dst2 = task.leftView.Clone
            End If
            For Each pt In featLeft.ptlist
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            ptList.Clear()
            lastFeatures.Clear()
            Dim leftKp(featLeft.ptlist.Count - 1) As KeyPoint
            Dim rightKp(featRight.ptlist.Count - 1) As KeyPoint
            For i = 0 To featLeft.ptlist.Count - 1
                Dim pt = featLeft.ptlist(i)
                leftKp(i) = New KeyPoint(pt.X, pt.Y, 1)
            Next
            For i = 0 To featRight.ptlist.Count - 1
                Dim pt = featRight.ptlist(i)
                rightKp(i) = New KeyPoint(pt.X, pt.Y, 1)
            Next

            Dim maxDx = CSng(task.leftView.Width) * 0.2F
            Dim filtered As New List(Of DMatch)
            For i = 0 To featLeft.ptlist.Count - 1
                Dim pLeft = featLeft.ptlist(i)
                Dim bestJ = -1
                Dim bestDist As Single = Single.MaxValue
                For j = 0 To featRight.ptlist.Count - 1
                    Dim pRight = featRight.ptlist(j)
                    If Math.Abs(pLeft.Y - pRight.Y) > 2 Then Continue For
                    If Math.Abs(pLeft.X - pRight.X) > maxDx Then Continue For
                    If pLeft.X < pRight.X Then Continue For ' left cannot be to the right.
                    Dim dist = CSng(pLeft.DistanceTo(pRight))
                    If dist < bestDist Then
                        bestDist = dist
                        bestJ = j
                    End If
                Next
                If bestJ >= 0 Then filtered.Add(New DMatch(i, bestJ, bestDist))
            Next

            If task.rightView.Channels() = 1 Then
                CvtColor(task.leftView, dst3, ColorConversionCodes.GRAY2BGR)
                CvtColor(task.rightView, dst1, ColorConversionCodes.GRAY2BGR)
            Else
                dst3 = task.leftView.Clone
            End If
            FeatureMatch_Basics.DisplayMatches(dst3, filtered, leftKp, rightKp, ptList, lastFeatures)

            labels(2) = CStr(featLeft.ptlist.Count) + " Feature_Basics points in the left image"
            labels(3) = CStr(filtered.Count) + " matching points.  Red dots are from the right image.  Yellow points are from left image. "

            For Each pt In ptList
                Circle(dst1, pt, task.DotSize + 1, task.highlight, -1)
            Next

            dst0 = task.color.Clone
            For Each pt In lastFeatures
                Circle(dst0, pt, task.DotSize, task.highlight, -1)
            Next
        End Sub
    End Class





    Public Class Feature_LeftRightAKaze : Inherits TaskParent
        Implements IDisposable
        Dim akaze As XFeatures2D.AKAZE
        Dim matcher As BFMatcher
        Public features As New List(Of cv.Point)
        Public lastFeatures As New List(Of cv.Point)
        Public Sub New()
            task.gOptions.showMyDst0.Checked = True
            task.gOptions.showMyDst1.Checked = True
            akaze = XFeatures2D.AKAZE.Create()
            matcher = New BFMatcher(NormTypes.Hamming, crossCheck:=False)
            labels(0) = "Left view - highlights are the best points in the left view."
            labels(1) = "Right view - highlights are the best points in the right view."
            desc = "Cursor.ai: Find AKAZE features in the left image and match each to the nearest feature in the right image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim leftKp As KeyPoint() = Nothing
            Dim rightKp As KeyPoint() = Nothing
            Dim leftDesc As New Mat()
            Dim rightDesc As New Mat()
            akaze.DetectAndCompute(task.leftView, Nothing, leftKp, leftDesc)
            akaze.DetectAndCompute(task.rightView, Nothing, rightKp, rightDesc)

            If task.leftView.Channels() = 1 Then
                CvtColor(task.leftView, dst2, ColorConversionCodes.GRAY2BGR)
            Else
                dst2 = task.leftView.Clone
            End If
            If leftKp IsNot Nothing Then
                For Each kp In leftKp
                    Circle(dst2, kp.Pt, task.DotSize, task.highlight, -1, task.lineType)
                Next
            End If

            features.Clear()
            lastFeatures.Clear()
            If Not leftDesc.Empty() AndAlso Not rightDesc.Empty() AndAlso
               leftKp IsNot Nothing AndAlso leftKp.Length > 0 AndAlso
               rightKp IsNot Nothing AndAlso rightKp.Length > 0 Then

                Dim knn = matcher.KnnMatch(leftDesc, rightDesc, k:=2)
                Dim matches = FeatureMatch_Basics.getMatches(knn)
                Dim filtered As New List(Of DMatch)
                For Each m In matches
                    Dim pLeft = leftKp(m.QueryIdx).Pt
                    Dim pRight = rightKp(m.TrainIdx).Pt
                    If Math.Abs(pLeft.Y - pRight.Y) <= 2 Then filtered.Add(m)
                Next

                If task.rightView.Channels() = 1 Then
                    CvtColor(task.leftView, dst3, ColorConversionCodes.GRAY2BGR)
                    CvtColor(task.rightView, dst1, ColorConversionCodes.GRAY2BGR)
                Else
                    dst3 = task.leftView.Clone
                End If
                FeatureMatch_Basics.DisplayMatches(dst3, filtered, leftKp, rightKp, features, lastFeatures)

                labels(2) = CStr(leftKp.Length) + " AKAZE features in the left image"
                labels(3) = CStr(filtered.Count) + " matching points in the right image are RED.  Yellow points are from left image. "

                For Each pt In features
                    Circle(dst1, pt, task.DotSize, task.highlight, -1)
                Next

                dst0 = task.color.Clone
                For Each pt In lastFeatures
                    Circle(dst0, pt, task.DotSize, task.highlight, -1)
                Next
            End If

            leftDesc.Dispose()
            rightDesc.Dispose()
        End Sub
        Protected Overrides Sub Finalize()
            If akaze IsNot Nothing Then akaze.Dispose()
            If matcher IsNot Nothing Then matcher.Dispose()
        End Sub
    End Class




    Public Class Feature_WarpAlign : Inherits TaskParent
        Dim tracker As New FeatureMatch_Tracker
        Dim heartImage As Mat
        Public Sub New()
            desc = "Cursor.ai: Use FeatureMatch_Tracker travel to WarpAffine the current image onto the heartbeat image; unmapped edges are black."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim color = If(src.Channels() = 1, task.color.Clone, src.Clone)

            If task.heartBeatLT OrElse heartImage Is Nothing OrElse task.optionsChanged Then
                heartImage = color.Clone
                tracker.ptLists.Clear()
            End If

            tracker.Run(src)
            dst2 = heartImage.Clone

            Dim srcPts As New List(Of Point2f)
            Dim dstPts As New List(Of Point2f)
            For Each track In tracker.ptLists
                If track.Count < 2 Then Continue For
                Dim p0 = track(0)
                Dim p1 = track.Last
                srcPts.Add(New Point2f(p1.X, p1.Y)) ' current
                dstPts.Add(New Point2f(p0.X, p0.Y)) ' heartbeat / track origin
                Line(dst2, p0, p1, task.highlight, task.lineWidth, task.lineType)
                Circle(dst2, p0, task.DotSize, task.highlight, -1, task.lineType)
                Circle(dst2, p1, task.DotSize + 1, Scalar.Red, -1, task.lineType)
            Next

            If srcPts.Count < 3 Then
                dst3 = color.Clone
                labels(2) = "Heartbeat image — need at least 3 tracks to warp"
                labels(3) = CStr(srcPts.Count) + " track(s) available"
                Exit Sub
            End If

            Dim fromMat = Mat.FromPixelData(srcPts.Count, 1, MatType.CV_32FC2, srcPts.ToArray())
            Dim toMat = Mat.FromPixelData(dstPts.Count, 1, MatType.CV_32FC2, dstPts.ToArray())
            Dim inliers As New Mat
            Dim affine = EstimateAffinePartial2D(fromMat, toMat, inliers)

            If affine Is Nothing OrElse affine.Empty() Then
                dst3 = color.Clone
                labels(3) = "Affine estimate failed"
                Exit Sub
            End If

            WarpAffine(color, dst1, affine, color.Size(), InterpolationFlags.Linear, BorderTypes.Constant, Scalar.All(0))

            Dim dx = affine.Get(Of Double)(0, 2)
            Dim dy = affine.Get(Of Double)(1, 2)
            Dim da = Math.Atan2(affine.Get(Of Double)(1, 0), affine.Get(Of Double)(0, 0)) * 180 / Math.PI
            Dim inlierCount = If(inliers.Empty(), 0, CountNonZero(inliers))

            If Math.Abs(dx) > 0.1 Or Math.Abs(dy) > 0.1 Or Math.Abs(da) > 0.1 Then dst1.CopyTo(dst3)

            labels(2) = "Heartbeat image with " + CStr(srcPts.Count) + " travel vectors"
            labels(3) = "Warped to heartbeat — inliers " + CStr(inlierCount) + "/" + CStr(srcPts.Count) +
                    ", dx=" + dx.ToString(fmt1) + " dy=" + dy.ToString(fmt1) + " deg=" + da.ToString(fmt1)
        End Sub
    End Class




    Public Class Feature_GoodQuality : Inherits TaskParent
        Public options As New Options_Features
        Public ptList As New List(Of cv.Point2f)
        Public Sub New()
            desc = "Compute the GoodFeatures and sort them by quality best to worst."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = src

            ptList = GoodFeaturesToTrack(task.gray, task.fOptions.FeatureSizeSlider.Value, options.quality,
                                               options.minDistance, New Mat,
                                               options.blockSize, True, options.k).ToList
            labels(2) = "GoodFeatures produced " + CStr(ptList.Count) + " features"

            Dim eigen As New Mat()
            Cv2.CornerMinEigenVal(task.gray, eigen, blockSize:=3, ksize:=3)

            Dim scored = ptList.Select(Function(p) New With {.Point = p, .Score =
                                       eigen.Get(Of Single)(CInt(p.Y), CInt(p.X))}).ToList()

            Dim ranked = scored.OrderByDescending(Function(x) x.Score).ToList()

            SetTrueText("Move the debug slider to select which point is displayed with its quality metric.", 3)

            ptList.Clear()
            For Each key In ranked
                ptList.Add(key.Point)
            Next

            If task.gOptions.DebugSlider.Value < ranked.Count And standaloneTest() Then
                dst3.SetTo(0)
                Dim rankedPt = ranked(Math.Abs(task.gOptions.DebugSlider.Value))
                Circle(dst2, rankedPt.Point, task.DotSize + 2, task.highlight, -1)
                Circle(dst3, rankedPt.Point, task.DotSize + 2, task.highlight, -1)
                strOut = "  ranking: " + CStr(Math.Abs(task.gOptions.DebugSlider.Value)) + " val = "
                SetTrueText(strOut + rankedPt.Score.ToString("F3"), rankedPt.Point, 2)
                SetTrueText(strOut + rankedPt.Score.ToString("F3"), rankedPt.Point, 3)
            End If
        End Sub
    End Class





    'Public Class Feature_SteadyRotate : Inherits TaskParent
    '    Dim steady As New Feature_SteadyXY
    '    Dim ptList As New List(Of cv.Point)
    '    Public Sub New()
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        labels(1) = "The points in the lower left shown here where they originated."
    '        dst0 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
    '        dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
    '        desc = "Match features between images using the accumulated offsets."
    '    End Sub
    '    Public Shared Function ComputeRotationCenter(original As List(Of cv.Point2f),
    '                                          rotated As List(Of cv.Point2f),
    '                                          angleDegrees As Single) As cv.Point2f

    '        Dim theta As Double = angleDegrees * Math.PI / 180.0
    '        Dim cosT As Double = Math.Cos(theta)
    '        Dim sinT As Double = Math.Sin(theta)

    '        ' Build matrices for least-squares:
    '        ' A * C = b
    '        Dim A As New List(Of Vec2d)()
    '        Dim b As New List(Of Vec2d)()

    '        For i = 0 To original.Count - 1
    '            Dim p = original(i)
    '            Dim q = rotated(i)

    '            ' Rotation matrix minus identity
    '            Dim a11 = cosT - 1.0
    '            Dim a12 = -sinT
    '            Dim a21 = sinT
    '            Dim a22 = cosT - 1.0

    '            ' Right-hand side: q - R*p
    '            Dim rx = cosT * p.X - sinT * p.Y
    '            Dim ry = sinT * p.X + cosT * p.Y

    '            Dim bx = q.X - rx
    '            Dim by = q.Y - ry

    '            A.Add(New Vec2d(a11, a12))
    '            b.Add(New Vec2d(bx, by))
    '        Next

    '        Dim AMat As New cv.Mat(A.Count, 2, MatType.CV_64F)
    '        Dim bMat As New cv.Mat(b.Count, 2, MatType.CV_64F)

    '        For i = 0 To A.Count - 1
    '            AMat.Set(Of Double)(i, 0, A(i)(0))
    '            AMat.Set(Of Double)(i, 1, A(i)(1))

    '            bMat.Set(Of Double)(i, 0, b(i)(0))
    '            bMat.Set(Of Double)(i, 1, b(i)(1))
    '        Next
    '        ' Solve least-squares for both x and y components
    '        Dim centerMat = AMat.Clone
    '        Dim centerX As Double = Cv2.Solve(AMat, bMat.Col(0), centerMat, DecompTypes.SVD)
    '        Dim centerY As Double = Cv2.Solve(AMat, bMat.Col(1), centerMat, DecompTypes.SVD)

    '        ' Return New Point2f(CSng(centerX), CSng(centerY))
    '        Return New cv.Point2f
    '    End Function

    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        steady.Run(src)

    '        Dim originalPts As New List(Of Point2f) From {New Point2f(100, 50),
    '                                                      New Point2f(120, 80),
    '                                                      New Point2f(140, 60)}

    '        Dim rotatedPts As New List(Of Point2f) From {New Point2f(110, 70),
    '                                                     New Point2f(130, 100),
    '                                                     New Point2f(150, 80)}

    '        Dim center As Point2f = ComputeRotationCenter(originalPts, rotatedPts, angleDegrees:=15.0)

    '        Debug.WriteLine($"Center = ({center.X:F1}, {center.Y:F1})")

    '        'ptList.Clear()
    '        'Dim matchList As New List(Of cv.Point)
    '        'shiftXY = New cv.Point
    '        'For Each pt In feat.ptList
    '        '    Dim index = dst0.Get(Of Byte)(pt.Y, pt.X)
    '        '    If index = 0 Then Continue For
    '        '    Dim ptPrev = ptOriginal(index - 1)
    '        '    shiftX.Add(pt.X - ptPrev.X)
    '        '    shiftY.Add(pt.Y - ptPrev.Y)
    '        '    Circle(dst0, pt, task.DotSize + 2, index, -1)
    '        '    matchList.Add(pt)
    '        '    ptList.Add(pt)
    '        'Next

    '        'If shiftX.Count > 0 Then
    '        '    shiftXY = New cv.Point2f(-shiftX.Average, -shiftY.Average)

    '        '    dst3.SetTo(0)
    '        '    Dim angles As New List(Of Single)
    '        '    For Each pt In matchList
    '        '        Dim index = dst0.Get(Of Byte)(pt.Y, pt.X)
    '        '        lpList.Add(New lpData(pt, ptOriginal(index - 1)))
    '        '        angles.Add(lpList.Last.angle)
    '        '        Line(dst3, pt, ptOriginal(index - 1), white, task.lineWidth, task.lineType)
    '        '    Next

    '        '    Dim mean = angles.Average()
    '        '    Dim std = Math.Sqrt(angles.Sum(Function(v) (v - mean) ^ 2) / angles.Count)

    '        '    Dim filtered As New List(Of Single)
    '        '    Dim removeList As New List(Of Integer)
    '        '    For i = 0 To angles.Count - 1
    '        '        Dim angle = angles(i)
    '        '        If std = 0 Then
    '        '            filtered.Add(angle)
    '        '        Else
    '        '            If Math.Abs(angle - mean) / std <= 3 Then filtered.Add(angle) Else removeList.Add(i)
    '        '        End If
    '        '    Next
    '        '    For i = removeList.Count - 1 To 0 Step -1
    '        '        matchList.RemoveAt(i)
    '        '        Circle(dst0, ptList(i), task.DotSize + 5, 0, -1) ' remove point from future use...
    '        '        ptList.RemoveAt(i)
    '        '    Next

    '        '    If filtered.Count > 0 Then
    '        '        Dim angleAvg = filtered.Average()
    '        '        labels(3) = "Shift X/Y = " + shiftXY.X.ToString("F1") + "/" + shiftXY.Y.ToString("F1") +
    '        '                "  Angle average = " + angleAvg.ToString("F1")
    '        '    End If
    '        'End If

    '        'labels(2) = CStr(matchList.Count) + " features of " + CStr(feat.ptList.Count) + " were tracked."

    '        'Dim M = task.steadyCam.M
    '        'M.Set(Of Double)(0, 2, shiftXY.X)
    '        'M.Set(Of Double)(1, 2, shiftXY.Y)

    '        'If standaloneTest() Then
    '        '    For Each pt In matchList
    '        '        Circle(src, pt, task.DotSize + 2, task.highlight, -1)
    '        '    Next
    '        '    WarpAffine(src, dst2, M, src.Size, InterpolationFlags.Linear, BorderTypes.Constant, Scalar.All(0))

    '        '    For Each pt In matchList
    '        '        Dim index = dst0.Get(Of Byte)(pt.Y, pt.X)
    '        '        Circle(dst1, ptOriginal(index - 1), task.DotSize + 2, task.highlight, -1)
    '        '    Next
    '        'End If
    '    End Sub
    'End Class




    Public Class XR_Feature_SteadyCam : Inherits TaskParent
        Dim feat As New Feature_GoodQuality
        Dim delaunay As New Delaunay_Basics
        Dim ptList As New List(Of cv.Point)
        Dim matchList As New List(Of cv.Point)
        Public shiftXY As cv.Point2f
        Dim hbColor As cv.Mat ' heartbeat color image...
        Public Const ptCountMax As Integer = 10
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "The points in the lower left shown here where they originated."
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Match features between images using their delaunay cell."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim ptLastList = New List(Of cv.Point)(ptList)

            feat.Run(src)

            delaunay.ptList.Clear()
            For Each pt In feat.ptList
                delaunay.ptList.Add(New cv.Point2f(pt.X, pt.Y))
            Next

            delaunay.Run(src)

            Dim indexMap = delaunay.dst1
            Static hbIndexList As New List(Of Integer)
            Static hbIndexMap As cv.Mat
            'If task.heartBeatLT And task.gOptions.DebugCheckBox.Checked = False Then
            If heartbeatX() Or task.frameCount Mod 30 = 0 Then
                shiftXY = New cv.Point2f
                hbColor = src.Clone
                hbIndexMap = indexMap.Clone
            End If

            Dim indexList As New List(Of Byte)
            For Each pt In ptLastList
                indexList.Add(indexMap.Get(Of Byte)(pt.Y, pt.X))
            Next

            ptList.Clear()
            matchList.Clear()
            Dim deltaXY As New cv.Point2f
            For Each pt In delaunay.ptList
                Dim index = indexMap.Get(Of Byte)(pt.Y, pt.X)
                Dim ptPrevIndex = indexList.IndexOf(index)
                If ptPrevIndex >= 0 Then
                    Dim ptPrev = ptLastList(ptPrevIndex)
                    Dim testIndex = indexMap.Get(Of Byte)(ptPrev.Y, ptPrev.X)
                    If testIndex = index Then ' they are in the same cell
                        Dim delta = pt.DistanceTo(ptPrev)
                        If delta < 5 Then
                            deltaXY = New cv.Point(deltaXY.X + pt.X - ptPrev.X, deltaXY.Y + pt.Y - ptPrev.Y)
                        End If
                        matchList.Add(pt)
                    End If
                End If
                ptList.Add(pt)
                If ptList.Count > ptCountMax Then Exit For
            Next

            labels(2) = "The top " + CStr(ptCountMax) + " of " + CStr(delaunay.ptList.Count)
            If matchList.Count > 0 Then
                shiftXY = New cv.Point2f(shiftXY.X - (deltaXY.X / matchList.Count),
                                         shiftXY.Y - (deltaXY.Y / matchList.Count))
                labels(3) = "Shift X/Y = " + shiftXY.X.ToString("F1") + "/" + shiftXY.Y.ToString("F1")
            End If

            dst3.SetTo(0)
            Dim lpList As New List(Of lpData)
            Dim angles As New List(Of Single)
            For Each pt In matchList
                Dim ptPrev = New cv.Point2f(pt.X - shiftXY.X, pt.Y - shiftXY.Y)
                lpList.Add(New lpData(pt, ptPrev))
                angles.Add(lpList.Last.angle)
                Line(dst3, pt, ptPrev, white, task.lineWidth, task.lineType)
                Circle(dst3, pt, task.DotSize, white, -1)
                Circle(dst1, pt, task.DotSize + 2, task.highlight, -1)
            Next

            Dim M = task.steadyCam.M
            M.Set(Of Double)(0, 2, shiftXY.X)
            M.Set(Of Double)(1, 2, shiftXY.Y)

            If standaloneTest() Then
                For Each pt In matchList
                    Circle(src, pt, task.DotSize + 2, task.highlight, -1)
                Next
                WarpAffine(src, dst2, M, src.Size, InterpolationFlags.Linear, BorderTypes.Constant, Scalar.All(0))

                dst1 = hbColor.Clone
                For Each pt In matchList
                    Dim ptPrev = New cv.Point2f(pt.X + shiftXY.X, pt.Y + shiftXY.Y)
                    Circle(dst1, ptPrev, task.DotSize + 2, task.highlight, -1)
                Next
            End If
        End Sub
    End Class





    Public Class Feature_WithRotation : Inherits TaskParent
        Dim feat As New Feature_Basics
        Dim delaunay As New Delaunay_Basics
        Dim ptList As New List(Of cv.Point)
        Dim matchList As New List(Of cv.Point)
        Public shiftXY As cv.Point2f
        Public rotateAngle As Single
        Public M As New cv.Mat(2, 3, cv.MatType.CV_64FC1)
        Public Sub New()
            M.Set(Of Double)(0, 0, 1) : M.Set(Of Double)(0, 1, 0) : M.Set(Of Double)(0, 2, 0)
            M.Set(Of Double)(1, 0, 0) : M.Set(Of Double)(1, 1, 1) : M.Set(Of Double)(1, 2, 0)
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Cursor.ai: Feature_SteadyCam X/Y shift plus rotation about the image center."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim ptLastList = New List(Of cv.Point)(ptList)

            feat.Run(src)

            delaunay.ptList.Clear()
            For Each pt In feat.ptlist
                delaunay.ptList.Add(New cv.Point2f(pt.X, pt.Y))
            Next

            delaunay.Run(src)

            Dim indexMap = delaunay.dst1

            If heartbeatLTX() Then
                shiftXY = New cv.Point2f
                rotateAngle = 0
            End If

            Dim indexList As New List(Of Byte)
            For Each pt In ptLastList
                indexList.Add(indexMap.Get(Of Byte)(pt.Y, pt.X))
            Next

            ptList.Clear()
            matchList.Clear()
            Dim deltaX As New List(Of Single)
            Dim deltaY As New List(Of Single)
            For Each pt In delaunay.ptList
                Dim index = indexMap.Get(Of Byte)(pt.Y, pt.X)
                Dim ptPrevIndex = indexList.IndexOf(index)
                If ptPrevIndex >= 0 Then
                    Dim ptPrev = ptLastList(ptPrevIndex)
                    Dim testIndex = indexMap.Get(Of Byte)(ptPrev.Y, ptPrev.X)
                    If testIndex = index Then
                        Dim delta = pt.DistanceTo(ptPrev)
                        If delta < 5 Then
                            deltaX.Add(pt.X - ptPrev.X)
                            deltaY.Add(pt.Y - ptPrev.Y)
                        End If
                        matchList.Add(pt)
                    End If
                End If
                ptList.Add(pt)
            Next

            labels(2) = "Of the " + CStr(ptList.Count) + " features " + CStr(matchList.Count) + " were matched with Delaunay."
            If deltaX.Count > 0 And deltaY.Count > 0 Then
                shiftXY = New cv.Point2f(shiftXY.X - deltaX.Average, shiftXY.Y - deltaY.Average)
            End If

            ' Same-cell matches stay inside a few pixels, so a turn makes their angle zero.
            ' Pair each feature with its nearest previous feature so the outer points are included.
            If ptLastList.Count > 0 AndAlso delaunay.ptList.Count > 0 Then
                Dim ranked As New List(Of (d As Single, ip As Integer, ic As Integer))
                For ic = 0 To delaunay.ptList.Count - 1
                    For ip = 0 To ptLastList.Count - 1
                        Dim dd = CSng(delaunay.ptList(ic).DistanceTo(ptLastList(ip)))
                        If dd < 80 Then ranked.Add((dd, ip, ic))
                    Next
                Next
                ranked.Sort(Function(a, b) a.d.CompareTo(b.d))

                Dim usedPrev(ptLastList.Count - 1) As Boolean
                Dim usedCurr(delaunay.ptList.Count - 1) As Boolean
                Dim rotPrev As New List(Of cv.Point2f)
                Dim rotCurr As New List(Of cv.Point2f)
                For Each item In ranked
                    If usedPrev(item.ip) Or usedCurr(item.ic) Then Continue For
                    usedPrev(item.ip) = True
                    usedCurr(item.ic) = True
                    Dim prevPt = ptLastList(item.ip)
                    rotPrev.Add(New cv.Point2f(prevPt.X, prevPt.Y))
                    rotCurr.Add(delaunay.ptList(item.ic))
                Next

                Dim meanX = If(deltaX.Count > 0, deltaX.Average, 0.0F)
                Dim meanY = If(deltaY.Count > 0, deltaY.Average, 0.0F)
                Dim cx = src.Width / 2.0F
                Dim cy = src.Height / 2.0F
                Dim angles As New List(Of Double)
                For i = 0 To rotPrev.Count - 1
                    Dim rx = CDbl(rotPrev(i).X - cx)
                    Dim ry = CDbl(rotPrev(i).Y - cy)
                    If rx * rx + ry * ry < 900 Then Continue For
                    Dim vx = rx + (rotCurr(i).X - rotPrev(i).X - meanX)
                    Dim vy = ry + (rotCurr(i).Y - rotPrev(i).Y - meanY)
                    If vx * vx + vy * vy < 900 Then Continue For
                    angles.Add(Math.Atan2(rx * vy - ry * vx, rx * vx + ry * vy))
                Next
                If angles.Count > 0 Then
                    angles.Sort()
                    rotateAngle += CSng(angles(angles.Count \ 2) * (180.0 / Math.PI))
                End If
            End If

            Dim rotationCenter = New cv.Point2f(src.Width / 2.0F, src.Height / 2.0F)
            M = GetRotationMatrix2D(rotationCenter, rotateAngle, 1.0)
            M.Set(Of Double)(0, 2, M.Get(Of Double)(0, 2) + shiftXY.X)
            M.Set(Of Double)(1, 2, M.Get(Of Double)(1, 2) + shiftXY.Y)

            dst3.SetTo(0)
            For Each pt In matchList
                Dim x = M.Get(Of Double)(0, 0) * pt.X + M.Get(Of Double)(0, 1) * pt.Y + M.Get(Of Double)(0, 2)
                Dim y = M.Get(Of Double)(1, 0) * pt.X + M.Get(Of Double)(1, 1) * pt.Y + M.Get(Of Double)(1, 2)
                Dim ptWarped = New cv.Point2f(CSng(x), CSng(y))
                Line(dst3, pt, ptWarped, white, task.lineWidth, task.lineType)
                Circle(dst3, pt, task.DotSize, grayColor, -1)
            Next

            labels(3) = "Shift X/Y = " + shiftXY.X.ToString("F1") + "/" + shiftXY.Y.ToString("F1") +
                        "  rotation = " + rotateAngle.ToString("F1") + " deg"

            WarpAffine(src, dst2, M, src.Size, InterpolationFlags.Linear, BorderTypes.Constant, Scalar.All(0))
        End Sub
    End Class





    Public Class Feature_SteadyXY : Inherits TaskParent
        Dim feat As New Feature_GoodQuality
        Dim ptList As New List(Of cv.Point)
        Public shiftXY As cv.Point2f
        Public lpList As New List(Of lpData)
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(1) = "The points in the lower left shown here where they originated."
            dst0 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Match features between images using the accumulated offsets."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            feat.Run(src)

            Static ptOriginal As New List(Of cv.Point2f)
            If heartbeatLTX() Then
                dst0.SetTo(0)
                ptOriginal.Clear()
                dst1 = src.Clone
                For Each pt In feat.ptList
                    ptOriginal.Add(pt)
                    Circle(dst0, pt, task.DotSize + 1, ptOriginal.Count, -1)
                Next
            End If

            ptList.Clear()
            Dim matchList As New List(Of cv.Point)
            Dim shiftX As New List(Of Single)
            Dim shiftY As New List(Of Single)
            shiftXY = New cv.Point
            For Each pt In feat.ptList
                Dim index = dst0.Get(Of Byte)(pt.Y, pt.X)
                If index = 0 Then Continue For
                Dim ptPrev = ptOriginal(index - 1)
                shiftX.Add(pt.X - ptPrev.X)
                shiftY.Add(pt.Y - ptPrev.Y)
                Circle(dst0, pt, task.DotSize + 2, index, -1)
                matchList.Add(pt)
                ptList.Add(pt)
            Next

            If shiftX.Count > 0 Then
                shiftXY = New cv.Point2f(-shiftX.Average, -shiftY.Average)

                dst3.SetTo(0)
                Dim angles As New List(Of Single)
                lpList.Clear()
                For Each pt In matchList
                    Dim index = dst0.Get(Of Byte)(pt.Y, pt.X)
                    lpList.Add(New lpData(pt, ptOriginal(index - 1)))
                    angles.Add(lpList.Last.angle)
                    Line(dst3, pt, ptOriginal(index - 1), white, task.lineWidth, task.lineType)
                Next

                Dim mean = angles.Average()
                Dim std = Math.Sqrt(angles.Sum(Function(v) (v - mean) ^ 2) / angles.Count)

                Dim filtered As New List(Of Single)
                Dim removeList As New List(Of Integer)
                For i = 0 To angles.Count - 1
                    Dim angle = angles(i)
                    If std = 0 Then
                        filtered.Add(angle)
                    Else
                        If Math.Abs(angle - mean) / std <= 3 Then filtered.Add(angle) Else removeList.Add(i)
                    End If
                Next
                For i = removeList.Count - 1 To 0 Step -1
                    matchList.RemoveAt(i)
                    lpList.RemoveAt(i)
                    Circle(dst0, ptList(i), task.DotSize + 5, 0, -1) ' remove point from future use...
                    ptList.RemoveAt(i)
                Next

                If filtered.Count > 0 Then
                    Dim angleAvg = filtered.Average()
                    labels(3) = "Shift X/Y = " + shiftXY.X.ToString("F1") + "/" + shiftXY.Y.ToString("F1") +
                                "  Angle average = " + angleAvg.ToString("F1")
                End If
            End If

            labels(2) = CStr(matchList.Count) + " features of " + CStr(feat.ptList.Count) + " were tracked."

            Dim M = task.steadyCam.M
            M.Set(Of Double)(0, 2, shiftXY.X)
            M.Set(Of Double)(1, 2, shiftXY.Y)

            If standaloneTest() Then
                For Each pt In matchList
                    Circle(src, pt, task.DotSize + 2, task.highlight, -1)
                Next
                WarpAffine(src, dst2, M, src.Size, InterpolationFlags.Linear, BorderTypes.Constant, Scalar.All(0))

                For Each pt In matchList
                    Dim index = dst0.Get(Of Byte)(pt.Y, pt.X)
                    If index < ptOriginal.Count Then Circle(dst1, ptOriginal(index), task.DotSize + 2, task.highlight, -1)
                Next
            End If
        End Sub
    End Class




    Public Class Feature_TrackerDelaunay : Inherits TaskParent
        Dim subdiv As New Subdiv2D
        Public feat As New Feature_Basics
        Dim bricks As New Brick_Basics
        Public facetList As New List(Of List(Of cv.Point))
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            labels(3) = "Visualization of the map of feature points."
            desc = "Subdivide an image based on the points provided."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            bricks.Run(src)

            feat.Run(task.gray)

            subdiv.InitDelaunay(New cv.Rect(0, 0, dst2.Width, dst2.Height))
            Dim features As New List(Of Point2f)
            For Each pt In feat.ptlist
                features.Add(pt)
            Next
            subdiv.Insert(features)

            Dim facets = New Point2f()() {Nothing}
            subdiv.GetVoronoiFacetList(New List(Of Integer)(), facets, Nothing)

            facetList.Clear()
            For i = 0 To facets.Length - 1
                Dim nextFacet As New List(Of cv.Point)
                If facets(i) IsNot Nothing Then
                    For j = 0 To facets(i).Length - 1
                        nextFacet.Add(New cv.Point(CInt(facets(i)(j).X), CInt(facets(i)(j).Y)))
                    Next
                End If
                facetList.Add(nextFacet)
            Next

            dst2.SetTo(0)
            For i = 0 To Math.Min(feat.ptlist.Count, facetList.Count) - 1
                If facetList(i).Count >= 3 Then FillConvexPoly(dst2, facetList(i), i Mod 256, task.lineType)
            Next

            dst3 = ApplyPal(dst2)

            For Each pt In feat.ptlist
                Circle(dst3, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next

            If heartbeatX() Then labels(2) = traceName + ": " + feat.ptlist.Count.ToString("000") + " cells found " +
                                             "using " + task.fOptions.FeatureMethod.Text
        End Sub
    End Class




    Public Class Feature_TrackerRect : Inherits TaskParent
        Dim feat As New Feature_Basics
        Public ptListConfirmed As New List(Of cv.Point)
        Public plot As New PlotTime_Basics
        Public Sub New()
            plot.maxScale = 50
            plot.minScale = 0
            plot.plotCount = 1
            labels(3) = "Plot of the number of confirmed features over time..."
            desc = "Use correlations to confirm that points match the previous frame."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Channels <> 1 Then dst1 = task.gray.Clone Else dst1 = src.Clone
            feat.Run(dst1)

            dst2 = task.color.Clone
            Static prevFeatures As New List(Of cv.Point)(feat.ptlist)
            Dim correlationmat As New Mat
            Dim pad = task.gridWH
            ptListConfirmed.Clear()
            For Each p1 In prevFeatures
                Dim rect = ValidateRect(New cv.Rect(p1.X - pad, p1.Y - pad,
                                                    task.gridWH * 2, task.gridWH * 2))
                Dim correlations As New List(Of Single)
                For Each p2 In feat.ptlist
                    Dim r = ValidateRect(New cv.Rect(p2.X - pad, p2.Y - pad,
                                         Math.Min(rect.Width, task.gridWH * 2),
                                         Math.Min(rect.Height, task.gridWH * 2)))
                    MatchTemplate(dst2(rect), dst0(r), correlationmat, TemplateMatchModes.CCoeffNormed)
                    correlations.Add(correlationmat.Get(Of Single)(0, 0))
                Next
                Dim maxCorrelation = correlations.Max
                If maxCorrelation >= task.fCorrThreshold Then
                    Dim index = correlations.IndexOf(maxCorrelation)
                    Circle(dst2, p1, task.DotSize, task.highlight, -1, task.lineType)
                    SetTrueText(maxCorrelation.ToString("F3"), p1, 2)
                    ptListConfirmed.Add(p1)
                End If
            Next

            plot.plotData = New Scalar(ptListConfirmed.Count)
            plot.Run(src)
            dst3 = plot.dst2

            prevFeatures = New List(Of cv.Point)(feat.ptlist)
            dst0 = task.color.Clone
            labels(2) = CStr(ptListConfirmed.Count) + " points were confirmed (matched to the previous frame)"
        End Sub
    End Class
End Namespace
