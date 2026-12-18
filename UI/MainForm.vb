Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms
Public Class MainForm
    Inherits Form
    Private ReadOnly _preset As New ComboBox()
    Private ReadOnly _grid As New DataGridView()
    Private ReadOnly _detail As New TextBox()
    Private ReadOnly _status As New Label()
    Private _results As New List(Of TenkenResult)()
    Public Sub New()
        Text = Edition.AppName & " v" & Edition.VersionText
        Width = 1180 : Height = 720 : Font = New Font("Yu Gothic UI", 10)
        _grid.Dock = DockStyle.Fill : _grid.ReadOnly = True : _grid.AllowUserToAddRows = False
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect : _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        For Each h In {"ファイル", "判定", "形式", "ピクセル", "解像度", "カラーモード", "指摘数"}
            _grid.Columns.Add(h, h)
        Next
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 60, .Padding = New Padding(10)}
        top.Controls.Add(New Label With {.Text = "入稿プリセット:", .Left = 10, .Top = 18, .Width = 120})
        _preset.Left = 140 : _preset.Top = 14 : _preset.Width = 300 : _preset.DropDownStyle = ComboBoxStyle.DropDownList
        For Each p In TenkenEngine.BasicPresets() : _preset.Items.Add(p.Name) : Next
        _preset.SelectedIndex = 0 : top.Controls.Add(_preset)
        Dim btn As New Button With {.Text = "原稿ファイルを選んで点検(読み取りのみ)", .Left = 460, .Top = 10, .Width = 340, .Height = 40}
        AddHandler btn.Click, Sub() PickFile()
        top.Controls.Add(btn)
        _detail.Dock = DockStyle.Bottom : _detail.Height = 150 : _detail.Multiline = True : _detail.ReadOnly = True
        _detail.ScrollBars = ScrollBars.Vertical
        _detail.Text = "原稿ファイルを選ぶと、サイズ・解像度・塗り足しを点検します。ファイルは変更しません。" & vbLf & "有料版ではフォルダ一括点検・連番チェック・カスタムプリセット・レポート出力が使えます。"
        AddHandler _grid.SelectionChanged, Sub() ShowDetail()
        _status.Dock = DockStyle.Bottom : _status.Height = 30
        Dim ad As New Label With {.Dock = DockStyle.Bottom, .Height = 34, .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = Color.FromArgb(255, 243, 205), .Text = "広告: 有料版ではフォルダ一括点検・欠番チェック・表紙見開き計算・レポート出力が使えます"}
        Controls.Add(_grid) : Controls.Add(top) : Controls.Add(_detail) : Controls.Add(_status) : Controls.Add(ad)
    End Sub
    Private Function CurrentPreset() As Preset
        Return TenkenEngine.BasicPresets()(_preset.SelectedIndex)
    End Function
    Public Sub LoadDemoData()
        _results = TenkenEngine.DemoInfos().Select(Function(i) TenkenEngine.Check(i, CurrentPreset())).ToList()
        RefreshGrid()
    End Sub
    Private Sub PickFile()
        Using dlg As New OpenFileDialog With {.Filter = "原稿画像|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff"}
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            _results = New List(Of TenkenResult) From {TenkenEngine.Check(ImageHeader.Read(dlg.FileName), CurrentPreset())}
            RefreshGrid()
        End Using
    End Sub
    Private Sub RefreshGrid()
        _grid.Rows.Clear()
        For Each r In _results
            Dim idx = _grid.Rows.Add(Path.GetFileName(r.Info.Path), r.Verdict, r.Info.Format,
                $"{r.Info.WidthPx}x{r.Info.HeightPx}", If(r.Info.DpiX > 0, r.Info.DpiX.ToString("0") & "dpi", "なし"),
                r.Info.ColorMode, r.Issues.Count.ToString())
            _grid.Rows(idx).Tag = r
            If r.Verdict = "NG" Then _grid.Rows(idx).DefaultCellStyle.BackColor = Color.FromArgb(248, 215, 218)
            If r.Verdict = "注意" Then _grid.Rows(idx).DefaultCellStyle.BackColor = Color.FromArgb(255, 243, 205)
            If r.Verdict = "OK" Then _grid.Rows(idx).DefaultCellStyle.BackColor = Color.FromArgb(212, 237, 218)
        Next
        _status.Text = $"点検 {_results.Count}件 / OK {_results.Where(Function(r) r.Verdict = "OK").Count()} / 注意 {_results.Where(Function(r) r.Verdict = "注意").Count()} / NG {_results.Where(Function(r) r.Verdict = "NG").Count()}"
        ShowDetail()
    End Sub
    Private Sub ShowDetail()
        If _grid.CurrentRow Is Nothing Then Return
        Dim r = TryCast(_grid.CurrentRow.Tag, TenkenResult)
        If r IsNot Nothing Then _detail.Text = TenkenEngine.Describe(r, CurrentPreset())
    End Sub
End Class
