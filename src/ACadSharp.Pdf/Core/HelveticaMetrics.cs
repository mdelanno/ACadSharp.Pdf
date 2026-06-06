namespace ACadSharp.Pdf.Core
{
	/// <summary>
	/// Glyph metrics for the standard Type1 font Helvetica.
	/// </summary>
	/// <remarks>
	/// The widths come from the Adobe Font Metrics (AFM) of Helvetica and are
	/// expressed in 1/1000 of the em size. They match the metrics a pdf viewer
	/// applies to the standard <c>/Helvetica</c> font, so they can be used to
	/// align text without embedding nor measuring the font on the host machine.
	/// </remarks>
	internal static class HelveticaMetrics
	{
		//Width fallback used for characters outside the tabulated range.
		private const int DEFAULT_WIDTH = 556;

		//Widths for the printable ASCII range, from space (32) to tilde (126).
		private static readonly int[] _widths =
		{
			278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
			556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
			1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
			667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
			333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
			556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584
		};

		/// <summary>
		/// Measures the width of a single line of text drawn with Helvetica.
		/// </summary>
		/// <param name="text">Text to measure.</param>
		/// <param name="fontSize">Font size, in the same units as the result.</param>
		/// <returns>The width of the text in the same units as <paramref name="fontSize"/>.</returns>
		public static double MeasureWidth(string text, double fontSize)
		{
			if (string.IsNullOrEmpty(text))
			{
				return 0;
			}

			int total = 0;
			foreach (char c in text)
			{
				int index = c - 32;
				total += (index >= 0 && index < _widths.Length) ? _widths[index] : DEFAULT_WIDTH;
			}

			return total / 1000d * fontSize;
		}
	}
}
