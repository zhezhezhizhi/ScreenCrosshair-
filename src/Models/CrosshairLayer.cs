using System;
using System.Runtime.Serialization;

namespace CrosshairMaster.Models
{
    [DataContract]
    public class CrosshairLayer
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public bool Enabled { get; set; }

        [DataMember]
        public string LineMode { get; set; }

        [DataMember]
        public double Length { get; set; }

        [DataMember]
        public double Thickness { get; set; }

        [DataMember]
        public double Gap { get; set; }

        [DataMember]
        public string ColorHex { get; set; }

        [DataMember]
        public double Alpha { get; set; }

        [DataMember]
        public bool ShowOutline { get; set; }

        [DataMember]
        public double OutlineThickness { get; set; }

        [DataMember]
        public string OutlineColorHex { get; set; }

        [DataMember]
        public bool ShowDot { get; set; }

        [DataMember]
        public double DotSize { get; set; }

        [DataMember]
        public string DotShape { get; set; }

        [DataMember]
        public string DotColorHex { get; set; }

        [DataMember]
        public bool DotOutline { get; set; }

        [DataMember]
        public bool ShowCircle { get; set; }

        [DataMember]
        public double CircleRadius { get; set; }

        [DataMember]
        public double CircleThickness { get; set; }

        [DataMember]
        public string CircleColorHex { get; set; }

        [DataMember]
        public bool CircleOutline { get; set; }

        [DataMember]
        public double OffsetX { get; set; }

        [DataMember]
        public double OffsetY { get; set; }

        [DataMember]
        public double Rotation { get; set; }

        [DataMember]
        public bool HideOnLeftMouse { get; set; }

        [DataMember]
        public bool HideOnRightMouse { get; set; }

        [DataMember]
        public bool HideOnXButton1 { get; set; }

        [DataMember]
        public bool HideOnXButton2 { get; set; }

        [DataMember]
        public string CustomImagePath { get; set; }

        [DataMember]
        public double ImageWidth { get; set; }

        [DataMember]
        public double ImageHeight { get; set; }

        [DataMember]
        public double ImageRotation { get; set; }

        [DataMember]
        public bool LockAspectRatio { get; set; }

        public CrosshairLayer()
        {
            InitDefaults();
        }

        private void InitDefaults()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "新准星图层";
            Enabled = true;
            LineMode = "Both";
            Length = 12;
            Thickness = 2;
            Gap = 5;
            ColorHex = "#00FF00";
            Alpha = 1.0;
            ShowOutline = true;
            OutlineThickness = 1;
            OutlineColorHex = "#000000";

            ShowDot = false;
            DotSize = 2;
            DotShape = "Square";
            DotColorHex = "#FF0000";
            DotOutline = true;

            ShowCircle = false;
            CircleRadius = 20;
            CircleThickness = 2;
            CircleColorHex = "#00FF00";
            CircleOutline = false;

            OffsetX = 0;
            OffsetY = 0;
            Rotation = 0;
            HideOnLeftMouse = false;
            HideOnRightMouse = false;
            HideOnXButton1 = false;
            HideOnXButton2 = false;

            CustomImagePath = "";
            ImageWidth = 32;
            ImageHeight = 32;
            ImageRotation = 0;
            LockAspectRatio = true;
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            InitDefaults();
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            Sanitize();
        }

        public const double MinOffset = -10000.0;
        public const double MaxOffset = 10000.0;

        public static double ClampOffset(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return 0.0;
            double rounded = Math.Round(value, 3);
            if (rounded < MinOffset) return MinOffset;
            if (rounded > MaxOffset) return MaxOffset;
            return rounded;
        }

        private static double SanitizeFinite(double val, double fallback, double min, double max)
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) return fallback;
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        public void Sanitize()
        {
            if (string.IsNullOrEmpty(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(Name)) Name = "准星图层";
            if (string.IsNullOrEmpty(LineMode)) LineMode = "Both";
            if (string.IsNullOrEmpty(ColorHex)) ColorHex = "#00FF00";
            if (string.IsNullOrEmpty(OutlineColorHex)) OutlineColorHex = "#000000";
            if (string.IsNullOrEmpty(DotShape)) DotShape = "Square";
            if (string.IsNullOrEmpty(DotColorHex)) DotColorHex = "#FF0000";
            if (string.IsNullOrEmpty(CircleColorHex)) CircleColorHex = "#00FF00";
            if (CustomImagePath == null) CustomImagePath = "";

            Length = SanitizeFinite(Length, 12.0, 0.0, 2000.0);
            Thickness = SanitizeFinite(Thickness, 2.0, 0.1, 200.0);
            Gap = SanitizeFinite(Gap, 5.0, -500.0, 1000.0);
            Alpha = SanitizeFinite(Alpha, 1.0, 0.0, 1.0);
            OutlineThickness = SanitizeFinite(OutlineThickness, 1.0, 0.1, 100.0);
            DotSize = SanitizeFinite(DotSize, 2.0, 0.1, 200.0);
            CircleRadius = SanitizeFinite(CircleRadius, 20.0, 0.1, 2000.0);
            CircleThickness = SanitizeFinite(CircleThickness, 2.0, 0.1, 200.0);
            OffsetX = ClampOffset(OffsetX);
            OffsetY = ClampOffset(OffsetY);
            Rotation = SanitizeFinite(Rotation, 0.0, -3600.0, 3600.0);
            ImageWidth = SanitizeFinite(ImageWidth, 32.0, 4.0, 2000.0);
            ImageHeight = SanitizeFinite(ImageHeight, 32.0, 4.0, 2000.0);
            ImageRotation = SanitizeFinite(ImageRotation, 0.0, -3600.0, 3600.0);
        }

        public CrosshairLayer Clone()
        {
            CrosshairLayer clone = (CrosshairLayer)this.MemberwiseClone();
            clone.Id = Guid.NewGuid().ToString("N");
            clone.Name = this.Name + " (副本)";
            return clone;
        }
    }
}
