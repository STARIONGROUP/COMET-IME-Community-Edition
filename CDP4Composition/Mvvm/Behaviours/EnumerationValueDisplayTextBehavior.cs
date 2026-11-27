// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumerationValueDisplayTextBehavior.cs" company="Starion Group S.A.">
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

namespace CDP4Composition.Mvvm.Behaviours
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Windows;

    using CDP4Common.SiteDirectoryData;

    using DevExpress.Mvvm.UI.Interactivity;
    using DevExpress.Xpf.Grid;
    using DevExpress.Xpf.Grid.TreeList;

    /// <summary>
    /// Gives <see cref="EnumerationValueDefinition"/> cell values of a <see cref="TreeListView"/> or <see cref="GridControl"/> their
    /// name as display text, so that columns holding them can be sorted and filtered on display text instead of on values that
    /// cannot be compared.
    /// </summary>
    public class EnumerationValueDisplayTextBehavior : Behavior<DependencyObject>
    {
        /// <summary>
        /// The separator between the names of a multi-select enumeration value, matching the checked combo box display.
        /// </summary>
        private const string MultiSelectSeparator = ";";

        /// <summary>
        /// Subscribes to the display text event of the associated <see cref="TreeListView"/> or <see cref="GridControl"/>.
        /// </summary>
        protected override void OnAttached()
        {
            base.OnAttached();

            switch (this.AssociatedObject)
            {
                case TreeListView treeListView:
                    treeListView.CustomColumnDisplayText += this.SetTreeListDisplayText;
                    break;
                case GridControl gridControl:
                    gridControl.CustomColumnDisplayText += this.SetGridDisplayText;
                    break;
            }
        }

        /// <summary>
        /// Unsubscribes from the display text event of the associated <see cref="TreeListView"/> or <see cref="GridControl"/>.
        /// </summary>
        protected override void OnDetaching()
        {
            switch (this.AssociatedObject)
            {
                case TreeListView treeListView:
                    treeListView.CustomColumnDisplayText -= this.SetTreeListDisplayText;
                    break;
                case GridControl gridControl:
                    gridControl.CustomColumnDisplayText -= this.SetGridDisplayText;
                    break;
            }

            base.OnDetaching();
        }

        /// <summary>
        /// Computes the display text of a cell value that holds one or more <see cref="EnumerationValueDefinition"/>s.
        /// </summary>
        /// <param name="value">The cell value.</param>
        /// <returns>The name(s) of the enumeration value(s), or <c>null</c> when <paramref name="value"/> holds none.</returns>
        internal static string GetDisplayText(object value) => value switch
        {
            EnumerationValueDefinition definition => definition.Name,
            IEnumerable<EnumerationValueDefinition> definitions => string.Join(MultiSelectSeparator, definitions.Select(x => x.Name)),
            _ => null
        };

        /// <summary>
        /// Replaces the display text of <see cref="GridControl"/> cells holding enumeration values; other cells keep theirs.
        /// </summary>
        /// <param name="sender">The <see cref="GridControl"/>.</param>
        /// <param name="e">The display text event arguments.</param>
        private void SetGridDisplayText(object sender, CustomColumnDisplayTextEventArgs e) =>
            e.DisplayText = GetDisplayText(e.Value) ?? e.DisplayText;

        /// <summary>
        /// Replaces the display text of <see cref="TreeListView"/> cells holding enumeration values; other cells keep theirs.
        /// </summary>
        /// <param name="sender">The <see cref="TreeListView"/>.</param>
        /// <param name="e">The display text event arguments.</param>
        private void SetTreeListDisplayText(object sender, TreeListCustomColumnDisplayTextEventArgs e) =>
            e.DisplayText = GetDisplayText(e.Value) ?? e.DisplayText;
    }
}
