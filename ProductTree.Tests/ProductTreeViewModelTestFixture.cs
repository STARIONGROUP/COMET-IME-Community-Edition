// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProductTreeViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace ProductTree.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reactive;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Input;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.DragDrop;
    using CDP4Composition.Mvvm;
    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;
    using CDP4Composition.Services;
    using CDP4Composition.Services.NestedElementTreeService;
    using CDP4Composition.ViewModels;

    using CDP4Dal;
    using CDP4Dal.Events;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using CDP4ProductTree.ViewModels;

    using CommonServiceLocator;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    /// <summary>
    /// Suite of tests for the <see cref="ProductTreeViewModel"/> class.
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    internal class ProductTreeViewModelTestFixture
    {
        private Mock<IServiceLocator> serviceLocator;
        private Mock<INestedElementTreeService> nestedElementTreeService;
        private Mock<IPermissionService> permissionService;
        private Mock<IPanelNavigationService> panelNavigationService;
        private Mock<IThingDialogNavigationService> thingDialogNavigationService;
        private Mock<IDialogNavigationService> dialogNavigationService;
        private Mock<ISession> session;
        private readonly Uri uri = new Uri("http://test.com");
        private SiteDirectory siteDir;
        private EngineeringModel model;
        private Iteration iteration;
        private EngineeringModelSetup modelSetup;
        private IterationSetup iterationSetup;
        private Person person;
        private Participant participant;
        private Option option;
        private ElementDefinition elementDef;
        private DomainOfExpertise domain;
        private Assembler assembler;
        private readonly string nestedParameterPath = "PATH";
        private CDPMessageBus messageBus;

        [SetUp]
        public void Setup()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;
            this.messageBus = new CDPMessageBus();

            this.serviceLocator = new Mock<IServiceLocator>();
            ServiceLocator.SetLocatorProvider(() => this.serviceLocator.Object);

            this.nestedElementTreeService = new Mock<INestedElementTreeService>();
            this.nestedElementTreeService.Setup(x => x.GetNestedParameterPath(It.IsAny<ParameterBase>(), It.IsAny<Option>())).Returns(this.nestedParameterPath);

            this.serviceLocator.Setup(x => x.GetInstance<INestedElementTreeService>()).Returns(this.nestedElementTreeService.Object);

            this.permissionService = new Mock<IPermissionService>();
            this.panelNavigationService = new Mock<IPanelNavigationService>();
            this.thingDialogNavigationService = new Mock<IThingDialogNavigationService>();
            this.dialogNavigationService = new Mock<IDialogNavigationService>();
            this.session = new Mock<ISession>();
            this.assembler = new Assembler(this.uri, this.messageBus);
            this.session.Setup(x => x.ActivePerson).Returns(this.person);
            this.session.Setup(x => x.Assembler).Returns(this.assembler);

            this.siteDir = new SiteDirectory(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.person = new Person(Guid.NewGuid(), this.assembler.Cache, this.uri) { GivenName = "John", Surname = "Doe" };
            this.model = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.modelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.modelSetup.Name = "model name";
            this.modelSetup.ShortName = "modelshortname";

            this.iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iterationSetup = new IterationSetup(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.participant = new Participant(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.option = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "option name",
                ShortName = "optionshortname"
            };

            this.elementDef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "domain",
                ShortName = "domainshortname"
            };

            this.siteDir.Person.Add(this.person);
            this.siteDir.Model.Add(this.modelSetup);
            this.modelSetup.IterationSetup.Add(this.iterationSetup);
            this.modelSetup.Participant.Add(this.participant);
            this.participant.Person = this.person;

            this.model.Iteration.Add(this.iteration);
            this.model.EngineeringModelSetup = this.modelSetup;

            this.iteration.IterationSetup = this.iterationSetup;
            this.iteration.Option.Add(this.option);
            this.iteration.Element.Add(this.elementDef);
            this.iteration.TopElement = this.elementDef;

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(true));

            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);
            this.session.Setup(x => x.ActivePerson).Returns(this.person);
            this.session.Setup(x => x.DataSourceUri).Returns(this.uri.ToString);
            this.session.Setup(x => x.PermissionService).Returns(this.permissionService.Object);
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.domain);

            this.session.Setup(x => x.OpenIterations).Returns(
                new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>
                {
                    { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, null) }
                });

            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);
        }

        [TearDown]
        public void TearDown()
        {
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public async Task VerifyThatPropertiesAreSet()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.That(vm.Caption, Is.Not.Null.Or.Empty);
            Assert.That(vm.ToolTip, Is.Not.Null.Or.Empty);

            Assert.AreEqual("model name", vm.CurrentModel);
            Assert.AreEqual("option name", vm.CurrentOption);
            Assert.AreEqual("domain [domainshortname]", vm.DomainOfExpertise);
            Assert.AreEqual("John Doe", vm.Person);
            Assert.AreEqual(0, vm.CurrentIteration);

            Assert.IsNotNull(vm.ActiveParticipant);
            Assert.AreEqual(1, vm.TopElement.Count);
        }

        [Test]
        public void VerifyGetExcludedOptionsForDrop()
        {
            var otherOption = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iteration.Option.Add(otherOption);

            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);

            Assert.That(vm.GetExcludedOptionsForDrop(), Is.Empty);

            vm.DropElementDefinitionToAllOptions = false;
            Assert.That(vm.GetExcludedOptionsForDrop(), Is.EquivalentTo(new[] { otherOption }));
        }

        [Test]
        public void VerifyIsDropElementDefinitionToAllOptionsEnabled()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);

            vm.ComputePermission();
            Assert.That(vm.IsDropElementDefinitionToAllOptionsEnabled, Is.True);

            this.permissionService.Setup(x => x.CanWrite(ClassKind.ElementUsage, this.iteration)).Returns(false);
            vm.ComputePermission();
            Assert.That(vm.IsDropElementDefinitionToAllOptionsEnabled, Is.False);
        }

        [Test]
        public async Task VerifyThatUpdateOptionEventWorks()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual("option name", vm.CurrentOption);

            var revisionNumber = typeof(Option).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.option, 50);
            this.option.Name = "blablabla";

            this.messageBus.SendObjectChangeEvent(this.option, EventKind.Updated);
            Assert.AreEqual("blablabla", vm.CurrentOption);
        }

        [Test]
        public async Task VerifyThatUpdateIterationSetupEventIsHandled()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual(0, vm.CurrentIteration);

            var revisionNumber = typeof(IterationSetup).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iterationSetup, 50);

            var iterationNumber = typeof(IterationSetup).GetProperty("IterationNumber");
            iterationNumber.SetValue(this.iterationSetup, 1);

            this.messageBus.SendObjectChangeEvent(this.iterationSetup, EventKind.Updated);
            Assert.AreEqual(1, vm.CurrentIteration);
        }

        [Test]
        public async Task VerifyThatUpdateDomainEventIsHandled()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(DomainOfExpertise).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.domain, 50);

            this.domain.Name = "System";
            this.domain.ShortName = "SYS";

            this.messageBus.SendObjectChangeEvent(this.domain, EventKind.Updated);
            Assert.AreEqual("System [SYS]", vm.DomainOfExpertise);
        }

        [Test]
        public async Task VerifyThatUpdatePersonEventIsHandled()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Person).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.person, 50);

            this.person.GivenName = "Jane";

            this.messageBus.SendObjectChangeEvent(this.person, EventKind.Updated);
            Assert.AreEqual("Jane Doe", vm.Person);
        }

        [Test]
        public async Task VerifyThatTopElementIsRemovedUponIterationUpdateWithNoTop()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Iteration).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iteration, 50);
            this.iteration.TopElement = null;

            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreEqual(0, vm.TopElement.Count);
        }

        [Test]
        public async Task VerifyThatTopElementIsModifiedUponNewTopElement()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Iteration).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iteration, 50);

            var elementdef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.iteration.TopElement = elementdef;

            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreSame(elementdef, vm.TopElement.Single().Thing);
        }

        [Test]
        public async Task VerifyExecuteCreateSubscriptionCommand()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Iteration).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iteration, 50);

            var elementdef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration };
            var anotherDomain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "Not owned" };
            var boolParamType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = anotherDomain, Container = elementdef, ParameterType = boolParamType };
            var published = new ValueArray<string>(new List<string> { "published" });

            var paramValueSet = new ParameterValueSet(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Published = published,
                Manual = published,
                Computed = published,
                ValueSwitch = ParameterSwitchKind.COMPUTED
            };

            parameter.ValueSet.Add(paramValueSet);
            elementdef.Parameter.Add(parameter);
            this.iteration.TopElement = elementdef;

            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreSame(elementdef, vm.TopElement.Single().Thing);
            Assert.AreEqual(1, vm.TopElement.Single().ContainedRows.Count);
            var paramRow = vm.TopElement.Single().ContainedRows.First() as ParameterOrOverrideBaseRowViewModel;
            Assert.NotNull(paramRow);
            vm.SelectedThing = paramRow;

            Assert.IsTrue(((ICommand)vm.CreateSubscriptionCommand).CanExecute(null));
            Assert.AreEqual(0, paramRow.Thing.ParameterSubscription.Count);

            vm.SelectedThing = null;
            await vm.CreateSubscriptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = vm.TopElement.Single();
            await vm.CreateSubscriptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = paramRow;
            await vm.CreateSubscriptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Exactly(1));
        }

        [Test]
        public async Task VerifyExecuteDeleteSubscriptionCommand()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Iteration).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iteration, 50);

            var elementdef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration };
            var anotherDomain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "Not owned" };
            var boolParamType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = anotherDomain, Container = elementdef, ParameterType = boolParamType };
            parameter.ParameterSubscription.Add(new ParameterSubscription(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain });
            var published = new ValueArray<string>(new List<string> { "published" });

            var paramValueSet = new ParameterValueSet(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Published = published,
                Manual = published,
                Computed = published,
                ValueSwitch = ParameterSwitchKind.COMPUTED
            };

            parameter.ValueSet.Add(paramValueSet);
            elementdef.Parameter.Add(parameter);
            this.iteration.TopElement = elementdef;

            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreSame(elementdef, vm.TopElement.Single().Thing);
            Assert.AreEqual(1, vm.TopElement.Single().ContainedRows.Count);
            var paramRow = vm.TopElement.Single().ContainedRows.First() as ParameterOrOverrideBaseRowViewModel;
            Assert.NotNull(paramRow);
            vm.SelectedThing = paramRow;

            vm.PopulateContextMenu();
            Assert.AreEqual(8, vm.ContextMenu.Count);

            Assert.IsTrue(((ICommand)vm.DeleteSubscriptionCommand).CanExecute(null));
            Assert.AreEqual(1, paramRow.Thing.ParameterSubscription.Count);
            await vm.DeleteSubscriptionCommand.Execute();
        }

        [Test]
        public async Task VerifyCopyPathToClipboardCommand()
        {
            var elementdef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration, ShortName = "ELEMENT" };
            var anotherDomain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "Not owned" };
            var boolParamType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "PARAM" };
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = anotherDomain, Container = elementdef, ParameterType = boolParamType };
            var published = new ValueArray<string>(new List<string> { "published" });

            var paramValueSet = new ParameterValueSet(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Published = published,
                Manual = published,
                Computed = published,
                ValueSwitch = ParameterSwitchKind.COMPUTED
            };

            parameter.ValueSet.Add(paramValueSet);
            elementdef.Parameter.Add(parameter);
            this.iteration.TopElement = elementdef;

            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var paramRow = vm.TopElement.Single().ContainedRows.First() as ParameterOrOverrideBaseRowViewModel;
            Assert.NotNull(paramRow);
            vm.SelectedThing = paramRow;

            vm.PopulateContextMenu();
            Assert.AreEqual(7, vm.ContextMenu.Count);

            Clipboard.SetText("Reset");

            await vm.CopyPathToClipboardCommand.Execute();

            Assert.IsTrue(Clipboard.GetDataObject().GetData(typeof(string)).ToString().Contains($"{this.nestedParameterPath}"));
        }

        [Test]
        public async Task VerifyThatActiveDomainIsDisplayed()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual("domain [domainshortname]", vm.DomainOfExpertise);

            this.domain = null;
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.domain);

            vm = new ProductTreeViewModel(this.option, this.session.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);
            Assert.AreEqual("None", vm.DomainOfExpertise);
        }

        [Test]
        public async Task VerifyCreateParameterOverride()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Iteration).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iteration, 50);
            var elementdef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration };
            var boolParamType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = elementdef,
                ElementDefinition = elementdef
            };

            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain, Container = elementUsage, ParameterType = boolParamType };
            elementdef.Parameter.Add(parameter);
            var published = new ValueArray<string>(new List<string> { "published" });

            var paramValueSet = new ParameterValueSet(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Published = published,
                Manual = published,
                Computed = published,
                ValueSwitch = ParameterSwitchKind.COMPUTED
            };

            parameter.ValueSet.Add(paramValueSet);

            var usageRow = new ElementUsageRowViewModel(elementUsage, this.option, this.session.Object, null);
            var parameterRow = new ParameterRowViewModel(parameter, this.option, this.session.Object, usageRow);

            this.iteration.TopElement = elementdef;
            vm.SelectedThing = parameterRow;

            Assert.IsTrue(((ICommand)vm.CreateOverrideCommand).CanExecute(null));

            vm.SelectedThing = null;
            await vm.CreateOverrideCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = vm.TopElement.Single();
            await vm.CreateOverrideCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = parameterRow;
            await vm.CreateOverrideCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));

            vm.PopulateContextMenu();
            Assert.AreEqual(7, vm.ContextMenu.Count);
        }

        [Test]
        public async Task VerifyThatParameterGroupIsDeletedWithItsParameters()
        {
            var parameterType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "type", ShortName = "type" };
            var group = new ParameterGroup(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "group" };
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain, ParameterType = parameterType, Group = group };
            var ungroupedParameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain, ParameterType = parameterType };

            this.elementDef.ParameterGroup.Add(group);
            this.elementDef.Parameter.Add(parameter);
            this.elementDef.Parameter.Add(ungroupedParameter);

            this.assembler.Cache.TryAdd(new CacheKey(group.Iid, this.iteration.Iid), new Lazy<Thing>(() => group));
            this.assembler.Cache.TryAdd(new CacheKey(parameter.Iid, this.iteration.Iid), new Lazy<Thing>(() => parameter));

            var writes = new List<List<Guid>>();

            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(x => writes.Add(x.Operations.Select(operation => operation.ModifiedThing.Iid).ToList()))
                .Returns(Task.CompletedTask);

            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.TopElement.Single().ContainedRows.Single(x => x.Thing == group);
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group").MenuCommand, Is.SameAs(vm.DeleteCommand));

            var deleteItem = vm.ContextMenu.Single(x => x.Header == "Delete this Parameter Group and its Parameters");
            Assert.IsTrue(deleteItem.CanExecute);

            await ((ReactiveCommand<Unit, Unit>)deleteItem.MenuCommand).Execute();

            Assert.That(writes, Has.Count.EqualTo(1), vm.Feedback);
            Assert.That(writes[0], Is.EquivalentTo(new[] { parameter.Iid, group.Iid }));
        }

        [Test]
        public async Task VerifyCreateParameterOverrideIsDisabledForTopElement()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var revisionNumber = typeof(Iteration).GetProperty("RevisionNumber");
            revisionNumber.SetValue(this.iteration, 50);
            var elementdef = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration };
            this.iteration.TopElement = elementdef;
            var boolParamType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri);
            var parameter = new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain, Container = elementdef, ParameterType = boolParamType };
            elementdef.Parameter.Add(parameter);

            Assert.IsFalse(((ICommand)vm.CreateOverrideCommand).CanExecute(parameter));
        }

        [Test]
        public async Task VerifyEditElementDefinitionFromElementUsage()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var usedDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration, Name = "Battery" };

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ElementDefinition = usedDefinition
            };

            var usageRow = new ElementUsageRowViewModel(elementUsage, this.option, this.session.Object, null);

            vm.SelectedThing = usageRow;

            vm.PopulateContextMenu();

            var editMenus = vm.ContextMenu.Where(x => x.MenuItemKind == MenuItemKind.Edit && x.Header == "Edit").ToList();
            Assert.That(editMenus, Has.Count.EqualTo(1));
            Assert.That(vm.ContextMenu.Where(x => x.MenuItemKind == MenuItemKind.Edit && x.MenuCommand == vm.UpdateCommand), Is.Empty);

            var editMenu = editMenus.Single();
            Assert.That(editMenu.SubMenu.Select(x => x.Header), Is.EqualTo(new[] { "Element Usage", "Element Definition" }));

            var editUsage = editMenu.SubMenu.Single(x => x.Header == "Element Usage");
            Assert.That(editUsage.MenuCommand, Is.SameAs(vm.UpdateCommand));
            Assert.That(editUsage.InputGestureText, Is.EqualTo("CTRL+E"));

            var editDefinition = editMenu.SubMenu.Single(x => x.Header == "Element Definition");
            Assert.That(editDefinition.RelatedThing, Is.SameAs(usedDefinition));
            Assert.IsTrue(editDefinition.CanExecute);
            Assert.IsTrue(editDefinition.MenuCommand.CanExecute(null));

            this.assembler.Cache.TryAdd(new CacheKey(this.iteration.Iid, null), new Lazy<Thing>(() => this.iteration));

            await ((ReactiveCommand<Unit, Unit>)editDefinition.MenuCommand).Execute();

            this.thingDialogNavigationService.Verify(
                x => x.Navigate(
                    It.Is<ElementDefinition>(ed => ed.Iid == usedDefinition.Iid),
                    It.IsAny<IThingTransaction>(),
                    this.session.Object,
                    true,
                    ThingDialogKind.Update,
                    this.thingDialogNavigationService.Object,
                    It.IsAny<Thing>(),
                    null),
                Times.Once);
        }

        [Test]
        public async Task VerifyEditElementDefinitionIsNotAvailableWithoutPermissionOrForOtherRows()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            vm.SelectedThing = vm.TopElement.Single();
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.SelectMany(x => x.SubMenu ?? new List<ContextMenuItemViewModel>()).Select(x => x.Header), Has.No.Member("Element Definition"));

            var usedDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration };

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ElementDefinition = usedDefinition
            };

            vm.SelectedThing = new ElementUsageRowViewModel(elementUsage, this.option, this.session.Object, null);

            this.permissionService.Setup(x => x.CanWrite(usedDefinition)).Returns(false);

            vm.PopulateContextMenu();

            var editDefinition = vm.ContextMenu.Single(x => x.MenuItemKind == MenuItemKind.Edit && x.Header == "Edit").SubMenu.Single(x => x.Header == "Element Definition");

            Assert.IsFalse(editDefinition.CanExecute);
            Assert.IsFalse(editDefinition.MenuCommand.CanExecute(null));
        }

        [Test]
        public async Task VerifyRemoveUsageFromOption()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = this.elementDef,
                ElementDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Container = this.iteration }
            };

            vm.SelectedThing = vm.TopElement.Single();
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.Select(x => x.Header), Has.No.Member("Remove Usage from this Option"));
            Assert.That(((ICommand)vm.RemoveUsageFromOptionCommand).CanExecute(null), Is.False);

            await vm.RemoveUsageFromOptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            vm.SelectedThing = new ElementUsageRowViewModel(elementUsage, this.option, this.session.Object, null);
            vm.PopulateContextMenu();

            var removeItem = vm.ContextMenu.Single(x => x.Header == "Remove Usage from this Option");
            Assert.That(removeItem.MenuCommand, Is.SameAs(vm.RemoveUsageFromOptionCommand));
            Assert.That(((ICommand)vm.RemoveUsageFromOptionCommand).CanExecute(null), Is.True);

            await vm.RemoveUsageFromOptionCommand.Execute();

            this.session.Verify(
                x => x.Write(It.Is<OperationContainer>(container => container.Operations.Any(
                    operation => operation.ModifiedThing.Iid == elementUsage.Iid
                                 && ((CDP4Common.DTO.ElementUsage)operation.ModifiedThing).ExcludeOption.Contains(this.option.Iid)))),
                Times.Once);

            this.dialogNavigationService.Verify(x => x.NavigateModal(It.IsAny<ConfirmationDialogViewModel>()), Times.Once);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(false));
            await vm.RemoveUsageFromOptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns((IDialogResult)null);
            await vm.RemoveUsageFromOptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            this.dialogNavigationService.Setup(x => x.NavigateModal(It.IsAny<IDialogViewModel>())).Returns(new BaseDialogResult(true));
            elementUsage.ExcludeOption.Add(this.option);
            vm.SelectedThing = new ElementUsageRowViewModel(elementUsage, this.option, this.session.Object, null);

            Assert.That(((ICommand)vm.RemoveUsageFromOptionCommand).CanExecute(null), Is.False);

            await vm.RemoveUsageFromOptionCommand.Execute();
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);

            elementUsage.ExcludeOption.Remove(this.option);
            this.permissionService.Setup(x => x.CanWrite(elementUsage)).Returns(false);
            vm.SelectedThing = new ElementUsageRowViewModel(elementUsage, this.option, this.session.Object, null);

            Assert.That(((ICommand)vm.RemoveUsageFromOptionCommand).CanExecute(null), Is.False);
        }

        [Test]
        public async Task VerifyToggleNamesAndShortNames()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.IsFalse(vm.IsDisplayShortNamesOn);
            Assert.IsTrue(((ICommand)vm.ToggleUsageNamesCommand).CanExecute(null));

            await vm.ToggleUsageNamesCommand.Execute();
            Assert.IsTrue(vm.IsDisplayShortNamesOn);
            await vm.ToggleUsageNamesCommand.Execute();
            Assert.IsFalse(vm.IsDisplayShortNamesOn);
            Assert.DoesNotThrow(vm.Dispose);
        }

        [Test]
        public async Task VerifyContextMenuPopulation()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, this.thingDialogNavigationService.Object, this.panelNavigationService.Object, this.dialogNavigationService.Object, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual(0, vm.ContextMenu.Count);
            Assert.IsNull(vm.SelectedThing);
            vm.PopulateContextMenu();
            Assert.AreEqual(0, vm.ContextMenu.Count);

            var elemDef = vm.TopElement.Single();
            vm.SelectedThing = elemDef;
            vm.PopulateContextMenu();
            Assert.AreEqual(7, vm.ContextMenu.Count);
        }

        [Test]
        public async Task VerifyCutAndPasteElementUsage()
        {
            var sourceDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "source" };
            var targetDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "target" };
            var movedDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "moved" };
            this.iteration.Element.AddRange(new[] { sourceDefinition, targetDefinition, movedDefinition });

            var sourceUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri) { ElementDefinition = sourceDefinition };
            var targetUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri) { ElementDefinition = targetDefinition };
            this.elementDef.ContainedElement.AddRange(new[] { sourceUsage, targetUsage });

            var otherOption = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "other", ShortName = "other" };
            var thirdOption = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "third", ShortName = "third" };
            this.iteration.Option.AddRange(new[] { otherOption, thirdOption });

            var movedUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri) { ElementDefinition = movedDefinition };
            movedUsage.ExcludeOption.AddRange(new[] { otherOption, thirdOption });
            sourceDefinition.ContainedElement.Add(movedUsage);
            this.assembler.Cache.TryAdd(movedUsage.CacheKey, new Lazy<Thing>(() => movedUsage));

            var thingCreator = new Mock<IThingCreator>();
            var sourceTree = new ProductTreeViewModel(this.option, this.session.Object, null, null, null, null);
            var targetTree = new ProductTreeViewModel(otherOption, this.session.Object, null, null, null, null) { ThingCreator = thingCreator.Object };
            await this.DelayedCheck(() => sourceTree.SingleRunBackgroundWorker == null && targetTree.SingleRunBackgroundWorker == null);

            var movedRow = new ElementUsageRowViewModel(movedUsage, this.option, this.session.Object, sourceTree);
            var sourceRow = new ElementUsageRowViewModel(sourceUsage, otherOption, this.session.Object, targetTree);
            var targetRow = new ElementUsageRowViewModel(targetUsage, otherOption, this.session.Object, targetTree);
            var movedInTargetRow = new ElementUsageRowViewModel(movedUsage, otherOption, this.session.Object, targetTree);

            // the target row is selected before the cut, so the other tree has to be notified
            targetTree.SelectedThing = targetRow;
            Assert.That(targetTree.CanPasteElementUsage, Is.False);

            sourceTree.SelectedThing = sourceTree.TopElement.Single();
            Assert.That(sourceTree.CanCutElementUsage, Is.False);

            this.permissionService.Setup(x => x.CanWrite(movedUsage)).Returns(false);
            sourceTree.SelectedThing = movedRow;
            Assert.That(sourceTree.CanCutElementUsage, Is.False);

            this.permissionService.Setup(x => x.CanWrite(movedUsage)).Returns(true);
            sourceTree.ComputePermission();
            Assert.That(sourceTree.CanCutElementUsage, Is.True);
            Assert.That(sourceTree.ContextMenu.Select(x => x.Header), Is.SupersetOf(new[] { "Cut Element Usage", "Paste Element Usage" }));

            await sourceTree.CutElementUsageCommand.Execute();
            Assert.That(targetTree.CanPasteElementUsage, Is.True);
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            // the current container and the usage itself are no valid targets, the top element is
            targetTree.SelectedThing = sourceRow;
            Assert.That(targetTree.CanPasteElementUsage, Is.False);
            targetTree.SelectedThing = movedInTargetRow;
            Assert.That(targetTree.CanPasteElementUsage, Is.False);
            targetTree.SelectedThing = targetTree.TopElement.Single();
            Assert.That(targetTree.CanPasteElementUsage, Is.True);
            targetTree.SelectedThing = targetRow;

            // a definition in another iteration of the same model is no valid target
            var otherIteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.model.Iteration.Add(otherIteration);
            this.iteration.Element.Remove(targetDefinition);
            otherIteration.Element.Add(targetDefinition);
            targetTree.ComputePermission();
            Assert.That(targetTree.CanPasteElementUsage, Is.False);
            otherIteration.Element.Remove(targetDefinition);
            this.iteration.Element.Add(targetDefinition);
            targetTree.ComputePermission();

            // a failed move keeps the usage on the clipboard
            thingCreator.Setup(x => x.MoveElementUsage(movedUsage, targetDefinition, this.session.Object, It.IsAny<IEnumerable<Option>>())).ThrowsAsync(new InvalidOperationException("move failed"));
            await targetTree.PasteElementUsageCommand.Execute();
            Assert.That(targetTree.Feedback, Is.EqualTo("move failed"));
            Assert.That(targetTree.IsBusy, Is.False);
            Assert.That(targetTree.CanPasteElementUsage, Is.True);

            // a usage that was deleted after the cut is not moved
            thingCreator.Reset();
            this.assembler.Cache.TryRemove(movedUsage.CacheKey, out var cachedUsage);
            await targetTree.PasteElementUsageCommand.Execute();
            thingCreator.VerifyNoOtherCalls();
            Assert.That(targetTree.CanPasteElementUsage, Is.False);

            this.assembler.Cache.TryAdd(movedUsage.CacheKey, cachedUsage);
            targetTree.ComputePermission();
            await targetTree.PasteElementUsageCommand.Execute();

            thingCreator.Verify(
                x => x.MoveElementUsage(movedUsage, targetDefinition, this.session.Object, It.Is<IEnumerable<Option>>(options => options.Single() == thirdOption)),
                Times.Once);

            Assert.That(targetTree.CanPasteElementUsage, Is.False);

            sourceTree.Dispose();
            targetTree.Dispose();
        }

        [Test]
        public async Task VerifyThatDragWorks()
        {
            var vm = new ProductTreeViewModel(this.option, this.session.Object, null, this.panelNavigationService.Object, null, null);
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
            var vm = new ProductTreeViewModel(this.option, this.session.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var dropinfo = new Mock<IDropInfo>();
            var droptarget = new Mock<IDropTarget>();

            dropinfo.Setup(x => x.TargetItem).Returns(droptarget.Object);
            droptarget.Setup(x => x.Drop(It.IsAny<IDropInfo>())).Throws(new Exception("ex"));

            vm.Drop(dropinfo.Object);
            droptarget.Verify(x => x.Drop(dropinfo.Object));

            Assert.AreEqual("ex", vm.Feedback);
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
