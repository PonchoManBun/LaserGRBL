using System;
using System.Drawing;
using System.Drawing.Imaging;
using LaserGRBL.RasterConverter;  // <-- from LaserGRBL.Imaging project

namespace LaserGRBL.Core
{
    public sealed class RasterProcessor
    {
        public RasterJobResult Process(RasterJobRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.InputPath))
                throw new ArgumentException("InputPath is required");

            // Defaults consistent with GUI behavior
            var mode = string.IsNullOrWhiteSpace(req.Mode) ? "dither-1bit" : req.Mode;
            var dither = string.IsNullOrWhiteSpace(req.Dither) ? "floyd-steinberg" : req.Dither;
            var grayModel = string.IsNullOrWhiteSpace(req.GrayModel) ? "weighted" : req.GrayModel;

            // Clamp / sanitize CLI ranges
            int whiteclip = Math.Max(0, Math.Min(100, req.WhiteClip));
            float brightness = Math.Max(-1f, Math.Min(1f, req.Brightness / 100f));   // -0.40..+0.40 typical
            float contrast = Math.Max(0.1f, Math.Min(5f, 1f + (req.Contrast / 100f)));
            double gamma = (req.Gamma <= 0) ? 1.0 : Math.Min(Math.Max(req.Gamma, 0.1), 5.0);

            using (var src = new Bitmap(req.InputPath))
            {
                // 1) Optional invert first, like the UI toggle
                Image working = req.Invert ? (Image)ImageTransform.InvertingImage(src) : (Image)src.Clone();

                // 2) Grayscale using selected formula + brightness/contrast via ColorMatrix
                var formula = ToFormula(grayModel);
                using (var gray = ImageTransform.GrayScale(
                    working,
                    R: 0f, G: 0f, B: 0f,
                    brightness: brightness,
                    contrast: contrast,
                    formula: formula))
                {
                    if (!ReferenceEquals(working, src)) working.Dispose();

                    // 3) Gamma (ImageTransform doesn’t do gamma; apply here with LUT)
                    using (var gammaBmp = ApplyGamma(gray, gamma))
                    {
                        // 4) White-clip like the UI’s “Whitenize”
                        using (var white = ImageTransform.Whitenize(gammaBmp, whiteclip, demo: false))
                        {
                            // 5) Dither or keep grayscale for preview
                            Bitmap preview;
                            if (mode.Equals("dither-1bit", StringComparison.OrdinalIgnoreCase))
                            {
                                var dm = ToDither(dither);
                                preview = ImageTransform.DitherImage(white, dm);
                            }
                            else
                            {
                                preview = new Bitmap(white); // continuous-tone preview
                            }

                            // (G-code is implemented later in your plan)
                            var gcode = "; gcode generation pending";

                            return new RasterJobResult
                            {
                                Preview = preview,
                                Gcode = gcode
                            };
                        }
                    }
                }
            }
        }

        // ---- mappers into the original enums ----

        private static ImageTransform.Formula ToFormula(string grayModel)
        {
            if (grayModel.Equals("simple", StringComparison.OrdinalIgnoreCase)) return ImageTransform.Formula.SimpleAverage;
            if (grayModel.Equals("weighted", StringComparison.OrdinalIgnoreCase)) return ImageTransform.Formula.WeightAverage;
            if (grayModel.Equals("optical", StringComparison.OrdinalIgnoreCase)) return ImageTransform.Formula.OpticalCorrect;
            return ImageTransform.Formula.WeightAverage;
        }

        private static ImageTransform.DitheringMode ToDither(string d)
        {
            if (d.Equals("jarvis", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Jarvis;
            if (d.Equals("stucki", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Stucki;
            if (d.Equals("sierra", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Sierra3;
            if (d.Equals("sierra2", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Sierra2;
            if (d.Equals("sierra-lite", StringComparison.OrdinalIgnoreCase) ||
                d.Equals("sierra-light", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.SierraLight;
            if (d.Equals("burks", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Burks;
            if (d.Equals("atkinson", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Atkinson;
            if (d.Equals("random", StringComparison.OrdinalIgnoreCase)) return ImageTransform.DitheringMode.Random;
            return ImageTransform.DitheringMode.FloydSteinberg;
        }

        // ---- gamma LUT (kept local to Core) ----

        private static Bitmap ApplyGamma(Bitmap src, double gamma)
        {
            if (Math.Abs(gamma - 1.0) < 1e-6) return new Bitmap(src);

            // Build LUT: new = 255 * (old/255)^(1/gamma)
            byte[] lut = new byte[256];
            double inv = 1.0 / gamma;
            for (int i = 0; i < 256; i++)
            {
                double n = Math.Pow(i / 255.0, inv);
                int v = (int)Math.Round(255.0 * n);
                if (v < 0) v = 0; if (v > 255) v = 255;
                lut[i] = (byte)v;
            }

            var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.DrawImage(src, 0, 0, src.Width, src.Height);

            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height),
                                    ImageLockMode.ReadWrite,
                                    PixelFormat.Format32bppArgb);

            unsafe
            {
                byte* p = (byte*)data.Scan0;
                int stride = data.Stride;
                for (int y = 0; y < bmp.Height; y++)
                {
                    byte* row = p + y * stride;
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        row[0] = lut[row[0]]; // B
                        row[1] = lut[row[1]]; // G
                        row[2] = lut[row[2]]; // R
                        row += 4;
                    }
                }
            }

            bmp.UnlockBits(data);
            return bmp;
        }
    }
}
