// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementDefinitionDialogViewTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4EngineeringModel.Tests.Views
{
    using System.Threading;

    using CDP4EngineeringModel.Views;

    using DevExpress.Xpf.Bars;
    using DevExpress.Xpf.Editors.Settings;

    using NUnit.Framework;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ElementDefinitionDialogViewTestFixture
    {
        [Test]
        public void VerifyThatTheParameterTypeToAddComboIsSearchable()
        {
            var view = new ElementDefinitionDialog(true);

            var settings = (ComboBoxEditSettings)((BarEditItem)view.FindName("ParameterTypeToAdd")).EditSettings;

            // without AutoComplete an editable combo rejects every keystroke that is not yet a full item name (gh1581)
            Assert.That(settings.IsTextEditable, Is.True);
            Assert.That(settings.AutoComplete, Is.True);
            Assert.That(settings.IncrementalFiltering, Is.True);
            Assert.That(settings.ImmediatePopup, Is.True);
        }
    }
}
