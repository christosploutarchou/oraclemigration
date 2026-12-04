Imports System.Windows.Forms
Imports System.Drawing

Public Class ProgressBarEx
    Inherits ProgressBar

    Public Sub New()

        SetStyle(ControlStyles.UserPaint, True)

    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)

        Dim rect = e.ClipRectangle

        e.Graphics.FillRectangle(Brushes.DimGray, rect)

        rect.Width = CInt(rect.Width * Value / Maximum)

        e.Graphics.FillRectangle(Brushes.LimeGreen, 0, 0, rect.Width, rect.Height)

    End Sub

End Class