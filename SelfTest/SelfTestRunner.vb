Imports System.IO
Public Module SelfTestRunner

    Private _pass As Integer = 0
    Private _fail As Integer = 0
    Private ReadOnly _lines As New List(Of String)()
    Private Sub Check(name As String, cond As Boolean)
        If cond Then _pass += 1 : _lines.Add("PASS: " & name) Else _fail += 1 : _lines.Add("FAIL: " & name)
    End Sub
    Private Function Finish(outDir As String) As Integer
        Directory.CreateDirectory(outDir)
        _lines.Add($"結果: {_pass}/{_pass + _fail} 合格")
        File.WriteAllLines(Path.Combine(outDir, "selftest-result.txt"), _lines, New Text.UTF8Encoding(False))
        Console.WriteLine(String.Join(vbLf, _lines))
        Return If(_fail = 0, 0, 1)
    End Function

    Private Function PngBytes(w As Integer, h As Integer, colorType As Byte, dpi As Integer) As Byte()
        Dim ms As New MemoryStream()
        ms.Write({&H89, &H50, &H4E, &H47, &HD, &HA, &H1A, &HA}, 0, 8)
        Dim WriteChunk = Sub(typ As String, data As Byte())
                             Dim len = BitConverter.GetBytes(data.Length) : Array.Reverse(len) : ms.Write(len, 0, 4)
                             ms.Write(Text.Encoding.ASCII.GetBytes(typ), 0, 4) : ms.Write(data, 0, data.Length)
                             ms.Write({0, 0, 0, 0}, 0, 4)
                         End Sub
        Dim ihdr(12) As Byte
        Dim wb = BitConverter.GetBytes(w) : Array.Reverse(wb) : Array.Copy(wb, 0, ihdr, 0, 4)
        Dim hb = BitConverter.GetBytes(h) : Array.Reverse(hb) : Array.Copy(hb, 0, ihdr, 4, 4)
        ihdr(8) = 8 : ihdr(9) = colorType
        WriteChunk("IHDR", ihdr)
        If dpi > 0 Then
            Dim ppm = CInt(dpi / 0.0254)
            Dim phys(8) As Byte
            Dim pb = BitConverter.GetBytes(ppm) : Array.Reverse(pb)
            Array.Copy(pb, 0, phys, 0, 4) : Array.Copy(pb, 0, phys, 4, 4) : phys(8) = 1
            WriteChunk("pHYs", phys)
        End If
        WriteChunk("IEND", {})
        Return ms.ToArray()
    End Function
    Public Function Run(outDir As String) As Integer
        Dim preset = TenkenEngine.BasicPresets()(0)
        Check("B5塗り足し込み必要幅", TenkenEngine.RequiredPx(188, 350) = 2591)
        Check("B5塗り足し込み必要高", TenkenEngine.RequiredPx(263, 350) = 3625)
        Dim info As New ImageInfo()
        ImageHeader.Parse(PngBytes(2591, 3625, 0, 350), info)
        Check("PNG解析サイズ", info.WidthPx = 2591 AndAlso info.HeightPx = 3625)
        Check("PNGグレースケール", info.ColorMode = "グレースケール")
        Check("PNG解像度", Math.Abs(info.DpiX - 350) < 2)
        Check("適合原稿はOK", TenkenEngine.Check(info, preset).Verdict = "OK")
        Dim small As New ImageInfo()
        ImageHeader.Parse(PngBytes(1000, 1400, 2, 72), small)
        Dim rSmall = TenkenEngine.Check(small, preset)
        Check("小さい原稿はNG", rSmall.Verdict = "NG")
        Check("ピクセル不足を指摘", rSmall.Issues.Any(Function(s) s.Contains("ピクセル不足")))
        Check("解像度不足を指摘", rSmall.Issues.Any(Function(s) s.Contains("解像度が不足")))
        Dim noDpi As New ImageInfo()
        ImageHeader.Parse(PngBytes(2591, 3625, 6, 0), noDpi)
        Dim rNo = TenkenEngine.Check(noDpi, preset)
        Check("dpiなし+透過は注意", rNo.Verdict = "注意" AndAlso rNo.Issues.Any(Function(s) s.Contains("透過")))
        Dim bmp(53) As Byte : bmp(0) = &H42 : bmp(1) = &H4D
        BitConverter.GetBytes(800).CopyTo(bmp, 18) : BitConverter.GetBytes(600).CopyTo(bmp, 22)
        BitConverter.GetBytes(13780).CopyTo(bmp, 38) : BitConverter.GetBytes(13780).CopyTo(bmp, 42)
        BitConverter.GetBytes(CShort(24)).CopyTo(bmp, 28)
        Dim bmpInfo As New ImageInfo() : ImageHeader.Parse(bmp, bmpInfo)
        Check("BMP解析", bmpInfo.WidthPx = 800 AndAlso Math.Abs(bmpInfo.DpiX - 350) < 2)
        Dim gif As Byte() = {&H47, &H49, &H46, &H38, &H39, &H61, &H20, &H3, &H58, &H2, 0, 0}
        Dim gifInfo As New ImageInfo() : ImageHeader.Parse(gif, gifInfo)
        Check("GIF解析", gifInfo.WidthPx = 800 AndAlso gifInfo.HeightPx = 600)
        Check("GIFは注意指摘", TenkenEngine.Check(gifInfo, preset).Issues.Any(Function(s) s.Contains("GIF")))
        Dim unknown As New ImageInfo() : ImageHeader.Parse({1, 2, 3}, unknown)
        Check("不明形式はNG", TenkenEngine.Check(unknown, preset).Verdict = "NG")
        Dim demo = TenkenEngine.DemoInfos()
        Check("ダミー3件", demo.Count = 3)
        Check("説明文に判定", TenkenEngine.Describe(TenkenEngine.Check(demo(0), preset), preset).Contains("判定:"))
        Return Finish(outDir)
    End Function
End Module
