Imports OpenCvSharp : Imports OpenCvSharp.Cv2 : Imports cv = OpenCvSharp
Public Class Thinning_Basics : Inherits TaskParent
    Dim redCloud As New RedCC_Core
    Dim options As New Options_Thinning
    Public Sub New()
        desc = "Thin each RedC cell mask and store the result on that cell."
    End Sub
    Public Overrides Sub RunAlg(src As cv.Mat)
        options.Run()
        redCloud.Run(src)
        dst2 = redCloud.dst2
        labels(2) = redCloud.labels(2)

        dst3.SetTo(0)
        Dim thin As New cv.Mat
        For Each rc In redCloud.rcList
            XImgProc.Thinning(rc.mask, thin, options.thinningType)
            If thin.Empty = False AndAlso thin.Size = rc.mask.Size Then
                dst3(rc.rect).SetTo(task.scalarColors(rc.ID Mod 255), thin)
            End If
        Next
        labels(3) = CStr(redCloud.rcList.Count) + " cells thinned with " + options.thinningType.ToString()
    End Sub
End Class
