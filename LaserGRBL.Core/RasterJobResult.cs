using System.Drawing;

namespace LaserGRBL.Core
{
    /// <summary>Preview image + generated G-code.</summary>
    public sealed class RasterJobResult
    {
        public Bitmap Preview { get; set; } = new Bitmap(1, 1);
        public string Gcode { get; set; } = string.Empty;
    }
}
