Imports System.Runtime.InteropServices : Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class MSER_Basics : Inherits TaskParent
        Dim options As New Options_MSER
        Dim mser As MSER
        Dim regions()() As cv.Point
        Dim boxList As New List(Of cv.Rect)
        Dim boxes() As cv.Rect
        Public Sub New()
            options.Run()
            labels(3) = "Bounding boxes for the same regions"
            mser = OpenDetector()
            dst1 = New cv.Mat(dst2.Size, MatType.CV_8U, 0)
            desc = "Cursor.ai: Find maximally stable extremal regions with OpenCvSharp MSER."
        End Sub
        Private Function OpenDetector() As MSER
            Dim minArea = Math.Max(1, options.minArea)
            Dim maxArea = Math.Max(minArea + 1, options.maxArea)
            Dim detector = MSER.Create(options.delta, minArea, maxArea, options.maxVariation, options.minDiversity,
                                       options.maxEvolution, options.areaThreshold, options.minMargin, options.edgeBlurSize)
            detector.Pass2Only = options.pass2Setting <> 0
            Return detector
        End Function
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            If src Is Nothing OrElse src.Empty Then Exit Sub
            If task.optionsChanged Then
                mser.Dispose()
                mser = OpenDetector()
            End If

            Dim input = src
            If options.graySetting AndAlso src.Channels() <> 1 Then input = task.gray

            mser.DetectRegions(input, regions, boxes)

            Dim ids(input.Rows * input.Cols - 1) As Byte
            boxList.Clear()
            If regions IsNot Nothing Then
                Dim order = Enumerable.Range(0, regions.Length).OrderByDescending(Function(i) regions(i).Length)
                Dim index As Integer = 1
                For Each regionIndex In order
                    Dim pts = regions(regionIndex)
                    If pts Is Nothing OrElse pts.Length = 0 Then Continue For
                    Dim grayByte = CByte((index Mod 254) + 1)
                    Dim val = dst1.Get(Of Byte)(pts(0).Y, pts(0).X)
                    If val <> 0 Then grayByte = val
                    For Each pt In pts
                        If pt.X < 0 OrElse pt.Y < 0 OrElse pt.X >= input.Cols OrElse pt.Y >= input.Rows Then Continue For
                        ids(pt.Y * input.Cols + pt.X) = grayByte
                    Next
                    index += 1
                    boxList.Add(boxes(regionIndex))
                Next
            End If

            Marshal.Copy(ids, 0, dst1.Data, ids.Length)
            dst2 = ApplyPal(dst1, 0)

            dst3 = src.Clone
            For Each box In boxList
                Rectangle(dst3, box, task.highlight, task.lineWidth)
            Next
            labels(2) = boxes.Length.ToString("000") + " MSER regions found but only displaying top  " + CStr(boxList.Count)
        End Sub
        Protected Overrides Sub Finalize()
            If mser IsNot Nothing Then mser.Dispose()
        End Sub
    End Class


    '    ' https://github.com/opencv/opencv/blob/master/samples/cpp/detect_mser.cpp
    '    Public Class MSER_Basics : Inherits TaskParent
    '        Dim detect As New MSER_CPP
    '        Public Sub New()
    '            If task.redC Is Nothing Then task.redC = New RedC_Basics
    '            labels(3) = "MSER (Maximally Stable Extremal Region) output that is input to RedColor."
    '            desc = "Create cells for each region in MSER (Maximally Stable Extremal Region) output"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            detect.Run(src)
    '            CvtColor(detect.dst2, dst3, ColorConversionCodes.BGR2GRAY)
    '            task.redC.Run(src)
    '            dst2 = task.redC.dst2
    '            labels(2) = task.redC.labels(2)
    '        End Sub
    '    End Class





    '    Public Class XR_MSER_Basics1 : Inherits TaskParent
    '        Dim detect As New MSER_CPP
    '        Public mserCells As New List(Of rcData)
    '        Public floodPoints As New List(Of cv.Point)
    '        Public Sub New()
    '            If task.redC Is Nothing Then task.redC = New RedC_Basics
    '            desc = "Create cells for each region in MSER (Maximally Stable Extremal Region) output"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            dst3 = task.redC.dst2
    '            labels(3) = task.redC.labels(2)

    '            detect.Run(src)
    '            Dim boxInput = New List(Of cv.Rect)(detect.boxes)
    '            Dim boxes As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
    '            For i = 0 To boxInput.Count - 1
    '                Dim r = boxInput(i)
    '                boxes.Add(r.Width * r.Height, i)
    '            Next
    '            floodPoints = New List(Of cv.Point)(detect.floodPoints)

    '            Dim sortedCells As New SortedList(Of Integer, rcData)(New compareAllowIdenticalIntegerInverted)

    '            Dim matched As New List(Of Integer)

    '            CvtColor(detect.dst2, dst0, ColorConversionCodes.BGR2GRAY)
    '            For i = 0 To boxes.Count - 1
    '                Dim index = boxes.ElementAt(i).Value
    '                Dim rc As New rcData With {.rect = boxInput(index), .Index = index}
    '                Dim val = dst0.Get(Of Byte)(floodPoints(index).Y, floodPoints(index).X)
    '                InRange(dst0(rc.rect), val, val, rc.mask)
    '                rc.pixels = detect.maskCounts(index)

    '                rc.contour = ContourBuild(rc.mask)
    '                DrawTour(rc.mask, rc.contoursEx, 255, -1)

    '                Dim indexLast = task.redC.IDMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
    '                If indexLast <> 0 And indexLast < task.redC.rcList.Count Then
    '                    Dim lrc = task.redC.rcList(indexLast)
    '                    matched.Add(indexLast)
    '                End If

    '                If rc.pixels > 0 Then sortedCells.Add(rc.pixels, rc)
    '            Next

    '            task.redC.rcList = New List(Of rcData)(sortedCells.Values)

    '            labels(2) = CStr(task.redC.rcList.Count) + " cells were identified and " + CStr(matched.Count) + " were matched."
    '        End Sub
    '    End Class





    '    Public Class XR_MSER_Basics2 : Inherits TaskParent
    '        Dim detect As New MSER_CPP
    '        Dim IDMap As New Mat(dst2.Size(), MatType.CV_8U, 0)
    '        Public Sub New()
    '            dst1 = New Mat(dst1.Size(), MatType.CV_8U, 0)
    '            desc = "Create cells for each region in MSER output"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            detect.Run(src)

    '            Dim boxInput = New List(Of cv.Rect)(detect.boxes)
    '            Dim boxes As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
    '            For i = 0 To boxInput.Count - 1
    '                Dim r = boxInput(i)
    '                boxes.Add(r.Width * r.Height, i)
    '            Next

    '            Dim rclist As New List(Of rcData)({New rcData})
    '            dst1.SetTo(0)
    '            dst2.SetTo(0)
    '            Dim lastMap = IDMap.Clone
    '            IDMap.SetTo(0)
    '            Dim matchCount As Integer
    '            Dim floodPoints = New List(Of cv.Point)(detect.floodPoints)
    '            For i = 0 To floodPoints.Count - 1
    '                Dim rc As New rcData
    '                Dim val = dst3.Get(Of Byte)(floodPoints(i).Y, floodPoints(i).X)
    '                rc.rect = boxInput(boxes.ElementAt(i).Value)
    '                InRange(dst3(rc.rect), val, val, rc.mask)
    '                dst1(rc.rect).SetTo(rc.ID, rc.mask)
    '                rc.pixels = detect.maskCounts(i)
    '                rc.ID = i ' detect.dst0.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)
    '                Dim indexLast = lastMap.Get(Of Byte)(rc.maxDist.Y, rc.maxDist.X)

    '                Dim color = task.scalarColors(i Mod 255)
    '                If indexLast <> 0 Then matchCount += 1

    '                IDMap(rc.rect).SetTo(rc.ID, rc.mask)
    '                rclist.Add(rc)
    '            Next

    '            dst2 = ApplyPal(IDMap, 0)

    '            labels(2) = detect.labels(2) + " and " + CStr(matchCount) + " were matched to the previous frame"
    '        End Sub
    '    End Class





    '    Public Class XR_MSER_Basics3 : Inherits TaskParent
    '        Dim detect As New MSER_CPP
    '        Dim displaycount As Integer
    '        Public Sub New()
    '            desc = "Create cells for each region in MSER output"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            detect.Run(src)

    '            Dim boxInput = New List(Of cv.Rect)(detect.boxes)
    '            Dim boxes As New SortedList(Of Integer, cv.Rect)(New compareAllowIdenticalIntegerInverted)
    '            For i = 0 To boxInput.Count - 1
    '                Dim r As cv.Rect = boxInput(i)
    '                boxes.Add(r.Width * r.Height, r)
    '            Next

    '            dst3 = src
    '            For i = 0 To boxes.Count - 1
    '                Dim r = boxes.ElementAt(i).Value
    '                Rectangle(dst3, r, task.highlight, task.lineWidth)
    '                If i >= displaycount Then Exit For
    '            Next

    '            If heartbeatX() Then
    '                labels(2) = "Displaying the largest " + CStr(displaycount) + " rectangles out of " + CStr(boxes.Count) + " found"
    '                ' displaycount += 1
    '                If displaycount >= boxes.Count Then displaycount = 0
    '            End If
    '        End Sub
    '    End Class




    '    'https://github.com/opencv/opencv/blob/master/samples/cpp/detect_mser.cpp
    '    Public Class MSER_Detect : Inherits TaskParent
    '        Implements IDisposable
    '        Public boxes As New List(Of cv.Rect)
    '        Public options As New Options_MSER
    '        Public classCount As Integer
    '        Public Sub New()
    '            desc = "Cursor.ai: Run the core MSER (Maximally Stable Extremal Region) algorithm"
    '        End Sub
    '        Public Shared Function DetectMSERLike(src As Mat,
    '                               Optional minArea As Integer = 60,
    '                               Optional maxArea As Integer = 5000,
    '                               Optional stabilityThreshold As Double = 0.25) As List(Of cv.Rect)

    '            Dim gray As New Mat()
    '            If src.Channels() = 3 Then
    '                Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY)
    '            Else
    '                gray = src.Clone()
    '            End If

    '            Dim regions As New List(Of cv.Rect)
    '            Dim prevAreas As New Dictionary(Of Integer, Integer)

    '            For t As Integer = 0 To 255 Step 5
    '                Dim bin As New Mat()
    '                Cv2.Threshold(gray, bin, t, 255, ThresholdTypes.Binary)

    '                Dim labels As New Mat()
    '                Dim stats As New Mat()
    '                Dim centroids As New Mat()

    '                Dim count As Integer = Cv2.ConnectedComponentsWithStats(bin, labels, stats, centroids)

    '                For i = 1 To count - 1
    '                    Dim area As Integer = stats.Get(Of Integer)(i, ConnectedComponentsTypes.Area)
    '                    If area < minArea OrElse area > maxArea Then Continue For

    '                    Dim rect As New cv.Rect(
    '                    stats.Get(Of Integer)(i, ConnectedComponentsTypes.Left),
    '                    stats.Get(Of Integer)(i, ConnectedComponentsTypes.Top),
    '                    stats.Get(Of Integer)(i, ConnectedComponentsTypes.Width),
    '                    stats.Get(Of Integer)(i, ConnectedComponentsTypes.Height)
    '                )

    '                    Dim id As Integer = rect.GetHashCode()

    '                    Dim prevArea As Integer
    '                    If prevAreas.TryGetValue(id, prevArea) Then
    '                        Dim variation As Double = Math.Abs(area - prevArea) / prevArea

    '                        If variation < stabilityThreshold Then
    '                            regions.Add(rect)
    '                        End If

    '                        prevAreas(id) = area
    '                    Else
    '                        prevAreas.Add(id, area)
    '                    End If
    '                Next
    '            Next

    '            Return regions
    '        End Function
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            options.Run()

    '            dst2 = src.Clone

    '            If options.graySetting And src.Channels() = 3 Then src = task.gray

    '            boxes = DetectMSERLike(src)

    '            classCount = boxes.Count
    '            For Each z In boxes
    '                Rectangle(dst2, z, Scalar.Yellow, 1)
    '            Next
    '        End Sub
    '    End Class








    '    ' https://github.com/opencv/opencv/blob/master/samples/cpp/detect_mser.cpp
    '    Public Class MSER_SyntheticInput : Inherits TaskParent
    '        Private Shared Sub addNestedRectangles(img As Mat, p0 As cv.Point, width() As Integer, color() As Integer, n As Integer)
    '            For i = 0 To n - 1
    '                Rectangle(img, New cv.Rect(p0.X, p0.Y, width(i), width(i)), Scalar.All(color(i)), 1)
    '                p0 += New cv.Point((width(i) - width(i + 1)) / 2, (width(i) - width(i + 1)) / 2)
    '                FloodFill(img, p0, color(i))
    '            Next
    '        End Sub
    '        Private Shared Sub addNestedCircles(img As Mat, p0 As cv.Point, width() As Integer, color() As Integer, n As Integer)
    '            For i = 0 To n - 1
    '                Circle(img, p0, width(i) / 2, color(i), -1, task.lineType)
    '                FloodFill(img, p0, color(i))
    '            Next
    '        End Sub
    '        Public Sub New()
    '            desc = "Build a synthetic image for MSER (Maximal Stable Extremal Regions) testing"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            Dim img = New Mat(800, 800, MatType.CV_8U, Scalar.All(0))
    '            Dim width() = {390, 380, 300, 290, 280, 270, 260, 250, 210, 190, 150, 100, 80, 70}
    '            Dim color1() = {80, 180, 160, 140, 120, 100, 90, 110, 170, 150, 140, 100, 220}
    '            Dim color2() = {81, 181, 161, 141, 121, 101, 91, 111, 171, 151, 141, 101, 221}
    '            Dim color3() = {175, 75, 95, 115, 135, 155, 165, 145, 85, 105, 115, 155, 35}
    '            Dim color4() = {173, 73, 93, 113, 133, 153, 163, 143, 83, 103, 113, 153, 33}

    '            addNestedRectangles(img, New cv.Point(10, 10), width, color1, 13)
    '            addNestedCircles(img, New cv.Point(200, 600), width, color2, 13)

    '            addNestedRectangles(img, New cv.Point(410, 10), width, color3, 13)
    '            addNestedCircles(img, New cv.Point(600, 600), width, color4, 13)

    '            Resize(img, img, New Size(src.Rows, src.Rows))
    '            Dim _cvtInline As New Mat
    '            CvtColor(img, _cvtInline, ColorConversionCodes.GRAY2BGR)
    '            dst2(New cv.Rect(0, 0, src.Rows, src.Rows)) = _cvtInline
    '        End Sub
    '    End Class








    '    Public Class XR_MSER_LeftRight : Inherits TaskParent
    '        Dim left As New MSER_Left
    '        Dim right As New MSER_Right
    '        Public Sub New()
    '            labels = {"", "", "MSER_Basics output for left camera", "MSER_Basics output for right camera"}
    '            desc = "Test MSER (Maximally Stable Extremal Region) algorithm on the left and right views."
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            left.Run(task.leftView)
    '            dst2 = left.dst2
    '            labels(2) = left.labels(2)

    '            right.Run(task.rightView)
    '            dst3 = right.dst2
    '            labels(3) = right.labels(2)
    '        End Sub
    '    End Class







    '    Public Class MSER_Left : Inherits TaskParent
    '        Dim mser As New MSER_Basics
    '        Public Sub New()
    '            labels = {"", "", "MSER_Basics output for left camera", "MSER_Basics rectangles found"}
    '            desc = "Test MSER (Maximally Stable Extremal Region) algorithm on the left and right views."
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            mser.Run(task.leftView)
    '            dst2 = mser.dst2
    '            labels(2) = mser.labels(2)
    '        End Sub
    '    End Class








    '    Public Class MSER_Right : Inherits TaskParent
    '        Dim mser As New MSER_Basics
    '        Public Sub New()
    '            labels = {"", "", "MSER_Basics output for right camera", "MSER_Basics rectangles found"}
    '            desc = "Test MSER (Maximally Stable Extremal Region) algorithm on the left and right views."
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            mser.Run(task.rightView)
    '            dst2 = mser.dst2
    '            labels(2) = mser.labels(2)
    '        End Sub
    '    End Class







    '    ' https://github.com/opencv/opencv/blob/master/samples/cpp/detect_mser.cpp
    '    Public Class XR_MSER_TestSynthetic : Inherits TaskParent
    '        Dim options As New Options_MSER
    '        Dim synth As New MSER_SyntheticInput
    '        Dim mser As New MSER_Basics
    '        Public Sub New()
    '            OptionParent.FindCheckBox("Use grayscale input").Checked = True
    '            labels = {"", "", "Synthetic input", "Output from MSER (Maximally Stable Extremal Region)"}
    '            desc = "Test MSER (Maximally Stable Extremal Region) with the synthetic image."
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            options.Run()

    '            synth.Run(src)
    '            dst2 = synth.dst2.Clone()

    '            mser.Run(dst2)
    '            dst3 = mser.dst2
    '        End Sub
    '    End Class








    '    Public Class XR_MSER_Grayscale : Inherits TaskParent
    '        Dim mser As New MSER_Basics
    '        Dim reduction As New Reduction_Basics
    '        Public Sub New()
    '            OptionParent.FindCheckBox("Use grayscale input").Checked = True
    '            desc = "Run MSER (Maximally Stable Extremal Region) with grayscale input"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            reduction.Run(src)

    '            mser.Run(reduction.dst3)
    '            dst2 = mser.dst2
    '            labels(2) = mser.labels(2)
    '        End Sub
    '    End Class







    '    Public Class XR_MSER_ReducedRGB : Inherits TaskParent
    '        Dim mser As New MSER_Basics
    '        Public Sub New()
    '            OptionParent.FindCheckBox("Use grayscale input").Checked = False
    '            desc = "Run MSER (Maximally Stable Extremal Region) with a reduced RGB input"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            dst3 = task.color8U.dst3

    '            mser.Run(dst3)
    '            dst2 = mser.dst2
    '            labels(2) = mser.labels(2)
    '        End Sub
    '    End Class







    '    'https://github.com/opencv/opencv/blob/master/samples/cpp/detect_rr.cpp
    '    Public Class XR_MSER_ROI : Inherits TaskParent
    '        Public containers As New List(Of cv.Rect)
    '        Dim options As New Options_MSER
    '        Dim core As New MSER_Detect
    '        Public Sub New()
    '            desc = "Identify the main regions of interest with MSER (Maximally Stable Extremal Region)"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            options.Run()

    '            dst2 = src.Clone
    '            dst3 = src.Clone

    '            core.Run(src)

    '            Dim sortedBoxes As New SortedList(Of Integer, cv.Rect)(New compareAllowIdenticalIntegerInverted)
    '            For Each box In core.boxes
    '                sortedBoxes.Add(box.Width * box.Height, box)
    '            Next

    '            Dim boxList As New List(Of cv.Rect)
    '            For i = 0 To sortedBoxes.Count - 1
    '                boxList.Add(sortedBoxes.ElementAt(i).Value)
    '            Next

    '            containers.Clear()
    '            While boxList.Count > 0
    '                Dim box = boxList(0)
    '                containers.Add(box)
    '                Dim removeBoxes As New List(Of Integer)
    '                For i = 0 To boxList.Count - 1
    '                    Dim b = boxList(i)
    '                    Dim center = New cv.Point(CInt(b.X + b.Width / 2), CInt(b.Y + b.Height / 2))
    '                    If center.X >= box.X And center.X <= (box.X + box.Width) Then
    '                        If center.Y >= box.Y And center.Y <= (box.Y + box.Height) Then
    '                            removeBoxes.Add(i)
    '                            Rectangle(dst3, b, task.highlight, task.lineWidth)
    '                        End If
    '                    End If
    '                Next

    '                For i = removeBoxes.Count - 1 To 0 Step -1
    '                    boxList.RemoveAt(removeBoxes.ElementAt(i))
    '                Next
    '            End While

    '            For Each rect In containers
    '                Rectangle(dst2, rect, task.highlight, task.lineWidth)
    '            Next

    '            labels(2) = CStr(containers.Count) + " consolidated regions of interest located"
    '            labels(3) = CStr(sortedBoxes.Count) + " total rectangles found with MSER"
    '        End Sub
    '    End Class







    '    ' https://github.com/shimat/opencvsharp/wiki/MSER
    '    Public Class XR_MSER_TestExample : Inherits TaskParent
    '        Implements IDisposable
    '        Dim image As Mat
    '        Dim mser As MSER
    '        Dim options As New Options_MSER
    '        Public Sub New()
    '            labels(2) = "Contour regions from MSER"
    '            labels(3) = "Box regions from MSER"
    '            If standalone Then task.gOptions.showMyDst1.Checked = True
    '            image = ImRead(task.homeDir + "Data/MSERtestfile.jpg", ImreadModes.Color)
    '            mser = MSER.Create()
    '            desc = "Maximally Stable Extremal Regions example - still image"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            options.Run()

    '            Dim regions()() As cv.Point = Nothing
    '            Dim boxes() As cv.Rect = Nothing

    '            dst0 = image.Clone
    '            dst2 = image.Clone
    '            dst3 = image.Clone()

    '            If task.optionsChanged Then
    '                If mser IsNot Nothing Then mser.Dispose()
    '                mser = MSER.Create(options.delta, options.minArea, options.maxArea, options.maxVariation, options.minDiversity,
    '                                      options.maxEvolution, options.areaThreshold, options.minMargin, options.edgeBlurSize)
    '                mser.Pass2Only = options.pass2Setting
    '            End If

    '            mser.DetectRegions(dst2, regions, boxes)
    '            Dim index As Integer
    '            For Each pts In regions
    '                Dim color = task.vecColors(index Mod 256)
    '                For Each pt In pts
    '                    dst2.Set(Of Vec3b)(pt.Y, pt.X, color)
    '                Next
    '                index += 1
    '            Next

    '            For Each box In boxes
    '                Rectangle(dst3, box, task.highlight, task.lineWidth + 1, task.lineType)
    '            Next
    '            labels(2) = CStr(boxes.Length) + " regions were found using MSER"
    '        End Sub
    '        Protected Overrides Sub Finalize()
    '            If mser IsNot Nothing Then mser.Dispose()
    '        End Sub
    '    End Class






    '    Public Class XR_MSER_RedCloud : Inherits TaskParent
    '        Dim mser As New MSER_Basics
    '        Dim redCloud As New RedCloud_Basics
    '        Public Sub New()
    '            desc = "Use the MSER_Basics output as input to RedFlood_List"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            mser.Run(src)

    '            Dim _redC_cvt As New Mat
    '            CvtColor(mser.dst2, _redC_cvt, ColorConversionCodes.BGR2GRAY)
    '            redCloud.Run(_redC_cvt)
    '            dst2 = redCloud.dst2
    '            labels(2) = redCloud.labels(2)
    '        End Sub
    '    End Class







    '    Public Class XR_MSER_Mask_CPP : Inherits TaskParent
    '        Implements IDisposable
    '        Dim options As New Options_MSER
    '        Public classCount As Integer
    '        Public Sub New()
    '            If task.redC Is Nothing Then task.redC = New RedC_Basics
    '            OptionParent.FindCheckBox("Use grayscale input").Checked = False
    '            options.Run()
    '            cPtr = MSER_Open(options.delta, options.minArea, options.maxArea, options.maxVariation, options.minDiversity,
    '                             options.maxEvolution, options.areaThreshold, options.minMargin, options.edgeBlurSize, options.pass2Setting)
    '            desc = "MSER in a nutshell: intensity threshold, stability, maximize region, adaptive threshold."
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            options.Run()
    '            If task.optionsChanged Then
    '                MSER_Close(cPtr)
    '                cPtr = MSER_Open(options.delta, options.minArea, options.maxArea, options.maxVariation, options.minDiversity,
    '                                 options.maxEvolution, options.areaThreshold, options.minMargin, options.edgeBlurSize, options.pass2Setting)
    '            End If

    '            If options.graySetting And src.Channels() = 3 Then src = task.gray

    '            If heartbeatX() Then
    '                Dim cppData(src.Total - 1) As Vec3b
    '                src.GetArray(Of Vec3b)(cppData)
    '                Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '                Dim imagePtr = MSER_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, src.Channels)
    '                handleSrc.Free()
    '                classCount = MSER_Count(cPtr)
    '                If classCount = 0 Then Exit Sub

    '                InRange(Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC1, imagePtr), 255, 255, dst3)
    '            End If
    '            labels(3) = CStr(classCount) + " regions identified"

    '            src.SetTo(white, dst3)
    '            task.redC.Run(src)
    '            dst2 = task.redC.dst2
    '            labels(2) = task.redC.labels(2)
    '        End Sub
    '        Protected Overrides Sub Finalize()
    '            MSER_Close(cPtr)
    '        End Sub
    '    End Class






    '    Public Class XR_MSER_Binarize : Inherits TaskParent
    '        Dim mser As New MSER_Basics
    '        Dim bin4 As New Bin4Way_Basics
    '        Public Sub New()
    '            desc = "Instead of a BGR src, try using the color output of Bin4Way_Regions"
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            bin4.Run(src)
    '            dst2 = ApplyPal(bin4.dst2)

    '            mser.Run(dst2)
    '            dst3 = mser.dst2
    '            labels(3) = mser.labels(2)
    '        End Sub
    '    End Class






    '    Public Class MSER_CPP : Inherits TaskParent
    '        Implements IDisposable
    '        Dim options As New Options_MSER
    '        Public boxes As New List(Of cv.Rect)
    '        Public floodPoints As New List(Of cv.Point)
    '        Public maskCounts As New List(Of Integer)
    '        Public classcount As Integer
    '        Public Sub New()
    '            OptionParent.FindCheckBox("Use grayscale input").Checked = False
    '            options.Run()
    '            cPtr = MSER_Open(options.delta, options.minArea, options.maxArea, options.maxVariation, options.minDiversity,
    '                             options.maxEvolution, options.areaThreshold, options.minMargin, options.edgeBlurSize, options.pass2Setting)
    '            desc = "C++ version of MSER basics."
    '        End Sub
    '        Public Overrides Sub RunAlg(src As cv.Mat)
    '            options.Run()
    '            If task.optionsChanged Then
    '                MSER_Close(cPtr)
    '                cPtr = MSER_Open(options.delta, options.minArea, options.maxArea, options.maxVariation, options.minDiversity,
    '                                 options.maxEvolution, options.areaThreshold, options.minMargin, options.edgeBlurSize, options.pass2Setting)
    '            End If

    '            If options.graySetting And src.Channels() = 3 Then src = task.gray
    '            Dim cppData(src.Total * src.ElemSize - 1) As Byte
    '            Marshal.Copy(src.Data, cppData, 0, cppData.Length)
    '            Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '            Dim imagePtr = MSER_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, src.Channels)
    '            handleSrc.Free()

    '            dst0 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC1, imagePtr).Clone

    '            classcount = MSER_Count(cPtr)
    '            If classcount = 0 Then Exit Sub

    '            Dim ptData = Mat.FromPixelData(classcount, 1, MatType.CV_32SC2, MSER_FloodPoints(cPtr))
    '            Dim maskData = Mat.FromPixelData(classcount, 1, MatType.CV_32S, MSER_MaskCounts(cPtr))
    '            Dim rectData = Mat.FromPixelData(classcount, 1, MatType.CV_32SC4, MSER_Rects(cPtr))

    '            Dim sortedBoxes As New SortedList(Of Integer, Integer)(New compareAllowIdenticalIntegerInverted)
    '            Dim rects As New List(Of cv.Rect)
    '            For i = 0 To classcount - 1
    '                Dim r = rectData.Get(Of cv.Rect)(i, 0)
    '                If rects.Contains(r) Then Continue For
    '                rects.Add(r)
    '                sortedBoxes.Add(r.Width * r.Height, i)
    '            Next

    '            boxes.Clear()
    '            floodPoints.Clear()
    '            maskCounts.Clear()
    '            For i = 0 To sortedBoxes.Count - 1
    '                Dim index = sortedBoxes.ElementAt(i).Value
    '                boxes.Add(rectData.Get(Of cv.Rect)(index, 0))
    '                floodPoints.Add(ptData.Get(Of cv.Point)(index, 0))
    '                maskCounts.Add(maskData.Get(Of Integer)(index, 0))
    '            Next

    '            dst2 = ApplyPal(dst0)
    '            If standaloneTest() Then
    '                dst3 = src
    '                For i = 0 To boxes.Count - 1
    '                    Rectangle(dst3, boxes(i), task.highlight, task.lineWidth)
    '                Next
    '            End If
    '            labels(2) = CStr(classcount) + " regions identified"
    '        End Sub
    '        Protected Overrides Sub Finalize()
    '            MSER_Close(cPtr)
    '        End Sub
    '    End Class
End Namespace
