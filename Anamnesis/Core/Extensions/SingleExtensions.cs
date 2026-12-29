// © Anamnesis.
// Licensed under the MIT license.

using System;

namespace Anamnesis.Core.Extensions;

public static class SingleExtensions
{
	public static bool IsValid(this float? number)
	{
		if (number == null)
			return false;

		float v = (float)number;

		if (float.IsInfinity(v))
			return false;

		if (float.IsNaN(v))
			return false;

		return true;
	}

	public static float Wrap(this float number, float min = 0, float max = 360)
	{
		float range = max - min;
		if (range <= 0)
			throw new ArgumentOutOfRangeException(nameof(max), max, "Maximum must be greater than minimum.");

		float wrapped = ((((number - min) % range) + range) % range) + min;
		return wrapped >= max ? min : wrapped;
	}
}
