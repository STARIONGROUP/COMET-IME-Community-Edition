// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumerationValueDisplayTextBehaviorTestFixture.cs" company="Starion Group S.A.">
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

    using CDP4Common.SiteDirectoryData;

    using CDP4Composition.Mvvm.Behaviours;

    using NUnit.Framework;

    [TestFixture]
    public class EnumerationValueDisplayTextBehaviorTestFixture
    {
        [Test]
        public void VerifyGetDisplayText()
        {
            var low = new EnumerationValueDefinition(Guid.NewGuid(), null, null) { ShortName = "lo", Name = "Low" };
            var high = new EnumerationValueDefinition(Guid.NewGuid(), null, null) { ShortName = "hi", Name = "High" };

            Assert.Multiple(() =>
            {
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(low), Is.EqualTo("Low"));
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(new List<EnumerationValueDefinition> { low, high }), Is.EqualTo("Low;High"));
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(new List<EnumerationValueDefinition>()), Is.EqualTo("-"));
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(new List<object> { low, high }), Is.EqualTo("Low;High"));
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(new List<object>()), Is.Null);
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(new List<object> { low, "hi" }), Is.Null);
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText("lo"), Is.Null);
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(true), Is.Null);
                Assert.That(EnumerationValueDisplayTextBehavior.GetDisplayText(null), Is.Null);
            });
        }
    }
}
