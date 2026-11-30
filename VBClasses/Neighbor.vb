Imports System.Windows.Forms.Design.AxImporter
Imports OpenCvSharp
Imports OpenCvSharp.Cv2
Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Neighbor_Basics : Inherits TaskParent
        Public nabes As New List(Of Integer)
        Dim options As New Options_Dilate
        Public Sub New()
            If task.redC Is Nothing Then task.redC = New RedCloud_Basics
            desc = "Find all the neighbors with CalcHist and the neighborMask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            options.Run()

            dst2 = task.redC.dst2
            labels(2) = task.redC.labels(2)

            Dim maskEx As New cv.Mat
            Dim histogram As New Mat
            Dim bins = task.redC.rcList.Count
            Dim ranges = {New Rangef(0, bins + 1)}
            Dim histArray(bins) As Single
            For Each rc In task.redC.rcList
                MorphologyEx(rc.mask, maskEx, MorphTypes.Close, options.element)

                CalcHist({task.redC.rcMap(rc.rect)}, {0}, maskEx, histogram, 1, {bins}, ranges)

                histogram.GetArray(Of Single)(histArray)

                nabes.Clear()
                For i = 1 To bins - 1
                    If i = rc.ID Then Continue For
                    If histArray(i) > 0 Then nabes.Add(i)
                Next

                strOut = ""
                For Each index In nabes
                    strOut += "cell " + CStr(index) + " is a neighbor to " + CStr(rc.ID) + vbCrLf
                Next
                SetTrueText(strOut, 3)
            Next
        End Sub
    End Class




    Public Class Neighbor_BasicsOld : Inherits TaskParent
        Public nabes As New List(Of Integer)
        Public Sub New()
            If task.redColor Is Nothing Then task.redColor = New RedColor_Basics
            desc = "Find all the neighbors with CalcHist and the neighborMask"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            dst2 = task.redColor.dst2
            labels(2) = task.redColor.labels(2)

            If task.rcD IsNot Nothing Then
                Dim rc = task.rcD
                Dim histogram As New Mat
                Dim bins = task.redColor.rcList.Count
                Dim ranges = {New Rangef(0, bins + 1)}
                CalcHist({task.redColor.rcMap(rc.rect)}, {0}, New cv.Mat, histogram, 1, {bins}, ranges)

                Dim histArray(bins) As Single
                histogram.GetArray(Of Single)(histArray)
                nabes.Clear()

                For i = 1 To bins - 1
                    If histArray(i) > 0 Then nabes.Add(i)
                Next

                strOut = ""
                For Each index In nabes
                    strOut += "cell " + CStr(index) + " is a neighbor" + vbCrLf
                Next
                SetTrueText(strOut, 3)
            End If
        End Sub
    End Class
End Namespace