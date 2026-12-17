// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfirmationDialogViewModelTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Antoine Théate, Omar Elebiary
//
//    This file is part of COMET-IME Community Edition.
//    The COMET-IME Community Edition is the Starion Concurrent Design Desktop Application and Excel Integration
//    compliant with ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The COMET-IME Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or any later version.
//
//    The COMET-IME Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//    GNU Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program. If not, see http://www.gnu.org/licenses/.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CDP4Composition.Tests.ViewModels
{
    using System;
    using System.Reactive.Linq;
    using System.Threading.Tasks;
    using System.Windows.Input;

    using CDP4Common.EngineeringModelData;

    using CDP4Composition.ViewModels;

    using NUnit.Framework;

    [TestFixture]
    public class ConfirmationDialogViewModelTestFixture
    {
        [Test]
        public async Task VerifyConfirmationDialogViewModel()
        {
            var elementUsage = new ElementUsage(Guid.NewGuid(), null, null);

            var deleteViewModel = new ConfirmationDialogViewModel(elementUsage);

            Assert.Multiple(() =>
            {
                Assert.That(deleteViewModel.Title, Is.EqualTo("Delete Item"));
                Assert.That(deleteViewModel.Message, Is.EqualTo("Are you sure you want to delete this item?"));
                Assert.That(deleteViewModel.DeletedThingText, Is.EqualTo("Element Usage"));
            });

            var customViewModel = new ConfirmationDialogViewModel(elementUsage, "the title", "the message");

            Assert.Multiple(() =>
            {
                Assert.That(customViewModel.Title, Is.EqualTo("the title"));
                Assert.That(customViewModel.Message, Is.EqualTo("the message"));
                Assert.That(customViewModel.DeletedThingText, Is.EqualTo("Element Usage"));
                Assert.That(((ICommand)customViewModel.YesCommand).CanExecute(null), Is.True);
                Assert.That(((ICommand)customViewModel.NoCommand).CanExecute(null), Is.True);
            });

            await customViewModel.YesCommand.Execute();
            Assert.That(customViewModel.DialogResult.Result, Is.True);

            await customViewModel.NoCommand.Execute();
            Assert.That(customViewModel.DialogResult.Result, Is.False);
        }
    }
}
