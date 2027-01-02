using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Grabacr07.KanColleViewer.Models
{
    /// <summary>
    /// アプリケーション テーマを管理します。
    /// Phase 4: MetroRadiance.UI.ThemeService の代替実装です。
    /// </summary>
    public class AppThemeService
    {
        public static AppThemeService Current { get; } = new AppThemeService();

        private static readonly Uri _baseUri = new Uri("pack://application:,,,/KanColleViewer;component/Styles/Themes/");

        // アクセントカラーごとのリソースキーと色の対応
        private static readonly Dictionary<AppAccent, (Color accent, Color highlight, Color active)> _accentColors
            = new Dictionary<AppAccent, (Color, Color, Color)>
            {
                [AppAccent.Purple] = (Color.FromRgb(0x68, 0x21, 0x7A), Color.FromRgb(0x8C, 0x46, 0xA0), Color.FromRgb(0x5A, 0x14, 0x64)),
                [AppAccent.Blue]   = (Color.FromRgb(0x00, 0x7A, 0xCC), Color.FromRgb(0x28, 0xA0, 0xF0), Color.FromRgb(0x00, 0x5A, 0xAA)),
                [AppAccent.Orange] = (Color.FromRgb(0xCA, 0x51, 0x00), Color.FromRgb(0xF0, 0x78, 0x28), Color.FromRgb(0xB4, 0x3C, 0x00)),
            };

        private Application? _app;
        private AppAccent _currentAccent = AppAccent.Purple;
        private AppTheme? _currentTheme;
        private bool _isAccentBlinking;
        private SolidColorBrush? _heavilyDamagedAlertBrush;
        private Color _blinkColor;
        private TimeSpan _blinkFadeDuration;

        private AppThemeService() { }

        /// <summary>
        /// テーマサービスを初期化します。
        /// </summary>
        public void Register(Application app, AppAccent accent = AppAccent.Purple, AppTheme theme = AppTheme.Dark)
        {
            this._app = app ?? throw new ArgumentNullException(nameof(app));
            this._currentAccent = accent;
            this._currentTheme = null;
            this.ChangeTheme(theme);
        }

        /// <summary>
        /// アプリケーションの表示テーマを変更します。
        /// </summary>
        public void ChangeTheme(AppTheme theme)
        {
            var app = this._app;
            if (app == null || this._currentTheme == theme) return;

            var fileName = theme switch
            {
                AppTheme.Dark => "Dark.xaml",
                AppTheme.Light => "Light.xaml",
                AppTheme.Gray => "Gray.xaml",
                _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "未対応のテーマです。"),
            };
            var dictionary = new ResourceDictionary { Source = new Uri(_baseUri, $"Accents/{fileName}") };

            app.Dispatcher.Invoke(() =>
            {
                var dictionaries = app.Resources.MergedDictionaries;
                var existing = dictionaries.FirstOrDefault(x =>
                    x.Source != null &&
                    (x.Source.OriginalString.EndsWith("/Accents/Dark.xaml", StringComparison.OrdinalIgnoreCase) ||
                     x.Source.OriginalString.EndsWith("/Accents/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                     x.Source.OriginalString.EndsWith("/Accents/Gray.xaml", StringComparison.OrdinalIgnoreCase)));

                if (existing == null)
                    dictionaries.Insert(0, dictionary);
                else
                    dictionaries[dictionaries.IndexOf(existing)] = dictionary;

                if (this._heavilyDamagedAlertBrush != null)
                {
                    var baseColor = (Color)dictionary["ThemeColorKey"];
                    AnimateBlinkBrush(this._heavilyDamagedAlertBrush, baseColor, this._blinkColor, this._blinkFadeDuration);
                    if (this._isAccentBlinking)
                    {
                        AnimateBlinkBrush((SolidColorBrush)app.Resources["AccentHighlightBrushKey"], baseColor, LightenColor(this._blinkColor, 0.2f), this._blinkFadeDuration);
                        AnimateBlinkBrush((SolidColorBrush)app.Resources["AccentActiveBrushKey"], baseColor, LightenColor(this._blinkColor, -0.1f), this._blinkFadeDuration);
                    }
                }
            });

            this._currentTheme = theme;
        }

        /// <summary>
        /// アクセントカラーを変更します。アプリケーションの ResourceDictionary を直接書き換えます。
        /// </summary>
        public void ChangeAccent(AppAccent accent)
        {
            if (this._app == null) return;
            if (this._currentAccent == accent) return;

            this._currentAccent = accent;
            this.ApplyAccent(accent);
        }

        /// <summary>
        /// 任意の Color でアクセントを変更します。
        /// </summary>
        public void ChangeAccent(Color color)
        {
            this.ApplyCustomAccent(color, LightenColor(color, 0.2f), LightenColor(color, -0.1f));
        }

        internal void StartHeavilyDamagedAlert(Color color, TimeSpan fadeDuration)
        {
            var app = this._app;
            if (app == null || this._heavilyDamagedAlertBrush != null) return;

            app.Dispatcher.Invoke(() =>
            {
                var baseColor = (Color)app.FindResource("ThemeColorKey");
                this._heavilyDamagedAlertBrush = CreateBlinkBrush(color, baseColor, color, fadeDuration);
                this._blinkColor = color;
                this._blinkFadeDuration = fadeDuration;
                app.Resources["HeavilyDamagedAlertBrushKey"] = this._heavilyDamagedAlertBrush;
            });
        }

        internal void StopHeavilyDamagedAlert()
        {
            var app = this._app;
            if (app == null || this._heavilyDamagedAlertBrush == null) return;

            app.Dispatcher.Invoke(() =>
            {
                this._heavilyDamagedAlertBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                this._heavilyDamagedAlertBrush = null;
            });
        }

        /// <summary>
        /// 共通の大破警告ブラシに合わせてアクセントの点滅を開始します。
        /// </summary>
        internal void StartAccentBlink(Color color, AppAccent accent, TimeSpan fadeDuration)
        {
            var app = this._app;
            if (app == null || this._isAccentBlinking) return;

            var target = _accentColors[accent];

            app.Dispatcher.Invoke(() =>
            {
                var baseColor = (Color)app.FindResource("ThemeColorKey");
                var alertBrush = this._heavilyDamagedAlertBrush ?? throw new InvalidOperationException("大破警告の点滅が開始されていません。");
                this.ChangeAccent(color);

                app.Resources["AccentBrushKey"] = alertBrush;
                app.Resources["AccentHighlightBrushKey"] = CreateBlinkBrush(target.highlight, baseColor, LightenColor(color, 0.2f), fadeDuration);
                app.Resources["AccentActiveBrushKey"] = CreateBlinkBrush(target.active, baseColor, LightenColor(color, -0.1f), fadeDuration);
                this._isAccentBlinking = true;
            });
        }

        private static SolidColorBrush CreateBlinkBrush(Color original, Color from, Color to, TimeSpan fadeDuration)
        {
            var brush = new SolidColorBrush(original);
            // リソースへ登録する前にアニメーションを開始すると、ブラシは凍結されません。
            AnimateBlinkBrush(brush, from, to, fadeDuration);
            return brush;
        }

        private static void AnimateBlinkBrush(SolidColorBrush brush, Color from, Color to, TimeSpan fadeDuration)
        {
            var animation = new ColorAnimation(from, to, new Duration(fadeDuration))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
            };
            Timeline.SetDesiredFrameRate(animation, 30);
            brush.BeginAnimation(SolidColorBrush.ColorProperty, animation);
        }

        private void ApplyCustomAccent(Color color, Color highlight, Color active)
        {
            var app = this._app;
            if (app == null) return;

            // 定義済みアクセントへ戻す際に「変更なし」と誤判定しないよう、現在値を Custom にします。
            this._currentAccent = AppAccent.Custom;
            this._isAccentBlinking = false;

            app.Dispatcher.Invoke(() =>
            {
                SetBrushResource(app.Resources, "AccentColorKey",          color);
                SetBrushResource(app.Resources, "AccentBrushKey",          color);
                SetBrushResource(app.Resources, "AccentHighlightColorKey",  highlight);
                SetBrushResource(app.Resources, "AccentHighlightBrushKey",  highlight);
                SetBrushResource(app.Resources, "AccentActiveColorKey",     active);
                SetBrushResource(app.Resources, "AccentActiveBrushKey",     active);
            });
        }

        private void ApplyAccent(AppAccent accent)
        {
            if (!_accentColors.TryGetValue(accent, out var colors)) return;
            var app = this._app;
            if (app == null) return;

            this._isAccentBlinking = false;

            app.Dispatcher.Invoke(() =>
            {
                SetBrushResource(app.Resources, "AccentColorKey",          colors.accent);
                SetBrushResource(app.Resources, "AccentBrushKey",          colors.accent);
                SetBrushResource(app.Resources, "AccentHighlightColorKey",  colors.highlight);
                SetBrushResource(app.Resources, "AccentHighlightBrushKey",  colors.highlight);
                SetBrushResource(app.Resources, "AccentActiveColorKey",     colors.active);
                SetBrushResource(app.Resources, "AccentActiveBrushKey",     colors.active);
            });
        }

        private void SetBrushResource(ResourceDictionary rd, string key, Color color)
        {
            // MergedDictionaries を再帰的に検索して上書き
            this.SetBrushResourceCore(rd, key, color);
        }

        private void SetBrushResourceCore(ResourceDictionary rd, string key, Color color)
        {
            if (rd.Contains(key))
            {
                if (rd[key] is SolidColorBrush brush)
                {
                    // フリーズ済みブラシと点滅中のブラシは新しいインスタンスで置き換える
                    if (brush.IsFrozen || brush.HasAnimatedProperties)
                    {
                        if (!brush.IsFrozen && !ReferenceEquals(brush, this._heavilyDamagedAlertBrush))
                            brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                        rd[key] = new SolidColorBrush(color);
                    }
                    else
                    {
                        brush.Color = color;
                    }
                }
                else if (rd[key] is Color)
                {
                    rd[key] = color;
                }
            }

            foreach (var merged in rd.MergedDictionaries)
            {
                SetBrushResourceCore(merged, key, color);
            }
        }

        private static Color LightenColor(Color color, float amount)
        {
            float r = Math.Max(0, Math.Min(1, color.ScR + amount));
            float g = Math.Max(0, Math.Min(1, color.ScG + amount));
            float b = Math.Max(0, Math.Min(1, color.ScB + amount));
            return Color.FromScRgb(1f, r, g, b);
        }
    }

    /// <summary>
    /// アプリケーションのアクセントカラーを表します。
    /// Phase 4: MetroRadiance.UI.Accent の代替です。
    /// </summary>
    public enum AppAccent
    {
        Purple,
        Blue,
        Orange,
        /// <summary>任意の Color を使う場合は AppThemeService.ChangeAccent(Color) を使用します。</summary>
        Custom,
    }

    /// <summary>
    /// アプリケーションの表示テーマを表します。
    /// </summary>
    public enum AppTheme
    {
        Dark,
        Light,
        Gray,
    }
}
