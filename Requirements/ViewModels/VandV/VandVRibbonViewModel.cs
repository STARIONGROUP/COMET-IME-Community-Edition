// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VandVRibbonViewModel.cs" company="Starion Group S.A.">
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
    using System.Linq;

    using CDP4Requirements.Rdl;

    using CDP4Common.EngineeringModelData;

    using CDP4Composition.Mvvm;

    using CDP4Dal;

    using ReactiveUI;

    /// <summary>
    /// The view-model for the V&amp;V ribbon controls. Tracks the open <see cref="EngineeringModel"/>s and offers a
    /// "Set up V&amp;V" action per model, which checks and (after confirmation) seeds the V&amp;V reference data.
    /// </summary>
    public class VandVRibbonViewModel : ReactiveObject
    {
        /// <summary>
        /// The <see cref="VandVRdlService"/> shared by the menu items.
        /// </summary>
        private readonly VandVRdlService rdlService = new VandVRdlService();

        /// <summary>
        /// Backing field for <see cref="HasModels"/>.
        /// </summary>
        private bool hasModels;

        /// <summary>
        /// Initializes a new instance of the <see cref="VandVRibbonViewModel"/> class.
        /// </summary>
        /// <param name="messageBus">The (MEF injected) <see cref="ICDPMessageBus"/>.</param>
        public VandVRibbonViewModel(ICDPMessageBus messageBus)
        {
            this.Browser = new VandVBrowserRibbonViewModel(messageBus);
            this.ActivityBrowser = new VandVActivityBrowserRibbonViewModel(messageBus);
            this.Matrix = new VandVMatrixRibbonViewModel(messageBus);

            this.OpenModels = new ReactiveList<VandVModelMenuItemViewModel>();
            this.OpenModels.CountChanged.Subscribe(count => this.HasModels = count != 0);

            // the register's button already knows which models are open: it follows the iterations, because closing a
            // model never reports the engineering model itself as removed, and it skips unsupported sessions
            this.Browser.OpenModels.ItemsAdded.Subscribe(this.AddMenuItem);
            this.Browser.OpenModels.ItemsRemoved.Subscribe(this.RemoveMenuItem);
        }

        /// <summary>
        /// Gets a value indicating whether there is at least one open <see cref="EngineeringModel"/>.
        /// </summary>
        public bool HasModels
        {
            get => this.hasModels;
            private set => this.RaiseAndSetIfChanged(ref this.hasModels, value);
        }

        /// <summary>
        /// Gets the "Set up V&amp;V" menu items, one per open <see cref="EngineeringModel"/>.
        /// </summary>
        public ReactiveList<VandVModelMenuItemViewModel> OpenModels { get; }

        /// <summary>
        /// Gets the view-model behind the "Open VCD" button. Set-up and Open sit in one ribbon group, and a group has a
        /// single data context, so the group's view-model owns both.
        /// </summary>
        public VandVBrowserRibbonViewModel Browser { get; }

        /// <summary>
        /// Gets the view-model behind the "Open Activities" button. The activities panel plans the work (which
        /// deliverable, which task); the register judges the requirements. They are separate panels because they are
        /// separate jobs, done by different people at different times.
        /// </summary>
        public VandVActivityBrowserRibbonViewModel ActivityBrowser { get; }

        /// <summary>
        /// Gets the view-model behind the "Open Coverage Matrix" button. The VCRM is a full-screen document panel, so,
        /// like the other V&amp;V panels, it is opened from the ribbon rather than from inside the VCD browser.
        /// </summary>
        public VandVMatrixRibbonViewModel Matrix { get; }

        /// <summary>
        /// Adds the menu item of a newly opened <see cref="EngineeringModel"/>.
        /// </summary>
        /// <param name="openModel">The opened model.</param>
        private void AddMenuItem(EngineeringModelMenuGroupViewModel openModel)
        {
            this.OpenModels.Add(new VandVModelMenuItemViewModel(openModel.Thing, openModel.Session, this.rdlService));
        }

        /// <summary>
        /// Removes the menu item of an <see cref="EngineeringModel"/> whose last open <see cref="Iteration"/> was closed.
        /// </summary>
        /// <param name="closedModel">The closed model.</param>
        private void RemoveMenuItem(EngineeringModelMenuGroupViewModel closedModel)
        {
            this.OpenModels.Remove(this.OpenModels.Single(x => x.Model == closedModel.Thing));
        }
    }
}
