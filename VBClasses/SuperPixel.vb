Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCVSharp
Imports System.Runtime.InteropServices
Namespace VBClasses
    Public Class SuperPixel_Basics : Inherits TaskParent
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedC_Basics
            desc = "A superpixel algorithm that might be better"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            dst3 = src
            For Each rc In task.redC.rcList
                DrawTour(dst3(rc.rect), rc.contoursEx, white, task.lineWidth)
            Next
        End Sub
    End Class





    'Public Class SuperPixel_Basics_CPP : Inherits TaskParent
    '    Implements IDisposable
    '    Public wireGrid As Mat
    '    Public gridColor = white
    '    Dim options As New Options_SuperPixels
    '    Public Sub New()
    '        labels(3) = "Superpixel label data (0-255)"
    '        desc = "Sub-divide the image into super pixels."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        options.Run()

    '        If task.optionsChanged Then
    '            If cPtr <> 0 Then SuperPixel_Close(cPtr)
    '            cPtr = SuperPixel_Open(src.Width, src.Height, options.numSuperPixels, options.numIterations, options.prior)
    '        End If

    '        Dim input = src
    '        If input.Channels() = 1 Then CvtColor(input, input, ColorConversionCodes.GRAY2BGR)
    '        Dim dataSrc(input.Total - 1) As Vec3b
    '        input.GetArray(Of Vec3b)(dataSrc)
    '        Dim handleSrc = GCHandle.Alloc(dataSrc, GCHandleType.Pinned)
    '        Dim imagePtr = SuperPixel_Run(cPtr, handleSrc.AddrOfPinnedObject())
    '        handleSrc.Free()

    '        dst2 = input
    '        dst2.SetTo(gridColor, Mat.FromPixelData(input.Rows, input.Cols, MatType.CV_8UC1, imagePtr))

    '        Dim labelData(input.Total * 4 - 1) As Byte ' labels are 32-bit integers.
    '        Dim labelPtr = SuperPixel_GetLabels(cPtr)
    '        Marshal.Copy(labelPtr, labelData, 0, labelData.Length)
    '        Dim labels = Mat.FromPixelData(input.Rows, input.Cols, MatType.CV_32S, labelData)
    '        If options.numSuperPixels < 255 Then labels *= 255 / options.numSuperPixels
    '        labels.ConvertTo(dst3, MatType.CV_8U)
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If cPtr <> 0 Then cPtr = SuperPixel_Close(cPtr)
    '    End Sub
    'End Class






    'Public Class XR_SuperPixel_BinarizedImage : Inherits TaskParent
    '    Dim pixels As New SuperPixel_Basics_CPP
    '    Dim binarize As Binarize_Basics
    '    Public Sub New()
    '        binarize = New Binarize_Basics()
    '        pixels.gridColor = Scalar.red
    '        OptionParent.FindSlider("Number of SuperPixels").Value = 20 ' find the top 20 super pixels.
    '        desc = "Create SuperPixels from a binary image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        binarize.Run(src)

    '        pixels.Run(binarize.dst2)
    '        dst2 = pixels.dst2
    '        dst3 = pixels.dst3
    '        dst3.SetTo(Scalar.white, pixels.wireGrid)
    '    End Sub
    'End Class






    'Public Class XR_SuperPixel_Depth : Inherits TaskParent
    '    Dim pixels As New SuperPixel_Basics_CPP
    '    Public Sub New()
    '        desc = "Create SuperPixels using RGBDepth image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        pixels.Run(task.depthRGB)
    '        dst2 = pixels.dst2
    '        dst3 = pixels.dst3
    '    End Sub
    'End Class






    'Public Class XR_SuperPixel_WithCanny : Inherits TaskParent
    '    Dim pixels As New SuperPixel_Basics_CPP
    '    Public Sub New()
    '        If task.edges Is Nothing Then task.edges = New Edge_Basics
    '        desc = "Create SuperPixels using RGBDepth image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        src = task.color.Clone()
    '        src.SetTo(white, task.edges.dst2)
    '        pixels.Run(src)
    '        dst2 = pixels.dst2
    '        CvtColor(pixels.dst3, dst3, ColorConversionCodes.GRAY2BGR)
    '        dst3.SetTo(Scalar.red, task.edges.dst2)
    '        labels(3) = "Edges provided by Canny in red"
    '    End Sub
    'End Class






    'Public Class XR_SuperPixel_WithLineDetector : Inherits TaskParent
    '    Dim pixels As New SuperPixel_Basics_CPP
    '    Public Sub New()
    '        If task.lines Is Nothing Then task.lines = New Line_Basics
    '        labels(3) = "Input to superpixel basics."
    '        desc = "Create SuperPixels using RGBDepth image."
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        dst3 = task.lines.dst2
    '        pixels.Run(dst3)
    '        dst2 = pixels.dst2
    '        labels(3) = task.lines.labels(2)
    '    End Sub
    'End Class
End Namespace