// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParameterDialogViewModel.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2024 Starion Group S.A.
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

namespace CDP4EngineeringModel.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Reactive;
    using System.Reactive.Linq;
    using System.Windows;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.Helpers;
    using CDP4Common.SiteDirectoryData;

    using CDP4CommonView;

    using CDP4Composition.Attributes;
    using CDP4Composition.Extensions;
    using CDP4Composition.Mvvm;
    using CDP4Composition.Mvvm.Types;
    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;
    using CDP4Composition.Services;

    using CDP4Dal;
    using CDP4Dal.Operations;

    using CDP4EngineeringModel.ViewModels.Dialogs;

    using CommonServiceLocator;

    using ReactiveUI;

    /// <summary>
    /// The dialog-view model to create, edit or inspect a <see cref="Parameter" />
    /// </summary>
    [ThingDialogViewModelExport(ClassKind.Parameter)]
    public class ParameterDialogViewModel : CDP4CommonView.ParameterDialogViewModel, IThingDialogViewModel
    {
        /// <summary>
        /// The separators accepted between the short name and the value of a CSV line
        /// </summary>
        private static readonly char[] CsvSeparators = [',', ';'];

        /// <summary>
        /// The caption of the messages shown by the computed values import
        /// </summary>
        private const string ImportCaption = "Import computed values";

        /// <summary>
        /// Backing field for <see cref="AvailableValueSets" />
        /// </summary>
        private ReactiveList<ValueSetRowViewModel> availableValueSets;

        /// <summary>
        /// Backing field for <see cref="DisplayedValueSet" />
        /// </summary>
        private ValueSetRowViewModel displayedValueSet;

        /// <summary>
        /// Backing field for <see cref="IsStateDependent" />
        /// </summary>
        private bool isStateDependent;

        /// <summary>
        /// Backing field for <see cref="IsValueSetEditable" />
        /// </summary>
        private bool isValueSetEditable;

        /// <summary>
        /// Backing field for the <see cref="ModelCode" /> property.
        /// </summary>
        private string modelCode;

        /// <summary>
        /// Backing field for <see cref="SelectedGroupSelection" />
        /// </summary>
        private GroupSelectionViewModel selectedGroupSelection;

        /// <summary>
        /// Backing field for <see cref="SelectedValueSet" />
        /// </summary>
        private ParameterRowViewModel selectedValueSet;

        /// <summary>
        /// Backing field for <see cref="selectedValueSetGridViewModel" />
        /// </summary>
        private SampledFunctionParameterTypeValueSetGridViewModel selectedValueSetGridViewModel;

        /// <summary>
        /// Initializes a new instance of the <see cref="ParameterDialogViewModel" /> class.
        /// </summary>
        /// <remarks>
        /// The default constructor is required by MEF
        /// </remarks>
        public ParameterDialogViewModel()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParameterDialogViewModel" /> class
        /// </summary>
        /// <param name="parameter">
        /// The parameter.
        /// </param>
        /// <param name="transaction">
        /// The <see cref="ThingTransaction" /> that contains the log of recorded changes.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession" /> in which the current <see cref="Thing" /> is to be added or updated
        /// </param>
        /// <param name="isRoot">
        /// Assert if this <see cref="DialogViewModelBase{T}" /> is the root of all <see cref="DialogViewModelBase{T}" />
        /// </param>
        /// <param name="dialogKind">
        /// The kind of operation this <see cref="DialogViewModelBase{T}" /> performs
        /// </param>
        /// <param name="thingDialogNavigationService">
        /// The <see cref="IThingDialogNavigationService" /> that is used to navigate to a dialog of a specific
        /// <see cref="Thing" />.
        /// </param>
        /// <param name="container">
        /// The Container <see cref="Thing" /> of the created <see cref="MultiRelationshipRule" />
        /// </param>
        /// <param name="chainOfContainers">
        /// The optional chain of containers that contains the <paramref name="container" /> argument
        /// </param>
        public ParameterDialogViewModel(Parameter parameter, IThingTransaction transaction, ISession session, bool isRoot, ThingDialogKind dialogKind, IThingDialogNavigationService thingDialogNavigationService, Thing container = null, IEnumerable<Thing> chainOfContainers = null)
            : base(parameter, transaction, session, isRoot, dialogKind, thingDialogNavigationService, container, chainOfContainers)
        {
            this.WhenAnyValue(vm => vm.SelectedOwner).Subscribe(_ => this.UpdateOkCanExecute());
            this.WhenAnyValue(vm => vm.SelectedScale).Subscribe(_ => this.UpdateOkCanExecute());

            this.WhenAnyValue(
                vm => vm.IsOptionDependent,
                vm => vm.SelectedStateDependence,
                vm => vm.SelectedOwner)
                .Subscribe(_ => this.UpdateIsValueSetEditable());

            this.WhenAnyValue(vm => vm.SelectedScale).Where(x => x != null).Subscribe(_ => this.CheckValueValidation());
            this.WhenAnyValue(vm => vm.SelectedGroupSelection).Subscribe(x => this.SelectedGroup = x != null ? x.Thing : null);
            this.WhenAnyValue(vm => vm.DisplayedValueSet).Where(x => x != null).Subscribe(_ => this.LoadValueSetGrid());

            this.IsNameVisible = this.Thing.ParameterType is CompoundParameterType || this.Thing.IsOptionDependent || this.Thing.StateDependence != null;
        }

        /// <summary>
        /// Gets a value indicating if the scale shall be made visible
        /// </summary>
        public bool IsScaleVisible
        {
            get { return this.Thing.ParameterType is CompoundParameterType; }
        }

        /// <summary>
        /// Gets a value indicating whether is owner visible.
        /// </summary>
        public bool IsOwnerVisible
        {
            get { return false; }
        }

        /// <summary>
        /// Gets or sets a value indicating whether is name visible.
        /// </summary>
        public bool IsNameVisible { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the value set may be edited
        /// </summary>
        /// <remarks>
        /// The value shall be set to false when the option-dependency or state-dependency value is changed
        /// </remarks>
        public bool IsValueSetEditable
        {
            get { return this.isValueSetEditable; }
            private set { this.RaiseAndSetIfChanged(ref this.isValueSetEditable, value); }
        }

        /// <summary>
        /// Gets or sets the selected <see cref="GroupSelectionViewModel" />
        /// </summary>
        public GroupSelectionViewModel SelectedGroupSelection
        {
            get { return this.selectedGroupSelection; }
            set { this.RaiseAndSetIfChanged(ref this.selectedGroupSelection, value); }
        }

        /// <summary>
        /// Gets or sets the selected <see cref="ParameterValueSetRowViewModel" />
        /// </summary>
        public ParameterRowViewModel SelectedValueSet
        {
            get { return this.selectedValueSet; }
            set { this.RaiseAndSetIfChanged(ref this.selectedValueSet, value); }
        }

        /// <summary>
        /// Gets the available value sets
        /// </summary>
        public ReactiveList<ValueSetRowViewModel> AvailableValueSets
        {
            get { return this.availableValueSets; }
            set { this.RaiseAndSetIfChanged(ref this.availableValueSets, value); }
        }

        /// <summary>
        /// Gets or sets the selected <see cref="ParameterValueSetRowViewModel" />
        /// </summary>
        public ValueSetRowViewModel DisplayedValueSet
        {
            get { return this.displayedValueSet; }
            set { this.RaiseAndSetIfChanged(ref this.displayedValueSet, value); }
        }

        /// <summary>
        /// Gets or sets the list of <see cref="ParameterValueSet" />
        /// </summary>
        public DisposableReactiveList<Dialogs.ParameterRowViewModel> ValueSet { get; protected set; }

        /// <summary>
        /// Gets the possible groups
        /// </summary>
        public ReactiveList<GroupSelectionViewModel> PossibleGroups { get; private set; }

        /// <summary>
        /// Gets the list of value set grid view models
        /// </summary>
        public ReactiveList<SampledFunctionParameterTypeValueSetGridViewModel> ValueSetGridViewModels { get; private set; }

        /// <summary>
        /// Gets the selected value set grid view model
        /// </summary>
        public SampledFunctionParameterTypeValueSetGridViewModel SelectedValueSetGridViewModel
        {
            get { return this.selectedValueSetGridViewModel; }
            set { this.RaiseAndSetIfChanged(ref this.selectedValueSetGridViewModel, value); }
        }

        /// <summary>
        /// Gets or sets the Inspect <see cref="ICommand" /> to inspect a ParameterValueSet
        /// </summary>
        public ReactiveCommand<Unit, Unit> InspectStateDependenceCommand { get; protected set; }

        /// <summary>
        /// Gets or sets a value indicating whether the parameter is state dependent.
        /// </summary>
        public bool IsStateDependent
        {
            get { return this.isStateDependent; }
            set { this.RaiseAndSetIfChanged(ref this.isStateDependent, value); }
        }

        /// <summary>
        /// Gets a value indicating whether the ParameterType property is ReadOnly.
        /// </summary>
        public bool IsParameterTypeReadOnly
        {
            get { return true; }
        }

        /// <summary>
        /// Gets the <see cref="Iteration"/> of the <see cref="Parameter"/>. While its <see cref="ElementDefinition"/> is still
        /// being created that is not yet contained, so the <see cref="Iteration"/> comes from the chain of containing dialogs.
        /// </summary>
        private Iteration Iteration => this.Thing.GetContainerOfType<Iteration>() ?? this.ChainOfContainer.OfType<Iteration>().FirstOrDefault();

        /// <summary>
        /// Gets a value indicating whether the ParameterType is SampledFunctionParameter.
        /// </summary>
        public bool IsSampledFunctionParameter
        {
            get { return this.Thing.ParameterType is SampledFunctionParameterType; }
        }

        /// <summary>
        /// Gets a value indicating whether the ParameterType is an <see cref="ArrayParameterType" />.
        /// </summary>
        public bool IsArrayParameter => this.Thing.ParameterType is ArrayParameterType;

        /// <summary>
        /// Gets the command that imports the computed values of the array components from a CSV file
        /// </summary>
        public ReactiveCommand<Unit, Unit> ImportComputedValuesFromCsvCommand { get; private set; }

        /// <summary>
        /// Gets or sets a value that represents the ModelCode of the current <see cref="ElementDefinition" />
        /// </summary>
        public string ModelCode
        {
            get { return this.modelCode; }
            set { this.RaiseAndSetIfChanged(ref this.modelCode, value); }
        }

        /// <summary>
        /// Selects the correct value set grid viewmodel to be the data context for display
        /// </summary>
        private void LoadValueSetGrid()
        {
            var vm = this.ValueSetGridViewModels.FirstOrDefault(v => v.ValueSet == this.DisplayedValueSet.ValueSet);

            if (vm != null)
            {
                this.SelectedValueSetGridViewModel = vm;
            }
        }

        /// <summary>
        /// Initialize the dialog
        /// </summary>
        protected override void Initialize()
        {
            base.Initialize();
            this.ValueSet = new DisposableReactiveList<Dialogs.ParameterRowViewModel>();
            this.PossibleGroups = new ReactiveList<GroupSelectionViewModel>();

            this.AvailableValueSets = new ReactiveList<ValueSetRowViewModel>();

            this.ValueSetGridViewModels = new ReactiveList<SampledFunctionParameterTypeValueSetGridViewModel>();
        }

        /// <summary>
        /// Initializes the <see cref="ICommand" />s of this dialog
        /// </summary>
        protected override void InitializeCommands()
        {
            base.InitializeCommands();

            var canExecuteInspectStateDependenceCommand = this.WhenAny(vm => vm.SelectedStateDependence, s => s.Value != null);
            this.InspectStateDependenceCommand = ReactiveCommandCreator.Create(() => this.ExecuteInspectCommand(this.SelectedStateDependence), canExecuteInspectStateDependenceCommand);

            // one value set only: an option or state dependent parameter has a component row per option/state with the same short name,
            // and a new parameter has no value set to save the values to yet
            var canImportComputedValues = this.WhenAnyValue(
                vm => vm.IsValueSetEditable,
                editable => editable && !this.IsReadOnly && this.IsArrayParameter && this.Thing.ValueSet.Count == 1 && !this.Thing.IsOptionDependent && this.Thing.StateDependence == null);
            this.ImportComputedValuesFromCsvCommand = ReactiveCommandCreator.Create(this.ExecuteImportComputedValuesFromCsvCommand, canImportComputedValues);
        }

        /// <summary>
        /// Update the properties
        /// </summary>
        protected override void UpdateProperties()
        {
            base.UpdateProperties();

            this.ModelCode = this.Thing.ModelCode();
            this.IsOptionDependent = this.Thing.IsOptionDependent;
            this.IsStateDependent = this.Thing.StateDependence != null;
            this.SelectedParameterType = this.Thing.ParameterType;
            this.PopulatePossibleParameterType();
            this.SelectedScale = this.Thing.Scale;
            this.PopulatePossibleScale();
            this.SelectedStateDependence = this.Thing.StateDependence;
            this.PopulatePossibleStateDependence();
            this.PopulatePossibleGroup();
            this.PopulateValueSet();
        }

        /// <summary>
        /// Updates the <see cref="OkCanExecute" /> property using validation rules
        /// </summary>
        protected override void UpdateOkCanExecute()
        {
            base.UpdateOkCanExecute();

            this.OkCanExecute = this.OkCanExecute && this.SelectedOwner != null && this.IsSelectedScaleValid();
        }

        /// <summary>
        /// Updates the value of <see cref="IsValueSetEditable"/>. A parameter staged in a dialog has no value sets to edit
        /// until the data-source creates them on write.
        /// </summary>
        private void UpdateIsValueSetEditable()
        {
            this.IsValueSetEditable = this.Thing.ValueSet.Count > 0
                                      && this.IsOptionDependent == this.Thing.IsOptionDependent
                                      && this.SelectedStateDependence == this.Thing.StateDependence
                                      && this.SelectedOwner == this.Thing.Owner;
        }

        /// <summary>
        /// verifies whether the selected scale is valid
        /// </summary>
        /// <returns>
        /// true of valid, false if not
        /// </returns>
        /// <remarks>
        /// When the SelectedParameterType is a QuantityKind then the SelectedScale may not be null.
        /// If the SelectedParameterType is not a QuantityKind, then the SelectedScale must be null.
        /// </remarks>
        private bool IsSelectedScaleValid()
        {
            var quantityKind = this.SelectedParameterType as QuantityKind;

            if (quantityKind != null && this.SelectedScale == null)
            {
                return false;
            }

            if (quantityKind == null && this.SelectedScale != null)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Populates the <see cref="PossibleRequestedBy" /> property
        /// </summary>
        protected override void PopulatePossibleRequestedBy()
        {
            base.PopulatePossibleRequestedBy();

            var model = this.Iteration?.Container as EngineeringModel;

            if (model == null)
            {
                return;
            }

            this.PossibleRequestedBy.AddRange(model.EngineeringModelSetup.ActiveDomain.Except(new[] { this.SelectedOwner }));
        }

        /// <summary>
        /// Populates the <see cref="PossibleParameterType" /> property
        /// </summary>
        protected override void PopulatePossibleParameterType()
        {
            base.PopulatePossibleParameterType();
            var model = this.Iteration?.Container as EngineeringModel;

            if (model == null)
            {
                return;
            }

            var modelRdl = model.EngineeringModelSetup.RequiredRdl.Single();
            var parametertypes = modelRdl.ParameterType.ToList();

            if (modelRdl.RequiredRdl != null)
            {
                parametertypes.AddRange(modelRdl.RequiredRdl.ParameterType.Except(parametertypes));
            }

            this.PossibleParameterType.AddRange(parametertypes.OrderBy(p => p.ShortName));

            if (this.SelectedParameterType == null)
            {
                this.SelectedParameterType = this.PossibleParameterType.FirstOrDefault();
            }
        }

        /// <summary>
        /// Populates the <see cref="PossibleScale" /> property
        /// </summary>
        protected override void PopulatePossibleScale()
        {
            base.PopulatePossibleScale();
            var quantityKind = this.SelectedParameterType as QuantityKind;

            if (quantityKind == null)
            {
                return;
            }

            var model = this.Iteration?.Container as EngineeringModel;

            if (model == null)
            {
                return;
            }

            this.PossibleScale.AddRange(quantityKind.AllPossibleScale.OrderBy(p => p.ShortName));
        }

        /// <summary>
        /// Populates the <see cref="PossibleStateDependence" /> property
        /// </summary>
        protected override void PopulatePossibleStateDependence()
        {
            base.PopulatePossibleStateDependence();
            var iteration = this.Iteration;

            if (iteration == null)
            {
                return;
            }

            this.PossibleStateDependence.AddRange(iteration.ActualFiniteStateList);
        }

        /// <summary>
        /// Populates the <see cref="PossibleGroup" /> property
        /// </summary>
        protected override void PopulatePossibleGroup()
        {
            this.PossibleGroups.Clear();

            var elementDefinition = this.Thing.Container as ElementDefinition;

            if (elementDefinition == null)
            {
                return;
            }

            this.PossibleGroups.AddRange(elementDefinition.ParameterGroup.Select(x => new GroupSelectionViewModel(x)));
            this.SelectedGroupSelection = this.PossibleGroups.SingleOrDefault(x => x.Thing == this.Thing.Group);
        }

        /// <summary>
        /// Populates the <see cref="PossibleOwner" /> property
        /// </summary>
        protected override void PopulatePossibleOwner()
        {
            base.PopulatePossibleOwner();
            var iteration = this.Iteration;

            if (iteration == null)
            {
                return;
            }

            this.PossibleOwner.AddRange(this.Session.QueryAllowedOwners(iteration, this.Thing.Owner));
            this.CurrentDomainOfExpertise = this.Session.QuerySelectedDomainOfExpertise(iteration);

            if (this.SelectedOwner == null && this.dialogKind == ThingDialogKind.Create)
            {
                this.SelectedOwner = this.CurrentDomainOfExpertise ?? this.PossibleOwner.FirstOrDefault();
            }
        }

        /// <summary>
        /// Update the transaction with the Thing represented by this Dialog
        /// </summary>
        protected override void UpdateTransaction()
        {
            base.UpdateTransaction();

            this.Thing.Group = this.SelectedGroup;
            this.Thing.StateDependence = this.SelectedStateDependence;
            this.Thing.Scale = this.SelectedScale;
            this.Thing.ParameterType = this.SelectedParameterType;
            this.Thing.IsOptionDependent = this.IsOptionDependent;

            if (!this.IsValueSetEditable)
            {
                // no operation shall be done on the value sets
                return;
            }

            for (var i = 0; i < this.Thing.ValueSet.Count; i++)
            {
                this.Thing.ValueSet[i] = this.Thing.ValueSet[i].Clone(false);
            }

            if (this.Thing.ParameterType is SampledFunctionParameterType)
            {
                foreach (var parameterValueSet in this.Thing.ValueSet.ToList())
                {
                    var gridVm = this.ValueSetGridViewModels.SingleOrDefault(vm => ((Thing)vm.ValueSet).Iid.Equals(parameterValueSet.Iid));

                    gridVm?.UpdateSampledFunctionParameterValueSet(parameterValueSet);
                    this.transaction.CreateOrUpdate(parameterValueSet);
                }
            }
            else
            {
                this.ValueSet.First().UpdateParameterValueSet(this.Thing);

                foreach (var parameterValueSet in this.Thing.ValueSet)
                {
                    this.transaction.CreateOrUpdate(parameterValueSet);
                }
            }
        }

        /// <summary>
        /// Populates the <see cref="ValueSet" /> property with the content of the actual thing and the content of the transaction
        /// </summary>
        private void PopulateValueSet()
        {
            this.ValueSet.ClearAndDispose();
            this.AvailableValueSets.Clear();

            if (this.IsSampledFunctionParameter)
            {
                this.ValueSetGridViewModels.Clear();

                foreach (var parameterValueSet in this.Thing.ValueSet)
                {
                    var newGridVm = new SampledFunctionParameterTypeValueSetGridViewModel(parameterValueSet, (SampledFunctionParameterType)this.Thing.ParameterType, !this.IsReadOnly);
                    newGridVm.PopulateSampledFunctionParameterTypeValueGrid();

                    this.ValueSetGridViewModels.Add(newGridVm);
                    this.AvailableValueSets.Add(new ValueSetRowViewModel(parameterValueSet));
                }

                this.DisplayedValueSet = this.AvailableValueSets.FirstOrDefault();

                return;
            }

            var row = new Dialogs.ParameterRowViewModel(this.Thing, this.Session, this, this.IsReadOnly);

            this.ValueSet.Add(row);
        }

        /// <summary>
        /// Check the validation status of the value rows
        /// </summary>
        private void CheckValueValidation()
        {
            foreach (var parameterRowViewModel in this.ValueSet)
            {
                parameterRowViewModel.CheckValues(this.SelectedScale);
            }
        }

        /// <summary>
        /// Sets the computed value of every array component row whose short name matches a CSV line
        /// </summary>
        /// <param name="lines">The CSV lines, formatted as <c>short name,value</c> or <c>short name;value</c>.</param>
        /// <param name="problems">Receives a message for each non-empty line that is not imported, such as a header.</param>
        /// <returns>The number of imported values.</returns>
        internal int ImportComputedValues(IEnumerable<string> lines, ICollection<string> problems)
        {
            var rows = this.GetComponentRows().ToLookup(row => row.Name);
            var imported = 0;

            foreach (var line in lines)
            {
                // the first separator of a line is its separator, so the value may contain the other one (e.g. "0,5" in a ';' separated file)
                var cells = line.Split(line.FirstOrDefault(CsvSeparators.Contains)).Select(cell => cell.Trim().Trim('"')).ToList();

                if (cells.Count < 2 || !rows.Contains(cells[0]))
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        problems.Add($"\"{line}\" does not match a component.");
                    }

                    continue;
                }

                foreach (var row in rows[cells[0]])
                {
                    var value = NormalizeNumber(cells[1], row.ParameterType);
                    var validationMessage = string.IsNullOrWhiteSpace(value) ? "The value is empty." : ParameterValueValidator.Validate(value, row.ParameterType, row.Scale);

                    if (!string.IsNullOrWhiteSpace(validationMessage))
                    {
                        problems.Add($"{cells[0]}: {validationMessage}");
                        continue;
                    }

                    row.Computed = value;
                    imported++;
                }
            }

            return imported;
        }

        /// <summary>
        /// Gets the array component rows of the value set
        /// </summary>
        /// <returns>The <see cref="Dialogs.ParameterComponentValueRowViewModel"/>s.</returns>
        private IEnumerable<Dialogs.ParameterComponentValueRowViewModel> GetComponentRows()
        {
            return this.ValueSet.SelectMany(row => row.ContainedRows).OfType<Dialogs.ParameterComponentValueRowViewModel>();
        }

        /// <summary>
        /// Converts a number written in the current culture (e.g. "0,5") to the invariant culture used by value sets
        /// </summary>
        /// <param name="value">The value read from the file.</param>
        /// <param name="parameterType">The <see cref="ParameterType"/> of the value.</param>
        /// <returns>The invariant number, or <paramref name="value"/> when it is not a quantity or already invariant.</returns>
        private static string NormalizeNumber(string value, ParameterType parameterType)
        {
            return parameterType is QuantityKind
                   && !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _)
                   && double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var number)
                ? number.ToString(CultureInfo.InvariantCulture)
                : value;
        }

        /// <summary>
        /// Asks the user for a CSV file, imports its values as computed values and offers to switch to the computed values
        /// </summary>
        private void ExecuteImportComputedValuesFromCsvCommand()
        {
            var filePath = ServiceLocator.Current.GetInstance<IOpenSaveFileDialogService>()
                .GetOpenFileDialog(true, true, false, "CSV files (*.csv)|*.csv", ".csv", string.Empty, 1)?.FirstOrDefault();

            if (filePath == null)
            {
                return;
            }

            var messageBoxService = ServiceLocator.Current.GetInstance<IMessageBoxService>();
            string[] lines;

            try
            {
                lines = System.IO.File.ReadAllLines(filePath);
            }
            catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
            {
                messageBoxService.Show(exception.Message, ImportCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var problems = new List<string>();
            var imported = this.ImportComputedValues(lines, problems);
            var message = $"{imported} computed value(s) imported.";

            if (problems.Count > 0)
            {
                message += $"{Environment.NewLine}{Environment.NewLine}Not imported:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}";
            }

            if (imported == 0)
            {
                messageBoxService.Show(message, ImportCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            message += $"{Environment.NewLine}{Environment.NewLine}Set the switch to COMPUTED?";

            if (messageBoxService.Show(message, ImportCaption, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                // the component rows share their switch: setting one sets all
                this.GetComponentRows().First().Switch = ParameterSwitchKind.COMPUTED;
            }
        }
    }
}
