Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Text.RegularExpressions

Namespace Core
    ''' <summary>ffmpeg silencedetect の標準エラー出力を無音区間へ変換する。録画ファイル自体は変更しない。</summary>
    Public Module SilenceDetectLogParser
        Private ReadOnly StartRegex As New Regex("silence_start:\s*([0-9]+(?:\.[0-9]+)?)", RegexOptions.Compiled)
        Private ReadOnly EndRegex As New Regex("silence_end:\s*([0-9]+(?:\.[0-9]+)?)\s*\|\s*silence_duration:\s*([0-9]+(?:\.[0-9]+)?)", RegexOptions.Compiled)

        Public Function Parse(logText As String, Optional totalDurationSec As Double = -1.0) As List(Of SilenceInterval)
            Dim result As New List(Of SilenceInterval)()
            If String.IsNullOrEmpty(logText) Then Return result
            Dim pendingStart As Double = -1.0
            Dim hasPending As Boolean = False
            For Each rawLine As String In logText.Split({vbCrLf, vbLf, vbCr}, StringSplitOptions.None)
                Dim line As String = rawLine
                Dim em As Match = EndRegex.Match(line)
                If em.Success Then
                    Dim endSec As Double = Double.Parse(em.Groups(1).Value, CultureInfo.InvariantCulture)
                    Dim startSec As Double
                    If hasPending Then
                        startSec = pendingStart
                    Else
                        Dim dur As Double = Double.Parse(em.Groups(2).Value, CultureInfo.InvariantCulture)
                        startSec = Math.Max(0.0, endSec - dur)
                    End If
                    result.Add(New SilenceInterval With {.StartSec = startSec, .EndSec = endSec, .IsUnterminated = False})
                    hasPending = False
                    pendingStart = -1.0
                    Continue For
                End If
                Dim sm As Match = StartRegex.Match(line)
                If sm.Success Then
                    pendingStart = Double.Parse(sm.Groups(1).Value, CultureInfo.InvariantCulture)
                    hasPending = True
                End If
            Next
            If hasPending Then
                Dim endSec As Double = pendingStart
                If totalDurationSec > pendingStart Then endSec = totalDurationSec
                result.Add(New SilenceInterval With {.StartSec = pendingStart, .EndSec = endSec, .IsUnterminated = True})
            End If
            result.Sort(Function(a, b) a.StartSec.CompareTo(b.StartSec))
            Return result
        End Function
    End Module
End Namespace
