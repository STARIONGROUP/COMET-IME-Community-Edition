// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SampledFunctionParameterTypeValueSetGridViewModelTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2024 Starion Group S.A.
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

namespace CDP4EngineeringModel.Tests.Dialogs
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4EngineeringModel.ViewModels.Dialogs;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="SampledFunctionParameterTypeValueSetGridViewModel"/>
    /// </summary>
    [TestFixture]
    public class SampledFunctionParameterTypeValueSetGridViewModelTestFixture
    {
        private readonly Uri uri = new Uri("https://www.stariongroup.eu");
        private ConcurrentDictionary<CacheKey, Lazy<Thing>> cache;

        [SetUp]
        public void Setup()
        {
            this.cache = new ConcurrentDictionary<CacheKey, Lazy<Thing>>();
        }

        [Test]
        public void VerifyThatAssignmentsWithTheSameShortNameDoNotThrowAndGetUniqueFieldNames()
        {
            var independentType = new SimpleQuantityKind(Guid.NewGuid(), this.cache, this.uri) { Name = "first", ShortName = "a" };
            var dependentType = new SimpleQuantityKind(Guid.NewGuid(), this.cache, this.uri) { Name = "second", ShortName = "a" };

            var sampledFunction = new SampledFunctionParameterType(Guid.NewGuid(), this.cache, this.uri) { Name = "sampled", ShortName = "sf" };

            sampledFunction.IndependentParameterType.Add(new IndependentParameterTypeAssignment(Guid.NewGuid(), this.cache, this.uri) { ParameterType = independentType });
            sampledFunction.DependentParameterType.Add(new DependentParameterTypeAssignment(Guid.NewGuid(), this.cache, this.uri) { ParameterType = dependentType });

            var valueSet = new ParameterValueSet(Guid.NewGuid(), this.cache, this.uri)
            {
                Manual = new ValueArray<string>(new[] { "1", "2" }),
                Computed = new ValueArray<string>(new[] { "-", "-" }),
                Reference = new ValueArray<string>(new[] { "-", "-" }),
                Published = new ValueArray<string>(new[] { "-", "-" })
            };

            var viewModel = new SampledFunctionParameterTypeValueSetGridViewModel(valueSet, sampledFunction, true);

            Assert.DoesNotThrow(() => viewModel.PopulateSampledFunctionParameterTypeValueGrid());

            Assert.AreEqual(2, viewModel.ValueColumns.Count);
            Assert.AreEqual(2, viewModel.ValueColumns.Select(c => c.FieldName).Distinct().Count());
            Assert.IsTrue(viewModel.ValueColumns.All(c => c.DisplayName == "a"));

            Assert.AreEqual(1, viewModel.ManualValueTable.Rows.Count);
            Assert.AreEqual("1", viewModel.ManualValueTable.Rows[0][viewModel.ValueColumns[0].FieldName]);
            Assert.AreEqual("2", viewModel.ManualValueTable.Rows[0][viewModel.ValueColumns[1].FieldName]);
        }
    }
}
