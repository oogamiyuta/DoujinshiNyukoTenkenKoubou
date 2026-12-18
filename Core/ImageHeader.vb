Imports System.IO
Public Class ImageInfo
    Public Property Path As String = ""
    Public Property Format As String = "不明"
    Public Property WidthPx As Integer = 0
    Public Property HeightPx As Integer = 0
    Public Property DpiX As Double = 0
    Public Property DpiY As Double = 0
    Public Property ColorMode As String = "不明"
    Public Property HasAlpha As Boolean = False
    Public Property ErrorText As String = ""
End Class
''' <summary>画像ヘッダーを自前解析する(外部ライブラリ不使用)。ピクセル内容は読まない。</summary>
Public Module ImageHeader
    Public Function Read(path As String) As ImageInfo
        Dim info As New ImageInfo With {.Path = path}
        Try
            Dim bytes = File.ReadAllBytes(path)
            Parse(bytes, info)
        Catch ex As Exception
            info.ErrorText = ex.Message
        End Try
        Return info
    End Function
    Public Sub Parse(bytes As Byte(), info As ImageInfo)
        If bytes.Length >= 8 AndAlso bytes(0) = &H89 AndAlso bytes(1) = &H50 Then
            ParsePng(bytes, info)
        ElseIf bytes.Length >= 3 AndAlso bytes(0) = &HFF AndAlso bytes(1) = &HD8 Then
            ParseJpeg(bytes, info)
        ElseIf bytes.Length >= 2 AndAlso bytes(0) = &H42 AndAlso bytes(1) = &H4D Then
            ParseBmp(bytes, info)
        ElseIf bytes.Length >= 6 AndAlso bytes(0) = &H47 AndAlso bytes(1) = &H49 Then
            ParseGif(bytes, info)
        ElseIf bytes.Length >= 4 AndAlso ((bytes(0) = &H49 AndAlso bytes(1) = &H49) OrElse (bytes(0) = &H4D AndAlso bytes(1) = &H4D)) Then
            ParseTiff(bytes, info)
        Else
            info.ErrorText = "対応していない形式です(PNG/JPEG/BMP/GIF/TIFFのみ)。"
        End If
    End Sub
    Private Function Be32(b As Byte(), o As Integer) As Integer
        Return (CInt(b(o)) << 24) Or (CInt(b(o + 1)) << 16) Or (CInt(b(o + 2)) << 8) Or b(o + 3)
    End Function
    Private Sub ParsePng(b As Byte(), info As ImageInfo)
        info.Format = "PNG"
        Dim pos = 8
        While pos + 8 <= b.Length
            Dim len = Be32(b, pos)
            Dim typ = Text.Encoding.ASCII.GetString(b, pos + 4, 4)
            If typ = "IHDR" AndAlso pos + 8 + 13 <= b.Length Then
                info.WidthPx = Be32(b, pos + 8) : info.HeightPx = Be32(b, pos + 12)
                Dim colorType = b(pos + 17)
                Select Case colorType
                    Case 0 : info.ColorMode = "グレースケール"
                    Case 2 : info.ColorMode = "RGB"
                    Case 3 : info.ColorMode = "インデックスカラー"
                    Case 4 : info.ColorMode = "グレースケール+アルファ" : info.HasAlpha = True
                    Case 6 : info.ColorMode = "RGBA" : info.HasAlpha = True
                    Case Else : info.ColorMode = "不明(colorType=" & colorType & ")"
                End Select
            ElseIf typ = "pHYs" AndAlso pos + 8 + 9 <= b.Length Then
                Dim ppx = Be32(b, pos + 8) : Dim ppy = Be32(b, pos + 12) : Dim unit = b(pos + 16)
                If unit = 1 Then info.DpiX = ppx * 0.0254 : info.DpiY = ppy * 0.0254
            ElseIf typ = "tRNS" Then
                info.HasAlpha = True
            ElseIf typ = "IEND" Then
                Exit While
            End If
            If len < 0 Then Exit While
            pos += 12 + len
        End While
    End Sub
    Private Sub ParseJpeg(b As Byte(), info As ImageInfo)
        info.Format = "JPEG"
        Dim pos = 2
        While pos + 4 <= b.Length
            If b(pos) <> &HFF Then Exit While
            Dim marker = b(pos + 1)
            If marker = &HD9 OrElse marker = &HDA Then Exit While
            Dim len = (CInt(b(pos + 2)) << 8) Or b(pos + 3)
            If len < 2 Then Exit While
            If marker = &HE0 AndAlso pos + 2 + len <= b.Length AndAlso len >= 16 Then
                Dim unit = b(pos + 11)
                Dim dx = (CInt(b(pos + 12)) << 8) Or b(pos + 13)
                Dim dy = (CInt(b(pos + 14)) << 8) Or b(pos + 15)
                If unit = 1 Then info.DpiX = dx : info.DpiY = dy
                If unit = 2 Then info.DpiX = dx * 2.54 : info.DpiY = dy * 2.54
            ElseIf (marker >= &HC0 AndAlso marker <= &HCF) AndAlso marker <> &HC4 AndAlso marker <> &HC8 AndAlso marker <> &HCC Then
                If pos + 2 + len <= b.Length AndAlso len >= 8 Then
                    info.HeightPx = (CInt(b(pos + 5)) << 8) Or b(pos + 6)
                    info.WidthPx = (CInt(b(pos + 7)) << 8) Or b(pos + 8)
                    Dim comps = b(pos + 9)
                    info.ColorMode = If(comps = 1, "グレースケール", If(comps = 3, "RGB/YCbCr", If(comps = 4, "CMYK/YCCK", "不明(" & comps & "成分)")))
                End If
                Exit While
            End If
            pos += 2 + len
        End While
    End Sub
    Private Sub ParseBmp(b As Byte(), info As ImageInfo)
        info.Format = "BMP"
        If b.Length < 54 Then info.ErrorText = "BMPヘッダーが短すぎます。" : Return
        info.WidthPx = BitConverter.ToInt32(b, 18)
        info.HeightPx = Math.Abs(BitConverter.ToInt32(b, 22))
        Dim ppmX = BitConverter.ToInt32(b, 38) : Dim ppmY = BitConverter.ToInt32(b, 42)
        If ppmX > 0 Then info.DpiX = ppmX * 0.0254
        If ppmY > 0 Then info.DpiY = ppmY * 0.0254
        Dim bpp = BitConverter.ToInt16(b, 28)
        info.ColorMode = If(bpp <= 8, "インデックスカラー", "RGB")
        info.HasAlpha = (bpp = 32)
    End Sub
    Private Sub ParseGif(b As Byte(), info As ImageInfo)
        info.Format = "GIF"
        If b.Length < 10 Then info.ErrorText = "GIFヘッダーが短すぎます。" : Return
        info.WidthPx = BitConverter.ToUInt16(b, 6)
        info.HeightPx = BitConverter.ToUInt16(b, 8)
        info.ColorMode = "インデックスカラー"
    End Sub
    Private Sub ParseTiff(b As Byte(), info As ImageInfo)
        info.Format = "TIFF"
        Dim little = (b(0) = &H49)
        Dim U16 = Function(o As Integer) If(little, CInt(BitConverter.ToUInt16(b, o)), (CInt(b(o)) << 8) Or b(o + 1))
        Dim U32 = Function(o As Integer) If(little, BitConverter.ToUInt32(b, o), (CUInt(b(o)) << 24) Or (CUInt(b(o + 1)) << 16) Or (CUInt(b(o + 2)) << 8) Or b(o + 3))
        If b.Length < 8 Then info.ErrorText = "TIFFヘッダーが短すぎます。" : Return
        Dim ifd = CInt(U32(4))
        If ifd + 2 > b.Length Then info.ErrorText = "TIFF IFDが読めません。" : Return
        Dim count = U16(ifd)
        Dim resUnit = 2 : Dim xRes As Double = 0 : Dim yRes As Double = 0 : Dim photo = -1 : Dim samples = 0
        For i = 0 To count - 1
            Dim e = ifd + 2 + i * 12
            If e + 12 > b.Length Then Exit For
            Dim tag = U16(e) : Dim typ = U16(e + 2)
            Dim val As Long = If(typ = 3, U16(e + 8), CLng(U32(e + 8)))
            Select Case tag
                Case 256 : info.WidthPx = CInt(val)
                Case 257 : info.HeightPx = CInt(val)
                Case 262 : photo = CInt(val)
                Case 277 : samples = CInt(val)
                Case 282 : xRes = Rational(b, CInt(U32(e + 8)), little)
                Case 283 : yRes = Rational(b, CInt(U32(e + 8)), little)
                Case 296 : resUnit = CInt(val)
                Case 338 : info.HasAlpha = True
            End Select
        Next
        If resUnit = 2 Then info.DpiX = xRes : info.DpiY = yRes
        If resUnit = 3 Then info.DpiX = xRes * 2.54 : info.DpiY = yRes * 2.54
        info.ColorMode = If(photo = 5, "CMYK", If(photo = 1 OrElse photo = 0, "グレースケール", If(samples >= 3, "RGB", "不明")))
    End Sub
    Private Function Rational(b As Byte(), offset As Integer, little As Boolean) As Double
        If offset + 8 > b.Length Then Return 0
        Dim num = If(little, BitConverter.ToUInt32(b, offset), (CUInt(b(offset)) << 24) Or (CUInt(b(offset + 1)) << 16) Or (CUInt(b(offset + 2)) << 8) Or b(offset + 3))
        Dim den = If(little, BitConverter.ToUInt32(b, offset + 4), (CUInt(b(offset + 4)) << 24) Or (CUInt(b(offset + 5)) << 16) Or (CUInt(b(offset + 6)) << 8) Or b(offset + 7))
        Return If(den = 0, 0, num / den)
    End Function
End Module
