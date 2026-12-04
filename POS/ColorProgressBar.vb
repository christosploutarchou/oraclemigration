Imports System.Drawing
Imports System.Windows.Forms

Public Class ColorProgressBar
    Inherits ProgressBar

    Public Property BarColor As Color = Color.Green

    Public Sub New()

        Me.SetStyle(
            ControlStyles.UserPaint Or
            ControlStyles.AllPaintingInWmPaint Or
            ControlStyles.OptimizedDoubleBuffer,
            True)

        Me.DoubleBuffered = True

    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)

        Dim g As Graphics = e.Graphics

        g.Clear(Me.BackColor)

        ' Border
        Using borderPen As New Pen(Color.FromArgb(80, 80, 80), 1)
            g.DrawRectangle(
                borderPen,
                0,
                0,
                Me.ClientSize.Width - 1,
                Me.ClientSize.Height - 1)
        End Using

        ' Calculate percentage
        Dim percentage As Double =
            (Me.Value - Me.Minimum) /
            CDbl(Me.Maximum - Me.Minimum)

        percentage = Math.Max(0, Math.Min(1, percentage))

        ' Calculate fill width
        Dim fillWidth As Integer =
            CInt((Me.ClientSize.Width - 2) * percentage)

        ' Colored fill
        If fillWidth > 0 Then

            Dim fillRect As New Rectangle(
                1,
                1,
                fillWidth,
                Me.ClientSize.Height - 2)

            Using fillBrush As New SolidBrush(Me.BarColor)
                g.FillRectangle(fillBrush, fillRect)
            End Using

        End If

    End Sub

End Class