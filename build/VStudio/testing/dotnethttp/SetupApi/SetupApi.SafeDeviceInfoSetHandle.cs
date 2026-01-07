
using System.Runtime.InteropServices;

namespace SetupApi;

public static partial class SetupApi
{
    public static readonly IntPtr INVALID_HANDLE_VALUE = new(-1);

    /// <summary>A preparsed data handle that can be closed with <see cref="SetupDiDestroyDeviceInfoList"/></summary>
    public class SafeDeviceInfoSetHandle : SafeHandle
    {
        public static readonly SafeDeviceInfoSetHandle Invalid = new();

        public SafeDeviceInfoSetHandle()
            : base(INVALID_HANDLE_VALUE, true)
        {
        }

        public SafeDeviceInfoSetHandle(IntPtr preexistingHandle, bool ownsHandle = true)
            : base(INVALID_HANDLE_VALUE, ownsHandle)
        {
            SetHandle(preexistingHandle);
        }

        public override bool IsInvalid => handle == INVALID_HANDLE_VALUE;

        protected override bool ReleaseHandle() => SetupDiDestroyDeviceInfoList(handle);
    }
}
