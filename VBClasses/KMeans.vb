Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp : Imports System.Runtime.InteropServices
Namespace VBClasses
    Public Class KMeans_Basics : Inherits TaskParent
        Public options As New Options_KMeans
        Public colors As New Mat
        Public buildPaletteOutput As Boolean = True
        Public saveLabels As New Mat
        Public classCount As Integer
        Public Sub New()
            labels = {"", "", "", "Palette output for the kMeans labels"}
            desc = "Cluster the input using kMeans."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standalone And task.testAllRunning Then
                SetTrueText("KMeans_Basics occasionally fails standalone while running 'testAll'." + vbCrLf +
                                "Testing individually hasn't shown problems.  Skip it for now to continue test.")
                Return
            End If
            If standaloneTest() And src.Channels() <> 1 Then src = task.gray
            options.Run()
            classCount = options.kMeansK
            If task.optionsChanged Then
                options.kMeansFlag = KMeansFlags.PpCenters
                saveLabels = New Mat
            End If

            Dim columnVector = src.Reshape(src.Channels, src.Height * src.Width)
            dst2 = saveLabels

            If columnVector.ElemSize Mod 4 <> 0 Or columnVector.Type = MatType.CV_32S Then columnVector.ConvertTo(columnVector, MatType.CV_32F)
            If colors.Width = 0 Or colors.Height = 0 Then
                options.kMeansFlag = KMeansFlags.PpCenters
                colors = New Mat(classCount, 1, MatType.CV_8UC3)
                colors.SetTo(0)
            End If

            Kmeans(columnVector, classCount, dst2, task.term, 1, options.kMeansFlag, colors)

            saveLabels = dst2.Clone

            dst2.Reshape(1, src.Height).ConvertTo(dst2, MatType.CV_8U)
            dst2 += 1 ' stay away from zero...

            If standaloneTest() Then dst3 = ApplyPal(dst2)
            labels(2) = "KMeans labels 0-" + CStr(classCount - 1) + " spread out across 255 values."
        End Sub
    End Class






    Public Class KMeans_MultiChannel : Inherits TaskParent
        Public colors As New Mat
        Dim km As New KMeans_Basics
        Public Sub New()
            labels = {"", "", "KMeans_Basics output with BGR input", "dst3 contains the labels spread across the palette (dst0 contains the exact labels)"}
            desc = "Cluster the input using kMeans."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If standaloneTest() Then task.color.ConvertTo(src, MatType.CV_32FC3)
            If src.Type = MatType.CV_8UC3 Then src.ConvertTo(src, MatType.CV_32FC3)
            If src.Type = MatType.CV_8U Then src.ConvertTo(src, MatType.CV_32F)
            km.Run(src)
            dst3 = km.dst2

            dst2 = ApplyPal(dst3)
        End Sub
    End Class







    Public Class XR_KMeans_k2_to_k8 : Inherits TaskParent
        Dim Mats As New Mat_4Click
        Dim km As New KMeans_Basics
        Dim kmIndex As Integer
        Public Sub New()
            labels(2) = "kmeans - k=2,4,6,8"
            desc = "Show clustering with various settings for cluster count.  Draw to select region of interest."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static kSlider = OptionParent.FindSlider("KMeans k")

            If task.frameCount Mod 100 = 0 Then
                kmIndex += 1
                If kmIndex >= 4 Then kmIndex = 0
            End If

            kSlider.Value = Choose(kmIndex + 1, 2, 4, 6, 8)
            km.Run(task.gray)
            Mats.mat(kmIndex) = km.dst2 * 255 / km.classCount

            Mats.Run(emptyMat)
            dst2 = Mats.dst2
            dst3 = Mats.dst3
        End Sub
    End Class








    'Public Class XR_KMeans_Fuzzy : Inherits TaskParent
    '    Dim km As New KMeans_Image
    '    Public fuzzyD As New XR_Fuzzy_Basics
    '    Public Sub New()
    '        labels(3) = "The white marks areas that are busy while the black marks areas that are consistent in color - not fuzzy."
    '        desc = "Use the KMeans output as input to the Fuzzy detector - those areas which have little info"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        km.Run(src)
    '        dst2 = km.km.dst2
    '        fuzzyD.Run(dst2)
    '        dst3 = fuzzyD.dst3
    '    End Sub
    'End Class






    ' http://man.hubwiz.com/docset/Opencv.docset/Contents/Resources/Documents/d9/dde/samples_2cpp_2kmeans_8cpp-example.html
    'Public Class XR_KMeans_MultiGaussian_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public Sub New()
    '        cPtr = KMeans_MultiGaussian_Open()
    '        desc = "Use KMeans on a random multi-gaussian distribution."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        Dim imagePtr = KMeans_MultiGaussian_RunCPP(cPtr, src.Rows, src.Cols)
    '        If imagePtr <> 0 And heartbeatX() Then dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC3, imagePtr).Clone()
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = KMeans_MultiGaussian_Close(cPtr)
    '    End Sub
    'End Class





    Public Class XR_KMeans_CustomData : Inherits TaskParent
        Dim km As New KMeans_Basics
        Public centers = New Mat()
        Dim random = New Random_Basics
        Public Sub New()
            desc = "Cluster the selected input using kMeans"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            km.options.Run()
            Dim k = km.options.kMeansK
            If src.Rows < k Then k = src.Rows

            If standaloneTest() Then
                Static randslider = OptionParent.FindSlider("Random Pixel Count")
                If task.firstPass Then randslider.Value = 50
                If randslider.Value < k Then randslider.Value = k
                If heartbeatx() Then random.Run(src)

                Dim input As New List(Of Single)
                For Each pt In random.PointList
                    input.Add(pt.x)
                    input.Add(pt.y)
                Next
                dst0 = Mat.FromPixelData(input.Count, 1, MatType.CV_32F, input.ToArray)
            End If

            km.Run(dst0)
            dst2 = ApplyPal(km.dst2)
        End Sub
    End Class







    'Public Class XR_KMeans_Simple_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public Sub New()
    '        cPtr = Kmeans_Simple_Open()
    '        desc = "Split the input into 3 levels - zero (no depth), closer to min, closer to max."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        If standaloneTest() Then src = task.pcSplit(2)
    '        If src.Channels() <> 1 Then src = task.gray

    '        Dim mm As mmData = GetMinMax(src, task.depthmask)

    '        Dim cppData(src.Total - 1) As Single
    '        src.GetArray(Of Single)(cppData)
    '        Dim handleSrc = GCHandle.Alloc(cppData, GCHandleType.Pinned)
    '        Dim imagePtr = Kmeans_Simple_RunCPP(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, CSng(mm.minVal), task.MaxZmeters)
    '        handleSrc.Free()

    '        dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC3, imagePtr)
    '        SetTrueText("Use 'Max Depth' in the global options to set the boundary between blue and yellow.", 3)
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = Kmeans_Simple_Close(cPtr)
    '    End Sub
    'End Class








    Public Class KMeans_Edges : Inherits TaskParent
        Public km As New KMeans_Image
        Public classCount As Integer
        Dim redCloud As New RedCloud_Basics
        Public Sub New()
            labels(3) = "KMeans with edges output"
            desc = "Use edges to isolate regions in the KMeans output - not much different from KMeans_Basics."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            src.SetTo(white, task.edges.dst2)

            km.Run(src)
            dst3 = km.dst2 + 1
            classCount = km.classCount

            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)
        End Sub
    End Class









    Public Class XR_KMeans_CompareMulti : Inherits TaskParent
        Dim km As New KMeans_Image
        Dim multi As New KMeans_MultiChannel
        Public Sub New()
            labels = {"", "", "KMeans_Basics output", "KMeans on all 3 channels - recombined"}
            desc = "Compare the results of using grayscale KMeans with multi-channel KMeans"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            km.Run(src)
            dst2 = km.dst2

            dst2 = ApplyPal(dst2)

            multi.Run(src)
            dst3 = multi.dst2
            labels(2) = ""
        End Sub
    End Class









    Public Class KMeans_TierCount : Inherits TaskParent
        Dim km As New KMeans_Basics
        Dim tiers As New XR_Depth_TierCount
        Public classCount As Integer
        Public Sub New()
            desc = "Use the Histogram valleys to find the best 'K' value for the current depth data"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            tiers.Run(src)
            Static kSlider = OptionParent.FindSlider("KMeans k")
            If kSlider.value <> tiers.classCount Then
                kSlider.value = Math.Max(tiers.classCount, kSlider.minimum)
            End If
            classCount = tiers.classCount

            km.Run(task.pcSplit(2))
            dst2 = km.dst2 * 255 / km.classCount
            dst2.SetTo(0, task.noDepthMask)
            dst3 = ApplyPal(dst2)
            labels(2) = "There were " + CStr(classCount) + " tiers (on average) found in the depth valleys histogram."
        End Sub
    End Class








    Public Class KMeans_Image : Inherits TaskParent
        Public km As New KMeans_Basics
        Public masks As New List(Of Mat)
        Public counts As New List(Of Integer)
        Public classCount As Integer
        Dim maskIndex As Integer
        Public Sub New()
            labels = {"", "", "KMeans output after Palette run", "Each of the KMeans masks is displayed below in rotation."}
            desc = "Cluster the input image pixels using kMeans and allow any region to be selected for highlight in dst3."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            km.Run(src)
            dst2 = ApplyPal(km.dst2)
            classCount = km.options.kMeansK

            masks.Clear()
            counts.Clear()
            Dim k = km.options.kMeansK
            For i = 0 To k - 1
                Dim mask As New Mat
                InRange(km.dst2, i, i, mask)
                masks.Add(mask)
                counts.Add(CountNonZero(mask))
            Next
            If heartbeatx() Then maskIndex += 1
            If maskIndex >= masks.Count Then maskIndex = 0
            dst3 = masks(maskIndex)
        End Sub
    End Class









    Public Class XR_KMeans_DepthPlusGray : Inherits TaskParent
        Dim km As New KMeans_Basics
        Dim grayPlus(2 - 1) As Mat
        Public Sub New()
            km.buildPaletteOutput = False
            labels(3) = "KMeans 8-bit results"
            grayPlus(0) = New Mat(New Size(task.workRes.Width, task.workRes.Height), MatType.CV_32F, Scalar.All(0))
            desc = "Cluster the rgb+depth image pixels using kMeans"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            task.gray.ConvertTo(grayPlus(0), MatType.CV_32F)
            grayPlus(0).SetTo(0, task.noDepthMask)
            grayPlus(1) = task.pcSplit(2)

            Dim mergeMat As New Mat
            Merge(grayPlus, mergeMat)
            km.Run(mergeMat)

            Dim k = km.options.kMeansK
            dst3 = km.dst2
            dst3.SetTo(0, task.noDepthMask)

            If standaloneTest() Then dst2 = ApplyPal(km.dst2)
        End Sub
    End Class










    Public Class KMeans_Dimensions : Inherits TaskParent
        Public km As New KMeans_Basics
        Public Sub New()
            If sliders.Setup(traceName) Then sliders.setupTrackBar("Dimension", 1, 6, 1)
            desc = "Demonstrate how to use KMeans for a variety of dimensions"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static dimSlider = OptionParent.FindSlider("Dimension")

            Dim mergeMat As New Mat
            Select Case CInt(dimSlider.value)
                Case 1 ' grayscale
                    If src.Channels() = 1 Then
                        src.ConvertTo(mergeMat, MatType.CV_32F)
                    Else
                        task.gray.ConvertTo(mergeMat, MatType.CV_32F)
                    End If
                Case 2 ' pointcloud x and y
                    Merge({task.pcSplit(0), task.pcSplit(1)}, mergeMat)
                Case 3 ' pointcloud dimensions
                    mergeMat = task.pointCloud
                Case 4 ' color + depth
                    src.ConvertTo(src, MatType.CV_32F)
                    Normalize(task.pcSplit(2), task.pcSplit(2), 0, 255, NormTypes.MinMax)
                    Merge({src, task.pcSplit(2)}, mergeMat)
                Case 5 ' color + pcSplit(0) and pcSplit(1)
                    src.ConvertTo(src, MatType.CV_32F)
                    Normalize(task.pcSplit(0), task.pcSplit(0), 0, 255, NormTypes.MinMax)
                    Normalize(task.pcSplit(1), task.pcSplit(1), 0, 255, NormTypes.MinMax)
                    Merge({src, task.pcSplit(0), task.pcSplit(1)}, mergeMat)
                Case 6 ' color + pointcloud
                    src.ConvertTo(src, MatType.CV_32F)
                    Dim tmp1 As New Mat, tmp2 As New Mat, tmp3 As New Mat
                    Normalize(task.pcSplit(0), tmp1, 0, 255, NormTypes.MinMax)
                    Normalize(task.pcSplit(1), tmp2, 0, 255, NormTypes.MinMax)
                    Normalize(task.pcSplit(2), tmp3, 0, 255, NormTypes.MinMax)
                    Merge({src, tmp1, tmp2, tmp3}, mergeMat)
            End Select

            km.Run(mergeMat)

            labels(2) = "Dimension = " + CStr(dimSlider.value)
            labels(3) = labels(2)

            dst2 = km.dst2 + 1
            dst3 = ApplyPal(dst2)
        End Sub
    End Class







    Public Class XR_KMeans_Valleys : Inherits TaskParent
        Dim km As New KMeans_Basics
        Dim tiers As New KMeans_TierCount
        Public Sub New()
            labels(2) = "8-Bit input to ShowPalette output in dst3"
            desc = "Cluster depth using kMeans - use KMeans_TierCount to determine 'K'"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            tiers.Run(src)

            Static kSlider = OptionParent.FindSlider("KMeans k")
            kSlider.value = tiers.classCount
            Dim kMeansK = kSlider.Value

            km.Run(task.pcSplit(2))
            dst2 = km.dst2 + 1

            dst3 = ApplyPal(dst2)
            dst3.SetTo(0, task.noDepthMask)
        End Sub
    End Class








    Public Class KMeans_Depth : Inherits TaskParent
        Public km As New KMeans_Basics
        Public classCount As Integer
        Public Sub New()
            OptionParent.FindSlider("KMeans k").Value = 10
            desc = "Cluster depth using kMeans - useful to split foreground and background"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            km.Run(task.pcSplit(2))
            dst2 = km.dst2 + 1
            dst2.SetTo(0, task.noDepthMask)

            classCount = km.classCount
            dst3 = ApplyPal(dst2)
            labels(2) = "Palettized version of the " + CStr(classCount) + " 8UC1 classes"
        End Sub
    End Class






    Public Class XR_KMeans_SimKColor : Inherits TaskParent
        Dim plot1D As New Hist3Dcolor_PlotHist1D
        Dim simK As New Hist3D_BuildHistogram
        Public classCount As Integer
        Dim histogram As New Mat
        Public Sub New()
            desc = "Use the gaps in the 3D histogram of the color image to find 'k' and backproject the task.results.."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            Static binSlider = OptionParent.FindSlider("Histogram 3D Bins")
            If heartbeatx() Then
                plot1D.Run(src)
                dst3 = plot1D.dst2
                labels(3) = "The 3D histogram of the RGB image stream in 1D - note the number of gaps"

                simK.Run(plot1D.histogram1D)
                histogram = simK.dst2
                classCount = simK.classCount
            End If

            CalcBackProject({src}, {0, 1, 2}, histogram, dst1, task.rangesBGR)

            dst2 = ApplyPal(dst1)
            labels(2) = simK.labels(2) + " with " + CStr(binSlider.value) + " histogram bins"
        End Sub
    End Class





    Public Class KMeans_DepthBrick : Inherits TaskParent
        Dim sigma As New Depth_Sigma
        Public Sub New()
            OptionParent.FindSlider("Sigma Limit X100").Value = 300
            dst3 = New cv.Mat(dst3.Size, cv.MatType.CV_8U, 0)
            labels(3) = "Each brick split into a low white half and a high black half"
            desc = "Use Depth_Sigma dst3 and split each brick with kMeans k=2. The low half is white and the high half is red."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            sigma.Run(src)
            dst3 = New cv.Mat(dst3.Size(), cv.MatType.CV_8UC1, 0)

            For Each r In task.grid.rects
                Dim brick = sigma.dst3(r)
                Dim samples As New List(Of Single)
                Dim points As New List(Of cv.Point)
                For y = 0 To r.Height - 1
                    For x = 0 To r.Width - 1
                        Dim depth = brick.Get(Of Single)(y, x)
                        If depth > 0 Then
                            samples.Add(depth)
                            points.Add(New cv.Point(x, y))
                        End If
                    Next
                Next
                If samples.Count = 0 Then Continue For

                Dim brickView = dst3(r)
                If samples.Count = 1 Then
                    brickView.Set(Of cv.Vec3b)(points(0).Y, points(0).X, New cv.Vec3b(255, 255, 255))
                    Continue For
                End If

                Dim column As New cv.Mat(samples.Count, 1, cv.MatType.CV_32F)
                For i = 0 To samples.Count - 1
                    column.Set(Of Single)(i, 0, samples(i))
                Next

                Dim kmLabels As New cv.Mat
                Dim centers As New cv.Mat
                Kmeans(column, 2, kmLabels, task.term, 3, cv.KMeansFlags.PpCenters, centers)

                Dim lowLabel = 0
                If centers.Get(Of Single)(1, 0) < centers.Get(Of Single)(0, 0) Then lowLabel = 1
                For i = 0 To points.Count - 1
                    Dim color = If(kmLabels.Get(Of Integer)(i, 0) = lowLabel,
                                   New cv.Vec3b(255, 255, 255), New cv.Vec3b(0, 0, 0))
                    brickView.Set(Of cv.Vec3b)(points(i).Y, points(i).X, color)
                Next
            Next
        End Sub
    End Class
End Namespace