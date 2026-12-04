// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SampledFunctionParameterTypeValueSetGridViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4EngineeringModel.Tests.ViewModels.Dialogs
{
    using System;
    using System.Linq;

    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4EngineeringModel.ViewModels.Dialogs;

    using NUnit.Framework;

    [TestFixture]
    public class SampledFunctionParameterTypeValueSetGridViewModelTestFixture
    {
        private static readonly string[] Values = { "1", "2", "20", "3", "4", "25" };

        [Test]
        public void VerifyPopulateSampledFunctionParameterTypeValueGrid()
        {
            var length = new SimpleQuantityKind(Guid.NewGuid(), null, null) { ShortName = "l" };
            var temperature = new SimpleQuantityKind(Guid.NewGuid(), null, null) { ShortName = "T" };

            var parameterType = new SampledFunctionParameterType(Guid.NewGuid(), null, null);
            parameterType.IndependentParameterType.Add(new IndependentParameterTypeAssignment(Guid.NewGuid(), null, null) { ParameterType = length });
            parameterType.IndependentParameterType.Add(new IndependentParameterTypeAssignment(Guid.NewGuid(), null, null) { ParameterType = length });
            parameterType.DependentParameterType.Add(new DependentParameterTypeAssignment(Guid.NewGuid(), null, null) { ParameterType = temperature });

            var valueSet = new ParameterValueSet(Guid.NewGuid(), null, null)
            {
                Manual = new ValueArray<string>(Values),
                Computed = new ValueArray<string>(Values),
                Reference = new ValueArray<string>(Values),
                Published = new ValueArray<string>(Values)
            };

            var grid = new SampledFunctionParameterTypeValueSetGridViewModel(valueSet, parameterType, true);

            Assert.That(grid.PopulateSampledFunctionParameterTypeValueGrid, Throws.Nothing);

            Assert.That(grid.ValueColumns.Select(x => x.DisplayName), Is.EqualTo(new[] { "l", "l", "T" }));
            Assert.That(grid.ValueColumns.Select(x => x.FieldName).Distinct().Count(), Is.EqualTo(3));
            Assert.That(grid.ManualValueTable.Rows.Count, Is.EqualTo(2));
            Assert.That(grid.ManualValueTable.Rows[1].ItemArray, Is.EqualTo(new object[] { "3", "4", "25" }));
            Assert.That(grid.CompileTableIntoValueArray(grid.ManualValueTable), Is.EqualTo(new ValueArray<string>(Values)));
        }
    }
}
