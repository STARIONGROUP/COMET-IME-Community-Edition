// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TraceabilityDiagramBehaviorTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Grapher.Tests.Behaviors
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Media;
    using System.Windows.Media.Imaging;

    using CDP4Common.CommonData;

    using CDP4Composition.Navigation;

    using CDP4Grapher.Behaviors;
    using CDP4Grapher.Helpers;
    using CDP4Grapher.ViewModels;
    using CDP4Grapher.Views;

    using CommonServiceLocator;

    using DevExpress.Diagram.Core;
    using DevExpress.Mvvm.UI.Interactivity;
    using DevExpress.Xpf.Diagram;

    using Moq;

    using NUnit.Framework;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class TraceabilityDiagramBehaviorTestFixture
    {
        private static readonly Size ViewSize = new Size(1200, 800);

        // mirrors MaxRasterExportPixels and Margin in TraceabilityDiagramBehavior
        private const double MaxRasterExportPixels = 40e6;

        private const double ExportMargin = 20;

        private RelationshipTraceability view;
        private TraceabilityDiagramBehavior behavior;
        private TraceabilityDiagramControl diagramControl;
        private DataTemplate itemTemplate;
        private Mock<IOpenSaveFileDialogService> saveFileDialogService;
        private string exportPath;
        private CDP4Common.EngineeringModelData.ElementDefinition elementDefinition;

        [SetUp]
        public void Setup()
        {
            this.elementDefinition = new CDP4Common.EngineeringModelData.ElementDefinition(Guid.NewGuid(), null, new Uri("http://test.com"))
            {
                Name = "the element name",
                ShortName = "THE_SHORTNAME"
            };

            this.SetDefinition("the definition content");

            this.exportPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.svg");

            this.saveFileDialogService = new Mock<IOpenSaveFileDialogService>();

            this.saveFileDialogService
                .Setup(x => x.GetSaveFileDialog(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Returns(() => this.exportPath);

            var serviceLocator = new Mock<IServiceLocator>();
            serviceLocator.Setup(x => x.GetInstance<IOpenSaveFileDialogService>()).Returns(this.saveFileDialogService.Object);
            ServiceLocator.SetLocatorProvider(() => serviceLocator.Object);

            // the export reads the rendered node boxes back, so the test drives the real view, the real behavior and
            // the real item template rather than a stand-in
            this.view = new RelationshipTraceability(true);
            this.Layout();

            this.diagramControl = VisualDescendants(this.view).OfType<TraceabilityDiagramControl>().Single();
            var behaviors = Interaction.GetBehaviors(this.diagramControl);
            this.behavior = behaviors.OfType<TraceabilityDiagramBehavior>().Single();
            this.itemTemplate = behaviors.OfType<DiagramDataBindingBehavior>().Single().ItemTemplate;
        }

        [TearDown]
        public void Destroy()
        {
            // a layout pass queued by the last items change would otherwise outlive the test
            this.behavior?.Detach();
            ServiceLocator.SetLocatorProvider(null);

            if (File.Exists(this.exportPath))
            {
                File.Delete(this.exportPath);
            }
        }

        [Test]
        public void VerifyThatTheSvgExportShowsOnlyTheConfiguredLines()
        {
            this.AddNode(new NodeDisplayOptions { ShowClassKind = true, ShowShortName = true, ShowName = true, ShowDefinition = true });

            var svg = this.ExportSvg();

            Assert.That(svg, Does.Contain("ElementDefinition"));
            Assert.That(svg, Does.Contain("THE_SHORTNAME"));
            Assert.That(svg, Does.Contain("the element name"));
            Assert.That(svg, Does.Contain("the definition content"));

            this.diagramControl.Items.Clear();
            this.AddNode(new NodeDisplayOptions { ShowClassKind = false, ShowShortName = true, ShowName = false, ShowDefinition = false });

            svg = this.ExportSvg();

            Assert.That(svg, Does.Not.Contain("ElementDefinition"));
            Assert.That(svg, Does.Contain("THE_SHORTNAME"));
            Assert.That(svg, Does.Not.Contain("the element name"));
            Assert.That(svg, Does.Not.Contain("the definition content"));
        }

        [Test]
        public void VerifyThatTheSvgTextMatchesTheRenderedNodeBox()
        {
            this.AddNode(new NodeDisplayOptions { ShowClassKind = true, ShowShortName = true, ShowName = true, ShowDefinition = true });

            var item = this.diagramControl.Items.OfType<DiagramContentItem>().Single();
            var blocks = VisualDescendants(item).OfType<TextBlock>().Where(x => x.Visibility == Visibility.Visible).ToList();
            var svg = this.ExportSvg();

            // the font, size and colour come off the rendered blocks, so a themed font is carried into the export
            foreach (var block in blocks)
            {
                var color = ((SolidColorBrush)block.Foreground).Color;

                Assert.That(svg, Does.Contain($"font-family=\"{block.FontFamily.Source}\""));
                Assert.That(svg, Does.Contain($"fill=\"#{color.R:X2}{color.G:X2}{color.B:X2}\""));
            }

            // every baseline sits inside the box the export drew for the node
            foreach (var baseline in BaselinesOf(svg))
            {
                Assert.That(baseline, Is.GreaterThan(item.Position.Y).And.LessThanOrEqualTo(item.Position.Y + item.ActualHeight));
            }
        }

        [Test]
        public void VerifyThatEveryBaselineStaysWithinTheBlockThatCarriesIt()
        {
            // only a wrapping block exposes baselines placed from the wrong end of their block
            this.SetDefinition("a definition long enough to wrap over three separate lines inside the node box of the diagram");
            this.AddNode(new NodeDisplayOptions { ShowClassKind = true, ShowShortName = true, ShowName = true, ShowDefinition = true });

            var item = this.diagramControl.Items.OfType<DiagramContentItem>().Single();

            var spans = VisualDescendants(item)
                .OfType<TextBlock>()
                .Where(x => x.Visibility == Visibility.Visible && x.ActualHeight > 0)
                .Select(x => new
                {
                    Top = item.Position.Y + x.TransformToAncestor(item).Transform(new Point(0, 0)).Y,
                    Bottom = item.Position.Y + x.TransformToAncestor(item).Transform(new Point(0, 0)).Y + x.ActualHeight
                })
                .ToList();

            var baselines = BaselinesOf(this.ExportSvg());

            // one block per shown line of the node: class kind, short name, name and definition
            Assert.That(spans.Count, Is.EqualTo(4));
            Assert.That(baselines.Count, Is.GreaterThan(spans.Count));
            Assert.That(baselines, Is.Ordered);

            foreach (var baseline in baselines)
            {
                Assert.That(spans.Any(x => baseline > x.Top && baseline <= x.Bottom), Is.True, $"baseline {baseline} falls outside every text block");
            }

            // each block carries at least its own first line
            foreach (var span in spans)
            {
                Assert.That(baselines.Any(x => x > span.Top && x <= span.Bottom), Is.True, $"no baseline inside the block at {span.Top}");
            }
        }

        [Test]
        public void VerifyThatHardLineBreaksAndWrappingBecomeSeparateSvgTextElements()
        {
            this.SetDefinition("first paragraph\n\nsecond paragraph that is long enough to wrap onto another line of the node box");
            this.AddNode(new NodeDisplayOptions { ShowClassKind = false, ShowShortName = false, ShowName = false, ShowDefinition = true });

            var svg = this.ExportSvg();

            Assert.That(svg, Does.Contain(">first paragraph<"));
            Assert.That(BaselinesOf(svg).Count, Is.GreaterThan(2));

            // a hard break inside the definition must end the text element, not sit inside it where SVG collapses it
            foreach (var line in svg.Split('\n').Where(x => x.StartsWith("<text ")))
            {
                Assert.That(line.TrimEnd('\r'), Does.EndWith("</text>"));
            }
        }

        [Test]
        public void VerifyThatTheRasterExportIsRenderedAboveScreenResolution()
        {
            this.exportPath = Path.ChangeExtension(this.exportPath, ".png");
            this.AddNode(new NodeDisplayOptions { ShowClassKind = true, ShowShortName = true, ShowName = true, ShowDefinition = true });

            var item = this.diagramControl.Items.OfType<DiagramContentItem>().Single();

            this.behavior.Export(DiagramExportFormat.PNG);

            var exported = File.ReadAllBytes(this.exportPath);
            var width = ReadBigEndianInt32(exported, 16);
            var height = ReadBigEndianInt32(exported, 20);

            // the diagram is laid out at 96 dpi, so a bitmap that merely matches the laid-out size is the blurred
            // screen rendering the old 72 dpi export produced
            Assert.That(width / (item.ActualWidth + (2 * ExportMargin)), Is.GreaterThan(2));
            Assert.That(height / (item.ActualHeight + (2 * ExportMargin)), Is.GreaterThan(2));
            Assert.That((double)width * height, Is.LessThanOrEqualTo(MaxRasterExportPixels));
        }

        [Test]
        public void VerifyThatAHugeDiagramIsExportedWithinThePixelBudget()
        {
            this.exportPath = Path.ChangeExtension(this.exportPath, ".png");

            var options = new NodeDisplayOptions();
            this.AddNode(options, new Point(0, 0));
            this.AddNode(options, new Point(30000, 20000));

            this.behavior.Export(DiagramExportFormat.PNG);

            var exported = File.ReadAllBytes(this.exportPath);
            var width = (double)ReadBigEndianInt32(exported, 16);
            var height = (double)ReadBigEndianInt32(exported, 20);

            // without the budget this graph would ask for a bitmap of several gigabytes
            Assert.That(width * height, Is.LessThanOrEqualTo(MaxRasterExportPixels));
            Assert.That(width, Is.GreaterThan(0));
            Assert.That(height, Is.GreaterThan(0));
        }

        [Test]
        public void VerifyThatAnUnsupportedRasterFormatIsRejected()
        {
            this.exportPath = Path.ChangeExtension(this.exportPath, ".bmp");
            this.AddNode(new NodeDisplayOptions());

            Assert.That(() => this.behavior.Export(DiagramExportFormat.BMP), Throws.TypeOf<NotSupportedException>());
            Assert.That(File.Exists(this.exportPath), Is.False);
        }

        [Test]
        public void VerifyThatANodeFarFromTheOriginKeepsItsTextInARasterExport()
        {
            this.exportPath = Path.ChangeExtension(this.exportPath, ".png");

            var options = new NodeDisplayOptions { ShowClassKind = true, ShowShortName = true, ShowName = true, ShowDefinition = true };
            var near = this.AddNode(options, new Point(0, 0));
            var far = this.AddNode(options, new Point(4000, 0));

            this.behavior.Export(DiagramExportFormat.PNG);

            using (var stream = File.OpenRead(this.exportPath))
            {
                var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                var scale = frame.PixelWidth / (far.Position.X + far.ActualWidth - near.Position.X + (2 * ExportMargin));

                var atOrigin = ReadNodeInk(frame, near, scale);
                var farAway = ReadNodeInk(frame, far, scale);

                // the light pixels are the white short name and name, the dark ones the class kind and definition;
                // when the far box loses its text those counts collapse
                Assert.That(atOrigin.Light, Is.GreaterThan(100));
                Assert.That(atOrigin.Dark, Is.GreaterThan(100));
                Assert.That(farAway.Light, Is.EqualTo(atOrigin.Light).Within(10).Percent);
                Assert.That(farAway.Dark, Is.EqualTo(atOrigin.Dark).Within(10).Percent);
            }
        }

        [Test]
        public void VerifyThatTheExportIsAbandonedWhenNoFileIsPicked()
        {
            this.saveFileDialogService
                .Setup(x => x.GetSaveFileDialog(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Returns(string.Empty);

            this.AddNode(new NodeDisplayOptions());

            Assert.That(() => this.behavior.Export(DiagramExportFormat.SVG), Throws.Nothing);
            Assert.That(File.Exists(this.exportPath), Is.False);
        }

        private static (int Light, int Dark) ReadNodeInk(BitmapSource frame, DiagramContentItem item, double scale)
        {
            // the bitmap starts one margin above and left of the node nearest the origin, which this fixture places
            // at (0,0); the region is pulled in by a pixel so a rounded edge cannot decide the comparison
            var region = new Int32Rect(
                (int)Math.Round((item.Position.X + ExportMargin) * scale) + 1,
                (int)Math.Round((item.Position.Y + ExportMargin) * scale) + 1,
                (int)(item.ActualWidth * scale) - 2,
                (int)(item.ActualHeight * scale) - 2);

            var converted = new FormatConvertedBitmap(new CroppedBitmap(frame, region), PixelFormats.Bgra32, null, 0);
            var stride = converted.PixelWidth * 4;
            var pixels = new byte[stride * converted.PixelHeight];
            converted.CopyPixels(pixels, stride, 0);

            var light = 0;
            var dark = 0;

            for (var offset = 0; offset < pixels.Length; offset += 4)
            {
                if (pixels[offset] > 240 && pixels[offset + 1] > 240 && pixels[offset + 2] > 240)
                {
                    light++;
                }
                else if (pixels[offset] < 90 && pixels[offset + 1] < 90 && pixels[offset + 2] < 90)
                {
                    dark++;
                }
            }

            return (light, dark);
        }

        private static int ReadBigEndianInt32(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
        }

        private static List<double> BaselinesOf(string svg)
        {
            return svg.Split('\n')
                .Where(x => x.StartsWith("<text "))
                .Select(x => double.Parse(x.Split(new[] { "y=\"" }, StringSplitOptions.None)[1].Split('"')[0], CultureInfo.InvariantCulture))
                .ToList();
        }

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

        private void SetDefinition(string content)
        {
            this.elementDefinition.Definition.Clear();
            this.elementDefinition.Definition.Add(new Definition(Guid.NewGuid(), null, new Uri("http://test.com")) { Content = content, LanguageCode = "en-GB" });
        }

        private string ExportSvg()
        {
            this.behavior.Export(DiagramExportFormat.SVG);

            return File.ReadAllText(this.exportPath);
        }

        private DiagramContentItem AddNode(NodeDisplayOptions displayOptions)
        {
            return this.AddNode(displayOptions, new Point(0, 0));
        }

        private DiagramContentItem AddNode(NodeDisplayOptions displayOptions, Point position)
        {
            var item = new DiagramContentItem
            {
                Content = new TraceabilityNodeViewModel(new RelationshipGraphNode(this.elementDefinition, 0), displayOptions),
                ContentTemplate = this.itemTemplate,
                Position = position
            };

            this.diagramControl.Items.Add(item);
            this.Layout();

            return item;
        }

        private void Layout()
        {
            this.view.Measure(ViewSize);
            this.view.Arrange(new Rect(new Point(0, 0), ViewSize));
            this.view.UpdateLayout();
        }
    }
}
