// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParameterValueFilterOperatorHandlerTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Composition.Tests.FilterOperators
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Reflection;
    using System.Threading;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.FilterOperators;
    using CDP4Composition.Mvvm;

    using CDP4Dal;

    using DevExpress.Data.Filtering;
    using DevExpress.Data.Filtering.Helpers;
    using DevExpress.Xpf.Core.FilteringUI;

    using Moq;

    using NUnit.Framework;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ParameterValueFilterOperatorHandlerTestFixture
    {
        private const string FieldName = nameof(ParameterTestRowViewModel.Parameters);

        private Mock<ISession> session;
        private SimpleQuantityKind mass;
        private SimpleQuantityKind power;
        private ParameterTestRowViewModel lightComRow;
        private ParameterTestRowViewModel heavyComRow;
        private ParameterTestRowViewModel lightPwrRow;
        private ParameterTestRowViewModel unpublishedComRow;
        private ParameterValueFilterOperatorHandler handler;

        [SetUp]
        public void SetUp()
        {
            this.session = new Mock<ISession>();
            this.session.Setup(x => x.CDPMessageBus).Returns(new CDPMessageBus());

            this.mass = new SimpleQuantityKind(Guid.NewGuid(), null, null) { Name = "mass" };
            this.power = new SimpleQuantityKind(Guid.NewGuid(), null, null) { Name = "power" };

            this.lightComRow = this.CreateRow("COM", ("2.5", "4"));
            this.heavyComRow = this.CreateRow("COM", ("10", "4"));
            this.lightPwrRow = this.CreateRow("PWR", ("1", "1"));
            this.unpublishedComRow = this.CreateRow("COM", ("-", "-"));

            this.handler = new ParameterValueFilterOperatorHandler([this.lightComRow, this.heavyComRow], FieldName);
        }

        [Test]
        public void VerifyGetValues()
        {
            Assert.That(this.handler.GetValues(), Is.EqualTo(new[] { "mass", "power" }));
            Assert.That(new ParameterValueFilterOperatorHandler([], FieldName).GetValues(), Is.Empty);

            var gram = new RatioScale(Guid.NewGuid(), null, null) { ShortName = "g" };
            var elementDefinition = new ElementDefinition(Guid.NewGuid(), null, null);
            elementDefinition.Parameter.Add(CreateParameter(this.mass, "2500", gram));
            elementDefinition.Parameter.Add(CreateParameter(new BooleanParameterType(Guid.NewGuid(), null, null) { Name = "on" }, "true"));
            var row = new ParameterTestRowViewModel(elementDefinition, this.session.Object);

            Assert.That(new ParameterValueFilterOperatorHandler([this.lightComRow, row], FieldName).GetValues(), Is.EqualTo(new[] { "mass", "mass [g]", "power" }));
        }

        [Test]
        public void VerifySetOperators()
        {
            var eventArgs = CreateInstance<FilterEditorQueryOperatorsEventArgs>(CriteriaOperator.And(), FieldName);
            eventArgs.Operators = CreateInstance<FilterEditorOperatorItemList>(new List<FilterEditorOperatorItem> { new(FilterEditorOperatorType.Equal) });

            this.handler.SetOperators(eventArgs);

            Assert.That(eventArgs.Operators.Select(x => x.CustomFunctionName), Is.EqualTo(new[]
            {
                ParameterValueFilterOperatorHandler.ParameterValueLessThan,
                ParameterValueFilterOperatorHandler.ParameterValueLessOrEqual,
                ParameterValueFilterOperatorHandler.ParameterValueEqual,
                ParameterValueFilterOperatorHandler.ParameterValueGreaterOrEqual,
                ParameterValueFilterOperatorHandler.ParameterValueGreaterThan
            }));
        }

        [Test]
        public void VerifyParameterValueFunctions()
        {
            var issueFilter = $"[OwnerShortName] = 'COM' And {ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', 3) And {ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'power', 5)";

            Assert.That(Fit(issueFilter, this.lightComRow), Is.True);
            Assert.That(Fit(issueFilter, this.heavyComRow), Is.False);
            Assert.That(Fit(issueFilter, this.lightPwrRow), Is.False);
            Assert.That(Fit(issueFilter, this.unpublishedComRow), Is.False);

            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', '3')", this.lightComRow), Is.True);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', 'abc')", this.lightComRow), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'length', 100)", this.lightComRow), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessOrEqual}([Parameters], 'mass', 2.5)", this.lightComRow), Is.True);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueEqual}([Parameters], 'power', 4)", this.lightComRow), Is.True);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueGreaterOrEqual}([Parameters], 'mass', 10)", this.heavyComRow), Is.True);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueGreaterThan}([Parameters], 'mass', 10)", this.heavyComRow), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueGreaterThan}([Parameters], 'mass', 0)", new ParameterTestRowViewModel(new ElementDefinition(), this.session.Object)), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', #2026-01-01#)", this.lightComRow), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', '2,6')", this.lightComRow), Is.False);
        }

        [Test]
        public void VerifyParameterValueFunctionsWithSeveralValuesAndScales()
        {
            var gram = new RatioScale(Guid.NewGuid(), null, null) { ShortName = "g" };
            var elementDefinition = new ElementDefinition(Guid.NewGuid(), null, null);
            var optionDependentMass = CreateParameter(this.mass, "2");
            optionDependentMass.ValueSet.Add(new ParameterValueSet(Guid.NewGuid(), null, null) { Published = new ValueArray<string>(["10"]) });
            optionDependentMass.ValueSet.Add(new ParameterValueSet(Guid.NewGuid(), null, null) { Published = new ValueArray<string>(["-"]) });
            elementDefinition.Parameter.Add(optionDependentMass);
            elementDefinition.Parameter.Add(CreateParameter(this.power, "2500", gram));
            elementDefinition.Parameter.Add(CreateParameter(new BooleanParameterType(Guid.NewGuid(), null, null) { Name = "on" }, "true"));
            var row = new ParameterTestRowViewModel(elementDefinition, this.session.Object);

            // every option and state has to match; unpublished values are ignored
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', 3)", row), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'mass', 11)", row), Is.True);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueGreaterThan}([Parameters], 'mass', 1)", row), Is.True);

            // values are only compared within their scale
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'power', 5000)", row), Is.False);
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueLessThan}([Parameters], 'power [g]', 5000)", row), Is.True);

            // only quantities are compared
            Assert.That(Fit($"{ParameterValueFilterOperatorHandler.ParameterValueEqual}([Parameters], 'on', 1)", row), Is.False);
        }

        private static bool Fit(string filter, ParameterTestRowViewModel row)
        {
            return new ExpressionEvaluator(TypeDescriptor.GetProperties(typeof(ParameterTestRowViewModel)), CriteriaOperator.Parse(filter)).Fit(row);
        }

        private static T CreateInstance<T>(params object[] args)
        {
            var type = typeof(T);

            return (T)type.Assembly.CreateInstance(type.FullName, false, BindingFlags.Instance | BindingFlags.NonPublic, null, args, null, null);
        }

        private ParameterTestRowViewModel CreateRow(string owner, (string Mass, string Power) published)
        {
            var elementDefinition = new ElementDefinition(Guid.NewGuid(), null, null)
            {
                Owner = new DomainOfExpertise(Guid.NewGuid(), null, null) { ShortName = owner }
            };

            elementDefinition.Parameter.Add(CreateParameter(this.mass, published.Mass));
            elementDefinition.Parameter.Add(CreateParameter(this.power, published.Power));

            return new ParameterTestRowViewModel(elementDefinition, this.session.Object);
        }

        private static Parameter CreateParameter(ParameterType parameterType, string published, MeasurementScale scale = null)
        {
            var parameter = new Parameter(Guid.NewGuid(), null, null) { ParameterType = parameterType, Scale = scale };
            parameter.ValueSet.Add(new ParameterValueSet(Guid.NewGuid(), null, null) { Published = new ValueArray<string>([published]) });

            return parameter;
        }

        private class ParameterTestRowViewModel : RowViewModelBase<ElementDefinition>
        {
            public ParameterTestRowViewModel(ElementDefinition thing, ISession session) : base(thing, session, null)
            {
            }

            public IEnumerable<Parameter> Parameters => this.Thing?.Parameter;

            public string OwnerShortName => this.Thing?.Owner?.ShortName;
        }
    }
}
