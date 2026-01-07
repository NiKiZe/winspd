
using System.Runtime.InteropServices;

namespace SetupApi;

public static partial class SetupApi
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SP_DEVINFO_DATA
    {
        public int Size;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;

        public static unsafe SP_DEVINFO_DATA Create() => new() { Size = sizeof(SP_DEVINFO_DATA) };
    }
}
