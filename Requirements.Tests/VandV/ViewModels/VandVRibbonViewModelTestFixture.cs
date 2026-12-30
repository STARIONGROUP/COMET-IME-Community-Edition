// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VandVRibbonViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Requirements.Tests.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reactive.Concurrency;

    using CDP4Requirements.ViewModels;

    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;
    using CDP4Composition.PluginSettingService;

    using CDP4Dal;
    using CDP4Dal.Events;

    using CommonServiceLocator;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    /// <summary>
    /// Suite of tests for the <see cref="VandVRibbonViewModel"/> class.
    /// </summary>
    [TestFixture]
    public class VandVRibbonViewModelTestFixture
    {
        private readonly Uri uri = new Uri("http://test.com");

        private CDPMessageBus messageBus;
        private Assembler assembler;
        private Mock<ISession> session;
        private EngineeringModel model;
        private Iteration firstIteration;
        private Iteration secondIteration;

        [SetUp]
        public void SetUp()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            var serviceLocator = new Mock<IServiceLocator>();
            serviceLocator.Setup(x => x.GetInstance<IPanelNavigationService>()).Returns(new Mock<IPanelNavigationService>().Object);
            serviceLocator.Setup(x => x.GetInstance<IThingDialogNavigationService>()).Returns(new Mock<IThingDialogNavigationService>().Object);
            serviceLocator.Setup(x => x.GetInstance<IDialogNavigationService>()).Returns(new Mock<IDialogNavigationService>().Object);
            serviceLocator.Setup(x => x.GetInstance<IPluginSettingsService>()).Returns(new Mock<IPluginSettingsService>().Object);
            ServiceLocator.SetLocatorProvider(() => serviceLocator.Object);

            this.messageBus = new CDPMessageBus();
            this.assembler = new Assembler(this.uri, this.messageBus);

            this.session = new Mock<ISession>();
            this.session.Setup(x => x.Assembler).Returns(this.assembler);
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>());
            this.session.Setup(x => x.IsVersionSupported(It.IsAny<Version>())).Returns(true);

            this.model = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                EngineeringModelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "model" }
            };

            this.firstIteration = this.AddIteration();
            this.secondIteration = this.AddIteration();
        }

        [TearDown]
        public void TearDown()
        {
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public void VerifyThatOnlyModelsOfASupportedSessionAreOffered()
        {
            var ribbon = new VandVRibbonViewModel(this.messageBus);

            this.session.Setup(x => x.IsVersionSupported(It.IsAny<Version>())).Returns(false);
            this.messageBus.SendMessage(new SessionEvent(this.session.Object, SessionStatus.Open));
            this.OpenModel();

            Assert.That(ribbon.OpenModels, Is.Empty, "the set-up must not be offered where the V&V panels are not");

            this.session.Setup(x => x.IsVersionSupported(It.IsAny<Version>())).Returns(true);
            this.messageBus.SendMessage(new SessionEvent(this.session.Object, SessionStatus.Open));
            this.OpenModel();

            Assert.Multiple(() =>
            {
                Assert.That(ribbon.OpenModels.Single().Model, Is.SameAs(this.model));
                Assert.That(ribbon.HasModels, Is.True);
            });
        }

        [Test]
        public void VerifyThatAModelIsOfferedForAsLongAsOneOfItsIterationsIsOpen()
        {
            var ribbon = new VandVRibbonViewModel(this.messageBus);

            this.messageBus.SendMessage(new SessionEvent(this.session.Object, SessionStatus.Open));
            this.OpenModel();
            this.messageBus.SendObjectChangeEvent(this.secondIteration, EventKind.Added);

            Assert.That(ribbon.OpenModels, Has.Count.EqualTo(1), "two iterations of one model share one set-up");

            this.messageBus.SendObjectChangeEvent(this.firstIteration, EventKind.Removed);

            Assert.That(ribbon.OpenModels, Has.Count.EqualTo(1), "the model is still open through its other iteration");

            // closing a model removes its iterations only: the engineering model itself stays in the cache and is
            // never reported as removed, nor as added when the model is opened again
            this.messageBus.SendObjectChangeEvent(this.secondIteration, EventKind.Removed);

            Assert.Multiple(() =>
            {
                Assert.That(ribbon.OpenModels, Is.Empty);
                Assert.That(ribbon.HasModels, Is.False, "the button must grey out along with the ones next to it");
            });

            this.messageBus.SendObjectChangeEvent(this.firstIteration, EventKind.Added);

            Assert.That(ribbon.OpenModels.Single().Model, Is.SameAs(this.model), "reopening the model offers it again");
        }

        private void OpenModel()
        {
            this.messageBus.SendObjectChangeEvent(this.model, EventKind.Added);
            this.messageBus.SendObjectChangeEvent(this.firstIteration, EventKind.Added);
        }

        private Iteration AddIteration()
        {
            var iterationSetup = new IterationSetup(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.model.EngineeringModelSetup.IterationSetup.Add(iterationSetup);

            var iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri) { IterationSetup = iterationSetup };
            this.model.Iteration.Add(iteration);

            return iteration;
        }
    }
}
