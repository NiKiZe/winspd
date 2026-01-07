
using System.Runtime.InteropServices;

namespace SetupApi;

public static partial class SetupApi
{
    [LibraryImport(nameof(SetupApi), SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static unsafe partial SafeDeviceInfoSetHandle SetupDiGetClassDevsW(
        Guid* classGuid,
        string? enumerator,
        IntPtr hwndParent,
        GetClassDevsFlags flags);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetupDiEnumDeviceInfo(
        SafeDeviceInfoSetHandle deviceInfoSet,
        int memberIndex,
        ref SP_DEVINFO_DATA deviceInfoData);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetupDiGetDeviceRegistryPropertyW(
        SafeDeviceInfoSetHandle deviceInfoSet,
        ref SP_DEVINFO_DATA deviceInfoData,
        SetupDiGetDeviceRegistryPropertyEnum property,
        out REG propertyRegDataType,
        Span<byte> propertyBuffer,
        uint propertyBufferSize,
        out uint requiredSize);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiDestroyDeviceInfoList(
        IntPtr deviceInfoSet);

    [LibraryImport(nameof(SetupApi), SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetupDiGetINFClassW(
        string infPath,
        out Guid classGuid,
        Span<char> className,
        uint classNameSize,
        out uint requiredSize);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    internal static partial SafeDeviceInfoSetHandle SetupDiCreateDeviceInfoList(
        Guid classGuid,
        IntPtr hwndParent);

    [LibraryImport(nameof(SetupApi), SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetupDiCreateDeviceInfoW(
        SafeDeviceInfoSetHandle hDevInfo,
        Span<char> deviceName,
        Guid classGuid,
        string? deviceDescription,
        IntPtr owner,
        uint creationFlags,
        ref SP_DEVINFO_DATA deviceInfoData);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetupDiSetDeviceRegistryPropertyW(
        SafeDeviceInfoSetHandle hDevInfo,
        ref SP_DEVINFO_DATA deviceInfoData,
        SetupDiGetDeviceRegistryPropertyEnum property,
        Span<byte> propertyBuffer,
        uint propertyBufferSize);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetupDiCallClassInstaller(
        uint installFunction,
        SafeDeviceInfoSetHandle hDevInfo,
        SP_DEVINFO_DATA deviceInfoData);

    [LibraryImport(nameof(SetupApi), SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static unsafe partial bool SetupDiGetDeviceInstallParamsW(
        SafeDeviceInfoSetHandle hDevInfo,
        SP_DEVINFO_DATA deviceInfoData,
        ref SP_DEVINSTALL_PARAMS deviceInstallParams);

    [LibraryImport("NewDev", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool UpdateDriverForPlugAndPlayDevicesW(
        IntPtr hwndParent,
        string hardwareId,
        string fullInfPath,
        uint installFlags,
        [MarshalAs(UnmanagedType.Bool)] out bool rebootRequired);
}
