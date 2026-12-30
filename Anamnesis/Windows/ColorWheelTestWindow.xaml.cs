// © Anamnesis.
// Licensed under the MIT license.

namespace Anamnesis.Windows;

using Anamnesis.Utils;
using System.Windows;
using System.Windows.Media;
using XivToolsWpf;

/// <summary>
/// Interaction logic for ColorWheelTestWindow.xaml.
/// </summary>
public partial class ColorWheelTestWindow : Window
{
	private bool isLightTheme = false;

	public ColorWheelTestWindow()
	{
		Themes.ApplyCustomTheme(this.isLightTheme, Colors.DeepPink);
		this.InitializeComponent();
		this.DataContext = this;
	}

	public ColorUtils.RgbColor SelectedColor { get; set; } = new(0, 1, 1);

	private void OnToggleThemeClick(object sender, RoutedEventArgs e)
	{
		this.isLightTheme = !this.isLightTheme;
		Themes.ApplyCustomTheme(this.isLightTheme, Colors.DeepPink);
	}
}
