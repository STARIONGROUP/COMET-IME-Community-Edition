// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParameterValueFilterOperatorHandler.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Antoine Théate, Omar Elebiary
//
//    This file is part of COMET-IME Community Edition.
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
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4Composition.Mvvm;

    using DevExpress.Data.Filtering;
    using DevExpress.Xpf.Core.FilteringUI;
    using DevExpress.Xpf.Editors.Settings;

    /// <summary>
    /// Handles the filter operators of a column holding the <see cref="ParameterBase"/>s of a row, so that one row
    /// can be matched on the published values of several of its parameters at once.
    /// </summary>
    public class ParameterValueFilterOperatorHandler : CustomFilterOperatorHandler
    {
        /// <summary>
        /// The name of the "published value is less than" filter operator
        /// </summary>
        public const string ParameterValueLessThan = "ParameterValueLessThan";

        /// <summary>
        /// The name of the "published value is less than or equal to" filter operator
        /// </summary>
        public const string ParameterValueLessOrEqual = "ParameterValueLessOrEqual";

        /// <summary>
        /// The name of the "published value equals" filter operator
        /// </summary>
        public const string ParameterValueEqual = "ParameterValueEqual";

        /// <summary>
        /// The name of the "published value is greater than or equal to" filter operator
        /// </summary>
        public const string ParameterValueGreaterOrEqual = "ParameterValueGreaterOrEqual";

        /// <summary>
        /// The name of the "published value is greater than" filter operator
        /// </summary>
        public const string ParameterValueGreaterThan = "ParameterValueGreaterThan";

        /// <summary>
        /// The supported operators: function name, caption and the comparison of a published value with the threshold
        /// </summary>
        private static readonly (string Name, string Caption, Func<double, double, bool> Compare)[] Operators =
        [
            (ParameterValueLessThan, "Published value <", (value, threshold) => value < threshold),
            (ParameterValueLessOrEqual, "Published value <=", (value, threshold) => value <= threshold),
            (ParameterValueEqual, "Published value =", (value, threshold) => value.Equals(threshold)),
            (ParameterValueGreaterOrEqual, "Published value >=", (value, threshold) => value >= threshold),
            (ParameterValueGreaterThan, "Published value >", (value, threshold) => value > threshold)
        ];

        /// <summary>
        /// Registers the custom functions used by this handler
        /// </summary>
        static ParameterValueFilterOperatorHandler()
        {
            foreach (var (name, _, compare) in Operators)
            {
                CriteriaOperator.RegisterCustomFunction(CustomFunctionFactory.Create(
                    name,
                    (IEnumerable<ParameterBase> parameters, string parameterName, object threshold) =>
                        HasPublishedValue(parameters, parameterName, threshold, compare)));
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParameterValueFilterOperatorHandler"/> class
        /// </summary>
        /// <param name="rowViewModels">The rows to collect the parameter type names from.</param>
        /// <param name="fieldName">The name of the property holding the <see cref="ParameterBase"/>s of a row.</param>
        public ParameterValueFilterOperatorHandler(IEnumerable<IRowViewModelBase<Thing>> rowViewModels, string fieldName)
            : base(rowViewModels, fieldName)
        {
        }

        /// <summary>
        /// Replaces the operators with the parameter value comparisons, each taking a parameter name (see <see cref="GetParameterName"/>) and a number
        /// </summary>
        /// <param name="filterEditorQueryOperatorsEventArgs">The <see cref="FilterEditorQueryOperatorsEventArgs"/>.</param>
        public override void SetOperators(FilterEditorQueryOperatorsEventArgs filterEditorQueryOperatorsEventArgs)
        {
            var parameterNames = this.GetValues().ToList();

            filterEditorQueryOperatorsEventArgs.Operators.Clear();

            foreach (var (name, caption, _) in Operators)
            {
                filterEditorQueryOperatorsEventArgs.Operators.Add(
                    new FilterEditorOperatorItem(name, [new ComboBoxEditSettings { ItemsSource = parameterNames }, new SpinEditSettings()])
                    {
                        Caption = caption
                    });
            }
        }

        /// <summary>
        /// Gets the names of the quantity parameters of the rows, see <see cref="GetParameterName"/>
        /// </summary>
        /// <returns>The distinct, sorted parameter names.</returns>
        public override IEnumerable<object> GetValues()
        {
            return this.GetValuesFromRowViewModel<IEnumerable<ParameterBase>>()
                .SelectMany(x => x)
                .Where(x => x.ParameterType is QuantityKind)
                .Select(GetParameterName)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }

        /// <summary>
        /// Gets the name a parameter is filtered on: its parameter type name and scale, since values in different scales cannot be compared
        /// </summary>
        /// <param name="parameter">The <see cref="ParameterBase"/>.</param>
        /// <returns>The name, e.g. <c>mass [kg]</c>.</returns>
        private static string GetParameterName(ParameterBase parameter)
        {
            return parameter.Scale == null ? parameter.ParameterType?.Name : $"{parameter.ParameterType?.Name} [{parameter.Scale.ShortName}]";
        }

        /// <summary>
        /// Checks whether the quantity parameter with the given name has numeric published values that all satisfy the comparison
        /// </summary>
        /// <param name="parameters">The parameters of the row; <c>null</c> for rows that have none.</param>
        /// <param name="parameterName">The name of the parameter, see <see cref="GetParameterName"/>.</param>
        /// <param name="threshold">The number to compare with, as a number or an invariant culture string.</param>
        /// <param name="compare">The comparison of a published value with the threshold.</param>
        /// <returns><c>true</c> when the published value of every option and state matches; otherwise <c>false</c>.</returns>
        private static bool HasPublishedValue(IEnumerable<ParameterBase> parameters, string parameterName, object threshold, Func<double, double, bool> compare)
        {
            if (parameters == null || !TryParseNumber(threshold, out var thresholdValue))
            {
                return false;
            }

            return parameters
                .Where(x => x.ParameterType is QuantityKind && GetParameterName(x) == parameterName)
                .Select(x => x.ValueSets.OfType<ParameterValueSetBase>().SelectMany(valueSet => valueSet.Published).Where(value => value != "-").ToList())
                .Any(values => values.Count > 0
                               && values.All(value => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && compare(number, thresholdValue)));
        }

        /// <summary>
        /// Converts a threshold of the filter editor to a number
        /// </summary>
        /// <param name="threshold">The threshold, either a number or text in the invariant culture, so that a saved filter means the same in every culture.</param>
        /// <param name="value">The converted number.</param>
        /// <returns><c>true</c> when the threshold is a number; otherwise <c>false</c>.</returns>
        private static bool TryParseNumber(object threshold, out double value)
        {
            switch (threshold)
            {
                case string text:
                    return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
                case double or float or decimal or int or long or short or byte:
                    value = Convert.ToDouble(threshold, CultureInfo.InvariantCulture);
                    return true;
                default:
                    value = double.NaN;
                    return false;
            }
        }
    }
}
