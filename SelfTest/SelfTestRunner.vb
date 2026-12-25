Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports RokugaMuonMapKoubou.Core

Namespace SelfTest
    Public Module SelfTestRunner
        Public Function Run(outputFolder As String) As Integer
            Dim lines As New List(Of String)()
            Dim failures As Integer = 0
            Dim total As Integer = 0
            Dim check As Action(Of String, Boolean) = Sub(name, ok)
                                                           total += 1
                                                           lines.Add(If(ok, "PASS: ", "FAIL: ") & name)
                                                           If Not ok Then failures += 1
                                                       End Sub
            Try
                Directory.CreateDirectory(outputFolder)
                ' --- Synthetic silencedetect log ---
                Dim synthetic As String = String.Join(Environment.NewLine, {
                    "[silencedetect @ 000001] silence_start: 2.0",
                    "[silencedetect @ 000001] silence_end: 5.0 | silence_duration: 3.0",
                    "[silencedetect @ 000001] silence_start: 10.5",
                    "[silencedetect @ 000001] silence_end: 12.25 | silence_duration: 1.75",
                    "[silencedetect @ 000001] silence_start: 20.0"})
                Dim intervals = SilenceDetectLogParser.Parse(synthetic, 25.0)
                check("synthetic: interval count=3", intervals.Count = 3)
                If intervals.Count = 3 Then
                    check("synthetic: [0] 2.0-5.0 dur 3.0", Math.Abs(intervals(0).StartSec - 2.0) < 0.001 AndAlso Math.Abs(intervals(0).EndSec - 5.0) < 0.001 AndAlso Math.Abs(intervals(0).DurationSec - 3.0) < 0.001)
                    check("synthetic: [1] 10.5-12.25 dur 1.75", Math.Abs(intervals(1).StartSec - 10.5) < 0.001 AndAlso Math.Abs(intervals(1).EndSec - 12.25) < 0.001 AndAlso Math.Abs(intervals(1).DurationSec - 1.75) < 0.001)
                    check("synthetic: [2] unterminated 20.0-25.0 dur 5.0", intervals(2).IsUnterminated AndAlso Math.Abs(intervals(2).StartSec - 20.0) < 0.001 AndAlso Math.Abs(intervals(2).EndSec - 25.0) < 0.001 AndAlso Math.Abs(intervals(2).DurationSec - 5.0) < 0.001)
                Else
                    check("synthetic: [0] detail", False) : check("synthetic: [1] detail", False) : check("synthetic: [2] detail", False)
                End If
                check("empty log -> 0 intervals", SilenceDetectLogParser.Parse("", 10).Count = 0)

                Dim csv As String = IntervalCsvExporter.BuildCsv(intervals)
                check("CSV header", csv.Contains("start_sec,end_sec,duration_sec"))
                check("CSV has 2.000,5.000,3.000 row", csv.Contains("2.000") AndAlso csv.Contains("5.000") AndAlso csv.Contains("3.000"))
                Dim csvPath As String = Path.Combine(outputFolder, "selftest-intervals.csv")
                IntervalCsvExporter.Export(csvPath, intervals)
                check("CSV file written lines=4", File.ReadAllLines(csvPath, Encoding.UTF8).Length = 4)

                Dim chap As String = ChapterDraftExporter.Build(intervals)
                lines.Add("INFO: chapter draft = " & chap.Replace(Environment.NewLine, " / "))
                check("chapter has 00:00 start", chap.Contains("00:00"))
                check("chapter has 00:02 silence marker", chap.Contains("00:02"))
                check("chapter has 00:10 silence marker", chap.Contains("00:10"))
                check("chapter format hh:mm:ss for 3661s", TimeFormat.FormatChapter(3661) = "01:01:01")
                check("chapter format mm:ss for 125s", TimeFormat.FormatChapter(125) = "02:05")
                Dim chapPath As String = Path.Combine(outputFolder, "selftest-chapter.txt")
                ChapterDraftExporter.Export(chapPath, intervals)
                check("chapter file written", File.Exists(chapPath))

                ' --- Real ffmpeg test ---
                Dim ffmpeg As String = FfmpegRunner.FindTool("ffmpeg.exe", "")
                Dim ffprobe As String = FfmpegRunner.FindTool("ffprobe.exe", "")
                lines.Add("INFO: ffmpeg=" & If(ffmpeg = "", "(not found)", ffmpeg))
                lines.Add("INFO: ffprobe=" & If(ffprobe = "", "(not found)", ffprobe))
                If ffmpeg <> "" Then
                    Dim wavPath As String = Path.Combine(outputFolder, "test-tone-silence.wav")
                    Dim genArgs As String() = {"-y",
                        "-f", "lavfi", "-t", "2", "-i", "sine=frequency=440:sample_rate=44100",
                        "-f", "lavfi", "-t", "3", "-i", "anullsrc=channel_layout=mono:sample_rate=44100",
                        "-f", "lavfi", "-t", "2", "-i", "sine=frequency=440:sample_rate=44100",
                        "-filter_complex", "[0:a][1:a][2:a]concat=n=3:v=0:a=1[a]", "-map", "[a]", wavPath}
                    Dim genCode As Integer = FfmpegRunner.RunProcess(ffmpeg, genArgs)
                    check("ffmpeg generated test wav (sine 0-2s, silence 2-5s, sine 5-7s)", genCode = 0 AndAlso File.Exists(wavPath))
                    Dim dur As Double = FfmpegRunner.GetDurationSeconds(ffprobe, wavPath)
                    lines.Add("INFO: test wav duration=" & dur.ToString("0.00"))
                    check("test wav duration approx 7s", dur > 6.5 AndAlso dur < 7.5)
                    Dim logText As String = FfmpegRunner.RunSilenceDetect(ffmpeg, wavPath, 0, -50.0, 1.0)
                    Dim real = SilenceDetectLogParser.Parse(logText, dur)
                    For Each iv In real
                        lines.Add("INFO: detected interval " & iv.StartSec.ToString("0.00") & " - " & iv.EndSec.ToString("0.00") & " (dur " & iv.DurationSec.ToString("0.00") & ")")
                    Next
                    Dim found As Boolean = False
                    For Each iv In real
                        If iv.StartSec > 1.5 AndAlso iv.StartSec < 2.5 AndAlso iv.EndSec > 4.5 AndAlso iv.EndSec < 5.5 Then found = True
                    Next
                    check("real ffmpeg: silence interval approx 2-5s detected", found)
                Else
                    lines.Add("SKIP: real ffmpeg test (ffmpeg not found)")
                End If
            Catch ex As Exception
                lines.Add("FAIL: exception " & ex.ToString())
                failures += 1
            End Try
            lines.Add("INFO: checks=" & total.ToString() & " failures=" & failures.ToString())
            lines.Add(If(failures = 0, "RESULT: ALL PASS", "RESULT: FAILURES=" & failures.ToString()))
            Directory.CreateDirectory(outputFolder)
            File.WriteAllLines(Path.Combine(outputFolder, "selftest-report.txt"), lines, Encoding.UTF8)
            Console.WriteLine(String.Join(Environment.NewLine, lines))
            Return If(failures = 0, 0, 1)
        End Function
    End Module
End Namespace
