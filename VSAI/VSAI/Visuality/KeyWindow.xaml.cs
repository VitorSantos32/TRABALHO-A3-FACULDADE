using Other;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Visuality
{

    public partial class KeyWindow : Window
    {
        private bool _busy;
        private string _fullHwid = string.Empty;
        private bool _suppressTextChange;

        public KeyWindow()
        {
            InitializeComponent();
            Loaded += KeyWindow_Loaded;
        }

        private async void KeyWindow_Loaded(object sender, RoutedEventArgs e)
        {
            CreateAmbientEffects();
            PlayEntranceAnimation();

            try
            {
                _fullHwid = HardwareId.Get();
                HwidText.Text = "HWID: " + Truncate(_fullHwid, 16);
            }
            catch { }

            KeyInput.TextChanged += KeyInput_TextChanged;

            string? saved = LicenseManager.LoadSavedKey();
            if (!string.IsNullOrWhiteSpace(saved))
            {
                KeyInput.Text = saved;
                await ValidateAsync(saved, isAuto: true);
            }
            else
            {
                KeyInput.Focus();
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void CopyHwidButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(_fullHwid))
                {
                    Clipboard.SetText(_fullHwid);
                    CopyHwidButton.Content = "copiado!";
                    var revert = new DispatcherTimerLite(TimeSpan.FromSeconds(2), () => CopyHwidButton.Content = "copiar");
                    revert.Start();
                }
            }
            catch { }
        }

        private void KeyInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressTextChange)
                return;

            string upper = KeyInput.Text.ToUpperInvariant();
            if (upper != KeyInput.Text)
            {
                int caret = KeyInput.CaretIndex;
                _suppressTextChange = true;
                KeyInput.Text = upper;
                KeyInput.CaretIndex = caret;
                _suppressTextChange = false;
            }
        }

        private async void KeyInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !_busy)
            {
                e.Handled = true;
                await ValidateAsync(KeyInput.Text, isAuto: false);
            }
        }

        private async void ActivateButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_busy)
                await ValidateAsync(KeyInput.Text, isAuto: false);
        }

        private async Task ValidateAsync(string key, bool isAuto)
        {
            key = (key ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                SetStatus("Digite uma chave.", false);
                return;
            }

            SetBusy(true);
            SetStatus(isAuto ? "Verificando licença salva..." : "Verificando...", null);

            try
            {
                LicenseManager.VerifyResult result = await LicenseManager.VerifyAsync(key);

                if (!result.Success && result.NetworkError)
                {
                    LicenseManager.VerifyResult? grace = LicenseManager.TryOfflineGrace(key);
                    if (grace != null)
                        result = grace;
                }

                if (result.Success)
                {
                    LicenseManager.SaveValidated(key, result.DaysLeft);
                    LicenseGuard.Arm(key);
                    string msg = result.DaysLeft > 0 && result.DaysLeft < 99999
                        ? $"{result.Message} ({result.DaysLeft} dias restantes)"
                        : result.Message;
                    SetStatus(msg, true);
                    await PlayExitAndClose();
                    return;
                }

                if (isAuto && !result.NetworkError)
                    LicenseManager.ClearSavedKey();

                SetStatus(result.Message, false);
            }
            catch
            {
                SetStatus("Falha na conexão ao validar a licença.", false);
            }
            finally
            {
                SetBusy(false);
            }

            KeyInput.Focus();
            KeyInput.SelectAll();
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            ActivateButton.IsEnabled = !busy;
            KeyInput.IsEnabled = !busy;

            if (busy)
            {
                SpinnerRing.Visibility = Visibility.Visible;
                SpinnerRotation.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever });
            }
            else
            {
                SpinnerRotation.BeginAnimation(RotateTransform.AngleProperty, null);
                SpinnerRing.Visibility = Visibility.Collapsed;
            }
        }

        private void SetStatus(string text, bool? success)
        {
            StatusText.Text = text;
            Color color = success switch
            {
                true => Color.FromRgb(90, 230, 150),
                false => Color.FromRgb(255, 110, 110),
                _ => Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)
            };
            StatusText.Foreground = new SolidColorBrush(color);
        }

        private static string Truncate(string value, int length) =>
            value.Length <= length ? value : value.Substring(0, length);

        private void PlayEntranceAnimation()
        {
            try
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                var dur = TimeSpan.FromMilliseconds(320);

                MainBorder.Opacity = 0;
                RootScale.ScaleX = 0.92;
                RootScale.ScaleY = 0.92;

                MainBorder.BeginAnimation(OpacityProperty,
                    new DoubleAnimation(0, 1, dur) { EasingFunction = ease });
                RootScale.BeginAnimation(ScaleTransform.ScaleXProperty,
                    new DoubleAnimation(0.92, 1, dur) { EasingFunction = ease });
                RootScale.BeginAnimation(ScaleTransform.ScaleYProperty,
                    new DoubleAnimation(0.92, 1, dur) { EasingFunction = ease });
            }
            catch { }
        }

        private async Task PlayExitAndClose()
        {
            try
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
                var dur = TimeSpan.FromMilliseconds(260);
                MainBorder.BeginAnimation(OpacityProperty,
                    new DoubleAnimation(1, 0, dur) { EasingFunction = ease });
                await Task.Delay(280);
            }
            catch { }
            DialogResult = true;
        }

        private void CreateAmbientEffects()
        {
            try
            {
                var rng = new Random();
                double w = Width;
                double h = Height;

                for (int i = 0; i < 6; i++)
                {
                    double size = rng.Next(70, 150);
                    var orb = new Ellipse
                    {
                        Width = size,
                        Height = size,
                        IsHitTestVisible = false,
                        Fill = new RadialGradientBrush(Color.FromArgb(40, 239, 68, 68), Color.FromArgb(0, 239, 68, 68)),
                        Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 35 }
                    };

                    Canvas.SetLeft(orb, rng.NextDouble() * Math.Max(1, w - size));
                    Canvas.SetTop(orb, rng.NextDouble() * Math.Max(1, h - size));

                    var transform = new TranslateTransform();
                    orb.RenderTransform = transform;
                    AmbientCanvas.Children.Add(orb);

                    var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
                    double dx = rng.Next(20, 60) * (rng.Next(2) == 0 ? 1 : -1);
                    double dy = rng.Next(20, 60) * (rng.Next(2) == 0 ? 1 : -1);

                    transform.BeginAnimation(TranslateTransform.XProperty,
                        new DoubleAnimation(0, dx, TimeSpan.FromSeconds(rng.Next(8, 15))) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true, EasingFunction = ease });
                    transform.BeginAnimation(TranslateTransform.YProperty,
                        new DoubleAnimation(0, dy, TimeSpan.FromSeconds(rng.Next(9, 16))) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true, EasingFunction = ease });
                    orb.BeginAnimation(OpacityProperty,
                        new DoubleAnimation(0.25, 0.75, TimeSpan.FromSeconds(rng.Next(4, 8))) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true, EasingFunction = ease });
                }
            }
            catch
            {
            }
        }
    }

    internal sealed class DispatcherTimerLite
    {
        private readonly System.Windows.Threading.DispatcherTimer _timer;

        public DispatcherTimerLite(TimeSpan delay, Action action)
        {
            _timer = new System.Windows.Threading.DispatcherTimer { Interval = delay };
            _timer.Tick += (_, _) =>
            {
                _timer.Stop();
                action();
            };
        }

        public void Start() => _timer.Start();
    }
}
