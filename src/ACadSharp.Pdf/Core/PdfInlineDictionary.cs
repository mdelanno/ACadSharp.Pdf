using System.Collections.Generic;
using System.Text;

namespace ACadSharp.Pdf.Core
{
	/// <summary>
	/// Dictionary written inline as a direct object (&lt;&lt; ... &gt;&gt;) instead of an
	/// indirect numbered object.
	/// </summary>
	public class PdfInlineDictionary : PdfItem
	{
		public Dictionary<string, PdfItem> Items { get; } = new();

		public override string GetPdfForm(PdfConfiguration configuration)
		{
			StringBuilder sb = new StringBuilder();

			sb.Append("<< ");
			foreach (KeyValuePair<string, PdfItem> item in this.Items)
			{
				sb.Append(item.Key);
				sb.Append(' ');
				sb.Append(item.Value.GetPdfForm(configuration));
				sb.Append(' ');
			}
			sb.Append(">>");

			return sb.ToString();
		}
	}
}
