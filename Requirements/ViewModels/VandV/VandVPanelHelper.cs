// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VandVPanelHelper.cs" company="Starion Group S.A.">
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

namespace CDP4Requirements.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Windows;

    using CDP4Requirements.Services;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;

    using CDP4Composition.Mvvm;
    using CDP4Composition.Navigation;

    using CDP4Dal;

    using DevExpress.Xpf.Core;

    /// <summary>
    /// The little pieces the V&amp;V Register and the V&amp;V Activities panels share, so the two cannot drift apart
    /// on them.
    /// </summary>
    public static class VandVPanelHelper
    {
        /// <summary>
        /// The caption of the create action, used on the message boxes it may raise.
        /// </summary>
        private const string CreateCaption = "Create V&V Item";

        /// <summary>
        /// Asserts that the model carries all the V&amp;V reference data a write needs, warning the user when it does
        /// not.
        /// </summary>
        /// <param name="iteration">The <see cref="Iteration"/> the write would happen in.</param>
        /// <param name="caption">The caption of the action being attempted, used on the message box.</param>
        /// <returns>true when the write may proceed.</returns>
        public static bool EnsureReferenceData(Iteration iteration, string caption)
        {
            if (VandVItemCreator.CanCreate(iteration))
            {
                return true;
            }

            DXMessageBox.Show(
                "The V&V reference data is not complete in this model yet. Run 'Set up V&V' on the Requirements ribbon tab first.",
                caption,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return false;
        }

        /// <summary>
        /// Asserts that the V&amp;V thing about to be edited, and the procedure steps saved with it, no longer store
        /// their description as a <see cref="CDP4Common.EngineeringModelData.SimpleParameterValue"/>, warning the
        /// user when they do.
        /// </summary>
        /// <param name="iteration">The <see cref="Iteration"/> the write would happen in.</param>
        /// <param name="thing">The V&amp;V item or activity being edited.</param>
        /// <param name="caption">The caption of the action being attempted, used on the message box.</param>
        /// <returns>true when the edit may proceed.</returns>
        /// <remarks>
        /// Descriptions are read from the <see cref="CDP4Common.CommonData.Definition"/> alone, so saving a thing that
        /// has not been migrated would write back the blank the dialog loaded. Only the things this edit actually
        /// writes are checked, so an unmigrated item owned by another domain does not block the rest of the model.
        /// Delete this method, its two call sites and the one-off <see cref="VandVDescriptionMigration"/> together.
        /// </remarks>
        public static bool EnsureDescriptionIsMigrated(Iteration iteration, Requirement thing, string caption)
        {
            var outstanding = VandVDescriptionMigration.IsOutstanding(thing)
                              || VandVProcedureWriter.QuerySteps(iteration, thing).Any(VandVDescriptionMigration.IsOutstanding);

            if (!outstanding)
            {
                return true;
            }

            DXMessageBox.Show(
                $"'{thing.ShortName}' or one of its procedure steps still stores its description as a parameter value.\n\nRun 'Set up V&V' on the Requirements ribbon tab first to move it to the requirement definition. Editing before that would discard it.",
                caption,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return false;
        }

        /// <summary>
        /// Asserts whether a requirement is one a V&amp;V item can be created for, which the V&amp;V items, the
        /// procedure steps and the shared activities are not: they are requirements only because that is how the
        /// metamodel carries them.
        /// </summary>
        /// <param name="requirement">The requirement.</param>
        /// <returns>true when the requirement is a system requirement to be verified.</returns>
        public static bool IsVerifiableRequirement(Requirement requirement)
        {
            return requirement != null
                   && !requirement.IsDeprecated
                   && requirement.GetContainerOfType<RequirementsSpecification>()?.IsDeprecated != true
                   && !VandVCoverageQuery.IsVnVItem(requirement)
                   && !VandVProcedureWriter.IsStep(requirement)
                   && !VandVActivityQuery.IsActivity(requirement);
        }

        /// <summary>
        /// Opens the V&amp;V item dialog for a requirement and, on OK, writes the item with its coverage, its
        /// procedure and the activity that performs it.
        /// </summary>
        /// <param name="session">The <see cref="ISession"/>.</param>
        /// <param name="iteration">The <see cref="Iteration"/> the item is written in.</param>
        /// <param name="requirement">The requirement the item verifies.</param>
        /// <param name="dialogNavigationService">The <see cref="IDialogNavigationService"/>.</param>
        /// <returns>The created V&amp;V item, or null when the dialog was cancelled or the write failed.</returns>
        /// <remarks>
        /// Shared so that creating an item from the register and from the Requirements browser is one behaviour and
        /// not two that drift (gh1551).
        /// </remarks>
        public static async Task<Requirement> CreateItemAsync(ISession session, Iteration iteration, Requirement requirement, IDialogNavigationService dialogNavigationService)
        {
            if (!EnsureReferenceData(iteration, CreateCaption))
            {
                return null;
            }

            var dialogViewModel = new VandVItemDialogViewModel(requirement, session);
            var result = dialogNavigationService.NavigateModal(dialogViewModel);

            if (result == null || result.Result != true)
            {
                return null;
            }

            Requirement created;

            try
            {
                created = await new VandVItemCreator().CreateAsync(
                    session,
                    requirement,
                    dialogViewModel.ShortName,
                    dialogViewModel.Name,
                    dialogViewModel.Owner,
                    dialogViewModel.BuildAttributes(),
                    dialogViewModel.LinkType);
            }
            catch (Exception ex)
            {
                DXMessageBox.Show("The V&V item could not be created:\n\n" + ex.Message, CreateCaption, MessageBoxButton.OK, MessageBoxImage.Error);

                return null;
            }

            await SaveDetailsAsync(session, iteration, dialogViewModel, created, CreateCaption);

            return created;
        }

        /// <summary>
        /// Writes the coverage and the procedure of an already committed V&amp;V item, reporting a failure as the partial
        /// save it is.
        /// </summary>
        /// <param name="session">The <see cref="ISession"/>.</param>
        /// <param name="iteration">The <see cref="Iteration"/> the item lives in.</param>
        /// <param name="dialogViewModel">The dialog holding the entered coverage and procedure.</param>
        /// <param name="vandVItem">The V&amp;V item, already written to the server.</param>
        /// <param name="caption">The caption of the action being performed, used on the message box.</param>
        /// <returns>A <see cref="Task"/>.</returns>
        public static async Task SaveDetailsAsync(ISession session, Iteration iteration, VandVItemDialogViewModel dialogViewModel, Requirement vandVItem, string caption)
        {
            try
            {
                await SaveCoverageAsync(session, iteration, dialogViewModel, vandVItem);
                await new VandVProcedureWriter().WriteAsync(session, iteration, vandVItem, dialogViewModel.ProcedureSteps.ToList());
                await new VandVActivityWriter().SetPerformedByAsync(session, iteration, vandVItem, dialogViewModel.SelectedActivity);
            }
            catch (Exception ex)
            {
                DXMessageBox.Show(
                    $"The V&V item '{vandVItem.ShortName}' was saved, but its coverage and procedure were not:\n\n{ex.Message}\n\nOpen the item and save it again to complete it.",
                    caption,
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Writes the coverage selected on the dialog's Coverage tab. The dialog's selection is authoritative: an
        /// empty selection on an item that has coverage links deletes them. Only a create with nothing selected is
        /// skipped, so an item created without coverage costs no extra round-trip.
        /// </summary>
        /// <param name="session">The <see cref="ISession"/>.</param>
        /// <param name="iteration">The <see cref="Iteration"/> the item lives in.</param>
        /// <param name="dialogViewModel">The dialog holding the selection.</param>
        /// <param name="vandVItem">The V&amp;V item the coverage belongs to.</param>
        /// <returns>A <see cref="Task"/>.</returns>
        private static async Task SaveCoverageAsync(ISession session, Iteration iteration, VandVItemDialogViewModel dialogViewModel, Requirement vandVItem)
        {
            var hasSelection = dialogViewModel.SelectedParameter != null
                               || dialogViewModel.SelectedElementDefinition != null
                               || dialogViewModel.SelectedOptions.Any()
                               || dialogViewModel.SelectedStates.Any();

            if (!hasSelection && !VandVCoverageWriter.QueryCoverageRelationships(iteration, vandVItem).Any())
            {
                return;
            }

            await new VandVCoverageWriter().SetCoverageAsync(
                session,
                iteration,
                vandVItem,
                dialogViewModel.SelectedParameter,
                dialogViewModel.SelectedElementDefinition,
                dialogViewModel.SelectedOptions.ToList(),
                dialogViewModel.SelectedStates.ToList());
        }

        /// <summary>
        /// Records which rows of a tree are expanded, keyed by the <see cref="Thing.Iid"/> each row stands for, so
        /// the state survives the rows being replaced by a rebuild.
        /// </summary>
        /// <param name="rows">The root rows.</param>
        /// <returns>The expansion state.</returns>
        public static Dictionary<Guid, bool> CaptureExpansion(IEnumerable<IRowViewModelBase<Thing>> rows)
        {
            var expansion = new Dictionary<Guid, bool>();

            foreach (var row in rows)
            {
                Capture(row, expansion);
            }

            return expansion;
        }

        /// <summary>
        /// Puts a recorded expansion state back onto a tree, leaving rows it says nothing about alone.
        /// </summary>
        /// <param name="rows">The root rows.</param>
        /// <param name="expansion">The recorded state.</param>
        public static void RestoreExpansion(IEnumerable<IRowViewModelBase<Thing>> rows, IReadOnlyDictionary<Guid, bool> expansion)
        {
            foreach (var row in rows)
            {
                Restore(row, expansion);
            }
        }

        /// <summary>
        /// Records the expansion of a row and everything below it.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="expansion">The state being built.</param>
        private static void Capture(IRowViewModelBase<Thing> row, IDictionary<Guid, bool> expansion)
        {
            expansion[row.Thing.Iid] = row.IsExpanded;

            foreach (var child in row.ContainedRows)
            {
                if (child is IRowViewModelBase<Thing> childRow)
                {
                    Capture(childRow, expansion);
                }
            }
        }

        /// <summary>
        /// Puts the recorded expansion back onto a row and everything below it.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="expansion">The recorded state.</param>
        private static void Restore(IRowViewModelBase<Thing> row, IReadOnlyDictionary<Guid, bool> expansion)
        {
            if (expansion.TryGetValue(row.Thing.Iid, out var isExpanded))
            {
                row.IsExpanded = isExpanded;
            }

            foreach (var child in row.ContainedRows)
            {
                if (child is IRowViewModelBase<Thing> childRow)
                {
                    Restore(childRow, expansion);
                }
            }
        }
    }
}
