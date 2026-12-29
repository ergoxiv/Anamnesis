// © Anamnesis.
// Licensed under the MIT license.

namespace Anamnesis.Windows;

using Anamnesis.Utils;
using System.Windows;

/// <summary>
/// Interaction logic for ColorWheelTestWindow.xaml.
/// </summary>
public partial class ColorWheelTestWindow : Window
{
	public ColorWheelTestWindow()
	{
		this.InitializeComponent();
		this.DataContext = this;
	}

	public ColorUtils.RgbColor SelectedColor { get; set; } = new(0, 1, 1);
}
