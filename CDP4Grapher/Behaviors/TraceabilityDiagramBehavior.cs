// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TraceabilityDiagramBehavior.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Antoine Théate, Rowan de Voogt
//
//    This file is part of CDP4-COMET IME Community Edition.
//    The CDP4-COMET IME Community Edition is the Starion Concurrent Design Desktop Application and Excel Integration
//    compliant with ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The CDP4-COMET IME Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or any later version.
//
//    The CDP4-COMET IME Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//    GNU Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program. If not, see http://www.gnu.org/licenses/.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CDP4Grapher.Behaviors
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Security;
    using System.Text;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Media;
    using System.Windows.Media.Imaging;
    using System.Windows.Threading;

    using CDP4Composition.Navigation;

    using CDP4Grapher.Helpers;
    using CDP4Grapher.ViewModels;

    using CommonServiceLocator;

    using DevExpress.Diagram.Core;
    using DevExpress.Mvvm.UI.Interactivity;
    using DevExpress.Xpf.Diagram;

    /// <summary>
    /// The view side of the traceability diagram: it applies the Sugiyama automatic layout in the orientation selected
    /// on the <see cref="RelationshipTraceabilityViewModel"/> whenever the diagram items change, and exports the
    /// diagram to a file
    /// </summary>
    public class TraceabilityDiagramBehavior : Behavior<DiagramControl>, ITraceabilityDiagramBehavior
    {
        /// <summary>
        /// The resolution, in dpi, the diagram is laid out at on screen
        /// </summary>
        private const double LayoutDpi = 96;

        /// <summary>
        /// The resolution, in dpi, a raster export aims for.
        /// </summary>
        /// <remarks>
        /// Over three times the on-screen resolution, so the node text stays readable.
        /// </remarks>
        private const double RasterExportDpi = 300;

        /// <summary>
        /// The most pixels a raster export may hold, forty megapixels, which is about 160 MB of bitmap.
        /// </summary>
        private const double MaxRasterExportPixels = 40e6;

        /// <summary>
        /// The lowest OpenType weight that is exported as a bold SVG font weight
        /// </summary>
        private const int BoldOpenTypeWeight = 600;

        /// <summary>
        /// The quality a JPEG export is encoded at
        /// </summary>
        private const int JpegQuality = 95;

        /// <summary>
        /// The empty border, in device independent pixels, an export leaves around the diagram contents
        /// </summary>
        private const double Margin = 20;

        /// <summary>
        /// The length, in device independent pixels, of the arrow head of a connector
        /// </summary>
        private const double ArrowLength = 8;

        /// <summary>
        /// Half the width, in device independent pixels, of the arrow head of a connector
        /// </summary>
        private const double ArrowHalfWidth = 4;

        /// <summary>
        /// The slack, in device independent pixels, allowed when measuring a line against its arranged width
        /// </summary>
        private const double WrapWidthTolerance = 0.5;

        /// <summary>
        /// The colour a connector that carries no solid stroke of its own is drawn in
        /// </summary>
        private static readonly Color DefaultConnectorColor = Color.FromRgb(91, 155, 213);

        /// <summary>
        /// The scheduled layout pass, used both to coalesce the per-item <see cref="DiagramControl.ItemsChanged"/>
        /// events into a single layout pass and to abort that pass when the behavior detaches
        /// </summary>
        private DispatcherOperation layoutOperation;

        /// <summary>
        /// The on attached event handler
        /// </summary>
        protected override void OnAttached()
        {
            base.OnAttached();
            this.AssociatedObject.DataContextChanged += this.OnDataContextChanged;
            this.AssociatedObject.ItemsChanged += this.OnItemsChanged;
            this.OnDataContextChanged(this.AssociatedObject, default);
        }

        /// <summary>
        /// Unsubscribes event handlers when detaching
        /// </summary>
        protected override void OnDetaching()
        {
            // a layout pass queued by the last items change would run after the panel is gone
            this.layoutOperation?.Abort();
            this.layoutOperation = null;

            this.AssociatedObject.DataContextChanged -= this.OnDataContextChanged;
            this.AssociatedObject.ItemsChanged -= this.OnItemsChanged;

            if (this.AssociatedObject.DataContext is RelationshipTraceabilityViewModel viewModel)
            {
                viewModel.Behavior = null;
            }

            base.OnDetaching();
        }

        /// <summary>
        /// Applies the Sugiyama automatic layout in the orientation currently selected on the view-model and centers
        /// the page
        /// </summary>
        public void ApplyLayout()
        {
            if (this.AssociatedObject == null || !this.AssociatedObject.Items.OfType<DiagramContentItem>().Any())
            {
                return;
            }

            var direction = (this.AssociatedObject.DataContext as RelationshipTraceabilityViewModel)?.LayoutDirection ?? Direction.Down;

            this.AssociatedObject.ApplySugiyamaLayout(direction, this.AssociatedObject.Items);
            this.AssociatedObject.AlignPage(HorizontalAlignment.Center, VerticalAlignment.Center);
        }

        /// <summary>
        /// Exports the diagram to a file picked by the user
        /// </summary>
        /// <param name="format">The <see cref="DiagramExportFormat"/> to export to, PNG, JPEG or SVG</param>
        /// <exception cref="NotSupportedException">The format is none of PNG, JPEG and SVG</exception>
        public void Export(DiagramExportFormat format)
        {
            var openSaveFileDialogService = ServiceLocator.Current.GetInstance<IOpenSaveFileDialogService>();
            var extension = format.ToString().ToLower();
            var result = openSaveFileDialogService.GetSaveFileDialog($"RelationshipTraceability-{DateTime.Now:yyyy-MM-dd_HH-mm}", $".{extension}", $"{format} file(*.{extension}) | *.{extension}; ", "", 0);

            if (string.IsNullOrWhiteSpace(result))
            {
                return;
            }

            if (format == DiagramExportFormat.SVG)
            {
                // the built-in SVG export renders connectors but skips the templated node content, so the
                // resulting file shows arrows without boxes; write the SVG from the laid-out items instead
                System.IO.File.WriteAllText(result, this.BuildSvg());
                return;
            }

            // the bitmap is rendered before the file is opened, so a failure leaves no half written image behind
            var encoder = this.EncodeRaster(format);

            using (var writer = System.IO.File.Create(result))
            {
                encoder.Save(writer);
            }
        }

        /// <summary>
        /// Renders the diagram and loads it into the encoder of a raster format.
        /// </summary>
        /// <remarks>
        /// The bitmap is composed from the laid-out item visuals rather than handed to <c>ExportDiagram</c>, whose
        /// rasterizer drops the text of the node boxes furthest from the origin.
        /// </remarks>
        /// <param name="format">The <see cref="DiagramExportFormat"/> to encode, PNG or JPEG</param>
        /// <returns>The loaded encoder</returns>
        /// <exception cref="NotSupportedException">The format is neither PNG nor JPEG</exception>
        private BitmapEncoder EncodeRaster(DiagramExportFormat format)
        {
            BitmapEncoder encoder;

            switch (format)
            {
                case DiagramExportFormat.PNG:
                    encoder = new PngBitmapEncoder();
                    break;

                case DiagramExportFormat.JPEG:
                    encoder = new JpegBitmapEncoder { QualityLevel = JpegQuality };
                    break;

                default:
                    throw new NotSupportedException($"The traceability diagram cannot be exported as {format}.");
            }

            encoder.Frames.Add(BitmapFrame.Create(this.RenderToBitmap(this.ComputeExportBounds())));

            return encoder;
        }

        /// <summary>
        /// Renders the diagram into a bitmap covering the given area.
        /// </summary>
        /// <param name="bounds">The area of the diagram to render, margin included</param>
        /// <returns>The rendered bitmap</returns>
        private RenderTargetBitmap RenderToBitmap(Rect bounds)
        {
            var dpi = ComputeRasterExportDpi(bounds);
            var visual = new DrawingVisual();

            using (var context = visual.RenderOpen())
            {
                // JPEG has no transparency, so both formats get the white page the diagram shows
                context.DrawRectangle(Brushes.White, null, new Rect(0, 0, bounds.Width, bounds.Height));
                context.PushTransform(new TranslateTransform(-bounds.X, -bounds.Y));

                // the connectors are painted from their own visuals too, so their route, stroke and arrow heads are
                // the ones DevExpress draws on screen rather than a second interpretation of them
                foreach (var item in this.AssociatedObject.Items.OfType<DiagramItem>())
                {
                    DrawItem(context, item);
                }

                context.Pop();
            }

            // truncating rather than rounding up keeps the product of the two sides inside the pixel budget; the
            // pixel it can drop falls in the margin
            var scale = dpi / LayoutDpi;
            var bitmap = new RenderTargetBitmap(Math.Max(1, (int)(bounds.Width * scale)), Math.Max(1, (int)(bounds.Height * scale)), dpi, dpi, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            return bitmap;
        }

        /// <summary>
        /// Paints the rendered visual of one diagram item into the bitmap, at the place the diagram holds it.
        /// </summary>
        /// <remarks>
        /// Source and destination are both taken from the item's drawn bounds, which a stroke can carry outside
        /// its layout rectangle.
        /// </remarks>
        /// <param name="context">The drawing context of the bitmap</param>
        /// <param name="item">The diagram item to paint</param>
        private static void DrawItem(DrawingContext context, DiagramItem item)
        {
            var bounds = VisualTreeHelper.GetDescendantBounds(item);

            if (bounds.IsEmpty)
            {
                return;
            }

            var offset = ItemOffset(item);

            var brush = new VisualBrush(item)
            {
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top,
            };

            context.DrawRectangle(brush, null, new Rect(offset + (Vector)bounds.TopLeft, bounds.Size));
        }

        /// <summary>
        /// Gets the position of a diagram item in the coordinates the node positions are expressed in.
        /// </summary>
        /// <param name="item">The diagram item to locate</param>
        /// <returns>The position of the item</returns>
        private static Point ItemOffset(DiagramItem item)
        {
            if (item is DiagramContentItem contentItem)
            {
                return contentItem.Position;
            }

            // a connector carries no position of its own; the canvas it sits on shares the coordinates of the
            // node positions, so its offset on that canvas is its position
            var canvas = VisualTreeHelper.GetParent(item) as Visual;

            return canvas == null ? new Point(0, 0) : item.TransformToAncestor(canvas).Transform(new Point(0, 0));
        }

        /// <summary>
        /// Formats a colour as an SVG hexadecimal colour.
        /// </summary>
        /// <param name="color">The colour to format</param>
        /// <returns>The colour, in <c>#RRGGBB</c> notation</returns>
        private static string ToHex(Color color)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }

        /// <summary>
        /// Gets the colour a connector is stroked with on the diagram.
        /// </summary>
        /// <param name="connector">The connector to read, or null when the diagram holds none</param>
        /// <returns>The stroke colour, the theme default when the connector carries no solid stroke</returns>
        private static Color ConnectorStroke(DiagramConnector connector)
        {
            return (connector?.Stroke as SolidColorBrush)?.Color ?? DefaultConnectorColor;
        }

        /// <summary>
        /// Gets the points a connector runs through, in the true arrow direction of its relationship.
        /// </summary>
        /// <param name="connector">The connector to read</param>
        /// <returns>The points, and whether the connector carries an arrow head on its end</returns>
        private static (List<Point> Points, bool HasArrow) ConnectorGeometry(DiagramConnector connector)
        {
            var edge = (connector.Content ?? connector.DataContext) as TraceabilityEdgeViewModel;

            var points = new List<Point> { connector.ActualBeginPoint };
            points.AddRange(connector.Points);
            points.Add(connector.ActualEndPoint);

            if (edge != null && edge.IsReversed)
            {
                // draw in the true arrow direction, so the head lands on the right side
                points.Reverse();
            }

            return (points, !(edge != null && edge.IsUndirected));
        }

        /// <summary>
        /// Computes the area an export covers: the laid-out diagram plus the <see cref="Margin"/> around it.
        /// </summary>
        /// <returns>The area, a unit rectangle when the diagram holds nothing</returns>
        private Rect ComputeExportBounds()
        {
            var bounds = this.ComputeContentBounds();
            bounds = bounds.IsEmpty ? new Rect(0, 0, 1, 1) : bounds;
            bounds.Inflate(Margin, Margin);

            return bounds;
        }

        /// <summary>
        /// Computes the resolution a raster export is rendered at.
        /// </summary>
        /// <remarks>
        /// <see cref="RasterExportDpi"/>, lowered as far as needed to keep the bitmap within
        /// <see cref="MaxRasterExportPixels"/>, since a large graph would otherwise ask for one of several gigabytes.
        /// </remarks>
        /// <param name="bounds">The area the export covers</param>
        /// <returns>The resolution, in dpi</returns>
        private static double ComputeRasterExportDpi(Rect bounds)
        {
            var pixels = bounds.Width * bounds.Height;

            if (pixels <= 0)
            {
                return RasterExportDpi;
            }

            // the budget bounds the pixel count, so the scale it allows is the square root of the ratio
            var scale = Math.Min(RasterExportDpi / LayoutDpi, Math.Sqrt(MaxRasterExportPixels / pixels));

            return Math.Max(1, LayoutDpi * scale);
        }

        /// <summary>
        /// Computes the rectangle the laid-out diagram occupies.
        /// </summary>
        /// <remarks>
        /// The connectors are included, since a route that leaves the block of node boxes would otherwise fall
        /// outside the exported area.
        /// </remarks>
        /// <returns>The bounding rectangle, empty when the diagram holds nothing</returns>
        private Rect ComputeContentBounds()
        {
            var bounds = Rect.Empty;

            foreach (var item in this.AssociatedObject.Items.OfType<DiagramItem>())
            {
                var itemBounds = VisualTreeHelper.GetDescendantBounds(item);

                if (itemBounds.IsEmpty)
                {
                    continue;
                }

                itemBounds.Offset((Vector)ItemOffset(item));
                bounds.Union(itemBounds);
            }

            return bounds;
        }

        /// <summary>
        /// Gets the diagram items that carry a node of the traceability graph
        /// </summary>
        /// <returns>The node items</returns>
        private List<DiagramContentItem> NodeItems()
        {
            return this.AssociatedObject.Items.OfType<DiagramContentItem>().Where(x => x.Content is TraceabilityNodeViewModel).ToList();
        }

        /// <summary>
        /// Builds an SVG document from the laid-out diagram items: a rounded, level-tinted box per node carrying the
        /// same lines the item template shows for it, and a polyline per connector drawn in the true arrow direction
        /// of its relationship
        /// </summary>
        /// <returns>The SVG document</returns>
        private string BuildSvg()
        {
            var culture = CultureInfo.InvariantCulture;
            var nodeItems = this.NodeItems();
            var connectors = this.AssociatedObject.Items.OfType<DiagramConnector>().ToList();
            var contentBounds = this.ComputeContentBounds();

            var minX = contentBounds.IsEmpty ? 0 : contentBounds.Left;
            var minY = contentBounds.IsEmpty ? 0 : contentBounds.Top;
            var maxX = contentBounds.IsEmpty ? 1 : contentBounds.Right;
            var maxY = contentBounds.IsEmpty ? 1 : contentBounds.Bottom;

            var builder = new StringBuilder();

            builder.AppendLine(string.Format(culture, "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{0:0.##} {1:0.##} {2:0.##} {3:0.##}\" font-family=\"sans-serif\">", minX - Margin, minY - Margin, maxX - minX + (2 * Margin), maxY - minY + (2 * Margin)));
            builder.Append("<defs>");

            // an SVG marker carries its own fill, so each stroke the connectors use needs an arrow head of its own
            foreach (var stroke in connectors.Select(x => ToHex(ConnectorStroke(x))).Distinct())
            {
                builder.Append(string.Format(culture, "<marker id=\"arrow{0}\" viewBox=\"0 0 10 10\" refX=\"9\" refY=\"5\" markerWidth=\"{1:0.##}\" markerHeight=\"{2:0.##}\" orient=\"auto\"><path d=\"M 0 0 L 10 5 L 0 10 z\" fill=\"{3}\"/></marker>", stroke.TrimStart('#'), ArrowLength, 2 * ArrowHalfWidth, stroke));
            }

            builder.AppendLine("</defs>");

            foreach (var connector in connectors)
            {
                var geometry = ConnectorGeometry(connector);
                var pointList = string.Join(" ", geometry.Points.Select(p => string.Format(culture, "{0:0.##},{1:0.##}", p.X, p.Y)));
                var stroke = ToHex(ConnectorStroke(connector));
                var marker = geometry.HasArrow ? $" marker-end=\"url(#arrow{stroke.TrimStart('#')})\"" : string.Empty;

                builder.AppendLine(string.Format(culture, "<polyline points=\"{0}\" fill=\"none\" stroke=\"{1}\" stroke-width=\"{2:0.##}\"{3}/>", pointList, stroke, connector.StrokeThickness, marker));
            }

            foreach (var item in nodeItems)
            {
                var node = (TraceabilityNodeViewModel)item.Content;

                // the on-screen fill comes from the same converter, so the export cannot desync from the diagram
                var fill = TraceabilityLevelToBrushConverter.GetHexColor(node.Level);

                builder.AppendLine(string.Format(culture, "<rect x=\"{0:0.##}\" y=\"{1:0.##}\" width=\"{2:0.##}\" height=\"{3:0.##}\" rx=\"3\" fill=\"{4}\" stroke=\"dimgray\"/>", item.Position.X, item.Position.Y, item.ActualWidth, item.ActualHeight, fill));

                foreach (var block in VisualDescendants(item).OfType<TextBlock>().Where(x => x.Visibility == Visibility.Visible && x.ActualHeight > 0))
                {
                    AppendTextBlock(builder, culture, item, block);
                }
            }

            builder.AppendLine("</svg>");

            return builder.ToString();
        }

        /// <summary>
        /// Appends the SVG text elements of one laid-out <see cref="TextBlock"/> of a node box.
        /// </summary>
        /// <remarks>
        /// The font, size, style, colour and position are read off the rendered block rather than rebuilt from the
        /// item template, so the export cannot drift from the diagram when the template or the theme changes.
        /// </remarks>
        /// <param name="builder">The builder of the SVG document</param>
        /// <param name="culture">The culture the coordinates are formatted in</param>
        /// <param name="item">The node item the block belongs to</param>
        /// <param name="block">The rendered <see cref="TextBlock"/></param>
        private static void AppendTextBlock(StringBuilder builder, CultureInfo culture, DiagramContentItem item, TextBlock block)
        {
            var typeface = new Typeface(block.FontFamily, block.FontStyle, block.FontWeight, block.FontStretch);
            var lines = WrapText(block, typeface).ToList();

            if (lines.Count == 0)
            {
                return;
            }

            // spreading the measured height over the lines keeps them inside the box even where the wrap lands a line
            // short or long of the one the text block itself settled on
            var lineHeight = block.ActualHeight / lines.Count;
            var origin = block.TransformToAncestor(item).Transform(new Point(0, 0));
            var firstBaseline = block.BaselineOffset - ((lines.Count - 1) * lineHeight);
            var centerX = item.Position.X + origin.X + (block.ActualWidth / 2);

            var weight = block.FontWeight.ToOpenTypeWeight() >= BoldOpenTypeWeight ? " font-weight=\"bold\"" : string.Empty;
            var style = block.FontStyle == FontStyles.Normal ? string.Empty : " font-style=\"italic\"";
            var color = (block.Foreground as SolidColorBrush)?.Color ?? Colors.Black;

            for (var index = 0; index < lines.Count; index++)
            {
                // a blank line of a multi-paragraph definition still takes its slot, it just draws nothing
                if (lines[index].Length == 0)
                {
                    continue;
                }

                var baseline = item.Position.Y + origin.Y + firstBaseline + (index * lineHeight);

                builder.AppendLine(string.Format(
                    culture,
                    "<text x=\"{0:0.##}\" y=\"{1:0.##}\" font-family=\"{2}\" font-size=\"{3:0.##}\"{4}{5} fill=\"{6}\" text-anchor=\"middle\">{7}</text>",
                    centerX, baseline, SecurityElement.Escape(block.FontFamily.Source), block.FontSize, weight, style, ToHex(color), SecurityElement.Escape(lines[index])));
            }
        }

        /// <summary>
        /// Breaks the text of a block into the lines it occupies on screen, honouring the hard line breaks it contains
        /// and wrapping the rest at the width the block was arranged at, since an SVG text element does not wrap
        /// </summary>
        /// <param name="block">The rendered <see cref="TextBlock"/> whose text is broken into lines</param>
        /// <param name="typeface">The typeface the text is rendered in</param>
        /// <returns>The lines, empty when there is no text</returns>
        private static IEnumerable<string> WrapText(TextBlock block, Typeface typeface)
        {
            if (string.IsNullOrWhiteSpace(block.Text))
            {
                yield break;
            }

            if (block.TextWrapping == TextWrapping.NoWrap)
            {
                // a block that does not wrap keeps its text on one line however wide it measures
                yield return block.Text;

                yield break;
            }

            // measured the way the block was, so rounding cannot split a line the block itself kept whole
            var pixelsPerDip = VisualTreeHelper.GetDpi(block).PixelsPerDip;
            var maxWidth = block.ActualWidth + WrapWidthTolerance;

            foreach (var hardLine in block.Text.Split('\n'))
            {
                var line = new StringBuilder();

                foreach (var word in hardLine.Trim('\r').Split(' '))
                {
                    if (line.Length > 0 && Measure($"{line} {word}", typeface, block.FontSize, pixelsPerDip) > maxWidth)
                    {
                        yield return line.ToString();
                        line.Clear();
                    }

                    line.Append(line.Length == 0 ? word : $" {word}");
                }

                yield return line.ToString();
            }
        }

        /// <summary>
        /// Measures the rendered width of a piece of text
        /// </summary>
        /// <param name="text">The text to measure</param>
        /// <param name="typeface">The typeface the text is rendered in</param>
        /// <param name="fontSize">The font size the text is rendered at</param>
        /// <param name="pixelsPerDip">The scale of the display the text is rendered on</param>
        /// <returns>The width in device independent pixels</returns>
        private static double Measure(string text, Typeface typeface, double fontSize, double pixelsPerDip)
        {
            return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, fontSize, Brushes.Black, pixelsPerDip).Width;
        }

        /// <summary>
        /// Enumerates the visual tree below an element, depth first
        /// </summary>
        /// <param name="root">The element to enumerate below</param>
        /// <returns>The descendants of the element</returns>
        private static IEnumerable<DependencyObject> VisualDescendants(DependencyObject root)
        {
            var count = VisualTreeHelper.GetChildrenCount(root);

            for (var index = 0; index < count; index++)
            {
                var child = VisualTreeHelper.GetChild(root, index);

                yield return child;

                foreach (var descendant in VisualDescendants(child))
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// Injects this behavior into the view-model when the data context arrives
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="e">The event arguments</param>
        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // a reused panel keeps the old view-model alive; leaving this behavior on it would let it drive a diagram
            // that no longer shows its graph
            if (e.OldValue is RelationshipTraceabilityViewModel previousViewModel)
            {
                previousViewModel.Behavior = null;
            }

            if (this.AssociatedObject.DataContext is RelationshipTraceabilityViewModel viewModel)
            {
                viewModel.Behavior = this;
            }
        }

        /// <summary>
        /// Schedules a single layout pass after the diagram items changed
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="e">The event arguments</param>
        private void OnItemsChanged(object sender, DiagramItemsChangedEventArgs e)
        {
            if (e.Item is DiagramItem item)
            {
                item.CanDelete = false;
            }

            if (e.Item is DiagramConnector connector && (connector.Content ?? connector.DataContext) is TraceabilityEdgeViewModel edge)
            {
                // the connector runs in traversal-level order for the layout; the arrow head marks the true
                // direction of the relationship, or no head at all for an undirected multi-relationship
                connector.BeginArrow = edge.IsReversed && !edge.IsUndirected ? ArrowDescriptions.Filled90 : null;
                connector.EndArrow = edge.IsReversed || edge.IsUndirected ? null : ArrowDescriptions.Filled90;

                // the connectors are not templated, so the hover text is set on the item itself
                connector.ToolTip = edge.ToolTip;
            }

            if (this.layoutOperation != null)
            {
                return;
            }

            this.layoutOperation = this.AssociatedObject.Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    this.layoutOperation = null;
                    this.ApplyLayout();
                }),
                DispatcherPriority.Background);
        }
    }
}
