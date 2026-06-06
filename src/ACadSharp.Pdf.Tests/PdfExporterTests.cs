using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Pdf.Core;
using CSMath;
using System.Globalization;
using System.IO;
using System.Text;
using Xunit;
using Xunit.Abstractions;

namespace ACadSharp.Pdf.Tests
{
	public class PdfExporterTests
	{
		public static CadDocument Document { get; }

		public static readonly TheoryData<string> LayoutNames = new();

		private readonly ITestOutputHelper _output;

		static PdfExporterTests()
		{
			Document = TestUtils.GetDocument();

			foreach (var item in Document.Layouts)
			{
				if (!item.IsPaperSpace)
				{
					continue;
				}

				LayoutNames.Add(item.Name);
			}
		}

		public PdfExporterTests(ITestOutputHelper output)
		{
			this._output = output;
		}

		[Fact]
		public void AddBlockTest()
		{
			string filename = Path.Combine(TestVariables.OutputSamplesFolder, "my_block.pdf");
			CadDocument doc = TestUtils.GetDocument();

			PdfExporter exporter = this.getPdfExporter(filename);
			exporter.Add(doc.BlockRecords["my_block"]);
			exporter.Close();
		}

		[Fact]
		public void AddModelSpaceTest()
		{
			string filename = Path.Combine(TestVariables.OutputSamplesFolder, "model.pdf");
			CadDocument doc = TestUtils.GetDocument();

			PdfExporter exporter = this.getPdfExporter(filename);
			exporter.AddModelSpace(doc);
			exporter.Close();
		}

		[Fact]
		public void FontResourceTest()
		{
			CadDocument doc = new CadDocument();
			doc.Entities.Add(new TextEntity() { Value = "Text", Height = 2.5 });

			string content;
			using (MemoryStream stream = new MemoryStream())
			{
				PdfExporter exporter = new PdfExporter(stream);
				exporter.AddModelSpace(doc);
				exporter.Close();

				content = Encoding.ASCII.GetString(stream.ToArray());
			}

			//The font referenced in the content stream must be declared as a page
			//resource so viewers do not fall back to an arbitrary substitute font.
			Assert.Contains("/Resources", content);
			Assert.Contains($"{PdfFont.DefaultResourceName} <<", content);
			Assert.Contains("/BaseFont /Helvetica", content);
		}

		[Fact]
		public void TextRotationTest()
		{
			CadDocument doc = new CadDocument();
			//A 90 degrees rotation produces the text matrix "0 1 -1 0 x y Tm".
			doc.Entities.Add(new TextEntity() { Value = "Text", Height = 2.5, Rotation = System.Math.PI / 2 });

			string content;
			using (MemoryStream stream = new MemoryStream())
			{
				PdfExporter exporter = new PdfExporter(stream);
				exporter.AddModelSpace(doc);
				exporter.Close();

				content = Encoding.ASCII.GetString(stream.ToArray());
			}

			//The text rotation must be written as a text matrix (Tm).
			Assert.Contains("0 1 -1 0", content);
			Assert.Contains("Tm", content);
		}

		[Fact]
		public void RightJustifiedTextIsShiftedLeftTest()
		{
			CultureInfo previousCulture = CultureInfo.CurrentCulture;

			try
			{
				//Parse the generated coordinates with a fixed decimal separator.
				CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

				CadDocument doc = new CadDocument();
				doc.Entities.Add(new TextEntity() { Value = "WWWW", Height = 2.5, HorizontalAlignment = TextHorizontalAlignment.Left, InsertPoint = new XYZ(100, 50, 0) });
				doc.Entities.Add(new TextEntity() { Value = "WWWW", Height = 2.5, HorizontalAlignment = TextHorizontalAlignment.Right, AlignmentPoint = new XYZ(100, 50, 0) });

				string content;
				using (MemoryStream stream = new MemoryStream())
				{
					PdfExporter exporter = new PdfExporter(stream);
					exporter.AddModelSpace(doc);
					exporter.Close();

					content = Encoding.ASCII.GetString(stream.ToArray());
				}

				double leftX = double.NaN;
				double rightX = double.NaN;
				int count = 0;
				foreach (string raw in content.Split('\n'))
				{
					string textLine = raw.Trim();
					if (!textLine.EndsWith(PdfKey.TextMatrix))
					{
						continue;
					}

					double x = double.Parse(textLine.Split(' ')[4], CultureInfo.InvariantCulture);
					if (count == 0)
					{
						leftX = x;
					}
					else
					{
						rightX = x;
					}

					count++;
				}

				//The right justified text ends at the alignment point, so it starts
				//further left than the left justified text placed at the same point.
				Assert.Equal(2, count);
				Assert.True(rightX < leftX);
			}
			finally
			{
				CultureInfo.CurrentCulture = previousCulture;
			}
		}

		[Theory]
		[MemberData(nameof(LayoutNames))]
		public void WriteLayouts(string name)
		{
			string filename = Path.Combine(TestVariables.OutputSamplesFolder, $"{name}.pdf");
			var layout = Document.Layouts[name];

			PdfExporter exporter = this.getPdfExporter(filename);
			exporter.Add(layout);
			exporter.Close();
		}

		private PdfExporter getPdfExporter(string path)
		{
			PdfExporter exporter = new PdfExporter(path);

			exporter.Configuration.OnNotification += this.onNotification;

			return exporter;
		}

		private void onNotification(object sender, NotificationEventArgs e)
		{
			this._output.WriteLine(e.Message);
		}
	}
}