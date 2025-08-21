using System;
using System.Drawing;

namespace LaserGRBL.Core
{
    /// <summary>
    /// Runs the image pipeline and returns preview + gcode.
    /// </summary>
    public sealed class RasterProcessor
    {
        public RasterJobResult Process(RasterJobRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.InputPath))
                throw new ArgumentException("InputPath is required");

            // Old-style using block for C# 7.3 compatibility
            using (var src = new Bitmap(req.InputPath))
            {
                // TODO: Resize, grayscale, adjustments, dither, gcode generation
                Bitmap preview = new Bitmap(src);
                string gcode = "; TODO: implement G-code generation";

                return new RasterJobResult
                {
                    Preview = preview,
                    Gcode = gcode
                };
            }
        }
    }
}
