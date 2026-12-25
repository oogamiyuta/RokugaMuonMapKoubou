Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text

Namespace Core
    ''' <summary>YouTubeチャプター風マーカー下書き。無音区間の開始時刻を並べる(投稿前の下書きであり自動投稿はしない)。</summary>
    Public Module ChapterDraftExporter
        Public Function Build(intervals As List(Of SilenceInterval)) As String
            Dim sb As New StringBuilder()
            Dim needsStart As Boolean = True
            If intervals.Count > 0 AndAlso intervals(0).StartSec < 1.0 Then needsStart = False
            If needsStart Then sb.AppendLine("00:00 開始")
            Dim i As Integer = 1
            For Each iv In intervals
                sb.AppendLine(TimeFormat.FormatChapter(iv.StartSec) & " 無音区間" & i.ToString() & " (長さ " & iv.DurationSec.ToString("0.0") & "秒" & If(iv.IsUnterminated, ", 終端未確定", "") & ")")
                i += 1
            Next
            Return sb.ToString()
        End Function
        Public Sub Export(path As String, intervals As List(Of SilenceInterval))
            File.WriteAllText(path, Build(intervals), New UTF8Encoding(True))
        End Sub
    End Module
End Namespace
