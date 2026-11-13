using System.Runtime.InteropServices;

namespace KDesktop.Core.Platform;

/// <summary>
/// The temperature of the graphics card (the panels), asked to Windows' graphics kernel the way Task Manager does
/// (<c>D3DKMTQueryAdapterInfo</c> with the adapter's performance data), so it works with any brand of card. Nothing stays
/// open between reads: the adapters are opened, asked and closed each time. NVIDIA's nvml.dll was used before, kept open,
/// and a driver update left its handles pointing at nothing: the next read crashed the whole process.
/// </summary>
public static partial class GpuTemperature
{
    private const int AdapterPerfData = 62; // KMTQAITYPE_ADAPTERPERFDATA

    /// <summary>Degrees of the hottest card; null when it can't be known (no card that reports it, or a driver changing).</summary>
    public static unsafe int? Read()
    {
        try
        {
            var enumerate = new EnumAdapters2();
            if (D3DKMTEnumAdapters2(&enumerate) != 0 || enumerate.NumAdapters == 0) return null;
            var adapters = new AdapterInfo[enumerate.NumAdapters];
            fixed (AdapterInfo* list = adapters)
            {
                enumerate.Adapters = list;
                if (D3DKMTEnumAdapters2(&enumerate) != 0) return null;
            }
            int? hottest = null;
            for (var i = 0; i < enumerate.NumAdapters; i++)
            {
                var data = new AdapterPerfDataInfo();
                var query = new QueryAdapterInfo
                {
                    Adapter = adapters[i].Adapter,
                    Type = AdapterPerfData,
                    PrivateDriverData = &data,
                    PrivateDriverDataSize = (uint)sizeof(AdapterPerfDataInfo),
                };
                // Tenths of a degree; 0 is what the cards that don't report it (and the software one) give.
                if (D3DKMTQueryAdapterInfo(&query) == 0 && data.Temperature > 0)
                    hottest = Math.Max(hottest ?? 0, (int)Math.Round(data.Temperature / 10.0));
                var close = new CloseAdapter { Adapter = adapters[i].Adapter };
                _ = D3DKMTCloseAdapter(&close);
            }
            return hottest;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct EnumAdapters2
    {
        public uint NumAdapters;
        public AdapterInfo* Adapters;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterInfo
    {
        public uint Adapter;
        public uint LuidLow;
        public int LuidHigh;
        public uint NumOfSources;
        public int PrecisePresentRegionsPreferred;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct QueryAdapterInfo
    {
        public uint Adapter;
        public int Type;
        public void* PrivateDriverData;
        public uint PrivateDriverDataSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterPerfDataInfo
    {
        public uint PhysicalAdapterIndex;
        public ulong MemoryFrequency;
        public ulong MaxMemoryFrequency;
        public ulong MaxMemoryFrequencyOC;
        public ulong MemoryBandwidth;
        public ulong PcieBandwidth;
        public uint FanRpm;
        public uint Power;
        public uint Temperature;
        public byte PowerStateOverride;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CloseAdapter
    {
        public uint Adapter;
    }

    [LibraryImport("gdi32.dll")] private static unsafe partial int D3DKMTEnumAdapters2(EnumAdapters2* adapters);
    [LibraryImport("gdi32.dll")] private static unsafe partial int D3DKMTQueryAdapterInfo(QueryAdapterInfo* query);
    [LibraryImport("gdi32.dll")] private static unsafe partial int D3DKMTCloseAdapter(CloseAdapter* close);
}
