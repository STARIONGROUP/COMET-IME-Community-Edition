// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RequirementsBrowserViewTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Requirements.Tests.Views
{
    using System.Linq;
    using System.Threading;
    using System.Windows;

    using CDP4Requirements.Views;

    using DevExpress.Xpf.Grid;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="RequirementsBrowser"/> view. Loading the view headless catches XAML errors that
    /// only surface at runtime, and asserts that the simple-parameter-value column sorts and filters on its display text
    /// rather than on the raw value.
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class RequirementsBrowserViewTestFixture
    {
        [Test]
        public void VerifyThatTheValueColumnSortsAndFiltersOnDisplayText()
        {
            var view = new RequirementsBrowser(true);

            view.Measure(new Size(800, 600));
            view.Arrange(new Rect(0, 0, 800, 600));

            var treeList = (TreeListControl)view.FindName("RequirementBrowserTreeListControl");

            Assert.That(treeList, Is.Not.Null);

            var column = treeList.Columns.Single(x => x.FieldName == "Value");

            Assert.That(column.SortMode, Is.EqualTo(DevExpress.XtraGrid.ColumnSortMode.DisplayText));
            Assert.That(column.ColumnFilterMode, Is.EqualTo(ColumnFilterMode.DisplayText));
        }
    }
}
