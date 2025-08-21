using System.Drawing;

namespace LaserGRBL.Core
{
    /// <summary>All knobs for a single raster job.</summary>
    public sealed class RasterJobRequest
    {
        public string InputPath { get; set; } = "";

        public string Mode { get; set; } = "dither";     // "dither" | "grayscale"
        public string Dither { get; set; } = "floyd";     // "floyd" | "jarvis" | "stucki" | "sierra" | "ordered"
        public string GrayModel { get; set; } = "weighted"; // "simple" | "weighted" | "optical" | "custom"

        public double R { get; set; } = 0.30;
        public double G { get; set; } = 0.59;
        public double B { get; set; } = 0.11;

        public int Brightness { get; set; } = 0;  // -40..+40
        public int Contrast { get; set; } = 0;    // -40..+40
        public int WhiteClip { get; set; } = 0;   // 0..100
        public double Gamma { get; set; } = 1.0;  // 0.1..5.0
        public bool Invert { get; set; } = false;

        public int Dpi { get; set; } = 406;
        public string Scan { get; set; } = "X";   // "X" | "Y" | "Diag"
        public int Smin { get; set; } = 0;
        public int Smax { get; set; } = 1000;

        public string Material { get; set; } = "custom";
    }
}
