using System.Collections.Generic;

namespace WindowStrike.Desktop
{
    public interface IDesktopWindowSource
    {
        IReadOnlyList<DesktopWindowSnapshot> Capture();
    }
}
