
namespace RawdiskHttp;

public class TempDirectory(DirectoryInfo directoryInfo) : IDisposable
{
    public static TempDirectory Create()
    {
        var rnd = Random.Shared.Next(0x10000000, int.MaxValue);
        var temp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp", $"winspd{rnd:x08}");
        return new(new(temp));
    }

    public DirectoryInfo DirectoryInfo => directoryInfo;

    public void ExportResouceFilesToDirectory(string resourcePath)
    {
        DirectoryInfo.Create();
        var asm = typeof(SetupApi.SetupApi).Assembly;
        var res = asm.GetManifestResourceNames();
        foreach (var resName in res)
        {
            var fNameIdx = resName.LastIndexOf(resourcePath);
            if (fNameIdx == -1)
            {
                continue;
            }

            var fName = resName[(fNameIdx + resourcePath.Length)..];
            var s = asm.GetManifestResourceStream(resName) ?? throw new InvalidOperationException(resName);
            using var f = File.OpenWrite(Path.Combine(DirectoryInfo.FullName, fName));
            s.CopyTo(f);
        }
    }

    public virtual void Dispose()
    {
        if (directoryInfo.Exists)
        {
            try
            {
                directoryInfo.Delete(true);
            }
            catch
            {
                // ignore
            }
        }
        GC.SuppressFinalize(this);
    }

    ~TempDirectory()
    {
        Dispose();
    }
}
