/**
 * @file Program.cs
 *
 * @copyright 2018-2020 Bill Zissimopoulos
 * @copyright 2025 Christian I. Nilsson
 */
/*
 * This file is part of WinSpd.
 *
 * You can redistribute it and/or modify it under the terms of the GNU
 * General Public License version 3 as published by the Free Software
 * Foundation.
 *
 * Licensees holding a valid commercial license may use this software
 * in accordance with the commercial license agreement provided in
 * conjunction with the software.  The terms and conditions of any such
 * commercial license agreement shall govern, supersede, and render
 * ineffective any application of the GPLv3 license to this software,
 * notwithstanding of any reference thereto in the software or
 * associated repository.
 */

using Spd;

namespace RawdiskHttp;

class Program
{
    private class CommandLineUsageException(string? message = null)
        : Exception(message)
    {
        public readonly bool HasMessage = message is not null;
    }

    private static bool ArgTo(string[] args, ref int i, ref string? v)
    {
        if (args.Length <= ++i)
            return false;
        v = args[i];
        return true;
    }
    private static bool ArgTo(string[] args, ref int i, ref int v)
    {
        if (args.Length <= ++i)
            return false;
        v = Int32.TryParse(args[i], out int r) ? r : v;
        return true;
    }

    static int Main(string[] args)
    {
        var progName = typeof(Program).Assembly.GetName().Name;
        try
        {
            string? rawDiskUrl = null;
            int blockLength = 512;
            string? productId = "RawDiskHttp-dotnet";
            string? productRevision = "1.0";
            int cacheSupported = 1;
            int debugFlags = 0;
            string? debugLogFile = null;
            string? pipeName = null;
            StorageUnitHost? host = null;
            RawDisk? rawDisk = null;

            int i;
            for (i = 0; args.Length > i; i++)
            {
                string arg = args[i];
                if ('-' != arg[0])
                    break;
                if (!(arg[1] switch
                {
                    '?' => false,
                    'C' => ArgTo(args, ref i, ref cacheSupported),
                    'd' => ArgTo(args, ref i, ref debugFlags),
                    'D' => ArgTo(args, ref i, ref debugLogFile),
                    'u' => ArgTo(args, ref i, ref rawDiskUrl),
                    'i' => ArgTo(args, ref i, ref productId),
                    'l' => ArgTo(args, ref i, ref blockLength),
                    'p' => ArgTo(args, ref i, ref pipeName),
                    'r' => ArgTo(args, ref i, ref productRevision),
                    _ => false,
                })) throw new CommandLineUsageException();
            }

            if (args.Length > i)
                throw new CommandLineUsageException();

            if (rawDiskUrl is null || !Uri.TryCreate(rawDiskUrl, UriKind.RelativeOrAbsolute, out _))
                throw new CommandLineUsageException();

            if (debugLogFile is not null)
                if (0 != StorageUnitHost.SetDebugLogFile(debugLogFile))
                    throw new CommandLineUsageException("cannot open debug log file");

            StorageUnitHost.Log(StorageUnitHost.EVENTLOG_INFORMATION_TYPE,
                $"{progName} -u {rawDiskUrl} -d {debugFlags} -l {blockLength} -i {productId} -r {productRevision} -C {(cacheSupported == 0 ? 0 : 1)} {(pipeName is null ? "" : " -p ")}{pipeName}");

            var httpHandler = new HttpClientHandler();
            var httpClient = new HttpClient(httpHandler)
            {
                BaseAddress = new Uri(rawDiskUrl),
            };
            using var req = new HttpRequestMessage(HttpMethod.Head, (Uri?)null);
            using var resp = httpClient.Send(req);
            var ranges = resp.Headers.AcceptRanges;
            if (ranges is null || ranges.Count == 0)
            {
                StorageUnitHost.Log(StorageUnitHost.EVENTLOG_ERROR_TYPE, "Http request did not return with Range support, use different server that supports range requests");
                return 1;
            }
            var ch = resp.Content.Headers;
            var size = (ulong)ch.ContentLength.GetValueOrDefault();
            StorageUnitHost.Log(StorageUnitHost.EVENTLOG_INFORMATION_TYPE, 
                $"File on server is {size:#,##0} (h{size:x08}) bytes and modified {ch.LastModified:yyyy-MM-dd HH:mm:ss}");

            rawDisk = new RawDisk(httpClient, (uint)blockLength);
            var status = new Spd.Interop.StorageUnitStatus();
            rawDisk.Read(new byte[RawDisk.BLOCK_CACHE_SIZE * blockLength], 0, 1, false, ref status);
            // TODO separate function for EnsureDriverIsInstalled
            if (!SetupApi.SetupApi.FindDevice())
            {
                StorageUnitHost.Log(StorageUnitHost.EVENTLOG_INFORMATION_TYPE,
                    "Driver is missing, must install, Attempting ...");

                foreach (var fi in StorageUnitHost.TempDirectory.DirectoryInfo.EnumerateFiles("*.inf"))
                {
                    StorageUnitHost.Log(StorageUnitHost.EVENTLOG_INFORMATION_TYPE,
                        fi.FullName);
                    if (SetupApi.SetupApi.AddDevice(fi) == 0)
                        break;
                }
            }
            host = new StorageUnitHost(rawDisk)
            {
                ProductId = productId ?? "",
                ProductRevisionLevel = productRevision ?? "",
                WriteProtected = true,
                CacheSupported = 0 != cacheSupported,
                UnmapSupported = false,
                //DeviceType = 7,
            };
            int err;
            if (0 != (err = host.Start(pipeName, (uint)debugFlags)))
                throw new IOException("cannot start storage unit", err);

            Console.CancelKeyPress +=
                delegate (object? sender, ConsoleCancelEventArgs e)
                {
                    host.Shutdown();
                    e.Cancel = true;
                };
            host.Wait();
        }
        catch (CommandLineUsageException ex)
        {
            StorageUnitHost.Log(StorageUnitHost.EVENTLOG_ERROR_TYPE,
                    (ex.HasMessage ? $"{ex.Message}\n" : "") +
                    $"usage: {progName} OPTIONS\n" +
                    "\n" +
                    "options:\n" +
                    "    -u RawDiskURL                       Storage unit URL, must support range requests\n" +
                    "    -l BlockLength                      Storage unit block length\n" +
                    "    -i ProductId                        1-16 chars\n" +
                    "    -r ProductRevision                  1-4 chars\n" +
                    "    -C 0|1                              Disable/enable cache (deflt: enable)\n" +
                    "    -d -1                               Debug flags\n" +
                    "    -D DebugLogFile                     Debug log file; - for stderr\n" +
                    "    -p \\\\.\\pipe\\PipeName                Listen on pipe; omit to use driver\n"
                    );
            Environment.ExitCode = 87/*ERROR_INVALID_PARAMETER*/;
        }
        catch (Exception ex)
        {
            if (ex is TypeInitializationException && ex.InnerException is not null)
                ex = ex.InnerException;

            StorageUnitHost.Log(StorageUnitHost.EVENTLOG_ERROR_TYPE, ex.Message);

            int hr = System.Runtime.InteropServices.Marshal.GetHRForException(ex);
            if ((hr & 0xffff0000) == 0x80070000)
                Environment.ExitCode = hr & 0xffff;
            else
                Environment.ExitCode = 574/*ERROR_UNHANDLED_EXCEPTION*/;
        }
        return Environment.ExitCode;
    }
}
