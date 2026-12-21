// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueSetColumnSortFilterBehaviorTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Composition.Tests.Mvvm.Behaviours
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Windows;

    using CDP4Common.SiteDirectoryData;

    using CDP4Composition.Mvvm.Behaviours;

    using DevExpress.Data.Filtering;
    using DevExpress.Data.Filtering.Helpers;
    using DevExpress.Xpf.Grid;

    using NUnit.Framework;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ValueSetColumnSortFilterBehaviorTestFixture
    {
        private TreeListControl treeListControl;
        private TreeListColumn column;
        private ValueSetColumnSortFilterBehavior behavior;
        private EnumerationValueDefinition low;
        private EnumerationValueDefinition high;

        [SetUp]
        public void SetUp()
        {
            var uri = new Uri("http://test.com");

            this.low = new EnumerationValueDefinition(Guid.NewGuid(), null, uri) { Name = "low", ShortName = "l" };
            this.high = new EnumerationValueDefinition(Guid.NewGuid(), null, uri) { Name = "high", ShortName = "h" };

            this.treeListControl = new TreeListControl();
            this.column = new TreeListColumn { FieldName = "Manual" };
            this.treeListControl.Columns.Add(this.column);

            this.behavior = new ValueSetColumnSortFilterBehavior();
        }

        [Test]
        public void VerifyValueSetColumnSortFilterBehavior()
        {
            Assert.That(this.column.SortMode, Is.EqualTo(DevExpress.XtraGrid.ColumnSortMode.Default));
            Assert.That(this.column.ColumnFilterMode, Is.EqualTo(ColumnFilterMode.Value));

            this.behavior.Attach(this.column);

            Assert.That(this.column.SortMode, Is.EqualTo(DevExpress.XtraGrid.ColumnSortMode.DisplayText));
            Assert.That(this.column.ColumnFilterMode, Is.EqualTo(ColumnFilterMode.DisplayText));

            Assert.That(ValueSetColumnSortFilterBehavior.QueryDisplayText(this.high), Is.EqualTo("high"));
            Assert.That(ValueSetColumnSortFilterBehavior.QueryDisplayText(new List<EnumerationValueDefinition> { this.high, this.low }), Is.EqualTo("high | low"));
            Assert.That(ValueSetColumnSortFilterBehavior.QueryDisplayText(new List<EnumerationValueDefinition>()), Is.EqualTo("-"));
            Assert.That(ValueSetColumnSortFilterBehavior.QueryDisplayText(null), Is.Null);
            Assert.That(ValueSetColumnSortFilterBehavior.QueryDisplayText("a text value"), Is.Null);
            Assert.That(ValueSetColumnSortFilterBehavior.QueryDisplayText(true), Is.Null);

            Assert.That(ValueSetColumnSortFilterBehavior.HasValue("high | low", "high"), Is.True);
            Assert.That(ValueSetColumnSortFilterBehavior.HasValue("high | low", "low"), Is.True);
            Assert.That(ValueSetColumnSortFilterBehavior.HasValue("high | low", "medium"), Is.False);
            Assert.That(ValueSetColumnSortFilterBehavior.HasValue("high", "high"), Is.True);
            Assert.That(ValueSetColumnSortFilterBehavior.HasValue(null, "high"), Is.False);

            Assert.That(ValueSetColumnSortFilterBehavior.HasValue("a | b", "a | b"), Is.True);

            this.behavior.Detach();
        }

        [Test]
        public void VerifySubstituteCriteria()
        {
            this.behavior.Attach(this.column);

            var equality = this.behavior.SubstituteCriteria(new BinaryOperator("Manual", "high", BinaryOperatorType.Equal));

            Assert.That(Fits(equality, "high"), Is.True);
            Assert.That(Fits(equality, "high | low"), Is.True);
            Assert.That(Fits(equality, "low | medium"), Is.False);

            var anyOf = this.behavior.SubstituteCriteria(new InOperator("Manual", new CriteriaOperator[] { new OperandValue("high"), new OperandValue("medium") }));

            Assert.That(Fits(anyOf, "low | medium"), Is.True);
            Assert.That(Fits(anyOf, "high | low"), Is.True);
            Assert.That(Fits(anyOf, "low"), Is.False);

            var inequality = this.behavior.SubstituteCriteria(new BinaryOperator("Manual", "high", BinaryOperatorType.NotEqual));

            Assert.That(Fits(inequality, "high | low"), Is.False);
            Assert.That(Fits(inequality, "low"), Is.True);

            var nullValue = new BinaryOperator("Manual", (object)null, BinaryOperatorType.Equal);

            Assert.That(Text(this.behavior.SubstituteCriteria(nullValue)), Is.EqualTo(Text(nullValue)));

            var reversedOperands = new BinaryOperator(new OperandValue("high"), new OperandProperty("Manual"), BinaryOperatorType.Equal);

            Assert.That(Text(this.behavior.SubstituteCriteria(reversedOperands)), Is.EqualTo(Text(reversedOperands)));

            var otherColumn = new BinaryOperator("Name", "a name", BinaryOperatorType.Equal);

            Assert.That(Text(this.behavior.SubstituteCriteria(otherColumn)), Is.EqualTo(Text(otherColumn)));

            var combined = this.behavior.SubstituteCriteria(new GroupOperator(GroupOperatorType.And, new BinaryOperator("Manual", "high", BinaryOperatorType.Equal), otherColumn));

            Assert.That(Text(combined), Does.Contain(ValueSetColumnSortFilterBehavior.HasValueSetValueFunctionName));
            Assert.That(Text(combined), Does.Contain("Name"));
        }

        [Test]
        public void VerifyThatATreeListFiltersOnASingleEnumerationValue()
        {
            var medium = new EnumerationValueDefinition(Guid.NewGuid(), null, new Uri("http://test.com")) { Name = "medium", ShortName = "m" };

            var rows = new List<TestRow>
            {
                new TestRow { Name = "single", Manual = this.high },
                new TestRow { Name = "pair", Manual = new List<EnumerationValueDefinition> { this.high, this.low } },
                new TestRow { Name = "other pair", Manual = new List<EnumerationValueDefinition> { this.low, medium } },
                new TestRow { Name = "text", Manual = "a text value" }
            };

            this.treeListControl.ItemsSource = rows;
            this.treeListControl.Measure(new Size(800, 600));
            this.treeListControl.Arrange(new Rect(0, 0, 800, 600));
            this.treeListControl.UpdateLayout();

            this.behavior.Attach(this.column);

            this.treeListControl.FilterCriteria = new BinaryOperator("Manual", "high", BinaryOperatorType.Equal);
            this.treeListControl.UpdateLayout();

            Assert.That(this.VisibleRowNames(), Is.EqualTo(new[] { "single", "pair" }));

            this.treeListControl.FilterCriteria = new BinaryOperator("Manual", "medium", BinaryOperatorType.Equal);
            this.treeListControl.UpdateLayout();

            Assert.That(this.VisibleRowNames(), Is.EqualTo(new[] { "other pair" }));

            this.treeListControl.FilterCriteria = new BinaryOperator("Manual", "a text value", BinaryOperatorType.Equal);
            this.treeListControl.UpdateLayout();

            Assert.That(this.VisibleRowNames(), Is.EqualTo(new[] { "text" }));
        }

        private IReadOnlyList<string> VisibleRowNames()
        {
            return Enumerable.Range(0, this.treeListControl.VisibleRowCount)
                .Select(x => ((TestRow)this.treeListControl.GetRow(this.treeListControl.GetRowHandleByVisibleIndex(x))).Name)
                .ToList();
        }

        private static bool Fits(CriteriaOperator criteria, string manual)
        {
            var row = new TestRow { Manual = manual };

            return new ExpressionEvaluator(TypeDescriptor.GetProperties(row), criteria).Fit(row);
        }

        private static string Text(CriteriaOperator criteria)
        {
            return Convert.ToString((object)criteria);
        }

        private class TestRow
        {
            public object Manual { get; set; }

            public string Name { get; set; }
        }

    }
}
