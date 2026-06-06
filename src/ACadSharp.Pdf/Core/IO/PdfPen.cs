using ACadSharp.Entities;
using ACadSharp.Extensions;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Pdf.Extensions;
using ACadSharp.Tables;
using CSMath;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

#if NETFRAMEWORK
using CSUtilities.Extensions;
#endif

namespace ACadSharp.Pdf.Core.IO
{
	internal class PdfPen
	{
		public double DenominatorScale { get { return this._layout.DenominatorScale; } }

		public PlotPaperUnits PaperUnits { get { return this._layout.PaperUnits; } }

		// The κ (kappa) for drawing a circle or an ellipse with four Bézier splines, specifying the
		// distance of the influence point from the starting or end point of a spline.
		// Petzold: 4/3 * tan(α / 4)
		// κ := 4/3 * (1 - cos(-π/4)) / sin(π/4)) <=> 4/3 * (sqrt(2) - 1) <=> 4/3 * tan(π/8)
		// ReSharper disable once InconsistentNaming
		public const double κ = 0.5522847498307933984022516322796;

		private readonly PdfConfiguration _configuration;

		private readonly Layout _layout;

		private readonly StringBuilder _sb = new();

		public PdfPen(Layout layout, PdfConfiguration configuration)
		{
			this._layout = layout;
			this._configuration = configuration;
		}

		public void DrawEntity(Entity entity)
		{
			this.DrawEntity(entity, new Transform());
		}

		public void DrawEntity(Entity entity, Transform transform)
		{
			this.writeEntityHeader(entity);

			this.applyStyle(entity);

			switch (entity)
			{
				case Arc arc:
					this.drawArc(arc, transform);
					break;
				case Circle circle:
					this.drawCircle(circle, transform);
					break;
				case Ellipse ellipse:
					this.drawEllpise(ellipse, transform);
					break;
				case Line line:
					this.drawLine(line, transform);
					break;
				case Point point:
					this.drawPoint(point, transform);
					break;
				case IPolyline polyline:
					this.drawPolyline(polyline, transform);
					break;
				case IText text:
					this.drawText(text, transform);
					break;
				case Viewport viewport:
					this.drawViewport(viewport);
					break;
				default:
					this._configuration.Notify($"[{entity.SubclassMarker}] Drawing not implemented.", NotificationType.NotImplemented);
					break;
			}

			this.writeEntityEnd(entity);
		}

		public override string ToString()
		{
			return _sb.ToString();
		}

		private void appendArray(string key, params double[] arr)
		{
			this._sb.AppendJoin(" ", arr.Select(d => this.toPdfDouble(d)));
			this._sb.AppendLine($" {key}");
		}

		private void appendPath(params XY[] vertices)
		{
			this.appendXY(vertices[0], PdfKey.BeginPath);

			for (int i = 1; vertices.Length > i; i++)
			{
				this.appendXY(vertices[i], PdfKey.Line);
			}

			this.appendXY(vertices[vertices.Length - 1], PdfKey.Stroke);
		}

		private void appendXY(double x, double y, string key)
		{
			this._sb.AppendLine($"{this.toPdfDouble(x)} {this.toPdfDouble(y)} {key}");
		}

		private void appendXY(IVector value, string key)
		{
			this.appendXY(value[0], value[1], key);
		}

		private void applyStyle(Entity entity)
		{
			LineWeightType lw = entity.GetActiveLineWeightType();
			double lwValue = lw.GetLineWeightValue();
			this._sb.AppendLine($"{lwValue.ToPdfUnit(PdfUnitType.Millimeter)} {PdfKey.LineWidth}");

			Color color = entity.GetActiveColor();

			if (color.Index == 7)
			{
				color = new Color(0, 0, 0);
			}

			this._sb.AppendLine(color.ToPdfString());

			LineType lt = entity.GetActiveLineType();
			if (this.drawableLineType(lt))
			{
				this.writeDashes(entity.GetActiveLineType(), lwValue.ToPdfUnit(PdfUnitType.Millimeter));
			}
			else
			{
				this._sb.AppendLine("[] 0 d");
			}
		}

		private void writeDashes(LineType lineType, double pointSize)
		{
			StringBuilder sb = new StringBuilder();
			sb.Append("[");
			foreach (LineType.Segment segment in lineType.Segments)
			{
				if (segment.IsPoint)
				{
					sb.Append(toPdfDouble(pointSize));
				}
				else
				{
					sb.Append(toPdfDouble(Math.Abs(segment.Length)));
				}

				sb.Append(' ');
			}

			this._sb.AppendLine($"{sb.ToString().Trim()}] 0 d");
		}

		private bool drawableLineType(LineType lineType)
		{
			return lineType.IsComplex && !lineType.HasShapes;
		}

		private void drawArc(Arc arc, Transform transform)
		{
			XY[] vertices = arc.PolygonalVertexes(this._configuration.ArcPrecision)
				.Select(v => transform.ApplyTransform(v))
				.Select(v => v.Convert<XY>())
				.ToArray();

			this.appendPath(vertices);
		}

		private void drawCircle(Circle circle, Transform transform)
		{
			BoundingBox rect = circle.GetBoundingBox();

			var min = transform.ApplyTransform(rect.Min);

			double δx = transform.Scale.X * circle.Radius;
			double δy = transform.Scale.Y * circle.Radius;

			double fx = δx * κ;
			double fy = δy * κ;
			double x0 = min.X + δx;
			double y0 = min.Y + δy;

			this.appendXY(x0 + δx, y0, PdfKey.BeginPath);
			this.appendArray(PdfKey.Arc, x0 + δx, y0 + fy, x0 + fx, y0 + δy, x0, y0 + δy);
			this.appendArray(PdfKey.Arc, x0 - fx, y0 + δy, x0 - δx, y0 + fy, x0 - δx, y0);
			this.appendArray(PdfKey.Arc, x0 - δx, y0 - fy, x0 - fx, y0 - δy, x0, y0 - δy);
			this.appendArray(PdfKey.Arc, x0 + fx, y0 - δy, x0 + δx, y0 - fy, x0 + δx, y0);
			this._sb.AppendLine($"h {PdfKey.Stroke}");
		}

		private void drawEllpise(Ellipse ellipse, Transform transform)
		{
			XY[] vertices = ellipse.PolygonalVertexes(this._configuration.ArcPrecision)
				.Select(v => transform.ApplyTransform(v))
				.Select(v => v.Convert<XY>())
				.ToArray();

			this.appendPath(vertices);
		}

		private void drawLine(Line line, Transform transform)
		{
			this.appendXY(transform.ApplyTransform(line.StartPoint), PdfKey.BeginPath);
			this.appendXY(transform.ApplyTransform(line.EndPoint), PdfKey.Line);

			this._sb.AppendLine(PdfKey.Stroke);
		}

		private void drawPoint(Point point, Transform transform)
		{
			double diff = this._configuration.DotSize / 2;
			XYZ p = transform.ApplyTransform(point.Location) - new XYZ(diff);

			this._sb.AppendLine($"{this.toPdfDouble(p.X)} {this.toPdfDouble(p.Y)} {this.toPdfDouble(this._configuration.DotSize)} {this.toPdfDouble(this._configuration.DotSize)} re");
			this._sb.AppendLine($"F");
		}

		private void drawPolyline(IPolyline polyline, Transform transform)
		{
			IEnumerable<XYZ> vertices = polyline.GetPoints<XYZ>(this._configuration.ArcPrecision)
				.Select(v => v = transform.ApplyTransform(v));

			this.appendXY(vertices.First(), PdfKey.BeginPath);

			for (int i = 1; vertices.Count() > i; i++)
			{
				this.appendXY(vertices.ElementAt(i), PdfKey.Line);
			}

			if (polyline.IsClosed)
			{
				this.appendXY(vertices.Last(), PdfKey.Line);
				this.appendXY(vertices.First(), PdfKey.Line);
			}
			else
			{
				this.appendXY(vertices.Last(), PdfKey.Line);
			}

			this._sb.AppendLine(PdfKey.Stroke);
		}

		private void drawText(IText text, Transform transform)
		{
			string[] lines = this.getTextLines(text);
			XYZ anchor = transform.ApplyTransform(this.getAnchorPoint(text));
			double cos = Math.Cos(text.Rotation);
			double sin = Math.Sin(text.Rotation);

			this._sb.AppendLine(PdfKey.BasicTextStart);

			//Font resource declared in the page's resource dictionary (see PdfPage).
			this._sb.AppendLine($"{PdfFont.DefaultResourceName} {this.toPdfDouble(text.Height)} {PdfKey.TypeFont}");

			for (int i = 0; i < lines.Length; i++)
			{
				string line = lines[i];

				//Offset of the line baseline relative to the anchor, in text space:
				//dx applies the horizontal justification, dy stacks the lines and
				//applies the vertical justification.
				double dx = this.getHorizontalOffset(text, HelveticaMetrics.MeasureWidth(line, text.Height));
				double dy = this.getVerticalOffset(text, i, lines.Length);

				//Rotate the offset and place the line with a text matrix.
				double x = anchor.X + dx * cos - dy * sin;
				double y = anchor.Y + dx * sin + dy * cos;

				this._sb.AppendLine($"{this.toPdfMatrixValue(cos)} {this.toPdfMatrixValue(sin)} {this.toPdfMatrixValue(-sin)} {this.toPdfMatrixValue(cos)} {this.toPdfDouble(x)} {this.toPdfDouble(y)} {PdfKey.TextMatrix}");
				this._sb.AppendLine($"({line}) {PdfKey.TextString}");
			}

			this._sb.AppendLine(PdfKey.BasicTextEnd);
		}

		private string[] getTextLines(IText text)
		{
			if (text is MText mtext)
			{
				return mtext.GetTextLines();
			}

			return new string[] { text.Value };
		}

		private XYZ getAnchorPoint(IText text)
		{
			//For a single line text the alignment point is meaningful only when the
			//justification is not left/baseline; otherwise the insertion point is used.
			if (text is TextEntity entity
				&& (entity.HorizontalAlignment != TextHorizontalAlignment.Left
					|| entity.VerticalAlignment != TextVerticalAlignmentType.Baseline))
			{
				return entity.AlignmentPoint;
			}

			return text.InsertPoint;
		}

		private double getHorizontalOffset(IText text, double lineWidth)
		{
			switch (text)
			{
				case TextEntity entity:
					switch (entity.HorizontalAlignment)
					{
						case TextHorizontalAlignment.Center:
						case TextHorizontalAlignment.Middle:
							return -lineWidth / 2;
						case TextHorizontalAlignment.Right:
							return -lineWidth;
						default:
							return 0;
					}
				case MText mtext:
					//Horizontal part of the attachment point: 0 left, 1 center, 2 right.
					switch (((int)mtext.AttachmentPoint - 1) % 3)
					{
						case 1:
							return -lineWidth / 2;
						case 2:
							return -lineWidth;
						default:
							return 0;
					}
				default:
					return 0;
			}
		}

		private double getVerticalOffset(IText text, int lineIndex, int lineCount)
		{
			double height = text.Height;

			switch (text)
			{
				case TextEntity entity:
					switch (entity.VerticalAlignment)
					{
						case TextVerticalAlignmentType.Top:
							return -height;
						case TextVerticalAlignmentType.Middle:
							return -height / 2;
						default:
							return 0;
					}
				case MText mtext:
					//Vertical part of the attachment point: 0 top, 1 middle, 2 bottom.
					switch (((int)mtext.AttachmentPoint - 1) / 3)
					{
						case 1:
							return lineCount * height / 2 - (lineIndex + 1) * height;
						case 2:
							return (lineCount - 1 - lineIndex) * height;
						default:
							return -(lineIndex + 1) * height;
					}
				default:
					return -(lineIndex + 1) * height;
			}
		}

		private void drawViewport(Viewport viewport)
		{
			BoundingBox box = viewport.GetBoundingBox();

			this.appendXY(box.Min, PdfKey.BeginPath);
			this.appendXY(box.Max, PdfKey.Line);
			this._sb.AppendLine(PdfKey.Stroke);

			//Draw rectangle
			this.appendArray(PdfKey.Rectangle, box.Min.X, box.Min.Y, box.Width, box.Height);
			this._sb.AppendLine(PdfKey.Stroke);

			//Limit viewport view
			this._sb.AppendLine(PdfKey.StackStart);

			this.appendArray(PdfKey.Rectangle, box.Min.X, box.Min.Y, box.Width, box.Height);
			this._sb.AppendLine("W n");

			var modelBox = viewport.GetModelBoundingBox();

			var df = modelBox.Min * viewport.ScaleFactor;

			Transform transform = new Transform();
			transform.Translation = box.Min - df;
			transform.Scale = new XYZ(viewport.ScaleFactor);

			foreach (Entity e in viewport.SelectEntities())
			{
				this.DrawEntity(e, transform);
			}

			this._sb.AppendLine(PdfKey.StackEnd);
		}

		private string toPdfDouble(double value)
		{
			return (value / this.DenominatorScale).ToPdfUnit(this.PaperUnits).ToString(this._configuration.DecimalFormat);
		}

		private string toPdfMatrixValue(double value)
		{
			//Dimensionless matrix coefficients must not be scaled nor unit-converted.
			return value.ToString(this._configuration.DecimalFormat, CultureInfo.InvariantCulture);
		}

		private void writeEntityEnd(Entity entity)
		{
			_sb.AppendLine(PdfKey.CommentSeparator);
		}

		private void writeEntityHeader(Entity entity)
		{
			_sb.AppendLine($"% {entity.ObjectName} | {entity.Handle}");
		}
	}
}