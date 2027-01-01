// © Anamnesis.
// Licensed under the MIT license.

namespace Anamnesis.Styles.Controls;

using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using XivToolsWpf.DependencyProperties;

/// <summary>
/// Interaction logic for ColorChannelSlider.xaml.
/// </summary>
public partial class ColorChannelSlider : UserControl, INotifyPropertyChanged
{
	/// <summary>The dependency property for <see cref="Label"/>.</summary>
	public static readonly IBind<string> LabelDp = Binder.Register<string, ColorChannelSlider>(nameof(Label), BindMode.OneWay, defaultValue: string.Empty);

	/// <summary>The dependency property for <see cref="LabelToolTipKey"/>.</summary>
	public static readonly IBind<string?> LabelToolTipKeyDp = Binder.Register<string?, ColorChannelSlider>(nameof(LabelToolTipKey), OnLabelToolTipKeyChanged, BindMode.OneWay);

	/// <summary>The dependency property for <see cref="Value"/>.</summary>
	public static readonly IBind<double> ValueDp = Binder.Register<double, ColorChannelSlider>(nameof(Value), OnValueChanged, BindMode.TwoWay, defaultValue: 0.0);

	/// <summary>The dependency property for <see cref="Minimum"/>.</summary>
	public static readonly IBind<double> MinimumDp = Binder.Register<double, ColorChannelSlider>(nameof(Minimum), BindMode.OneWay, defaultValue: 0.0);

	/// <summary>The dependency property for <see cref="Maximum"/>.</summary>
	public static readonly IBind<double> MaximumDp = Binder.Register<double, ColorChannelSlider>(nameof(Maximum), BindMode.OneWay, defaultValue: 100.0);

	/// <summary>The dependency property for <see cref="Step"/>.</summary>
	public static readonly IBind<double> StepDp = Binder.Register<double, ColorChannelSlider>(nameof(Step), BindMode.OneWay, defaultValue: 1.0);

	/// <summary>The dependency property for <see cref="Unit"/>.</summary>
	public static readonly IBind<string> UnitDp = Binder.Register<string, ColorChannelSlider>(nameof(Unit), BindMode.OneWay, defaultValue: string.Empty);

	/// <summary>The dependency property for <see cref="TrackBrush"/>.</summary>
	public static readonly IBind<Brush?> TrackBrushDp = Binder.Register<Brush?, ColorChannelSlider>(nameof(TrackBrush), BindMode.OneWay);

	private string inputText = "0";
	private double? valueBeforeEdit;

	public ColorChannelSlider()
	{
		this.InitializeComponent();
		this.ContentArea.DataContext = this;
	}

	/// <inheritdoc/>
	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>Gets or sets the channel label displayed to the left of the slider.</summary>
	public string Label
	{
		get => LabelDp.Get(this);
		set => LabelDp.Set(this, value);
	}

	/// <summary>Gets or sets the localization key for the tooltip shown when hovering the channel label.</summary>
	public string? LabelToolTipKey
	{
		get => LabelToolTipKeyDp.Get(this);
		set => LabelToolTipKeyDp.Set(this, value);
	}

	/// <summary>Gets or sets the current channel value.</summary>
	public double Value
	{
		get => ValueDp.Get(this);
		set => ValueDp.Set(this, value);
	}

	/// <summary>Gets or sets the minimum slider value.</summary>
	public double Minimum
	{
		get => MinimumDp.Get(this);
		set => MinimumDp.Set(this, value);
	}

	/// <summary>Gets or sets the maximum slider value.</summary>
	public double Maximum
	{
		get => MaximumDp.Get(this);
		set => MaximumDp.Set(this, value);
	}

	/// <summary>Gets or sets the increment applied by buttons, arrow keys, and mouse wheel.</summary>
	public double Step
	{
		get => StepDp.Get(this);
		set => StepDp.Set(this, value);
	}

	/// <summary>Gets or sets the optional unit suffix displayed beside the text box (e.g. ° or %).</summary>
	public string Unit
	{
		get => UnitDp.Get(this);
		set => UnitDp.Set(this, value);
	}

	/// <summary>Gets or sets the gradient brush rendered along the slider track.</summary>
	public Brush? TrackBrush
	{
		get => TrackBrushDp.Get(this);
		set => TrackBrushDp.Set(this, value);
	}

	/// <summary>Gets or sets the editable numeric text shown beside the slider.</summary>
	public string Text
	{
		get => this.inputText;
		set
		{
			this.inputText = value;
			if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
				return;

			this.Value = Math.Clamp(parsed, this.Minimum, this.Maximum);
		}
	}

	private static void OnLabelToolTipKeyChanged(ColorChannelSlider sender, string? key)
	{
		sender.LabelText.ToolTip = string.IsNullOrEmpty(key) ? null : new XivToolsWpf.Controls.TextBlock { Key = key };
	}

	private static void OnValueChanged(ColorChannelSlider sender, double value)
	{
		if (sender.InputBox.IsKeyboardFocused)
			return;

		sender.SyncTextFromValue();
	}

	private static void ClearFocus(DependencyObject element)
	{
		FocusManager.SetFocusedElement(FocusManager.GetFocusScope(element), null);
		Keyboard.ClearFocus();
	}

	private void SyncTextFromValue()
	{
		string formatted = Math.Round(this.Value).ToString("0", CultureInfo.InvariantCulture);
		if (this.inputText == formatted)
			return;

		this.inputText = formatted;
		this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Text)));
	}

	private void StepValue(bool increase)
	{
		double delta = increase ? this.Step : -this.Step;

		if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
		{
			delta *= 10.0;
		}

		if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
		{
			delta /= 10.0;
		}

		// Snap to integer-sized steps from the displayed rounded value so each click advances visually
		double baseValue = Math.Abs(delta) >= 1.0 ? Math.Round(this.Value) : this.Value;
		this.Value = Math.Clamp(baseValue + delta, this.Minimum, this.Maximum);
		this.SyncTextFromValue();
	}

	private void OnIncreaseClick(object sender, RoutedEventArgs e) => this.StepValue(true);

	private void OnDecreaseClick(object sender, RoutedEventArgs e) => this.StepValue(false);

	private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
		this.StepValue(e.Delta > 0);
		e.Handled = true;
	}

	private void OnInputGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
	{
		this.valueBeforeEdit = this.Value;
		this.Dispatcher.InvokeAsync(this.InputBox.SelectAll);
	}

	private void OnInputLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
	{
		this.valueBeforeEdit = null;
		this.SyncTextFromValue();
	}

	private void OnInputPreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			if (double.TryParse(this.inputText, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
			{
				this.Value = Math.Clamp(parsed, this.Minimum, this.Maximum);
			}

			ClearFocus(this.InputBox);
			e.Handled = true;
		}
		else if (e.Key == Key.Escape)
		{
			if (this.valueBeforeEdit.HasValue)
			{
				this.Value = this.valueBeforeEdit.Value;
			}

			ClearFocus(this.InputBox);
			e.Handled = true;
		}
		else if (e.Key == Key.Up)
		{
			this.StepValue(true);
			e.Handled = true;
		}
		else if (e.Key == Key.Down)
		{
			this.StepValue(false);
			e.Handled = true;
		}
	}
}
