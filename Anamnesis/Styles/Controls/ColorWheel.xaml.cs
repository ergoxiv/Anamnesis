// © Anamnesis.
// Licensed under the MIT license.

namespace Anamnesis.Styles.Controls;

using Anamnesis.Core.Extensions;
using Anamnesis.Utils;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XivToolsWpf.DependencyProperties;

/// <summary>
/// Interaction logic for ColorWheel.xaml.
/// </summary>
public partial class ColorWheel : UserControl, INotifyPropertyChanged
{
	/// <summary>The dependency property for <see cref="Value"/>.</summary>
	public static readonly IBind<ColorUtils.RgbColor> ValueDp = Binder.Register<ColorUtils.RgbColor, ColorWheel>(nameof(Value), OnValueChanged, defaultValue: new ColorUtils.RgbColor(1, 0, 0));

	/// <summary>
	/// Angle offset in degrees that rotates the hue spectrum.
	/// </summary>
	/// <remarks>
	/// An offset of 90 degrees places red at 12 o'clock.
	/// </remarks>
	private const double HUE_ANGLE_OFFSET_DEG = 90.0;

	/// <summary>
	/// Resolution (width/height in pixels) of the generated hue wheel texture.
	/// </summary>
	private const int WHEEL_TEXTURE_SIZE = 512;

	/// <summary>
	/// Squared distance threshold around the wheel center to avoid undefined angles.
	/// </summary>
	private const double CENTER_DEADZONE_SQ = 1e-9;

	/// <summary>
	/// Tolerance for comparing scaled floating-point channel values against internal [0, 1] values.
	/// </summary>
	private const double CHANNEL_TOLERANCE = 1e-12;

	private ColorUtils.HsvColor hsvColor = new(0, 1, 1);
	private ColorUtils.HslColor hslColor = new(0, 1, 0.5);
	private ColorUtils.RgbColor rgbColor = new(1, 0, 0);

	private string hexText = "#FF0000";
	private ColorUtils.RgbColor? hexEditInitialColor;
	private bool isUpdating = false;

	static ColorWheel()
	{
		WheelBrush = CreateWheelBrush(WHEEL_TEXTURE_SIZE);
		HueSliderBrush = CreateHueBrush();
	}

	public ColorWheel()
	{
		this.InitializeComponent();
		this.UpdateVisuals();
		this.Layout.DataContext = this;
	}

	/// <inheritdoc/>
	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>Gets the static 360-degree hue spectrum texture for the ring component.</summary>
	public static ImageBrush WheelBrush { get; }

	/// <summary>Gets the static 7-stop horizontal rainbow gradient.</summary>
	public static LinearGradientBrush HueSliderBrush { get; }

	/// <summary>Gets or sets the selected color as a normalized [0, 1] RGB value.</summary>
	public ColorUtils.RgbColor Value
	{
		get => ValueDp.Get(this);
		set => ValueDp.Set(this, value);
	}

	/// <summary>Gets the full-saturation base fill behind the SV square.</summary>
	public SolidColorBrush PureHueBrush { get; } = new(Colors.Red);

	/// <summary>Gets the preview swatch fill for the current selection.</summary>
	public SolidColorBrush SelectedColorBrush { get; } = new(Colors.Red);

	/// <summary>Gets the dynamic gradient for the HSV saturation track.</summary>
	public LinearGradientBrush HsvSaturationSliderBrush { get; } = CreateHorizontalGradient(Colors.White, Colors.Red);

	/// <summary>Gets the dynamic gradient for the HSV value track.</summary>
	public LinearGradientBrush HsvValueSliderBrush { get; } = CreateHorizontalGradient(Colors.Black, Colors.Red);

	/// <summary>Gets the dynamic gradient for the HSL saturation track.</summary>
	public LinearGradientBrush HslSaturationSliderBrush { get; } = CreateHorizontalGradient(Colors.Gray, Colors.Red);

	/// <summary>Gets the dynamic 3-stop gradient for the HSL lightness track.</summary>
	public LinearGradientBrush HslLightnessSliderBrush { get; } = CreateHorizontalGradient(Colors.Black, Colors.Red, Colors.White);

	/// <summary>Gets the dynamic gradient for the red channel track.</summary>
	public LinearGradientBrush RgbRedSliderBrush { get; } = CreateHorizontalGradient(Colors.Black, Colors.Red);

	/// <summary>Gets the dynamic gradient for the green channel track.</summary>
	public LinearGradientBrush RgbGreenSliderBrush { get; } = CreateHorizontalGradient(Colors.Black, Colors.Lime);

	/// <summary>Gets the dynamic gradient for the blue channel track.</summary>
	public LinearGradientBrush RgbBlueSliderBrush { get; } = CreateHorizontalGradient(Colors.Black, Colors.Blue);

	/// <summary>Gets or sets the hue angle in degrees [0, 360).</summary>
	public double Hue
	{
		get => this.hsvColor.H;
		set
		{
			double wrapped = value.Wrap(0, 360);
			if (wrapped.IsApproximately(this.hsvColor.H, CHANNEL_TOLERANCE))
				return;

			this.SetFromHsv(new ColorUtils.HsvColor(wrapped, this.hsvColor.S, this.hsvColor.V));
		}
	}

	/// <summary>Gets or sets the HSV saturation percentage [0, 100].</summary>
	public double HsvSaturation
	{
		get => this.hsvColor.S * 100.0;
		set
		{
			double normalized = Math.Clamp(value / 100.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.hsvColor.S, CHANNEL_TOLERANCE))
				return;

			this.SetFromHsv(new ColorUtils.HsvColor(this.hsvColor.H, normalized, this.hsvColor.V));
		}
	}

	/// <summary>Gets or sets the HSV brightness percentage [0, 100].</summary>
	public double HsvValue
	{
		get => this.hsvColor.V * 100.0;
		set
		{
			double normalized = Math.Clamp(value / 100.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.hsvColor.V, CHANNEL_TOLERANCE))
				return;

			this.SetFromHsv(new ColorUtils.HsvColor(this.hsvColor.H, this.hsvColor.S, normalized));
		}
	}

	/// <summary>Gets or sets the HSL saturation percentage [0, 100].</summary>
	public double HslSaturation
	{
		get => this.hslColor.S * 100.0;
		set
		{
			double normalized = Math.Clamp(value / 100.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.hslColor.S, CHANNEL_TOLERANCE))
				return;

			this.SetFromHsl(new ColorUtils.HslColor(this.hslColor.H, normalized, this.hslColor.L));
		}
	}

	/// <summary>Gets or sets the HSL lightness percentage [0, 100].</summary>
	public double HslLightness
	{
		get => this.hslColor.L * 100.0;
		set
		{
			double normalized = Math.Clamp(value / 100.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.hslColor.L, CHANNEL_TOLERANCE))
				return;

			this.SetFromHsl(new ColorUtils.HslColor(this.hslColor.H, this.hslColor.S, normalized));
		}
	}

	/// <summary>Gets or sets the red channel [0, 255].</summary>
	public double RgbR
	{
		get => this.rgbColor.R * 255.0;
		set
		{
			double normalized = Math.Clamp(value / 255.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.rgbColor.R, CHANNEL_TOLERANCE))
				return;

			this.SetFromRgb(new ColorUtils.RgbColor(normalized, this.rgbColor.G, this.rgbColor.B));
		}
	}

	/// <summary>Gets or sets the green channel [0, 255].</summary>
	public double RgbG
	{
		get => this.rgbColor.G * 255.0;
		set
		{
			double normalized = Math.Clamp(value / 255.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.rgbColor.G, CHANNEL_TOLERANCE))
				return;

			this.SetFromRgb(new ColorUtils.RgbColor(this.rgbColor.R, normalized, this.rgbColor.B));
		}
	}

	/// <summary>Gets or sets the blue channel [0, 255].</summary>
	public double RgbB
	{
		get => this.rgbColor.B * 255.0;
		set
		{
			double normalized = Math.Clamp(value / 255.0, 0.0, 1.0);
			if (normalized.IsApproximately(this.rgbColor.B, CHANNEL_TOLERANCE))
				return;

			this.SetFromRgb(new ColorUtils.RgbColor(this.rgbColor.R, this.rgbColor.G, normalized));
		}
	}

	/// <summary>Gets or sets the 6-digit RGB hex string (e.g. #FF0000).</summary>
	public string Hex
	{
		get => this.hexText;
		set
		{
			this.hexText = value;
			if (!ColorUtils.TryHexToRgb(value, out ColorUtils.RgbColor? color))
				return;

			if (color.Value == this.rgbColor)
				return;

			this.SetFromRgb(color.Value);
		}
	}

	/// <summary>Sets the selected color from HSV.</summary>
	/// <remarks>Hue is preserved for achromatic colors.</remarks>
	public void SetFromHsv(ColorUtils.HsvColor color)
	{
		if (this.isUpdating)
			return;

		try
		{
			this.isUpdating = true;

			this.hsvColor = color;
			this.hslColor = color.ToHsl();
			this.rgbColor = color.ToRgb();

			this.CommitColorUpdate();
		}
		finally
		{
			this.isUpdating = false;
		}
	}

	/// <summary>Sets the selected color from HSL.</summary>
	/// <remarks>Hue is preserved for achromatic colors.</remarks>
	public void SetFromHsl(ColorUtils.HslColor color)
	{
		if (this.isUpdating)
			return;

		try
		{
			this.isUpdating = true;

			this.hsvColor = color.ToHsv();
			this.hslColor = color;
			this.rgbColor = color.ToRgb();

			this.CommitColorUpdate();
		}
		finally
		{
			this.isUpdating = false;
		}
	}

	/// <summary>Sets the selected color from RGB.</summary>
	/// <remarks>Hue is preserved for achromatic colors.</remarks>
	public void SetFromRgb(ColorUtils.RgbColor color)
	{
		if (this.isUpdating)
			return;

		try
		{
			this.isUpdating = true;

			ColorUtils.HsvColor convertedHsv = color.ToHsv();
			ColorUtils.HslColor convertedHsl = color.ToHsl();

			// Preserve the current hue on achromatic (gray/black/white) colors so the wheel handle doesn't snap to red.
			if (convertedHsv.S <= 0.0)
			{
				this.hsvColor = new ColorUtils.HsvColor(this.hsvColor.H, convertedHsv.S, convertedHsv.V);
				this.hslColor = new ColorUtils.HslColor(this.hslColor.H, convertedHsl.S, convertedHsl.L);
			}
			else
			{
				this.hsvColor = convertedHsv;
				this.hslColor = convertedHsl;
			}

			this.rgbColor = color;

			this.CommitColorUpdate();
		}
		finally
		{
			this.isUpdating = false;
		}
	}

	private static ImageBrush CreateWheelBrush(int size)
	{
		const int bytesPerPixel = 3;
		int stride = size * bytesPerPixel;
		byte[] pixels = new byte[size * stride];
		double center = (size - 1) / 2.0;

		for (int y = 0; y < size; y++)
		{
			double dy = y - center;
			int rowOffset = y * stride;

			for (int x = 0; x < size; x++)
			{
				double dx = x - center;
				double hue = (Math.Atan2(dy, dx) * (180.0 / Math.PI)) + HUE_ANGLE_OFFSET_DEG;
				var rgb = new ColorUtils.HsvColor(hue, 1.0, 1.0).ToRgb();

				int index = rowOffset + (x * bytesPerPixel);
				pixels[index] = (byte)Math.Round(rgb.R * 255.0);
				pixels[index + 1] = (byte)Math.Round(rgb.G * 255.0);
				pixels[index + 2] = (byte)Math.Round(rgb.B * 255.0);
			}
		}

		BitmapSource bitmap = BitmapSource.Create(size, size, 96.0, 96.0, PixelFormats.Rgb24, null, pixels, stride);
		bitmap.Freeze();

		var brush = new ImageBrush(bitmap);
		brush.Freeze();

		return brush;
	}

	private static LinearGradientBrush CreateHueBrush()
	{
		var stops = new GradientStopCollection(7);
		for (int i = 0; i < 7; i++)
		{
			double offset = (double)i / 6;
			var pureHue = new ColorUtils.HsvColor(offset * 360.0, 1.0, 1.0);
			stops.Add(new GradientStop(pureHue.ToRgb().ToWpfColor(), offset));
		}

		var brush = new LinearGradientBrush(stops, new Point(0, 0), new Point(1, 0));
		brush.Freeze();

		return brush;
	}

	private static LinearGradientBrush CreateHorizontalGradient(params Color[] colors)
	{
		var stops = new GradientStopCollection(colors.Length);
		for (int i = 0; i < colors.Length; i++)
		{
			double offset = colors.Length > 1 ? (double)i / (colors.Length - 1) : 0.0;
			stops.Add(new GradientStop(colors[i], offset));
		}

		return new LinearGradientBrush(stops, new Point(0, 0), new Point(1, 0));
	}

	private static void OnValueChanged(ColorWheel sender, ColorUtils.RgbColor color) => sender.SetFromRgb(color);

	private static void ClearFocus(DependencyObject element)
	{
		FocusManager.SetFocusedElement(FocusManager.GetFocusScope(element), null);
		Keyboard.ClearFocus();
	}

	private void CommitColorUpdate()
	{
		this.Value = this.rgbColor;
		this.hexText = this.rgbColor.ToHex();

		this.UpdateVisuals();
		this.NotifyChannelPropertiesChanged();
	}

	private void UpdateVisuals()
	{
		this.HueRingCursorRotation.Angle = (this.hsvColor.H - HUE_ANGLE_OFFSET_DEG + 90.0).Wrap(0, 360);
		this.PureHueBrush.Color = new ColorUtils.HsvColor(this.hsvColor.H, 1.0, 1.0).ToRgb().ToWpfColor();

		if (this.SvSquare.ActualWidth > 0 && this.SvSquare.ActualHeight > 0)
		{
			this.SvSquareCursorTransform.X = this.hsvColor.S * this.SvSquare.ActualWidth;
			this.SvSquareCursorTransform.Y = (1.0 - this.hsvColor.V) * this.SvSquare.ActualHeight;
		}

		Color selectedRgb = this.rgbColor.ToWpfColor();
		this.SelectedColorBrush.Color = selectedRgb;

		this.UpdateSliderGradients(selectedRgb);
	}

	private void UpdateSliderGradients(Color selectedRgb)
	{
		// HSV Saturation
		this.HsvSaturationSliderBrush.GradientStops[0].Color = new ColorUtils.HsvColor(this.hsvColor.H, 0.0, this.hsvColor.V).ToRgb().ToWpfColor();
		this.HsvSaturationSliderBrush.GradientStops[1].Color = new ColorUtils.HsvColor(this.hsvColor.H, 1.0, this.hsvColor.V).ToRgb().ToWpfColor();

		// HSV Value
		this.HsvValueSliderBrush.GradientStops[1].Color = new ColorUtils.HsvColor(this.hsvColor.H, this.hsvColor.S, 1.0).ToRgb().ToWpfColor();

		// HSL Saturation
		this.HslSaturationSliderBrush.GradientStops[0].Color = new ColorUtils.HslColor(this.hslColor.H, 0.0, this.hslColor.L).ToRgb().ToWpfColor();
		this.HslSaturationSliderBrush.GradientStops[1].Color = new ColorUtils.HslColor(this.hslColor.H, 1.0, this.hslColor.L).ToRgb().ToWpfColor();

		// HSL Lightness
		this.HslLightnessSliderBrush.GradientStops[1].Color = new ColorUtils.HslColor(this.hslColor.H, this.hslColor.S, 0.5).ToRgb().ToWpfColor();

		// RGB channels
		this.RgbRedSliderBrush.GradientStops[0].Color = Color.FromRgb(0, selectedRgb.G, selectedRgb.B);
		this.RgbRedSliderBrush.GradientStops[1].Color = Color.FromRgb(255, selectedRgb.G, selectedRgb.B);

		this.RgbGreenSliderBrush.GradientStops[0].Color = Color.FromRgb(selectedRgb.R, 0, selectedRgb.B);
		this.RgbGreenSliderBrush.GradientStops[1].Color = Color.FromRgb(selectedRgb.R, 255, selectedRgb.B);

		this.RgbBlueSliderBrush.GradientStops[0].Color = Color.FromRgb(selectedRgb.R, selectedRgb.G, 0);
		this.RgbBlueSliderBrush.GradientStops[1].Color = Color.FromRgb(selectedRgb.R, selectedRgb.G, 255);
	}

	private void UpdateSvFromPoint(Point pos)
	{
		if (this.SvSquare.ActualWidth <= 0 || this.SvSquare.ActualHeight <= 0)
			return;

		double s = Math.Clamp(pos.X / this.SvSquare.ActualWidth, 0.0, 1.0);
		double v = Math.Clamp(1.0 - (pos.Y / this.SvSquare.ActualHeight), 0.0, 1.0);

		this.SetFromHsv(new ColorUtils.HsvColor(this.hsvColor.H, s, v));
	}

	private void UpdateHueFromPoint(Point pos)
	{
		double dx = pos.X - (this.WheelSelector.ActualWidth / 2.0);
		double dy = pos.Y - (this.WheelSelector.ActualHeight / 2.0);
		if ((dx * dx) + (dy * dy) <= CENTER_DEADZONE_SQ)
			return;

		double hue = ((Math.Atan2(dy, dx) * (180.0 / Math.PI)) + HUE_ANGLE_OFFSET_DEG).Wrap(0, 360);

		this.SetFromHsv(new ColorUtils.HsvColor(hue, this.hsvColor.S, this.hsvColor.V));
	}

	private void OnPropertyChanged(string propertyName)
	{
		this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	private void NotifyChannelPropertiesChanged()
	{
		this.OnPropertyChanged(nameof(this.Hue));
		this.OnPropertyChanged(nameof(this.HsvSaturation));
		this.OnPropertyChanged(nameof(this.HsvValue));
		this.OnPropertyChanged(nameof(this.HslSaturation));
		this.OnPropertyChanged(nameof(this.HslLightness));
		this.OnPropertyChanged(nameof(this.RgbR));
		this.OnPropertyChanged(nameof(this.RgbG));
		this.OnPropertyChanged(nameof(this.RgbB));
		this.OnPropertyChanged(nameof(this.Hex));
	}

	private void OnLoaded(object sender, RoutedEventArgs e) => this.UpdateVisuals();

	private void OnSvSquareMouseMove(object sender, MouseEventArgs e)
	{
		if (!this.SvSquare.IsMouseCaptured)
			return;

		this.UpdateSvFromPoint(e.GetPosition(this.SvSquare));
	}

	private void OnSvSquareMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (this.SvSquare.CaptureMouse())
		{
			this.UpdateSvFromPoint(e.GetPosition(this.SvSquare));
			e.Handled = true;
		}
	}

	private void OnSvSquareMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		if (this.SvSquare.IsMouseCaptured)
		{
			this.SvSquare.ReleaseMouseCapture();
			e.Handled = true;
		}
	}

	private void OnHueRingMouseMove(object sender, MouseEventArgs e)
	{
		if (!((UIElement)sender).IsMouseCaptured)
			return;

		this.UpdateHueFromPoint(e.GetPosition(this.WheelSelector));
	}

	private void OnHueRingMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		var element = (UIElement)sender;
		if (element.CaptureMouse())
		{
			this.UpdateHueFromPoint(e.GetPosition(this.WheelSelector));
			e.Handled = true;
		}
	}

	private void OnHueRingMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		var element = (UIElement)sender;
		if (element.IsMouseCaptured)
		{
			element.ReleaseMouseCapture();
			e.Handled = true;
		}
	}

	private void OnHexTextBoxGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
	{
		this.hexEditInitialColor = this.rgbColor;
		this.Dispatcher.InvokeAsync(this.HexTextBox.SelectAll);
	}

	private void OnHexTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
	{
		this.hexEditInitialColor = null;
		this.hexText = this.rgbColor.ToHex();
		this.OnPropertyChanged(nameof(this.Hex));
	}

	private void OnHexTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			if (ColorUtils.TryHexToRgb(this.hexText, out ColorUtils.RgbColor? color))
			{
				this.SetFromRgb(color.Value);
			}

			ClearFocus(this.HexTextBox);
			e.Handled = true;
		}
		else if (e.Key == Key.Escape)
		{
			if (this.hexEditInitialColor.HasValue)
			{
				this.SetFromRgb(this.hexEditInitialColor.Value);
			}

			ClearFocus(this.HexTextBox);
			e.Handled = true;
		}
	}

	private void OnCopyHexClick(object sender, RoutedEventArgs e)
	{
		ClipboardUtility.CopyToClipboard(this.rgbColor.ToHex());
	}

	private void OnPasteHexClick(object sender, RoutedEventArgs e)
	{
		try
		{
			if (!Clipboard.ContainsText())
				return;

			string text = Clipboard.GetText();
			if (ColorUtils.TryHexToRgb(text, out ColorUtils.RgbColor? color))
			{
				this.SetFromRgb(color.Value);
			}
		}
		catch (Exception)
		{
			// Ignore transient Windows clipboard errors
		}
	}
}
