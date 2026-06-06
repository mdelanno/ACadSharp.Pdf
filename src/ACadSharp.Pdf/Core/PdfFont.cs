namespace ACadSharp.Pdf.Core
{
	/// <summary>
	/// Font resource declared in a page's resource dictionary.
	/// </summary>
	/// <remarks>
	/// Only the standard 14 Type1 fonts are currently supported; they are always
	/// available in a pdf viewer and do not need to be embedded.
	/// </remarks>
	public class PdfFont : PdfInlineDictionary
	{
		/// <summary>
		/// Default resource name used to reference the font in a content stream.
		/// </summary>
		public const string DefaultResourceName = "/F1";

		/// <summary>
		/// Resource name used to reference this font in a content stream (e.g. "/F1").
		/// </summary>
		public string ResourceName { get; }

		public PdfFont(string resourceName, string baseFont)
		{
			this.ResourceName = resourceName;

			this.Items.Add("/Type", new PdfName("/Font"));
			this.Items.Add("/Subtype", new PdfName("/Type1"));
			this.Items.Add("/BaseFont", new PdfName(baseFont));
			this.Items.Add("/Encoding", new PdfName("/WinAnsiEncoding"));
		}
	}
}
