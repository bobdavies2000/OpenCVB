Imports OpenCvSharp.Cv2 : Imports OpenCvSharp : Imports cv = OpenCvSharp
Namespace VBClasses
    Public Class OptionsG
        Public pixelDiffThreshold As Integer
        Public mapNames As New List(Of String)({"Autumn", "Bone", "Cividis", "Cool", "Hot", "HSV", "Inferno", "Jet", "Magma", "Ocean", "Parula", "Pink",
                                    "Plasma", "Rainbow", "Spring", "Summer", "Twilight", "Twilight_Shifted", "Viridis", "Winter"})
        Public trackingLabel As String
        Private Sub OptionsGlobal_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Me.MdiParent = task.allOptions

            Palettes.Items.Clear()
            For Each mapName In mapNames
                Palettes.Items.Add(mapName)
            Next
            Palettes.SelectedIndex = mapNames.IndexOf("HSV")

            LineType.Items.Add("AntiAlias")
            LineType.Items.Add("Link4")
            LineType.Items.Add("Link8")
            LineType.SelectedIndex = 0

            highlight.Items.Add("Yellow")
            highlight.Items.Add("Black")
            highlight.Items.Add("white")
            highlight.Items.Add("red")
            highlight.SelectedIndex = 0

            ShowAllOptions.Checked = task.Settings.ShowAllOptions

            task.DotSize = 1
            task.gridWH = 8
            task.DotSize = 1
            task.lineWidth = 1
            task.smallRes = New Size(320, 240)
            Select Case task.workRes.Width
                Case 1920
                    task.DotSize = 5
                    task.lineWidth = 5
                    task.gridWH = 48
                    task.smallRes = New Size(240, 135)
                Case 1280
                    task.DotSize = 5
                    task.lineWidth = 4
                    task.gridWH = 36
                Case 960
                    task.DotSize = 2
                    task.lineWidth = 2
                    task.gridWH = 24
                    task.smallRes = New Size(336, 188)
                Case 672
                    task.DotSize = 2
                    task.lineWidth = 2
                    task.gridWH = 16
                    task.smallRes = New Size(336, 188)
                Case 640
                    task.lineWidth = 2
                    task.DotSize = 2
                    task.gridWH = 16
                Case 480
                    task.smallRes = New Size(480, 270)
                    task.gridWH = 12
                Case 240
                    task.smallRes = New Size(240, 150)
                Case 336
                    task.smallRes = New Size(336, 188)
                Case 320
                Case 168
                    task.smallRes = New Size(168, 94)
                    task.gridWH = 5
                Case 160
                    task.smallRes = New Size(160, 120)
                    task.gridWH = 5
            End Select

            GridSlider.Value = task.gridWH
            DotSizeSlider.Value = task.DotSize
            DotSizeLabel.Text = CStr(DotSizeSlider.Value)
            LineWidth.Value = task.lineWidth
            HistBinBar.Value = 16
            labelBinsCount.Text = CStr(HistBinBar.Value)
            task.steadyLineWidth = task.lineWidth * 3

            DebugSliderLabel.Text = CStr(DebugSlider.Value)

            ShowSplash.Checked = CBool(GetSetting("OpenCVB", "ShowSplash", "ShowSplash", True))
            PaintFrequencyLabel.Text = task.Settings.paintFrequency

            Me.Left = 0
            Me.Top = 30
            maxCount.Text = CStr(MaxDepthBar.Value)
            GridSizeLabel.Text = CStr(GridSlider.Value)
        End Sub
        Private Sub LineType_SelectedIndexChanged(sender As Object, e As EventArgs) Handles LineType.SelectedIndexChanged
            task.optionsChanged = True
            Select Case LineType.Text
                Case "AntiAlias"
                    task.lineType = LineTypes.AntiAlias
                Case "Link4"
                    task.lineType = LineTypes.Link4
                Case "Link8"
                    task.lineType = LineTypes.Link8
            End Select
        End Sub
        Private Sub LineWidth_ValueChanged(sender As Object, e As EventArgs) Handles LineWidth.ValueChanged
            LineThicknessAmount.Text = CStr(LineWidth.Value)
            task.lineWidth = LineWidth.Value
            task.optionsChanged = True
        End Sub
        Private Sub DotSizeSlider_ValueChanged(sender As Object, e As EventArgs) Handles DotSizeSlider.ValueChanged
            task.DotSize = DotSizeSlider.Value
            DotSizeLabel.Text = CStr(task.DotSize)
            task.optionsChanged = True
        End Sub
        Private Sub showMyDst0_CheckedChanged(sender As Object, e As EventArgs) Handles showMyDst0.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub showMyDst1_CheckedChanged(sender As Object, e As EventArgs) Handles showMyDst1.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub MaxDepth_ValueChanged(sender As Object, e As EventArgs) Handles MaxDepthBar.ValueChanged
            maxCount.Text = CStr(MaxDepthBar.Value)
            ' why add anything?  Because histograms are exclusive on ranges.
            task.MaxZmeters = MaxDepthBar.Value + 0.01
            task.optionsChanged = True
        End Sub
        Private Sub GridSlider_ValueChanged(sender As Object, e As EventArgs) Handles GridSlider.ValueChanged
            GridSizeLabel.Text = CStr(GridSlider.Value)
            task.gridWH = GridSlider.Value
            task.optionsChanged = True
        End Sub
        Private Sub HistBinBar_ValueChanged(sender As Object, e As EventArgs) Handles HistBinBar.ValueChanged
            task.histogramBins = HistBinBar.Value
            labelBinsCount.Text = CStr(task.histogramBins)
            task.optionsChanged = True
        End Sub
        Private Sub PaintFreqSlider_ValueChanged(sender As Object, e As EventArgs) Handles PaintFreqSlider.ValueChanged
            task.optionsChanged = True
            PaintFrequencyLabel.Text = CStr(PaintFreqSlider.Value)
            task.Settings.paintFrequency = PaintFreqSlider.Value
        End Sub
        Private Sub gravityPointCloud_CheckedChanged(sender As Object, e As EventArgs) Handles gravityPointCloud.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub Palettes_SelectedIndexChanged_1(sender As Object, e As EventArgs) Handles Palettes.SelectedIndexChanged
            task.optionsChanged = True
            task.paletteIndex = mapNames.IndexOf(Palettes.Text)
        End Sub
        Private Sub DebugCheckBox_CheckedChanged(sender As Object, e As EventArgs) Handles DebugCheckBox.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub ShowAllByDefault_CheckedChanged(sender As Object, e As EventArgs) Handles ShowAllOptions.CheckedChanged
            task.optionsChanged = True
            task.Settings.ShowAllOptions = ShowAllOptions.Checked
        End Sub
        Private Sub DebugSliderSlider_ValueChanged(sender As Object, e As EventArgs) Handles DebugSlider.ValueChanged
            task.optionsChanged = True
            DebugSliderLabel.Text = CStr(DebugSlider.Value)
        End Sub



        Private Sub highlight_SelectedIndexChanged(sender As Object, e As EventArgs) Handles highlight.SelectedIndexChanged
            task.optionsChanged = True
            Select Case highlight.Text
                Case "Yellow"
                    task.highlight = Scalar.Yellow
                Case "Black"
                    task.highlight = Scalar.Black
                Case "white"
                    task.highlight = Scalar.White
                Case "red"
                    task.highlight = Scalar.Red
            End Select
        End Sub
        Public Sub setMaxDepth(val As Integer)
            MaxDepthBar.Value = val
        End Sub
        Public Sub setHistogramBins(val As Integer)
            If HistBinBar.Maximum < val Then HistBinBar.Maximum = val * 2
            HistBinBar.Value = val
        End Sub
        Public Sub setShowGrid(val As Boolean)
            ShowGrid.Checked = val
        End Sub
        Public Function getShowGrid() As Boolean
            Return ShowGrid.Checked
        End Function
        Public Function getPalette() As String
            Return Palettes.Text
        End Function
        Public Sub setPalette(val As String)
            Palettes.SelectedItem() = val
        End Sub
        Public Sub setGravityUsage(val As Boolean)
            gravityPointCloud.Checked = val
        End Sub
        Public Sub setLineType(val As Integer)
            LineType.SelectedIndex = val
        End Sub
        Public Sub setLineWidth(val As Integer)
            LineWidth.Value = val
        End Sub
        Private Sub TruncateDepth_CheckedChanged(sender As Object, e As EventArgs)
            task.optionsChanged = True
        End Sub
        Private Sub UseMotionMask_CheckedChanged(sender As Object, e As EventArgs)
            task.optionsChanged = True
        End Sub
        Private Sub showMotionMask_CheckedChanged(sender As Object, e As EventArgs) Handles showMotionMask.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub ShowSplash_CheckedChanged(sender As Object, e As EventArgs) Handles ShowSplash.CheckedChanged
            SaveSetting("OpenCVB", "ShowSplash", "ShowSplash", ShowSplash.Checked)
        End Sub
        Private Sub stableDepthRGB_CheckedChanged(sender As Object, e As EventArgs) Handles stableDepthRGB.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub CrossHairs_CheckedChanged(sender As Object, e As EventArgs) Handles CrossHairs.CheckedChanged
            task.optionsChanged = True
        End Sub
        Private Sub ShowGrid_CheckedChanged(sender As Object, e As EventArgs) Handles ShowGrid.CheckedChanged
            task.optionsChanged = True
        End Sub

        Private Sub DebugSlider_Scroll(sender As Object, e As EventArgs) Handles DebugSlider.Scroll

        End Sub
    End Class
End Namespace
