// -------------------------------------------------------------------------------------------------
// <copyright file="CustomFilterOperatorType.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2020 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smieckowski
//
//    This file is part of CDP4-IME Community Edition.
//    The CDP4-IME Community Edition is the Starion Concurrent Design Desktop Application and Excel Integration
//    compliant with ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The CDP4-IME Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or any later version.
//
//    The CDP4-IME Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//    GNU Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program.  If not, see <http://www.gnu.org/licenses/>.
// </copyright>
// -------------------------------------------------------------------------------------------------

namespace CDP4Composition.FilterOperators
{
    /// <summary>
    /// Contains a "key" for all available custom filter operators, to be set in XAML and used in the <see cref="CustomFilterOperatorHandlerFactory"/>.
    /// </summary>
    public enum CustomFilterOperatorType
    {
        /// <summary>
        /// A column of <see cref="CDP4Common.SiteDirectoryData.Category"/>, filtered by category membership.
        /// </summary>
        Category,

        /// <summary>
        /// A text column whose filter values are collected from every row rather than from the rows the grid happens
        /// to have realized.
        /// </summary>
        DistinctValues,

        /// <summary>
        /// Compares the published values of a row's parameters, see <see cref="ParameterValueFilterOperatorHandler"/>
        /// </summary>
        ParameterValue
    }
}
