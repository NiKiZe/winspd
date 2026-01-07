
using System.Runtime.InteropServices;
using System.Text;

namespace SetupApi;

public static partial class SetupApi
{
    public static readonly string HardwareId = @"root\winspd";
    public static bool FindDevice() => FindDevice(HardwareId);
    public static int AddDevice(FileInfo infFile) => AddDevice(HardwareId, infFile);

    public static unsafe bool FindDevice(string hardwareId)
    {
        using var diHandle = SetupDiGetClassDevsW(
            null, null, 0,
            GetClassDevsFlags.DIGCF_ALLCLASSES | GetClassDevsFlags.DIGCF_PRESENT);
        if (diHandle.IsInvalid)
        {
            return false;
        }

        var info = SP_DEVINFO_DATA.Create();
        var propBuf = new byte[1024];
        for (int i = 0; SetupDiEnumDeviceInfo(diHandle, i, ref info); i++)
        {
            if (!SetupDiGetDeviceRegistryPropertyW(diHandle, ref info,
                SetupDiGetDeviceRegistryPropertyEnum.SPDRP_HARDWAREID, out var propertyRegDataType,
                propBuf, (uint)(propBuf.Length - 2), out var requiredSize))
                continue;
            var o = propertyRegDataType switch
            {
                REG.REG_SZ => [Encoding.Unicode.GetString(propBuf, 0, (int)requiredSize - 2)],
                REG.REG_MULTI_SZ => Encoding.Unicode.GetString(propBuf, 0, (int)requiredSize - 2)
                    .Trim('\0').Split('\0'),
                _ => [string.Format("{0} 0x{1}", propertyRegDataType, string.Join("", propBuf.Take((int)requiredSize).Select(x => x.ToString("X2"))))],
            };
            if (o.Any(p => string.Equals(p, hardwareId, StringComparison.OrdinalIgnoreCase)))
                return true;
        }
        var err = Marshal.GetLastPInvokeError();
        if (err == 259) // No more data is available
        {
            return false;
        }
        var msg = Marshal.GetLastPInvokeErrorMessage();
        Console.WriteLine($"{err}: {msg}");

        return false;
    }

    public static int AddDevice(string hardwareId, FileInfo infFile)
    {
        bool rebootRequired = false;
        if (!FindDevice(hardwareId))
        {
            const int MAX_CLASS_NAME_LEN = 32;
            var className = new char[MAX_CLASS_NAME_LEN];
            if (!SetupDiGetINFClassW(infFile.FullName, out var classGuid, className, MAX_CLASS_NAME_LEN, out _))
            {
                return Marshal.GetLastPInvokeError();
            }
            using var diHandle = SetupDiCreateDeviceInfoList(classGuid, 0);
            if (diHandle.IsInvalid)
                goto lasterr;

            var info = SP_DEVINFO_DATA.Create();
            const int DICD_GENERATE_ID = 0x00000001;
            //DICD_INHERIT_CLASSDRVS = 0x00000002;
            if (!SetupDiCreateDeviceInfoW(diHandle, className, classGuid, null, 0, DICD_GENERATE_ID, ref info))
                goto lasterr;

            var propBuf = new byte[256 + 2];
            Encoding.Unicode.GetBytes(hardwareId.AsSpan(), propBuf.AsSpan());
            if (!SetupDiSetDeviceRegistryPropertyW(diHandle, ref info,
                SetupDiGetDeviceRegistryPropertyEnum.SPDRP_HARDWAREID, propBuf, (uint)(propBuf.Length - 2)))
                goto lasterr;

            const uint DIF_REGISTERDEVICE = 0x00000019;
            if (!SetupDiCallClassInstaller(DIF_REGISTERDEVICE, diHandle, info))
                goto lasterr;
            var installParams = SP_DEVINSTALL_PARAMS.Create();
            if (!SetupDiGetDeviceInstallParamsW(diHandle, info, ref installParams))
                goto lasterr;

            rebootRequired = (installParams.Flags & (DevInstallFlags.DI_NEEDREBOOT | DevInstallFlags.DI_NEEDRESTART)) != 0;
        }

        if (!UpdateDriverForPlugAndPlayDevicesW(0, hardwareId, infFile.FullName, 0, out bool rebootRequired1))
            goto lasterr;

        const int ERROR_SUCCESS = 0;
        const int ERROR_SUCCESS_REBOOT_REQUIRED = 3010;
        return (rebootRequired || rebootRequired1) ? ERROR_SUCCESS_REBOOT_REQUIRED : ERROR_SUCCESS;

    lasterr:
        var err = Marshal.GetLastPInvokeError();
        var msg = Marshal.GetPInvokeErrorMessage(err);
        Console.WriteLine($"{err}: {msg}");

        return err;
    }
}
