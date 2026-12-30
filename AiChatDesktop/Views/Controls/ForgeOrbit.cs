using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Световые линии стартового экрана. Геометрия создаётся один раз для каждого слоя.
	/// </summary>
	public sealed class ForgeOrbit : FrameworkElement
	{
		#region Data
		#region Fields
		private readonly DrawingVisual _front = new();

		private readonly DrawingVisual _back = new();

		private Window? _window;
		#endregion
		#endregion

		#region Properties
		/// <inheritdoc />
		protected override int VisualChildrenCount => 2;
		#endregion

		#region .ctor
		/// <summary>
		/// Готовит две проекции витков с разной фазой.
		/// </summary>
		public ForgeOrbit()
		{
			IsHitTestVisible = false;
			Width = 200;
			Height = 200;

			AddVisualChild(_back);
			AddVisualChild(_front);
			DrawBand(_back, 1.65, 0.57);
			DrawBand(_front, 0, 1);

			Loaded += OnLoaded;
			Unloaded += OnUnloaded;
			IsVisibleChanged += (_, _) => UpdateAnimation();
		}
		#endregion

		#region Overrided
		/// <inheritdoc />
		protected override Visual GetVisualChild(int index) => index switch
		{
			0 => _back,
			1 => _front,
			_ => throw new ArgumentOutOfRangeException(nameof(index))
		};
		#endregion

		#region Private
		private void OnLoaded(
			object sender,
			RoutedEventArgs args
		)
		{
			SystemParameters.StaticPropertyChanged += OnSystemSettingChanged;
			_window = Window.GetWindow(this);

			if (_window != null)
			{
				_window.Activated += OnWindowChanged;
				_window.Deactivated += OnWindowChanged;
				_window.StateChanged += OnWindowChanged;
			}

			UpdateAnimation();
		}

		private void OnUnloaded(
			object sender,
			RoutedEventArgs args
		)
		{
			SystemParameters.StaticPropertyChanged -= OnSystemSettingChanged;

			if (_window != null)
			{
				_window.Activated -= OnWindowChanged;
				_window.Deactivated -= OnWindowChanged;
				_window.StateChanged -= OnWindowChanged;
				_window = null;
			}

			UpdateAnimation();
		}

		private void OnWindowChanged(
			object? sender,
			EventArgs args
		) => UpdateAnimation();

		private void OnSystemSettingChanged(
			object? sender,
			PropertyChangedEventArgs args
		)
		{
			if (args.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
			{
				UpdateAnimation();
			}
		}

		private void UpdateAnimation()
		{
			var play = IsVisible && _window is { IsActive: true, WindowState: not WindowState.Minimized }
				&& SystemParameters.ClientAreaAnimation;

			Rotate(_front, play, 34, 1);
			Rotate(_back, play, 46, -1);
		}

		private static void Rotate(
			DrawingVisual layer,
			bool play,
			int seconds,
			int direction
		)
		{
			var rotation = (RotateTransform)layer.Transform;
			var angle = rotation.Angle % 360;

			rotation.BeginAnimation(RotateTransform.AngleProperty, null);
			rotation.Angle = angle;

			if (play)
			{
				var animation = new DoubleAnimation(angle, angle + 360 * direction, TimeSpan.FromSeconds(seconds))
				{
					RepeatBehavior = RepeatBehavior.Forever
				};

				Timeline.SetDesiredFrameRate(animation, 30);
				rotation.BeginAnimation(RotateTransform.AngleProperty, animation);
			}
		}

		/// <summary>
		/// Проецирует замкнутые линии волнистого тора на плоскость экрана.
		/// </summary>
		private static void DrawBand(
			DrawingVisual layer,
			double phase,
			double opacity
		)
		{
			layer.Transform = new RotateTransform(0, 100, 100);
			layer.CacheMode = new BitmapCache(1.6);
			layer.Opacity = opacity;

			var ink = new LinearGradientBrush
			{
				StartPoint = new Point(0.14, 0),
				EndPoint = new Point(0.82, 1)
			};

			ink.GradientStops.Add(new GradientStop(Color.FromRgb(255, 222, 164), 0));
			ink.GradientStops.Add(new GradientStop(Color.FromRgb(255, 134, 60), 0.32));
			ink.GradientStops.Add(new GradientStop(Color.FromRgb(247, 86, 62), 0.58));
			ink.GradientStops.Add(new GradientStop(Color.FromRgb(176, 113, 243), 0.88));
			ink.GradientStops.Add(new GradientStop(Color.FromRgb(246, 191, 255), 1));
			ink.Freeze();

			using (var drawing = layer.RenderOpen())
			{
				for (var i = 0; i < 42; i++)
				{
					var v = Math.Tau * i / 42;
					var path = new StreamGeometry();

					using (var geometry = path.Open())
					{
						for (var j = 0; j < 160; j++)
						{
							var u = Math.Tau * j / 160;
							var twist = 2 * u + v + phase;
							var r = 59 + 13 * Math.Cos(twist) + 10 * Math.Sin(3 * u + phase);
							var z = 18 * Math.Sin(twist) + 16 * Math.Cos(3 * u + phase);
							var scale = 275 / (275 - z);
							var point = new Point(
								100 + scale * r * Math.Cos(u),
								100 + scale * (0.9 * r * Math.Sin(u) - 0.43 * z));

							if (j == 0)
							{
								geometry.BeginFigure(point, false, true);
							}
							else
							{
								geometry.LineTo(point, true, true);
							}
						}
					}

					path.Freeze();
					drawing.PushOpacity(0.46 + 0.22 * Math.Sin(v));
					drawing.DrawGeometry(null, new Pen(ink, 0.92), path);
					drawing.Pop();
				}
			}
		}
		#endregion
	}
}
