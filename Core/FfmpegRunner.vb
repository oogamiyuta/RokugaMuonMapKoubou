Option Strict On
Option Explicit On
Imports System
Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Text

Namespace Core
    ''' <summary>
    ''' ffmpeg/ffprobe の探索と実行。探索順は ObsRokugaTrackTenkenKoubou の FfmpegLocator と同じ考え方:
    ''' ユーザー指定パス -> アプリと同じフォルダ -> PATH。ffmpeg は同梱しない。
    ''' 録画ファイルは入力専用で、出力先は null muxer のみ(ファイルを変更しない)。
    ''' </summary>
    Public Module FfmpegRunner
        Public Function FindTool(exeName As String, Optional userSpecifiedPath As String = "") As String
            Try
                If Not String.IsNullOrWhiteSpace(userSpecifiedPath) Then
                    If File.Exists(userSpecifiedPath) Then Return userSpecifiedPath
                    Dim combined As String = Path.Combine(userSpecifiedPath, exeName)
                    If File.Exists(combined) Then Return combined
                End If
                Dim local As String = Path.Combine(AppContext.BaseDirectory, exeName)
                If File.Exists(local) Then Return local
                Dim pathVar As String = Environment.GetEnvironmentVariable("PATH")
                If Not String.IsNullOrEmpty(pathVar) Then
                    For Each dirPath In pathVar.Split(";"c)
                        Dim d As String = dirPath.Trim().Trim(""""c)
                        If d = "" Then Continue For
                        Try
                            Dim candidate As String = Path.Combine(d, exeName)
                            If File.Exists(candidate) Then Return candidate
                        Catch
                        End Try
                    Next
                End If
            Catch
            End Try
            Return ""
        End Function

        Public Function GetDurationSeconds(ffprobePath As String, mediaPath As String) As Double
            If String.IsNullOrEmpty(ffprobePath) OrElse Not File.Exists(ffprobePath) Then Return -1.0
            Try
                Dim psi As New ProcessStartInfo(ffprobePath) With {.UseShellExecute = False, .RedirectStandardOutput = True, .RedirectStandardError = True, .CreateNoWindow = True}
                psi.ArgumentList.Add("-v") : psi.ArgumentList.Add("error")
                psi.ArgumentList.Add("-show_entries") : psi.ArgumentList.Add("format=duration")
                psi.ArgumentList.Add("-of") : psi.ArgumentList.Add("default=noprint_wrappers=1:nokey=1")
                psi.ArgumentList.Add(mediaPath)
                Using p As Process = Process.Start(psi)
                    Dim outText As String = p.StandardOutput.ReadToEnd()
                    p.WaitForExit(30000)
                    Dim v As Double
                    If Double.TryParse(outText.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, v) Then Return v
                End Using
            Catch
            End Try
            Return -1.0
        End Function

        ''' <summary>streamIndex は音声ストリーム番号(0:a:N の N)。Core はストリームをパラメータで受ける設計。</summary>
        Public Function RunSilenceDetect(ffmpegPath As String, mediaPath As String, streamIndex As Integer, thresholdDb As Double, minDurationSec As Double) As String
            If String.IsNullOrEmpty(ffmpegPath) OrElse Not File.Exists(ffmpegPath) Then Throw New FileNotFoundException("ffmpeg が見つかりません。", ffmpegPath)
            If Not File.Exists(mediaPath) Then Throw New FileNotFoundException("録画ファイルが見つかりません。", mediaPath)
            Dim psi As New ProcessStartInfo(ffmpegPath) With {.UseShellExecute = False, .RedirectStandardOutput = True, .RedirectStandardError = True, .CreateNoWindow = True}
            psi.ArgumentList.Add("-hide_banner")
            psi.ArgumentList.Add("-i") : psi.ArgumentList.Add(mediaPath)
            psi.ArgumentList.Add("-map") : psi.ArgumentList.Add("0:a:" & streamIndex.ToString(CultureInfo.InvariantCulture))
            psi.ArgumentList.Add("-af")
            psi.ArgumentList.Add("silencedetect=noise=" & thresholdDb.ToString("0.0", CultureInfo.InvariantCulture) & "dB:d=" & minDurationSec.ToString("0.00", CultureInfo.InvariantCulture))
            psi.ArgumentList.Add("-f") : psi.ArgumentList.Add("null")
            psi.ArgumentList.Add("-")
            Using p As Process = Process.Start(psi)
                Dim errTask = p.StandardError.ReadToEndAsync()
                Dim outTask = p.StandardOutput.ReadToEndAsync()
                If Not p.WaitForExit(600000) Then
                    Try : p.Kill() : Catch : End Try
                    Throw New TimeoutException("ffmpeg の解析がタイムアウトしました。")
                End If
                Return errTask.Result & outTask.Result
            End Using
        End Function

        Public Function RunProcess(exePath As String, args As String()) As Integer
            Dim psi As New ProcessStartInfo(exePath) With {.UseShellExecute = False, .RedirectStandardOutput = True, .RedirectStandardError = True, .CreateNoWindow = True}
            For Each a In args : psi.ArgumentList.Add(a) : Next
            Using p As Process = Process.Start(psi)
                Dim e = p.StandardError.ReadToEndAsync() : Dim o = p.StandardOutput.ReadToEndAsync()
                p.WaitForExit(120000)
                Return p.ExitCode
            End Using
        End Function
    End Module
End Namespace
