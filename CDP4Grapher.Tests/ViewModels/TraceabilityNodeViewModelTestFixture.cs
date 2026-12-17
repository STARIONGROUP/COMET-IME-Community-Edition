// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TraceabilityNodeViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Grapher.Tests.ViewModels
{
    using System;

    using CDP4Common.EngineeringModelData;

    using CDP4Grapher.Helpers;
    using CDP4Grapher.ViewModels;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="TraceabilityNodeViewModel"/> class
    /// </summary>
    [TestFixture]
    public class TraceabilityNodeViewModelTestFixture
    {
        private readonly Uri uri = new Uri("http://test.com");

        [Test]
        public void VerifyThatTheHiddenRelationshipIndicatorsFollowTheCounts()
        {
            var requirementsSpecification = new RequirementsSpecification(Guid.NewGuid(), null, this.uri) { ShortName = "spec", Name = "the specification" };

            var withoutHiddenRelationships = new TraceabilityNodeViewModel(new RelationshipGraphNode(requirementsSpecification, 0));

            Assert.That(withoutHiddenRelationships.HasHiddenIncomingRelationships, Is.False);
            Assert.That(withoutHiddenRelationships.HasHiddenOutgoingRelationships, Is.False);
            Assert.That(withoutHiddenRelationships.HiddenRelationshipsToolTip, Is.Null);

            var withHiddenIncomingRelationships = new TraceabilityNodeViewModel(new RelationshipGraphNode(requirementsSpecification, 0, 2, 0));

            Assert.That(withHiddenIncomingRelationships.HasHiddenIncomingRelationships, Is.True);
            Assert.That(withHiddenIncomingRelationships.HasHiddenOutgoingRelationships, Is.False);
            Assert.That(withHiddenIncomingRelationships.HiddenRelationshipsToolTip, Does.Contain("2 relationship(s) arriving"));

            var withHiddenOutgoingRelationships = new TraceabilityNodeViewModel(new RelationshipGraphNode(requirementsSpecification, 0, 0, 1));

            Assert.That(withHiddenOutgoingRelationships.HasHiddenIncomingRelationships, Is.False);
            Assert.That(withHiddenOutgoingRelationships.HasHiddenOutgoingRelationships, Is.True);
            Assert.That(withHiddenOutgoingRelationships.HiddenRelationshipsToolTip, Does.Contain("1 relationship(s) leaving"));

            var withBoth = new TraceabilityNodeViewModel(new RelationshipGraphNode(requirementsSpecification, 0, 2, 3));

            Assert.That(withBoth.HasHiddenIncomingRelationships, Is.True);
            Assert.That(withBoth.HasHiddenOutgoingRelationships, Is.True);
            Assert.That(withBoth.HiddenRelationshipsToolTip, Does.Contain("3 relationship(s) leaving"));
        }
    }
}
