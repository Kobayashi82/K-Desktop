using KDesktop.Core.Platform;

namespace KDesktop.Core.Tests;

/// <summary>
/// 5.1.12: the card's temperature from Windows' graphics kernel (no nvml.dll, which crashed K-Desktop on driver updates).
/// A PC without a card that reports it gives null; one that does, a believable figure, read after read.
/// </summary>
public class GpuTemperatureTests
{
    [Fact]
    public void ReadsABelievableTemperatureOrNothing()
    {
        for (var i = 0; i < 20; i++)
        {
            var degrees = GpuTemperature.Read();
            if (degrees is { } value) Assert.InRange(value, 5, 120);
        }
    }
}
