using System;
using System.Globalization;

namespace Blazorify.Charts;

/// <summary>
/// Reads the values selectors return, whatever their type.
/// </summary>
internal static class Values {
	/// <summary>
	/// A number as a Double, or NaN when it is missing or not a number, which the chart draws as a gap.
	/// </summary>
	public static Double ToDouble(Object? value) {
		return value switch {
			Double number => number,
			Single number => number,
			Decimal number => (Double)number,
			Int32 number => number,
			Int64 number => number,
			Int16 number => number,
			Byte number => number,
			SByte number => number,
			UInt16 number => number,
			UInt32 number => number,
			UInt64 number => number,
			_ => Double.NaN,
		};
	}

	public static DateTime? ToDateTime(Object? value) {
		return value switch {
			DateTime date => date,
			DateOnly date => date.ToDateTime(TimeOnly.MinValue),
			DateTimeOffset date => date.DateTime,
			_ => null,
		};
	}

	/// <summary>
	/// The kind of axis a selector's type calls for: dates are time, numbers are linear, anything else is a
	/// category.
	/// </summary>
	public static AxisKind KindOf(Type type) {
		var underlying = Nullable.GetUnderlyingType(type) ?? type;

		if (underlying == typeof(DateTime) || underlying == typeof(DateOnly) || underlying == typeof(DateTimeOffset)) {
			return AxisKind.Time;
		}

		return underlying.IsValueType && !Double.IsNaN(ToDouble(Activator.CreateInstance(underlying))) ? AxisKind.Linear : AxisKind.Band;
	}

	public static String Format(Object? value, String? format) {
		if (value is IFormattable formattable) {
			return formattable.ToString(format, CultureInfo.CurrentCulture);
		}

		return Convert.ToString(value, CultureInfo.CurrentCulture) ?? String.Empty;
	}
}
