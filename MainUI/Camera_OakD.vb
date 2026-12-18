Imports System.Runtime.InteropServices
Imports System.Threading
Imports cv = OpenCvSharp

Namespace MainApp
#Region "Externs"
    Public Class Camera_OakD : Inherits GenericCamera
        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDOpen(w As Integer, h As Integer, deviceIndex As Integer) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Sub OakDWaitForFrame(cPtr As IntPtr)
        End Sub

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDColor(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDLeftImage(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDRightImage(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDRawDepth3D(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDDepthWidth(cPtr As IntPtr) As Integer
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDDepthHeight(cPtr As IntPtr) As Integer
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDGyro(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDAccel(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDIMUTimeStamp(cPtr As IntPtr) As Double
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDintrinsics(cPtr As IntPtr, camera As Integer) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDExtrinsicsRGBtoLeft(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDExtrinsicsLeftToRight(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Sub OakDStop(cPtr As IntPtr)
        End Sub

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDDisparity(cPtr As IntPtr) As IntPtr
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDDisparityWidth(cPtr As IntPtr) As Integer
        End Function

        <DllImport("Cam_Oak-D.dll", CallingConvention:=CallingConvention.Cdecl)>
        Private Shared Function OakDDisparityHeight(cPtr As IntPtr) As Integer
        End Function

        Private cPtr As IntPtr
        Private ReadOnly deviceClass As Integer = 3 ' 3D or 4D.
#End Region

        Public Sub New(_workRes As cv.Size, _captureRes As cv.Size, deviceName As String)
            captureRes = _captureRes
            workRes = _workRes

            Dim deviceIndex = If(deviceName.Contains("Oak-4D"), settings.OakIndex4D, settings.OakIndex3D)
            deviceClass = If(deviceName.Contains("Oak-4D"), 4, 3)
            cPtr = OakDOpen(captureRes.Width, captureRes.Height, deviceIndex)

            If cPtr = IntPtr.Zero Then
                Throw New Exception("Failed to open Oak-D camera")
            End If

            Dim ratio = captureRes.Width \ workRes.Width
            Dim intrinsicsPtr = OakDintrinsics(cPtr, 1) ' RGB camera
            If intrinsicsPtr <> IntPtr.Zero Then
                Dim intrinsics(8) As Single
                Marshal.Copy(intrinsicsPtr, intrinsics, 0, 9)
                calibData.rgbIntrinsics.fx = intrinsics(0) / ratio
                calibData.rgbIntrinsics.ppx = intrinsics(2) / ratio
                calibData.rgbIntrinsics.fy = intrinsics(4) / ratio
                calibData.rgbIntrinsics.ppy = intrinsics(5) / ratio
            End If

            Dim leftIntrinsicsPtr = OakDintrinsics(cPtr, 2) ' Left camera
            If leftIntrinsicsPtr <> IntPtr.Zero Then
                Dim intrinsics(8) As Single
                Marshal.Copy(leftIntrinsicsPtr, intrinsics, 0, 9)
                calibData.leftIntrinsics.fx = intrinsics(0) / ratio
                calibData.leftIntrinsics.ppx = intrinsics(2) / ratio
                calibData.leftIntrinsics.fy = intrinsics(4) / ratio
                calibData.leftIntrinsics.ppy = intrinsics(5) / ratio
            End If

            Dim rightIntrinsicsPtr = OakDintrinsics(cPtr, 3) ' Right camera
            If rightIntrinsicsPtr <> IntPtr.Zero Then
                Dim intrinsics(8) As Single
                Marshal.Copy(rightIntrinsicsPtr, intrinsics, 0, 9)
                calibData.rightIntrinsics.fx = intrinsics(0) / ratio
                calibData.rightIntrinsics.ppx = intrinsics(2) / ratio
                calibData.rightIntrinsics.fy = intrinsics(4) / ratio
                calibData.rightIntrinsics.ppy = intrinsics(5) / ratio
            End If

            Dim rgbToLeftPtr = OakDExtrinsicsRGBtoLeft(cPtr)
            Dim extrinsics(11) As Single
            If rgbToLeftPtr <> IntPtr.Zero Then
                Marshal.Copy(rgbToLeftPtr, extrinsics, 0, 12)
                ReDim calibData.ColorToLeft_translation(2)
                ReDim calibData.ColorToLeft_rotation(9 - 1)

                calibData.ColorToLeft_translation(0) = extrinsics(0) / ratio
                calibData.ColorToLeft_translation(1) = extrinsics(4) / ratio
                calibData.ColorToLeft_translation(2) = extrinsics(8) / ratio

                calibData.ColorToLeft_rotation(0) = extrinsics(0)
                calibData.ColorToLeft_rotation(1) = extrinsics(1)
                calibData.ColorToLeft_rotation(2) = extrinsics(2)

                calibData.ColorToLeft_rotation(3) = extrinsics(4)
                calibData.ColorToLeft_rotation(4) = extrinsics(5)
                calibData.ColorToLeft_rotation(5) = extrinsics(6)

                calibData.ColorToLeft_rotation(6) = extrinsics(8)
                calibData.ColorToLeft_rotation(7) = extrinsics(9)
                calibData.ColorToLeft_rotation(8) = extrinsics(10)
            End If

            Dim leftToRightPtr = OakDExtrinsicsLeftToRight(cPtr)
            If leftToRightPtr <> IntPtr.Zero Then
                Marshal.Copy(leftToRightPtr, extrinsics, 0, 12)
                ReDim calibData.LtoR_translation(2)
                ReDim calibData.LtoR_rotation(9 - 1)
                calibData.LtoR_translation(0) = extrinsics(0)
                calibData.LtoR_translation(1) = extrinsics(4)
                calibData.LtoR_translation(2) = extrinsics(8)

                calibData.LtoR_rotation(0) = extrinsics(0)
                calibData.LtoR_rotation(1) = extrinsics(1)
                calibData.LtoR_rotation(2) = extrinsics(2)

                calibData.LtoR_rotation(3) = extrinsics(4)
                calibData.LtoR_rotation(4) = extrinsics(5)
                calibData.LtoR_rotation(5) = extrinsics(6)

                calibData.LtoR_rotation(6) = extrinsics(8)
                calibData.LtoR_rotation(7) = extrinsics(9)
                calibData.LtoR_rotation(8) = extrinsics(10)

                calibData.baseline = System.Math.Sqrt(System.Math.Pow(calibData.LtoR_translation(0), 2) +
                                                      System.Math.Pow(calibData.LtoR_translation(1), 2) +
                                                      System.Math.Pow(calibData.LtoR_translation(2), 2))
            End If

            MyBase.prepImages()

            isCapturing = True
            captureThread = New Thread(AddressOf CaptureFrames) With {.IsBackground = True,
                                                                      .Name = "CaptureThread_OakD"}
            captureThread.Start()
        End Sub

        Private Sub CaptureFrames()
            While isCapturing
                Try
                    GetNextFrame()
                Catch ex As Exception
                    Debug.WriteLine("OakD capture failed: " & ex.Message)
                    isCapturing = False
                End Try
            End While
        End Sub

        Public Sub GetNextFrame()
            If cPtr = IntPtr.Zero Then Return

            Dim rows = captureRes.Height
            Dim cols = captureRes.Width

            OakDWaitForFrame(cPtr)

            SyncLock cameraMutex
                Dim leftPtr = OakDLeftImage(cPtr)
                If leftPtr <> IntPtr.Zero Then
                    leftView = cv.Mat.FromPixelData(rows, cols, cv.MatType.CV_8UC1, leftPtr).Clone()
                    cv.Cv2.Resize(leftView, leftView, workRes, 0, 0, cv.InterpolationFlags.Nearest)
                End If

                Dim rightPtr = OakDRightImage(cPtr)
                If rightPtr <> IntPtr.Zero Then
                    rightView = cv.Mat.FromPixelData(rows, cols, cv.MatType.CV_8UC1, rightPtr).Clone()
                    cv.Cv2.Resize(rightView, rightView, workRes, 0, 0, cv.InterpolationFlags.Nearest)
                End If

                Dim depthPtr = OakDRawDepth3D(cPtr)
                Dim depthRows = OakDDepthHeight(cPtr)
                Dim depthCols = OakDDepthWidth(cPtr)
                If depthPtr <> IntPtr.Zero AndAlso depthRows > 0 AndAlso depthCols > 0 Then
                    depth16u = cv.Mat.FromPixelData(depthRows, depthCols, cv.MatType.CV_16UC1, depthPtr).Clone()
                    cv.Cv2.Resize(depth16u, depth16u, workRes, 0, 0, cv.InterpolationFlags.Nearest)
                    pointCloud = ComputePointCloud(depth16u, calibData.leftIntrinsics)
                End If

                Dim rgbPtr = OakDColor(cPtr)
                If rgbPtr <> IntPtr.Zero Then
                    color = cv.Mat.FromPixelData(rows, cols, cv.MatType.CV_8UC3, rgbPtr).Clone()
                    cv.Cv2.Resize(color, color, workRes, 0, 0, cv.InterpolationFlags.Nearest)
                End If

                Dim disparityPtr = OakDDisparity(cPtr)
                Dim disparityRows = OakDDisparityHeight(cPtr)
                Dim disparityCols = OakDDisparityWidth(cPtr)
                If disparityPtr <> IntPtr.Zero AndAlso disparityRows > 0 AndAlso disparityCols > 0 Then
                    disparity = cv.Mat.FromPixelData(disparityRows, disparityCols, cv.MatType.CV_8UC1, disparityPtr).Clone()
                    cv.Cv2.Resize(disparity, disparity, workRes, 0, 0, cv.InterpolationFlags.Nearest)
                End If

                Dim accelPtr = OakDAccel(cPtr)
                If accelPtr <> IntPtr.Zero Then
                    IMU_Acceleration = Marshal.PtrToStructure(Of cv.Point3f)(accelPtr)
                End If

                Dim gyroPtr = OakDGyro(cPtr)
                If gyroPtr <> IntPtr.Zero Then
                    IMU_AngularVelocity = Marshal.PtrToStructure(Of cv.Point3f)(gyroPtr)
                End If

                IMU_FrameTime = OakDIMUTimeStamp(cPtr)
            End SyncLock

            MyBase.GetNextFrameCounts()
        End Sub

        Public Overrides Sub StopCamera()
            If cPtr <> IntPtr.Zero Then
                OakDStop(cPtr)
                cPtr = IntPtr.Zero
            End If
        End Sub
    End Class
End Namespace
