Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class Volume_Basics : Inherits TaskParent
        Public rc As New rcData
        Public volume As Single
        Dim redCloud As New RedCloud_Basics
        Public Sub New()
            If standalone Then task.gOptions.showMyDst1.Checked = True
            desc = "Build a box containing all the 3D points of a RedCloud cell"
        End Sub
        Public Overrides Sub RunAlg(src As cv.Mat)
            redCloud.Run(src)
            dst2 = redCloud.dst2
            labels(2) = redCloud.labels(2)

            SetTrueText(redCloud.strOut, 1)
            rc = task.rcD
            If rc Is Nothing Then rc = redCloud.rcList(0)
            If rc.contour Is Nothing Then Exit Sub

            Dim xList As New List(Of Single)
            Dim yList As New List(Of Single)
            Dim zList As New List(Of Single)
            For Each pt In rc.contour
                pt = validatePoint(pt)
                Dim vec = task.pointCloud.Get(Of Vec3f)(pt.Y, pt.X)
                If vec(0) <> 0 Then xList.Add(vec(0))
                If vec(1) <> 0 Then yList.Add(vec(1))
                If vec(2) <> 0 Then zList.Add(vec(2))
            Next

            Dim minX As Single, maxX As Single, minY As Single, maxY As Single, minZ As Single, maxZ As Single
            If xList.Count > 0 Then minX = xList.Min
            If yList.Count > 0 Then minY = yList.Min
            If zList.Count > 0 Then minZ = zList.Min

            If xList.Count > 0 Then maxX = xList.Max
            If yList.Count > 0 Then maxY = yList.Max
            If zList.Count > 0 Then maxZ = zList.Max

            Dim meterFactor As Integer = 100
            Dim mString = If(meterFactor = 100, "centimeters", If(meterFactor = 1, "meters", "decimeters"))
            volume = (maxX - minX) * (maxY - minY) * (maxZ - minZ) * meterFactor * meterFactor * meterFactor
            if heartbeatx() then 
                strOut = "Volume = " + volume.ToString(fmt0) + " cubic " + mString + vbCrLf + vbCrLf
                strOut += "Min " + vbTab + "Max " + vbTab + "Range " + vbTab + " units=" + mString + vbCrLf
                strOut += (minX * meterFactor).ToString(fmt0) + vbTab + (maxX * meterFactor).ToString(fmt0) + vbTab + ((maxX - minX) * meterFactor).ToString(fmt0) + vbTab + " X dimension" + vbCrLf
                strOut += (minY * meterFactor).ToString(fmt0) + vbTab + (maxY * meterFactor).ToString(fmt0) + vbTab + ((maxY - minY) * meterFactor).ToString(fmt0) + vbTab + " Y dimension" + vbCrLf
                strOut += (minZ * meterFactor).ToString(fmt0) + vbTab + (maxZ * meterFactor).ToString(fmt0) + vbTab + ((maxZ - minZ) * meterFactor).ToString(fmt0) + vbTab + " Z dimension" + vbCrLf
            End If
            SetTrueText(strOut, 3)
        End Sub
    End Class
End Namespace