// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RelationshipTraceabilityViewModelTestFixture.cs" company="Starion Group S.A.">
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
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Input;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.DragDrop;
    using CDP4Composition.Events;
    using CDP4Composition.Exceptions;
    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Events;
    using CDP4Composition.Navigation.Interfaces;
    using CDP4Composition.PluginSettingService;
    using CDP4Composition.ViewModels;
    using CDP4Composition.ViewModels.DialogResult;

    using CDP4Dal;
    using CDP4Dal.Events;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using CDP4DalCommon.Protocol.Operations;

    using CDP4Grapher.Behaviors;
    using CDP4Grapher.Helpers;
    using CDP4Grapher.Settings;
    using CDP4Grapher.ViewModels;

    using DevExpress.Diagram.Core;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    /// <summary>
    /// Suite of tests for the <see cref="RelationshipTraceabilityViewModel"/> class
    /// </summary>
    [TestFixture]
    public class RelationshipTraceabilityViewModelTestFixture
    {
        private Mock<ISession> session;
        private Mock<IPermissionService> permissionService;
        private Mock<IThingDialogNavigationService> thingDialogNavigationService;
        private Mock<IPanelNavigationService> panelNavigationService;
        private Mock<IDialogNavigationService> dialogNavigationService;
        private Mock<IPluginSettingsService> pluginSettingsService;
        private readonly Uri uri = new Uri("http://test.com");
        private CDPMessageBus messageBus;
        private Assembler assembler;
        private ConcurrentDictionary<CacheKey, Lazy<Thing>> cache;

        private SiteDirectory sitedir;
        private SiteReferenceDataLibrary srdl;
        private EngineeringModelSetup modelsetup;
        private IterationSetup iterationsetup;
        private Person person;
        private Participant participant;
        private EngineeringModel model;
        private Iteration iteration;
        private DomainOfExpertise domain;

        private Category specCategory;
        private Category traceCategory;
        private Category otherCategory;

        private RequirementsSpecification spec1;
        private RequirementsSpecification spec2;
        private RequirementsSpecification spec3;
        private ElementDefinition elementDefinition;

        private GrapherPluginSettings settings;

        [SetUp]
        public void Setup()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            this.messageBus = new CDPMessageBus();
            this.session = new Mock<ISession>();
            this.assembler = new Assembler(this.uri, this.messageBus);
            this.cache = this.assembler.Cache;
            this.permissionService = new Mock<IPermissionService>();
            this.thingDialogNavigationService = new Mock<IThingDialogNavigationService>();
            this.panelNavigationService = new Mock<IPanelNavigationService>();
            this.dialogNavigationService = new Mock<IDialogNavigationService>();
            this.pluginSettingsService = new Mock<IPluginSettingsService>();

            this.sitedir = new SiteDirectory(Guid.NewGuid(), this.cache, this.uri);
            this.srdl = new SiteReferenceDataLibrary(Guid.NewGuid(), this.cache, this.uri);
            this.modelsetup = new EngineeringModelSetup(Guid.NewGuid(), this.cache, this.uri) { Name = "model" };
            this.iterationsetup = new IterationSetup(Guid.NewGuid(), this.cache, this.uri);
            this.person = new Person(Guid.NewGuid(), this.cache, this.uri);
            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri) { Name = "domain" };
            this.participant = new Participant(Guid.NewGuid(), this.cache, this.uri) { Person = this.person, SelectedDomain = this.domain };

            this.sitedir.Model.Add(this.modelsetup);
            this.sitedir.SiteReferenceDataLibrary.Add(this.srdl);
            this.sitedir.Person.Add(this.person);
            this.sitedir.Domain.Add(this.domain);
            this.modelsetup.IterationSetup.Add(this.iterationsetup);
            this.modelsetup.Participant.Add(this.participant);

            this.model = new EngineeringModel(Guid.NewGuid(), this.cache, this.uri) { EngineeringModelSetup = this.modelsetup };
            this.iteration = new Iteration(Guid.NewGuid(), this.cache, this.uri) { IterationSetup = this.iterationsetup };
            this.model.Iteration.Add(this.iteration);

            this.specCategory = new Category(Guid.NewGuid(), this.cache, this.uri) { Name = "spec", ShortName = "spec" };
            this.specCategory.PermissibleClass.Add(ClassKind.RequirementsSpecification);

            this.traceCategory = new Category(Guid.NewGuid(), this.cache, this.uri) { Name = "trace", ShortName = "trace" };
            this.traceCategory.PermissibleClass.Add(ClassKind.BinaryRelationship);

            this.otherCategory = new Category(Guid.NewGuid(), this.cache, this.uri) { Name = "other", ShortName = "other" };
            this.otherCategory.PermissibleClass.Add(ClassKind.BinaryRelationship);
            this.otherCategory.PermissibleClass.Add(ClassKind.ElementDefinition);
            this.srdl.DefinedCategory.Add(this.specCategory);
            this.srdl.DefinedCategory.Add(this.traceCategory);
            this.srdl.DefinedCategory.Add(this.otherCategory);

            this.spec1 = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri) { ShortName = "spec1" };
            this.spec2 = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri) { ShortName = "spec2" };
            this.spec3 = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri) { ShortName = "spec3" };
            this.elementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri) { ShortName = "ed" };

            this.spec1.Category.Add(this.specCategory);
            this.spec2.Category.Add(this.specCategory);

            this.iteration.RequirementsSpecification.Add(this.spec1);
            this.iteration.RequirementsSpecification.Add(this.spec2);
            this.iteration.RequirementsSpecification.Add(this.spec3);
            this.iteration.Element.Add(this.elementDefinition);

            // the iteration itself is cached without an iteration key, unlike the things it contains
            this.cache.TryAdd(new CacheKey(this.iteration.Iid, null), new Lazy<Thing>(() => this.iteration));

            this.AddToCache(this.spec1);
            this.AddToCache(this.spec2);
            this.AddToCache(this.spec3);
            this.AddToCache(this.elementDefinition);

            this.settings = new GrapherPluginSettings();
            this.pluginSettingsService.Setup(x => x.Read<GrapherPluginSettings>(false)).Returns(this.settings);

            this.session.Setup(x => x.RetrieveSiteDirectory()).Returns(this.sitedir);
            this.session.Setup(x => x.ActivePerson).Returns(this.person);
            this.session.Setup(x => x.PermissionService).Returns(this.permissionService.Object);
            this.session.Setup(x => x.OpenIterations).Returns(new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>>());
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);
            this.session.Setup(x => x.Assembler).Returns(this.assembler);
            this.session.Setup(x => x.OpenReferenceDataLibraries).Returns(new List<ReferenceDataLibrary> { this.srdl });
        }

        [TearDown]
        public void TearDown()
        {
            this.messageBus.ClearSubscriptions();
        }

        /// <summary>
        /// Adds a <see cref="Thing"/> to the assembler cache under the iteration under test
        /// </summary>
        /// <param name="thing">The <see cref="Thing"/> to add</param>
        private void AddToCache(Thing thing)
        {
            this.cache.TryAdd(new CacheKey(thing.Iid, this.iteration.Iid), new Lazy<Thing>(() => thing));
        }

        /// <summary>
        /// Adds a <see cref="BinaryRelationship"/> to the <see cref="Iteration"/> under test
        /// </summary>
        /// <param name="source">The source <see cref="Thing"/></param>
        /// <param name="target">The target <see cref="Thing"/></param>
        /// <param name="categories">The <see cref="Category"/>s of the relationship</param>
        /// <returns>The created <see cref="BinaryRelationship"/></returns>
        private BinaryRelationship AddBinaryRelationship(Thing source, Thing target, params Category[] categories)
        {
            var relationship = new BinaryRelationship(Guid.NewGuid(), this.cache, this.uri)
            {
                Source = source,
                Target = target
            };

            relationship.Category.AddRange(categories);
            this.iteration.Relationship.Add(relationship);
            this.AddToCache(relationship);

            return relationship;
        }

        /// <summary>
        /// Creates the <see cref="RelationshipTraceabilityViewModel"/> under test
        /// </summary>
        /// <returns>The created <see cref="RelationshipTraceabilityViewModel"/></returns>
        private RelationshipTraceabilityViewModel CreateViewModel()
        {
            return new RelationshipTraceabilityViewModel(
                this.iteration,
                this.session.Object,
                this.thingDialogNavigationService.Object,
                this.panelNavigationService.Object,
                this.dialogNavigationService.Object,
                this.pluginSettingsService.Object);
        }

        [Test]
        public void VerifyThatAMissingSettingsFileIsCreatedOnFirstUse()
        {
            this.pluginSettingsService
                .Setup(x => x.Read<GrapherPluginSettings>(false))
                .Throws(new PluginSettingsException("The PluginSettings could not be read", new System.IO.FileNotFoundException()));

            RelationshipTraceabilityViewModel viewModel = null;
            Assert.DoesNotThrow(() => viewModel = this.CreateViewModel());

            Assert.That(viewModel.SavedConfigurations, Is.Empty);
            this.pluginSettingsService.Verify(x => x.Write(It.IsAny<GrapherPluginSettings>()), Times.Once);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatPanelInitializesEmpty()
        {
            var viewModel = this.CreateViewModel();

            Assert.That(viewModel.Caption, Is.Not.Null.Or.Empty);
            Assert.That(viewModel.ToolTip, Is.Not.Null.Or.Empty);
            Assert.That(viewModel.Nodes, Is.Empty);
            Assert.That(viewModel.Edges, Is.Empty);

            // only categories permissible on the offered class kinds are shown
            Assert.That(viewModel.PossibleCategories, Is.EquivalentTo(new[] { this.specCategory, this.otherCategory }));
            Assert.That(viewModel.PossibleRelationshipCategories, Is.EquivalentTo(new[] { this.traceCategory, this.otherCategory }));

            // the curated class kind set, not every categorizable class kind of the model
            Assert.That(viewModel.PossibleClassKinds, Does.Contain(ClassKind.RequirementsSpecification));
            Assert.That(viewModel.PossibleClassKinds, Does.Not.Contain(ClassKind.Glossary));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatPossibleCategoriesFollowTheSelectedRootClassKinds()
        {
            var viewModel = this.CreateViewModel();

            viewModel.SelectedRootClassKinds = new List<ClassKind> { ClassKind.RequirementsSpecification };
            Assert.That(viewModel.PossibleCategories, Is.EquivalentTo(new[] { this.specCategory }));

            viewModel.SelectedRootClassKinds = new List<ClassKind> { ClassKind.ElementDefinition };
            Assert.That(viewModel.PossibleCategories, Is.EquivalentTo(new[] { this.otherCategory }));

            viewModel.SelectedRootClassKinds = new List<ClassKind>();
            Assert.That(viewModel.PossibleCategories, Is.EquivalentTo(new[] { this.specCategory, this.otherCategory }));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatDroppingAThingAddsARootAndComputesTheGraph()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);

            var viewModel = this.CreateViewModel();

            var dropInfo = new Mock<IDropInfo>();
            dropInfo.Setup(x => x.Payload).Returns(this.spec1);
            dropInfo.SetupProperty(x => x.Effects);

            viewModel.DragOver(dropInfo.Object);
            Assert.That(dropInfo.Object.Effects, Is.EqualTo(DragDropEffects.Copy));

            await viewModel.Drop(dropInfo.Object);

            // default configuration: two levels down
            Assert.That(viewModel.RootThings, Is.EquivalentTo(new Thing[] { this.spec1 }));
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3 }));
            Assert.That(viewModel.Edges.Count, Is.EqualTo(2));
            Assert.That(viewModel.StatusMessage, Does.Contain("3 nodes"));

            // dropping the same thing again is refused
            viewModel.DragOver(dropInfo.Object);
            Assert.That(dropInfo.Object.Effects, Is.EqualTo(DragDropEffects.None));

            // a thing that does not belong to this iteration is refused
            var foreignThing = new RequirementsSpecification(Guid.NewGuid(), this.cache, this.uri);
            dropInfo.Setup(x => x.Payload).Returns(foreignThing);

            viewModel.DragOver(dropInfo.Object);
            Assert.That(dropInfo.Object.Effects, Is.EqualTo(DragDropEffects.None));

            await viewModel.Drop(dropInfo.Object);
            Assert.That(viewModel.RootThings, Does.Not.Contain(foreignThing));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatClassKindAndCategoryRootsAreComputed()
        {
            this.AddBinaryRelationship(this.spec1, this.elementDefinition, this.traceCategory);

            var viewModel = this.CreateViewModel();

            viewModel.SelectedRootClassKinds = new List<ClassKind> { ClassKind.RequirementsSpecification };

            // spec1..spec3 are roots, spec1 reaches the element definition
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3, this.elementDefinition }));

            viewModel.SelectedRootCategories = new List<Category> { this.specCategory };

            // only spec1 and spec2 carry the spec category
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.elementDefinition }));

            // multiple class kinds combine: the uncategorized element definition becomes a root through its own kind
            viewModel.SelectedRootCategories = new List<Category>();
            viewModel.SelectedRootClassKinds = new List<ClassKind> { ClassKind.RequirementsSpecification, ClassKind.ElementDefinition };

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3, this.elementDefinition }));
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.elementDefinition).IsRoot, Is.True);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatExcludingANodeRemovesItAndItsSubtree()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);

            var viewModel = this.CreateViewModel();

            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(viewModel.Nodes.Count, Is.EqualTo(3));

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);
            await viewModel.ExcludeSelectedNodeCommand.Execute();

            // spec3 was only reachable through spec2, so it disappears with it
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1 }));
            Assert.That(viewModel.StatusMessage, Does.Contain("1 excluded"));
            Assert.That(viewModel.SelectedNode, Is.Null);

            // the exclusion is listed and can be restored individually
            Assert.That(viewModel.ExcludedThings, Is.EquivalentTo(new Thing[] { this.spec2 }));

            viewModel.SelectedExcludedThing = this.spec2;
            await viewModel.RestoreExcludedThingCommand.Execute();

            Assert.That(viewModel.Nodes.Count, Is.EqualTo(3));
            Assert.That(viewModel.ExcludedThings, Is.Empty);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatTheSelectedNodeIsHighlightedInTheOtherPanels()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();

            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(((ICommand)viewModel.HighlightSelectedThingCommand).CanExecute(null), Is.False, "nothing is selected yet");

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);

            var highlighted = new List<Thing>();
            var cancelCount = 0;

            using (this.messageBus.Listen<HighlightEvent>(this.spec2).Subscribe(x => highlighted.Add(x.HighlightedThing)))
            using (this.messageBus.Listen<CancelHighlightEvent>().Subscribe(_ => cancelCount++))
            {
                await viewModel.HighlightSelectedThingCommand.Execute();
            }

            Assert.That(highlighted, Is.Not.Empty.And.All.SameAs(this.spec2));
            Assert.That(cancelCount, Is.EqualTo(1));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatEdgesRunInLevelOrderAndMarkReversedArrows()
        {
            // spec1 -> spec2 along the arrows, spec3 -> spec2 against them (reached at level 2)
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec3, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);

            await viewModel.AddLevelFilterRowCommand.Execute();
            var row = viewModel.LevelFilterRows.Single();
            row.Level = 2;
            row.SelectedDirection = TraceabilityDirectionOption.All.Single(x => x.Direction == RelationshipTraversalDirection.AgainstArrows);

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3 }));

            var alongEdge = viewModel.Edges.Single(x => x.FromId == this.spec1.Iid);
            Assert.That(alongEdge.ToId, Is.EqualTo(this.spec2.Iid));
            Assert.That(alongEdge.IsReversed, Is.False);

            // the reversed link is laid out level 1 -> level 2 but flagged so the arrow is drawn backwards
            var reversedEdge = viewModel.Edges.Single(x => x.ToId == this.spec3.Iid);
            Assert.That(reversedEdge.FromId, Is.EqualTo(this.spec2.Iid));
            Assert.That(reversedEdge.IsReversed, Is.True);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatDroppingAnExcludedThingLiftsTheExclusion()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);
            await viewModel.ExcludeSelectedNodeCommand.Execute();

            Assert.That(viewModel.ExcludedThings, Is.EquivalentTo(new Thing[] { this.spec2 }));

            var dropInfo = new Mock<IDropInfo>();
            dropInfo.Setup(x => x.Payload).Returns(this.spec2);
            dropInfo.SetupProperty(x => x.Effects);

            viewModel.DragOver(dropInfo.Object);
            Assert.That(dropInfo.Object.Effects, Is.EqualTo(DragDropEffects.Copy));

            await viewModel.Drop(dropInfo.Object);

            // the accepted drop actually shows the thing instead of being swallowed by the exclusion
            Assert.That(viewModel.ExcludedThings, Is.Empty);
            Assert.That(viewModel.RootThings, Does.Contain(this.spec2));
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Does.Contain(this.spec2));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatDeprecatingADisplayedThingRefreshesTheDiagram()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(viewModel.Nodes.Count, Is.EqualTo(2));

            this.spec2.IsDeprecated = true;
            this.messageBus.SendObjectChangeEvent(this.spec2, EventKind.Updated);

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1 }));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatRenamingADisplayedThingRefreshesTheDiagram()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            this.spec2.ShortName = "renamed";
            this.messageBus.SendObjectChangeEvent(this.spec2, EventKind.Updated);

            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).ShortName, Is.EqualTo("renamed"));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheEdgeToolTipShowsTheKindAndCategoriesOfTheRelationship()
        {
            this.spec1.Name = "Alpha";
            this.spec2.Name = "Beta";

            var relationship = this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory, this.otherCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            var edge = viewModel.Edges.Single(x => x.Relationship == relationship);

            // the kind of relationship, and the categories that stand in for the relationship rule
            Assert.That(edge.ToolTip, Does.Contain(ClassKind.BinaryRelationship.ToString()));
            Assert.That(edge.ToolTip, Does.Contain(this.traceCategory.Name));
            Assert.That(edge.ToolTip, Does.Contain(this.otherCategory.Name));

            // and the endpoints it runs between
            Assert.That(edge.ToolTip, Does.Contain("Alpha"));
            Assert.That(edge.ToolTip, Does.Contain("Beta"));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheNodeToolTipShowsTheCategoriesAndTheDefinition()
        {
            this.spec1.Name = "Alpha";
            this.spec2.Name = "Beta";
            this.spec1.Definition.Add(new Definition(Guid.NewGuid(), this.cache, this.uri) { LanguageCode = "en-GB", Content = "the hovering description" });

            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            var node = viewModel.Nodes.Single(x => x.Thing == this.spec1);

            Assert.That(node.ToolTip, Does.Contain(ClassKind.RequirementsSpecification.ToString()));
            Assert.That(node.ToolTip, Does.Contain("Alpha"));
            Assert.That(node.ToolTip, Does.Contain(this.specCategory.Name));
            Assert.That(node.ToolTip, Does.Contain("the hovering description"));

            // a node without a definition or categories still gets a tool tip
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).ToolTip, Does.Contain("Beta"));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatEditAndInspectActOnTheSelectedNodeOrEdge()
        {
            var relationship = this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            // nothing is selected, so neither command can run
            Assert.That(await viewModel.EditSelectedThingCommand.CanExecute.FirstAsync(), Is.False);
            Assert.That(await viewModel.InspectSelectedThingCommand.CanExecute.FirstAsync(), Is.False);

            // a selected node is edited as its own Thing
            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);

            Assert.That(await viewModel.EditSelectedThingCommand.CanExecute.FirstAsync(), Is.True);
            await viewModel.EditSelectedThingCommand.Execute();

            this.thingDialogNavigationService.Verify(
                x => x.Navigate(It.Is<Thing>(t => t.Iid == this.spec2.Iid), It.IsAny<IThingTransaction>(), this.session.Object, true, ThingDialogKind.Update, this.thingDialogNavigationService.Object, It.IsAny<Thing>(), It.IsAny<IEnumerable<Thing>>()),
                Times.Once);

            // a selected edge acts on the Relationship it depicts
            viewModel.SelectedNode = null;
            viewModel.SelectedEdge = viewModel.Edges.Single(x => x.Relationship == relationship);

            Assert.That(await viewModel.InspectSelectedThingCommand.CanExecute.FirstAsync(), Is.True);
            await viewModel.InspectSelectedThingCommand.Execute();

            this.thingDialogNavigationService.Verify(
                x => x.Navigate(relationship, It.IsAny<IThingTransaction>(), this.session.Object, true, ThingDialogKind.Inspect, this.thingDialogNavigationService.Object, It.IsAny<Thing>(), It.IsAny<IEnumerable<Thing>>()),
                Times.Once);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheUpwardConeIsLaidOutAboveTheRoot()
        {
            // spec3 -> spec2 -> spec1, so from spec1 the chain runs upward: spec2 at -1, spec3 at -2
            var toRoot = this.AddBinaryRelationship(this.spec2, this.spec1, this.traceCategory);
            var toAncestor = this.AddBinaryRelationship(this.spec3, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.DepthDown = 0;
            viewModel.DepthUp = 2;

            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).Level, Is.EqualTo(-1));
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec3).Level, Is.EqualTo(-2));

            // every connector runs from the higher to the lower node, so the ancestors stack above the root
            var rootEdge = viewModel.Edges.Single(x => x.Relationship == toRoot);
            Assert.That(rootEdge.FromId, Is.EqualTo(this.spec2.Iid));
            Assert.That(rootEdge.ToId, Is.EqualTo(this.spec1.Iid));

            var ancestorEdge = viewModel.Edges.Single(x => x.Relationship == toAncestor);
            Assert.That(ancestorEdge.FromId, Is.EqualTo(this.spec3.Iid));
            Assert.That(ancestorEdge.ToId, Is.EqualTo(this.spec2.Iid));

            // both keep the model arrow, so neither is drawn reversed
            Assert.That(rootEdge.IsReversed, Is.False);
            Assert.That(ancestorEdge.IsReversed, Is.False);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheUpwardAndDownwardConesAreLaidOutOnOppositeSidesOfTheRoot()
        {
            // spec2 -> spec1 -> spec3, so spec2 is an ancestor and spec3 a descendant of the root
            this.AddBinaryRelationship(this.spec2, this.spec1, this.traceCategory);
            this.AddBinaryRelationship(this.spec1, this.spec3, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.DepthDown = 1;
            viewModel.DepthUp = 1;

            var levels = viewModel.Nodes.ToDictionary(x => x.Thing, x => x.Level);

            Assert.That(levels[this.spec2], Is.LessThan(levels[this.spec1]));
            Assert.That(levels[this.spec3], Is.GreaterThan(levels[this.spec1]));

            // the connectors follow that same order, which is what the layout ranks on
            foreach (var edge in viewModel.Edges)
            {
                var from = viewModel.Nodes.Single(x => x.Id == edge.FromId).Level;
                var to = viewModel.Nodes.Single(x => x.Id == edge.ToId).Level;

                Assert.That(from, Is.LessThanOrEqualTo(to));
            }

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheDefaultDirectionIsApplied()
        {
            // both arrows point at spec1, so the natural downward expansion finds nothing
            this.AddBinaryRelationship(this.spec2, this.spec1, this.traceCategory);
            this.AddBinaryRelationship(this.spec3, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(viewModel.Nodes.Count, Is.EqualTo(1));

            viewModel.SelectedDefaultDirection = viewModel.PossibleDirections.First(x => x.Direction == RelationshipTraversalDirection.AgainstArrows);

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3 }));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatLayoutDirectionAndExportAreForwardedToTheBehavior()
        {
            var behavior = new Mock<ITraceabilityDiagramBehavior>();

            var viewModel = this.CreateViewModel();
            viewModel.Behavior = behavior.Object;

            viewModel.LayoutDirection = Direction.Up;
            behavior.Verify(x => x.ApplyLayout(), Times.Once);

            await viewModel.ExportCommand.Execute("SVG");
            behavior.Verify(x => x.Export(DiagramExportFormat.SVG), Times.Once);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheDefaultLevelFilterIsApplied()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec1, this.spec3, this.otherCategory);

            var viewModel = this.CreateViewModel();

            viewModel.RootThings.Add(this.spec1);
            viewModel.SelectedDefaultLevelCategories = new List<Category> { this.traceCategory };

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2 }));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatALevelFilterOverrideRowIsApplied()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);

            await viewModel.AddLevelFilterRowCommand.Execute();
            var row = viewModel.LevelFilterRows.Single();

            row.Level = 2;
            row.SelectedCategories = new List<Category> { this.otherCategory };

            // level two only follows the other category, so spec3 is no longer reached
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2 }));

            viewModel.SelectedLevelFilterRow = row;
            await viewModel.RemoveLevelFilterRowCommand.Execute();

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3 }));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheMaxNodeWarningTrips()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);

            var viewModel = this.CreateViewModel();

            viewModel.RootThings.Add(this.spec1);
            viewModel.MaxNodes = 2;

            Assert.That(viewModel.IsMaxNodeCountReached, Is.True);
            Assert.That(viewModel.Nodes.Count, Is.EqualTo(2));

            viewModel.MaxNodes = 300;

            Assert.That(viewModel.IsMaxNodeCountReached, Is.False);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatARelationshipChangeRecomputesTheGraph()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(viewModel.Nodes.Count, Is.EqualTo(2));

            var newRelationship = this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);
            this.messageBus.SendObjectChangeEvent(newRelationship, EventKind.Added);

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3 }));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatAConfigurationIsSavedThroughTheSharedDialogAndCanBeApplied()
        {
            var viewModel = this.CreateViewModel();

            viewModel.DepthDown = 3;
            viewModel.DepthUp = 1;
            viewModel.SelectedDefaultLevelCategories = new List<Category> { this.traceCategory };
            viewModel.SelectedRootClassKinds = new List<ClassKind> { ClassKind.RequirementsSpecification, ClassKind.ElementDefinition };
            viewModel.SelectedRootCategories = new List<Category> { this.specCategory };

            // the shared dialog is what names and writes the preset, so it is driven the way the navigation service
            // would drive it
            this.SetupSaveConfigurationDialog("my preset", "the description");

            await viewModel.SaveConfigurationCommand.Execute();

            this.pluginSettingsService.Verify(x => x.Write(this.settings), Times.Once);

            var saved = this.settings.SavedConfigurations.OfType<TraceabilityConfiguration>().Single();
            Assert.That(saved.Name, Is.EqualTo("my preset"));
            Assert.That(saved.Description, Is.EqualTo("the description"));

            Assert.That(viewModel.SavedConfigurations.Count, Is.EqualTo(1));
            Assert.That(viewModel.SelectedConfiguration, Is.Not.Null);

            // change the state away from the preset, then re-apply it
            viewModel.DepthDown = 1;
            viewModel.SelectedDefaultLevelCategories = new List<Category>();

            viewModel.SelectedConfiguration = null;
            viewModel.SelectedConfiguration = viewModel.SavedConfigurations.Single();

            Assert.That(viewModel.DepthDown, Is.EqualTo(3));
            Assert.That(viewModel.DepthUp, Is.EqualTo(1));
            Assert.That(viewModel.SelectedDefaultLevelCategories, Is.EquivalentTo(new[] { this.traceCategory }));
            Assert.That(viewModel.SelectedRootClassKinds, Is.EquivalentTo(new[] { ClassKind.RequirementsSpecification, ClassKind.ElementDefinition }));
            Assert.That(viewModel.SelectedRootCategories, Is.EquivalentTo(new[] { this.specCategory }));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatCancellingTheSaveDialogWritesNothing()
        {
            var viewModel = this.CreateViewModel();

            this.dialogNavigationService
                .Setup(x => x.NavigateModal(It.IsAny<SavedConfigurationDialogViewModel<GrapherPluginSettings>>()))
                .Returns(new SavedConfigurationResult(false));

            await viewModel.SaveConfigurationCommand.Execute();

            Assert.That(this.settings.SavedConfigurations, Is.Empty);
            Assert.That(viewModel.SavedConfigurations, Is.Empty);
            Assert.That(viewModel.SelectedConfiguration, Is.Null);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatDeletingThroughTheManagerClearsTheAppliedPreset()
        {
            var viewModel = this.CreateViewModel();

            this.SetupSaveConfigurationDialog("my preset", "the description");
            await viewModel.SaveConfigurationCommand.Execute();

            viewModel.SelectedConfiguration = viewModel.SavedConfigurations.Single();

            // the manager dialog owns the deletion; it writes back whatever is left
            this.dialogNavigationService
                .Setup(x => x.NavigateModal(It.IsAny<ManageConfigurationsDialogViewModel<GrapherPluginSettings>>()))
                .Returns((IDialogViewModel dialog) =>
                {
                    var manageDialog = (ManageConfigurationsDialogViewModel<GrapherPluginSettings>)dialog;
                    manageDialog.SelectedConfiguration = manageDialog.SavedConfigurations.Single();
                    manageDialog.DeleteSelectedCommand.Execute().GetAwaiter().GetResult();
                    manageDialog.OkCommand.Execute().GetAwaiter().GetResult();

                    return manageDialog.DialogResult;
                });

            await viewModel.ManageConfigurationsCommand.Execute();

            Assert.That(this.settings.SavedConfigurations, Is.Empty);
            Assert.That(viewModel.SavedConfigurations, Is.Empty);
            Assert.That(viewModel.SelectedConfiguration, Is.Null);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatSettingANodeAsRootRestartsTheTraversalFromIt()
        {
            // spec1 and spec3 both point at spec2, so from spec1 alone the second parent stays out of sight
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec3, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.DepthUp = 1;

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2 }));

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);
            await viewModel.SetSelectedNodeAsRootCommand.Execute();

            // the picked node replaces the roots, so the other path leading into it shows up above it
            Assert.That(viewModel.RootThings, Is.EquivalentTo(new Thing[] { this.spec2 }));
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2, this.spec3 }));
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).IsRoot, Is.True);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatAddingANodeToTheRootsKeepsTheExistingRoots()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec3, this.elementDefinition, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(viewModel.Nodes.Select(x => x.Thing), Is.EquivalentTo(new Thing[] { this.spec1, this.spec2 }));

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);
            await viewModel.AddSelectedNodeToRootsCommand.Execute();

            // unlike setting the root, the branch that was already shown stays
            Assert.That(viewModel.RootThings, Is.EquivalentTo(new Thing[] { this.spec1, this.spec2 }));
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).IsRoot, Is.True);
            Assert.That(viewModel.Nodes.Select(x => x.Thing), Does.Contain(this.spec1));

            // adding the same node twice does not duplicate it
            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec2);
            await viewModel.AddSelectedNodeToRootsCommand.Execute();

            Assert.That(viewModel.RootThings.Count, Is.EqualTo(2));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheMaxNodeWarningNamesTheLimits()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);
            this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);

            var viewModel = this.CreateViewModel();

            viewModel.RootThings.Add(this.spec1);
            viewModel.MaxNodes = 2;

            Assert.That(viewModel.IsMaxNodeCountReached, Is.True);

            // the warning states the maximum that was hit and the range it may be raised within
            Assert.That(viewModel.MaxNodeCountMessage, Does.Contain("2"));
            Assert.That(viewModel.MaxNodeCountMessage, Does.Contain(RelationshipTraceabilityViewModel.MinimumMaxNodes.ToString()));
            Assert.That(viewModel.MaxNodeCountMessage, Does.Contain(RelationshipTraceabilityViewModel.MaximumMaxNodes.ToString()));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatARelationshipOfAnotherIterationDoesNotRecomputeTheGraph()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var otherIteration = new Iteration(Guid.NewGuid(), this.cache, this.uri) { IterationSetup = this.iterationsetup };
            this.model.Iteration.Add(otherIteration);

            var foreignRelationship = new BinaryRelationship(Guid.NewGuid(), this.cache, this.uri);
            otherIteration.Relationship.Add(foreignRelationship);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            // a relationship that would extend the graph, but the panel is not told about it yet
            this.AddBinaryRelationship(this.spec2, this.spec3, this.traceCategory);

            this.messageBus.SendObjectChangeEvent(foreignRelationship, EventKind.Added);
            Assert.That(viewModel.Nodes.Count, Is.EqualTo(2));

            this.messageBus.SendObjectChangeEvent(this.iteration.Relationship.Last(), EventKind.Added);
            Assert.That(viewModel.Nodes.Count, Is.EqualTo(3));

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatReassigningTheSameDepthDoesNotRecomputeTheGraph()
        {
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            var recomputes = 0;
            using (viewModel.Nodes.Changed.Subscribe(_ => recomputes++))
            {
                viewModel.DepthDown = viewModel.DepthDown;
                viewModel.DepthUp = viewModel.DepthUp;
                viewModel.MaxNodes = viewModel.MaxNodes;

                Assert.That(recomputes, Is.Zero);

                viewModel.MaxNodes = 42;

                Assert.That(recomputes, Is.Not.Zero);
            }

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatStartingAndCancellingALinkTogglesTheLinkingState()
        {
            this.spec1.Name = "Alpha";
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            Assert.That(viewModel.IsLinking, Is.False);

            // nothing is selected, so a link cannot be started
            Assert.That(await viewModel.StartLinkCommand.CanExecute.FirstAsync(), Is.False);

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec1);
            Assert.That(await viewModel.StartLinkCommand.CanExecute.FirstAsync(), Is.True);

            await viewModel.StartLinkCommand.Execute();

            Assert.That(viewModel.IsLinking, Is.True);
            Assert.That(viewModel.LinkSourceThing, Is.EqualTo(this.spec1));
            Assert.That(viewModel.LinkStatusMessage, Does.Contain(this.spec1.UserFriendlyName));

            // the source node is outlined, the others are not
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec1).IsLinkSource, Is.True);
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).IsLinkSource, Is.False);

            await viewModel.CancelLinkCommand.Execute();

            Assert.That(viewModel.IsLinking, Is.False);
            Assert.That(viewModel.LinkSourceThing, Is.Null);
            Assert.That(viewModel.LinkStatusMessage, Is.Empty);
            Assert.That(viewModel.Nodes.Any(x => x.IsLinkSource), Is.False);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatLinkOptionsAreOnlyOfferedForMatchingRules()
        {
            var edCategory = new Category(Guid.NewGuid(), this.cache, this.uri) { Name = "ed", ShortName = "ed" };
            edCategory.PermissibleClass.Add(ClassKind.ElementDefinition);
            this.srdl.DefinedCategory.Add(edCategory);
            this.elementDefinition.Category.Add(edCategory);

            var rule = new BinaryRelationshipRule(Guid.NewGuid(), this.cache, this.uri)
            {
                Name = "spec-to-ed",
                SourceCategory = this.specCategory,
                TargetCategory = edCategory,
                RelationshipCategory = this.traceCategory
            };

            this.srdl.Rule.Add(rule);

            var viewModel = this.CreateViewModel();

            // spec1 carries the spec category, the element definition the ed category, so the rule applies one way
            var matching = viewModel.GetLinkOptions(this.spec1, this.elementDefinition);
            Assert.That(matching.Select(x => x.Label), Is.EqualTo(new[] { "spec-to-ed" }));
            Assert.That(matching.Single().RelationshipCategory, Is.EqualTo(this.traceCategory));

            // the reverse direction matches no rule, so nothing is offered - a link is only possible where a rule allows
            Assert.That(viewModel.GetLinkOptions(this.elementDefinition, this.spec1), Is.Empty);

            // a self link offers nothing
            Assert.That(viewModel.GetLinkOptions(this.spec1, this.spec1), Is.Empty);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatCreatingALinkWritesABinaryRelationship()
        {
            this.session.Setup(x => x.OpenIterations).Returns(
                new Dictionary<Iteration, Tuple<DomainOfExpertise, Participant>> { { this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, this.participant) } });

            OperationContainer written = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Returns(Task.CompletedTask).Callback<OperationContainer>(o => written = o);

            var viewModel = this.CreateViewModel();

            var option = new LinkCreationOption("trace", this.spec1, this.spec2, this.traceCategory);
            await viewModel.CreateLinkCommand.Execute(option);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
            Assert.That(written, Is.Not.Null);

            var dto = written.Operations
                .Select(x => x.ModifiedThing)
                .OfType<CDP4Common.DTO.BinaryRelationship>()
                .Single();

            Assert.That(dto.Source, Is.EqualTo(this.spec1.Iid));
            Assert.That(dto.Target, Is.EqualTo(this.spec2.Iid));
            Assert.That(dto.Category, Does.Contain(this.traceCategory.Iid));
            Assert.That(dto.Owner, Is.EqualTo(this.domain.Iid));

            // the link is finished once written
            Assert.That(viewModel.LinkSourceThing, Is.Null);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatDeletingARelationshipWritesADeletion()
        {
            var relationship = this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            OperationContainer written = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Returns(Task.CompletedTask).Callback<OperationContainer>(o => written = o);

            this.dialogNavigationService
                .Setup(x => x.NavigateModal(It.IsAny<ConfirmationDialogViewModel>()))
                .Returns(new BaseDialogResult(true));

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            // no relationship is selected, so nothing can be deleted
            Assert.That(await viewModel.DeleteRelationshipCommand.CanExecute.FirstAsync(), Is.False);

            viewModel.SelectedEdge = viewModel.Edges.Single(x => x.Relationship == relationship);
            Assert.That(await viewModel.DeleteRelationshipCommand.CanExecute.FirstAsync(), Is.True);

            await viewModel.DeleteRelationshipCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
            Assert.That(written.Operations.Any(x => x.OperationKind == OperationKind.Delete && x.ModifiedThing.Iid == relationship.Iid), Is.True);

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatCancellingTheDeleteConfirmationWritesNothing()
        {
            var relationship = this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            this.dialogNavigationService
                .Setup(x => x.NavigateModal(It.IsAny<ConfirmationDialogViewModel>()))
                .Returns(new BaseDialogResult(false));

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            viewModel.SelectedEdge = viewModel.Edges.Single(x => x.Relationship == relationship);
            await viewModel.DeleteRelationshipCommand.Execute();

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatBlockContentOptionsDriveTheNodeBoxes()
        {
            this.spec1.Definition.Add(new Definition(Guid.NewGuid(), this.cache, this.uri) { LanguageCode = "en-GB", Content = new string('x', 250) });
            this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            var node = viewModel.Nodes.Single(x => x.Thing == this.spec1);
            Assert.That(node.ShowClassKind, Is.True);
            Assert.That(node.ShowName, Is.True);

            // the definition line is off by default
            Assert.That(node.ShowDefinition, Is.False);

            viewModel.ShowClassKind = false;
            viewModel.ShowDefinition = true;
            viewModel.DefinitionMaxLength = 50;

            node = viewModel.Nodes.Single(x => x.Thing == this.spec1);
            Assert.That(node.ShowClassKind, Is.False);
            Assert.That(node.ShowDefinition, Is.True);
            Assert.That(node.Definition.Length, Is.LessThanOrEqualTo(51));
            Assert.That(node.Definition, Does.EndWith("…"));

            // a node without a definition never shows the definition line, even when it is enabled
            Assert.That(viewModel.Nodes.Single(x => x.Thing == this.spec2).ShowDefinition, Is.False);

            viewModel.Dispose();
        }

        [Test]
        public void VerifyThatTheDetailsFollowTheSelection()
        {
            this.spec1.Name = "Alpha";
            this.spec2.Name = "Beta";
            var relationship = this.AddBinaryRelationship(this.spec1, this.spec2, this.traceCategory);

            var viewModel = this.CreateViewModel();
            viewModel.RootThings.Add(this.spec1);
            viewModel.ComputeGraph();

            // nothing selected, no details
            Assert.That(viewModel.SelectedThingDetails, Is.Empty);

            viewModel.SelectedNode = viewModel.Nodes.Single(x => x.Thing == this.spec1);
            Assert.That(viewModel.SelectedThingDetails, Does.Contain("Alpha"));
            Assert.That(viewModel.SelectedThingDetails, Does.Contain(ClassKind.RequirementsSpecification.ToString()));

            // the internal identifier is not part of the details
            Assert.That(viewModel.SelectedThingDetails, Does.Not.Contain(this.spec1.Iid.ToString()));

            // selecting the relationship shows its endpoints
            viewModel.SelectedNode = null;
            viewModel.SelectedEdge = viewModel.Edges.Single(x => x.Relationship == relationship);
            Assert.That(viewModel.SelectedThingDetails, Does.Contain(ClassKind.BinaryRelationship.ToString()));
            Assert.That(viewModel.SelectedThingDetails, Does.Contain(this.spec1.UserFriendlyName));
            Assert.That(viewModel.SelectedThingDetails, Does.Contain(this.spec2.UserFriendlyName));

            viewModel.Dispose();
        }

        [Test]
        public async Task VerifyThatBlockContentIsSavedAndAppliedWithThePreset()
        {
            var viewModel = this.CreateViewModel();

            viewModel.ShowClassKind = false;
            viewModel.ShowDefinition = true;
            viewModel.DefinitionMaxLength = 42;

            this.SetupSaveConfigurationDialog("my preset", "the description");
            await viewModel.SaveConfigurationCommand.Execute();

            var saved = this.settings.SavedConfigurations.OfType<TraceabilityConfiguration>().Single();
            Assert.That(saved.ShowClassKind, Is.False);
            Assert.That(saved.ShowDefinition, Is.True);
            Assert.That(saved.DefinitionMaxLength, Is.EqualTo(42));

            // move away from the preset, then re-apply it
            viewModel.ShowClassKind = true;
            viewModel.ShowDefinition = false;
            viewModel.DefinitionMaxLength = 100;

            viewModel.SelectedConfiguration = null;
            viewModel.SelectedConfiguration = viewModel.SavedConfigurations.Single();

            Assert.That(viewModel.ShowClassKind, Is.False);
            Assert.That(viewModel.ShowDefinition, Is.True);
            Assert.That(viewModel.DefinitionMaxLength, Is.EqualTo(42));

            viewModel.Dispose();
        }

        /// <summary>
        /// Sets the dialog navigation service up to drive the shared save dialog the way a user would: filling in the
        /// name and description and confirming it
        /// </summary>
        /// <param name="name">The name to save the preset under</param>
        /// <param name="description">The description of the preset</param>
        private void SetupSaveConfigurationDialog(string name, string description)
        {
            this.dialogNavigationService
                .Setup(x => x.NavigateModal(It.IsAny<SavedConfigurationDialogViewModel<GrapherPluginSettings>>()))
                .Returns((IDialogViewModel dialog) =>
                {
                    var saveDialog = (SavedConfigurationDialogViewModel<GrapherPluginSettings>)dialog;
                    saveDialog.Name = name;
                    saveDialog.Description = description;
                    saveDialog.OkCommand.Execute().GetAwaiter().GetResult();

                    return saveDialog.DialogResult;
                });
        }
    }
}
