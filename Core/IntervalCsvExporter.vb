Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Text

Namespace Core
    Public Module IntervalCsvExporter
        Public Function BuildCsv(intervals As List(Of SilenceInterval)) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("index,start_sec,end_sec,duration_sec,start_time,end_time,unterminated")
            Dim i As Integer = 1
            For Each iv In intervals
                sb.AppendLine(String.Join(",", {
                    i.ToString(CultureInfo.InvariantCulture),
                    TimeFormat.FormatSeconds(iv.StartSec),
                    TimeFormat.FormatSeconds(iv.EndSec),
                    TimeFormat.FormatSeconds(iv.DurationSec),
                    TimeFormat.FormatFull(iv.StartSec),
                    TimeFormat.FormatFull(iv.EndSec),
                    If(iv.IsUnterminated, "true", "false")}))
                i += 1
            Next
            Return sb.ToString()
        End Function
        Public Sub Export(path As String, intervals As List(Of SilenceInterval))
            File.WriteAllText(path, BuildCsv(intervals), New UTF8Encoding(True))
        End Sub
    End Module
End Namespace
