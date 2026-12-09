Imports System.Drawing.Imaging
Imports System.Runtime.InteropServices
Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class DepthColorizer_Basics : Inherits TaskParent
        Dim colorizer As New DepthColorizer_VB
        Private Shared Function RandomWithoutReplacement() As Byte()
            Dim values(255) As Byte
            For i = 0 To 255
                values(i) = CByte(i)
            Next

            'Fisher-Yates shuffle
            Dim rng As New Random()
            For i = values.Length - 1 To 1 Step -1
                Dim j = rng.Next(i + 1)

                Dim temp = values(i)
                values(i) = values(j)
                values(j) = temp
            Next
            Return values
        End Function
        Private Sub initializeTaskStructures()
            Dim gradientWidth = Math.Min(task.workRes.Width, 256)
            Dim f As Double = 1.0
            Dim color1 = Scalar.Blue, color2 = Scalar.Yellow
            Dim colorList As New List(Of Vec3b)
            For i = 0 To gradientWidth - 1
                Dim v1 = f * color2(0) + (1 - f) * color1(0)
                Dim v2 = f * color2(1) + (1 - f) * color1(1)
                Dim v3 = f * color2(2) + (1 - f) * color1(2)
                colorList.Add(New Vec3b(v1, v2, v3))
                f -= 1 / gradientWidth
            Next
            colorList(0) = New Vec3b ' black for the first color...
            task.colorMapDepth = Mat.FromPixelData(256, 1, MatType.CV_8UC3, colorList.ToArray)

            Dim graybytes = cv.Mat.FromPixelData(256, 1, MatType.CV_8UC1, RandomWithoutReplacement())
            Cv2.ApplyColorMap(graybytes, task.colorMap, Palette_Basics.palettes(task.paletteIndex))

            ' some solid colors that should be easier to see.
            task.vecColors(0) = New Vec3b(task.msRNG.Next(0, 255), task.msRNG.Next(0, 255), task.msRNG.Next(0, 255))
            task.vecColors(1) = VividAmber
            task.vecColors(2) = ElectricAmberYellow
            task.vecColors(3) = KellyGreen
            task.vecColors(4) = ElectricLime
            task.vecColors(5) = DeepCyan
            task.vecColors(6) = CobaltBlue
            task.vecColors(7) = DeepViolet
            task.vecColors(8) = HotCoral
            task.vecColors(9) = RichGold
            task.vecColors(10) = CrimsonRed

            Dim rng As New Random(12345)
            For i = 11 To task.vecColors.Length - 1
                task.vecColors(i) = New Vec3b(rng.Next(0, 255), rng.Next(0, 255), rng.Next(0, 255))
            Next
            task.colorMap = Mat.FromPixelData(256, 1, MatType.CV_8UC3, task.vecColors)

            For i = 0 To task.vecColors.Length - 1
                task.scalarColors(i) = New Scalar(task.vecColors(i)(0), task.vecColors(i)(1), task.vecColors(i)(2))
            Next

            Dim color3 = black, color4 = red
            Dim corrColors = New List(Of Vec3b)
            f = 1.0
            For i = 0 To gradientWidth - 1
                Dim v1 = f * color3(0) + (1 - f) * color4(0)
                Dim v2 = f * color3(1) + (1 - f) * color4(1)
                Dim v3 = f * color3(2) + (1 - f) * color4(2)
                corrColors.Add(New Vec3b(v1, v2, v3))
                f -= 1 / gradientWidth
            Next
            task.colorMapBricks = Mat.FromPixelData(256, 1, MatType.CV_8UC3, corrColors.ToArray)

            dst1 = New Mat(dst1.Size, MatType.CV_8U, 0)
            desc = "Create a traditional depth color scheme."
        End Sub
        Public Sub New()
            initializeTaskStructures()
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If task.optionsChanged Then initializeTaskStructures()
            If task.gOptions.showMyDst1.Checked = False Or standaloneTest() Then
                If task.gOptions.stableDepthRGB.Checked = False Then
                    colorizer.Run(task.pcSplit(2))
                    task.depthRGB = colorizer.dst2
                End If

                Dim depth = task.pcSplit(2).Get(Of Single)(task.mouseMovePoint.Y, task.mouseMovePoint.X)
                Dim gridIndex = task.gridMap.Get(Of Integer)(task.mouseMovePoint.Y, task.mouseMovePoint.X)
                Dim r = task.gridRects(gridIndex)
                Dim depthGrid = task.pcSplit(2)(r)
                Dim brickDepth = Mean(depthGrid, task.depthmask(r))(0)
                Dim mm = GetMinMax(depthGrid, task.depthmask(r))
                task.depthAndDepthRange = "Pixel/Brick Depth " + depth.ToString(fmt3) + "/" + brickDepth.ToString(fmt3) +
                                          "m grid = " + CStr(gridIndex) + " " + vbCrLf + "Depth range = " +
                                          (mm.maxVal - mm.minVal).ToString(fmt3) + "m"
            Else
                task.depthAndDepthRange = ""
            End If
            dst2 = task.depthRGB
        End Sub
    End Class





    Public Class DepthColorizer_CPP : Inherits TaskParent
        Implements IDisposable
        Public Sub New()
            cPtr = Depth_Colorizer_Open()
            desc = "Display depth data with InRange.  Higher contrast than others - yellow to blue always present."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            Dim depthData(src.Total - 1) As Single
            src.GetArray(Of Single)(depthData)
            Dim handleSrc = GCHandle.Alloc(depthData, GCHandleType.Pinned)
            Dim imagePtr = Depth_Colorizer_Run(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, task.MaxZmeters)
            handleSrc.Free()

            If imagePtr <> 0 Then dst2 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC3, imagePtr)
        End Sub
        Protected Overrides Sub Finalize()
            If cPtr <> 0 Then cPtr = Depth_Colorizer_Close(cPtr)
        End Sub
    End Class







    Public Class DepthColorizer_Mean : Inherits TaskParent
        Public avg As New Math_ImageAverage
        Public colorize As New DepthColorizer_CPP
        Public Sub New()
            labels(3) = "32-bit format depth data"
            desc = "Take the average depth at each pixel but eliminate any pixels that had zero depth."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)
            avg.Run(src)

            dst3 = avg.dst2
            colorize.Run(dst3)
            dst2 = colorize.dst2
        End Sub
    End Class




    Public Class DepthColorizer_CloudPixels : Inherits TaskParent
        Dim pcMotion As New Motion_CloudPixel
        Public Sub New()
            cPtr = Depth_Colorizer_Open()
            labels = {"", "", "Mask of unstable cloud pixels", "Colorized depth after removing unstable pixels."}
            desc = "Show the depth colorizer output after removing the unstable pixels."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pcMotion.Run(emptyMat)
            dst2 = pcMotion.dst2

            dst1 = task.pcSplit(2)
            dst1.SetTo(0, dst2)

            Dim depthData(task.pcSplit(2).Total - 1) As Single
            task.pcSplit(2).GetArray(Of Single)(depthData)
            Dim handleSrc = GCHandle.Alloc(depthData, GCHandleType.Pinned)
            Dim imagePtr = Depth_Colorizer_Run(cPtr, handleSrc.AddrOfPinnedObject(), src.Rows, src.Cols, task.MaxZmeters)
            handleSrc.Free()

            If imagePtr <> 0 Then dst3 = Mat.FromPixelData(src.Rows, src.Cols, MatType.CV_8UC3, imagePtr)
        End Sub
        Protected Overrides Sub Finalize()
            If cPtr <> 0 Then cPtr = Depth_Colorizer_Close(cPtr)
        End Sub
    End Class





    Public Class DepthColorizer_VB : Inherits TaskParent
        Public Sub New()
            desc = "Produce the DepthRGB image in VB.Net. Near depth is yellow, far depth is blue."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            If src.Type <> MatType.CV_32F Then src = task.pcSplit(2)

            If dst2.Rows <> src.Rows OrElse dst2.Cols <> src.Cols OrElse dst2.Type <> MatType.CV_8UC3 Then
                dst2 = New Mat(src.Rows, src.Cols, MatType.CV_8UC3)
            End If

            Dim depthData(src.Total - 1) As Single
            src.GetArray(Of Single)(depthData)

            ' Same blend as Depth_Colorizer: B = t * 255, G = R = (1 - t) * 255, invalid depth stays black.
            Dim rgb(depthData.Length * 3 - 1) As Byte
            For i = 0 To depthData.Length - 1
                Dim t = depthData(i) / task.MaxZmeters
                If t > 0 AndAlso t <= 1 Then
                    Dim p = i * 3
                    rgb(p) = CByte(Math.Floor(t * 255.0F))
                    Dim yellowGreen = CByte(Math.Floor((1.0F - t) * 255.0F))
                    rgb(p + 1) = yellowGreen
                    rgb(p + 2) = yellowGreen
                End If
            Next

            Marshal.Copy(rgb, 0, dst2.Data, rgb.Length)
            task.depthRGB = dst2
            labels(2) = "DepthRGB in VB.Net, 0 to " + task.MaxZmeters.ToString(fmt1) + "m"
        End Sub
    End Class
End Namespace
