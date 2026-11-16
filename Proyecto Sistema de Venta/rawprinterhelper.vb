Imports System.ComponentModel
Imports System.Runtime.InteropServices

''' <summary>
''' Envía bytes "crudos" a una impresora de Windows, sin pasar por el controlador.
''' Así se mandan los comandos ESC/POS a las impresoras térmicas de tickets.
''' </summary>
Public Class RawPrinterHelper

    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Class DOCINFOW
        <MarshalAs(UnmanagedType.LPWStr)> Public pDocName As String
        <MarshalAs(UnmanagedType.LPWStr)> Public pOutputFile As String
        <MarshalAs(UnmanagedType.LPWStr)> Public pDataType As String
    End Class

    <DllImport("winspool.drv", EntryPoint:="OpenPrinterW", SetLastError:=True, CharSet:=CharSet.Unicode, ExactSpelling:=True)>
    Private Shared Function OpenPrinter(nombre As String, ByRef hPrinter As IntPtr, pDefault As IntPtr) As Boolean
    End Function

    <DllImport("winspool.drv", EntryPoint:="ClosePrinter", SetLastError:=True, ExactSpelling:=True)>
    Private Shared Function ClosePrinter(hPrinter As IntPtr) As Boolean
    End Function

    <DllImport("winspool.drv", EntryPoint:="StartDocPrinterW", SetLastError:=True, CharSet:=CharSet.Unicode, ExactSpelling:=True)>
    Private Shared Function StartDocPrinter(hPrinter As IntPtr, nivel As Integer, <[In](), MarshalAs(UnmanagedType.LPStruct)> di As DOCINFOW) As Integer
    End Function

    <DllImport("winspool.drv", EntryPoint:="EndDocPrinter", SetLastError:=True, ExactSpelling:=True)>
    Private Shared Function EndDocPrinter(hPrinter As IntPtr) As Boolean
    End Function

    <DllImport("winspool.drv", EntryPoint:="StartPagePrinter", SetLastError:=True, ExactSpelling:=True)>
    Private Shared Function StartPagePrinter(hPrinter As IntPtr) As Boolean
    End Function

    <DllImport("winspool.drv", EntryPoint:="EndPagePrinter", SetLastError:=True, ExactSpelling:=True)>
    Private Shared Function EndPagePrinter(hPrinter As IntPtr) As Boolean
    End Function

    <DllImport("winspool.drv", EntryPoint:="WritePrinter", SetLastError:=True, ExactSpelling:=True)>
    Private Shared Function WritePrinter(hPrinter As IntPtr, pBytes As IntPtr, cantidad As Integer, ByRef escritos As Integer) As Boolean
    End Function

    ''' <summary>Envía los bytes a la impresora indicada. Lanza una excepción si Windows la rechaza.</summary>
    Public Shared Sub EnviarBytes(nombreImpresora As String, datos() As Byte, Optional nombreDocumento As String = "Ticket de venta")
        If String.IsNullOrEmpty(nombreImpresora) Then Throw New InvalidOperationException("No hay una impresora de tickets seleccionada. Elíjala en Configuración.")
        If datos Is Nothing OrElse datos.Length = 0 Then Return

        Dim hPrinter As IntPtr = IntPtr.Zero
        If Not OpenPrinter(nombreImpresora, hPrinter, IntPtr.Zero) Then
            Throw New Win32Exception(Marshal.GetLastWin32Error(), "No se pudo abrir la impresora """ & nombreImpresora & """.")
        End If

        Dim memoria As IntPtr = IntPtr.Zero
        Try
            Dim di As New DOCINFOW()
            di.pDocName = nombreDocumento
            di.pDataType = "RAW"
            If StartDocPrinter(hPrinter, 1, di) = 0 Then Throw New Win32Exception(Marshal.GetLastWin32Error())
            Try
                If Not StartPagePrinter(hPrinter) Then Throw New Win32Exception(Marshal.GetLastWin32Error())
                memoria = Marshal.AllocCoTaskMem(datos.Length)
                Marshal.Copy(datos, 0, memoria, datos.Length)
                Dim escritos As Integer = 0
                If Not WritePrinter(hPrinter, memoria, datos.Length, escritos) Then Throw New Win32Exception(Marshal.GetLastWin32Error())
                EndPagePrinter(hPrinter)
            Finally
                EndDocPrinter(hPrinter)
            End Try
        Finally
            If memoria <> IntPtr.Zero Then Marshal.FreeCoTaskMem(memoria)
            ClosePrinter(hPrinter)
        End Try
    End Sub

End Class
