/**
 * @file RawDisk.cs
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

using Spd.Interop;
using System.Runtime.CompilerServices;

namespace RawdiskHttp;

internal class RawDisk(HttpClient httpClient, uint _blockSize) : Spd.StorageUnitBase
{
    public const UInt32 MaxTransferLength = 32 * 1024 * 1024;

    private UInt64 _blockCount;

    public void Init(Spd.StorageUnitHost host)
    {
        host.Guid = Guid.NewGuid();
        host.BlockCount = _blockCount;
        host.BlockLength = _blockSize;
        host.MaxTransferLength = MaxTransferLength;
    }

    public void Started(Spd.StorageUnitHost host) 
    { }

    public void Stopped(Spd.StorageUnitHost host)
    {
        httpClient.Dispose();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static HttpRequestMessage CreateRequest(UInt64 blockAddress, UInt32 blockSize, uint blockLength)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, (Uri?)null);

        Span<char> stackBuffer = stackalloc char[64];
        var _from = blockAddress * blockLength;
        var _to = (blockAddress + blockSize) * blockLength - 1;
        req.Headers.Add("Range", string.Create(System.Globalization.CultureInfo.InvariantCulture, stackBuffer, $"Bytes={_from}-{_to}"));

        return req;
    }

    public const uint BLOCK_CACHE_SIZE = 256;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool UseCache(UInt64 baCache, UInt32 blockCount)
        => blockCount <= BLOCK_CACHE_SIZE &&
        (baCache == 0
        || baCache == 0x800 / BLOCK_CACHE_SIZE
        || baCache == 0x1000 / BLOCK_CACHE_SIZE
        //|| baCache == 0x1800 / BLOCK_CACHE_SIZE
        );

    private readonly Dictionary<UInt64, byte[]> _cache = [];

    public void Read(byte[] buffer, UInt64 blockAddress, UInt32 blockCount, bool flush, ref StorageUnitStatus status)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        var baCache = blockAddress / BLOCK_CACHE_SIZE;
        var bamCache = blockAddress % BLOCK_CACHE_SIZE;
        var useCache = UseCache(baCache, blockCount);
        if (useCache && _cache.TryGetValue(baCache, out var cBuff)
            && cBuff.Length <= buffer.Length
            && blockCount + bamCache <= BLOCK_CACHE_SIZE)
        {
            cBuff[(int)(bamCache * _blockSize) ..].CopyTo(buffer, 0);
            return;
        }
        var bc = useCache ? Math.Max(blockCount, BLOCK_CACHE_SIZE) : blockCount;
        using var req = CreateRequest(blockAddress, bc, _blockSize);
        using var resp = httpClient.Send(req, HttpCompletionOption.ResponseHeadersRead);
        if (!resp.IsSuccessStatusCode)
        {
            // should maybe be handled different depending on status code
            status.SetSense(
                SCSI_SENSE_MEDIUM_ERROR,
                SCSI_ADSENSE_UNRECOVERED_ERROR);
        }
        var ch = resp.Content.Headers;
        var contentRange = ch.ContentRange;
        var contentLength = ch.ContentLength.GetValueOrDefault();

        if (_blockCount == 0 && blockAddress == 0 && blockCount == 1)
        {
            var size = (ulong)(contentRange?.Length ?? 0);
            Spd.StorageUnitHost.Log(Spd.StorageUnitHost.EVENTLOG_INFORMATION_TYPE,
                $"File on server is {size:#,##0} (h{size:x08}) bytes and modified {ch.LastModified:yyyy-MM-dd HH:mm:ss}");

            _blockCount = size / _blockSize + ((size % _blockSize) == 0 ? 0u : 1);
        }

        using var rs = resp.Content.ReadAsStream();
        if (contentLength < bc * _blockSize)
        {
            // TODO set status value?
            rs.ReadExactly(buffer, 0, (int)contentLength);
        }
        else
        {
            rs.ReadExactly(buffer, 0, (int)(bc * _blockSize));
            if (useCache)
            {
                lock (_cache)
                {
                    // we must have a copy of buffer
                    _cache[baCache] = [.. buffer[0 .. (int)contentLength]];
                }
            }
        }
        sw.Stop();
        LogEvent(nameof(Read), blockAddress, blockCount, $" {contentLength / sw.Elapsed.TotalSeconds / 1024 / 1024,8:#,##0.00} MB/s {contentRange}");
    }

    public void Write(byte[] buffer, UInt64 blockAddress, UInt32 blockCount, bool flush, ref StorageUnitStatus status)
        => LogEvent(nameof(Write), blockAddress, blockCount);

    public void Flush(UInt64 blockAddress, UInt32 blockCount, ref StorageUnitStatus status)
        => LogEvent(nameof(Flush), blockAddress, blockCount);

    public void Unmap(UnmapDescriptor[] descriptors, ref StorageUnitStatus status)
    {
        for (int i = 0; descriptors.Length > i; i++)
        {
            LogEvent($"{nameof(Unmap)}[{i}]", descriptors[i].BlockAddress, descriptors[i].BlockCount);
        }
    }

    private static void LogEvent(string evName, UInt64 blockAddress, UInt32 blockCount, string? extra = null)
    {
        //Console.WriteLine($"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} {evName} h{blockAddress:x08} * {blockCount,5}{extra}");
    }
}
