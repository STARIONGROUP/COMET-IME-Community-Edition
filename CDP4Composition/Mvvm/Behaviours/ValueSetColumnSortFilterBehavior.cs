// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueSetColumnSortFilterBehavior.cs" company="Starion Group S.A.">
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
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using CDP4Common.Helpers;
    using CDP4Common.SiteDirectoryData;

    using DevExpress.Data;
    using DevExpress.Data.Filtering;
    using DevExpress.Mvvm.UI.Interactivity;
    using DevExpress.Xpf.Core.FilteringUI;
    using DevExpress.Xpf.Grid;
    using DevExpress.Xpf.Grid.TreeList;

    /// <summary>
    /// <see cref="Behavior{T}"/> for a value-set <see cref="GridColumnBase"/> - a column whose cells hold the value of a
    /// <see cref="CDP4Common.EngineeringModelData.ParameterValueSetBase"/> and whose runtime type therefore varies with
    /// the <see cref="ParameterType"/> of the row. Sorting and filtering such a column on the raw value throws, because
    /// the values of two rows are not mutually comparable; this behavior makes the column sort and filter on its display
    /// text instead, and renders <see cref="EnumerationValueDefinition"/> values as readable text. Filtering on a single
    /// value of a multi-select enumeration matches every row that holds it among several, rather than only the rows whose
    /// value is exactly that one.
    /// </summary>
    public class ValueSetColumnSortFilterBehavior : Behavior<GridColumnBase>
    {
        /// <summary>
        /// The name of the custom filter operator that matches a single value against the display text of a cell.
        /// </summary>
        public const string HasValueSetValueFunctionName = "HasValueSetValue";

        /// <summary>
        /// The text a cell that holds no value is displayed and filtered under.
        /// </summary>
        private const string EmptyValue = "-";

        /// <summary>
        /// The separators the display text of a multi-select enumeration value is split on.
        /// </summary>
        private static readonly string[] Separators = { Constants.PaddedMultiEnumSeparator };

        /// <summary>
        /// Registers the custom filter operator that the substituted filter criteria are built from.
        /// </summary>
        static ValueSetColumnSortFilterBehavior()
        {
            var hasValueSetValueFunction = CustomFunctionFactory.Create(
                HasValueSetValueFunctionName,
                (string displayText, string value) => HasValue(displayText, value));

            CriteriaOperator.RegisterCustomFunction(hasValueSetValueFunction);
        }

        /// <summary>
        /// Gets a value indicating whether the display text of a cell holds the requested value.
        /// </summary>
        /// <param name="displayText">The display text of the cell.</param>
        /// <param name="value">The value to look for.</param>
        /// <returns>True when the cell holds the value, false otherwise.</returns>
        public static bool HasValue(string displayText, string value)
        {
            return displayText != null
                   && (displayText == value || displayText.Split(Separators, StringSplitOptions.None).Contains(value));
        }

        /// <summary>
        /// Gets the display text of a value-set value, or <c>null</c> when the default display text applies.
        /// </summary>
        /// <param name="value">The value of the cell.</param>
        /// <returns>
        /// The text to sort and filter on, or <c>null</c> when the value is not an <see cref="EnumerationValueDefinition"/>
        /// or a collection of them.
        /// </returns>
        public static string QueryDisplayText(object value)
        {
            if (!TryQueryEnumerationNames(value, out var names))
            {
                return null;
            }

            return names.Count == 0 ? EmptyValue : string.Join(Constants.PaddedMultiEnumSeparator, names);
        }

        /// <summary>
        /// Rewrites the equality criteria on the associated column so that they match every row holding the value, rather
        /// than only the rows whose complete display text equals it. Criteria on other columns are returned unchanged.
        /// </summary>
        /// <remarks>
        /// Only the shapes the column filter popup emits are rewritten - equality, inequality and IN, with the column on
        /// the left and a constant on the right. Every other criteria, a null operand included, is left on its display
        /// text semantics.
        /// </remarks>
        /// <param name="criteria">The <see cref="CriteriaOperator"/> to rewrite.</param>
        /// <returns>The rewritten <see cref="CriteriaOperator"/>.</returns>
        public CriteriaOperator SubstituteCriteria(CriteriaOperator criteria)
        {
            switch (criteria)
            {
                case GroupOperator group:
                    return new GroupOperator(group.OperatorType, group.Operands.Select(this.SubstituteCriteria));

                case UnaryOperator unary:
                    return new UnaryOperator(unary.OperatorType, this.SubstituteCriteria(unary.Operand));

                case InOperator inOperator when this.IsAssociatedColumn(inOperator.LeftOperand) && inOperator.Operands.All(IsValue):
                    return new GroupOperator(GroupOperatorType.Or, inOperator.Operands.Select(this.CreateHasValueCriteria));

                case BinaryOperator binary when binary.OperatorType == BinaryOperatorType.Equal && this.IsSubstitutable(binary):
                    return this.CreateHasValueCriteria(binary.RightOperand);

                case BinaryOperator binary when binary.OperatorType == BinaryOperatorType.NotEqual && this.IsSubstitutable(binary):
                    return new UnaryOperator(UnaryOperatorType.Not, this.CreateHasValueCriteria(binary.RightOperand));

                default:
                    return criteria;
            }
        }

        /// <summary>
        /// Executes when this behavior is attached to its <see cref="GridColumnBase"/>.
        /// </summary>
        protected override void OnAttached()
        {
            base.OnAttached();

            if (!(this.AssociatedObject.View is TreeListView treeListView))
            {
                return;
            }

            this.AssociatedObject.SortMode = DevExpress.XtraGrid.ColumnSortMode.DisplayText;
            this.AssociatedObject.ColumnFilterMode = ColumnFilterMode.DisplayText;

            treeListView.CustomColumnDisplayText += this.TreeListView_CustomColumnDisplayText;
            treeListView.SubstituteFilter += this.TreeListView_SubstituteFilter;
        }

        /// <summary>
        /// Executes when this behavior is detached from its <see cref="GridColumnBase"/>.
        /// </summary>
        protected override void OnDetaching()
        {
            if (this.AssociatedObject.View is TreeListView treeListView)
            {
                treeListView.CustomColumnDisplayText -= this.TreeListView_CustomColumnDisplayText;
                treeListView.SubstituteFilter -= this.TreeListView_SubstituteFilter;
            }

            base.OnDetaching();
        }

        /// <summary>
        /// Gets the names of the <see cref="EnumerationValueDefinition"/>s that a value holds.
        /// </summary>
        /// <param name="value">The value of the cell.</param>
        /// <param name="names">The names that were found.</param>
        /// <returns>True when the value is an <see cref="EnumerationValueDefinition"/> or a collection of them.</returns>
        private static bool TryQueryEnumerationNames(object value, out IReadOnlyList<string> names)
        {
            switch (value)
            {
                case EnumerationValueDefinition enumerationValueDefinition:
                    names = new[] { enumerationValueDefinition.Name };

                    return true;

                case IEnumerable<EnumerationValueDefinition> enumerationValueDefinitions:
                    names = enumerationValueDefinitions.Select(x => x.Name).ToList();

                    return true;

                default:
                    names = null;

                    return false;
            }
        }

        /// <summary>
        /// Gets a value indicating whether a criteria operand is a constant value that can be substituted.
        /// </summary>
        /// <param name="operand">The <see cref="CriteriaOperator"/> to check.</param>
        /// <returns>True when the operand is a constant that is not null.</returns>
        private static bool IsValue(CriteriaOperator operand)
        {
            return operand is OperandValue operandValue && operandValue.Value != null;
        }

        /// <summary>
        /// Gets a value indicating whether a binary criteria addresses the associated column with a constant value.
        /// </summary>
        /// <param name="binary">The <see cref="BinaryOperator"/> to check.</param>
        /// <returns>True when the criteria can be substituted.</returns>
        private bool IsSubstitutable(BinaryOperator binary)
        {
            return this.IsAssociatedColumn(binary.LeftOperand) && IsValue(binary.RightOperand);
        }

        /// <summary>
        /// Gets a value indicating whether a criteria operand addresses the associated column.
        /// </summary>
        /// <param name="operand">The <see cref="CriteriaOperator"/> to check.</param>
        /// <returns>True when the operand is the property the associated column is bound to.</returns>
        private bool IsAssociatedColumn(CriteriaOperator operand)
        {
            return operand is OperandProperty operandProperty && operandProperty.PropertyName == this.AssociatedObject.FieldName;
        }

        /// <summary>
        /// Creates the criteria that matches every row holding the requested value.
        /// </summary>
        /// <param name="operand">The <see cref="CriteriaOperator"/> holding the requested value.</param>
        /// <returns>The <see cref="CriteriaOperator"/> that matches those rows.</returns>
        private CriteriaOperator CreateHasValueCriteria(CriteriaOperator operand)
        {
            return new FunctionOperator(HasValueSetValueFunctionName, new OperandProperty(this.AssociatedObject.FieldName), operand);
        }

        /// <summary>
        /// Handles the <see cref="TreeListView.CustomColumnDisplayText"/> event.
        /// </summary>
        /// <param name="sender">The <see cref="TreeListView"/></param>
        /// <param name="e">The <see cref="TreeListCustomColumnDisplayTextEventArgs"/></param>
        private void TreeListView_CustomColumnDisplayText(object sender, TreeListCustomColumnDisplayTextEventArgs e)
        {
            if (e.Column != this.AssociatedObject)
            {
                return;
            }

            var displayText = QueryDisplayText(e.Value);

            if (displayText != null)
            {
                e.DisplayText = displayText;
            }
        }

        /// <summary>
        /// Handles the <see cref="TreeListView.SubstituteFilter"/> event.
        /// </summary>
        /// <param name="sender">The <see cref="TreeListView"/></param>
        /// <param name="e">The <see cref="SubstituteFilterEventArgs"/></param>
        private void TreeListView_SubstituteFilter(object sender, SubstituteFilterEventArgs e)
        {
            e.Filter = this.SubstituteCriteria(e.Filter);
        }

    }
}
