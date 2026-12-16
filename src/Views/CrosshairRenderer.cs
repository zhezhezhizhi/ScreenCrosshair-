using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using CrosshairMaster.Models;

namespace CrosshairMaster.Views
{
    public static class CrosshairRenderer
    {
        private const int MaxCacheEntries = 16;
        private const int MaxGeomCacheEntries = 64;
        private const int MaxBrushCacheEntries = 128;

        private sealed class CachedGeomPair
        {
            public Geometry Fill;
            public Geometry Rim;
            public Geometry OuterClip;
        }

        private static SolidColorBrush CreateFrozenBrush(Color c)
        {
            SolidColorBrush brush = new SolidColorBrush(c);
            brush.Freeze();
            return brush;
        }

        private static readonly SolidColorBrush GridLineBrush = CreateFrozenBrush(Color.FromArgb(45, 255, 255, 255));
        private static readonly SolidColorBrush CenterMarkerBrush = CreateFrozenBrush(Color.FromArgb(180, 0, 229, 255));

        private static readonly Dictionary<string, KeyValuePair<DateTime, BitmapImage>> _imageCache =
            new Dictionary<string, KeyValuePair<DateTime, BitmapImage>>();
        private static readonly List<string> _imageCacheOrder = new List<string>();

        private static readonly Dictionary<string, CachedGeomPair> _geomCache =
            new Dictionary<string, CachedGeomPair>();
        private static readonly List<string> _geomCacheOrder = new List<string>();

        private static readonly object _brushCacheLock = new object();
        private static readonly Dictionary<uint, SolidColorBrush> _brushCache =
            new Dictionary<uint, SolidColorBrush>();
        private static readonly List<uint> _brushCacheOrder = new List<uint>();

        public static bool TryParseHexColor(string hex, out Color color)
        {
            color = Color.FromRgb(0, 255, 0);
            if (string.IsNullOrEmpty(hex)) return false;

            string raw = hex.Trim();
            if (!raw.StartsWith("#", StringComparison.Ordinal)) return false;

            string digits = raw.Substring(1);
            int len = digits.Length;
            if (len != 3 && len != 4 && len != 6 && len != 8) return false;

            for (int i = 0; i < len; i++)
            {
                char ch = digits[i];
                bool isHex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
                if (!isHex) return false;
            }

            if (len == 3)
            {
                byte r = (byte)(int.Parse(digits.Substring(0, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                byte g = (byte)(int.Parse(digits.Substring(1, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                byte b = (byte)(int.Parse(digits.Substring(2, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                color = Color.FromRgb(r, g, b);
                return true;
            }
            if (len == 4)
            {
                byte a = (byte)(int.Parse(digits.Substring(0, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                byte r = (byte)(int.Parse(digits.Substring(1, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                byte g = (byte)(int.Parse(digits.Substring(2, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                byte b = (byte)(int.Parse(digits.Substring(3, 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture) * 17);
                color = Color.FromArgb(a, r, g, b);
                return true;
            }
            if (len == 6)
            {
                byte r = byte.Parse(digits.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                byte g = byte.Parse(digits.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                byte b = byte.Parse(digits.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                color = Color.FromRgb(r, g, b);
                return true;
            }

            byte aa = byte.Parse(digits.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            byte rr = byte.Parse(digits.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            byte gg = byte.Parse(digits.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            byte bb = byte.Parse(digits.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            color = Color.FromArgb(aa, rr, gg, bb);
            return true;
        }

        public static SolidColorBrush ParseBrush(string hex, double alpha)
        {
            Color c;
            if (!TryParseHexColor(hex, out c))
            {
                c = Color.FromRgb(0, 255, 0);
            }
            c.A = (byte)Math.Max(0, Math.Min(255, (int)(c.A * Math.Max(0.0, Math.Min(1.0, alpha)))));
            uint argb = ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;

            lock (_brushCacheLock)
            {
                SolidColorBrush cached;
                if (_brushCache.TryGetValue(argb, out cached))
                {
                    _brushCacheOrder.Remove(argb);
                    _brushCacheOrder.Add(argb);
                    return cached;
                }

                SolidColorBrush brush = new SolidColorBrush(c);
                brush.Freeze();

                while (_brushCache.Count >= MaxBrushCacheEntries && _brushCacheOrder.Count > 0)
                {
                    uint oldest = _brushCacheOrder[0];
                    _brushCacheOrder.RemoveAt(0);
                    _brushCache.Remove(oldest);
                }

                _brushCache[argb] = brush;
                _brushCacheOrder.Add(argb);
                return brush;
            }
        }

        public static BitmapImage LoadUncachedBitmap(string path, int maxDecodeWidth = 0)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                int targetDecodeW = 0;
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    if (maxDecodeWidth > 0)
                    {
                        try
                        {
                            BitmapDecoder dec = BitmapDecoder.Create(ms, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                            if (dec.Frames.Count > 0 && dec.Frames[0].PixelWidth > maxDecodeWidth)
                            {
                                targetDecodeW = maxDecodeWidth;
                            }
                        }
                        catch { }
                        ms.Position = 0;
                    }

                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    if (targetDecodeW > 0) bi.DecodePixelWidth = targetDecodeW;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
            catch
            {
                return null;
            }
        }

        public static BitmapImage GetCachedBitmap(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (!File.Exists(path))
            {
                _imageCache.Remove(path);
                _imageCacheOrder.Remove(path);
                return null;
            }

            try
            {
                DateTime lastWrite = File.GetLastWriteTimeUtc(path);
                KeyValuePair<DateTime, BitmapImage> cached;
                if (_imageCache.TryGetValue(path, out cached) && cached.Key == lastWrite)
                {
                    _imageCacheOrder.Remove(path);
                    _imageCacheOrder.Add(path);
                    return cached.Value;
                }

                BitmapImage bi = LoadUncachedBitmap(path, 0);
                if (bi == null) return null;

                _imageCacheOrder.Remove(path);
                while (_imageCacheOrder.Count >= MaxCacheEntries)
                {
                    string oldest = _imageCacheOrder[0];
                    _imageCacheOrder.RemoveAt(0);
                    _imageCache.Remove(oldest);
                }

                _imageCache[path] = new KeyValuePair<DateTime, BitmapImage>(lastWrite, bi);
                _imageCacheOrder.Add(path);
                return bi;
            }
            catch
            {
                return null;
            }
        }

        public static void RenderLayers(Canvas canvas, IEnumerable<CrosshairLayer> layers, double originX, double originY, double scale = 1.0, bool showPixelGrid = false, bool applyOffset = true)
        {
            canvas.Children.Clear();
            if (layers == null) return;

            if (showPixelGrid && scale >= 4.0)
            {
                DrawPixelGrid(canvas, originX, originY, scale);
            }

            foreach (CrosshairLayer layer in layers)
            {
                if (layer != null && layer.Enabled)
                {
                    RenderSingleLayer(canvas, layer, originX, originY, scale, applyOffset);
                }
            }

            if (showPixelGrid && scale >= 6.0)
            {
                DrawCenterMarker(canvas, originX, originY, scale);
            }
        }

        public static void RenderSingleLayer(Canvas canvas, CrosshairLayer layer, double originX, double originY, double scale = 1.0, bool applyOffset = true)
        {
            if (layer == null) return;

            double cx = applyOffset ? (originX + layer.OffsetX * scale) : originX;
            double cy = applyOffset ? (originY + layer.OffsetY * scale) : originY;
            string mode = layer.LineMode ?? "Both";

            // 1. Custom Image Reticle
            if (mode == "CustomImage" || (!string.IsNullOrEmpty(layer.CustomImagePath) && mode == "Image"))
            {
                BitmapImage img = GetCachedBitmap(layer.CustomImagePath);
                if (img != null)
                {
                    double imgW = (layer.ImageWidth > 0 ? layer.ImageWidth : 32) * scale;
                    double imgH = (layer.ImageHeight > 0 ? layer.ImageHeight : 32) * scale;

                    Image imgControl = new Image
                    {
                        Source = img,
                        Width = imgW,
                        Height = imgH,
                        Opacity = Math.Max(0.0, Math.Min(1.0, layer.Alpha)),
                        Stretch = layer.LockAspectRatio ? Stretch.Uniform : Stretch.Fill,
                        SnapsToDevicePixels = false
                    };

                    RenderOptions.SetBitmapScalingMode(imgControl, BitmapScalingMode.HighQuality);
                    double totalRot = layer.Rotation + layer.ImageRotation;
                    if (Math.Abs(totalRot) > 0.0001)
                    {
                        imgControl.RenderTransformOrigin = new Point(0.5, 0.5);
                        imgControl.RenderTransform = new RotateTransform(totalRot);
                    }

                    Canvas.SetLeft(imgControl, cx - imgW / 2.0);
                    Canvas.SetTop(imgControl, cy - imgH / 2.0);
                    canvas.Children.Add(imgControl);
                    return;
                }
            }

            Canvas layerContainer = canvas;
            if (Math.Abs(layer.Rotation) > 0.0001)
            {
                layerContainer = new Canvas();
                layerContainer.RenderTransform = new RotateTransform(layer.Rotation, cx, cy);
                canvas.Children.Add(layerContainer);
            }

            SolidColorBrush mainBrush = ParseBrush(layer.ColorHex, layer.Alpha);
            SolidColorBrush outlineBrush = ParseBrush(layer.OutlineColorHex, layer.Alpha);
            SolidColorBrush dotBrush = ParseBrush(layer.DotColorHex, layer.Alpha);
            SolidColorBrush circleBrush = ParseBrush(layer.CircleColorHex, layer.Alpha);

            double L = Math.Max(0.0, layer.Length);
            double T = Math.Max(0.1, layer.Thickness);
            double G = layer.Gap;
            double baseOutline = Math.Max(0.1, layer.OutlineThickness);
            double lineO = layer.ShowOutline ? baseOutline : 0.0;

            double scaledT = T * scale;
            double scaledLineO = lineO * scale;
            double halfT = (T / 2.0) * scale;

            // 2. Main Lines / Vector Reticle (origin-centered & frozen geometry cache)
            if (mode == "SolidHorizontal" && L > 0)
            {
                double len = L * scale;
                DrawCachedUnifiedGeom(layerContainer, GeomKey("SolidH", len, 0, scaledT, scaledLineO), () =>
                {
                    RectangleGeometry rg = new RectangleGeometry(MakePixelRect(-len, -halfT, len * 2.0, scaledT));
                    rg.Freeze();
                    return rg;
                }, cx, cy, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "SolidVertical" && L > 0)
            {
                double len = L * scale;
                DrawCachedUnifiedGeom(layerContainer, GeomKey("SolidV", len, 0, scaledT, scaledLineO), () =>
                {
                    RectangleGeometry rg = new RectangleGeometry(MakePixelRect(-halfT, -len, scaledT, len * 2.0));
                    rg.Freeze();
                    return rg;
                }, cx, cy, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "SolidCross" && L > 0)
            {
                double len = L * scale;
                DrawCachedUnifiedGeom(layerContainer, GeomKey("SolidCross", len, 0, scaledT, scaledLineO), () =>
                {
                    RectangleGeometry rH = new RectangleGeometry(MakePixelRect(-len, -halfT, len * 2.0, scaledT));
                    RectangleGeometry rV = new RectangleGeometry(MakePixelRect(-halfT, -len, scaledT, len * 2.0));
                    rH.Freeze();
                    rV.Freeze();
                    CombinedGeometry cg = new CombinedGeometry(GeometryCombineMode.Union, rH, rV);
                    cg.Freeze();
                    return cg;
                }, cx, cy, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "XCross" && L > 0)
            {
                DrawUnifiedXCross(layerContainer, cx, cy, L * scale, G * scale, scaledT, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "Chevron" && L > 0)
            {
                DrawChevron(layerContainer, cx, cy, L * scale, G * scale, scaledT, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "Square" && L > 0)
            {
                DrawSquare(layerContainer, cx, cy, L * scale, scaledT, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "Triangle" && L > 0)
            {
                DrawTriangle(layerContainer, cx, cy, L * scale, scaledT, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "Heart" && L > 0)
            {
                DrawHeart(layerContainer, cx, cy, L * scale, scaledT, scaledLineO, mainBrush, outlineBrush);
            }
            else if (mode == "Sakura" && L > 0)
            {
                DrawSakura(layerContainer, cx, cy, L * scale, scaledT, scaledLineO, mainBrush, outlineBrush);
            }
            else if (L > 0 && (mode == "Both" || mode == "HorizontalOnly" || mode == "VerticalOnly" || mode == "TShape" || mode == "Brackets"))
            {
                bool drawHorizontal = (mode == "Both" || mode == "HorizontalOnly" || mode == "TShape");
                bool drawTop = (mode == "Both" || mode == "VerticalOnly");
                bool drawBottom = (mode == "Both" || mode == "VerticalOnly" || mode == "TShape");
                bool drawBrackets = (mode == "Brackets");

                string armKey = drawBrackets
                    ? GeomKey(mode, L * scale, G * scale, scaledT, scaledLineO, scale)
                    : GeomKey(mode, L * scale, G * scale, scaledT, scaledLineO);
                DrawCachedUnifiedGeom(layerContainer, armKey, () =>
                {
                    List<Geometry> armGeoms = new List<Geometry>(6);

                    if (drawHorizontal)
                    {
                        double w = L * scale;
                        RectangleGeometry gL = new RectangleGeometry(MakePixelRect(-(G + L) * scale, -halfT, w, scaledT));
                        RectangleGeometry gR = new RectangleGeometry(MakePixelRect(G * scale, -halfT, w, scaledT));
                        gL.Freeze();
                        gR.Freeze();
                        armGeoms.Add(gL);
                        armGeoms.Add(gR);
                    }

                    if (drawTop)
                    {
                        RectangleGeometry gT = new RectangleGeometry(MakePixelRect(-halfT, -(G + L) * scale, scaledT, L * scale));
                        gT.Freeze();
                        armGeoms.Add(gT);
                    }

                    if (drawBottom)
                    {
                        RectangleGeometry gB = new RectangleGeometry(MakePixelRect(-halfT, G * scale, scaledT, L * scale));
                        gB.Freeze();
                        armGeoms.Add(gB);
                    }

                    if (drawBrackets)
                    {
                        double tipLen = Math.Max(0.5, L * 0.4) * scale;
                        double armH = L * scale;
                        double halfH = (L / 2.0) * scale;

                        double lx = -(G + T) * scale;
                        double ly = -halfH;
                        AddFrozenRect(armGeoms, MakePixelRect(lx, ly, scaledT, armH));
                        AddFrozenRect(armGeoms, MakePixelRect(lx, ly, tipLen, scaledT));
                        AddFrozenRect(armGeoms, MakePixelRect(lx, ly + armH - scaledT, tipLen, scaledT));

                        double rx = G * scale;
                        double ry = -halfH;
                        AddFrozenRect(armGeoms, MakePixelRect(rx, ry, scaledT, armH));
                        AddFrozenRect(armGeoms, MakePixelRect(rx + scaledT - tipLen, ry, tipLen, scaledT));
                        AddFrozenRect(armGeoms, MakePixelRect(rx + scaledT - tipLen, ry + armH - scaledT, tipLen, scaledT));
                    }

                    return CombineGeometries(armGeoms);
                }, cx, cy, scaledLineO, mainBrush, outlineBrush);
            }

            // 3. Center Circle (origin-centered & frozen geometry cache)
            bool shouldDrawCircle = (layer.ShowCircle || mode == "CircleOnly");
            double circleRadius = layer.CircleRadius > 0 ? layer.CircleRadius : 20.0;
            double circleThick = layer.CircleThickness > 0 ? layer.CircleThickness : 2.0;

            if (shouldDrawCircle && circleRadius > 0)
            {
                double r = circleRadius * scale;
                double ct = Math.Max(0.1, circleThick * scale);
                double circleOutScaled = layer.CircleOutline ? (baseOutline * scale) : 0.0;

                DrawCachedUnifiedGeom(layerContainer, GeomKey("Circle", r, 0, ct, circleOutScaled), () =>
                {
                    double outerR = r + ct / 2.0;
                    double innerR = r - ct / 2.0;
                    EllipseGeometry outerRing = new EllipseGeometry(new Point(0, 0), outerR, outerR);
                    outerRing.Freeze();
                    if (innerR > 0.05)
                    {
                        EllipseGeometry innerHole = new EllipseGeometry(new Point(0, 0), innerR, innerR);
                        innerHole.Freeze();
                        CombinedGeometry cg = new CombinedGeometry(GeometryCombineMode.Exclude, outerRing, innerHole);
                        cg.Freeze();
                        return cg;
                    }
                    return outerRing;
                }, cx, cy, circleOutScaled, circleBrush, outlineBrush);
            }

            // 4. Center Dot (origin-centered & frozen geometry cache)
            bool shouldDrawDot = (layer.ShowDot || mode == "DotOnly");
            double dotSize = layer.DotSize > 0 ? layer.DotSize : 2.0;

            if (shouldDrawDot && dotSize > 0)
            {
                double dotRenderSize = Math.Max(0.1, dotSize * scale);
                double dotOutScaled = layer.DotOutline ? (baseOutline * scale) : 0.0;
                bool isSquare = ((layer.DotShape ?? "Square") == "Square");

                string dotModeKey = isSquare ? "DotSq" : "DotCi";
                DrawCachedUnifiedGeom(layerContainer, GeomKey(dotModeKey, dotRenderSize, 0, 0, dotOutScaled), () =>
                {
                    Geometry g = isSquare
                        ? (Geometry)new RectangleGeometry(new Rect(-dotRenderSize / 2.0, -dotRenderSize / 2.0, dotRenderSize, dotRenderSize))
                        : new EllipseGeometry(new Point(0, 0), dotRenderSize / 2.0, dotRenderSize / 2.0);
                    g.Freeze();
                    return g;
                }, cx, cy, dotOutScaled, dotBrush, outlineBrush);
            }
        }

        private static void AddFrozenRect(List<Geometry> target, Rect r)
        {
            RectangleGeometry rg = new RectangleGeometry(r);
            rg.Freeze();
            target.Add(rg);
        }

        public static double EstimateLayerHalfExtentDip(CrosshairLayer l)
        {
            if (l == null) return 0.0;

            string lm = l.LineMode ?? "Both";
            double L = Math.Max(0.0, l.Length);
            double T = Math.Max(0.1, l.Thickness);
            double G = l.Gap;
            double O = l.ShowOutline ? Math.Max(0.1, l.OutlineThickness) : 0.0;
            double maxR = 0.0;

            if (lm == "CustomImage")
            {
                double iw = l.ImageWidth > 0 ? l.ImageWidth : 32.0;
                double ih = l.ImageHeight > 0 ? l.ImageHeight : 32.0;
                maxR = Math.Sqrt(iw * iw + ih * ih) * 0.5 + 4.0;
            }
            else if (lm == "Square")
            {
                maxR = (Math.Max(1.0, L) + T * 0.5) * 1.42 + O * 2.0;
            }
            else if (lm == "Chevron")
            {
                maxR = Math.Abs(G) + Math.Max(L, T * 0.6) * 1.25 + T * 1.6 + O * 2.5;
            }
            else if (lm == "Brackets")
            {
                double maxX = Math.Max(Math.Abs(G), Math.Abs(G + T));
                double maxY = L * 0.5 + T;
                maxR = Math.Sqrt(maxX * maxX + maxY * maxY) + T + O * 2.0;
            }
            else if (lm == "Triangle" || lm == "Heart" || lm == "Sakura")
            {
                maxR = Math.Max(4.0, L) * 1.2 + T * 1.5 + O * 2.5;
            }
            else if (lm == "SolidCross" || lm == "SolidHorizontal" || lm == "SolidVertical")
            {
                maxR = L + T + O * 2.0;
            }
            else if (lm != "DotOnly" && lm != "CircleOnly")
            {
                double armFar = Math.Max(Math.Abs(G), Math.Abs(G + L));
                maxR = armFar + T + O * 2.0;
            }

            if (l.ShowCircle || lm == "CircleOnly")
            {
                double cr = l.CircleRadius > 0 ? l.CircleRadius : 20.0;
                double ct = l.CircleThickness > 0 ? l.CircleThickness : 2.0;
                double co = l.CircleOutline ? Math.Max(0.1, l.OutlineThickness) : 0.0;
                maxR = Math.Max(maxR, cr + ct * 0.5 + co * 2.0);
            }

            if (l.ShowDot || lm == "DotOnly")
            {
                double ds = l.DotSize > 0 ? l.DotSize : 2.0;
                double dOut = l.DotOutline ? Math.Max(0.1, l.OutlineThickness) : 0.0;
                double halfDiag = ((l.DotShape ?? "Square") == "Square") ? ds * 0.72 : ds * 0.55;
                maxR = Math.Max(maxR, halfDiag + dOut * 2.0);
            }

            return maxR;
        }

        private static Rect MakePixelRect(double x, double y, double w, double h)
        {
            return new Rect(x, y, Math.Max(0.1, w), Math.Max(0.1, h));
        }

        private static Geometry CombineGeometries(IEnumerable<Geometry> geoms)
        {
            Geometry unionGeom = null;
            foreach (Geometry g in geoms)
            {
                if (g == null) continue;
                unionGeom = (unionGeom == null) ? g : new CombinedGeometry(GeometryCombineMode.Union, unionGeom, g);
            }
            if (unionGeom != null && unionGeom.CanFreeze) unionGeom.Freeze();
            return unionGeom;
        }

        private static bool TryGetGeomCache(string cacheKey, out CachedGeomPair pair)
        {
            if (_geomCache.TryGetValue(cacheKey, out pair))
            {
                _geomCacheOrder.Remove(cacheKey);
                _geomCacheOrder.Add(cacheKey);
                return true;
            }
            pair = null;
            return false;
        }

        private static void StoreGeomCache(string cacheKey, CachedGeomPair pair)
        {
            while (_geomCacheOrder.Count >= MaxGeomCacheEntries)
            {
                string oldest = _geomCacheOrder[0];
                _geomCacheOrder.RemoveAt(0);
                _geomCache.Remove(oldest);
            }
            _geomCache[cacheKey] = pair;
            _geomCacheOrder.Add(cacheKey);
        }

        private static TranslateTransform CreateFrozenTranslate(double cx, double cy)
        {
            TranslateTransform tt = new TranslateTransform(cx, cy);
            tt.Freeze();
            return tt;
        }

        private static void DrawCachedUnifiedGeom(
            Canvas canvas,
            string cacheKey,
            Func<Geometry> originGeomFactory,
            double cx,
            double cy,
            double outline,
            Brush mainBrush,
            Brush outlineBrush)
        {
            CachedGeomPair pair;
            if (!TryGetGeomCache(cacheKey, out pair))
            {
                Geometry fillGeom = originGeomFactory();
                if (fillGeom == null) return;
                if (!fillGeom.IsFrozen && fillGeom.CanFreeze) fillGeom.Freeze();

                Geometry outerClip = null;
                if (outline > 0)
                {
                    Rect bounds = fillGeom.Bounds;
                    double pad = Math.Max(64.0, outline * 4.0 + 32.0);
                    Rect clipRect = bounds.IsEmpty
                        ? new Rect(-10000, -10000, 20000, 20000)
                        : new Rect(bounds.X - pad, bounds.Y - pad, bounds.Width + pad * 2.0, bounds.Height + pad * 2.0);

                    RectangleGeometry clipRectGeom = new RectangleGeometry(clipRect);
                    clipRectGeom.Freeze();
                    CombinedGeometry combinedClip = new CombinedGeometry(GeometryCombineMode.Exclude, clipRectGeom, fillGeom);
                    combinedClip.Freeze();
                    outerClip = combinedClip;
                }

                pair = new CachedGeomPair { Fill = fillGeom, OuterClip = outerClip };
                StoreGeomCache(cacheKey, pair);
            }

            if (pair == null || pair.Fill == null) return;
            TranslateTransform pos = CreateFrozenTranslate(cx, cy);

            if (outline > 0 && outlineBrush != null && pair.OuterClip != null)
            {
                canvas.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = pair.Fill,
                    Stroke = outlineBrush,
                    StrokeThickness = outline * 2.0,
                    StrokeLineJoin = PenLineJoin.Miter,
                    Clip = pair.OuterClip,
                    RenderTransform = pos,
                    SnapsToDevicePixels = false
                });
            }

            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = pair.Fill,
                Fill = mainBrush,
                RenderTransform = pos,
                SnapsToDevicePixels = false
            });
        }

        private static void DrawUnifiedXCross(Canvas canvas, double cx, double cy, double length, double gap, double thick, double outline, Brush mainBrush, Brush outlineBrush)
        {
            double len = Math.Max(0.1, length);
            double t = Math.Max(0.1, thick);
            string key = GeomKey("XCross", len, gap, t, outline);

            DrawCachedUnifiedGeom(canvas, key, () =>
            {
                double halfT = t / 2.0;
                List<Geometry> arms = new List<Geometry>(4);
                double[] angles = new double[] { 45.0, 135.0, 225.0, 315.0 };
                for (int i = 0; i < angles.Length; i++)
                {
                    RectangleGeometry rg = new RectangleGeometry(
                        new Rect(gap, -halfT, len, t),
                        0.0, 0.0,
                        new RotateTransform(angles[i], 0.0, 0.0));
                    rg.Freeze();
                    arms.Add(rg);
                }
                return CombineGeometries(arms);
            }, cx, cy, outline, mainBrush, outlineBrush);
        }

        private static void DrawCachedWidenedStroke(
            Canvas canvas,
            string cacheKey,
            Func<Geometry> originGeomFactory,
            double cx,
            double cy,
            double thick,
            PenLineJoin join,
            PenLineCap cap,
            double outline,
            Brush mainBrush,
            Brush outlineBrush)
        {
            CachedGeomPair pair;
            if (!TryGetGeomCache(cacheKey, out pair))
            {
                Geometry baseOriginGeom = originGeomFactory();
                double t = Math.Max(0.1, thick);
                Pen fillPen = new Pen(Brushes.White, t)
                {
                    LineJoin = join,
                    StartLineCap = cap,
                    EndLineCap = cap,
                    MiterLimit = 10.0
                };
                PathGeometry fillGeom = baseOriginGeom.GetWidenedPathGeometry(fillPen);
                fillGeom.Freeze();

                Geometry rimGeom = null;
                if (outline > 0)
                {
                    Pen outlinePen = new Pen(Brushes.White, t + outline * 2.0)
                    {
                        LineJoin = join,
                        StartLineCap = cap,
                        EndLineCap = cap,
                        MiterLimit = 10.0
                    };
                    PathGeometry outerFull = baseOriginGeom.GetWidenedPathGeometry(outlinePen);
                    outerFull.Freeze();
                    CombinedGeometry outerRim = new CombinedGeometry(GeometryCombineMode.Exclude, outerFull, fillGeom);
                    outerRim.Freeze();
                    rimGeom = outerRim;
                }

                pair = new CachedGeomPair { Fill = fillGeom, Rim = rimGeom };
                StoreGeomCache(cacheKey, pair);
            }

            TranslateTransform pos = CreateFrozenTranslate(cx, cy);

            if (outline > 0 && outlineBrush != null && pair.Rim != null)
            {
                canvas.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = pair.Rim,
                    Fill = outlineBrush,
                    RenderTransform = pos,
                    SnapsToDevicePixels = false
                });
            }

            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = pair.Fill,
                Fill = mainBrush,
                RenderTransform = pos,
                SnapsToDevicePixels = false
            });
        }

        private static string GeomKey(string mode, double a, double b, double c, double d, double e = 0.0)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:F4}:{2:F4}:{3:F4}:{4:F4}:{5:F4}", mode, a, b, c, d, e);
        }

        private static void DrawSquare(Canvas canvas, double cx, double cy, double halfSize, double thick, double outline, Brush mainBrush, Brush outlineBrush)
        {
            double r = Math.Max(1.0, halfSize);
            double t = Math.Max(0.1, thick);
            string key = GeomKey("Square", r, 0, t, outline);

            DrawCachedUnifiedGeom(canvas, key, () =>
            {
                double halfT = t / 2.0;
                RectangleGeometry outerBox = new RectangleGeometry(new Rect(-r - halfT, -r - halfT, (r + halfT) * 2.0, (r + halfT) * 2.0));
                outerBox.Freeze();
                if (r - halfT > 0.05)
                {
                    RectangleGeometry innerHole = new RectangleGeometry(new Rect(-r + halfT, -r + halfT, (r - halfT) * 2.0, (r - halfT) * 2.0));
                    innerHole.Freeze();
                    CombinedGeometry sqGeom = new CombinedGeometry(GeometryCombineMode.Exclude, outerBox, innerHole);
                    sqGeom.Freeze();
                    return sqGeom;
                }
                return outerBox;
            }, cx, cy, outline, mainBrush, outlineBrush);
        }

        private static void DrawChevron(Canvas canvas, double cx, double cy, double size, double gap, double thick, double outline, Brush mainBrush, Brush outlineBrush)
        {
            string key = GeomKey("Chevron", size, gap, thick, outline);
            DrawCachedWidenedStroke(canvas, key, () =>
            {
                // Keep outer apex tip anchored directly on (0, -gap) relative to center
                double effSize = Math.Max(size, thick * 0.6);
                double sinHalfAngle = 0.7 / Math.Sqrt(1.0 + 0.7 * 0.7);
                double miterOffset = (thick / 2.0) / sinHalfAngle;
                double topY = (-gap) + miterOffset;

                Point pTop = new Point(0, topY);
                Point pLeft = new Point(-effSize * 0.7, topY + effSize);
                Point pRight = new Point(effSize * 0.7, topY + effSize);

                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext ctx = sg.Open())
                {
                    ctx.BeginFigure(pLeft, false, false);
                    ctx.LineTo(pTop, true, false);
                    ctx.LineTo(pRight, true, false);
                }
                sg.Freeze();
                return sg;
            }, cx, cy, thick, PenLineJoin.Miter, PenLineCap.Flat, outline, mainBrush, outlineBrush);
        }

        private static void DrawTriangle(Canvas canvas, double cx, double cy, double radius, double thick, double outline, Brush mainBrush, Brush outlineBrush)
        {
            string key = GeomKey("Triangle", radius, 0, thick, outline);
            DrawCachedWidenedStroke(canvas, key, () =>
            {
                double r = Math.Max(2.0, radius);
                double dx = r * 0.86602540378;
                double dy = r * 0.5;

                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext ctx = sg.Open())
                {
                    ctx.BeginFigure(new Point(0, -r), false, true);
                    ctx.LineTo(new Point(dx, dy), true, false);
                    ctx.LineTo(new Point(-dx, dy), true, false);
                }
                sg.Freeze();
                return sg;
            }, cx, cy, thick, PenLineJoin.Miter, PenLineCap.Flat, outline, mainBrush, outlineBrush);
        }

        private static void DrawHeart(Canvas canvas, double cx, double cy, double radius, double thick, double outline, Brush mainBrush, Brush outlineBrush)
        {
            string key = GeomKey("Heart", radius, 0, thick, outline);
            DrawCachedWidenedStroke(canvas, key, () =>
            {
                double r = Math.Max(3.0, radius);
                double yShift = -0.10 * r;
                Point cleft = new Point(0, yShift - 0.30 * r);
                Point bottomTip = new Point(0, yShift + 0.92 * r);

                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext ctx = sg.Open())
                {
                    ctx.BeginFigure(cleft, false, true);
                    ctx.BezierTo(
                        new Point(0.28 * r, yShift - 0.88 * r),
                        new Point(1.00 * r, yShift - 0.78 * r),
                        new Point(0.98 * r, yShift - 0.16 * r), true, true);
                    ctx.BezierTo(
                        new Point(0.98 * r, yShift + 0.36 * r),
                        new Point(0.44 * r, yShift + 0.64 * r),
                        bottomTip, true, true);
                    ctx.BezierTo(
                        new Point(-0.44 * r, yShift + 0.64 * r),
                        new Point(-0.98 * r, yShift + 0.36 * r),
                        new Point(-0.98 * r, yShift - 0.16 * r), true, true);
                    ctx.BezierTo(
                        new Point(-1.00 * r, yShift - 0.78 * r),
                        new Point(-0.28 * r, yShift - 0.88 * r),
                        cleft, true, true);
                }
                sg.Freeze();
                return sg;
            }, cx, cy, thick, PenLineJoin.Round, PenLineCap.Round, outline, mainBrush, outlineBrush);
        }

        private static Point Polar(double cx, double cy, double angleRad, double dist)
        {
            return new Point(cx + Math.Cos(angleRad) * dist, cy + Math.Sin(angleRad) * dist);
        }

        private static void DrawSakura(Canvas canvas, double cx, double cy, double radius, double thick, double outline, Brush mainBrush, Brush outlineBrush)
        {
            string key = GeomKey("Sakura", radius, 0, thick, outline);
            DrawCachedWidenedStroke(canvas, key, () =>
            {
                double r = Math.Max(4.0, radius);
                double innerR = r * 0.18;

                StreamGeometry sg = new StreamGeometry();
                using (StreamGeometryContext ctx = sg.Open())
                {
                    for (int k = 0; k < 5; k++)
                    {
                        double a = -Math.PI / 2.0 + k * (2.0 * Math.PI / 5.0);
                        Point pStart = Polar(0, 0, a - 0.30, innerR);
                        Point pLTip = Polar(0, 0, a - 0.09, r * 0.98);
                        Point pNotch = Polar(0, 0, a, r * 0.78);
                        Point pRTip = Polar(0, 0, a + 0.09, r * 0.98);
                        Point pEnd = Polar(0, 0, a + 0.30, innerR);

                        ctx.BeginFigure(pStart, false, false);
                        ctx.BezierTo(
                            Polar(0, 0, a - 0.60, r * 0.52),
                            Polar(0, 0, a - 0.34, r * 0.96),
                            pLTip, true, true);
                        ctx.LineTo(pNotch, true, true);
                        ctx.LineTo(pRTip, true, true);
                        ctx.BezierTo(
                            Polar(0, 0, a + 0.34, r * 0.96),
                            Polar(0, 0, a + 0.60, r * 0.52),
                            pEnd, true, true);
                    }
                }
                sg.Freeze();
                return sg;
            }, cx, cy, thick, PenLineJoin.Round, PenLineCap.Round, outline, mainBrush, outlineBrush);
        }

        public static void DrawPixelGrid(Canvas canvas, double cx, double cy, double scale)
        {
            if (canvas == null || scale <= 0) return;
            double w = canvas.Width > 0 ? canvas.Width : 340;
            double h = canvas.Height > 0 ? canvas.Height : 270;

            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext ctx = sg.Open())
            {
                double step = scale;
                for (double x = cx; x < w; x += step)
                {
                    double rx = Math.Round(x);
                    ctx.BeginFigure(new Point(rx, 0), false, false);
                    ctx.LineTo(new Point(rx, h), true, false);
                }
                for (double x = cx - step; x >= 0; x -= step)
                {
                    double rx = Math.Round(x);
                    ctx.BeginFigure(new Point(rx, 0), false, false);
                    ctx.LineTo(new Point(rx, h), true, false);
                }
                for (double y = cy; y < h; y += step)
                {
                    double ry = Math.Round(y);
                    ctx.BeginFigure(new Point(0, ry), false, false);
                    ctx.LineTo(new Point(w, ry), true, false);
                }
                for (double y = cy - step; y >= 0; y -= step)
                {
                    double ry = Math.Round(y);
                    ctx.BeginFigure(new Point(0, ry), false, false);
                    ctx.LineTo(new Point(w, ry), true, false);
                }
            }
            sg.Freeze();

            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = sg,
                Stroke = GridLineBrush,
                StrokeThickness = 1,
                SnapsToDevicePixels = true,
                IsHitTestVisible = false
            });
        }

        public static void DrawCenterMarker(Canvas canvas, double cx, double cy, double scale)
        {
            if (canvas == null) return;
            double arm = scale * 4;
            StreamGeometry sg = new StreamGeometry();
            using (StreamGeometryContext ctx = sg.Open())
            {
                ctx.BeginFigure(new Point(cx - arm, cy), false, false);
                ctx.LineTo(new Point(cx + arm, cy), true, false);
                ctx.BeginFigure(new Point(cx, cy - arm), false, false);
                ctx.LineTo(new Point(cx, cy + arm), true, false);
            }
            sg.Freeze();

            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = sg,
                Stroke = CenterMarkerBrush,
                StrokeThickness = 1,
                SnapsToDevicePixels = true,
                IsHitTestVisible = false
            });
        }
    }
}
