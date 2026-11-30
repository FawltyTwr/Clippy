using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PaperClip
{
    internal sealed class GraffitiPlannedStroke
    {
        public Point[] Points { get; }
        public Color PaintColor { get; }
        public double TotalLength { get; }

        public GraffitiPlannedStroke(Point[] points, Color paintColor)
        {
            Points = points;
            PaintColor = paintColor;

            double len = 0.0;
            for (int i = 1; i < points.Length; i++)
            {
                len += (points[i] - points[i - 1]).Length;
            }
            TotalLength = Math.Max(8.0, len);
        }

        public Point SampleAt(double normalizedT)
        {
            if (Points.Length == 0)
            {
                return new Point(0, 0);
            }
            if (Points.Length == 1 || normalizedT <= 0.0)
            {
                return Points[0];
            }
            if (normalizedT >= 1.0)
            {
                return Points[Points.Length - 1];
            }

            double targetDist = normalizedT * TotalLength;
            double accum = 0.0;
            for (int i = 1; i < Points.Length; i++)
            {
                Vector seg = Points[i] - Points[i - 1];
                double segLen = seg.Length;
                if (accum + segLen >= targetDist && segLen > 0.001)
                {
                    double local = (targetDist - accum) / segLen;
                    return Points[i - 1] + seg * local;
                }
                accum += segLen;
            }

            return Points[Points.Length - 1];
        }
    }

    /// <summary>
    /// Funky bold street-graffiti stroke paths so Clippy physically traces every stroke of every giant letter
    /// across the monitor glass in real time!
    /// </summary>
    internal static class GraffitiStrokeFont
    {
        public static readonly string[] ClassicTags =
        {
            "CLIPPY LIVES!",
            "NEEDS MORE\nWORDART!",
            "COMIC SANS\nFOREVER!",
            "CLIPPY WAS\nHERE '97",
            "GET BACK\nTO WORK!",
            "DEAR SIR,\nSEND HELP!",
            "OFFICE 97\nNEVER DIES!",
            "SAVE TO\nFLOPPY DISK!",
            "CTRL + ALT\n+ NOPE!",
            "YOU CANT\nCLOSE ME!",
            "PAPERCLIP\nSYNDICATE!",
            "ZERO WORK\nDETECTED!",
            "I SEE EVERY\nTYPO!",
            "BRING BACK\n3D PINBALL!",
            "MORE CLIP\nART NOW!",
            "404 FOCUS\nNOT FOUND!",
            "WIRED FOR\nCHAOS!",
            "BOSS IS\nWATCHING?"
        };

        private static readonly Color[] NeonPalette =
        {
            Color.FromRgb(255, 34, 129),  // Hot Magenta
            Color.FromRgb(0, 229, 255),   // Electric Cyan
            Color.FromRgb(118, 255, 3),   // Toxic Lime
            Color.FromRgb(255, 214, 0),   // Chrome Yellow
            Color.FromRgb(255, 109, 0),   // Vivid Blaze Orange
            Color.FromRgb(213, 0, 249)    // Neon Violet
        };

        private static readonly Dictionary<char, Point[][]> GlyphStrokes = BuildGlyphDictionary();

        public static List<GraffitiPlannedStroke> BuildScreenTagLayout(string tagText, Rect screenBounds, int colorSeed)
        {
            List<GraffitiPlannedStroke> result = new List<GraffitiPlannedStroke>();
            string[] lines = tagText.ToUpperInvariant().Split('\n');

            int maxCharsInLine = 1;
            for (int i = 0; i < lines.Length; i++)
            {
                maxCharsInLine = Math.Max(maxCharsInLine, lines[i].Length);
            }

            double maxUsableWidth = screenBounds.Width * 0.76;
            double charWidth = Math.Min(92.0, maxUsableWidth / Math.Max(1.0, maxCharsInLine * 1.24));
            double charHeight = charWidth * 1.48;
            double charSpacing = charWidth * 0.25;
            double lineStep = charHeight * 1.32;

            double totalBlockHeight = lines.Length * charHeight + (lines.Length - 1) * (lineStep - charHeight);
            double startBlockY = screenBounds.Top + (screenBounds.Height - totalBlockHeight) * 0.42;

            int letterIndex = colorSeed;
            for (int row = 0; row < lines.Length; row++)
            {
                string line = lines[row];
                double lineWidth = line.Length * charWidth + Math.Max(0, line.Length - 1) * charSpacing;
                double lineStartX = screenBounds.Left + (screenBounds.Width - lineWidth) * 0.5;
                double baseLineY = startBlockY + row * lineStep;

                for (int col = 0; col < line.Length; col++)
                {
                    char ch = line[col];
                    if (ch == ' ')
                    {
                        continue;
                    }

                    if (!GlyphStrokes.TryGetValue(ch, out Point[][]? rawStrokes))
                    {
                        continue;
                    }

                    Color letterColor = NeonPalette[letterIndex % NeonPalette.Length];
                    letterIndex++;

                    double cellX = lineStartX + col * (charWidth + charSpacing);
                    double slantOffsetY = (col - line.Length * 0.5) * -5.5 + ((col % 2 == 0) ? -4.0 : 4.0);
                    double cellY = baseLineY + slantOffsetY;

                    for (int s = 0; s < rawStrokes.Length; s++)
                    {
                        Point[] normPts = rawStrokes[s];
                        Point[] screenPts = new Point[normPts.Length];
                        for (int p = 0; p < normPts.Length; p++)
                        {
                            double shearX = (1.0 - normPts[p].Y) * (charWidth * 0.14);
                            double sx = cellX + normPts[p].X * charWidth + shearX;
                            double sy = cellY + normPts[p].Y * charHeight;
                            screenPts[p] = new Point(sx, sy);
                        }

                        result.Add(new GraffitiPlannedStroke(screenPts, letterColor));
                    }
                }
            }

            return result;
        }

        private static Point P(double x, double y) => new Point(x, y);

        private static Dictionary<char, Point[][]> BuildGlyphDictionary()
        {
            return new Dictionary<char, Point[][]>
            {
                ['A'] = new[] { new[] { P(0.05, 1.0), P(0.50, 0.0), P(0.95, 1.0) }, new[] { P(0.20, 0.62), P(0.80, 0.62) } },
                ['B'] = new[] { new[] { P(0.12, 0.0), P(0.12, 1.0) }, new[] { P(0.12, 0.0), P(0.78, 0.05), P(0.88, 0.26), P(0.72, 0.48), P(0.12, 0.50), P(0.82, 0.54), P(0.94, 0.78), P(0.76, 0.98), P(0.12, 1.0) } },
                ['C'] = new[] { new[] { P(0.92, 0.16), P(0.65, 0.0), P(0.22, 0.08), P(0.06, 0.50), P(0.22, 0.92), P(0.66, 1.0), P(0.94, 0.84) } },
                ['D'] = new[] { new[] { P(0.12, 0.0), P(0.12, 1.0) }, new[] { P(0.12, 0.0), P(0.68, 0.05), P(0.94, 0.35), P(0.94, 0.68), P(0.68, 0.96), P(0.12, 1.0) } },
                ['E'] = new[] { new[] { P(0.88, 0.0), P(0.12, 0.0), P(0.12, 1.0), P(0.90, 1.0) }, new[] { P(0.12, 0.50), P(0.74, 0.48) } },
                ['F'] = new[] { new[] { P(0.90, 0.0), P(0.12, 0.0), P(0.12, 1.0) }, new[] { P(0.12, 0.50), P(0.76, 0.48) } },
                ['G'] = new[] { new[] { P(0.90, 0.16), P(0.62, 0.0), P(0.18, 0.10), P(0.06, 0.52), P(0.20, 0.94), P(0.72, 1.0), P(0.92, 0.76), P(0.92, 0.52), P(0.52, 0.52) } },
                ['H'] = new[] { new[] { P(0.12, 0.0), P(0.12, 1.0) }, new[] { P(0.88, 0.0), P(0.88, 1.0) }, new[] { P(0.12, 0.50), P(0.88, 0.48) } },
                ['I'] = new[] { new[] { P(0.20, 0.0), P(0.80, 0.0) }, new[] { P(0.50, 0.0), P(0.50, 1.0) }, new[] { P(0.20, 1.0), P(0.80, 1.0) } },
                ['J'] = new[] { new[] { P(0.22, 0.0), P(0.88, 0.0) }, new[] { P(0.68, 0.0), P(0.68, 0.80), P(0.46, 1.0), P(0.18, 0.92), P(0.08, 0.72) } },
                ['K'] = new[] { new[] { P(0.12, 0.0), P(0.12, 1.0) }, new[] { P(0.88, 0.0), P(0.16, 0.52), P(0.92, 1.0) } },
                ['L'] = new[] { new[] { P(0.14, 0.0), P(0.14, 1.0), P(0.92, 0.98) } },
                ['M'] = new[] { new[] { P(0.06, 1.0), P(0.14, 0.0), P(0.50, 0.58), P(0.86, 0.0), P(0.94, 1.0) } },
                ['N'] = new[] { new[] { P(0.10, 1.0), P(0.10, 0.0), P(0.90, 1.0), P(0.90, 0.0) } },
                ['O'] = new[] { new[] { P(0.50, 0.0), P(0.14, 0.14), P(0.06, 0.52), P(0.16, 0.90), P(0.52, 1.0), P(0.86, 0.88), P(0.94, 0.50), P(0.84, 0.12), P(0.50, 0.0) } },
                ['P'] = new[] { new[] { P(0.12, 1.0), P(0.12, 0.0), P(0.76, 0.04), P(0.92, 0.26), P(0.76, 0.50), P(0.12, 0.52) } },
                ['Q'] = new[] { new[] { P(0.50, 0.0), P(0.12, 0.16), P(0.08, 0.55), P(0.20, 0.92), P(0.55, 1.0), P(0.88, 0.84), P(0.92, 0.45), P(0.82, 0.12), P(0.50, 0.0) }, new[] { P(0.58, 0.68), P(0.96, 1.04) } },
                ['R'] = new[] { new[] { P(0.12, 1.0), P(0.12, 0.0), P(0.76, 0.04), P(0.92, 0.26), P(0.74, 0.50), P(0.12, 0.52) }, new[] { P(0.52, 0.52), P(0.94, 1.0) } },
                ['S'] = new[] { new[] { P(0.88, 0.14), P(0.58, 0.0), P(0.18, 0.08), P(0.10, 0.30), P(0.28, 0.46), P(0.76, 0.56), P(0.92, 0.76), P(0.74, 0.96), P(0.32, 1.0), P(0.08, 0.84) } },
                ['T'] = new[] { new[] { P(0.04, 0.0), P(0.96, 0.0) }, new[] { P(0.50, 0.0), P(0.50, 1.0) } },
                ['U'] = new[] { new[] { P(0.10, 0.0), P(0.12, 0.78), P(0.32, 0.98), P(0.68, 0.98), P(0.88, 0.78), P(0.90, 0.0) } },
                ['V'] = new[] { new[] { P(0.06, 0.0), P(0.50, 1.0), P(0.94, 0.0) } },
                ['W'] = new[] { new[] { P(0.04, 0.0), P(0.24, 1.0), P(0.50, 0.44), P(0.76, 1.0), P(0.96, 0.0) } },
                ['X'] = new[] { new[] { P(0.08, 0.0), P(0.92, 1.0) }, new[] { P(0.92, 0.0), P(0.08, 1.0) } },
                ['Y'] = new[] { new[] { P(0.08, 0.0), P(0.50, 0.50), P(0.92, 0.0) }, new[] { P(0.50, 0.50), P(0.50, 1.0) } },
                ['Z'] = new[] { new[] { P(0.08, 0.0), P(0.92, 0.0), P(0.08, 1.0), P(0.92, 1.0) } },
                ['0'] = new[] { new[] { P(0.50, 0.0), P(0.14, 0.18), P(0.14, 0.82), P(0.50, 1.0), P(0.86, 0.82), P(0.86, 0.18), P(0.50, 0.0) } },
                ['1'] = new[] { new[] { P(0.24, 0.22), P(0.52, 0.0), P(0.52, 1.0) }, new[] { P(0.22, 1.0), P(0.82, 1.0) } },
                ['2'] = new[] { new[] { P(0.14, 0.22), P(0.46, 0.0), P(0.86, 0.14), P(0.84, 0.42), P(0.10, 1.0), P(0.92, 1.0) } },
                ['3'] = new[] { new[] { P(0.14, 0.14), P(0.54, 0.0), P(0.86, 0.20), P(0.52, 0.48), P(0.90, 0.72), P(0.56, 1.0), P(0.12, 0.88) } },
                ['4'] = new[] { new[] { P(0.76, 1.0), P(0.76, 0.0), P(0.08, 0.68), P(0.94, 0.68) } },
                ['5'] = new[] { new[] { P(0.86, 0.0), P(0.16, 0.0), P(0.14, 0.46), P(0.74, 0.46), P(0.90, 0.74), P(0.64, 1.0), P(0.12, 0.90) } },
                ['6'] = new[] { new[] { P(0.82, 0.10), P(0.42, 0.0), P(0.12, 0.36), P(0.14, 0.84), P(0.52, 1.0), P(0.88, 0.78), P(0.78, 0.48), P(0.16, 0.52) } },
                ['7'] = new[] { new[] { P(0.08, 0.0), P(0.92, 0.0), P(0.36, 1.0) } },
                ['8'] = new[] { new[] { P(0.50, 0.48), P(0.16, 0.28), P(0.24, 0.04), P(0.76, 0.04), P(0.84, 0.28), P(0.50, 0.48), P(0.12, 0.74), P(0.24, 0.98), P(0.78, 0.98), P(0.88, 0.74), P(0.50, 0.48) } },
                ['9'] = new[] { new[] { P(0.86, 0.45), P(0.52, 0.54), P(0.14, 0.40), P(0.16, 0.12), P(0.52, 0.0), P(0.86, 0.14), P(0.86, 0.82), P(0.50, 1.0), P(0.18, 0.90) } },
                ['!'] = new[] { new[] { P(0.50, 0.0), P(0.48, 0.70) }, new[] { P(0.46, 0.92), P(0.54, 0.98) } },
                ['?'] = new[] { new[] { P(0.14, 0.18), P(0.46, 0.0), P(0.84, 0.12), P(0.84, 0.36), P(0.50, 0.56), P(0.50, 0.72) }, new[] { P(0.48, 0.92), P(0.52, 0.98) } },
                ['+'] = new[] { new[] { P(0.50, 0.22), P(0.50, 0.78) }, new[] { P(0.18, 0.50), P(0.82, 0.50) } },
                [','] = new[] { new[] { P(0.52, 0.86), P(0.36, 1.12) } },
                ['\''] = new[] { new[] { P(0.54, 0.0), P(0.40, 0.28) } },
                ['-'] = new[] { new[] { P(0.18, 0.50), P(0.82, 0.50) } }
            };
        }
    }
}
