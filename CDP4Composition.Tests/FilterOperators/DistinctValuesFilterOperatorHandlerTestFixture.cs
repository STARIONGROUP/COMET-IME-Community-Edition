// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DistinctValuesFilterOperatorHandlerTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Composition.Tests.FilterOperators
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Threading;

    using CDP4Common.CommonData;
    using CDP4Common.SiteDirectoryData;

    using CDP4Composition.FilterOperators;
    using CDP4Composition.Mvvm;

    using CDP4Dal;

    using DevExpress.Data.Filtering;
    using DevExpress.Xpf.Core.FilteringUI;

    using Moq;

    using NUnit.Framework;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class DistinctValuesFilterOperatorHandlerTestFixture
    {
        private Mock<ISession> session;
        private OwnerTestRowViewModel parentRow;

        [SetUp]
        public void SetUp()
        {
            this.session = new Mock<ISession>();
            this.session.Setup(x => x.CDPMessageBus).Returns(new CDPMessageBus());

            this.parentRow = this.CreateRow("SYS", null);

            this.parentRow.ContainedRows.Add(this.CreateRow("AOCS", this.parentRow));
            this.parentRow.ContainedRows.Add(this.CreateRow("SYS", this.parentRow));
            this.parentRow.ContainedRows.Add(this.CreateRow(string.Empty, this.parentRow));

            var grandChildParent = this.CreateRow("PROP", this.parentRow);
            grandChildParent.ContainedRows.Add(this.CreateRow("THERMAL", grandChildParent));
            this.parentRow.ContainedRows.Add(grandChildParent);
        }

        [Test]
        public void VerifyGetValues()
        {
            var handler = new DistinctValuesFilterOperatorHandler([this.parentRow], nameof(OwnerTestRowViewModel.Owner));

            Assert.That(handler.GetValues(), Is.EqualTo(new[] { "AOCS", "PROP", "SYS", "THERMAL" }), "every row of the sub-tree contributes, once, in alphabetical order, blanks excluded");

            var unknownField = new DistinctValuesFilterOperatorHandler([this.parentRow], "NoSuchColumn");

            Assert.That(unknownField.GetValues(), Is.Empty);
        }

        [Test]
        public void VerifySetOperatorsKeepsOnlyTheOperatorsThatMeanSomethingForAPickedValue()
        {
            var operators = this.CreateInstance<FilterEditorOperatorItemList>(new List<FilterEditorOperatorItem>
            {
                new FilterEditorOperatorItem(FilterEditorOperatorType.Greater),
                new FilterEditorOperatorItem(FilterEditorOperatorType.Between),
                new FilterEditorOperatorItem(FilterEditorOperatorType.Like)
            });

            var eventArgs = this.CreateInstance<FilterEditorQueryOperatorsEventArgs>(CriteriaOperator.And(), nameof(OwnerTestRowViewModel.Owner));
            eventArgs.Operators = operators;

            new DistinctValuesFilterOperatorHandler([this.parentRow], nameof(OwnerTestRowViewModel.Owner)).SetOperators(eventArgs);

            Assert.That(
                operators.Select(item => item.OperatorType),
                Is.EqualTo(new[]
                {
                    FilterEditorOperatorType.Equal,
                    FilterEditorOperatorType.NotEqual,
                    FilterEditorOperatorType.AnyOf,
                    FilterEditorOperatorType.NoneOf,
                    FilterEditorOperatorType.IsNullOrEmpty,
                    FilterEditorOperatorType.IsNotNullOrEmpty
                }),
                "a name picked from a list is never greater than, between or like another");
        }

        private OwnerTestRowViewModel CreateRow(string owner, IViewModelBase<Thing> containerViewModel)
        {
            return new OwnerTestRowViewModel(new Category(Guid.NewGuid(), null, null), this.session.Object, containerViewModel, owner);
        }

        private T CreateInstance<T>(params object[] args)
        {
            var type = typeof(T);

            var instance = type.Assembly.CreateInstance(
                type.FullName, false,
                BindingFlags.Instance | BindingFlags.NonPublic,
                null, args, null, null);

            return (T)instance;
        }

        private class OwnerTestRowViewModel : RowViewModelBase<Category>
        {
            public OwnerTestRowViewModel(Category thing, ISession session, IViewModelBase<Thing> containerViewModel, string owner)
                : base(thing, session, containerViewModel)
            {
                this.Owner = owner;
            }

            public string Owner { get; }
        }
    }
}
