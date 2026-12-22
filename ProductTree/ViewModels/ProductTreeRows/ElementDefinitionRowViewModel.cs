// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementDefinitionRowViewModel.cs" company="Starion Group S.A.">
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

namespace CDP4ProductTree.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reactive.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using System.Windows;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4CommonView.ViewModels;

    using CDP4Composition.Builders;
    using CDP4Composition.DragDrop;
    using CDP4Composition.MessageBus;
    using CDP4Composition.Mvvm;
    using CDP4Composition.Services;
    using CDP4Composition.Services.NestedElementTreeService;

    using CDP4Dal;
    using CDP4Dal.Events;

    using CDP4ProductTree.Comparers;

    using CommonServiceLocator;

    using ReactiveUI;

    /// <summary>
    /// The row representation of a <see cref="ElementDefinition"/>
    /// </summary>
    public class ElementDefinitionRowViewModel : CDP4CommonView.ElementDefinitionRowViewModel, IParameterRowContainer, IDropTarget
    {
        /// <summary>
        /// The <see cref="IComparer{T}"/>
        /// </summary>
        private static readonly IComparer<IRowViewModelBase<Thing>> ChildRowComparer = new ElementDefinitionChildRowComparer();

        /// <summary>
        /// A list of <see cref="ParameteRowViewModel"/> representing all <see cref="Parameter"/> contained by this <see cref="ElementDefinition"/>
        /// </summary>
        private Dictionary<Parameter, ParameterRowViewModel> parameterCache;

        /// <summary>
        /// A Dictionary containing the parameter - group containment
        /// </summary>
        private Dictionary<Parameter, ParameterGroup> parameterContainerMap;

        /// <summary>
        /// A list of all rows representing all <see cref="ParameterGroup"/> contained by this <see cref="ElementDefinition"/>
        /// </summary>
        private Dictionary<ParameterGroup, ParameterGroupRowViewModel> parameterGroupCache;

        /// <summary>
        /// A parameter group - parameter group container mapping
        /// </summary>
        private Dictionary<ParameterGroup, ParameterGroup> parameterGroupContainment;

        /// <summary>
        /// The listener cache associated with a <see cref="ElementUsage"/>
        /// </summary>
        private readonly Dictionary<ElementUsage, IDisposable> elementUsageListenerCache = new Dictionary<ElementUsage, IDisposable>();

        /// <summary>
        /// The selected <see cref="Option"/> for the browser this row is contained in
        /// </summary>
        public readonly Option Option;

        /// <summary>
        /// Backing field for <see cref="ModelCode"/>
        /// </summary>
        private string modelCode;

        /// <summary>
        /// The <see cref="INestedElementTreeService"/>
        /// </summary>
        private readonly INestedElementTreeService nestedElementTreeService = ServiceLocator.Current.GetInstance<INestedElementTreeService>();

        /// <summary>
        /// The backing field for <see cref="ThingCreator"/>
        /// </summary>
        private IThingCreator thingCreator;

        /// <summary>
        /// Backing field for <see cref="Category"/>
        /// </summary>
        private IEnumerable<Category> category;

        /// <summary>
        /// Backing field for <see cref="DisplayCategory"/>
        /// </summary>
        private string displayCategory;

        /// <summary>
        /// Initializes a new instance of the <see cref="ElementDefinitionRowViewModel"/> class
        /// </summary>
        /// <param name="elementDefinition">The <see cref="ElementDefinition"/> associated with this row</param>
        /// <param name="option">The selected <see cref="Option"/> for the browser this row is contained in</param>
        /// <param name="session">The session</param>
        /// <param name="containerViewModel">The container <see cref="IViewModelBase{T}"/></param>
        public ElementDefinitionRowViewModel(ElementDefinition elementDefinition, Option option, ISession session, IViewModelBase<Thing> containerViewModel)
            : base(elementDefinition, session, containerViewModel)
        {
            this.parameterCache = new Dictionary<Parameter, ParameterRowViewModel>();
            this.parameterContainerMap = new Dictionary<Parameter, ParameterGroup>();
            this.parameterGroupCache = new Dictionary<ParameterGroup, ParameterGroupRowViewModel>();
            this.parameterGroupContainment = new Dictionary<ParameterGroup, ParameterGroup>();
            this.Option = option;
            this.UpdateModelCode();
            this.UpdateProperties();
            this.UpdateTooltip();
        }

        /// <summary>
        /// Gets the Category
        /// </summary>
        public IEnumerable<Category> Category
        {
            get => this.category;
            private set => this.RaiseAndSetIfChanged(ref this.category, value);
        }

        /// <summary>
        /// Gets or sets the Categories in display format
        /// </summary>
        public string DisplayCategory
        {
            get => this.displayCategory;
            set => this.RaiseAndSetIfChanged(ref this.displayCategory, value);
        }

        /// <summary>
        /// Gets the model-code
        /// </summary>
        public string ModelCode
        {
            get => this.modelCode;
            private set => this.RaiseAndSetIfChanged(ref this.modelCode, value);
        }

        /// <summary>
        /// Calculates the Path
        /// </summary>
        public string GetPath()
        {
            return this.nestedElementTreeService.GetNestedElementPath(this.Thing, this.Option);
        }

        /// <summary>
        /// Initializes the subscriptions
        /// </summary>
        protected override void InitializeSubscriptions()
        {
            base.InitializeSubscriptions();

            Func<ObjectChangedEvent, bool> optionDiscriminator =
                objectChange =>
                    objectChange.EventKind == EventKind.Updated
                    && objectChange.ChangedThing.Cache == this.Session.Assembler.Cache
                    && objectChange.ChangedThing.TopContainer == this.Thing.TopContainer;

            Action<ObjectChangedEvent> optionAction = x => this.UpdateModelCode();

            if (this.AllowMessageBusSubscriptions)
            {
                var optionRemoveListener =
                    this.CDPMessageBus.Listen<ObjectChangedEvent>(typeof(Option))
                        .Where(optionDiscriminator)
                        .ObserveOn(RxApp.MainThreadScheduler)
                        .Subscribe(optionAction);

                this.Disposables.Add(optionRemoveListener);
            }
            else
            {
                var optionObserver = this.CDPMessageBus.Listen<ObjectChangedEvent>(typeof(Option));

                this.Disposables.Add(this.MessageBusHandler.GetHandler<ObjectChangedEvent>().RegisterEventHandler(optionObserver, new ObjectChangedMessageBusEventHandlerSubscription(typeof(Option), optionDiscriminator, optionAction)));
            }

            this.InitializeCategorySubscription();
        }

        /// <summary>
        /// Initializes the <see cref="Category"/> subscription
        /// </summary>
        private void InitializeCategorySubscription()
        {
            Func<ObjectChangedEvent, bool> categoryDiscriminator =
                objectChange =>
                    objectChange.EventKind == EventKind.Updated
                    && objectChange.ChangedThing.Cache == this.Session.Assembler.Cache
                    && this.Category.Contains(objectChange.ChangedThing);

            Action<ObjectChangedEvent> categoryAction = x => this.UpdateCategories();

            if (this.AllowMessageBusSubscriptions)
            {
                var categoryRemoveListener =
                    this.CDPMessageBus.Listen<ObjectChangedEvent>(typeof(Category))
                        .Where(categoryDiscriminator)
                        .ObserveOn(RxApp.MainThreadScheduler)
                        .Subscribe(categoryAction);

                this.Disposables.Add(categoryRemoveListener);
            }
            else
            {
                var categoryObserver = this.CDPMessageBus.Listen<ObjectChangedEvent>(typeof(Category));

                this.Disposables.Add(this.MessageBusHandler.GetHandler<ObjectChangedEvent>().RegisterEventHandler(categoryObserver, new ObjectChangedMessageBusEventHandlerSubscription(typeof(Category), categoryDiscriminator, categoryAction)));
            }
        }

        /// <summary>
        /// Update the model code property of itself and all contained rows recursively
        /// </summary>
        public void UpdateModelCode()
        {
            this.ModelCode = this.Thing.ModelCode();

            foreach (var containedRow in this.ContainedRows)
            {
                var modelCodeRow = containedRow as IHavePath;
                modelCodeRow?.UpdateModelCode();

                if (containedRow is IHaveContainedModelCodes groupRow)
                {
                    groupRow.UpdateModelCode();
                }
            }
        }

        /// <summary>
        /// Gets or sets the <see cref="IThingCreator"/> that is used to create different <see cref="Things"/>.
        /// </summary>
        public IThingCreator ThingCreator
        {
            get => this.thingCreator = this.thingCreator ?? ServiceLocator.Current.GetInstance<IThingCreator>();
            set => this.thingCreator = value;
        }

        /// <summary>
        /// Update the row containment associated to a <see cref="ParameterBase"/>
        /// </summary>
        /// <param name="parameterBase">The <see cref="ParameterBase"/></param>
        public void UpdateParameterBasePosition(ParameterBase parameterBase)
        {
            var parameter = parameterBase as Parameter;

            if (parameter == null)
            {
                throw new InvalidOperationException("An element definition row may not contain parameter override rows.");
            }

            var oldContainer = this.parameterContainerMap[parameter];
            var newContainer = parameterBase.Group;
            var associatedRow = this.parameterCache[parameter];

            if (newContainer != null && oldContainer == null)
            {
                this.ContainedRows.RemoveWithoutDispose(associatedRow);
                this.parameterGroupCache[newContainer].ContainedRows.SortedInsert(associatedRow, ParameterGroupRowViewModel.ChildRowComparer);
                this.parameterContainerMap[parameter] = newContainer;
            }
            else if (newContainer == null && oldContainer != null)
            {
                this.parameterGroupCache[oldContainer].ContainedRows.RemoveWithoutDispose(associatedRow);
                this.ContainedRows.SortedInsert(associatedRow, ChildRowComparer);
                this.parameterContainerMap[parameter] = null;
            }
            else if (newContainer != null && oldContainer != null && newContainer != oldContainer)
            {
                this.parameterGroupCache[oldContainer].ContainedRows.RemoveWithoutDispose(associatedRow);
                this.parameterGroupCache[newContainer].ContainedRows.SortedInsert(associatedRow, ParameterGroupRowViewModel.ChildRowComparer);
                this.parameterContainerMap[parameter] = newContainer;
            }
        }

        /// <summary>
        /// Update the row containment associated to a <see cref="ParameterGroup"/>
        /// </summary>
        /// <param name="parameterGroup">The <see cref="ParameterGroup"/></param>
        public void UpdateParameterGroupPosition(ParameterGroup parameterGroup)
        {
            var oldContainer = this.parameterGroupContainment[parameterGroup];
            var newContainer = parameterGroup.ContainingGroup;
            var associatedRow = this.parameterGroupCache[parameterGroup];

            if (newContainer != null && oldContainer == null)
            {
                this.ContainedRows.RemoveWithoutDispose(associatedRow);
                this.parameterGroupCache[newContainer].ContainedRows.SortedInsert(associatedRow, ParameterGroupRowViewModel.ChildRowComparer);
                this.parameterGroupContainment[parameterGroup] = newContainer;
            }
            else if (newContainer == null && oldContainer != null)
            {
                this.parameterGroupCache[oldContainer].ContainedRows.RemoveWithoutDispose(associatedRow);
                this.ContainedRows.SortedInsert(associatedRow, ChildRowComparer);
                this.parameterGroupContainment[parameterGroup] = null;
            }
            else if (newContainer != null && oldContainer != null && newContainer != oldContainer)
            {
                this.parameterGroupCache[oldContainer].ContainedRows.RemoveWithoutDispose(associatedRow);
                this.parameterGroupCache[newContainer].ContainedRows.SortedInsert(associatedRow, ParameterGroupRowViewModel.ChildRowComparer);
                this.parameterGroupContainment[parameterGroup] = newContainer;
            }
        }

        /// <summary>
        /// Updates the current drag state.
        /// </summary>
        /// <param name="dropInfo">
        ///  Information about the drag operation.
        /// </param>
        /// <remarks>
        /// To allow a drop at the current drag position, the <see cref="DropInfo.Effects"/> property on 
        /// <paramref name="dropInfo"/> should be set to a value other than <see cref="DragDropEffects.None"/>
        /// and <see cref="DropInfo.Payload"/> should be set to a non-null value.
        /// </remarks>
        public void DragOver(IDropInfo dropInfo)
        {
            if (dropInfo.Payload is ElementUsage elementUsage)
            {
                dropInfo.Effects = ElementUsageDropValidator.GetDropEffect(elementUsage, this.Thing, this.PermissionService, dropInfo.KeyStates, this.Option);
                return;
            }

            if (dropInfo.Payload is ElementDefinition elementDefinition)
            {
                this.DragOver(dropInfo, elementDefinition);
                return;
            }

            dropInfo.Effects = DragDropEffects.None;
        }

        /// <summary>
        /// Performs the drop operation
        /// </summary>
        /// <param name="dropInfo">
        /// Information about the drop operation.
        /// </param>
        public async Task Drop(IDropInfo dropInfo)
        {
            if (dropInfo.Payload is ElementUsage elementUsage)
            {
                await this.Drop(dropInfo, elementUsage);
                return;
            }

            if (dropInfo.Payload is ElementDefinition elementDefinition)
            {
                await this.Drop(dropInfo, elementDefinition);
            }
        }

        /// <summary>
        /// Handle the drop of an <see cref="ElementUsage"/> by moving it into this <see cref="ElementDefinition"/>, preserving its name, short-name,
        /// owner and contained <see cref="ParameterOverride"/>s, or by copying it there when <see cref="DragDropEffects.Copy"/> applies.
        /// </summary>
        /// <param name="dropInfo">The <see cref="IDropInfo"/> containing the payload</param>
        /// <param name="elementUsage">The <see cref="ElementUsage"/></param>
        private async Task Drop(IDropInfo dropInfo, ElementUsage elementUsage)
        {
            try
            {
                var excludedOptions = (this.TopContainerViewModel as ProductTreeViewModel)?.GetExcludedOptionsForDrop(elementUsage, dropInfo.Effects == DragDropEffects.Copy);

                switch (dropInfo.Effects)
                {
                    case DragDropEffects.Move:
                        await this.ThingCreator.MoveElementUsage(elementUsage, this.Thing, this.Session, excludedOptions);
                        break;
                    case DragDropEffects.Copy:
                        var currentDomain = this.Session.QuerySelectedDomainOfExpertise(this.Thing.GetContainerOfType<Iteration>());
                        await this.ThingCreator.CopyElementUsage(elementUsage, this.Thing, currentDomain, this.Session, excludedOptions);
                        break;
                }
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                this.ErrorMsg = ex.Message;
            }
        }

        /// <summary>
        /// Update the <see cref="ThingStatus"/> property
        /// </summary>
        protected override void UpdateThingStatus()
        {
            ThingStatus.SetOrUpdateThingStatus(this, this.Thing);
        }

        /// <summary>
        /// Update this <see cref="Tooltip"/>
        /// </summary>
        protected override void UpdateTooltip()
        {
            if (this.Option == null)
            {
                return;
            }

            var sb = new StringBuilder();

            string owner;

            if (this.Thing.Owner != null)
            {
                owner = this.Thing.Owner.ShortName;
            }
            else
            {
                owner = "NA";
                logger.Debug($"Owner if {this.Thing.ClassKind} null");
            }

            sb.AppendLine($"Owner: {owner}");

            var categories = this.Thing.Category.Any() ? string.Join(" ", this.Thing.Category.OrderBy(x => x.ShortName).Select(x => x.ShortName)) : "-";
            sb.AppendLine($"Category: {categories}");

            sb.AppendLine($"Model Code: {this.Path()}");

            var definition = this.Thing.Definition.FirstOrDefault();

            sb.AppendLine(
                definition == null
                    ? "Definition : -"
                    : $"Definition [{definition.LanguageCode}]: {definition.Content}");

            this.Tooltip = sb.ToString();
        }

        /// <summary>
        /// Computes the path of the row-view-model
        /// </summary>
        /// <returns></returns>
        public string Path()
        {
            return $"{this.Option.ShortName}.{this.Thing.ShortName}";
        }

        /// <summary>
        /// The object changed event handler
        /// </summary>
        /// <param name="objectChange">The <see cref="ObjectChangedEvent"/></param>
        protected override void ObjectChangeEventHandler(ObjectChangedEvent objectChange)
        {
            base.ObjectChangeEventHandler(objectChange);
            this.UpdateProperties();
            this.UpdateModelCode();
        }

        /// <summary>
        /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
        /// </summary>
        /// <param name="disposing">
        /// a value indicating whether the class is being disposed of
        /// </param>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            foreach (var parameter in this.parameterCache)
            {
                parameter.Value.Dispose();
            }

            foreach (var group in this.parameterGroupCache)
            {
                group.Value.Dispose();
            }

            foreach (var disposable in this.elementUsageListenerCache.Values)
            {
                disposable.Dispose();
            }

            this.elementUsageListenerCache.Clear();
        }

        /// <summary>
        /// Update the properties
        /// </summary>
        private void UpdateProperties()
        {
            this.UpdateThingStatus();
            this.UpdateCategories();
            this.UpdateOwnerNameAndShortName();
            this.PopulateElementUsages();
            this.PopulateParameterGroups();
            this.PopulateParameter();
        }

        /// <summary>
        /// Updates the view model categories with 
        /// </summary>
        private void UpdateCategories()
        {
            var builder = new CategoryStringBuilder()
                .AddCategories("ED", this.Thing.Category);

            this.DisplayCategory = builder.Build();
            this.Category = builder.GetCategories().Distinct();
        }

        /// <summary>
        /// Updates the <see cref="OwnerName"/> and <see cref="OwnerShortName"/> properties of the current view-model
        /// </summary>
        private void UpdateOwnerNameAndShortName()
        {
            if (this.Owner != null)
            {
                this.OwnerName = this.Owner.Name;
                this.OwnerShortName = this.Owner.ShortName;
            }
        }

        /// <summary>
        /// Populate the <see cref="ElementUsage"/> property
        /// </summary>
        private void PopulateElementUsages()
        {
            var existingUsages = this.ContainedRows.OfType<ElementUsageRowViewModel>().Select(x => x.Thing).ToList();
            var currentUsages = this.Thing.ContainedElement;

            var newUsages = currentUsages.Except(existingUsages);
            var deletedUsaged = existingUsages.Except(currentUsages);

            foreach (var usage in newUsages)
            {
                this.AddElementUsage(usage);
            }

            foreach (var elementUsage in deletedUsaged)
            {
                this.RemoveElementUsage(elementUsage);
            }

            // a usage that is excluded from the option has a listener but no row: left alive, that listener would add a row here once the usage
            // is moved to another definition and included in the option
            foreach (var elementUsage in this.elementUsageListenerCache.Keys.Except(currentUsages).ToList())
            {
                this.elementUsageListenerCache[elementUsage].Dispose();
                this.elementUsageListenerCache.Remove(elementUsage);
            }
        }

        /// <summary>
        /// Populates the Parameter group rows
        /// </summary>
        private void PopulateParameterGroups()
        {
            var definedGroups = this.Thing.ParameterGroup;

            // remove deleted groups
            var oldgroup = this.parameterGroupCache.Keys.Except(definedGroups).ToList();

            foreach (var group in oldgroup)
            {
                if (group.ContainingGroup == null)
                {
                    this.ContainedRows.RemoveWithoutDispose(this.parameterGroupCache[group]);
                }
                else if (this.parameterGroupCache.TryGetValue(group.ContainingGroup, out var containingGroupRow))
                {
                    // the row of a containing group deleted in the same update is already removed
                    containingGroupRow.ContainedRows.RemoveWithoutDispose(this.parameterGroupCache[group]);
                }

                // Replace Groups before Dispose of deleted group
                foreach (var kvp in this.parameterGroupContainment.Where(x => x.Value == group).ToList())
                {
                    this.UpdateParameterGroupPosition(kvp.Key);
                }

                // Replace parameters before Dispose of deleted group
                foreach (var kvp in this.parameterContainerMap.Where(x => x.Value == group).ToList())
                {
                    this.UpdateParameterBasePosition(kvp.Key);
                }

                this.parameterGroupCache[group].Dispose();
                this.parameterGroupCache.Remove(group);
                this.parameterGroupContainment.Remove(group);
            }

            // create new group rows
            var newgroup = definedGroups.Except(this.parameterGroupCache.Keys).ToList();

            foreach (var group in newgroup)
            {
                var row = new ParameterGroupRowViewModel(group, this.Session, this);
                this.parameterGroupCache.Add(group, row);
                this.parameterGroupContainment.Add(group, group.ContainingGroup);
            }

            // add the new group in the right position in the tree
            foreach (var group in newgroup)
            {
                if (group.ContainingGroup == null)
                {
                    this.ContainedRows.SortedInsert(this.parameterGroupCache[group], ChildRowComparer);
                }
                else
                {
                    var container = this.parameterGroupCache[group.ContainingGroup];
                    container.ContainedRows.SortedInsert(this.parameterGroupCache[group], ParameterGroupRowViewModel.ChildRowComparer);
                }
            }
        }

        /// <summary>
        /// Populate the <see cref="Parameter"/>s for this row
        /// </summary>
        private void PopulateParameter()
        {
            var definedParameters = this.Thing.Parameter;

            // remove deleted parameters
            var oldparameters = this.parameterCache.Keys.Except(definedParameters).ToList();

            foreach (var parameter in oldparameters)
            {
                if (parameter.Group == null)
                {
                    this.ContainedRows.RemoveWithoutDispose(this.parameterCache[parameter]);
                }
                else if (this.parameterGroupCache.TryGetValue(parameter.Group, out var groupRow))
                {
                    // the row of a group deleted in the same update is already removed
                    groupRow.ContainedRows.RemoveWithoutDispose(this.parameterCache[parameter]);
                }

                this.parameterCache[parameter].Dispose();
                this.parameterCache.Remove(parameter);
                this.parameterContainerMap.Remove(parameter);
            }

            // create new parameters rows
            var newparameters = definedParameters.Except(this.parameterCache.Keys).ToList();

            foreach (var parameter in newparameters)
            {
                var row = new ParameterRowViewModel(parameter, this.Option, this.Session, this);
                this.parameterCache.Add(parameter, row);
                this.parameterContainerMap.Add(parameter, parameter.Group);
            }

            // add the new parameter in the right position in the tree
            foreach (var parameter in newparameters)
            {
                if (parameter.Group == null)
                {
                    this.ContainedRows.SortedInsert(this.parameterCache[parameter], ChildRowComparer);
                }
                else
                {
                    var container = this.parameterGroupCache[parameter.Group];
                    container.ContainedRows.SortedInsert(this.parameterCache[parameter], ParameterGroupRowViewModel.ChildRowComparer);
                }
            }
        }

        /// <summary>
        /// Add a row representing a <see cref="ElementUsage"/>
        /// </summary>
        /// <param name="elementUsage">The <see cref="ElementUsage"/> to add</param>
        private void AddElementUsage(ElementUsage elementUsage)
        {
            if (!this.elementUsageListenerCache.ContainsKey(elementUsage))
            {
                IDisposable listener;

                Func<ObjectChangedEvent, bool> discriminator =
                    objectChange =>
                        objectChange.EventKind == EventKind.Updated &&
                        objectChange.ChangedThing.RevisionNumber > this.RevisionNumber;

                Action<ObjectChangedEvent> action = x => this.UpdateOptionDependentElementUsage((ElementUsage)x.ChangedThing);

                if (this.AllowMessageBusSubscriptions)
                {
                    listener = this.CDPMessageBus.Listen<ObjectChangedEvent>(elementUsage)
                        .Where(discriminator)
                        .ObserveOn(RxApp.MainThreadScheduler)
                        .Subscribe(action);
                }
                else
                {
                    var elementUsageObserver = this.CDPMessageBus.Listen<ObjectChangedEvent>(typeof(ElementUsage));

                    listener = this.MessageBusHandler.GetHandler<ObjectChangedEvent>()
                        .RegisterEventHandler(elementUsageObserver, new ObjectChangedMessageBusEventHandlerSubscription(elementUsage, discriminator, action));
                }

                this.elementUsageListenerCache.Add(elementUsage, listener);
            }

            // avoid duplicate and filter on Option
            if (this.ContainedRows.Any(x => x.Thing == elementUsage) || elementUsage.ExcludeOption.Contains(this.Option))
            {
                return;
            }

            //checking for cyclic relation between element usages and element definition
            var iteration = this.Thing.Container as Iteration;

            foreach (var element in iteration.Element)
            {
                if (element.Name != null && elementUsage.Name != null)
                {
                    if (element.Name == elementUsage.Name)
                    {
                        if (element.HasUsageOf(this.Thing))
                        {
                            var title = "Error exists in Model";

                            var message = "A cyclic reference problem is encountered with the following items:" +
                                          "\n" +
                                          this.Thing.ClassKind + ": " + this.Thing.Name + "(" + this.Thing.ShortName +
                                          ")" + "\n" + elementUsage.Container.ClassKind + ": " + elementUsage.Name +
                                          "(" + elementUsage.ShortName + ")" + "\n" +
                                          "All cyclic reference problems have to be solved by a person with the appropriate rights.";

                            var dialogOk = new OkDialogViewModel(title, message);
                            var dialogResult = this.dialogNavigationService.NavigateModal(dialogOk);

                            logger.Error(message);

                            if (dialogResult.Result.HasValue)
                            {
                                return;
                            }
                        }
                    }
                }
            }

            var row = new ElementUsageRowViewModel(elementUsage, this.Option, this.Session, this);
            this.ContainedRows.SortedInsert(row, ChildRowComparer);
        }

        /// <summary>
        /// Remove the row associated to a <see cref="ElementUsage"/> that was deleted
        /// </summary>
        /// <param name="elementUsage">The <see cref="ElementUsage"/></param>
        private void RemoveElementUsage(ElementUsage elementUsage)
        {
            var row = this.ContainedRows.SingleOrDefault(x => x.Thing == elementUsage);

            if (row != null)
            {
                this.ContainedRows.RemoveAndDispose(row);
            }
        }

        /// <summary>
        /// Add or remove a row associated to an <see cref="ElementUsage"/> depending on its <see cref="Option"/>
        /// </summary>
        /// <param name="elementUsage">The <see cref="ElementUsage"/> to update</param>
        private void UpdateOptionDependentElementUsage(ElementUsage elementUsage)
        {
            if (elementUsage.ExcludeOption.Contains(this.Option))
            {
                var row = this.ContainedRows.SingleOrDefault(x => x.Thing == elementUsage);

                if (row != null)
                {
                    this.ContainedRows.RemoveAndDispose(row);
                }

                return;
            }

            this.AddElementUsage(elementUsage);
        }

        /// <summary>
        /// Set the <see cref="IDropInfo.Effects"/> when the payload is an <see cref="ElementDefinition"/>
        /// </summary>
        /// <param name="dropinfo">The <see cref="IDropInfo"/></param>
        /// <param name="elementDefinition">The <see cref="ElementDefinition"/> in the payload</param>
        private void DragOver(IDropInfo dropinfo, ElementDefinition elementDefinition)
        {
            if (!this.PermissionService.CanWrite(ClassKind.ElementUsage, this.Thing))
            {
                dropinfo.Effects = DragDropEffects.None;
                return;
            }

            if (elementDefinition.TopContainer == this.Thing.TopContainer)
            {
                // prevent circular model
                dropinfo.Effects = elementDefinition.HasUsageOf(this.Thing)
                    ? DragDropEffects.None
                    : DragDropEffects.Copy;

                return;
            }

            dropinfo.Effects = DragDropEffects.None;
        }

        /// <summary>
        /// Handle the drop of a <see cref="ElementDefinition"/>
        /// </summary>
        /// <param name="dropInfo">The <see cref="IDropInfo"/> containing the payload</param>
        /// <param name="elementDefinition">The <see cref="ElementDefinition"/></param>
        private async Task Drop(IDropInfo dropInfo, ElementDefinition elementDefinition)
        {
            try
            {
                var currentDomain = this.Session.QuerySelectedDomainOfExpertise(this.Thing.GetContainerOfType<Iteration>());

                if (elementDefinition.TopContainer == this.Thing.TopContainer)
                {
                    var excludedOptions = (this.TopContainerViewModel as ProductTreeViewModel)?.GetExcludedOptionsForDrop();
                    await this.ThingCreator.CreateElementUsage(this.Thing, elementDefinition, currentDomain, this.Session, excludedOptions);
                }
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                this.ErrorMsg = ex.Message;
            }
        }
    }
}
