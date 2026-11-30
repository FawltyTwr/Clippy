using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace PaperClip
{
    /// <summary>
    /// Renders full-color vector emojis inline inside WPF TextBlocks by reading Windows'
    /// built-in Segoe UI Emoji OpenType COLR/CPAL color layers directly (zero external packages).
    /// </summary>
    internal static class ColorEmojiRenderer
    {
        private readonly struct ColrBaseEntry
        {
            public readonly int FirstLayerIndex;
            public readonly int NumLayers;

            public ColrBaseEntry(int firstLayerIndex, int numLayers)
            {
                FirstLayerIndex = firstLayerIndex;
                NumLayers = numLayers;
            }
        }

        private readonly struct ColrLayerEntry
        {
            public readonly ushort GlyphId;
            public readonly ushort PaletteIndex;

            public ColrLayerEntry(ushort glyphId, ushort paletteIndex)
            {
                GlyphId = glyphId;
                PaletteIndex = paletteIndex;
            }
        }

        private static readonly FontFamily EmojiFontFamily = new FontFamily("Segoe UI Emoji");
        private static readonly object InitLock = new object();
        private static readonly Dictionary<ulong, DrawingImage?> ImageCache = new Dictionary<ulong, DrawingImage?>();

        private static bool _initialized;
        private static GlyphTypeface? _emojiTypeface;
        private static Dictionary<ushort, ColrBaseEntry>? _colrBaseMap;
        private static ColrLayerEntry[]? _colrLayers;
        private static Color[]? _palette;

        /// <summary>
        /// Populates a WPF TextBlock with Tahoma text runs and crisp inline full-color vector emojis.
        /// </summary>
        public static void SetText(TextBlock target, string? text)
        {
            target.Inlines.Clear();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            EnsureInitialized();

            Color foregroundColor = Colors.Black;
            if (target.Foreground is SolidColorBrush scb)
            {
                foregroundColor = scb.Color;
            }

            double iconSize = Math.Max(12.0, Math.Round(target.FontSize * 1.28));
            StringBuilder buffer = new StringBuilder(text.Length);

            int i = 0;
            while (i < text.Length)
            {
                int cp;
                int step;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    cp = char.ConvertToUtf32(text[i], text[i + 1]);
                    step = 2;
                }
                else
                {
                    cp = text[i];
                    step = 1;
                }

                // Check for optional trailing variation selector (U+FE0F emoji / U+FE0E text)
                int nextIdx = i + step;
                bool hasEmojiVs = nextIdx < text.Length && text[nextIdx] == '\uFE0F';
                bool hasTextVs = nextIdx < text.Length && text[nextIdx] == '\uFE0E';

                if (!hasTextVs && IsEmojiCandidate(cp, hasEmojiVs))
                {
                    DrawingImage? emojiImage = TryGetColorEmojiImage(cp, foregroundColor);
                    if (emojiImage != null)
                    {
                        FlushTextRun(target, buffer);

                        Image img = new Image
                        {
                            Source = emojiImage,
                            Width = iconSize,
                            Height = iconSize,
                            Stretch = Stretch.Uniform,
                            SnapsToDevicePixels = true,
                            Margin = new Thickness(0.5, 0.0, 0.5, -2.5),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

                        InlineUIContainer container = new InlineUIContainer(img)
                        {
                            BaselineAlignment = BaselineAlignment.Center
                        };
                        target.Inlines.Add(container);

                        i += step + (hasEmojiVs ? 1 : 0);
                        continue;
                    }

                    // Fallback for any non-COLR emoji present in Segoe UI Emoji so it never renders as a square box
                    if (_emojiTypeface != null && _emojiTypeface.CharacterToGlyphMap.ContainsKey(cp))
                    {
                        FlushTextRun(target, buffer);
                        int len = step + (hasEmojiVs ? 1 : 0);
                        target.Inlines.Add(new Run(text.Substring(i, len)) { FontFamily = EmojiFontFamily });
                        i += len;
                        continue;
                    }
                }

                buffer.Append(text, i, step);
                i += step;
            }

            FlushTextRun(target, buffer);
        }

        private static void FlushTextRun(TextBlock target, StringBuilder buffer)
        {
            if (buffer.Length == 0) return;
            target.Inlines.Add(new Run(buffer.ToString()));
            buffer.Clear();
        }

        private static bool IsEmojiCandidate(int cp, bool hasEmojiVs)
        {
            if (hasEmojiVs && cp >= 0x2000) return true;
            if (cp >= 0x1F000) return true;
            // Miscellaneous Symbols, Dingbats, Arrows, Technical symbols that have color emoji variants
            return (cp >= 0x2300 && cp <= 0x27BF) || (cp >= 0x2B00 && cp <= 0x2BFF);
        }

        private static DrawingImage? TryGetColorEmojiImage(int codepoint, Color foregroundColor)
        {
            if (_emojiTypeface == null || _colrBaseMap == null || _colrLayers == null || _palette == null)
            {
                return null;
            }

            if (!_emojiTypeface.CharacterToGlyphMap.TryGetValue(codepoint, out ushort baseGlyphId))
            {
                return null;
            }

            if (!_colrBaseMap.TryGetValue(baseGlyphId, out ColrBaseEntry baseEntry) || baseEntry.NumLayers <= 0)
            {
                return null;
            }

            uint fgPacked = ((uint)foregroundColor.A << 24) | ((uint)foregroundColor.R << 16) | ((uint)foregroundColor.G << 8) | foregroundColor.B;
            ulong cacheKey = ((ulong)baseGlyphId << 32) | fgPacked;

            lock (InitLock)
            {
                if (ImageCache.TryGetValue(cacheKey, out DrawingImage? cached))
                {
                    return cached;
                }

                const double ReferenceEmSize = 32.0;
                DrawingGroup group = new DrawingGroup();
                Rect unionBounds = Rect.Empty;

                int end = Math.Min(_colrLayers.Length, baseEntry.FirstLayerIndex + baseEntry.NumLayers);
                for (int idx = baseEntry.FirstLayerIndex; idx < end; idx++)
                {
                    ColrLayerEntry layer = _colrLayers[idx];
                    Geometry outline = _emojiTypeface.GetGlyphOutline(layer.GlyphId, ReferenceEmSize, ReferenceEmSize);
                    if (outline == null || outline.IsEmpty())
                    {
                        continue;
                    }

                    Color layerColor = layer.PaletteIndex == 0xFFFF
                        ? foregroundColor
                        : (layer.PaletteIndex < _palette.Length ? _palette[layer.PaletteIndex] : foregroundColor);

                    SolidColorBrush brush = new SolidColorBrush(layerColor);
                    brush.Freeze();

                    if (outline.CanFreeze && !outline.IsFrozen)
                    {
                        outline.Freeze();
                    }

                    Rect b = outline.Bounds;
                    if (!b.IsEmpty)
                    {
                        unionBounds = unionBounds.IsEmpty ? b : Rect.Union(unionBounds, b);
                    }

                    group.Children.Add(new GeometryDrawing(brush, null, outline));
                }

                if (group.Children.Count == 0 || unionBounds.IsEmpty)
                {
                    ImageCache[cacheKey] = null;
                    return null;
                }

                // Add a transparent square anchor centered around the union bounds so tall/wide emojis stay proportional
                double maxDim = Math.Max(unionBounds.Width, unionBounds.Height);
                double pad = maxDim * 0.05;
                double squareSize = maxDim + pad * 2.0;
                double cx = unionBounds.X + unionBounds.Width * 0.5;
                double cy = unionBounds.Y + unionBounds.Height * 0.5;
                Rect anchorRect = new Rect(cx - squareSize * 0.5, cy - squareSize * 0.5, squareSize, squareSize);

                RectangleGeometry anchorGeo = new RectangleGeometry(anchorRect);
                anchorGeo.Freeze();
                group.Children.Insert(0, new GeometryDrawing(Brushes.Transparent, null, anchorGeo));
                group.Freeze();

                DrawingImage image = new DrawingImage(group);
                image.Freeze();
                ImageCache[cacheKey] = image;
                return image;
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;

            lock (InitLock)
            {
                if (_initialized) return;
                _initialized = true;

                try
                {
                    Typeface typeface = new Typeface(EmojiFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
                    if (!typeface.TryGetGlyphTypeface(out GlyphTypeface? gtf) || gtf == null)
                    {
                        return;
                    }

                    _emojiTypeface = gtf;
                    using Stream fontStream = gtf.GetFontStream();
                    ParseColrAndCpal(fontStream);
                }
                catch
                {
                    // If the host OS lacks Segoe UI Emoji or cannot parse COLR/CPAL, leave tables null
                    _colrBaseMap = null;
                    _colrLayers = null;
                    _palette = null;
                }
            }
        }

        private static void ParseColrAndCpal(Stream stream)
        {
            if (!stream.CanSeek)
            {
                using MemoryStream ms = new MemoryStream();
                stream.CopyTo(ms);
                ms.Position = 0;
                ParseColrAndCpalFromSeekable(ms);
                return;
            }

            stream.Position = 0;
            ParseColrAndCpalFromSeekable(stream);
        }

        private static void ParseColrAndCpalFromSeekable(Stream stream)
        {
            using BinaryReader br = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

            uint sfntVersion = ReadUInt32BE(br);
            if (sfntVersion == 0x74746366) // 'ttcf' TrueType Collection
            {
                br.ReadBytes(4); // major/minor version
                uint numFonts = ReadUInt32BE(br);
                if (numFonts == 0) return;
                uint firstFontOffset = ReadUInt32BE(br);
                stream.Position = firstFontOffset;
                ReadUInt32BE(br); // sfntVersion of first font
            }

            ushort numTables = ReadUInt16BE(br);
            br.ReadBytes(6); // searchRange, entrySelector, rangeShift

            long colrOffset = -1;
            long cpalOffset = -1;

            for (int t = 0; t < numTables; t++)
            {
                string tag = Encoding.ASCII.GetString(br.ReadBytes(4));
                ReadUInt32BE(br); // checkSum
                uint offset = ReadUInt32BE(br);
                ReadUInt32BE(br); // length

                if (tag == "COLR") colrOffset = offset;
                else if (tag == "CPAL") cpalOffset = offset;
            }

            if (colrOffset < 0 || cpalOffset < 0)
            {
                return;
            }

            // Parse CPAL palette 0
            stream.Position = cpalOffset;
            ReadUInt16BE(br); // version
            ushort numPaletteEntries = ReadUInt16BE(br);
            ushort numPalettes = ReadUInt16BE(br);
            ushort numColorRecords = ReadUInt16BE(br);
            uint colorRecordsOffset = ReadUInt32BE(br);
            if (numPalettes == 0 || numPaletteEntries == 0 || numColorRecords == 0) return;

            ushort firstPaletteStartIndex = ReadUInt16BE(br);
            stream.Position = cpalOffset + colorRecordsOffset + (long)firstPaletteStartIndex * 4L;

            Color[] palette = new Color[numPaletteEntries];
            for (int c = 0; c < numPaletteEntries; c++)
            {
                byte b = br.ReadByte();
                byte g = br.ReadByte();
                byte r = br.ReadByte();
                byte a = br.ReadByte();
                palette[c] = Color.FromArgb(a, r, g, b);
            }

            // Parse COLR v0 base glyph & layer tables (present in both COLR v0 and COLR v1)
            stream.Position = colrOffset;
            ReadUInt16BE(br); // version (0 or 1)
            ushort numBaseGlyphRecords = ReadUInt16BE(br);
            uint baseGlyphRecordsOffset = ReadUInt32BE(br);
            uint layerRecordsOffset = ReadUInt32BE(br);
            ushort numLayerRecords = ReadUInt16BE(br);

            if (numBaseGlyphRecords == 0 || numLayerRecords == 0) return;

            Dictionary<ushort, ColrBaseEntry> baseMap = new Dictionary<ushort, ColrBaseEntry>(numBaseGlyphRecords);
            stream.Position = colrOffset + baseGlyphRecordsOffset;
            for (int b = 0; b < numBaseGlyphRecords; b++)
            {
                ushort gid = ReadUInt16BE(br);
                ushort firstLayer = ReadUInt16BE(br);
                ushort numLayers = ReadUInt16BE(br);
                baseMap[gid] = new ColrBaseEntry(firstLayer, numLayers);
            }

            ColrLayerEntry[] layers = new ColrLayerEntry[numLayerRecords];
            stream.Position = colrOffset + layerRecordsOffset;
            for (int l = 0; l < numLayerRecords; l++)
            {
                ushort layerGid = ReadUInt16BE(br);
                ushort palIdx = ReadUInt16BE(br);
                layers[l] = new ColrLayerEntry(layerGid, palIdx);
            }

            _palette = palette;
            _colrBaseMap = baseMap;
            _colrLayers = layers;
        }

        private static ushort ReadUInt16BE(BinaryReader br)
        {
            byte b0 = br.ReadByte();
            byte b1 = br.ReadByte();
            return (ushort)((b0 << 8) | b1);
        }

        private static uint ReadUInt32BE(BinaryReader br)
        {
            byte b0 = br.ReadByte();
            byte b1 = br.ReadByte();
            byte b2 = br.ReadByte();
            byte b3 = br.ReadByte();
            return ((uint)b0 << 24) | ((uint)b1 << 16) | ((uint)b2 << 8) | b3;
        }
    }
}
