namespace SetupApi;

public static partial class SetupApi
{
    public enum REG : uint
    {
        /// <summary>No defined value type.</summary>
        REG_NONE = 0,
        /// <summary>A null-terminated string.</summary>
        REG_SZ = 1,
        /// <summary>A null-terminated string that contains unexpanded references to environment variables (for example, "%PATH%").</summary>
        REG_EXPAND_SZ = 2,
        /// <summary>Binary data in any form.</summary>
        REG_BINARY = 3,
        /// <summary>A 32-bit number.</summary>
        REG_DWORD = 4,
        /// <summary>A 32-bit number in big-endian format.</summary>
        REG_DWORD_BIG_ENDIAN = 5,
        /// <summary>A null-terminated Unicode string that contains the target path of a symbolic link.</summary>
        REG_LINK = 6,
        /// <summary>A sequence of null-terminated strings, terminated by an empty string (\0).</summary>
        REG_MULTI_SZ = 7,
        /// <summary></summary>
        REG_RESOURCE_LIST = 8,
        /// <summary></summary>
        REG_FULL_RESOURCE_DESCRIPTOR = 9,
        /// <summary></summary>
        REG_RESOURCE_REQUIREMENTS_LIST = 10,
        /// <summary>A 64-bit number.</summary>
        REG_QWORD = 11,
    }
}
