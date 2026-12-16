using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace CrosshairMaster.Views
{
    public class StartupWindow : Window
    {
        public event Action OnAnimationCompleted;

        private readonly Color _accentColor;
        private Border _card;
        private Border _iconBadge;
        private Canvas _iconCanvas;
        private Ellipse _pulseRing;
        private Ellipse _outerRing;
        private Ellipse _centerDot;
        private Line _lineLeft;
        private Line _lineRight;
        private Line _lineTop;
        private Line _lineBottom;
        private TextBlock _txtTitle;
        private TextBlock _txtSub;
        private Border _scanBar;
        private bool _isClosing = false;

        public StartupWindow(Color? accentColor = null)
        {
            _accentColor = accentColor ?? Color.FromRgb(255, 70, 85);
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = 460;
            Height = 320;

            BuildUI();

            MouseDown += (s, e) => SkipAnimation();
            KeyDown += (s, e) => SkipAnimation();
            Loaded += (s, e) => StartAnimationSequence();
        }

        private void BuildUI()
        {
            Grid host = new Grid();

            TransformGroup cardTransform = new TransformGroup();
            cardTransform.Children.Add(new ScaleTransform(0.92, 0.92));
            cardTransform.Children.Add(new TranslateTransform(0, 14));

            _card = new Border
            {
                Width = 420,
                Height = 280,
                Background = new SolidColorBrush(Color.FromArgb(248, 22, 24, 29)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(65, 255, 255, 255)),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(18),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = cardTransform,
                Opacity = 0.0,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 38,
                    ShadowDepth = 6,
                    Opacity = 0.62
                }
            };

            Grid inner = new Grid();
            inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(142) });
            inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
            inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // 1. Reticle badge icon stage
            _iconCanvas = new Canvas
            {
                Width = 114,
                Height = 114,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = false
            };
            Grid.SetRow(_iconCanvas, 0);

            double cx = 57;
            double cy = 57;

            _iconBadge = new Border
            {
                Width = 92,
                Height = 92,
                CornerRadius = new CornerRadius(18),
                BorderThickness = new Thickness(1.5),
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 63, 76)),
                Background = new SolidColorBrush(Color.FromRgb(22, 24, 29)),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.84, 0.84),
                Opacity = 0.0
            };
            Canvas.SetLeft(_iconBadge, cx - 46);
            Canvas.SetTop(_iconBadge, cy - 46);
            _iconCanvas.Children.Add(_iconBadge);

            // Subtle radar ripple pulse ring synced with accent
            _pulseRing = new Ellipse
            {
                Width = 66,
                Height = 66,
                Stroke = new SolidColorBrush(Color.FromArgb(200, _accentColor.R, _accentColor.G, _accentColor.B)),
                StrokeThickness = 1.6,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.7, 0.7),
                Opacity = 0.0
            };
            Canvas.SetLeft(_pulseRing, cx - 33);
            Canvas.SetTop(_pulseRing, cy - 33);

            // Muted slate outer reticle ring with rotate+scale transform
            TransformGroup ringTransform = new TransformGroup();
            ringTransform.Children.Add(new ScaleTransform(0.32, 0.32));
            ringTransform.Children.Add(new RotateTransform(-48));
            _outerRing = new Ellipse
            {
                Width = 58,
                Height = 58,
                Stroke = new SolidColorBrush(Color.FromRgb(92, 100, 118)),
                StrokeThickness = 1.8,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = ringTransform,
                Opacity = 0.0
            };
            Canvas.SetLeft(_outerRing, cx - 29);
            Canvas.SetTop(_outerRing, cy - 29);

            // Coral-red tactical center pip
            _centerDot = new Ellipse
            {
                Width = 8.5,
                Height = 8.5,
                Fill = new SolidColorBrush(Color.FromRgb(255, 70, 85)),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.0, 0.0),
                Opacity = 0.0
            };
            Canvas.SetLeft(_centerDot, cx - 4.25);
            Canvas.SetTop(_centerDot, cy - 4.25);

            SolidColorBrush bladeBrush = new SolidColorBrush(Color.FromRgb(246, 248, 252));
            _lineLeft = new Line { X1 = cx, Y1 = cy, X2 = cx, Y2 = cy, Stroke = bladeBrush, StrokeThickness = 3.2, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat, Opacity = 0.0 };
            _lineRight = new Line { X1 = cx, Y1 = cy, X2 = cx, Y2 = cy, Stroke = bladeBrush, StrokeThickness = 3.2, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat, Opacity = 0.0 };
            _lineTop = new Line { X1 = cx, Y1 = cy, X2 = cx, Y2 = cy, Stroke = bladeBrush, StrokeThickness = 3.2, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat, Opacity = 0.0 };
            _lineBottom = new Line { X1 = cx, Y1 = cy, X2 = cx, Y2 = cy, Stroke = bladeBrush, StrokeThickness = 3.2, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat, Opacity = 0.0 };

            _iconCanvas.Children.Add(_pulseRing);
            _iconCanvas.Children.Add(_outerRing);
            _iconCanvas.Children.Add(_lineLeft);
            _iconCanvas.Children.Add(_lineRight);
            _iconCanvas.Children.Add(_lineTop);
            _iconCanvas.Children.Add(_lineBottom);
            _iconCanvas.Children.Add(_centerDot);

            inner.Children.Add(_iconCanvas);

            // 2. Crisp Title Text + Version Pill
            _txtTitle = new TextBlock
            {
                Text = "SCREEN CROSSHAIR  " + CrosshairMaster.Models.AppConfig.AppVersion,
                FontWeight = FontWeights.Bold,
                FontSize = 17.5,
                Foreground = new SolidColorBrush(Color.FromRgb(246, 248, 252)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.0,
                RenderTransform = new TranslateTransform(0, 14)
            };
            Grid.SetRow(_txtTitle, 1);
            inner.Children.Add(_txtTitle);

            // 3. Author Attribution
            _txtSub = new TextBlock
            {
                Text = "by zhezhi",
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(142, 149, 165)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Opacity = 0.0,
                RenderTransform = new TranslateTransform(0, 8)
            };
            Grid.SetRow(_txtSub, 2);
            inner.Children.Add(_txtSub);

            // 4. Centered Scan Rail
            Border scanTrack = new Border
            {
                Width = 220,
                Height = 2.5,
                CornerRadius = new CornerRadius(1.25),
                Background = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 16),
                ClipToBounds = true
            };
            _scanBar = new Border
            {
                Width = 220,
                Height = 2.5,
                CornerRadius = new CornerRadius(1.25),
                Background = new SolidColorBrush(_accentColor),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.0, 1.0),
                Opacity = 0.95
            };
            scanTrack.Child = _scanBar;
            Grid.SetRow(scanTrack, 3);
            inner.Children.Add(scanTrack);

            _card.Child = inner;
            host.Children.Add(_card);
            Content = host;
        }

        private void StartAnimationSequence()
        {
            double cx = 57;
            double cy = 57;
            double gap = 10;
            double len = 34;

            CubicEase cubicOut = new CubicEase { EasingMode = EasingMode.EaseOut };
            QuarticEase quartOut = new QuarticEase { EasingMode = EasingMode.EaseOut };

            // Stage 0: Window Card reveal (scale + slide + fade)
            TransformGroup cardTg = (TransformGroup)_card.RenderTransform;
            ScaleTransform cardScale = (ScaleTransform)cardTg.Children[0];
            TranslateTransform cardSlide = (TranslateTransform)cardTg.Children[1];

            DoubleAnimation cardScaleAnim = new DoubleAnimation(0.92, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = cubicOut };
            cardScale.BeginAnimation(ScaleTransform.ScaleXProperty, cardScaleAnim);
            cardScale.BeginAnimation(ScaleTransform.ScaleYProperty, cardScaleAnim);
            cardSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = cubicOut });
            _card.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = cubicOut });

            // Stage 1: Badge & center coral-red pip
            ScaleTransform badgeSt = (ScaleTransform)_iconBadge.RenderTransform;
            DoubleAnimation badgeScale = new DoubleAnimation(0.84, 1.0, TimeSpan.FromMilliseconds(300))
            {
                BeginTime = TimeSpan.FromMilliseconds(40),
                EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut }
            };
            badgeSt.BeginAnimation(ScaleTransform.ScaleXProperty, badgeScale);
            badgeSt.BeginAnimation(ScaleTransform.ScaleYProperty, badgeScale);
            _iconBadge.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(200)) { BeginTime = TimeSpan.FromMilliseconds(40) });

            ScaleTransform dotSt = (ScaleTransform)_centerDot.RenderTransform;
            DoubleAnimation dotScale = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(280))
            {
                BeginTime = TimeSpan.FromMilliseconds(100),
                EasingFunction = new BackEase { Amplitude = 0.55, EasingMode = EasingMode.EaseOut }
            };
            dotSt.BeginAnimation(ScaleTransform.ScaleXProperty, dotScale);
            dotSt.BeginAnimation(ScaleTransform.ScaleYProperty, dotScale);
            _centerDot.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(170)) { BeginTime = TimeSpan.FromMilliseconds(100) });

            // Stage 2: Outer slate ring optic rotation lock + ripple pulse
            TransformGroup ringTg = (TransformGroup)_outerRing.RenderTransform;
            ScaleTransform ringSt = (ScaleTransform)ringTg.Children[0];
            RotateTransform ringRot = (RotateTransform)ringTg.Children[1];
            DoubleAnimation ringScale = new DoubleAnimation(0.32, 1.0, TimeSpan.FromMilliseconds(380))
            {
                BeginTime = TimeSpan.FromMilliseconds(110),
                EasingFunction = quartOut
            };
            ringSt.BeginAnimation(ScaleTransform.ScaleXProperty, ringScale);
            ringSt.BeginAnimation(ScaleTransform.ScaleYProperty, ringScale);
            ringRot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-48, 0, TimeSpan.FromMilliseconds(400))
            {
                BeginTime = TimeSpan.FromMilliseconds(110),
                EasingFunction = quartOut
            });
            _outerRing.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(110) });

            ScaleTransform pulseSt = (ScaleTransform)_pulseRing.RenderTransform;
            DoubleAnimation pulseScale = new DoubleAnimation(0.72, 1.38, TimeSpan.FromMilliseconds(540))
            {
                BeginTime = TimeSpan.FromMilliseconds(240),
                EasingFunction = quartOut
            };
            pulseSt.BeginAnimation(ScaleTransform.ScaleXProperty, pulseScale);
            pulseSt.BeginAnimation(ScaleTransform.ScaleYProperty, pulseScale);
            DoubleAnimationUsingKeyFrames pulseOp = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(240) };
            pulseOp.KeyFrames.Add(new EasingDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90)), cubicOut));
            pulseOp.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(540)), quartOut));
            _pulseRing.BeginAnimation(UIElement.OpacityProperty, pulseOp);

            // Stage 3: 4 Reticle blades stagger outward cleanly
            TimeSpan hDelay = TimeSpan.FromMilliseconds(210);
            TimeSpan vDelay = TimeSpan.FromMilliseconds(245);
            TimeSpan tickDur = TimeSpan.FromMilliseconds(310);

            _lineLeft.BeginAnimation(Line.X1Property, new DoubleAnimation(cx - gap, cx - len, tickDur) { BeginTime = hDelay, EasingFunction = quartOut });
            _lineLeft.BeginAnimation(Line.X2Property, new DoubleAnimation(cx, cx - gap, tickDur) { BeginTime = hDelay, EasingFunction = quartOut });
            _lineLeft.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180)) { BeginTime = hDelay });

            _lineRight.BeginAnimation(Line.X1Property, new DoubleAnimation(cx + gap, cx + len, tickDur) { BeginTime = hDelay, EasingFunction = quartOut });
            _lineRight.BeginAnimation(Line.X2Property, new DoubleAnimation(cx, cx + gap, tickDur) { BeginTime = hDelay, EasingFunction = quartOut });
            _lineRight.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180)) { BeginTime = hDelay });

            _lineTop.BeginAnimation(Line.Y1Property, new DoubleAnimation(cy - gap, cy - len, tickDur) { BeginTime = vDelay, EasingFunction = quartOut });
            _lineTop.BeginAnimation(Line.Y2Property, new DoubleAnimation(cy, cy - gap, tickDur) { BeginTime = vDelay, EasingFunction = quartOut });
            _lineTop.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180)) { BeginTime = vDelay });

            _lineBottom.BeginAnimation(Line.Y1Property, new DoubleAnimation(cy + gap, cy + len, tickDur) { BeginTime = vDelay, EasingFunction = quartOut });
            _lineBottom.BeginAnimation(Line.Y2Property, new DoubleAnimation(cy, cy + gap, tickDur) { BeginTime = vDelay, EasingFunction = quartOut });
            _lineBottom.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180)) { BeginTime = vDelay });

            // Stage 4: Title & Author staggered glide up
            TranslateTransform titleTt = (TranslateTransform)_txtTitle.RenderTransform;
            titleTt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(300)) { BeginTime = TimeSpan.FromMilliseconds(340), EasingFunction = cubicOut });
            _txtTitle.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(340) });

            TranslateTransform subTt = (TranslateTransform)_txtSub.RenderTransform;
            subTt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(260)) { BeginTime = TimeSpan.FromMilliseconds(430), EasingFunction = cubicOut });
            _txtSub.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(240)) { BeginTime = TimeSpan.FromMilliseconds(430) });

            // Stage 5: Centered accent scan bar expansion
            ScaleTransform scanSt = (ScaleTransform)_scanBar.RenderTransform;
            scanSt.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(440)) { BeginTime = TimeSpan.FromMilliseconds(320), EasingFunction = quartOut });

            // Stage 6: Coordinated dissolve out into MainWindow
            TimeSpan exitBegin = TimeSpan.FromMilliseconds(1020);
            TimeSpan exitDur = TimeSpan.FromMilliseconds(220);
            CubicEase cubicIn = new CubicEase { EasingMode = EasingMode.EaseIn };

            DoubleAnimation exitScale = new DoubleAnimation(1.0, 1.025, exitDur) { BeginTime = exitBegin, EasingFunction = cubicIn };
            cardScale.BeginAnimation(ScaleTransform.ScaleXProperty, exitScale);
            cardScale.BeginAnimation(ScaleTransform.ScaleYProperty, exitScale);
            cardSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -8, exitDur) { BeginTime = exitBegin, EasingFunction = cubicIn });

            DoubleAnimation exitFade = new DoubleAnimation(1.0, 0.0, exitDur) { BeginTime = exitBegin, EasingFunction = cubicIn };
            exitFade.Completed += (s, e) => FinishAndClose();
            _card.BeginAnimation(UIElement.OpacityProperty, exitFade);
        }

        private void SkipAnimation()
        {
            if (_isClosing) return;
            FinishAndClose();
        }

        private void FinishAndClose()
        {
            if (_isClosing) return;
            _isClosing = true;

            Close();

            if (OnAnimationCompleted != null)
            {
                OnAnimationCompleted();
            }
        }
    }
}
