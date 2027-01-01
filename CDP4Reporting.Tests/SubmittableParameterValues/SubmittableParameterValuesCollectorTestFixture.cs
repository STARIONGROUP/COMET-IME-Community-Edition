// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SubmittableParameterValuesCollectorTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Antoine Théate, Omar Elebiary
//
//    This file is part of CDP4-COMET-IME Community Edition.
//    The CDP4-COMET-IME Community Edition is the Starion Concurrent Design Desktop Application and Excel Integration
//    compliant with ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The CDP4-COMET-IME Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or any later version.
//
//    The CDP4-COMET-IME Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//    GNU Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program. If not, see http://www.gnu.org/licenses/.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CDP4Reporting.Tests.SubmittableParameterValues
{
    using System;
    using System.Linq;

    using CDP4Reporting.SubmittableParameterValues;

    using DevExpress.XtraReports.UI;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="SubmittableParameterValuesCollector"/> class.
    /// </summary>
    [TestFixture]
    public class SubmittableParameterValuesCollectorTestFixture
    {
        private const string Path = @"Sat\m\OPT_A";

        private SubmittableParameterValuesCollector submittableParameterValuesCollector;

        [SetUp]
        public void SetUp()
        {
            this.submittableParameterValuesCollector = new SubmittableParameterValuesCollector();
        }

        [Test]
        public void VerifyThatAValueEditedInThePreviewIsCollected()
        {
            var report = CreateReport(1);

            report.PrintingSystem.EditingFields[0].EditValue = "1";

            var submittableParameterValue = this.submittableParameterValuesCollector.Collect(report).Single();

            Assert.That(submittableParameterValue.Text, Is.EqualTo("1"));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void VerifyThatAnEditedValueIsPreferredOverAnUneditedValueWithTheSamePath(int editedLabel)
        {
            var report = CreateReport(2);

            // the values are collected when the preview is created, before they are edited
            this.submittableParameterValuesCollector.Collect(report);

            report.PrintingSystem.EditingFields[editedLabel].EditValue = "1";

            var submittableParameterValue = this.submittableParameterValuesCollector.Collect(report).Single();

            Assert.That(submittableParameterValue.Text, Is.EqualTo("1"));
        }

        [Test]
        public void VerifyThatAnErrorIsReportedWhenTwoEditsOfTheSamePathConflict()
        {
            var report = CreateReport(2);

            // the values are collected when the preview is created, before they are edited
            this.submittableParameterValuesCollector.Collect(report);

            report.PrintingSystem.EditingFields[0].EditValue = "1";
            report.PrintingSystem.EditingFields[1].EditValue = "2";

            Assert.Throws<InvalidOperationException>(() => this.submittableParameterValuesCollector.Collect(report));
        }

        /// <summary>
        /// Creates an <see cref="XtraReport"/> with editable labels that show the value 3 of the same path, and creates its document
        /// </summary>
        /// <param name="numberOfLabels">The number of labels</param>
        /// <returns>The <see cref="XtraReport"/></returns>
        private static XtraReport CreateReport(int numberOfLabels)
        {
            var report = new XtraReport();
            var detail = new DetailBand();
            report.Bands.Add(detail);

            for (var i = 0; i < numberOfLabels; i++)
            {
                var label = new XRLabel { Name = $"Label{i}", Text = "3", Tag = $"path={Path}", TopF = i * 30 };
                label.EditOptions.Enabled = true;
                detail.Controls.Add(label);
            }

            report.CreateDocument();

            return report;
        }
    }
}
