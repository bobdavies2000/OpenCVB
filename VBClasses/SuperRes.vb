Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCVSharp
Imports System.IO
' https://github.com/opencv/opencv/blob/3.2.0/samples/gpu/super_resolution.cpp
Namespace VBClasses
    'Public Class SuperRes_Basics : Inherits TaskParent
    '    Implements IDisposable
    '    Dim video As New SuperRes_Input
    '    Dim options As New Options_SuperRes
    '    Dim optFlow As DenseOpticalFlowExt
    '    Dim superres As SuperResolution
    '    Dim warningMessage As Integer = 10
    '    Public Sub New()
    '        labels(2) = "Original Input video"
    '        labels(3) = "SuperRes output"
    '        desc = "Create superres version of the video input"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        If warningMessage > 0 Then
    '            SetTrueText("The first frame takes a while when iterations are over 50 or so")
    '            warningMessage -= 1
    '            Exit Sub
    '        End If

    '        options.Run()
    '        If options.restartWithNewOptions Then
    '            warningMessage = 10
    '            optFlow = Nothing ' start over...
    '            video = New SuperRes_Input
    '            Exit Sub
    '        End If

    '        video.Run(src)
    '        dst2 = video.dst2

    '        SetTrueText("OpenCVSharp5 has disabled some of these superRes options.  Disabled for now", 3)
    '        'If optFlow Is Nothing Then
    '        '    ' OpenCvSharp5: SuperRes Farneback was renamed away from FarnebackOpticalFlow
    '        '    ' (that name now belongs to the video-module DenseOpticalFlow wrapper).
    '        '    Select Case options.method
    '        '        Case "farneback"
    '        '            optFlow = DenseOpticalFlowExt.CreateFarneback()
    '        '        Case "tvl1"
    '        '            optFlow = DenseOpticalFlowExt.CreateDualTVL1()
    '        '        Case "brox"
    '        '            optFlow = DenseOpticalFlowExt.CreateBrox_CUDA()
    '        '        Case "pyrlk"
    '        '            optFlow = DenseOpticalFlowExt.CreatePyrLK_CUDA()
    '        '    End Select
    '        '    If optFlow Is Nothing Then Exit Sub
    '        '    superres = SuperResolution.CreateBTVL1()
    '        '    superres.OpticalFlow = optFlow
    '        '    superres.Iterations = options.iterations
    '        '    superres.Scale = 4
    '        '    superres.TemporalAreaRadius = 4
    '        '    superres.SetInput(FrameSource.CreateFrameSource_Video(video.inputFileName))
    '        'End If

    '        'superres.NextFrame(dst3)
    '        'If dst3.Width = 0 Then
    '        '    dst3 = dst2.Clone
    '        '    optFlow = Nothing ' start over...
    '        'End If
    '    End Sub
    '    Protected Overrides Sub Finalize()
    '        If optFlow IsNot Nothing Then optFlow.Dispose()
    '    End Sub
    'End Class






    ''https://github.com/opencv/opencv/blob/3.2.0/samples/gpu/super_resolution.cpp
    'Public Class SuperRes_Input : Inherits TaskParent
    '    Public video As New Video_Basics
    '    Public inputFileName As String
    '    Public Sub New()
    '        video.options.fileInfo = New FileInfo(task.homeDir + "Data/testdata_superres_car.avi")
    '        inputFileName = video.options.fileInfo.FullName
    '        desc = "Input data for the superres testing"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        video.Run(src)
    '        dst2 = video.dst2
    '    End Sub
    'End Class










    'Public Class XR_SuperRes_SubPixelZoom : Inherits TaskParent
    '    Dim zoom As New Pixel_SubPixel
    '    Dim video As New SuperRes_Input
    '    Public Sub New()
    '        If standalone Then task.gOptions.showMyDst1.Checked = True
    '        desc = "Is SuperRes better than just zoom with sub-pixel accuracy?"
    '    End Sub
    '    Public Overrides Sub RunAlg(src As cv.Mat)
    '        task.mouseMovePoint = New cv.Point(45, 60)
    '        video.Run(src)
    '        If video.video.captureVideo.PosFrames > 30 Then Exit Sub
    '        dst1 = video.dst2
    '        zoom.Run(video.dst2)
    '        dst2 = zoom.dst2
    '        dst3 = zoom.dst3
    '        labels = zoom.labels
    '    End Sub
    'End Class
End Namespace