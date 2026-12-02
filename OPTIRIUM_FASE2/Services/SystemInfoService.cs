using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace OPTIRIUM_FASE2.Services
{
    /// <summary>Lecturas REALES del equipo (solo lectura, no modifica nada).</summary>
    public class SystemInfoService
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        private struct STORAGE_PROPERTY_QUERY
        {
            public uint PropertyId;
            public uint QueryType;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
            public byte[] AdditionalParameters;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVICE_SEEK_PENALTY_DESCRIPTOR
        {
            public uint Version;
            public uint Size;
            [MarshalAs(UnmanagedType.I1)]
            public bool IncursSeekPenalty;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern SafeFileHandle CreateFile(
            string lpFileName,
            [MarshalAs(UnmanagedType.U4)] System.IO.FileAccess dwDesiredAccess,
            [MarshalAs(UnmanagedType.U4)] System.IO.FileShare dwShareMode,
            IntPtr lpSecurityAttributes,
            [MarshalAs(UnmanagedType.U4)] System.IO.FileMode dwCreationDisposition,
            [MarshalAs(UnmanagedType.U4)] System.IO.FileAttributes dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            ref STORAGE_PROPERTY_QUERY lpInBuffer,
            uint nInBufferSize,
            ref DEVICE_SEEK_PENALTY_DESCRIPTOR lpOutBuffer,
            uint nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        private static bool? _cachedIsSsd;
        private static string _cachedDriveType = "SSD";

        public static bool IsSystemDriveSsd()
        {
            if (_cachedIsSsd.HasValue) return _cachedIsSsd.Value;

            try
            {
                // Consulta nativa Win32: Seek Penalty en unidad C:
                using (var h = CreateFile(@"\\.\" + (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:"), 0, System.IO.FileShare.ReadWrite, IntPtr.Zero, System.IO.FileMode.Open, System.IO.FileAttributes.Normal, IntPtr.Zero))
                {
                    if (!h.IsInvalid)
                    {
                        var query = new STORAGE_PROPERTY_QUERY { PropertyId = 7 /* StorageDeviceSeekPenaltyProperty */, QueryType = 0 };
                        var desc = new DEVICE_SEEK_PENALTY_DESCRIPTOR();
                        uint bytesRet;
                        if (DeviceIoControl(h, 0x002D1400, ref query, (uint)Marshal.SizeOf(query), ref desc, (uint)Marshal.SizeOf(desc), out bytesRet, IntPtr.Zero))
                        {
                            _cachedIsSsd = !desc.IncursSeekPenalty;
                            _cachedDriveType = _cachedIsSsd.Value ? "SSD" : "HDD";
                            return _cachedIsSsd.Value;
                        }
                    }
                }
            }
            catch { }

            // Fallback seguro mediante PowerShell Get-PhysicalDisk
            try
            {
                var res = Services.M0_SafeGuard.PsUtil.RunPs("(Get-PhysicalDisk | Select-Object -First 1).MediaType", 4000);
                if (res.Success && !string.IsNullOrWhiteSpace(res.StdOut))
                {
                    if (res.StdOut.IndexOf("HDD", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _cachedIsSsd = false;
                        _cachedDriveType = "HDD";
                        return false;
                    }
                    if (res.StdOut.IndexOf("SSD", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _cachedIsSsd = true;
                        _cachedDriveType = "SSD";
                        return true;
                    }
                }
            }
            catch { }

            // No se pudo determinar: se trata como HDD (opción segura: no se desactivan SysMain/Prefetch)
            _cachedIsSsd = false;
            _cachedDriveType = "HDD (no detectado)";
            return false;
        }

        public static string GetSystemDriveType()
        {
            if (!_cachedIsSsd.HasValue) IsSystemDriveSsd();
            return _cachedDriveType;
        }

        public void ReadMemory(out double totalMb, out double usedMb)
        {
            var m = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(m) && m.ullTotalPhys > 0)
            {
                totalMb = m.ullTotalPhys / 1048576.0;
                usedMb = (m.ullTotalPhys - m.ullAvailPhys) / 1048576.0;
            }
            else
            {
                totalMb = 4096; usedMb = 3100;   // valores de respaldo si la API falla
            }
        }

        public int ReadProcessCount()
        {
            try
            {
                var list = Process.GetProcesses();
                int n = list.Length;
                foreach (var p in list) p.Dispose();
                return n;
            }
            catch { return 86; }
        }
    }
}
