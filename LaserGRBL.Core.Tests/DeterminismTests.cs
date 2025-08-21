using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using LaserGRBL.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LaserGRBL.Core.Tests
{
    [TestClass]
    public class DeterminismTests
    {
        public TestContext TestContext { get; set; }

        private static byte[] HashBytes(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(data);
            }
        }

        /// <summary>
        /// Create (or reuse) a deterministic 50x50 PNG in %TEMP%.
        /// </summary>
        private static string EnsureSamplePng()
        {
            string path = Path.Combine(Path.GetTempPath(), "autotuner_sample.png");
            if (File.Exists(path)) return path;

            using (var bmp = new Bitmap(50, 50))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    using (var pen = new Pen(Color.Black, 2f))
                    {
                        g.DrawRectangle(pen, 5, 5, 40, 40);
                        g.DrawLine(pen, 5, 5, 45, 45);
                        g.DrawLine(pen, 45, 5, 5, 45);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
            return path;
        }

        [TestMethod]
        public void SameInputSameSettings_ProducesSamePreviewHash()
        {
            string input = EnsureSamplePng();

            var req = new RasterJobRequest
            {
                InputPath = input,
                Mode = "dither",
                Dither = "floyd",
                GrayModel = "weighted",
                Brightness = 0,
                Contrast = 0,
                WhiteClip = 0,
                Gamma = 1.0,
                Invert = false,
                Dpi = 406,
                Scan = "X",
                Smin = 0,
                Smax = 1000,
                Material = "test"
            };

            var proc = new RasterProcessor();

            var r1 = proc.Process(req);
            var r2 = proc.Process(req);

            byte[] h1, h2;

            using (var ms1 = new MemoryStream())
            using (var ms2 = new MemoryStream())
            {
                r1.Preview.Save(ms1, ImageFormat.Png);
                r2.Preview.Save(ms2, ImageFormat.Png);

                h1 = HashBytes(ms1.ToArray());
                h2 = HashBytes(ms2.ToArray());
            }

            // Clean up bitmaps returned by the processor
            r1.Preview.Dispose();
            r2.Preview.Dispose();

            Assert.IsTrue(h1.SequenceEqual(h2), "Preview PNG should be byte-identical for same input/settings.");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void EmptyInput_ThrowsArgumentException()
        {
            var proc = new RasterProcessor();
            var bad = new RasterJobRequest { InputPath = "" };
            proc.Process(bad);
        }
    }
}
