Option Strict On
Option Explicit On
Imports System
Imports System.Globalization

Namespace Core
    Public Class SilenceInterval
        Public Property StartSec As Double
        Public Property EndSec As Double
        Public Property IsUnterminated As Boolean
        Public ReadOnly Property DurationSec As Double
            Get
                Return Math.Max(0.0, EndSec - StartSec)
            End Get
        End Property
    End Class

    Public Module TimeFormat
        Public Function FormatChapter(sec As Double) As String
            If sec < 0 Then sec = 0
            Dim total As Long = CLng(Math.Floor(sec))
            Dim h As Long = total \ 3600
            Dim m As Long = (total Mod 3600) \ 60
            Dim s As Long = total Mod 60
            If h > 0 Then
                Return String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", h, m, s)
            Else
                Return String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", m, s)
            End If
        End Function
        Public Function FormatFull(sec As Double) As String
            If sec < 0 Then sec = 0
            Dim total As Long = CLng(Math.Floor(sec))
            Dim h As Long = total \ 3600
            Dim m As Long = (total Mod 3600) \ 60
            Dim s As Long = total Mod 60
            Return String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", h, m, s)
        End Function
        Public Function FormatSeconds(sec As Double) As String
            Return sec.ToString("0.000", CultureInfo.InvariantCulture)
        End Function
    End Module
End Namespace
