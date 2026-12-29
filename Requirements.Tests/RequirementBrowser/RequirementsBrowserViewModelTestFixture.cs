// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RequirementsBrowserViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Requirements.Tests.RequirementBrowser
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Input;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.ReportingData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.Annotations;
    using CDP4Composition.Events;
    using CDP4Composition.Extensions;
    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;
    using CDP4Composition.Services;

    using CDP4Dal;
    using CDP4Dal.Events;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using CDP4Requirements.ViewModels;

    using CDP4RequirementsVerification;

    using CommonServiceLocator;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    /// <summary>
    /// Suite of tests for the <see cref="RequirementsBrowserViewModel"/> class.
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class RequirementBrowserViewModelTestFixture
    {
        private ConcurrentDictionary<CacheKey, Lazy<Thing>> cache;
        private readonly Uri uri = new Uri("https://www.stariongroup.eu");
        private EngineeringModel model;
        private EngineeringModelSetup modelSetup;
        private Iteration iteration;
        private ElementDefinition elementDefinition;
        private IterationSetup iterationSetup;
        private RequirementsSpecification reqSpec;
        private RequirementsGroup reqGroup;
        private DomainOfExpertise domain;
        private Assembler assembler;
        private Mock<ISession> session;
        private Participant participant;
        private Mock<IServiceLocator> serviceLocator;
        private Mock<IThingDialogNavigationService> dialogNavigation;
        private Mock<IPanelNavigationService> panelNavigation;
        private Mock<IPermissionService> permissionService;
        private Mock<IMessageBoxService> messageBoxService;
        private Person person;
        private Option option;
        private CDPMessageBus messageBus;
        private static readonly Application application = new Application();

        [SetUp]
        public void Setup()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            this.messageBus = new CDPMessageBus();
            this.session = new Mock<ISession>();
            this.assembler = new Assembler(this.uri, this.messageBus);
            this.cache = this.assembler.Cache;

            this.permissionService = new Mock<IPermissionService>();
            this.permissionService.Setup(x => x.CanRead(It.IsAny<Thing>())).Returns(true);
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<ClassKind>(), It.IsAny<Thing>())).Returns(true);

            this.serviceLocator = new Mock<IServiceLocator>();
            ServiceLocator.SetLocatorProvider(() => this.serviceLocator.Object);

            this.messageBoxService = new Mock<IMessageBoxService>();
            this.serviceLocator.Setup(x => x.GetInstance<IMessageBoxService>()).Returns(this.messageBoxService.Object);

            this.session = new Mock<ISession>();

            this.person = new Person(Guid.NewGuid(), this.cache, this.uri) { ShortName = "test" };
            this.participant = new Participant(Guid.NewGuid(), this.cache, this.uri) { SelectedDomain = null, Person = this.person };
            this.model = new EngineeringModel(Guid.NewGuid(), this.cache, this.uri);
            this.modelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.cache, this.uri) { Name = "model" };
            this.iteration = new Iteration(Guid.NewGuid(), this.cache, this.uri);
            this.elementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri);
            this.option = new Option(Guid.NewGuid(), this.cache, this.uri);
            this.iterationSetup = new IterationSetup(Guid.NewGuid(), this.cache, this.uri);
            this.reqSpec = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri);
            this.reqGroup = new RequirementsGroup(Guid.NewGuid(), this.cache, this.uri);

            this.modelSetup.IterationSetup.Add(this.iterationSetup);
            this.modelSetup.Participant.Add(this.participant);

            this.panelNavigation = new Mock<IPanelNavigationService>();
            this.dialogNavigation = new Mock<IThingDialogNavigationService>();

            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri) { Name = "test", ShortName = "test" };
            this.reqSpec.Owner = this.domain;
            this.participant.Domain.Add(this.domain);

            this.iteration.RequirementsSpecification.Add(this.reqSpec);
            this.iteration.Option.Add(this.option);
            this.iteration.DefaultOption = this.option;
            this.iteration.IterationSetup = this.iterationSetup;
            this.iteration.Element.Add(this.elementDefinition);
            this.iteration.TopElement = this.elementDefinition;

            this.model.EngineeringModelSetup = this.modelSetup;
            this.model.Iteration.Add(this.iteration);
            this.reqSpec.Group.Add(this.reqGroup);

            this.session.Setup(x => x.DataSourceUri).Returns(this.uri.ToString());
            this.session.Setup(x => x.ActivePerson).Returns(this.person);
            this.session.Setup(x => x.PermissionService).Returns(this.permissionService.Object);
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>> { { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, this.participant) } });
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.domain);
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);
        }

        [TearDown]
        public void TearDown()
        {
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public async Task VerifyThatRequirementSpecificationMayBeAddedOrRemoved()
        {
            var revision = typeof(Thing).GetProperty("RevisionNumber");
            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual(1, vm.ReqSpecificationRows.Count);

            var reqspec2 = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri);
            this.iteration.RequirementsSpecification.Add(reqspec2);
            revision.SetValue(this.iteration, 2);

            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreEqual(2, vm.ReqSpecificationRows.Count);

            this.iteration.RequirementsSpecification.Remove(reqspec2);
            revision.SetValue(this.iteration, 3);

            this.messageBus.SendObjectChangeEvent(this.iteration, EventKind.Updated);
            Assert.AreEqual(1, vm.ReqSpecificationRows.Count);
        }

        [Test]
        public async Task VerifyThatTheVandVSpecificationsAreHiddenUntilAskedFor()
        {
            var vandVSpecification = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri) { ShortName = "VNV", Name = "V&V Plan" };
            this.iteration.RequirementsSpecification.Add(vandVSpecification);

            var report = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri) { ShortName = "FAT_REPORT", Name = "FAT Report" };
            report.Category.Add(new Category(Guid.NewGuid(), this.cache, this.uri) { ShortName = "VnVReport" });
            this.iteration.RequirementsSpecification.Add(report);

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.IsFalse(vm.IsVandVDisplayed, "V&V bookkeeping is out of the way by default");
            Assert.AreEqual(1, vm.ReqSpecificationRows.Count, "neither the V&V plan nor the report is shown");

            vm.IsVandVDisplayed = true;

            Assert.AreEqual(3, vm.ReqSpecificationRows.Count, "ticking the box brings both of them in");

            vm.IsVandVDisplayed = false;

            Assert.AreEqual(1, vm.ReqSpecificationRows.Count, "unticking takes them out again");
        }

        [Test]
        public async Task VerifyThatPropertiesAreSet()
        {
            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual(1, vm.ReqSpecificationRows.Count);
            Assert.AreEqual(this.participant, vm.ActiveParticipant);
            Assert.AreEqual("Requirements, iteration_0", vm.Caption);
            Assert.AreEqual("model", vm.CurrentModel);
            Assert.AreEqual("test [test]", vm.DomainOfExpertise);
            Assert.AreEqual("model\nhttps://www.stariongroup.eu/\n ", vm.ToolTip);
        }

        [Test]
        public async Task VerifyThatActiveDomainIsDisplayed()
        {
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>
            {
                { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, null) }
            });

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            Assert.AreEqual("test [test]", vm.DomainOfExpertise);

            DomainOfExpertise domainOfExpertise = null;
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(domainOfExpertise);

            vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, null, null, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);
            
            Assert.AreEqual("None", vm.DomainOfExpertise);
        }

        [Test]
        public async Task VerifyThatCreateRequirementWorks()
        {
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>
            {
                { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, null) }
            });

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();

            vm.SelectedThing = reqSpecRow;
            Assert.IsTrue(vm.CanCreateRequirement);
            await vm.CreateRequirementCommand.Execute();

            this.dialogNavigation.Verify(x => x.Navigate(It.IsAny<Requirement>(), It.IsAny<IThingTransaction>(), this.session.Object, true, ThingDialogKind.Create, this.dialogNavigation.Object, It.IsAny<RequirementsSpecification>(), null));

            vm.SelectedThing = (RequirementsGroupRowViewModel)reqSpecRow.ContainedRows.Single(x => x.Thing is RequirementsGroup);
            Assert.IsTrue(vm.CanCreateRequirement);
            await vm.CreateRequirementCommand.Execute();

            this.dialogNavigation.Verify(x => x.Navigate(It.Is<Requirement>(r => r.Group != null), It.IsAny<IThingTransaction>(), this.session.Object, true, ThingDialogKind.Create, this.dialogNavigation.Object, It.IsAny<RequirementsSpecification>(), null));
        }

        [Test]
        public async Task VerifyThatAVandVItemCanBeCreatedFromARequirementRow()
        {
            var vnvItemCategory = new Category(Guid.NewGuid(), this.cache, this.uri) { ShortName = "VnVItem", Name = "VnV Item" };
            vnvItemCategory.PermissibleClass.Add(ClassKind.Requirement);

            var requirement = new Requirement(Guid.NewGuid(), this.cache, this.uri) { ShortName = "REQ-1", Name = "req", Owner = this.domain };
            var vnvItem = new Requirement(Guid.NewGuid(), this.cache, this.uri) { ShortName = "VNV-1", Name = "vnv", Owner = this.domain };
            vnvItem.Category.Add(vnvItemCategory);

            this.reqSpec.Requirement.Add(requirement);
            this.reqSpec.Requirement.Add(vnvItem);

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();
            var requirementRow = reqSpecRow.ContainedRows.OfType<RequirementRowViewModel>().Single(x => x.Thing == requirement);
            var vnvItemRow = reqSpecRow.ContainedRows.OfType<RequirementRowViewModel>().Single(x => x.Thing == vnvItem);

            vm.SelectedThing = requirementRow;
            vm.ComputePermission();
            vm.PopulateContextMenu();

            Assert.Multiple(() =>
            {
                Assert.That(vm.ContextMenu.Select(x => x.Header), Does.Contain("Create a V&V Item"));
                Assert.That(((ICommand)vm.CreateVandVItemCommand).CanExecute(null), Is.True);
            });

            vm.SelectedThing = vnvItemRow;
            vm.ComputePermission();
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.Select(x => x.Header), Does.Not.Contain("Create a V&V Item"), "a V&V item is not itself verified by another one");

            vm.SelectedThing = reqSpecRow;
            vm.ComputePermission();
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.Select(x => x.Header), Does.Not.Contain("Create a V&V Item"), "only a requirement is covered by a V&V item");

            this.reqSpec.IsDeprecated = true;

            vm.SelectedThing = requirementRow;
            vm.ComputePermission();
            vm.PopulateContextMenu();

            Assert.Multiple(() =>
            {
                Assert.That(vm.ContextMenu.Select(x => x.Header), Does.Not.Contain("Create a V&V Item"), "a requirement of a deprecated specification is deprecated with it");
                Assert.That(((ICommand)vm.CreateVandVItemCommand).CanExecute(null), Is.False);
            });

            this.reqSpec.IsDeprecated = false;
            requirement.IsDeprecated = true;

            vm.ComputePermission();
            vm.PopulateContextMenu();

            Assert.That(vm.ContextMenu.Select(x => x.Header), Does.Not.Contain("Create a V&V Item"), "a deprecated requirement is not verified either");
        }

        [Test]
        public async Task VerifyThatTheSelectedRowIsHighlightedInTheOtherPanels()
        {
            var vnvItemCategory = new Category(Guid.NewGuid(), this.cache, this.uri) { ShortName = "VnVItem", Name = "VnV Item" };
            vnvItemCategory.PermissibleClass.Add(ClassKind.Requirement);

            var requirement = new Requirement(Guid.NewGuid(), this.cache, this.uri) { ShortName = "REQ-1", Name = "req", Owner = this.domain };
            var vnvItem = new Requirement(Guid.NewGuid(), this.cache, this.uri) { ShortName = "VNV-1", Name = "vnv", Owner = this.domain };
            vnvItem.Category.Add(vnvItemCategory);

            this.reqSpec.Requirement.Add(requirement);
            this.reqSpec.Requirement.Add(vnvItem);

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();
            var requirementRow = reqSpecRow.ContainedRows.OfType<RequirementRowViewModel>().Single(x => x.Thing == requirement);
            var vnvItemRow = reqSpecRow.ContainedRows.OfType<RequirementRowViewModel>().Single(x => x.Thing == vnvItem);

            vm.SelectedThing = requirementRow;
            vm.PopulateContextMenu();

            Assert.Multiple(() =>
            {
                Assert.That(
                    vm.ContextMenu.Skip(vm.ContextMenu.Count - 2).Select(x => x.Header),
                    Is.EqualTo(new[] { "Highlight in Other Panels", "Clear Highlighting" }),
                    "the highlighting entries sit together at the end of the menu");

                Assert.That(((ICommand)vm.HighlightInOtherPanelsCommand).CanExecute(null), Is.True);
            });

            var highlighted = new List<Thing>();

            using (this.messageBus.Listen<HighlightEvent>(requirement).Subscribe(x => highlighted.Add(x.HighlightedThing)))
            using (this.messageBus.Listen<HighlightEvent>(vnvItem).Subscribe(x => highlighted.Add(x.HighlightedThing)))
            {
                await vm.HighlightInOtherPanelsCommand.Execute();

                Assert.That(highlighted, Is.Not.Empty.And.All.SameAs(requirement), "a requirement highlights itself, not the items covering it");

                highlighted.Clear();
                vm.SelectedThing = vnvItemRow;

                await vm.HighlightInOtherPanelsCommand.Execute();
            }

            Assert.That(highlighted, Is.Not.Empty.And.All.SameAs(vnvItem), "a V&V item shown in this browser highlights the item itself");
        }

        [Test]
        public async Task VerifyThatAHighlightedRequirementOpensEveryBranchAboveIt()
        {
            var requirement = new Requirement(Guid.NewGuid(), this.cache, this.uri) { ShortName = "REQ-1", Name = "req", Owner = this.domain, Group = this.reqGroup };
            this.reqSpec.Requirement.Add(requirement);

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();
            var groupRow = reqSpecRow.ContainedRows.OfType<RequirementsGroupRowViewModel>().Single();
            var requirementRow = groupRow.ContainedRows.OfType<RequirementRowViewModel>().Single(x => x.Thing == requirement);

            reqSpecRow.IsExpanded = false;
            groupRow.IsExpanded = false;

            this.messageBus.Highlight(requirement);

            Assert.Multiple(() =>
            {
                Assert.That(requirementRow.IsHighlighted, Is.True);
                Assert.That(groupRow.IsExpanded, Is.True, "the group holding the requirement is opened");
                Assert.That(reqSpecRow.IsExpanded, Is.True, "and so is the specification above it");
            });

            await vm.ClearHighlightingCommand.Execute();

            Assert.That(requirementRow.IsHighlighted, Is.False);
        }

        [Test]
        public async Task VerifyThatRequirementVerificationWorks()
        {
            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();

            Assert.IsTrue(vm.CanVerifyRequirements);
            vm.ExecuteVerifyRequirements(this.iteration.DefaultOption);
            Assert.AreEqual(RequirementStateOfCompliance.Inconclusive, reqSpecRow.RequirementStateOfCompliance);
        }

        [Test]
        public async Task VerifyThatDeprecatedRequirementSpecificationsAreNotVerified()
        {
            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();

            Assert.IsTrue(vm.CanVerifyRequirements);
            reqSpecRow.RequirementStateOfCompliance = RequirementStateOfCompliance.Unknown;
            reqSpecRow.Thing.IsDeprecated = true;

            vm.ExecuteVerifyRequirements(this.iteration.DefaultOption);
            Assert.AreEqual(RequirementStateOfCompliance.Unknown, reqSpecRow.RequirementStateOfCompliance);
        }

        [Test]
        public async Task VerifyThatNoTopElementSetResultsInMessageBox()
        {
            this.iteration.TopElement = null;

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var reqSpecRow = vm.ReqSpecificationRows.Single();

            Assert.IsTrue(vm.CanVerifyRequirements);
            vm.ExecuteVerifyRequirements(this.iteration.DefaultOption);

            Assert.AreEqual(RequirementStateOfCompliance.Unknown, reqSpecRow.RequirementStateOfCompliance);

            this.messageBoxService.Verify(
                x => x.Show(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<MessageBoxButton>(),
                    MessageBoxImage.Warning
                )
            );
        }

        [Test]
        public async Task VerifyThatAnnotationsCanBeRaisedAndWorkedFromTheRequirementsBrowser()
        {
            // regression: the browser offered one hard-coded create command per annotation kind, each navigating to
            // a ThingDialog the IME does not register, and no way at all to read, reply to or close what was raised.
            // Only the V&V browser could do any of it.
            var requirement = new Requirement(Guid.NewGuid(), this.cache, this.uri) { ShortName = "REQ-1", Name = "a requirement", Owner = this.domain };
            this.reqSpec.Requirement.Add(requirement);

            var rid = new ReviewItemDiscrepancy(Guid.NewGuid(), this.cache, this.uri) { ShortName = "RID-1", Title = "a discrepancy", Status = AnnotationStatusKind.OPEN, Owner = this.domain };
            var note = new EngineeringModelDataNote(Guid.NewGuid(), this.cache, this.uri) { Content = "a note" };

            foreach (var annotation in new EngineeringModelDataAnnotation[] { rid, note })
            {
                var reference = new ModellingThingReference(Guid.NewGuid(), this.cache, this.uri) { ReferencedThing = requirement };
                annotation.PrimaryAnnotatedThing = reference;
                annotation.RelatedThing.Add(reference);
            }

            this.model.ModellingAnnotation.Add(rid);
            this.model.GenericNote.Add(note);

            var vm = new RequirementsBrowserViewModel(this.iteration, this.session.Object, this.dialogNavigation.Object, this.panelNavigation.Object, null, null);
            await this.DelayedCheck(() => vm.SingleRunBackgroundWorker == null);

            var requirementRow = vm.ReqSpecificationRows
                .SelectMany(row => row.ContainedRows)
                .OfType<RequirementRowViewModel>()
                .Single(row => row.Thing == requirement);

            vm.SelectedThing = requirementRow;
            vm.PopulateContextMenu();

            Assert.Multiple(() =>
            {
                // every kind is creatable, and the command behind it actually runs
                Assert.That(vm.CreateAnnotationCommands.Count, Is.EqualTo(5));
                Assert.That(vm.CreateAnnotationMenuGroup.SubMenu.Select(x => x.Header), Does.Contain("Model Note"));
                Assert.That(vm.CreateAnnotationMenuGroup.SubMenu.Select(x => x.Header), Does.Contain("Review Item Discrepancy"));
                Assert.That(vm.CreateAnnotationCommands.Values.All(command => ((ICommand)command).CanExecute(null)), Is.True);

                // both kinds raised against the requirement are listed, a model note included
                Assert.That(vm.AnnotationMenuGroup.SubMenu.Count, Is.EqualTo(2));
                Assert.That(vm.AnnotationMenuGroup.SubMenu.Select(x => x.Header), Does.Contain("RID-1, Review Item Discrepancy (OPEN)"));
                Assert.That(vm.AnnotationMenuGroup.SubMenu.Select(x => x.Header), Does.Contain("NOTE, Model Note"));

                // and each one can be opened, replied to and retired
                var ridMenu = vm.AnnotationMenuGroup.SubMenu.Single(x => x.Header.StartsWith("RID-1"));
                Assert.That(ridMenu.SubMenu.Select(x => x.Header), Is.EquivalentTo(new[] { "Open Discussion Board...", "Reply...", "Set Status", "Delete" }));

                // every status the SDK defines is offered, not just a hand-picked three
                var statusMenu = ridMenu.SubMenu.Single(x => x.Header == "Set Status");
                Assert.That(statusMenu.SubMenu.Count, Is.EqualTo(6));
                Assert.That(statusMenu.SubMenu.Select(x => x.Header), Does.Contain("Mark Invalid (Raised in Error)"));
                Assert.That(statusMenu.SubMenu.Select(x => x.Header), Does.Contain("Mark Won't Fix"));
                Assert.That(statusMenu.SubMenu.Select(x => x.Header), Does.Contain("Mark Not Applicable"));

                // the status it already has is the one you cannot pick
                Assert.That(statusMenu.SubMenu.Single(x => x.Header == "Reopen").CanExecute, Is.False);
                Assert.That(statusMenu.SubMenu.Single(x => x.Header == "Close (Accepted)").CanExecute, Is.True);

                // a mistyped note has to be removable, not just closable, and a note has no status to set
                Assert.That(ridMenu.SubMenu.Single(x => x.Header == "Delete").CanExecute, Is.True);
                var noteMenu = vm.AnnotationMenuGroup.SubMenu.Single(x => x.Header.StartsWith("NOTE"));
                Assert.That(noteMenu.SubMenu.Single(x => x.Header == "Delete").CanExecute, Is.True);
                Assert.That(noteMenu.SubMenu.Select(x => x.Header), Does.Not.Contain("Set Status"));

                // the row carries the badge that is the only indication outside the menu
                Assert.That(requirementRow.AnnotationState, Is.EqualTo(AnnotationState.Open));
                Assert.That(requirementRow.AnnotationIndicator, Is.EqualTo("RID-1 +1"));
                Assert.That(requirementRow.AnnotationSummary, Does.Contain("Model Note: NOTE"));

                // and the icon dot follows the same state
                Assert.That(requirementRow.ThingStatus.AnnotationState, Is.EqualTo(AnnotationState.Open));

                // the filter column reads the annotations themselves, so the browser can be narrowed by kind
                Assert.That(requirementRow.AnnotationList, Is.EquivalentTo(new EngineeringModelDataAnnotation[] { rid, note }));
            });

            // closing the only concession leaves the note, which has no status, so the row reads as resolved
            rid.Status = AnnotationStatusKind.CLOSED;
            requirementRow.RefreshAnnotationState();

            Assert.Multiple(() =>
            {
                Assert.That(requirementRow.AnnotationState, Is.EqualTo(AnnotationState.Resolved));
                Assert.That(requirementRow.ThingStatus.AnnotationState, Is.EqualTo(AnnotationState.Resolved), "the icon dot must go grey with the row, not stay stale");
            });

            vm.Dispose();
        }

        /// <summary>
        /// Checks for <see cref="BackgroundWorker"/>s to finish
        /// </summary>
        /// <param name="check">Action to check</param>
        /// <param name="maxNumberOfChecks">Number of checks (100ms per check)</param>
        /// <returns>an awaitable <see cref="Task"/></returns>
        private async Task DelayedCheck(Func<bool> check, int maxNumberOfChecks = 10)
        {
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
