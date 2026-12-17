Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Contour_Basics : Inherits TaskParent
        Dim contours As New Contour_Core
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(task.workRes, MatType.CV_8U, 0)
        Public Sub New()
            task.fOptions.Color8USource.SelectedItem = "KMeans_Basics"
            desc = "Create an IDMap of the contours using the colors indicated by KMeans"
        End Sub
        Public Shared Function clickContour(IDMap As cv.Mat, rcList As List(Of rcData), color8U As cv.Mat) As cv.Mat
            Dim dst = task.color.Clone
            Dim clickIndex = IDMap.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X) - 1
            If clickIndex >= 0 And clickIndex < rcList.Count Then
                task.rcD = rcList(clickIndex)
                dst(task.rcD.rect).SetTo(white, task.rcD.mask)
            ElseIf clickIndex < 1 Then
                Dim mask As New Mat(New Size(dst.Width + 2, dst.Height + 2), MatType.CV_8U, 0)
                Dim id = color8U.Get(Of Byte)(task.clickPoint.Y, task.clickPoint.X)
                Dim floodRect As cv.Rect
                Dim flags = FloodFillFlags.FixedRange Or (255 << 8)
                Dim count = FloodFill(color8U, mask, task.clickPoint, 255, floodRect, 0, 0, flags)
                dst(floodRect).SetTo(white, mask(floodRect))
            End If
            Return dst
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.color8U.dst3

            contours.Run(task.color8U.dst2.Clone)

            IDMap.SetTo(0)
            For Each rc In contours.rcList
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            rcList = New List(Of rcData)(contours.rcList)
            For Each rc In rcList
                DrawTour(dst2, rc.contour, black, task.lineWidth)
            Next

            task.color = clickContour(IDMap, rcList, task.color8U.dst2)

            SetTrueText(strOut, 1)

            CvtColor(dst2, dst1, cv.ColorConversionCodes.BGR2GRAY)
            Threshold(dst1, dst3, 0, 255, cv.ThresholdTypes.BinaryInv)

            labels(2) = CStr(rcList.Count) + " contour cells were found"
        End Sub
    End Class






    Public Class Contour_Regions : Inherits TaskParent
        Public tourList As New List(Of cv.Point())
        Public areaList As New List(Of Integer) ' cv.Point counts for each contour in tourList above.
        Public options As New Options_Contours
        Dim edges As New Edge_Basics
        Public Sub New()
            dst0 = New Mat(dst3.Size, MatType.CV_8U, 0)
            OptionParent.findRadio("FloodFill").Checked = True
            labels(3) = "Input to OpenCV's FindContours"
            desc = "General purpose contour finder"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            edges.Run(task.gray)
            dst3 = edges.dst2

            Dim allContours As cv.Point()() = Nothing
            Dim mode = options.options2.ApproximationMode
            If options.retrievalMode = RetrievalModes.FloodFill Then
                dst3.ConvertTo(dst1, MatType.CV_32SC1)
                FindContours(dst1, allContours, Nothing, RetrievalModes.FloodFill, mode)
            Else
                FindContours(dst3, allContours, Nothing, options.retrievalMode, mode)
            End If
            If allContours.Length <= 1 Then Exit Sub

            Dim sortedList As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
            For i = 0 To allContours.Length - 1
                If allContours(i).Length < 4 Then Continue For
                Dim count = ContourArea(allContours(i))
                If count > src.Total * 3 / 4 Then Continue For
                sortedList.Add(count, i)
            Next

            dst0.SetTo(0)
            tourList.Clear()
            areaList.Clear()
            For i = 0 To Math.Min(sortedList.Count, 255) - 1
                Dim ele = sortedList.ElementAt(i)
                tourList.Add(allContours(ele.Value))
                areaList.Add(ele.Key)
                DrawTour(dst0, allContours(ele.Value).ToList, tourList.Count, -1, LineTypes.Link8)
            Next
            dst2 = ApplyPal(dst0)
            labels(2) = $"Top {tourList.Count} contours in tourList from the " + CStr(sortedList.Count) + " found."
        End Sub
    End Class








    'Public Class XR_Contour_Features : Inherits TaskParent
    '    Dim contours As New XR_Contour_Finder
    '    Dim feat As New Feature_Bricks
    '    Public Sub New()
    '        labels(3) = "Each of the feature points with their correlation coefficien"
    '        desc = "Show contours and features"
    '    End Sub
    '    Public Shared Function getCorrelation(lrect As cv.Rect) As Single
    '        Dim correlationMat As New Mat
    '        Dim rRect As cv.Rect
    '        Dim depth = Mean(task.pcSplit(2)(lrect), task.depthmask(lrect))
    '        If depth = 0 Then Return 0 ' no correlation if there is no depth...
    '        rRect = lrect
    '        rRect.X -= task.calibData.baseline * task.calibData.leftIntrinsics.fx / depth.Val0
    '        If rRect.X < 0 Or rRect.X + rRect.Width >= task.color.Width Then
    '            Return 0 ' no correlation if there is no depth...
    '        End If

    '        MatchTemplate(task.leftView(lrect), task.rightView(rRect), correlationMat, TemplateMatchModes.CCoeffNormed)
    '        Return correlationMat.Get(Of Single)(0, 0)
    '    End Function
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        feat.Run(task.gray)

    '        contours.Run(src)
    '        dst2 = contours.dst2

    '        dst3.SetTo(0)
    '        For Each pt In feat.ptList
    '            Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
    '            Circle(dst3, pt, task.DotSize, task.highlight, -1, task.lineType)
    '            Dim rect = task.grid.rects(task.grid.Map.Get(Of Integer)(pt.Y, pt.X))
    '            Dim correlation = getCorrelation(rect)
    '            SetTrueText(correlation.ToString(fmt1), pt, 3)
    '        Next
    '        labels(2) = "There are " + CStr(contours.rcList.Count) + " contours and " +
    '                    CStr(feat.ptList.Count) + " features."
    '    End Sub
    'End Class







    Public Class XR_Contour_BrickPoints : Inherits TaskParent
        Dim bPoint As New BrickPoint_Basics
        Dim contours As New Contour_Finder
        Public Sub New()
            desc = "Show contours and grid square points"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            dst2 = contours.dst2.Clone
            bPoint.Run(task.gray)

            For Each pt In bPoint.ptList
                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
            Next
        End Sub
    End Class






    'Public Class XR_Contour_Delaunay : Inherits TaskParent
    '    Dim delaunay As New Delaunay_Basics
    '    Dim contours As New XR_Contour_Finder
    '    Public Sub New()
    '        desc = "Use Delaunay to track maxDist cv.Point."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        contours.Run(src)
    '        dst3 = contours.dst2
    '        labels(3) = contours.labels(2)

    '        delaunay.ptList.Clear()
    '        Dim maxList As New List(Of Point2f)
    '        For Each contour In contours.rcList
    '            maxList.Add(Distance_Basics.GetMaxDist(contour.mask, contour.rect))
    '            delaunay.ptList.Add(Distance_Basics.GetMaxDist(contour.mask, contour.rect))
    '        Next

    '        delaunay.Run(emptyMat)
    '        dst2 = delaunay.dst2.Clone

    '        For Each pt In maxList
    '            Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
    '        Next
    '    End Sub
    'End Class







    Public Class XR_Contour_LineRGB : Inherits TaskParent
        Dim contours As New Contour_Finder
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            desc = "Identify contour by its Lines"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            dst2 = contours.dst2
            labels(2) = contours.labels(2)

            For Each lp In task.lines.lpList
                Line(dst2, lp.p1, lp.p2, task.highlight, task.lineWidth, task.lineWidth)
            Next
        End Sub
    End Class







    Public Class XR_Contour_RotatedRects : Inherits TaskParent
        Public rotatedRect As New Rectangle_Rotated
        Dim basics As New Contour_Regions
        Public Sub New()
            labels(3) = "Find contours of several rotated rects"
            desc = "Demo options on FindContours."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            rotatedRect.Run(src)
            Dim imageInput = rotatedRect.dst2
            If imageInput.Channels() = 3 Then
                CvtColor(imageInput, dst2, ColorConversionCodes.BGR2GRAY)
                ConvertScaleAbs(dst2, dst2, 255)
            Else
                ConvertScaleAbs(imageInput, dst2, 255)
            End If

            basics.Run(dst2)
            dst2 = basics.dst2
            dst3 = basics.dst3
        End Sub
    End Class









    ' https://github.com/SciSharp/SharpCV/blob/master/src/Sharpcvb.Examples/Program.cs
    Public Class Contour_RemoveLines : Inherits TaskParent
        Dim options As New Options_Morphology
        Dim image As Mat
        Public Sub New()
            labels = {"", "", "Identified horizontal lines - why is scale factor necessary?", "Identified vertical lines"}
            image = ImRead(task.homeDir + "Data/invoice.jpg")
            Dim dstSize = New Size(dst2.Height * dst2.Width / image.Height, dst2.Height)
            Dim dstRect = New cv.Rect(0, 0, image.Width, dst2.Height)
            Resize(image, image, dstSize)
            desc = "Remove the lines from an invoice image"
        End Sub
        Private Function scaleTour(tour()() As cv.Point) As cv.Point()()
            For i = 0 To tour.Length - 1
                Dim tmpTour = New List(Of cv.Point)
                For Each pt In tour(i)
                    tmpTour.Add(New cv.Point(pt.X * options.scaleFactor, pt.Y))
                Next
                tour(i) = tmpTour.ToArray
            Next
            Return tour
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Resize(image, dst2, dst2.Size)
            dst3 = dst2.Clone
            Dim gray As New Mat
            CvtColor(image, gray, ColorConversionCodes.BGR2GRAY)
            Dim thresh As New Mat
            Threshold(gray, thresh, 0, 255, ThresholdTypes.BinaryInv Or ThresholdTypes.Otsu)

            ' remove horizontal lines
            Dim hkernel = GetStructuringElement(MorphShapes.Rect, New Size(options.widthHeight, 1))
            Dim removedH As New Mat
            MorphologyEx(thresh, removedH, MorphTypes.Open, hkernel,, options.iterations)
            Dim tour = FindContoursAsArray(removedH, RetrievalModes.External, ContourApproximationModes.ApproxSimple)
            tour = scaleTour(tour)
            For i = 0 To tour.Length - 1
                DrawContours(dst2, tour, i, Scalar.Black, task.lineWidth)
            Next

            Dim vkernel = GetStructuringElement(MorphShapes.Rect, New Size(1, options.widthHeight))
            Dim removedV As New Mat
            Threshold(gray, thresh, 0, 255, ThresholdTypes.BinaryInv Or ThresholdTypes.Otsu)
            MorphologyEx(thresh, removedV, MorphTypes.Open, vkernel,, options.iterations)
            tour = FindContoursAsArray(removedV, RetrievalModes.External, ContourApproximationModes.ApproxSimple)
            tour = scaleTour(tour)
            For i = 0 To tour.Length - 1
                DrawContours(dst3, tour, i, Scalar.Black, task.lineWidth)
            Next
        End Sub
    End Class










    'Public Class Contour_SidePoints : Inherits TaskParent
    '    Public vecLeft As Vec3f, vecRight As Vec3f, vecTop As Vec3f, vecBot As Vec3f
    '    Public ptLeft As cv.Point, ptRight As cv.Point, ptTop As cv.Point, ptBot As cv.Point
    '    Public sides As New Profile_Basics
    '    Public Sub New()
    '        desc = "Find the left/right and top/bottom sides of a contour"
    '    End Sub
    '    Private Shared Function vec3fToString(v As Vec3f) As String
    '        Return v(0).ToString(fmt3) + vbTab + v(1).ToString(fmt3) + vbTab + v(2).ToString(fmt3)
    '    End Function
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        sides.Run(src)
    '        dst2 = sides.dst2
    '        Dim rc = task.rcD

    '        If sides.corners.Count > 0 And heartbeatx() Then
    '            ptLeft = sides.corners(1)
    '            ptRight = sides.corners(2)
    '            ptTop = sides.corners(3)
    '            ptBot = sides.corners(4)

    '            vecLeft = sides.corners3D(1)
    '            vecRight = sides.corners3D(2)

    '            vecTop = sides.corners3D(3)
    '            vecBot = sides.corners3D(4)

    '            If rc.contour.Count > 0 Then
    '                dst3.SetTo(0)
    '                DrawTour(dst3(rc.rect), rc.contour, Scalar.Yellow)
    '                Line(dst3, ptLeft, ptRight, white, task.lineWidth, task.lineWidth)
    '                Line(dst3, ptTop, ptBot, white, task.lineWidth, task.lineWidth)
    '            End If
    '            if heartbeatx() then 
    '                strOut = "X     " + vbTab + "Y     " + vbTab + "Z " + vbTab + " 3D location (units=meters)" + vbCrLf
    '                strOut += vec3fToString(vecLeft) + vbTab + " Left side average (blue)" + vbCrLf
    '                strOut += vec3fToString(vecRight) + vbTab + " Right side average (red)" + vbCrLf
    '                strOut += vec3fToString(vecTop) + vbTab + " Top side average (green)" + vbCrLf
    '                strOut += vec3fToString(vecBot) + vbTab + " Bottom side average (white)" + vbCrLf + vbCrLf
    '                strOut += "The contour may show points further away but they don't have depth."
    '            End If
    '        End If
    '        SetTrueText(strOut, 3)
    '    End Sub
    'End Class







    Public Class XR_Contour_Foreground : Inherits TaskParent
        Dim km As New XR_Foreground_KMeans
        Dim contour As New Contour_Regions
        Public Sub New()
            dst3 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            labels = {"", "", "Kmeans foreground output", "Contour of foreground"}
            desc = "Build a contour for the foreground"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            km.Run(task.pcSplit(2))
            dst2 = km.dst2

            contour.Run(dst2)
            dst3.SetTo(0)
            For Each ctr In contour.tourList
                DrawTour(dst3, New List(Of cv.Point)(ctr), 255, -1)
            Next
        End Sub
    End Class



    Public Class XR_Contour_Compare : Inherits TaskParent
        Public options As New Options_Contours
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "Compare findContours options - ApproxSimple, ApproxNone, etc."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            SetTrueText(task.redC.strOut, 3)
            If task.rcD Is Nothing Then Exit Sub
            Dim tmp = task.rcD.mask.Clone

            Dim allContours As cv.Point()() = Nothing
            If options.retrievalMode = RetrievalModes.FloodFill Then tmp.ConvertTo(tmp, MatType.CV_32SC1)
            FindContours(tmp, allContours, Nothing, options.retrievalMode, options.ApproximationMode)

            dst3.SetTo(0)
            DrawContours(dst3(task.rcD.rect), allContours, -1, Scalar.Yellow)
        End Sub
    End Class







    Public Class XR_Contour_Smoothing : Inherits TaskParent
        Dim options As New Options_Contours2
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels(3) = "The white outline is the truest contour while the red is the selected approximation."
            desc = "Compare contours of the selected cell.  Approximation has a lot fewer points."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.redC.dst2
            If task.redC.rcList.Count <= 1 Then Exit Sub

            Dim rc = task.rcD
            If rc Is Nothing Then rc = task.redC.rcList(1)
            If rc.contour Is Nothing Then Exit Sub

            dst1.SetTo(0)
            dst3.SetTo(0)

            Dim preciseContour = ContourBuild(rc.mask, cv.ContourApproximationModes.ApproxNone)
            DrawTour(dst3(rc.rect), preciseContour, task.highlight, task.lineWidth)

            Dim approxContour = ContourBuild(rc.mask, options.ApproximationMode)
            DrawTour(dst1(rc.rect), approxContour, task.highlight)

            labels(2) = "Contour points count reduced from " + CStr(rc.contour.Count) + " to " + CStr(approxContour.Count)
        End Sub
    End Class






    Public Class XR_Contour_FromPoints : Inherits TaskParent
        Dim random As New Random_Basics
        Public Sub New()
            OptionParent.FindSlider("Random Pixel Count").Value = 3
            dst2 = New Mat(dst2.Size(), MatType.CV_8U, Scalar.All(0))
            desc = "Create a contour from some random points"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If heartbeatX() Then
                random.Run(src)
                dst2.SetTo(0)
                For Each p1 In random.PointList
                    For Each p2 In random.PointList
                        Line(dst2, p1, p2, white, task.lineWidth, task.lineWidth)
                    Next
                Next
            End If

            Dim hullPoints = ConvexHull(random.PointList.ToArray, True).ToList

            Dim hull As New List(Of cv.Point)
            For Each pt In hullPoints
                hull.Add(New cv.Point(pt.X, pt.Y))
            Next

            dst3.SetTo(0)
            DrawTour(dst3, hull, white, -1)
        End Sub
    End Class





    Public Class XR_Contour_GeneralWithOptions : Inherits TaskParent
        Public tourList As New List(Of cv.Point())
        Public allContours As cv.Point()()
        Public options As New Options_Contours
        Dim rotatedRect As New Rectangle_Rotated
        Public Sub New()
            labels = {"", "", "FindContour input", "Draw contour output"}
            desc = "General purpose contour finder"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If standaloneTest() Then
                If Not heartbeatX() Then Exit Sub
                rotatedRect.Run(src)
                dst2 = rotatedRect.dst2
                If dst2.Channels() = 3 Then
                    CvtColor(dst2, dst2, ColorConversionCodes.BGR2GRAY)
                    ConvertScaleAbs(dst2, dst2, 255)
                Else
                    ConvertScaleAbs(dst2, dst2, 255)
                End If
            Else
                dst2 = task.gray
            End If

            If options.retrievalMode = RetrievalModes.FloodFill Then dst2.ConvertTo(dst2, MatType.CV_32SC1)
            FindContours(dst2, allContours, Nothing, options.retrievalMode, options.ApproximationMode)

            tourList.Clear()
            For Each c In allContours
                tourList.Add(c)
            Next

            dst3.SetTo(0)
            For Each ctr In allContours.ToArray
                DrawTour(dst3, ctr.ToList, Scalar.Yellow)
            Next
        End Sub
    End Class







    Public Class XR_Contour_General : Inherits TaskParent
        Public tourList As New List(Of cv.Point())
        Public allContours As cv.Point()()
        Dim rotatedRect As New Rectangle_Rotated
        Public Sub New()
            labels = {"", "", "FindContour input", "Draw contour output"}
            desc = "General purpose contour finder"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone Then
                If Not heartbeatX() Then Exit Sub
                rotatedRect.Run(src)
                dst2 = rotatedRect.dst2
                If dst2.Channels <> 1 Then CvtColor(dst2, dst2, ColorConversionCodes.BGR2GRAY)
            Else
                If src.Type = MatType.CV_8U Then dst2 = src Else dst2 = task.gray
            End If

            If dst2.Type = MatType.CV_8U Then
                FindContours(dst2, allContours, Nothing, RetrievalModes.External, ContourApproximationModes.ApproxTC89KCOS)
            Else
                If dst2.Type <> MatType.CV_32S Then dst2.ConvertTo(dst2, MatType.CV_32S)
                FindContours(dst2, allContours, Nothing, RetrievalModes.FloodFill, ContourApproximationModes.ApproxTC89KCOS)
            End If

            tourList.Clear()
            For Each c In allContours
                Dim area = ContourArea(c)
                tourList.Add(c)
                If tourList.Count >= 255 Then Exit For
            Next

            dst3.SetTo(0)
            For Each ctr In allContours.ToArray
                DrawTour(dst3, ctr.ToList, Scalar.Yellow)
            Next
        End Sub
    End Class








    Public Class XR_Contour_InfoDepth : Inherits TaskParent
        Dim contours As New Contour_Finder
        Public Sub New()
            desc = "Provide details about the selected contour's tourList entry."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            If contours.rcList.Count = 0 Then Exit Sub
            If standalone Then
                dst2 = contours.dst2
                labels(2) = contours.labels(2)
            End If
            task.rcD = contours.rcList.Last
            Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth, task.lineType)
            Circle(dst2, task.rcD.maxDist, task.DotSize, task.highlight, -1, task.lineType)

            SetTrueText(task.rcD.displayCell, 3)
        End Sub
    End Class






    Public Class XR_Contour_Isolate : Inherits TaskParent
        Dim contours As New Contour_Finder
        Public Sub New()
            dst1 = New Mat(dst1.Size, MatType.CV_8U, 0)
            desc = "Display the contours with and without the selected contour - determines if the contour is needed."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            dst2 = contours.dst2

            dst1.SetTo(0)
            Dim indexD = contours.rcList.IndexOf(task.rcD)
            For Each rc In contours.rcList
                Dim index = contours.rcList.IndexOf(rc)
                If index = indexD Then Continue For
                dst1(rc.rect).SetTo(index + 1, rc.mask)
            Next

            Dim count As Integer
            For Each rc In contours.rcList
                If rc.pixels >= task.minCellSize Then
                    Circle(dst2, rc.maxDist, task.DotSize, task.highlight, -1, task.lineType)
                    count += 1
                End If
            Next
            labels(2) = CStr(contours.rcList.Count) + " cells found and " + CStr(count) +
                        " cells were largers than the minimum cell size..."
        End Sub
    End Class






    'Public Class XR_Contour_EdgePoints : Inherits TaskParent
    '    Dim plot As New PlotTime_Single
    '    Dim rangeVal As Integer = 3
    '    Dim contours As New XR_Contour_Finder
    '    Public Sub New()
    '        If task.lines Is Nothing Then task.lines = New Line_Basics
    '        plot.useFixedRange = True
    '        plot.max = rangeVal
    '        plot.min = -rangeVal
    '        task.gOptions.DebugSlider.Value = 50
    '        dst1 = New Mat(dst1.Size, MatType.CV_32F, 0)
    '        desc = "Find the edge points for each contour rect"
    '    End Sub
    '    Public Shared Function EdgePointOffset(ptIn As cv.Point, offset As Integer) As cv.Point
    '        Dim pt = New cv.Point(ptIn.X, ptIn.Y)
    '        If pt.X = 0 Then pt.X += offset
    '        If pt.Y = 0 Then pt.Y += offset
    '        If pt.X = 0 Then pt.X += offset
    '        If pt.Y = 0 Then pt.Y += offset
    '        If pt.X = task.workRes.Width - 1 Then pt.X -= offset
    '        If pt.Y = task.workRes.Height - 1 Then pt.Y -= offset
    '        If pt.X = task.workRes.Width - 1 Then pt.X -= offset
    '        If pt.Y = task.workRes.Height - 1 Then pt.Y -= offset
    '        Return pt
    '    End Function
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        contours.Run(src)
    '        dst0 = dst1.Clone
    '        dst2 = task.lines.dst3
    '        labels(2) = task.lines.labels(2)

    '        Dim ptList As New List(Of cv.Point)
    '        dst1.SetTo(0)
    '        Dim maxLines = 3 ' task.gOptions.DebugSlider.Value * 2
    '        For Each contour In contours.rcList
    '            Dim index = contours.rcList.IndexOf(contour)
    '            If index < 3 Then Continue For
    '            ptList.Add(New cv.Point(0, contour.rect.Y))
    '            ptList.Add(New cv.Point(contour.rect.X, 0))

    '            Dim ptIndex = ptList.Count - 1
    '            For i = 0 To 1
    '                Dim pt = ptList(ptIndex - i)
    '                dst1.Set(Of Single)(pt.Y, pt.X, index + 1)
    '                Circle(dst2, pt, task.DotSize, task.highlight, -1, task.lineType)
    '            Next
    '            If ptList.Count >= maxLines Then Exit For
    '        Next

    '        Dim distancesTop As New List(Of Integer)
    '        For x = 0 To dst1.Width - 1
    '            Dim contourIndex = dst1.Get(Of Single)(0, x)
    '            If contourIndex <> 0 Then
    '                For xx = Math.Max(0, x - rangeVal) To Math.Min(dst2.Width - 1, x + rangeVal)
    '                    Dim lastIndex = dst0.Get(Of Single)(0, xx)
    '                    If lastIndex = contourIndex Then distancesTop.Add(xx - x)
    '                Next
    '            End If
    '        Next

    '        plot.plotData = 0
    '        If distancesTop.Count > 0 Then plot.plotData = distancesTop.Average
    '        plot.Run(src)
    '        dst3 = plot.dst2

    '        labels(3) = "Top count = " + CStr(distancesTop.Count)
    '    End Sub
    'End Class






    Public Class XR_Contour_RotateRect : Inherits TaskParent
        Dim findRect As New FindMinRect_Basics
        Dim options As New Options_MinArea
        Public Sub New()
            dst2 = New Mat(dst2.Size, MatType.CV_8U, 0)
            dst1 = New Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Use minRectArea to isolate busy areas in an image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim contours = FindContoursAsArray(task.edges.dst2, RetrievalModes.Tree, ContourApproximationModes.ApproxSimple)
            Dim sortedTours As New SortedList(Of Integer, Tuple(Of RotatedRect, Integer))(New compareAllowIdenticalInteger)
            For i = 0 To contours.Length - 1
                findRect.inputContour = contours(i)
                findRect.Run(emptyMat)
                Dim rr = findRect.minRect
                If rr.BoundingRect.Width > options.minSize And rr.BoundingRect.Height > options.minSize Then
                    Dim tuple = New Tuple(Of RotatedRect, Integer)(rr, i)
                    sortedTours.Add(rr.Size.Width * rr.Size.Height, tuple)
                End If
            Next

            Dim lastDst3 = dst3.Clone
            dst2.SetTo(0)
            dst1.SetTo(0)
            For i = 0 To sortedTours.Values.Count - 1
                Dim tuple = sortedTours.Values(i)
                Rectangle_Basics.DrawRotatedRect(tuple.Item1, dst2, 255)
                DrawTour(dst2, contours(tuple.Item2).ToList, 0, task.lineWidth, LineTypes.Link4)
                DrawTour(dst1, contours(tuple.Item2).ToList, (i Mod 254) + 1, task.lineWidth, LineTypes.Link4)
            Next

            dst3 = ApplyPal(dst1, 0)
            labels(2) = "There were " + CStr(sortedTours.Count) + " contours found with width and height greater than " + CStr(options.minSize)
        End Sub
    End Class






    Public Class XR_Contour_Info : Inherits TaskParent
        Dim contours As New Contour_Finder
        Public Sub New()
            If standalone Then task.gOptions.showMyDst0.Checked = True
            desc = "Provide details about the selected contour's tourList entry."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            If standalone Then
                dst2 = contours.dst2
                labels(2) = contours.labels(2)
            End If
            If contours.rcList.Count = 0 Then Exit Sub
            task.rcD = contours.rcList.Last
            dst0 = src
            dst0(task.rcD.rect).SetTo(white, task.rcD.mask)

            Rectangle(dst2, task.rcD.rect, task.highlight, task.lineWidth)

            SetTrueText(task.rcD.displayCell(), 3)
        End Sub
    End Class







    'Public Class XR_Contour_Basics_List : Inherits TaskParent
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat(dst2.Size, MatType.CV_8U, 0)
    '    Public finder As New Contour_Finder
    '    Public options As New Options_Contours
    '    Public Sub New()
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        labels(1) = "Details for the selected contour."
    '        task.fOptions.Color8USource.SelectedItem = "EdgeLine_Basics"
    '        desc = "List retrieval mode contour finder"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        options.Run()

    '        If src.Channels <> 1 Then edgeline.Run(task.gray) Else edgeline.Run(src)

    '        finder.Run(src)

    '        rcList = finder.rcList
    '        IDMap = finder.IDMap
    '        labels(2) = CStr(rcList.Count) + " cells were found"
    '        dst2 = finder.dst2
    '        strOut = finder.strOut
    '        SetTrueText(strOut, 1)
    '    End Sub
    'End Class




    Public Class Contour_ToLine : Inherits TaskParent
        Dim contours As New Contour_Basics
        Public rcLpList As New List(Of (lp As lpData, rc As rcData))
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            desc = "Cursor.ai: Connect each contour to the line that shares the most points"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            ' Build a CV_8U map of lines: pixel value = line list index + 1
            dst0.SetTo(0)
            For i = 0 To task.lines.lpList.Count - 1
                Dim lp = task.lines.lpList(i)
                Line(dst0, lp.p1, lp.p2, i + 1, task.lineWidth)
            Next

            contours.Run(src)
            dst2 = contours.dst2
            labels(2) = contours.labels(2)

            ' For each contour, find the line with the most points in common
            rcLpList.Clear()
            For Each rc In contours.rcList
                Dim lineIndexes As New List(Of Integer)
                Dim hits As New List(Of Integer)
                For Each pt In rc.contour
                    Dim lineIndex = dst0.Get(Of Byte)(pt.Y, pt.X) - 1
                    If lineIndex >= 0 Then
                        Dim countIndex = lineIndexes.IndexOf(lineIndex)
                        If countIndex >= 0 Then
                            hits(countIndex) += 1
                        Else
                            lineIndexes.Add(lineIndex)
                            hits.Add(1)
                        End If
                    End If
                Next

                If hits.Count > 0 Then
                    Dim best = hits.IndexOf(hits.Max)
                    Dim lp = task.lines.lpList(lineIndexes(best))
                    rcLpList.Add((lp, rc))
                End If
            Next

            dst3.SetTo(0)
            For i = 0 To rcLpList.Count - 1
                Line(dst3, rcLpList(i).lp.p1, rcLpList(i).lp.p2, task.highlight, task.lineWidth)
                DrawTour(dst3, rcLpList(i).rc.contoursEx, task.highlight, task.lineWidth, task.lineType)
            Next
            labels(3) = CStr(rcLpList.Count) + " contour/line connections"

            If standaloneTest() And heartbeatX() Then
                Dim index = Math.Abs(task.gOptions.DebugSlider.Value)
                dst1.SetTo(0)
                If index < rcLpList.Count Then
                    Dim rc = rcLpList(index).rc
                    Dim lp = rcLpList(index).lp
                    Line(dst1, lp.p1, lp.p2, red, task.lineWidth + 1, task.lineType)
                    strOut = rc.displayCell
                Else
                    strOut = "No cell with that index..."
                End If
            End If
        End Sub
    End Class





    Public Class Contour_ToLineCenter : Inherits TaskParent
        Dim contours As New Contour_Basics
        Public rcLpList As New List(Of (lp As lpData, rc As rcData))
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            If standalone Then task.gOptions.showMyDst1.Checked = True
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            desc = "Cursor.ai: Find the contour for a line overlapping the contour points"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            dst2 = contours.dst2
            labels(2) = contours.labels(2)

            dst0.SetTo(0)
            For Each rc In contours.rcList
                DrawTour(dst0, rc.contour, rc.ID, task.lineWidth, task.lineType)
            Next

            rcLpList.Clear()
            For Each lp In task.lines.lpList
                Dim index = dst0.Get(Of Byte)(lp.ptCenter.Y, lp.ptCenter.X)
                If index = 0 Then Continue For

                ' Keep only lines that touch this contour's boundary
                Dim touches As Boolean = False
                Dim steps = Math.Max(CInt(lp.length), 1)
                For s = 0 To steps
                    Dim t = s / steps
                    Dim x = CInt(Math.Round(lp.p1.X + (lp.p2.X - lp.p1.X) * t))
                    Dim y = CInt(Math.Round(lp.p1.Y + (lp.p2.Y - lp.p1.Y) * t))
                    If dst0.Get(Of Byte)(y, x) = index Then
                        touches = True
                        Exit For
                    End If
                Next

                If touches Then rcLpList.Add((lp, contours.rcList(index - 1)))
            Next

            labels(3) = CStr(rcLpList.Count) + " line/contour connections"

            If standaloneTest() Then
                Dim index = Math.Abs(task.gOptions.DebugSlider.Value)
                dst3.SetTo(0)
                If index < rcLpList.Count Then
                    Dim rc = rcLpList(index).rc
                    Dim lp = rcLpList(index).lp
                    DrawTour(dst3, rc.contour, white, task.lineWidth, task.lineType)
                    Line(dst3, lp.p1, lp.p2, red, task.lineWidth + 1, task.lineType)
                    strOut = rc.displayCell
                Else
                    strOut = "No cell with that index..."
                End If
                SetTrueText(strOut, 3)
            End If
        End Sub
    End Class





    Public Class Contour_ToLineOverlaps : Inherits TaskParent
        Dim contours As New Contour_Basics
        Public rcLpList As New List(Of (lp As lpData, rc As rcData))
        Public Sub New()
            If task.lines Is Nothing Then task.lines = New Line_Basics
            dst0 = New cv.Mat(dst0.Size, cv.MatType.CV_8U, 0)
            dst1 = New cv.Mat(dst1.Size, cv.MatType.CV_8U, 0)
            desc = "Cursor.ai: Connect each line to the contour containing the lines center point"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            contours.Run(src)
            dst2 = contours.dst2
            labels(2) = contours.labels(2)

            ' Build a CV_8U map of contours: pixel value = rc.ID
            dst0.SetTo(0)
            For Each rc In contours.rcList
                DrawTour(dst0, rc.contour, rc.ID, -1, task.lineType)
            Next

            ' Outline map - used to require the line actually touches the contour
            dst1.SetTo(0)
            For Each rc In contours.rcList
                DrawTour(dst1, rc.contour, rc.ID, Math.Max(task.lineWidth, 2), task.lineType)
            Next

            rcLpList.Clear()
            For Each lp In task.lines.lpList
                Dim cx = CInt(lp.ptCenter.X)
                Dim cy = CInt(lp.ptCenter.Y)
                If cx < 0 OrElse cy < 0 OrElse cx >= dst0.Width OrElse cy >= dst0.Height Then Continue For

                Dim index = dst0.Get(Of Byte)(cy, cx)
                If index = 0 OrElse index > contours.rcList.Count Then Continue For

                ' Keep only lines that touch this contour's boundary
                Dim touches As Boolean = False
                Dim steps = Math.Max(CInt(lp.length), 1)
                For s = 0 To steps
                    Dim t = s / steps
                    Dim x = CInt(Math.Round(lp.p1.X + (lp.p2.X - lp.p1.X) * t))
                    Dim y = CInt(Math.Round(lp.p1.Y + (lp.p2.Y - lp.p1.Y) * t))
                    If x >= 0 AndAlso y >= 0 AndAlso x < dst1.Width AndAlso y < dst1.Height Then
                        If dst1.Get(Of Byte)(y, x) = index Then
                            touches = True
                            Exit For
                        End If
                    End If
                Next

                If touches Then rcLpList.Add((lp, contours.rcList(index - 1)))
            Next

            labels(3) = CStr(rcLpList.Count) + " line/contour connections"

            If standaloneTest() Then
                Dim index = Math.Abs(task.gOptions.DebugSlider.Value)
                dst3.SetTo(0)
                If index < rcLpList.Count Then
                    Dim rc = rcLpList(index).rc
                    Dim lp = rcLpList(index).lp
                    DrawTour(dst3, rc.contour, white, task.lineWidth, task.lineType)
                    Line(dst3, lp.p1, lp.p2, red, task.lineWidth + 1, task.lineType)
                    strOut = rc.displayCell
                Else
                    strOut = "No cell with that index..."
                End If
                SetTrueText(strOut, 3)
            End If
        End Sub
    End Class




    'Public Class XR_Contour_Finder : Inherits TaskParent
    '    Public classCount As Integer
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat(task.workRes, MatType.CV_8U, 0)
    '    Public sortContours As New XR_Contour_SortTmp
    '    Dim edges As New Edge_Basics
    '    Dim options As New Options_Contours
    '    Public Sub New()
    '        labels(3) = "Input to OpenCV's FindContours"
    '        desc = "General purpose contour finder"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        options.Run()

    '        edges.Run(task.gray)
    '        dst3 = edges.IDMap

    '        Dim mode = options.options2.ApproximationMode
    '        If options.retrievalMode = RetrievalModes.FloodFill Then
    '            Dim dst As New Mat(task.workRes, MatType.CV_8U, 0)
    '            dst3.ConvertTo(dst, MatType.CV_32SC1)
    '            FindContours(dst, sortContours.allContours, Nothing, RetrievalModes.FloodFill, mode)
    '        Else
    '            FindContours(dst3, sortContours.allContours, Nothing, options.retrievalMode, mode)
    '        End If

    '        If sortContours.allContours.Length <= 1 Then Exit Sub

    '        sortContours.Run(src)

    '        rcList = sortContours.rcList
    '        IDMap = sortContours.IDMap
    '        labels(2) = sortContours.labels(2)
    '        dst2 = sortContours.dst2

    '        classCount = rcList.Count

    '        labels(2) = CStr(rcList.Count) + " contours were found"
    '    End Sub
    'End Class






    'Public Class XR_Contour_SortTmp : Inherits TaskParent
    '    Public allContours As cv.Point()()
    '    Public rcList As New List(Of rcData)
    '    Public IDMap As New Mat(task.workRes, MatType.CV_8U, 0)
    '    Dim edges As New Edge_Basics
    '    Public Sub New()
    '        dst1 = New Mat(dst1.Size, MatType.CV_8U, 0)
    '        desc = "Sort the contours by size and prepare a contour map"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        edges.Run(task.gray)
    '        allContours = Contour_Finder.buildContours(edges.IDMap)

    '        Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalInteger)
    '        Dim tmp As New Mat(task.workRes, MatType.CV_8U, 0)
    '        dst1.SetTo(0)
    '        For Each ptArray In allContours
    '            Dim rc As New rcData With {.pixels = ContourArea(ptArray)}
    '            If rc.pixels < 5 Then Continue For
    '            rc.contour = New List(Of cv.Point)(ptArray)
    '            If rc.pixels > task.color.Total * 3 / 4 Then Continue For ' toss this contour - it covers everything...

    '            rc.rect = Contour_Core.buildRect(ptArray)
    '            If rc.rect.Width = 0 Or rc.rect.Height = 0 Then Continue For

    '            tmp(rc.rect).SetTo(0)
    '            Dim listOfPoints = New List(Of List(Of cv.Point))({ptArray.ToList})
    '            DrawContours(tmp, listOfPoints, 0, New Scalar(sortList.Count), -1, LineTypes.Link8)
    '            Threshold(tmp(rc.rect), rc.mask, 0, 255, ThresholdTypes.Binary)
    '            rc.depthAvg = Mean(task.pcSplit(2)(rc.rect), task.depthmask(rc.rect))(0)
    '            rc.maxDist = rc.buildMaxDist(rc.mask)
    '            rc.ID = sortList.Count + 1
    '            If rc.pixels < task.minCellSize Then rc.ID = 0
    '            sortList.Add(rc.pixels, rc)
    '            dst1(rc.rect).SetTo(rc.ID, rc.mask)
    '        Next
    '        If heartbeatLTX() Then IDMap = dst1.Clone

    '        Dim rcLastList As New List(Of rcData)(rcList)
    '        Dim idMapLast = IDMap.Clone

    '        dst2.SetTo(0)
    '        rcList.Clear()
    '        dst1.SetTo(0)
    '        IDMap.SetTo(0)
    '        For i = sortList.Values.Count - 1 To 0 Step -1
    '            Dim rc = sortList.Values(i)
    '            Dim idLast = CInt(idMapLast.Get(Of Integer)(rc.maxDist.Y, rc.maxDist.X))
    '            For Each rcLast In rcLastList
    '                If idLast = rcLast.index And idLast > 0 Then
    '                    rc.age = rcLast.age + 1
    '                    Exit For
    '                End If
    '            Next

    '            rcList.Add(rc)
    '            IDMap(rc.rect).SetTo(rc.ID, rc.mask)
    '            dst1(rc.rect).SetTo(rc.ID Mod 255, rc.mask)
    '        Next

    '        dst2 = ApplyPal(dst1, 0)
    '        Dim matched As Integer
    '        For Each tour In rcList
    '            If tour.age > 1 Then matched += 1
    '        Next

    '        If heartbeatX() Then
    '            labels(2) = "Matched " + CStr(matched) + "/" + CStr(rcList.Count) + " contours to the previous generation"
    '        End If
    '    End Sub
    'End Class




    Public Class Contour_Sort : Inherits TaskParent
        Public allContours As cv.Point()()
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(task.workRes, MatType.CV_8U, 0)
        Public Sub New()
            dst1 = New cv.Mat(task.workRes, cv.MatType.CV_8U, 0)
            desc = "Create a list of rcData cells from the contour data."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone Then
                Static edges As New Edge_Basics
                edges.Run(task.gray)
                FindContours(edges.dst2, allContours, Nothing, RetrievalModes.List,
                             ContourApproximationModes.ApproxTC89KCOS)
            End If

            Dim sortList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalInteger)
            Dim tmp As New Mat(task.workRes, MatType.CV_8U, 0)
            dst1.SetTo(0)
            For Each ptArray In allContours
                Dim rc As New rcData With {.pixels = ContourArea(ptArray)}
                If rc.pixels < 5 Then Continue For
                rc.contour = New List(Of cv.Point)(ptArray)
                If rc.pixels > task.color.Total * 3 / 4 Then Continue For ' toss this contour - it covers everything...

                rc.rect = Contour_Core.buildRect(ptArray)
                If rc.rect.Width = 0 Or rc.rect.Height = 0 Then Continue For

                tmp(rc.rect).SetTo(0)
                Dim listOfPoints = New List(Of List(Of cv.Point))({ptArray.ToList})
                DrawContours(tmp, listOfPoints, 0, New Scalar(sortList.Count), -1, LineTypes.Link8)
                Threshold(tmp(rc.rect), rc.mask, 0, 255, ThresholdTypes.Binary)
                rc.depthAvg = Mean(task.pcSplit(2)(rc.rect), task.depthmask(rc.rect))(0)
                rc.maxDist = rcData.buildMaxDist(rc.mask, rc.rect)
                rc.ID = sortList.Count + 1
                If rc.pixels < task.minCellSize Then rc.ID = 0
                sortList.Add(rc.pixels, rc)
                dst1(rc.rect).SetTo(rc.ID, rc.mask)
            Next
            If heartbeatLTX() Then IDMap = dst1.Clone

            rcList = New List(Of rcData)(sortList.Values)
            For Each rc In rcList
                Dim index = IDMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
                dst1(rc.rect).SetTo(index, rc.mask)
            Next

            dst2 = ApplyPal(dst1, 0)

            If heartbeatX() Then labels(2) = CStr(rcList.Count) + " cells found"
        End Sub
    End Class




    Public Class Contour_Finder : Inherits TaskParent
        Public rcList As New List(Of rcData)
        Public IDMap As New Mat(task.workRes, MatType.CV_8U, 0)
        Public contourSort As New Contour_Sort
        Dim edges As New Edge_Basics
        Dim options As New Options_Contours
        Public Sub New()
            labels(3) = "Input to OpenCV's FindContours"
            desc = "General purpose contour finder"
        End Sub
        Public Shared Function buildContours(input As Mat) As cv.Point()()
            Static options As New Options_Contours
            options.Run()

            Dim mm = GetMinMax(input)
            If mm.maxVal < 255 Then input = (input - mm.minVal) * 255 / (mm.maxVal - mm.minVal)

            Dim allContours As cv.Point()() = Nothing

            Dim mode = options.options2.ApproximationMode
            If options.retrievalMode = RetrievalModes.FloodFill Then
                Dim dst As New Mat(task.workRes, MatType.CV_8U, 0)
                input.ConvertTo(dst, MatType.CV_32SC1)
                FindContours(dst, allContours, Nothing, RetrievalModes.FloodFill, mode)
            Else
                FindContours(input, allContours, Nothing, options.retrievalMode, mode)
            End If
            Return allContours
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            edges.Run(task.gray)

            Dim mode = options.options2.ApproximationMode
            If options.retrievalMode = RetrievalModes.FloodFill Then
                Dim dst As New Mat(task.workRes, MatType.CV_8U, 0)
                edges.dst2.ConvertTo(dst, MatType.CV_32SC1)
                FindContours(dst, contourSort.allContours, Nothing, RetrievalModes.FloodFill, mode)
            Else
                FindContours(edges.dst2, contourSort.allContours, Nothing, options.retrievalMode, mode)
            End If

            If contourSort.allContours.Length <= 1 Then Exit Sub

            contourSort.Run(src)
            rcList = New List(Of rcData)(contourSort.rcList)

            IDMap = contourSort.IDMap
            labels(2) = contourSort.labels(2)
            dst2 = contourSort.dst2
        End Sub
    End Class





    Public Class Contour_Largest : Inherits TaskParent
        Dim options As New Options_Contours
        Public Sub New()
            desc = "Use Linq to find the largest contour."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            Dim contours()() As Point = Nothing
            Dim hierarchy() As HierarchyIndex = Nothing

            dst1 = task.color8U.dst2.Clone
            dst1 *= 255 / task.color8U.classCount
            dst1.SetTo(0, task.noDepthMask)
            Rectangle(dst1, New cv.Rect(0, 0, dst1.Width, dst1.Height), black, task.lineWidth)

            cv.Cv2.FindContours(dst1, contours, hierarchy, RetrievalModes.External,
                                ContourApproximationModes.ApproxSimple)

            Dim largestContour As Point() = contours.OrderByDescending(Function(c) Cv2.ContourArea(c)).
                                                     FirstOrDefault()

            dst2 = src.Clone
            DrawTour(dst2, largestContour.ToList, task.highlight, task.lineWidth)
        End Sub
    End Class




    Public Class Contour_LargestSimple : Inherits TaskParent
        Public bestContour As New List(Of cv.Point)
        Public allContours As cv.Point()()
        Public options As New Options_Contours
        Dim rotatedRect As New Rectangle_Rotated
        Public Sub New()
            labels = {"", "", "Input to FindContours", "Largest single contour in the input image."}
            desc = "Create a mask from the largest contour of the input."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If standaloneTest() Then
                If heartbeatX() Then
                    rotatedRect.Run(src)
                    dst0 = rotatedRect.dst2
                    dst2 = ApplyPal(dst0, 0)
                End If
            Else
                dst0 = src
            End If

            If dst0.Channels() <> 1 Then CvtColor(dst0, dst0, ColorConversionCodes.BGR2GRAY)
            If options.retrievalMode = RetrievalModes.FloodFill Then
                dst0.ConvertTo(dst1, MatType.CV_32SC1)
                FindContours(dst1, allContours, Nothing, options.retrievalMode, options.ApproximationMode)
                dst1.ConvertTo(dst3, MatType.CV_8UC1)
            Else
                FindContours(dst0, allContours, Nothing, options.retrievalMode, options.ApproximationMode)
            End If

            Dim maxCount As Integer, maxIndex As Integer
            If allContours.Length = 0 Then Exit Sub
            For i = 0 To allContours.Length - 1
                Dim len = CInt(allContours(i).Length)
                If len > maxCount Then
                    maxCount = len
                    maxIndex = i
                End If
            Next
            bestContour = allContours(maxIndex).ToList
            If standaloneTest() Then
                dst3.SetTo(0)
                If maxIndex >= 0 And maxCount >= 2 Then
                    DrawTour(dst3, allContours(maxIndex).ToList, white)
                End If
            End If
        End Sub
    End Class





    Public Class Contour_Depth : Inherits TaskParent
        Dim contours As New Contour_LargestSimple
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public classCount As Integer
        Public Sub New()
            desc = "Create contours for each tier of the depth "
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim numRegions = 10
            Dim depthPerRegion As Integer = task.MaxZmeters / numRegions

            Dim rcMapLast = IDMap.Clone

            classCount = 1
            IDMap.SetTo(0)
            Dim sortlist As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim regMat As New Mat
            For i = 0 To numRegions - 1
                Dim upperBound = (i + 1) * depthPerRegion
                Dim lowerBound = i * depthPerRegion
                If i = numRegions - 1 Then upperBound = task.MaxZmeters
                InRange(task.pcSplit(2), lowerBound, upperBound, regMat)
                contours.Run(regMat)
                Dim rect As cv.Rect = BoundingRect(contours.bestContour)
                If rect.TopLeft.X = 0 And rect.TopLeft.Y = 0 Then Continue For
                For Each tour In contours.allContours
                    DrawTour(IDMap, tour.ToList, classCount, -1)
                    Dim rc = New rcData(IDMap(rect), rect, classCount) With {.ID = classCount}
                    If rc.pixels >= 70 Then
                        sortlist.Add(rc.pixels, rc)
                        classCount += 1
                    End If
                Next
            Next

            rcList.Clear()
            rcList.Add(New rcData)
            IDMap.SetTo(0)
            For Each rc In sortlist.Values
                rc.index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
            Next

            dst2 = ApplyPal(IDMap)
            For Each rc In rcList
                If rc.ID = 0 Then Continue For
                Circle(dst2, rc.maxDist, task.DotSize, task.highlight, -1)
            Next

            dst3.SetTo(0)
            For i = 0 To Math.Min(10, rcList.Count) - 1
                Rectangle(dst3, rcList(i).rect, task.highlight, task.lineWidth)
            Next
            labels(2) = "Cells found: " + CStr(rcList.Count)
        End Sub
    End Class






    Public Class Contour_Core : Inherits TaskParent
        Implements IDisposable
        Public rcList As New List(Of rcData)
        Public IDMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Public indexMap As New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
        Dim options As New Options_Contours
        Dim allContours As cv.Point()()
        Public Sub New()
            OptionParent.findRadio("FloodFill").Checked = True
            task.fOptions.EdgeMethods.SelectedItem = "EdgeLine_Basics"
            desc = "General purpose contour finder"
        End Sub
        Public Shared Function buildRect(ptList As cv.Point()) As cv.Rect
            Dim minX As Integer = ptList.Min(Function(p) p.X)
            Dim maxX As Integer = ptList.Max(Function(p) p.X)
            Dim minY As Integer = ptList.Min(Function(p) p.Y)
            Dim maxY As Integer = ptList.Max(Function(p) p.Y)
            Return ValidateRect(New cv.Rect(minX, minY, maxX - minX, maxY - minY))
        End Function
        ' FloodFill/CComp can read a 32-bit label map. External/List/Tree cannot — they treat every
        ' non-zero pixel as one blob, and EdgeLine's 255 frame welds every cell that touches the border.
        Private Shared Function retrieveContours(input As Mat, retrieval As RetrievalModes,
                                          approx As ContourApproximationModes) As cv.Point()()
            Dim contours As cv.Point()() = Nothing
            If retrieval = RetrievalModes.FloodFill OrElse retrieval = RetrievalModes.CComp Then
                Dim labels32s As New Mat
                input.ConvertTo(labels32s, MatType.CV_32SC1)
                FindContours(labels32s, contours, Nothing, retrieval, approx)
                If contours Is Nothing Then Return Nothing
                Return contours
            End If

            Dim work = input.Clone()
            Dim border = If(work.Width >= 1280, 4, 2)
            Rectangle(work, New cv.Rect(0, 0, work.Width - 1, work.Height - 1), Scalar.All(0), border)

            Dim histogram As New Mat
            CalcHist({work}, {0}, New Mat, histogram, 1, {256}, {New Rangef(0, 256)})
            Dim bins(255) As Single
            histogram.GetArray(Of Single)(bins)

            Dim foundList As New List(Of cv.Point())
            Dim mask As New Mat
            For id = 1 To 255
                If bins(id) < 5 Then Continue For
                InRange(work, id, id, mask)
                Dim found As cv.Point()() = Nothing
                FindContours(mask, found, Nothing, retrieval, approx)
                If found Is Nothing Then Continue For
                For Each c In found
                    foundList.Add(c)
                Next
            Next
            Return foundList.ToArray()
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            If src.Type = MatType.CV_8U Then
                dst3 = src
            Else
                dst3 = task.color8U.dst2
                labels(3) = task.color8U.labels(2)
            End If

            allContours = retrieveContours(dst3, options.retrievalMode, options.options2.ApproximationMode)

            If allContours Is Nothing OrElse allContours.Length = 0 Then Exit Sub

            Dim sortedList As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)
            Dim tourMat As New Mat(task.workRes, MatType.CV_8U, 0)
            For Each ptArray In allContours
                If ptArray.Length < 10 Then Continue For
                Dim rc As New rcData With {.pixels = ContourArea(ptArray)}
                If rc.pixels < 5 Then Continue For
                rc.contour = New List(Of cv.Point)(ptArray)
                If rc.pixels > task.color.Total * 3 / 4 Then Continue For ' toss this contour - it covers everything...

                rc.rect = buildRect(ptArray)
                If rc.rect.Width = 0 Or rc.rect.Height = 0 Then Continue For
                If rc.rect.Width >= dst2.Width - 1 And rc.rect.Height >= dst2.Height - 1 Then Continue For
                tourMat(rc.rect).SetTo(0)
                Dim listOfPoints = New List(Of List(Of cv.Point))({ptArray.ToList})
                DrawContours(tourMat, listOfPoints, 0, New Scalar(sortedList.Count + 1), -1, LineTypes.Link8)
                Threshold(tourMat(rc.rect), rc.mask, 0, 255, ThresholdTypes.Binary)
                rc.maxDist = rcData.buildMaxDist(rc.mask, rc.rect)
                sortedList.Add(rc.pixels, rc)
            Next

            Dim rcListLast As New List(Of rcData)(rcList)

            dst2.SetTo(0)
            rcList.Clear()
            IDMap.SetTo(0)
            For i = 0 To sortedList.Count - 1
                Dim rc = sortedList.Values(i)
                rc.ID = i + 1
                rc.index = rcList.Count
                rcList.Add(rc)
                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
                indexMap(rc.rect).SetTo(rc.index, rc.mask)
            Next

            dst2 = ApplyPal(IDMap, 0)

            If heartbeatX() Then labels(2) = CStr(rcList.Count) + " contours were found"
        End Sub
    End Class




    Public Class Contour_Irregular : Inherits TaskParent
        Public contours As New List(Of rcData)
        Public Sub New()
            If task.redCloud Is Nothing Then task.redCloud = New RedCloud_Basics
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            desc = "Find the uneven contours"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Dim sortedList As New SortedList(Of Single, rcData)(New compareAllowIdenticalSingleInverted)
            For Each rc In task.redCloud.rcList
                sortedList.Add(CountNonZero(Not rc.mask), rc)
            Next

            contours.Clear()
            dst3.SetTo(0)
            For Each rc In sortedList.Values
                dst3(rc.rect).SetTo(rc.ID, rc.mask)
                contours.Add(rc)
                If contours.Count >= 10 Then Exit For
            Next

            dst2 = ApplyPal(dst3)
        End Sub
    End Class




    Public Class Contour_DepthMask : Inherits TaskParent
        Public Sub New()
            dst2 = New cv.Mat(dst2.Size, cv.MatType.CV_8U, 0)
            labels(3) = "The contents of dst2 after applyPal."
            desc = "Find contours in the depth mask and draw them filled."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_8U Then src = task.depthmask

            Dim allContours As cv.Point()() = Nothing
            FindContours(src, allContours, Nothing, RetrievalModes.External, ContourApproximationModes.ApproxSimple)

            Dim contourlist As New List(Of List(Of cv.Point))
            For i = 0 To allContours.Length - 1
                If allContours(i).Length > 20 Then contourlist.Add(allContours(i).ToList)
            Next

            dst2.SetTo(0)
            For i = 0 To contourlist.Count - 1
                DrawContours(dst2, contourlist, i, New Scalar((i Mod 255) + 1), -1)
            Next
            dst2.SetTo(0, Not task.depthmask) ' restore the holes but now mask contains only connected depth...

            If standaloneTest() Then dst3 = ApplyPal(dst2, 0)
            If heartbeatX() Then labels(2) = CStr(contourlist.Count) + " filled depth-mask contours."
        End Sub
    End Class

End Namespace