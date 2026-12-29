// © Anamnesis.
// Licensed under the MIT license.

using Anamnesis.Core.Extensions;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Media;

namespace Anamnesis.Utils;

#pragma warning disable IDE0047

/// <summary>
/// Implementations based on several online sources:
/// - RapidTables (https://www.rapidtables.com/convert/color/index.html).
/// - EasyRGB (https://www.easyrgb.com/en/math.php).
/// </summary>
public static class ColorUtils
{
	public static bool TryHexToRgb(string? hexValue, [NotNullWhen(true)] out RgbColor? rgbColor)
	{
		rgbColor = null;

		if (string.IsNullOrWhiteSpace(hexValue))
			return false;

		// Remove hash or hexadecimal prefix if provided
		ReadOnlySpan<char> hexSpan = hexValue.AsSpan().Trim();
		if (hexSpan.StartsWith('#'))
		{
			hexSpan = hexSpan[1..];
		}
		else if (hexSpan.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
		{
			hexSpan = hexSpan[2..];
		}

		if (hexSpan.Length != 6)
			return false;

		if (!byte.TryParse(hexSpan[..2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte red) ||
			!byte.TryParse(hexSpan[2..4], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte green) ||
			!byte.TryParse(hexSpan[4..6], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte blue))
		{
			return false;
		}

		rgbColor = new RgbColor(red / 255.0, green / 255.0, blue / 255.0);
		return true;
	}

	private static double ValidateHue(double value, string paramName)
	{
		if (!double.IsFinite(value) || value < 0.0 || value >= 360.0)
			throw new ArgumentOutOfRangeException(paramName, value, "Hue must be in [0, 360).");

		return value;
	}

	private static double ValidateUnit(double value, string paramName)
	{
		if (!double.IsFinite(value) || value < 0.0 || value > 1.0)
			throw new ArgumentOutOfRangeException(paramName, value, "Value must be between 0.0 and 1.0.");

		return value;
	}

	private static double CalculateHue(double r, double g, double b, double chromaDelta)
	{
		double hue;
		if (r >= g && r >= b) // Cmax = R'
		{
			hue = 60.0 * (((g - b) / chromaDelta) % 6.0);
		}
		else if (g >= r && g >= b) // Cmax = G'
		{
			hue = 60.0 * (((b - r) / chromaDelta) + 2.0);
		}
		else // Cmax = B'
		{
			hue = 60.0 * (((r - g) / chromaDelta) + 4.0);
		}

		return hue.Wrap(0, 360);
	}

	private static RgbColor FromChroma(double hue, double chroma, double m)
	{
		double x = chroma * (1.0 - Math.Abs(((hue / 60.0) % 2.0) - 1.0));

		(double varR, double varG, double varB) = (int)(hue / 60.0) switch
		{
			0 => (chroma, x, 0.0),
			1 => (x, chroma, 0.0),
			2 => (0.0, chroma, x),
			3 => (0.0, x, chroma),
			4 => (x, 0.0, chroma),
			_ => (chroma, 0.0, x),
		};

		return new RgbColor(
			Math.Clamp(varR + m, 0.0, 1.0),
			Math.Clamp(varG + m, 0.0, 1.0),
			Math.Clamp(varB + m, 0.0, 1.0));
	}

	/// <summary>
	/// Red-Green-Blue (RGB) color structure.
	/// </summary>
	public readonly record struct RgbColor
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="RgbColor"/> struct.
		/// </summary>
		/// <param name="r">Red [0, 1].</param>
		/// <param name="g">Green [0, 1].</param>
		/// <param name="b">Blue [0, 1].</param>
		public RgbColor(double r, double g, double b)
		{
			this.R = ValidateUnit(r, nameof(r));
			this.G = ValidateUnit(g, nameof(g));
			this.B = ValidateUnit(b, nameof(b));
		}

		public double R { get; init; }
		public double G { get; init; }
		public double B { get; init; }

		public HsvColor ToHsv()
		{
			double chromaMax = Math.Max(Math.Max(this.R, this.G), this.B);
			double chromaMin = Math.Min(Math.Min(this.R, this.G), this.B);
			double chromaDelta = chromaMax - chromaMin;

			if (chromaDelta <= 0.0)
				return new HsvColor(0.0, 0.0, chromaMax);

			double hue = CalculateHue(this.R, this.G, this.B, chromaDelta);
			double saturation = chromaDelta / chromaMax;

			return new HsvColor(hue, Math.Clamp(saturation, 0.0, 1.0), chromaMax);
		}

		public HslColor ToHsl()
		{
			double chromaMax = Math.Max(Math.Max(this.R, this.G), this.B);
			double chromaMin = Math.Min(Math.Min(this.R, this.G), this.B);
			double chromaDelta = chromaMax - chromaMin;
			double lightness = (chromaMax + chromaMin) / 2.0;

			if (chromaDelta <= 0.0)
				return new HslColor(0.0, 0.0, Math.Clamp(lightness, 0.0, 1.0));

			double hue = CalculateHue(this.R, this.G, this.B, chromaDelta);
			double denom = 1.0 - Math.Abs((2.0 * lightness) - 1.0);
			double saturation = denom <= 0.0 ? 0.0 : chromaDelta / denom;

			return new HslColor(hue, Math.Clamp(saturation, 0.0, 1.0), Math.Clamp(lightness, 0.0, 1.0));
		}

		public Color ToWpfColor()
		{
			byte r = (byte)Math.Round(this.R * 255.0);
			byte g = (byte)Math.Round(this.G * 255.0);
			byte b = (byte)Math.Round(this.B * 255.0);

			return Color.FromRgb(r, g, b);
		}

		public string ToHex()
		{
			int redVal = (int)Math.Round(this.R * 255.0);
			int greenVal = (int)Math.Round(this.G * 255.0);
			int blueVal = (int)Math.Round(this.B * 255.0);

			return $"#{redVal:X2}{greenVal:X2}{blueVal:X2}";
		}
	}

	/// <summary>
	/// Hue-Saturation-Lightness (HSL) color structure.
	/// </summary>
	public readonly record struct HslColor
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="HslColor"/> struct.
		/// </summary>
		/// <param name="h">Hue [0, 360).</param>
		/// <param name="s">Saturation [0, 1].</param>
		/// <param name="l">Lightness [0, 1].</param>
		public HslColor(double h, double s, double l)
		{
			this.H = ValidateHue(h.Wrap(0, 360), nameof(h));
			this.S = ValidateUnit(s, nameof(s));
			this.L = ValidateUnit(l, nameof(l));
		}

		public double H { get; init; }
		public double S { get; init; }
		public double L { get; init; }

		public RgbColor ToRgb()
		{
			double chroma = (1.0 - Math.Abs((2.0 * this.L) - 1.0)) * this.S;
			double m = this.L - (chroma / 2.0);
			return FromChroma(this.H, chroma, m);
		}

		public HsvColor ToHsv()
		{
			double v = this.L + (this.S * Math.Min(this.L, 1.0 - this.L));
			double sHsv = v <= 0.0 ? 0.0 : 2.0 * (1.0 - (this.L / v));

			return new HsvColor(this.H, Math.Clamp(sHsv, 0.0, 1.0), Math.Clamp(v, 0.0, 1.0));
		}
	}

	/// <summary>
	/// Hue-Saturation-Value (HSV) color structure.
	/// </summary>
	public readonly record struct HsvColor
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="HsvColor"/> struct.
		/// </summary>
		/// <param name="h">Hue [0, 360).</param>
		/// <param name="s">Saturation [0, 1].</param>
		/// <param name="v">Value [0, 1].</param>
		public HsvColor(double h, double s, double v)
		{
			this.H = ValidateHue(h.Wrap(0, 360), nameof(h));
			this.S = ValidateUnit(s, nameof(s));
			this.V = ValidateUnit(v, nameof(v));
		}

		public double H { get; init; }
		public double S { get; init; }
		public double V { get; init; }

		public RgbColor ToRgb()
		{
			double chroma = this.S * this.V;
			double m = this.V - chroma;
			return FromChroma(this.H, chroma, m);
		}

		public HslColor ToHsl()
		{
			double l = this.V * (1.0 - (this.S / 2.0));
			double sHsl = (l <= 0.0 || l >= 1.0) ? 0.0 : (this.V - l) / Math.Min(l, 1.0 - l);

			return new HslColor(this.H, Math.Clamp(sHsl, 0.0, 1.0), Math.Clamp(l, 0.0, 1.0));
		}
	}

	/// <summary>
	/// An alias of the HSV color structure.
	/// </summary>
	public readonly record struct HsbColor
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="HsbColor"/> struct.
		/// </summary>
		/// <param name="h">Hue [0, 360).</param>
		/// <param name="s">Saturation [0, 1].</param>
		/// <param name="b">Brightness [0, 1].</param>
		public HsbColor(double h, double s, double b)
		{
			this.H = ValidateHue(h.Wrap(0, 360), nameof(h));
			this.S = ValidateUnit(s, nameof(s));
			this.B = ValidateUnit(b, nameof(b));
		}

		public double H { get; init; }
		public double S { get; init; }
		public double B { get; init; }

		public static implicit operator HsvColor(HsbColor hsb) => new(hsb.H, hsb.S, hsb.B);
		public static implicit operator HsbColor(HsvColor hsv) => new(hsv.H, hsv.S, hsv.V);
	}
}
