using System.Net;
using KDesktop.Core.Model;
using KDesktop.Core.Platform;

namespace KDesktop.Core.Remote.Web;

/// <summary>
/// The PC's use for the phone (5.0.467): <c>GET api/pcload</c> gives the CPU, memory, graphics card and its memory in %, the
/// same figures as «Paneles». The app asks for it every few seconds while the PC's sheet is open, only with «Uso del PC» on.
/// </summary>
public sealed partial class WebServer
{
    private readonly Lock _loadGate = new();
    private SystemLoad? _pcLoad;

    private async Task PcLoadAsync(HttpListenerResponse response)
    {
        var (cpu, ram, gpu, vram) = await Task.Run(() =>
        {
            lock (_loadGate)
            {
                // The CPU and the graphics card are measured between two readings: the first one waits a moment.
                if (_pcLoad is null)
                {
                    _pcLoad = new SystemLoad();
                    _pcLoad.Read(LoadResource.Cpu);
                    _pcLoad.Read(LoadResource.Gpu);
                    Thread.Sleep(300);
                }
                return (_pcLoad.Read(LoadResource.Cpu), _pcLoad.Read(LoadResource.Memory), _pcLoad.Read(LoadResource.Gpu), _pcLoad.Read(LoadResource.Vram));
            }
        }).ConfigureAwait(false);
        await WriteJsonAsync(response, new { cpu, ram, gpu, vram }).ConfigureAwait(false);
    }

    private void DisposeLoad()
    {
        lock (_loadGate)
        {
            _pcLoad?.Dispose();
            _pcLoad = null;
        }
    }
}
