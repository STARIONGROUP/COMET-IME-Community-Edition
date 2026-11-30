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
        public void VerifyPopulateSampledFunctionParameterTypeValueGrid()
        {
            var viewModel = this.CreateViewModel(new ParameterType[] { this.CreateQuantityKind("a") }, new ParameterType[] { this.CreateQuantityKind("a") }, "1", "2");

            Assert.That(viewModel.PopulateSampledFunctionParameterTypeValueGrid, Throws.Nothing);
            Assert.That(viewModel.ValueColumns.Select(c => c.FieldName), Is.EqualTo(new[] { "a", "a_1" }));
            Assert.That(viewModel.ValueColumns.Select(c => c.DisplayName), Is.All.EqualTo("a"));
            Assert.That(viewModel.ManualValueTable.Rows.Count, Is.EqualTo(1));
            AssertManualValues(viewModel, "1", "2");

            // equal component short names, and a short name equal to a generated one
            viewModel = this.CreateViewModel(
                new ParameterType[] { this.CreateVector("x", "y") },
                new ParameterType[] { this.CreateVector("x", "y"), this.CreateQuantityKind("x_1") },
                "1", "2", "3", "4", "5");

            viewModel.PopulateSampledFunctionParameterTypeValueGrid();
            Assert.That(viewModel.ValueColumns.Select(c => c.FieldName), Is.EqualTo(new[] { "x", "y", "x_1", "y_1", "x_1_1" }));
            AssertManualValues(viewModel, "1", "2", "3", "4", "5");

            // column names are case insensitive
            viewModel = this.CreateViewModel(new ParameterType[] { this.CreateQuantityKind("a") }, new ParameterType[] { this.CreateQuantityKind("A") }, "1", "2");

            viewModel.PopulateSampledFunctionParameterTypeValueGrid();
            Assert.That(viewModel.ValueColumns.Select(c => c.FieldName), Is.EqualTo(new[] { "a", "A_1" }));
            AssertManualValues(viewModel, "1", "2");

            // missing short names get a generated column name
            viewModel = this.CreateViewModel(new ParameterType[] { this.CreateQuantityKind(null) }, new ParameterType[] { this.CreateQuantityKind(string.Empty) }, "1", "2");

            Assert.That(viewModel.PopulateSampledFunctionParameterTypeValueGrid, Throws.Nothing);
            Assert.That(viewModel.ValueColumns.Select(c => c.FieldName), Is.EqualTo(new[] { "Column1", "Column2" }));
            AssertManualValues(viewModel, "1", "2");
        }

        private static void AssertManualValues(SampledFunctionParameterTypeValueSetGridViewModel viewModel, params string[] expectedValues)
        {
            var row = viewModel.ManualValueTable.Rows[0];

            Assert.That(viewModel.ValueColumns.Select(c => row[c.FieldName]), Is.EqualTo(expectedValues));
        }

        private SampledFunctionParameterTypeValueSetGridViewModel CreateViewModel(ParameterType[] independentTypes, ParameterType[] dependentTypes, params string[] manualValues)
        {
            var sampledFunction = new SampledFunctionParameterType(Guid.NewGuid(), this.cache, this.uri) { Name = "sampled", ShortName = "sf" };

            foreach (var independentType in independentTypes)
            {
                sampledFunction.IndependentParameterType.Add(new IndependentParameterTypeAssignment(Guid.NewGuid(), this.cache, this.uri) { ParameterType = independentType });
            }

            foreach (var dependentType in dependentTypes)
            {
                sampledFunction.DependentParameterType.Add(new DependentParameterTypeAssignment(Guid.NewGuid(), this.cache, this.uri) { ParameterType = dependentType });
            }

            var emptyValues = manualValues.Select(_ => "-").ToList();

            var valueSet = new ParameterValueSet(Guid.NewGuid(), this.cache, this.uri)
            {
                Manual = new ValueArray<string>(manualValues),
                Computed = new ValueArray<string>(emptyValues),
                Reference = new ValueArray<string>(emptyValues),
                Published = new ValueArray<string>(emptyValues)
            };

            return new SampledFunctionParameterTypeValueSetGridViewModel(valueSet, sampledFunction, true);
        }

        private SimpleQuantityKind CreateQuantityKind(string shortName)
        {
            return new SimpleQuantityKind(Guid.NewGuid(), this.cache, this.uri) { Name = shortName, ShortName = shortName };
        }

        private CompoundParameterType CreateVector(params string[] componentShortNames)
        {
            var vector = new CompoundParameterType(Guid.NewGuid(), this.cache, this.uri) { Name = "vector", ShortName = "vector" };

            foreach (var componentShortName in componentShortNames)
            {
                vector.Component.Add(new ParameterTypeComponent(Guid.NewGuid(), this.cache, this.uri) { ShortName = componentShortName, ParameterType = this.CreateQuantityKind("q") });
            }

            return vector;
        }
    }
}
