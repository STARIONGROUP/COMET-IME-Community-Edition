// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementDefinitionBrowserViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4EngineeringModel.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reactive;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Input;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.ReportingData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4CommonView.ViewModels;

    using CDP4Composition.DragDrop;
    using CDP4Composition.Events;
    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;
    using CDP4Composition.ViewModels;

    using CDP4Dal;
    using CDP4Dal.Events;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using CDP4DalCommon.Protocol.Operations;

    using CDP4EngineeringModel.Services;
    using CDP4EngineeringModel.Utilities;
    using CDP4EngineeringModel.ViewModels;

    using CommonServiceLocator;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    /// <summary>
    /// Suite of tests for the <see cref="ElementDefinitionBrowserViewModel"/> class.
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ElementDefinitionBrowserViewModelTestFixture
    {
        private Mock<IPanelNavigationService> panelNavigationService;
        private Mock<IThingDialogNavigationService> thingDialogNavigationService;
        private Mock<IDialogNavigationService> dialogNavigationService;
        private Mock<IParameterSubscriptionBatchService> parameterSubscriptionBatchService;
        private Mock<IChangeOwnershipBatchService> changeOwnershipBatchService;
        private Mock<IServiceLocator> serviceLocator;
        private Mock<IObfuscationService> obfuscationService;

        private SiteDirectory sitedir;
        private EngineeringModel model;
        private Person person;
        private List<Thing> cache;

        private EngineeringModelSetup engineeringModelSetup;
        private ModelReferenceDataLibrary mrdl;
        private SiteReferenceDataLibrary srdl;
        private Iteration iteration;
        private ElementDefinition elementDef;
        private Participant participant;
        private Uri uri;
        private DomainOfExpertise domain;
        private Mock<ISession> session;
        private Assembler assembler;
        private Mock<IPermissionService> permissionService;
        private TextParameterType pt;
        private readonly PropertyInfo rev = typeof(Thing).GetProperty("RevisionNumber");
        private CDPMessageBus messageBus;
        private static readonly Application application = new Application();

        [SetUp]
        public void Setup()
        {
            ParameterClipboard.CopiedThing = null;

            this.cache = new List<Thing>();
            this.messageBus = new CDPMessageBus();

            RxApp.MainThreadScheduler = Scheduler.CurrentThread;
            this.session = new Mock<ISession>();
            this.uri = new Uri("http://test.com");
            this.assembler = new Assembler(this.uri, this.messageBus);
            this.panelNavigationService = new Mock<IPanelNavigationService>();
            this.obfuscationService = new Mock<IObfuscationService>();

            this.sitedir = new SiteDirectory(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.pt = new TextParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.person = new Person(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.sitedir.Person.Add(this.person);
            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "TestDoE" };
            this.sitedir.Domain.Add(this.domain);

            this.session.Setup(x => x.ActivePerson).Returns(this.person);
            this.model = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.elementDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "1",
                Owner = this.domain,
                Container = this.iteration
            };

            this.participant = new Participant(Guid.NewGuid(), this.assembler.Cache, this.uri) { Person = this.person };
            this.participant.Domain.Add(this.domain);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = this.pt,
                Owner = this.elementDef.Owner
            };

            var parameterOverride = new ParameterOverride(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain, Parameter = parameter };
            var elementUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri) { ElementDefinition = this.elementDef };
            elementUsage.ParameterOverride.Add(parameterOverride);
            this.elementDef.ContainedElement.Add(elementUsage);

            this.model.Iteration.Add(this.iteration);

            var iterationSetup = new IterationSetup(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iteration.IterationSetup = iterationSetup;

            this.engineeringModelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "ModelSetup" };
            this.engineeringModelSetup.IterationSetup.Add(iterationSetup);

            this.srdl = new SiteReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.sitedir.SiteReferenceDataLibrary.Add(this.srdl);
            this.srdl.ParameterType.Add(this.pt);

            this.mrdl = new ModelReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                RequiredRdl = this.srdl
            };

            this.engineeringModelSetup.RequiredRdl.Add(this.mrdl);

            this.model.EngineeringModelSetup = this.engineeringModelSetup;
            this.model.EngineeringModelSetup.Participant.Add(this.participant);
            this.permissionService = new Mock<IPermissionService>();

            this.permissionService.Setup(x => x.CanRead(It.IsAny<Thing>())).Returns(true);
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);
            this.session.Setup(x => x.PermissionService).Returns(this.permissionService.Object);
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>> { { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, this.participant) } });
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.domain);
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);

            this.assembler.Cache.TryAdd(new CacheKey(this.iteration.Iid, null), new Lazy<Thing>(() => this.iteration));
            this.assembler.Cache.TryAdd(new CacheKey(this.model.Iid, null), new Lazy<Thing>(() => this.model));

            this.session.Setup(x => x.Assembler).Returns(this.assembler);
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);

            this.thingDialogNavigationService = new Mock<IThingDialogNavigationService>();
            this.dialogNavigationService = new Mock<IDialogNavigationService>();

            this.parameterSubscriptionBatchService = new Mock<IParameterSubscriptionBatchService>();
            this.changeOwnershipBatchService = new Mock<IChangeOwnershipBatchService>();

            this.serviceLocator = new Mock<IServiceLocator>();
            ServiceLocator.SetLocatorProvider(() => this.serviceLocator.Object);

            if (Application.Current == null)
            {
                new Application();
            }
        }

        [TearDown]
        public void TearDown()
        {
            ParameterClipboard.CopiedThing = null;
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public async Task VerifyThatElementDefArePopulatedFromEvent()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            this.rev.SetValue(this.iteration, 50);
            this.iteration.Element.Add(this.elementDef);
            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreEqual(1, vm.ElementDefinitionRowViewModels.Count);

            this.rev.SetValue(this.iteration, 51);
            this.iteration.Element.Remove(this.elementDef);
            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);

            Assert.AreEqual(0, vm.ElementDefinitionRowViewModels.Count);
        }

        [Test]
        public async Task VerifyThatElementDefArePopulated()
        {
            this.iteration.Element.Add(this.elementDef);
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);

            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual(1, vm.ElementDefinitionRowViewModels.Count);

            Assert.IsNotNull(vm.Caption);
            Assert.IsNotNull(vm.ToolTip);
            Assert.IsNotNull(vm.DataSource);
            Assert.IsNotNull(vm.CurrentModel);
            Assert.IsNotNull(vm.DomainOfExpertise);
            Assert.AreEqual(0, vm.CurrentIteration);

            var row = (ElementDefinitionRowViewModel)vm.ElementDefinitionRowViewModels.First();
            Assert.That(row.Name, Is.Not.Null.Or.Empty);
            Assert.IsNotNull(row.Owner);

            this.elementDef.Name = "updated";
            this.elementDef.Owner = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "test" };

            // workaround to modify a read-only field
            this.rev.SetValue(this.elementDef, 50);
            this.messageBus.SendObjectChangeEvent(this.elementDef, EventKind.Updated);

            Assert.AreEqual(this.elementDef.Name, row.Name);
            Assert.AreSame(this.elementDef.Owner, row.Owner);
        }

        [Test]
        public void VerifyHighlightElementUsagesEventIsSent()
        {
            var eu1 = new ElementDefinition();
            var eu2 = new ElementDefinition();

            this.messageBus.Listen<ElementUsageHighlightEvent>().Subscribe(x => this.OnElementUsageHighlightEvent(x.ElementDefinition));

            this.messageBus.SendMessage(new ElementUsageHighlightEvent(eu1));
            Assert.AreEqual(1, this.cache.Count);

            this.messageBus.SendMessage(new ElementUsageHighlightEvent(eu2));
            Assert.AreEqual(2, this.cache.Count);
        }

        private void OnElementUsageHighlightEvent(Thing highlightedThings)
        {
            this.cache.Add(highlightedThings);
        }

        [Test]
        public async Task VerifyThatParticipantWithoutDomainSelectedCannotDropOnElementDefBrowser()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var simpleQuantityKind = new SimpleQuantityKind(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var ratioScale = new RatioScale(Guid.NewGuid(), this.assembler.Cache, this.uri);
            simpleQuantityKind.DefaultScale = ratioScale;
            var payload = new Tuple<ParameterType, MeasurementScale>(simpleQuantityKind, ratioScale);
            var dropInfo = new Mock<IDropInfo>();
            dropInfo.Setup(x => x.Payload).Returns(payload);
            dropInfo.SetupProperty(x => x.Effects);

            vm.DragOver(dropInfo.Object);

            Assert.AreEqual(dropInfo.Object.Effects, DragDropEffects.None);
        }

        [Test]
        public async Task VerifyThatDragWorks()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, this.panelNavigationService.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var draginfo = new Mock<IDragInfo>();
            var dragSource = new Mock<IDragSource>();

            draginfo.Setup(x => x.Payload).Returns(dragSource.Object);

            vm.StartDrag(draginfo.Object);
            dragSource.Verify(x => x.StartDrag(draginfo.Object));
        }

        [Test]
        public async Task VerifyThatDropsWorkDomain()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();
            var droptarget = new Mock<IDropTarget>();

            dropinfo.Setup(x => x.TargetItem).Returns(droptarget.Object);
            droptarget.Setup(x => x.Drop(It.IsAny<IDropInfo>())).Throws(new Exception("ex"));

            await vm.Drop(dropinfo.Object);
            droptarget.Verify(x => x.Drop(dropinfo.Object));

            Assert.AreEqual("ex", vm.Feedback);
        }

        [Test]
        public async Task VerifyThatDropsWorkIfNoDomain()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();
            var droptarget = new Mock<IDropTarget>();

            dropinfo.Setup(x => x.TargetItem).Returns(droptarget.Object);

            await vm.Drop(dropinfo.Object);
            droptarget.Verify(x => x.Drop(dropinfo.Object), Times.Once);
        }

        [Test]
        public async Task VerifyCreateParameterOverride()
        {
            var browser = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, this.panelNavigationService.Object, null, null, null, null);
            await this.DelayedCheck(() => browser.SingleRunBackgroundWorker == null);

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.elementDef.Owner, ElementDefinition = this.elementDef, Container = this.elementDef };
            var usageRow = new ElementUsageRowViewModel(elementUsage, this.elementDef.Owner, this.session.Object, null, this.obfuscationService.Object);
            var qk = new SimpleQuantityKind();

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = qk,
                Owner = this.elementDef.Owner
            };

            var parameterRow = new ParameterRowViewModel(parameter, this.session.Object, usageRow, false);
            Assert.IsFalse(((ICommand)browser.CreateOverrideCommand).CanExecute(null));
            browser.SelectedThing = parameterRow;
            Assert.IsTrue(((ICommand)browser.CreateOverrideCommand).CanExecute(null));
            await browser.CreateOverrideCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));

            browser.SelectedThing = null;
            browser.ComputePermission();
            await browser.CreateOverrideCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            var paramtType = new CompoundParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);
            paramtType.Component.Add(new ParameterTypeComponent(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri), Scale = null });
            parameter.ParameterType = paramtType;

            var elementDefRow = new ElementDefinitionRowViewModel(this.elementDef, this.elementDef.Owner, this.session.Object, null, this.obfuscationService.Object);
            var parameterValueBaseRow = new ParameterComponentValueRowViewModel(parameter, 0, this.session.Object, null, null, elementDefRow, false);
            browser.SelectedThing = parameterValueBaseRow;
            browser.ComputePermission();
            await browser.CreateOverrideCommand.Execute();

            var parameterOverride = new ParameterOverride(Guid.NewGuid(), this.assembler.Cache, this.uri) { Parameter = parameter, Owner = this.elementDef.Owner };
            parameterValueBaseRow = new ParameterComponentValueRowViewModel(parameterOverride, 0, this.session.Object, null, null, usageRow, false);
            browser.SelectedThing = parameterValueBaseRow;
            await browser.CreateOverrideCommand.Execute();
        }

        [Test]
        public async Task VerifyThatActiveDomainIsDisplayed()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "domain" };
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(domainOfExpertise);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);

            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual("domain []", vm.DomainOfExpertise);

            domainOfExpertise = null;
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(domainOfExpertise);

            vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);

            await this.DelayedCheck(() => false, 5);

            Assert.AreEqual("None", vm.DomainOfExpertise);
        }

        [Test]
        public async Task VerifThatIfDomainIsRenamedBrowserIsUpdated()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "System", ShortName = "SYS" };
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(domainOfExpertise);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual("System [SYS]", vm.DomainOfExpertise);

            domainOfExpertise.Name = "Systems";
            this.rev.SetValue(domainOfExpertise, 50);

            this.messageBus.SendObjectChangeEvent(domainOfExpertise, EventKind.Updated);
            Assert.AreEqual("Systems [SYS]", vm.DomainOfExpertise);
        }

        [Test]
        public async Task VerifyThatIfEngineeringModelSetupIsChangedBrowserIsUpdated()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "System", ShortName = "SYS" };
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(domainOfExpertise);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual("ModelSetup", vm.CurrentModel);

            this.engineeringModelSetup.Name = "testing";
            this.rev.SetValue(this.engineeringModelSetup, 50);

            this.messageBus.SendObjectChangeEvent(this.engineeringModelSetup, EventKind.Updated);
            Assert.AreEqual("testing", vm.CurrentModel);
        }

        [Test]
        public async Task VerifyThatDragOverWorksWithDropTarget()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();

            var target = new Mock<IDropTarget>();
            dropinfo.Setup(x => x.TargetItem).Returns(target.Object);

            dropinfo.SetupProperty(x => x.Effects);
            vm.DragOver(dropinfo.Object);

            target.Verify(x => x.DragOver(dropinfo.Object));
        }

        [Test]
        public async Task VerifyThatDragOverWorksWithoutDropTarget()
        {
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();

            dropinfo.Setup(x => x.Payload).Returns(this.elementDef);
            dropinfo.SetupProperty(x => x.Effects);
            dropinfo.Object.Effects = DragDropEffects.All;

            vm.DragOver(dropinfo.Object);
            Assert.AreNotEqual(DragDropEffects.All, dropinfo.Object.Effects);
        }

        [Test]
        public async Task VerifyDropElementDef()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.sitedir.Domain.Add(domainOfExpertise);
            this.engineeringModelSetup.ActiveDomain.Add(domainOfExpertise);

            var model2 = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var modelsetup2 = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                EngineeringModelIid = model2.Iid
            };

            model2.EngineeringModelSetup = modelsetup2;
            modelsetup2.ActiveDomain.Add(domainOfExpertise);

            this.sitedir.Model.Add(modelsetup2);

            var model2Iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var def = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Owner = domainOfExpertise
            };

            model2.Iteration.Add(model2Iteration);
            model2Iteration.Element.Add(def);

            this.assembler.Cache.TryAdd(new CacheKey(model2.Iid, null), new Lazy<Thing>(() => model2));
            this.assembler.Cache.TryAdd(new CacheKey(model2Iteration.Iid, null), new Lazy<Thing>(() => model2Iteration));
            this.assembler.Cache.TryAdd(new CacheKey(def.Iid, model2Iteration.Iid), new Lazy<Thing>(() => def));

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();

            this.session.Setup(x => x.OpenIterations)
                .Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>
                {
                    { this.iteration, new Tuple<DomainOfExpertise, Participant>(domainOfExpertise, null) },
                    { model2Iteration, new Tuple<DomainOfExpertise, Participant>(domainOfExpertise, null) }
                });

            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);

            dropinfo.Setup(x => x.Payload).Returns(def);
            dropinfo.Setup(x => x.KeyStates).Returns(DragDropKeyStates.LeftMouseButton);

            dropinfo.SetupProperty(x => x.Effects);
            dropinfo.Object.Effects = DragDropEffects.All;

            await vm.Drop(dropinfo.Object);
            Assert.That(vm.Feedback, Is.Null.Or.Empty);
        }

        [Test]
        public async Task VerifyDropElementDefExceptionCaught()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.sitedir.Domain.Add(domainOfExpertise);
            this.engineeringModelSetup.ActiveDomain.Add(domainOfExpertise);

            var model2 = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var modelsetup2 = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                EngineeringModelIid = model2.Iid
            };

            model2.EngineeringModelSetup = modelsetup2;
            modelsetup2.ActiveDomain.Add(domainOfExpertise);

            this.sitedir.Model.Add(modelsetup2);

            var model2Iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var def = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Owner = domainOfExpertise
            };

            model2.Iteration.Add(model2Iteration);
            model2Iteration.Element.Add(def);

            this.assembler.Cache.TryAdd(new CacheKey(model2.Iid, null), new Lazy<Thing>(() => model2));
            this.assembler.Cache.TryAdd(new CacheKey(model2Iteration.Iid, null), new Lazy<Thing>(() => model2Iteration));
            this.assembler.Cache.TryAdd(new CacheKey(def.Iid, model2Iteration.Iid), new Lazy<Thing>(() => def));

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();

            this.session.Setup(x => x.OpenIterations)
                .Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>
                {
                    { this.iteration, new Tuple<DomainOfExpertise, Participant>(domainOfExpertise, null) },
                    { model2Iteration, new Tuple<DomainOfExpertise, Participant>(domainOfExpertise, null) }
                });

            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);

            dropinfo.Setup(x => x.Payload).Returns(def);

            dropinfo.SetupProperty(x => x.Effects);
            dropinfo.Object.Effects = DragDropEffects.All;
            dropinfo.Setup(x => x.KeyStates).Returns(DragDropKeyStates.LeftMouseButton);

            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Throws(new Exception("test"));

            await vm.Drop(dropinfo.Object);
            Assert.AreEqual("test", vm.Feedback);
        }

        [Test]
        public async Task VerifyThatContextMenuIsPopulated()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ParameterType = this.pt
            };

            var def2 = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var parameter2 = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var usage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var paramOverride = new ParameterOverride(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Parameter = parameter2
            };

            parameter2.ParameterType = this.pt;

            var usage2 = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ElementDefinition = def2
            };

            def2.Parameter.Add(parameter2);
            usage.ParameterOverride.Add(paramOverride);
            usage.ElementDefinition = def2;

            this.elementDef.Parameter.Add(parameter);
            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.ContainedElement.Add(usage);
            this.elementDef.ContainedElement.Add(usage2);

            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(def2);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.PopulateContextMenu();

            Assert.AreEqual(2, vm.ContextMenu.Count);

            var defRow = vm.ElementDefinitionRowViewModels.Last();

            vm.SelectedThing = defRow;
            vm.PopulateContextMenu();
            Assert.AreEqual(17, vm.ContextMenu.Count);
            vm.SelectedThing = defRow.ContainedRows[0];
            vm.PopulateContextMenu();
            Assert.AreEqual(12, vm.ContextMenu.Count);

            vm.SelectedThing = defRow.ContainedRows[1];
            vm.PopulateContextMenu();
            Assert.AreEqual(12, vm.ContextMenu.Count);

            var usageRow = defRow.ContainedRows[2];
            var usage2Row = defRow.ContainedRows[3];

            vm.SelectedThing = usageRow;
            vm.PopulateContextMenu();
            Assert.AreEqual(8, vm.ContextMenu.Count);

            vm.SelectedThing = usageRow.ContainedRows.Single();
            vm.PopulateContextMenu();
            Assert.AreEqual(12, vm.ContextMenu.Count);

            vm.SelectedThing = usage2Row.ContainedRows.Single();
            vm.PopulateContextMenu();
            Assert.AreEqual(10, vm.ContextMenu.Count);

            vm.Dispose();
        }

        [Test]
        public async Task VerifyThatExpandAllAndCollapseAllRowsCommandsWork()
        {
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ParameterType = this.pt
            };

            var def2 = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var usage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ElementDefinition = def2
            };

            this.elementDef.Parameter.Add(parameter);
            this.elementDef.ContainedElement.Add(usage);

            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(def2);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var defRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == this.elementDef);

            await vm.ExpandAllRowsCommand.Execute();

            Assert.IsTrue(vm.ElementDefinitionRowViewModels.All(x => x.IsExpanded));
            Assert.IsTrue(defRow.ContainedRows.All(x => x.IsExpanded));

            await vm.CollapseAllRowsCommand.Execute();

            Assert.IsTrue(vm.ElementDefinitionRowViewModels.All(x => !x.IsExpanded));
            Assert.IsTrue(defRow.ContainedRows.All(x => !x.IsExpanded));

            vm.SelectedThing = defRow;
            vm.PopulateContextMenu();

            Assert.IsTrue(vm.ContextMenu.Any(x => x.Header == "Expand All Rows"));
            Assert.IsTrue(vm.ContextMenu.Any(x => x.Header == "Collapse All Rows"));

            vm.Dispose();
        }

        [Test]
        public async Task VerifyThatSetTopElementWorks()
        {
            var def2 = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(def2);

            this.iteration.TopElement = this.elementDef;

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);

            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var defRow = (ElementDefinitionRowViewModel)vm.ElementDefinitionRowViewModels.Single(x => x.Thing.Iid == this.elementDef.Iid);
            var def2Row = (ElementDefinitionRowViewModel)vm.ElementDefinitionRowViewModels.Single(x => x.Thing.Iid == def2.Iid);
            Assert.IsTrue(defRow.IsTopElement);
            Assert.IsFalse(def2Row.IsTopElement);

            this.iteration.TopElement = def2;
            this.rev.SetValue(this.iteration, 50);
            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.IsFalse(defRow.IsTopElement);
            Assert.IsTrue(def2Row.IsTopElement);

            this.iteration.Element.Remove(def2);
            this.rev.SetValue(this.iteration, 51);
            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.IsTrue(def2Row.IsTopElement);
        }

        [Test]
        public async Task VerifyThatSubscriptionCommandWorks()
        {
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);

            this.session
                .Setup(x => x.OpenIterations)
                .Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>
                {
                    { this.iteration, new Tuple<DomainOfExpertise, Participant>(new DomainOfExpertise(), null) }
                });

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt };

            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.IsFalse(((ICommand)vm.CreateSubscriptionCommand).CanExecute(null));

            var defRow = vm.ElementDefinitionRowViewModels.First();
            vm.SelectedThing = defRow.ContainedRows.First();
            vm.ComputePermission();
            vm.PopulateContextMenu();

            Assert.IsTrue(((ICommand)vm.CreateSubscriptionCommand).CanExecute(null));
            await vm.CreateSubscriptionCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));

            vm.SelectedThing = null;
            await vm.CreateSubscriptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            vm.SelectedThing = defRow;
            await vm.CreateSubscriptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            // Assert that is possible to subscribe to a ParameterOverride that is not owned by the current domain
            var parameterOverrideRow = defRow.ContainedRows.Last().ContainedRows.Last();
            vm.SelectedThing = parameterOverrideRow;
            vm.ComputePermission();
            Assert.IsTrue(vm.CanCreateSubscription);

            // Assert that is NOT possible to subscribe to a ParameterOverride that is owned by the current domain
            ((ParameterOverride)parameterOverrideRow.Thing).Owner = this.session.Object.OpenIterations.Values.Single().Item1;
            vm.ComputePermission();
            Assert.IsFalse(vm.CanCreateSubscription);
        }

        [Test]
        public async Task VerifyThatExecuteCreateParameterGroupWorks()
        {
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>> { { this.iteration, new Tuple<DomainOfExpertise, Participant>(new DomainOfExpertise(), null) } });

            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.elementDef.ParameterGroup.Add(group);
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var defRow = vm.ElementDefinitionRowViewModels.Single();
            vm.SelectedThing = defRow.ContainedRows.Single(x => x.Thing is ParameterGroup);

            await vm.CreateParameterGroup.Execute();
            this.thingDialogNavigationService.Verify(x => x.Navigate(It.Is<ParameterGroup>(gr => gr.ContainingGroup == group), It.IsAny<IThingTransaction>(), this.session.Object, true, ThingDialogKind.Create, this.thingDialogNavigationService.Object, It.IsAny<Thing>(), null));
        }

        [Test]
        public async Task VerifyThatParameterGroupIsDeletedWithItsParametersInOneWrite()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            var nestedGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "nested", ContainingGroup = group };
            var deepGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "deep", ContainingGroup = nestedGroup };
            var otherGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "other" };

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = group };
            var deepParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = deepGroup };
            var otherParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = otherGroup };
            var ungroupedParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain };

            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.ParameterGroup.Add(nestedGroup);
            this.elementDef.ParameterGroup.Add(deepGroup);
            this.elementDef.ParameterGroup.Add(otherGroup);
            this.elementDef.Parameter.Add(parameter);
            this.elementDef.Parameter.Add(deepParameter);
            this.elementDef.Parameter.Add(otherParameter);
            this.elementDef.Parameter.Add(ungroupedParameter);
            this.iteration.Element.Add(this.elementDef);

            foreach (var thing in new Thing[] { group, nestedGroup, deepGroup, parameter, deepParameter })
            {
                this.assembler.Cache.TryAdd(new CacheKey(thing.Iid, this.iteration.Iid), new Lazy<Thing>(() => thing));
            }

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(true));

            var writes = new List<OperationContainer>();

            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(writes.Add)
                .Returns(Task.CompletedTask);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.ElementDefinitionRowViewModels.Single().ContainedRows.Single(x => x.Thing == group);
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group").MenuCommand, Is.SameAs(vm.DeleteCommand));

            var deleteItem = vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group and its Parameters");
            Assert.IsTrue(deleteItem.CanExecute);

            await ((ReactiveCommand<Unit, Unit>)deleteItem.MenuCommand).Execute();

            this.dialogNavigationService.Verify(x => x.NavigateModal(It.Is<IDialogViewModel>(dialog => dialog is CDP4Composition.ViewModels.ConfirmationDialogViewModel)), Times.Once);

            Assert.That(writes, Has.Count.EqualTo(1), vm.Feedback);
            Assert.That(writes[0].Operations.All(operation => operation.OperationKind == OperationKind.Delete), Is.True);
            Assert.That(writes[0].Operations.Select(operation => operation.ModifiedThing.Iid), Is.EquivalentTo(new[] { parameter.Iid, deepParameter.Iid, group.Iid, nestedGroup.Iid, deepGroup.Iid }));
        }

        [Test]
        public async Task VerifyThatEmptyParameterGroupIsDeletedWithItsParameters()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            this.elementDef.ParameterGroup.Add(group);
            this.iteration.Element.Add(this.elementDef);
            this.assembler.Cache.TryAdd(new CacheKey(group.Iid, this.iteration.Iid), new Lazy<Thing>(() => group));

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(true));

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.ElementDefinitionRowViewModels.Single().ContainedRows.Single(x => x.Thing == group);
            vm.PopulateContextMenu();

            var deleteItem = vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group and its Parameters");
            await ((ReactiveCommand<Unit, Unit>)deleteItem.MenuCommand).Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
            Assert.IsNull(vm.Feedback);
        }

        [Test]
        public async Task VerifyThatFeedbackIsSetWhenDeletingParameterGroupWithItsParametersFails()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = group };

            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);
            this.assembler.Cache.TryAdd(new CacheKey(group.Iid, this.iteration.Iid), new Lazy<Thing>(() => group));
            this.assembler.Cache.TryAdd(new CacheKey(parameter.Iid, this.iteration.Iid), new Lazy<Thing>(() => parameter));

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(true));
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Throws(new Exception("test"));

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.ElementDefinitionRowViewModels.Single().ContainedRows.Single(x => x.Thing == group);
            vm.PopulateContextMenu();

            var deleteItem = vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group and its Parameters");
            await ((ReactiveCommand<Unit, Unit>)deleteItem.MenuCommand).Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
            Assert.That(vm.Feedback, Is.EqualTo("test"));
            Assert.IsFalse(vm.IsBusy);
        }

        [Test]
        public async Task VerifyThatParameterGroupIsNotDeletedWithItsParametersWhenNotConfirmed()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            this.elementDef.ParameterGroup.Add(group);
            this.iteration.Element.Add(this.elementDef);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(false));

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.ElementDefinitionRowViewModels.Single().ContainedRows.Single(x => x.Thing == group);
            vm.PopulateContextMenu();

            var deleteItem = vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group and its Parameters");
            await ((ReactiveCommand<Unit, Unit>)deleteItem.MenuCommand).Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
        }

        [Test]
        public async Task VerifyThatDeleteParameterGroupWithParametersIsDisabledWithoutPermissionOnAParameter()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = group };

            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.ElementDefinitionRowViewModels.Single().ContainedRows.Single(x => x.Thing == group);

            this.permissionService.Setup(x => x.CanWrite(parameter)).Returns(false);

            vm.PopulateContextMenu();

            var deleteItem = vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group and its Parameters");

            Assert.IsFalse(deleteItem.CanExecute);
            Assert.IsFalse(deleteItem.MenuCommand.CanExecute(null));
        }

        [Test]
        public async Task VerifyThatRowsAreUpdatedWhenParametersAndGroupsAreDeletedTogether()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            var nestedGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "nested", ContainingGroup = group };
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = nestedGroup };
            var ungroupedParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain };

            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.ParameterGroup.Add(nestedGroup);
            this.elementDef.Parameter.Add(parameter);
            this.elementDef.Parameter.Add(ungroupedParameter);
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var definitionRow = vm.ElementDefinitionRowViewModels.Single();

            this.elementDef.Parameter.Remove(parameter);
            this.elementDef.ParameterGroup.Remove(group);
            this.elementDef.ParameterGroup.Remove(nestedGroup);
            this.rev.SetValue(this.elementDef, 50);
            this.messageBus.SendObjectChangeEvent(this.elementDef, EventKind.Updated);

            Assert.That(definitionRow.ContainedRows.Any(x => x.Thing is ParameterGroup), Is.False);
            Assert.That(definitionRow.ContainedRows.Count(x => x.Thing == ungroupedParameter), Is.EqualTo(1));
            Assert.That(definitionRow.ContainedRows.Any(x => x.Thing == parameter), Is.False);

            // later updates of the groups are still handled
            var newGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "new" };
            this.elementDef.ParameterGroup.Add(newGroup);
            this.rev.SetValue(this.elementDef, 60);
            this.messageBus.SendObjectChangeEvent(this.elementDef, EventKind.Updated);

            Assert.That(definitionRow.ContainedRows.Single(x => x.Thing is ParameterGroup).Thing, Is.SameAs(newGroup));
        }

        [Test]
        public async Task VerifyThatCreateChangeRequestWorks()
        {
            this.iteration.Element.Add(this.elementDef);
            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, this.thingDialogNavigationService.Object, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.ElementDefinitionRowViewModels.First();

            await vm.CreateChangeRequestCommand.Execute();
            this.thingDialogNavigationService.Verify(x => x.Navigate(It.Is<ChangeRequest>(cr => cr.Author == this.participant && cr.RelatedThing.Count == 1), It.IsAny<IThingTransaction>(), this.session.Object, true, ThingDialogKind.Create, this.thingDialogNavigationService.Object, It.IsAny<EngineeringModel>(), null));
        }

        [Test]
        public async Task VerifyThatRefocusWorks()
        {
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ParameterType = this.pt
            };

            var def2 = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var parameter2 = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var usage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var paramOverride = new ParameterOverride(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Parameter = parameter2
            };

            parameter2.ParameterType = this.pt;

            var usage2 = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ElementDefinition = def2
            };

            def2.Parameter.Add(parameter2);
            usage.ParameterOverride.Add(paramOverride);
            usage.ElementDefinition = def2;

            this.elementDef.Parameter.Add(parameter);
            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.ContainedElement.Add(usage);
            this.elementDef.ContainedElement.Add(usage2);

            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(def2);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            vm.PopulateContextMenu();
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual(2, vm.ContextMenu.Count);

            var defRow = vm.ElementDefinitionRowViewModels.Last();
            var usageRow = defRow.ContainedRows[2];

            vm.SelectedThing = usageRow;
            await vm.ChangeFocusCommand.Execute();

            var def2Row = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == def2);

            Assert.IsTrue(vm.SelectedThing == def2Row);
            Assert.IsTrue(vm.FocusedRow == def2Row);
        }

        [Test]
        public async Task Verify_that_ExecuteBatchCreateSubscriptionCommand_works_as_expected()
        {
            var navigatedDialogViewModels = new List<IDialogViewModel>();

            var dialogResult = new CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorResult(true, false, Enumerable.Empty<ParameterType>(), Enumerable.Empty<Category>(), Enumerable.Empty<DomainOfExpertise>(), true);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>()))
                .Callback<IDialogViewModel>(navigatedDialogViewModels.Add)
                .Returns(dialogResult);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = this.pt,
            };

            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            this.parameterSubscriptionBatchService.Setup(x => x.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, It.IsAny<IEnumerable<Category>>(), It.IsAny<IEnumerable<DomainOfExpertise>>(), It.IsAny<IEnumerable<ParameterType>>(), true))
                .Returns(new List<ParameterOrOverrideBase> { parameter });

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.PopulateContextMenu();

            Assert.AreEqual(2, vm.ContextMenu.Count);

            await vm.BatchCreateSubscriptionCommand.Execute();

            Assert.That(navigatedDialogViewModels.Count, Is.EqualTo(2));

            var selectorDialogViewModel = navigatedDialogViewModels[0] as CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorDialogViewModel;
            Assert.That(selectorDialogViewModel, Is.Not.Null);
            Assert.That(selectorDialogViewModel.IsParameterOverrideOptionVisible, Is.True);

            Assert.That(navigatedDialogViewModels[1], Is.InstanceOf<GenericConfirmationDialogViewModel>());

            this.parameterSubscriptionBatchService.Verify(x => x.Create(this.session.Object, this.iteration, It.Is<IEnumerable<ParameterOrOverrideBase>>(p => p.Single() == parameter)), Times.Exactly(1));
        }

        [Test]
        public async Task Verify_that_ExecuteBatchCreateSubscriptionCommand_does_not_create_when_the_confirmation_is_declined()
        {
            var navigatedDialogViewModels = new List<IDialogViewModel>();

            var dialogResult = new CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorResult(true, false, Enumerable.Empty<ParameterType>(), Enumerable.Empty<Category>(), Enumerable.Empty<DomainOfExpertise>(), true);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>()))
                .Callback<IDialogViewModel>(navigatedDialogViewModels.Add)
                .Returns<IDialogViewModel>(x => x is GenericConfirmationDialogViewModel ? new BaseDialogResult(false) : dialogResult);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = this.pt,
            };

            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            this.parameterSubscriptionBatchService.Setup(x => x.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, It.IsAny<IEnumerable<Category>>(), It.IsAny<IEnumerable<DomainOfExpertise>>(), It.IsAny<IEnumerable<ParameterType>>(), true))
                .Returns(new List<ParameterOrOverrideBase> { parameter });

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            await vm.BatchCreateSubscriptionCommand.Execute();

            Assert.That(navigatedDialogViewModels[1], Is.InstanceOf<GenericConfirmationDialogViewModel>());

            this.parameterSubscriptionBatchService.Verify(x => x.Create(It.IsAny<ISession>(), It.IsAny<Iteration>(), It.IsAny<IEnumerable<ParameterOrOverrideBase>>()), Times.Never);
        }

        [Test]
        public async Task Verify_that_ExecuteBatchCreateSubscriptionCommand_informs_the_user_when_nothing_matches_the_selection()
        {
            var navigatedDialogViewModels = new List<IDialogViewModel>();

            var dialogResult = new CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorResult(true, false, Enumerable.Empty<ParameterType>(), Enumerable.Empty<Category>(), Enumerable.Empty<DomainOfExpertise>(), true);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>()))
                .Callback<IDialogViewModel>(navigatedDialogViewModels.Add)
                .Returns(dialogResult);

            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            await vm.BatchCreateSubscriptionCommand.Execute();

            Assert.That(navigatedDialogViewModels[1], Is.InstanceOf<OkDialogViewModel>());

            this.parameterSubscriptionBatchService.Verify(x => x.Create(It.IsAny<ISession>(), It.IsAny<Iteration>(), It.IsAny<IEnumerable<ParameterOrOverrideBase>>()), Times.Never);
        }

        [Test]
        public async Task Verify_that_ExecuteBatchDeleteSubscriptionCommand_works_as_expected()
        {
            var navigatedDialogViewModels = new List<IDialogViewModel>();

            var dialogResult = new CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorResult(true, false, Enumerable.Empty<ParameterType>(), Enumerable.Empty<Category>(), Enumerable.Empty<DomainOfExpertise>(), true);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>()))
                .Callback<IDialogViewModel>(navigatedDialogViewModels.Add)
                .Returns(dialogResult);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = this.pt,
            };

            parameter.ParameterSubscription.Add(new ParameterSubscription(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain });
            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            this.parameterSubscriptionBatchService.Setup(x => x.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, It.IsAny<IEnumerable<Category>>(), It.IsAny<IEnumerable<DomainOfExpertise>>(), It.IsAny<IEnumerable<ParameterType>>(), true))
                .Returns(new List<ParameterOrOverrideBase> { parameter });

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.PopulateContextMenu();

            Assert.AreEqual(2, vm.ContextMenu.Count);

            await vm.BatchDeleteSubscriptionCommand.Execute();

            Assert.That(navigatedDialogViewModels.Count, Is.EqualTo(2));

            var selectorDialogViewModel = navigatedDialogViewModels[0] as CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorDialogViewModel;
            Assert.That(selectorDialogViewModel, Is.Not.Null);
            Assert.That(selectorDialogViewModel.IsParameterOverrideOptionVisible, Is.True);

            Assert.That(navigatedDialogViewModels[1], Is.InstanceOf<GenericConfirmationDialogViewModel>());

            this.parameterSubscriptionBatchService.Verify(x => x.Delete(this.session.Object, this.iteration, It.Is<IEnumerable<ParameterOrOverrideBase>>(p => p.Single() == parameter)), Times.Exactly(1));
        }

        [Test]
        public async Task Verify_that_ExecuteBatchDeleteSubscriptionCommand_does_not_delete_when_the_confirmation_is_declined()
        {
            var navigatedDialogViewModels = new List<IDialogViewModel>();

            var dialogResult = new CDP4EngineeringModel.ViewModels.Dialogs.CategoryDomainParameterTypeSelectorResult(true, false, Enumerable.Empty<ParameterType>(), Enumerable.Empty<Category>(), Enumerable.Empty<DomainOfExpertise>(), true);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>()))
                .Callback<IDialogViewModel>(navigatedDialogViewModels.Add)
                .Returns<IDialogViewModel>(x => x is GenericConfirmationDialogViewModel ? new BaseDialogResult(false) : dialogResult);

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = this.pt,
            };

            parameter.ParameterSubscription.Add(new ParameterSubscription(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain });
            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            this.parameterSubscriptionBatchService.Setup(x => x.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, It.IsAny<IEnumerable<Category>>(), It.IsAny<IEnumerable<DomainOfExpertise>>(), It.IsAny<IEnumerable<ParameterType>>(), true))
                .Returns(new List<ParameterOrOverrideBase> { parameter });

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            await vm.BatchDeleteSubscriptionCommand.Execute();

            Assert.That(navigatedDialogViewModels[1], Is.InstanceOf<GenericConfirmationDialogViewModel>());

            this.parameterSubscriptionBatchService.Verify(x => x.Delete(It.IsAny<ISession>(), It.IsAny<Iteration>(), It.IsAny<IEnumerable<ParameterOrOverrideBase>>()), Times.Never);
        }

        [Test]
        public async Task Verify_that_ExecuteBatchDeleteSubscriptionCommand_informs_the_user_when_nothing_is_subscribed_to()
        {
            var navigatedDialogViewModels = new List<IDialogViewModel>();

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>()))
                .Callback<IDialogViewModel>(navigatedDialogViewModels.Add)
                .Returns(new BaseDialogResult(true));

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ParameterType = this.pt,
            };

            parameter.ParameterSubscription.Add(new ParameterSubscription(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Owner = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "another domain" }
            });

            this.elementDef.Parameter.Add(parameter);
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            await vm.BatchDeleteSubscriptionCommand.Execute();

            Assert.That(navigatedDialogViewModels.Single(), Is.InstanceOf<OkDialogViewModel>());

            this.parameterSubscriptionBatchService.Verify(x => x.Delete(It.IsAny<ISession>(), It.IsAny<Iteration>(), It.IsAny<IEnumerable<ParameterOrOverrideBase>>()), Times.Never);
        }

        [Test]
        public async Task Verify_that_ExecuteBatchChangeOwnershipElementDefinition_works_as_expected()
        {
            var dialogResult = new CDP4EngineeringModel.ViewModels.Dialogs.ChangeOwnershipSelectionResult(true, this.domain, true);
            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(dialogResult);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, this.dialogNavigationService.Object, null, this.parameterSubscriptionBatchService.Object, this.changeOwnershipBatchService.Object);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = new ElementDefinitionRowViewModel(this.elementDef, this.domain, this.session.Object, null, this.obfuscationService.Object);

            vm.PopulateContextMenu();

            await vm.ChangeOwnershipCommand.Execute();

            this.dialogNavigationService.Verify(x => x.NavigateModal(It.IsAny<IDialogViewModel>()), Times.Exactly(1));

            this.changeOwnershipBatchService.Verify(x => x.Update(this.session.Object, It.IsAny<ElementDefinition>(), this.domain, true, It.IsAny<IEnumerable<ClassKind>>()), Times.Exactly(1));
        }

        [Test]
        public async Task VerifyThatExecuteSetAsTopElementDefinitionCommandWorks()
        {
            var def2 = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(def2);

            this.iteration.TopElement = this.elementDef;

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var defRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing.Iid == this.elementDef.Iid) as ElementDefinitionRowViewModel;
            var def2Row = vm.ElementDefinitionRowViewModels.Single(x => x.Thing.Iid == def2.Iid) as ElementDefinitionRowViewModel;

            vm.SelectedThing = null;
            await vm.UnsetAsTopElementDefinitionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = defRow;
            await vm.SetAsTopElementDefinitionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = def2Row;
            await vm.SetAsTopElementDefinitionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
        }

        [Test]
        public async Task VerifyThatExecuteUnsetAsTopElementDefinitionCommandWorks()
        {
            var def2 = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(def2);

            this.iteration.TopElement = this.elementDef;

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var defRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing.Iid == this.elementDef.Iid) as ElementDefinitionRowViewModel;
            var def2Row = vm.ElementDefinitionRowViewModels.Single(x => x.Thing.Iid == def2.Iid) as ElementDefinitionRowViewModel;

            vm.SelectedThing = null;
            await vm.UnsetAsTopElementDefinitionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = def2Row;
            await vm.UnsetAsTopElementDefinitionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = defRow;
            await vm.UnsetAsTopElementDefinitionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
        }

        [Test]
        public async Task VerifyThatCopyAndPasteParameterCreatesParameterOnTargetElementDefinition()
        {
            OperationContainer capturedOperationContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(oc => capturedOperationContainer = oc)
                .Returns(Task.CompletedTask);

            // the source Parameter is owned by a different domain than the one performing the paste
            var sourceOwner = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "OtherDomain" };
            this.sitedir.Domain.Add(sourceOwner);

            var sourceDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "source", Owner = sourceOwner, Container = this.iteration };
            var sourceParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = sourceOwner, Container = sourceDef };
            sourceDef.Parameter.Add(sourceParameter);

            var targetDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "target", Owner = this.domain, Container = this.iteration };

            this.iteration.Element.Add(sourceDef);
            this.iteration.Element.Add(targetDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var sourceRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == sourceDef);
            vm.SelectedThing = sourceRow.ContainedRows.Single(x => x.Thing == sourceParameter);
            vm.ComputePermission();

            Assert.IsTrue(vm.CanCopyParameterGroup);
            await vm.CopyParameterGroupCommand.Execute();

            var targetRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == targetDef);
            vm.SelectedThing = targetRow;
            vm.ComputePermission();

            Assert.IsTrue(vm.CanPasteParameterGroup);
            await vm.PasteParameterGroupCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            Assert.IsNotNull(capturedOperationContainer);

            var createdParameters = capturedOperationContainer.Operations
                .Where(o => o.OperationKind == OperationKind.Create && o.ModifiedThing is CDP4Common.DTO.Parameter)
                .Select(o => (CDP4Common.DTO.Parameter)o.ModifiedThing)
                .ToList();

            Assert.AreEqual(1, createdParameters.Count);
            Assert.AreEqual(this.pt.Iid, createdParameters.Single().ParameterType);

            // the copied Parameter is owned by the domain performing the paste, not the original owner
            Assert.AreEqual(this.domain.Iid, createdParameters.Single().Owner);
        }

        [Test]
        public async Task VerifyThatPasteParameterSkipsExistingParameterType()
        {
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Returns(Task.CompletedTask);

            var sourceDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "source", Owner = this.domain, Container = this.iteration };
            var sourceParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Container = sourceDef };
            sourceDef.Parameter.Add(sourceParameter);

            var targetDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "target", Owner = this.domain, Container = this.iteration };
            var existingParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Container = targetDef };
            targetDef.Parameter.Add(existingParameter);

            this.iteration.Element.Add(sourceDef);
            this.iteration.Element.Add(targetDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var sourceRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == sourceDef);
            vm.SelectedThing = sourceRow.ContainedRows.Single(x => x.Thing == sourceParameter);
            vm.ComputePermission();
            await vm.CopyParameterGroupCommand.Execute();

            var targetRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == targetDef);
            vm.SelectedThing = targetRow;
            vm.ComputePermission();
            await vm.PasteParameterGroupCommand.Execute();

            // the target already holds a Parameter of the same ParameterType so nothing is written
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
        }

        [Test]
        public async Task VerifyThatCopyAndPasteParameterGroupCopiesGroupsAndSkipsExistingTypes()
        {
            OperationContainer capturedOperationContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(oc => capturedOperationContainer = oc)
                .Returns(Task.CompletedTask);

            var otherParameterType = new TextParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.srdl.ParameterType.Add(otherParameterType);

            var sourceDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "source", Owner = this.domain, Container = this.iteration };
            var sourceGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group", Container = sourceDef };
            var sourceSubGroup = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "subgroup", ContainingGroup = sourceGroup, Container = sourceDef };
            sourceDef.ParameterGroup.Add(sourceGroup);
            sourceDef.ParameterGroup.Add(sourceSubGroup);

            var groupParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Group = sourceGroup, Container = sourceDef };
            var subGroupParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = otherParameterType, Owner = this.domain, Group = sourceSubGroup, Container = sourceDef };
            sourceDef.Parameter.Add(groupParameter);
            sourceDef.Parameter.Add(subGroupParameter);

            var targetDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "target", Owner = this.domain, Container = this.iteration };
            var existingParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Container = targetDef };
            targetDef.Parameter.Add(existingParameter);

            this.iteration.Element.Add(sourceDef);
            this.iteration.Element.Add(targetDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var sourceRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == sourceDef);
            vm.SelectedThing = sourceRow.ContainedRows.Single(x => x.Thing == sourceGroup);
            vm.ComputePermission();

            Assert.IsTrue(vm.CanCopyParameterGroup);
            await vm.CopyParameterGroupCommand.Execute();

            var targetRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == targetDef);
            vm.SelectedThing = targetRow;
            vm.ComputePermission();
            await vm.PasteParameterGroupCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
            Assert.IsNotNull(capturedOperationContainer);

            var createdGroups = capturedOperationContainer.Operations
                .Where(o => o.OperationKind == OperationKind.Create && o.ModifiedThing is CDP4Common.DTO.ParameterGroup)
                .ToList();

            var createdParameters = capturedOperationContainer.Operations
                .Where(o => o.OperationKind == OperationKind.Create && o.ModifiedThing is CDP4Common.DTO.Parameter)
                .Select(o => (CDP4Common.DTO.Parameter)o.ModifiedThing)
                .ToList();

            // both groups are copied
            Assert.AreEqual(2, createdGroups.Count);

            // only the parameter whose ParameterType is not yet on the target is copied
            Assert.AreEqual(1, createdParameters.Count);
            Assert.AreEqual(otherParameterType.Iid, createdParameters.Single().ParameterType);
        }

        [Test]
        public async Task VerifyThatPasteSkipsParameterWhoseParameterTypeIsNotInTargetRdlChain()
        {
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Returns(Task.CompletedTask);

            // a ParameterType that lives in a SiteReferenceDataLibrary outside the target model's RDL chain
            var srdl2 = new SiteReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.sitedir.SiteReferenceDataLibrary.Add(srdl2);
            var inaccessiblePt = new TextParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "Inaccessible" };
            srdl2.ParameterType.Add(inaccessiblePt);

            var sourceDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "source", Owner = this.domain, Container = this.iteration };
            var sourceParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = inaccessiblePt, Owner = this.domain, Container = sourceDef };
            sourceDef.Parameter.Add(sourceParameter);

            var targetDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "target", Owner = this.domain, Container = this.iteration };

            this.iteration.Element.Add(sourceDef);
            this.iteration.Element.Add(targetDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var sourceRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == sourceDef);
            vm.SelectedThing = sourceRow.ContainedRows.Single(x => x.Thing == sourceParameter);
            vm.ComputePermission();
            await vm.CopyParameterGroupCommand.Execute();

            var targetRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == targetDef);
            vm.SelectedThing = targetRow;
            vm.ComputePermission();
            await vm.PasteParameterGroupCommand.Execute();

            // the ParameterType is not reachable from the target model's RDL chain so nothing is written and the user is informed
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
            Assert.That(vm.Feedback, Does.Contain("not available"));
        }

        [Test]
        public async Task VerifyThatClipboardIsSharedAcrossBrowserInstances()
        {
            OperationContainer capturedOperationContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(oc => capturedOperationContainer = oc)
                .Returns(Task.CompletedTask);

            var sourceDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "source", Owner = this.domain, Container = this.iteration };
            var sourceParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Container = sourceDef };
            sourceDef.Parameter.Add(sourceParameter);

            var targetDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "target", Owner = this.domain, Container = this.iteration };

            this.iteration.Element.Add(sourceDef);
            this.iteration.Element.Add(targetDef);

            // copy in one browser instance
            var copyBrowser = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => copyBrowser.SingleRunBackgroundWorker == null);

            var sourceRow = copyBrowser.ElementDefinitionRowViewModels.Single(x => x.Thing == sourceDef);
            copyBrowser.SelectedThing = sourceRow.ContainedRows.Single(x => x.Thing == sourceParameter);
            copyBrowser.ComputePermission();
            await copyBrowser.CopyParameterGroupCommand.Execute();

            // paste in a different browser instance
            var pasteBrowser = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => pasteBrowser.SingleRunBackgroundWorker == null);

            var targetRow = pasteBrowser.ElementDefinitionRowViewModels.Single(x => x.Thing == targetDef);
            pasteBrowser.SelectedThing = targetRow;
            pasteBrowser.ComputePermission();

            Assert.IsTrue(pasteBrowser.CanPasteParameterGroup);
            await pasteBrowser.PasteParameterGroupCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            var createdParameters = capturedOperationContainer.Operations
                .Where(o => o.OperationKind == OperationKind.Create && o.ModifiedThing is CDP4Common.DTO.Parameter)
                .ToList();

            Assert.AreEqual(1, createdParameters.Count);
        }

        [Test]
        public async Task VerifyThatClipboardIsClearedWhenSessionIsClosed()
        {
            var sourceDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "source", Owner = this.domain, Container = this.iteration };
            var sourceParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { ParameterType = this.pt, Owner = this.domain, Container = sourceDef };
            sourceDef.Parameter.Add(sourceParameter);
            this.iteration.Element.Add(sourceDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var sourceRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == sourceDef);
            vm.SelectedThing = sourceRow.ContainedRows.Single(x => x.Thing == sourceParameter);
            vm.ComputePermission();
            await vm.CopyParameterGroupCommand.Execute();

            Assert.IsNotNull(ParameterClipboard.CopiedThing);

            this.messageBus.SendMessage(new SessionEvent(this.session.Object, SessionStatus.Closed));

            Assert.IsNull(ParameterClipboard.CopiedThing);
        }

        [Test]
        public async Task VerifyThatTheSelectionSurvivesARebuildOfTheSelectedRow()
        {
            var option = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "option", ShortName = "o" };
            this.iteration.Option.Add(option);

            var optionDependentParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ParameterType = this.pt,
                Owner = this.domain,
                IsOptionDependent = true
            };

            var valueSet = new ParameterValueSet(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ActualOption = option,
                Manual = new ValueArray<string>(new[] { "manual" }),
                Reference = new ValueArray<string>(new[] { "reference" }),
                Computed = new ValueArray<string>(new[] { "computed" }),
                Published = new ValueArray<string>(new[] { "published" })
            };

            optionDependentParameter.ValueSet.Add(valueSet);
            this.elementDef.Parameter.Add(optionDependentParameter);
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var parameterRow = vm.ElementDefinitionRowViewModels
                .Single(x => x.Thing == this.elementDef)
                .ContainedRows.Single(x => x.Thing == optionDependentParameter);

            var optionRow = parameterRow.ContainedRows.Single();
            vm.SelectedThing = optionRow;

            // a write echo for the parameter makes it rebuild every option row it contains
            this.rev.SetValue(optionDependentParameter, 10);
            this.messageBus.SendObjectChangeEvent(optionDependentParameter, EventKind.Updated);

            var rebuiltOptionRow = parameterRow.ContainedRows.Single();

            Assert.That(rebuiltOptionRow, Is.Not.SameAs(optionRow), "the row was expected to be rebuilt");

            // the grid clears its selection once the selected item is no longer in its source
            vm.SelectedThing = null;

            Assert.That(vm.SelectedThing, Is.SameAs(rebuiltOptionRow));
            Assert.That(vm.FocusedRow, Is.SameAs(rebuiltOptionRow));
        }

        [Test]
        public async Task VerifyThatTheSelectionFollowsTheFocusedRow()
        {
            var otherDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "other", ShortName = "other", Owner = this.domain };
            this.iteration.Element.Add(this.elementDef);
            this.iteration.Element.Add(otherDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var clickedRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == this.elementDef);
            var arrowedToRow = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == otherDef);

            vm.SelectedThing = clickedRow;

            // arrow-key navigation moves the focused row without selecting it
            vm.FocusedRow = arrowedToRow;

            Assert.That(vm.SelectedThing, Is.SameAs(arrowedToRow));

            // the grid clears the focused row while it repopulates, which must not clear the selection
            vm.FocusedRow = null;

            Assert.That(vm.SelectedThing, Is.SameAs(arrowedToRow));
        }

        [Test]
        public async Task VerifyThatRestoringTheSelectionDoesNotMoveTheFocusedRowAwayFromTheUser()
        {
            var option = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "option", ShortName = "o" };
            this.iteration.Option.Add(option);

            var optionDependentParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ParameterType = this.pt,
                Owner = this.domain,
                IsOptionDependent = true
            };

            optionDependentParameter.ValueSet.Add(new ParameterValueSet(Guid.NewGuid(), this.assembler.Cache, this.uri) { ActualOption = option });
            this.elementDef.Parameter.Add(optionDependentParameter);
            this.iteration.Element.Add(this.elementDef);

            var otherDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "other", ShortName = "other", Owner = this.domain };
            this.iteration.Element.Add(otherDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var parameterRow = vm.ElementDefinitionRowViewModels
                .Single(x => x.Thing == this.elementDef)
                .ContainedRows.Single(x => x.Thing == optionDependentParameter);

            // the tree is scrolled to another row, while the selection sits on the option row. Setting the focused row
            // first, because the selection follows it (see VerifyThatTheSelectionFollowsTheFocusedRow)
            var rowUnderTheCursor = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == otherDef);
            vm.FocusedRow = rowUnderTheCursor;
            vm.SelectedThing = parameterRow.ContainedRows.Single();

            this.rev.SetValue(optionDependentParameter, 10);
            this.messageBus.SendObjectChangeEvent(optionDependentParameter, EventKind.Updated);

            vm.SelectedThing = null;

            Assert.That(vm.SelectedThing, Is.SameAs(parameterRow.ContainedRows.Single()));
            Assert.That(vm.FocusedRow, Is.SameAs(rowUnderTheCursor));
        }

        [Test]
        public async Task VerifyThatDeselectingARowThatIsStillThereIsNotUndone()
        {
            this.iteration.Element.Add(this.elementDef);

            var vm = new ElementDefinitionsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var row = vm.ElementDefinitionRowViewModels.Single(x => x.Thing == this.elementDef);

            vm.SelectedThing = row;
            vm.SelectedThing = null;

            Assert.That(vm.SelectedThing, Is.Null);
        }

        /// <summary>
        /// Checks for <see cref="BackgroundWorker"/>s to finish
        /// </summary>
        /// <param name="check">Action to check</param>
        /// <param name="maxNumberOfChecks">Number of checks (100ms per check)</param>
        /// <returns>an awaitable <see cref="Task"/></returns>
        private async Task DelayedCheck(Func<bool> check, int maxNumberOfChecks = 10)
        {
            // wait 1000ms for background worker to be finished
            for (var i = 0; i < maxNumberOfChecks; i++)
            {
                await Task.Delay(100);

                if (check.Invoke())
                {
                    break;
                }
            }
        }
    }
}
