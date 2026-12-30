// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementDefinitionsBrowserSelectionTestFixture.cs" company="Starion Group S.A.">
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
    using System;
    using System.Collections.Generic;
    using System.Reactive.Concurrency;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.DragDrop;

    using CDP4Dal;
    using CDP4Dal.Permission;

    using CDP4EngineeringModel.ViewModels;
    using CDP4EngineeringModel.Views;

    using CommonServiceLocator;

    using DevExpress.Xpf.Grid;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ElementDefinitionsBrowserSelectionTestFixture
    {
        private Uri uri;
        private CDPMessageBus messageBus;
        private Assembler assembler;
        private Mock<ISession> session;
        private Iteration iteration;
        private DomainOfExpertise domain;

        [SetUp]
        public void Setup()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            this.uri = new Uri("http://test.com");
            this.messageBus = new CDPMessageBus();
            this.assembler = new Assembler(this.uri, this.messageBus);

            var siteDirectory = new SiteDirectory(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var person = new Person(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "p" };
            siteDirectory.Person.Add(person);

            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "TestDoE", ShortName = "doe" };
            siteDirectory.Domain.Add(this.domain);

            var siteRdl = new SiteReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri);
            siteDirectory.SiteReferenceDataLibrary.Add(siteRdl);

            var model = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);
            model.Iteration.Add(this.iteration);

            var iterationSetup = new IterationSetup(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iteration.IterationSetup = iterationSetup;

            var modelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "ModelSetup" };
            modelSetup.IterationSetup.Add(iterationSetup);
            modelSetup.RequiredRdl.Add(new ModelReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri) { RequiredRdl = siteRdl });

            var participant = new Participant(Guid.NewGuid(), this.assembler.Cache, this.uri) { Person = person };
            participant.Domain.Add(this.domain);
            modelSetup.Participant.Add(participant);

            model.EngineeringModelSetup = modelSetup;

            var permissionService = new Mock<IPermissionService>();
            permissionService.Setup(x => x.CanRead(It.IsAny<Thing>())).Returns(true);
            permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);
            permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);

            this.session = new Mock<ISession>();
            this.session.Setup(x => x.ActivePerson).Returns(person);
            this.session.Setup(x => x.PermissionService).Returns(permissionService.Object);
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);
            this.session.Setup(x => x.Assembler).Returns(this.assembler);
            this.session.Setup(x => x.DataSourceUri).Returns(this.uri.ToString);
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.domain);
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>> { { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, participant) } });

            this.assembler.Cache.TryAdd(new CacheKey(this.iteration.Iid, null), new Lazy<Thing>(() => this.iteration));
            this.assembler.Cache.TryAdd(new CacheKey(model.Iid, null), new Lazy<Thing>(() => model));

            ServiceLocator.SetLocatorProvider(() => new Mock<IServiceLocator>().Object);

            if (Application.Current == null)
            {
                new Application();
            }
        }

        [TearDown]
        public void TearDown()
        {
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public async Task VerifyThatAMultiRowSelectionIsNotCollapsedByTheFocusedRow()
        {
            for (var index = 0; index < 6; index++)
            {
                this.iteration.Element.Add(new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri)
                {
                    Name = $"ed-{index:00}",
                    ShortName = $"ed{index:00}",
                    Owner = this.domain
                });
            }

            var viewModel = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.WaitForLoad(viewModel);

            var view = new ElementDefinitionsBrowser(true) { DataContext = viewModel };
            view.Measure(new Size(1200, 800));
            view.Arrange(new Rect(0, 0, 1200, 800));
            view.UpdateLayout();

            var treeList = (TreeListControl)view.FindName("TreeList");

            Assert.That(SelectionHelper.IsMultiSelectEnabled(treeList), Is.True, "the tree is expected to allow a multi-row selection");

            foreach (var name in new[] { "ed-01", "ed-02", "ed-03", "ed-04" })
            {
                treeList.SelectedItems.Add(treeList.GetRow(treeList.FindRowByValue("Name", name)));
            }

            // the last of those clicks also moves the focused row within the selection
            treeList.View.FocusedRowHandle = treeList.FindRowByValue("Name", "ed-04");
            view.UpdateLayout();

            // DragInfo carries the grid's whole selection, so copying several Element Definitions at once relies on it
            Assert.That(SelectionHelper.GetSelectedItems(treeList).Count, Is.EqualTo(4));
            Assert.That(viewModel.SelectedRows.Count, Is.EqualTo(4));
        }

        private async Task WaitForLoad(ElementDefinitionsBrowserViewModel viewModel)
        {
            for (var index = 0; index < 50 && viewModel.SingleRunBackgroundWorker != null; index++)
            {
                await Task.Delay(100);
            }
        }
    }
}
