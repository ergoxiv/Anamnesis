// © Anamnesis.
// Licensed under the MIT license.

using System;
using System.Runtime.CompilerServices;

namespace Anamnesis.Core.Extensions;

public static class DoubleExtensions
{
	public static bool IsValid(this double? number)
	{
		if (number == null)
			return false;

		double v = (double)number;

		if (double.IsInfinity(v))
			return false;

		if (double.IsNaN(v))
			return false;

		return true;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsApproximately(this double a, double b, double errorMargin = 1e-12) => Math.Abs(a - b) < errorMargin;

	public static double Wrap(this double number, double min = 0, double max = 360)
	{
		double range = max - min;
		if (range <= 0)
			throw new ArgumentOutOfRangeException(nameof(max), max, "Maximum must be greater than minimum.");

		double wrapped = ((((number - min) % range) + range) % range) + min;
		return wrapped >= max ? min : wrapped;
	}
}
