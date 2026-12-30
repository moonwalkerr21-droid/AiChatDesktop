using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AiChatDesktop.Themes
{
	/// <summary>
	/// Переходы элементов интерфейса с учётом системных настроек анимации.
	/// </summary>
	public static class Motion
	{
		#region Data
		#region Fields
		/// <summary>
		/// Определяет свойство анимации кнопок.
		/// </summary>
		public static readonly DependencyProperty InteractiveProperty =
			DependencyProperty.RegisterAttached(
				"Interactive",
				typeof(bool),
				typeof(Motion),
				new PropertyMetadata(false, OnInteractiveChanged));

		/// <summary>
		/// Определяет свойство анимации появления.
		/// </summary>
		public static readonly DependencyProperty RevealProperty =
			DependencyProperty.RegisterAttached(
				"Reveal",
				typeof(bool),
				typeof(Motion),
				new PropertyMetadata(false, OnRevealChanged));

		/// <summary>
		/// Определяет свойство очерёдности пульсации индикатора.
		/// </summary>
		public static readonly DependencyProperty BeatProperty =
			DependencyProperty.RegisterAttached(
				"Beat",
				typeof(int),
				typeof(Motion),
				new PropertyMetadata(-1, OnBeatChanged));
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Задаёт признак анимации кнопки.
		/// </summary>
		/// <param name="target">Элемент интерфейса.</param>
		/// <param name="value">Исходное значение.</param>
		public static void SetInteractive(
			DependencyObject target,
			bool value
		) =>
			target.SetValue(InteractiveProperty, value);

		/// <summary>
		/// Возвращает признак анимации кнопки.
		/// </summary>
		/// <param name="target">Элемент интерфейса.</param>
		/// <returns>Текущее значение свойства.</returns>
		public static bool GetInteractive(DependencyObject target) =>
		(bool)target.GetValue(InteractiveProperty);

		/// <summary>
		/// Задаёт признак анимации появления.
		/// </summary>
		/// <param name="target">Элемент интерфейса.</param>
		/// <param name="value">Исходное значение.</param>
		public static void SetReveal(
			DependencyObject target,
			bool value
		) =>
			target.SetValue(RevealProperty, value);

		/// <summary>
		/// Возвращает признак анимации появления.
		/// </summary>
		/// <param name="target">Элемент интерфейса.</param>
		/// <returns>Текущее значение свойства.</returns>
		public static bool GetReveal(DependencyObject target) =>
		(bool)target.GetValue(RevealProperty);

		/// <summary>
		/// Задаёт порядковый номер точки индикатора.
		/// </summary>
		/// <param name="target">Элемент интерфейса.</param>
		/// <param name="value">Исходное значение.</param>
		public static void SetBeat(
			DependencyObject target,
			int value
		) =>
			target.SetValue(BeatProperty, value);

		/// <summary>
		/// Возвращает порядковый номер точки индикатора.
		/// </summary>
		/// <param name="target">Элемент интерфейса.</param>
		/// <returns>Текущее значение свойства.</returns>
		public static int GetBeat(DependencyObject target) =>
		(int)target.GetValue(BeatProperty);

		/// <summary>
		/// Смещает элемент от начальной позиции к его месту без пересчёта разметки.
		/// </summary>
		/// <param name="element">Анимируемый элемент.</param>
		/// <param name="x">Горизонтальное смещение.</param>
		/// <param name="y">Вертикальное смещение.</param>
		public static void Enter(
			FrameworkElement element,
			double x = 0,
			double y = 9
		)
		{
			if (!SystemParameters.ClientAreaAnimation || !element.IsVisible)
			{
				return;
			}

			var move = new TranslateTransform();
			element.RenderTransform = move;

			if (x != 0)
			{
				move.BeginAnimation(TranslateTransform.XProperty, Transition(0, 245, x));
			}

			if (y != 0)
			{
				move.BeginAnimation(TranslateTransform.YProperty, Transition(0, 245, y));
			}

			element.BeginAnimation(UIElement.OpacityProperty, Transition(1, 200, 0));
		}

		/// <summary>
		/// Создаёт короткий переход с плавным замедлением.
		/// </summary>
		/// <param name="to">Конечное значение.</param>
		/// <param name="milliseconds">Продолжительность в миллисекундах.</param>
		/// <param name="from">Начальное значение.</param>
		public static DoubleAnimation Transition(
			double to,
			int milliseconds,
			double? from = null
		)
		{
			return new DoubleAnimation
			{
				From = from,
				To = to,
				Duration = TimeSpan.FromMilliseconds(milliseconds),
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				},
				FillBehavior = FillBehavior.Stop
			};
		}
		#endregion

		#region Private
		private static void OnInteractiveChanged(
			DependencyObject target,
			DependencyPropertyChangedEventArgs args
		)
		{
			if (target is not ButtonBase button)
			{
				return;
			}

			button.MouseEnter -= OnHover;
			button.MouseLeave -= OnHover;
			button.PreviewMouseLeftButtonDown -= OnPress;
			button.PreviewMouseLeftButtonUp -= OnHover;
			button.LostMouseCapture -= OnHover;

			if ((bool)args.NewValue)
			{
				button.RenderTransformOrigin = new Point(0.5, 0.5);
				button.RenderTransform = new ScaleTransform();
				button.MouseEnter += OnHover;
				button.MouseLeave += OnHover;
				button.PreviewMouseLeftButtonDown += OnPress;
				button.PreviewMouseLeftButtonUp += OnHover;
				button.LostMouseCapture += OnHover;
			}
		}

		private static void OnHover(
			object sender,
			RoutedEventArgs args
		)
		{
			var button = (ButtonBase)sender;
			Scale(button, button.IsMouseOver ? 1.018 : 1, 155);
		}

		private static void OnPress(
			object sender,
			RoutedEventArgs args
		)
		{
			Scale((ButtonBase)sender, 0.958, 80);
		}

		private static void Scale(
			ButtonBase button,
			double value,
			int duration
		)
		{
			if (button.RenderTransform is not ScaleTransform scale || scale.IsFrozen)
			{
				return;
			}

			var from = scale.ScaleX;
			scale.ScaleX = scale.ScaleY = SystemParameters.ClientAreaAnimation ? value : 1;

			if (SystemParameters.ClientAreaAnimation)
			{
				var transition = Transition(value, duration, from);
				scale.BeginAnimation(ScaleTransform.ScaleXProperty, transition);
				scale.BeginAnimation(ScaleTransform.ScaleYProperty, transition);
			}
		}

		private static void OnRevealChanged(
			DependencyObject target,
			DependencyPropertyChangedEventArgs args
		)
		{
			if (target is FrameworkElement element)
			{
				element.IsVisibleChanged -= RevealElement;

				if ((bool)args.NewValue)
				{
					element.IsVisibleChanged += RevealElement;
					Enter(element);
				}
			}
		}

		private static void RevealElement(
			object sender,
			DependencyPropertyChangedEventArgs args
		)
		{
			if ((bool)args.NewValue)
			{
				Enter((FrameworkElement)sender);
			}
		}

		private static void OnBeatChanged(
			DependencyObject target,
			DependencyPropertyChangedEventArgs args
		)
		{
			if (target is FrameworkElement element)
			{
				element.IsVisibleChanged -= UpdateBeat;
				element.IsVisibleChanged += UpdateBeat;
				UpdateBeat(element, args);
			}
		}

		private static void UpdateBeat(
			object sender,
			DependencyPropertyChangedEventArgs args
		)
		{
			var element = (FrameworkElement)sender;
			var index = GetBeat(element);
			element.BeginAnimation(UIElement.OpacityProperty, null);

			if (!element.IsVisible || index < 0 || !SystemParameters.ClientAreaAnimation)
			{
				return;
			}

			var animation = new DoubleAnimation(0.28, 1, TimeSpan.FromMilliseconds(490))
			{
				AutoReverse = true,
				BeginTime = TimeSpan.FromMilliseconds(135 * index),
				RepeatBehavior = RepeatBehavior.Forever,
				EasingFunction = new SineEase
				{
					EasingMode = EasingMode.EaseInOut
				}
			};

			Timeline.SetDesiredFrameRate(animation, 24);
			element.BeginAnimation(UIElement.OpacityProperty, animation);
		}
		#endregion
	}
}
