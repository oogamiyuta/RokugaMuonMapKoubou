Option Strict On
Option Explicit On
Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms
Imports RokugaMuonMapKoubou.Core

Namespace UI
    ''' <summary>総尺に対する無音区間を帯で描く自前描画パネル。</summary>
    Public Class TimelinePanel
        Inherits Panel
        Public Intervals As List(Of SilenceInterval) = New List(Of SilenceInterval)()
        Public TotalDurationSec As Double = 0
        Public Sub New()
            DoubleBuffered = True
            BackColor = Color.FromArgb(30, 30, 30)
            Height = 64
        End Sub
        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g As Graphics = e.Graphics
            g.Clear(Color.FromArgb(30, 30, 30))
            Dim w As Integer = ClientSize.Width
            Dim h As Integer = ClientSize.Height
            Using bg As New SolidBrush(Color.FromArgb(70, 70, 70))
                g.FillRectangle(bg, 0, 18, w, 28)
            End Using
            If TotalDurationSec > 0 AndAlso Intervals IsNot Nothing Then
                Using band As New SolidBrush(Color.OrangeRed)
                    For Each iv In Intervals
                        Dim x1 As Integer = CInt(Math.Floor(iv.StartSec / TotalDurationSec * w))
                        Dim x2 As Integer = CInt(Math.Ceiling(iv.EndSec / TotalDurationSec * w))
                        If x2 <= x1 Then x2 = x1 + 2
                        g.FillRectangle(band, x1, 18, Math.Min(x2 - x1, w - x1), 28)
                    Next
                End Using
            End If
            Using f As New Font("Yu Gothic UI", 8.0F), br As New SolidBrush(Color.White)
                Dim label As String = If(TotalDurationSec > 0, "総尺 " & TimeFormat.FormatFull(TotalDurationSec) & " / 橙色の帯が無音区間", "解析するとここに無音区間の帯が表示されます")
                g.DrawString(label, f, br, 4, 2)
            End Using
        End Sub
    End Class
End Namespace
