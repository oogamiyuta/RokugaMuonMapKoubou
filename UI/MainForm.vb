Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Windows.Forms
Imports RokugaMuonMapKoubou.Core

Namespace UI
    Public Class MainForm
        Inherits Form
        Private ReadOnly txtFile As New TextBox()
        Private ReadOnly txtFfmpeg As New TextBox()
        Private ReadOnly numThreshold As New NumericUpDown()
        Private ReadOnly numMinDuration As New NumericUpDown()
        Private ReadOnly numStream As New NumericUpDown()
        Private ReadOnly timeline As New TimelinePanel()
        Private ReadOnly lst As New ListView()
        Private ReadOnly lblStatus As New Label()
        Private ReadOnly txtLog As New TextBox()
        Private intervals As New List(Of SilenceInterval)()
        Private totalDuration As Double = -1.0

        Public Sub New()
            Text = "録画無音マップ工房 (無料版) - 配信者用"
            Width = 980 : Height = 680
            StartPosition = FormStartPosition.CenterScreen
            Font = New Font("Yu Gothic UI", 9.0F)
            BuildUi()
        End Sub

        Private Sub BuildUi()
            Dim y As Integer = 12
            Controls.Add(MakeLabel("録画ファイル (mp4/mkv, 変更しません):", 12, y))
            txtFile.SetBounds(12, y + 22, 760, 24) : Controls.Add(txtFile)
            Dim btnFile As New Button() With {.Text = "参照...", .Location = New Point(782, y + 21), .Size = New Size(90, 26)}
            AddHandler btnFile.Click, Sub()
                                           Using dlg As New OpenFileDialog() With {.Filter = "録画ファイル|*.mp4;*.mkv;*.mov;*.wav;*.mp3|全てのファイル|*.*"}
                                               If dlg.ShowDialog() = DialogResult.OK Then txtFile.Text = dlg.FileName
                                           End Using
                                       End Sub
            Controls.Add(btnFile)
            y += 56
            Controls.Add(MakeLabel("ffmpeg の場所 (空欄なら自動検出, アプリと同じフォルダ -> PATH):", 12, y))
            txtFfmpeg.SetBounds(12, y + 22, 760, 24) : Controls.Add(txtFfmpeg)
            Dim btnFf As New Button() With {.Text = "参照...", .Location = New Point(782, y + 21), .Size = New Size(90, 26)}
            AddHandler btnFf.Click, Sub()
                                         Using dlg As New OpenFileDialog() With {.Filter = "ffmpeg|ffmpeg.exe|全てのファイル|*.*"}
                                             If dlg.ShowDialog() = DialogResult.OK Then txtFfmpeg.Text = dlg.FileName
                                         End Using
                                     End Sub
            Controls.Add(btnFf)
            y += 56
            Controls.Add(MakeLabel("無音しきい値 (dB):", 12, y + 4))
            numThreshold.SetBounds(140, y, 70, 24) : numThreshold.Minimum = -90 : numThreshold.Maximum = -10 : numThreshold.Value = -50 : numThreshold.DecimalPlaces = 0
            Controls.Add(numThreshold)
            Controls.Add(MakeLabel("最小無音時間 (秒):", 230, y + 4))
            numMinDuration.SetBounds(360, y, 70, 24) : numMinDuration.Minimum = 0.1D : numMinDuration.Maximum = 60 : numMinDuration.Value = 1.0D : numMinDuration.DecimalPlaces = 1 : numMinDuration.Increment = 0.5D
            Controls.Add(numMinDuration)
            Controls.Add(MakeLabel("音声ストリーム番号:", 450, y + 4))
            numStream.SetBounds(580, y, 60, 24) : numStream.Minimum = 0 : numStream.Maximum = 16 : numStream.Value = 0
            Controls.Add(numStream)
            Dim btnRun As New Button() With {.Text = "無音区間を解析", .Location = New Point(660, y - 2), .Size = New Size(150, 30)}
            AddHandler btnRun.Click, AddressOf OnAnalyze
            Controls.Add(btnRun)
            y += 40
            timeline.SetBounds(12, y, 940, 64) : Controls.Add(timeline)
            y += 72
            lst.SetBounds(12, y, 940, 220) : lst.View = View.Details : lst.FullRowSelect = True : lst.GridLines = True
            lst.Columns.Add("開始", 120) : lst.Columns.Add("終了", 120) : lst.Columns.Add("長さ (秒)", 110) : lst.Columns.Add("備考", 200)
            Controls.Add(lst)
            y += 228
            Dim btnCsv As New Button() With {.Text = "区間CSVを出力", .Location = New Point(12, y), .Size = New Size(150, 30)}
            AddHandler btnCsv.Click, AddressOf OnExportCsv
            Controls.Add(btnCsv)
            Dim btnChap As New Button() With {.Text = "マーカー下書きを出力", .Location = New Point(172, y), .Size = New Size(180, 30)}
            AddHandler btnChap.Click, AddressOf OnExportChapter
            Controls.Add(btnChap)
            lblStatus.SetBounds(372, y + 6, 580, 24) : lblStatus.Text = "ファイルを選んで解析してください。"
            Controls.Add(lblStatus)
            y += 38
            txtLog.SetBounds(12, y, 940, 80) : txtLog.Multiline = True : txtLog.ScrollBars = ScrollBars.Vertical : txtLog.ReadOnly = True
            Controls.Add(txtLog)
        End Sub

        Private Function MakeLabel(text As String, x As Integer, y As Integer) As Label
            Return New Label() With {.Text = text, .Location = New Point(x, y), .AutoSize = True}
        End Function

        Private Sub LogLine(msg As String)
            txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") & " " & msg & Environment.NewLine)
        End Sub

        Private Sub OnAnalyze(sender As Object, e As EventArgs)
            Try
                Dim media As String = txtFile.Text.Trim()
                If media = "" OrElse Not File.Exists(media) Then MessageBox.Show("録画ファイルを選んでください。", Text) : Return
                Dim ffmpeg As String = FfmpegRunner.FindTool("ffmpeg.exe", txtFfmpeg.Text.Trim())
                If ffmpeg = "" Then MessageBox.Show("ffmpeg が見つかりません。場所を指定するか、winget install Gyan.FFmpeg で導入してください。", Text) : Return
                Dim ffprobe As String = FfmpegRunner.FindTool("ffprobe.exe", "")
                totalDuration = FfmpegRunner.GetDurationSeconds(ffprobe, media)
                lblStatus.Text = "解析中..."
                Application.DoEvents()
                Dim logText As String = FfmpegRunner.RunSilenceDetect(ffmpeg, media, CInt(numStream.Value), CDbl(numThreshold.Value), CDbl(numMinDuration.Value))
                intervals = SilenceDetectLogParser.Parse(logText, totalDuration)
                lst.Items.Clear()
                For Each iv In intervals
                    Dim item As New ListViewItem(TimeFormat.FormatFull(iv.StartSec))
                    item.SubItems.Add(TimeFormat.FormatFull(iv.EndSec))
                    item.SubItems.Add(iv.DurationSec.ToString("0.0"))
                    item.SubItems.Add(If(iv.IsUnterminated, "終端未確定 (ファイル末尾まで)", ""))
                    lst.Items.Add(item)
                Next
                timeline.Intervals = intervals : timeline.TotalDurationSec = If(totalDuration > 0, totalDuration, 0) : timeline.Invalidate()
                lblStatus.Text = "無音区間 " & intervals.Count.ToString() & "件 / 総尺 " & If(totalDuration > 0, TimeFormat.FormatFull(totalDuration), "不明")
                LogLine("解析完了: " & intervals.Count.ToString() & "件 (ffmpeg=" & ffmpeg & ")")
            Catch ex As Exception
                LogLine("エラー: " & ex.Message)
                MessageBox.Show("解析中にエラーが発生しました。" & Environment.NewLine & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnExportCsv(sender As Object, e As EventArgs)
            Try
                If intervals.Count = 0 Then MessageBox.Show("先に解析してください。", Text) : Return
                Using dlg As New SaveFileDialog() With {.Filter = "CSV|*.csv", .FileName = "silence-intervals.csv"}
                    If dlg.ShowDialog() = DialogResult.OK Then IntervalCsvExporter.Export(dlg.FileName, intervals) : LogLine("CSV出力: " & dlg.FileName)
                End Using
            Catch ex As Exception
                MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnExportChapter(sender As Object, e As EventArgs)
            Try
                If intervals.Count = 0 Then MessageBox.Show("先に解析してください。", Text) : Return
                Using dlg As New SaveFileDialog() With {.Filter = "テキスト|*.txt", .FileName = "chapter-draft.txt"}
                    If dlg.ShowDialog() = DialogResult.OK Then ChapterDraftExporter.Export(dlg.FileName, intervals) : LogLine("マーカー下書き出力: " & dlg.FileName)
                End Using
            Catch ex As Exception
                MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub
    End Class
End Namespace
