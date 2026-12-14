// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DistinctValuesFilterOperatorHandler.cs" company="Starion Group S.A.">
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

namespace CDP4Composition.FilterOperators
{
    using System.Collections.Generic;
    using System.Linq;

    using CDP4Common.CommonData;

    using CDP4Composition.Mvvm;

    using DevExpress.Xpf.Core.FilteringUI;
    using DevExpress.Xpf.Grid;

    /// <summary>
    /// Offers the distinct text values of a column of a <see cref="DataViewBase"/>, collected from every row view-model
    /// rather than from the rows the grid has realized.
    /// </summary>
    /// <remarks>
    /// A <see cref="TreeListControl"/> only knows the nodes it has expanded, so its own filter drop-down lists the
    /// values of the expanded rows alone: a domain of expertise owning nothing but collapsed rows could not be filtered
    /// on until the user had opened a row carrying it.
    /// </remarks>
    public class DistinctValuesFilterOperatorHandler : CustomFilterOperatorHandler
    {
        /// <summary>
        /// The operators offered for such a column: a value is picked from the list, so only the ones comparing
        /// against a value, or against none, mean anything.
        /// </summary>
        private static readonly FilterEditorOperatorType[] ValueOperators =
        [
            FilterEditorOperatorType.Equal,
            FilterEditorOperatorType.NotEqual,
            FilterEditorOperatorType.AnyOf,
            FilterEditorOperatorType.NoneOf,
            FilterEditorOperatorType.IsNullOrEmpty,
            FilterEditorOperatorType.IsNotNullOrEmpty
        ];

        /// <summary>
        /// Instanciates a new <see cref="DistinctValuesFilterOperatorHandler"/>
        /// </summary>
        /// <param name="rowViewModels">
        /// The <see cref="IEnumerable{T}"/> of type <see cref="IRowViewModelBase{Thing}"/>
        /// that contains rows where to collect data for.
        /// </param>
        /// <param name="fieldName">
        /// The name of the property (fieldname from a column's perspective) we want to collect the data from.
        /// </param>
        public DistinctValuesFilterOperatorHandler(IEnumerable<IRowViewModelBase<Thing>> rowViewModels, string fieldName)
            : base(rowViewModels, fieldName)
        {
        }

        /// <summary>
        /// Set the <see cref="FilterEditorQueryOperatorsEventArgs.Operators"/> property.
        /// </summary>
        /// <param name="filterEditorQueryOperatorsEventArgs">
        /// The <see cref="FilterEditorQueryOperatorsEventArgs"/>.
        /// </param>
        /// <remarks>
        /// The stock list is the one DevExpress offers for any text column, and most of it is meaningless against a
        /// name picked from a list: a domain of expertise is not greater than another, nor between two others.
        /// </remarks>
        public override void SetOperators(FilterEditorQueryOperatorsEventArgs filterEditorQueryOperatorsEventArgs)
        {
            filterEditorQueryOperatorsEventArgs.Operators.Clear();

            foreach (var valueOperator in ValueOperators)
            {
                filterEditorQueryOperatorsEventArgs.Operators.Add(new FilterEditorOperatorItem(valueOperator));
            }
        }

        /// <summary>
        /// Get the values to be used in the <see cref="FilterEditorControl"/>'s combobox
        /// </summary>
        /// <returns>
        /// An <see cref="IEnumerable{Object}"/> containing every distinct value found, in alphabetical order
        /// </returns>
        public override IEnumerable<object> GetValues()
        {
            return this.GetValuesFromRowViewModel<string>()
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct()
                .OrderBy(value => value)
                .ToList();
        }
    }
}
