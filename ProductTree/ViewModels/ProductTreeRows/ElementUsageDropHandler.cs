// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementUsageDropHandler.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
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
    using System.Threading.Tasks;
    using System.Windows;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;

    using CDP4Composition.Mvvm;
    using CDP4Composition.Services;

    using CDP4Dal;

    /// <summary>
    /// Performs the drop of an <see cref="ElementUsage"/> onto a product tree row, shared by the rows that accept one.
    /// </summary>
    internal static class ElementUsageDropHandler
    {
        /// <summary>
        /// Moves or copies <paramref name="elementUsage"/> into <paramref name="targetElementDefinition"/>, as <paramref name="effects"/> says.
        /// </summary>
        /// <param name="elementUsage">The dropped <see cref="ElementUsage"/>.</param>
        /// <param name="targetElementDefinition">The <see cref="ElementDefinition"/> that receives <paramref name="elementUsage"/>.</param>
        /// <param name="effects">The <see cref="DragDropEffects"/> of the drop; anything but a move or a copy does nothing.</param>
        /// <param name="topContainerViewModel">The view-model at the top of the dropped-on row, which decides the excluded <see cref="Option"/>s when it is a <see cref="ProductTreeViewModel"/>.</param>
        /// <param name="thingCreator">The <see cref="IThingCreator"/> that writes the move or copy.</param>
        /// <param name="session">The <see cref="ISession"/> in which the drop is written.</param>
        /// <returns>An awaitable <see cref="Task"/>.</returns>
        internal static async Task Drop(ElementUsage elementUsage, ElementDefinition targetElementDefinition, DragDropEffects effects, IViewModelBase<Thing> topContainerViewModel, IThingCreator thingCreator, ISession session)
        {
            var excludedOptions = (topContainerViewModel as ProductTreeViewModel)?.GetExcludedOptionsForDrop(elementUsage, effects == DragDropEffects.Copy);

            switch (effects)
            {
                case DragDropEffects.Move:
                    await thingCreator.MoveElementUsage(elementUsage, targetElementDefinition, session, excludedOptions);
                    break;
                case DragDropEffects.Copy:
                    var currentDomain = session.QuerySelectedDomainOfExpertise(targetElementDefinition.GetContainerOfType<Iteration>());
                    await thingCreator.CopyElementUsage(elementUsage, targetElementDefinition, currentDomain, session, excludedOptions);
                    break;
            }
        }
    }
}
