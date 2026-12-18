Public Class Preset
    Public Property Name As String = ""
    Public Property TrimWidthMm As Double = 182
    Public Property TrimHeightMm As Double = 257
    Public Property BleedMm As Double = 3
    Public Property TargetDpi As Integer = 350
    Public Property ExpectGrayscale As Boolean = False
End Class
Public Class TenkenResult
    Public Property Info As ImageInfo
    Public Property Verdict As String = ""
    Public Property Issues As New List(Of String)()
    Public Property RequiredWidthPx As Integer = 0
    Public Property RequiredHeightPx As Integer = 0
End Class
Public Module TenkenEngine
    Public Function BasicPresets() As List(Of Preset)
        Return New List(Of Preset) From {
            New Preset With {.Name = "B5 本文(350dpi)", .TrimWidthMm = 182, .TrimHeightMm = 257, .TargetDpi = 350},
            New Preset With {.Name = "B5 表紙(350dpi)", .TrimWidthMm = 182, .TrimHeightMm = 257, .TargetDpi = 350},
            New Preset With {.Name = "A5 本文(350dpi)", .TrimWidthMm = 148, .TrimHeightMm = 210, .TargetDpi = 350},
            New Preset With {.Name = "A4(350dpi)", .TrimWidthMm = 210, .TrimHeightMm = 297, .TargetDpi = 350},
            New Preset With {.Name = "B6(350dpi)", .TrimWidthMm = 128, .TrimHeightMm = 182, .TargetDpi = 350},
            New Preset With {.Name = "B5 線画(600dpi)", .TrimWidthMm = 182, .TrimHeightMm = 257, .TargetDpi = 600, .ExpectGrayscale = True}}
    End Function
    Public Function RequiredPx(mm As Double, dpi As Integer) As Integer
        Return CInt(Math.Ceiling(mm / 25.4 * dpi))
    End Function
    Public Function Check(info As ImageInfo, preset As Preset) As TenkenResult
        Dim r As New TenkenResult With {.Info = info}
        r.RequiredWidthPx = RequiredPx(preset.TrimWidthMm + preset.BleedMm * 2, preset.TargetDpi)
        r.RequiredHeightPx = RequiredPx(preset.TrimHeightMm + preset.BleedMm * 2, preset.TargetDpi)
        If info.ErrorText <> "" Then
            r.Issues.Add("読めません: " & info.ErrorText) : r.Verdict = "NG" : Return r
        End If
        If info.WidthPx < r.RequiredWidthPx OrElse info.HeightPx < r.RequiredHeightPx Then
            r.Issues.Add($"ピクセル不足: 必要 {r.RequiredWidthPx}x{r.RequiredHeightPx}px(塗り足し{preset.BleedMm}mm込み)に対して {info.WidthPx}x{info.HeightPx}px です。")
        End If
        If info.WidthPx > r.RequiredWidthPx * 1.05 OrElse info.HeightPx > r.RequiredHeightPx * 1.05 Then
            r.Issues.Add("必要よりかなり大きいサイズです。仕上がりサイズ指定が合っているか確認してください。")
        End If
        If info.DpiX <= 0 Then
            r.Issues.Add("解像度(dpi)情報がありません。印刷所指定のdpiに設定して書き出してください。")
        ElseIf info.DpiX < preset.TargetDpi * 0.98 Then
            r.Issues.Add($"解像度が不足しています: {info.DpiX:0}dpi(指定{preset.TargetDpi}dpi)。")
        End If
        If preset.ExpectGrayscale AndAlso Not info.ColorMode.Contains("グレー") Then
            r.Issues.Add($"モノクロ原稿のはずですがカラーモードが {info.ColorMode} です。")
        End If
        If info.ColorMode.Contains("インデックス") Then r.Issues.Add("インデックスカラーは印刷入稿に不向きです。RGB/CMYK/グレースケールへ変換してください。")
        If info.HasAlpha Then r.Issues.Add("透過(アルファ)を含んでいます。背景を統合して書き出してください。")
        If info.Format = "GIF" Then r.Issues.Add("GIFは印刷入稿形式として通常使えません。")
        Dim hasNg = r.Issues.Any(Function(s) s.Contains("不足") OrElse s.Contains("読めません"))
        r.Verdict = If(hasNg, "NG", If(r.Issues.Count > 0, "注意", "OK"))
        Return r
    End Function
    Public Function Describe(r As TenkenResult, preset As Preset) As String
        Dim i = r.Info
        Dim lines As New List(Of String) From {
            $"判定: {r.Verdict}",
            $"形式: {i.Format} / {i.WidthPx}x{i.HeightPx}px / 解像度 {If(i.DpiX > 0, i.DpiX.ToString("0") & "dpi", "情報なし")} / {i.ColorMode}",
            $"必要サイズ: {r.RequiredWidthPx}x{r.RequiredHeightPx}px({preset.Name}、塗り足し{preset.BleedMm}mm)"}
        If r.Issues.Count = 0 Then lines.Add("問題は見つかりませんでした。") Else lines.AddRange(r.Issues.Select(Function(s) "・" & s))
        Return String.Join(vbCrLf, lines)
    End Function
    Public Function DemoInfos() As List(Of ImageInfo)
        Return New List(Of ImageInfo) From {
            New ImageInfo With {.Path = "p001.png(ダミー)", .Format = "PNG", .WidthPx = 2591, .HeightPx = 3625, .DpiX = 350, .DpiY = 350, .ColorMode = "グレースケール"},
            New ImageInfo With {.Path = "p002.png(ダミー)", .Format = "PNG", .WidthPx = 1820, .HeightPx = 2570, .DpiX = 254, .DpiY = 254, .ColorMode = "RGB"},
            New ImageInfo With {.Path = "cover.jpg(ダミー)", .Format = "JPEG", .WidthPx = 2591, .HeightPx = 3625, .DpiX = 350, .DpiY = 350, .ColorMode = "CMYK/YCCK"}}
    End Function
End Module
