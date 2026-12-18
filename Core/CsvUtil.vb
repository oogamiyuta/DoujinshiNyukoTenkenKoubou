Imports System.Text
Public Module CsvUtil
    Public Function Escape(value As String) As String
        If value Is Nothing Then Return ""
        Dim q = ChrW(34)
        If value.Contains(",") OrElse value.Contains(q) OrElse value.Contains(vbLf) Then Return q & value.Replace(q, q & q) & q
        Return value
    End Function
    Public Function NonOverwritePath(path As String) As String
        If Not IO.File.Exists(path) Then Return path
        Dim dir = IO.Path.GetDirectoryName(path) : Dim name = IO.Path.GetFileNameWithoutExtension(path) : Dim ext = IO.Path.GetExtension(path)
        Dim n = 2
        While IO.File.Exists(IO.Path.Combine(dir, $"{name}({n}){ext}")) : n += 1 : End While
        Return IO.Path.Combine(dir, $"{name}({n}){ext}")
    End Function
End Module
