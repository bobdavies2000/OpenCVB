Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
'http://study.marearts.com/2014/12/opencv-meanshiftfiltering-example.html
Namespace VBClasses
    Public Class PyrFilter_Basics : Inherits TaskParent
        Dim options As New Options_PyrFilter
        Public Sub New()
            desc = "Use PyrMeanShiftFiltering to segment an image."
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()
            PyrMeanShiftFiltering(src, dst2, options.spatialRadius, options.colorRadius, options.maxPyramid)
        End Sub
    End Class







    Public Class XR_PyrFilter_RedCloud : Inherits TaskParent
        Dim reduction As New Reduction_Basics
        Dim pyr As New PyrFilter_Basics
        Dim redCloud As New RedCloud_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            labels = {"", "", "RedFlood_List output", "PyrFilter output before reduction"}
            desc = "Use RedColor to segment the output of PyrFilter"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            pyr.Run(src)
            CvtColor(pyr.dst2, dst3, ColorConversionCodes.BGR2GRAY)

            reduction.Run(dst3)

            redCloud.Run(reduction.dst2)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            SetTrueText(redCloud.strOut, 1)
        End Sub
    End Class
End Namespace