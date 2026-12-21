// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VandVDescriptionMigration.cs" company="Starion Group S.A.">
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

namespace CDP4Requirements.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using CDP4Common.EngineeringModelData;

    using CDP4Dal;
    using CDP4Dal.Operations;

    /// <summary>
    /// Moves the V&amp;V descriptions written before gh1565 out of their <see cref="SimpleParameterValue"/> and into
    /// the <see cref="CDP4Common.CommonData.DefinedThing.Definition"/> they belong in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a <b>one-off migration</b> for the models that were built with the earlier storage. Editing a V&amp;V
    /// thing migrates it anyway (see <see cref="VandVDescription.Write"/>), so this only exists to spare a project
    /// opening every item by hand, and it reports nothing to do once a model has been through it.
    /// </para>
    /// <para>
    /// It is deliberately self-contained so it can be deleted again. Remove this file, its test fixture,
    /// <c>VandVPanelHelper.EnsureDescriptionIsMigrated</c>, and the three calls that the
    /// <c>one-off gh1565 migration</c> comment marks: the offer in <c>VandVModelMenuItemViewModel.ExecuteSetUpVnV</c>
    /// and the gate in <c>VandVBrowserViewModel.EditVandVItem</c> and <c>VandVActivityBrowserViewModel.EditActivity</c>.
    /// Nothing else in the plugin depends on it.
    /// </para>
    /// </remarks>
    public class VandVDescriptionMigration
    {
        /// <summary>
        /// Returns the V&amp;V things in an <see cref="Iteration"/> whose description is still stored as a
        /// <see cref="SimpleParameterValue"/>.
        /// </summary>
        /// <param name="iteration">The <see cref="Iteration"/> to inspect.</param>
        /// <returns>The things to migrate, empty when the iteration has already been migrated.</returns>
        public static IReadOnlyList<Requirement> QueryOutstanding(Iteration iteration)
        {
            if (iteration == null)
            {
                throw new ArgumentNullException(nameof(iteration));
            }

            return iteration.RequirementsSpecification
                .SelectMany(specification => specification.Requirement)
                .Where(IsOutstanding)
                .ToList();
        }

        /// <summary>
        /// Asserts whether an open <see cref="Iteration"/> can be migrated, which it cannot once it is frozen,
        /// because a write to a frozen iteration is only rejected.
        /// </summary>
        /// <param name="iteration">The <see cref="Iteration"/>.</param>
        /// <returns>true when the iteration is not frozen.</returns>
        public static bool IsMigratable(Iteration iteration)
        {
            return iteration?.IterationSetup?.FrozenOn == null;
        }

        /// <summary>
        /// Asserts whether one V&amp;V thing still stores its description as a <see cref="SimpleParameterValue"/>.
        /// </summary>
        /// <param name="requirement">The V&amp;V item, activity or step.</param>
        /// <returns>true when it has still to be migrated.</returns>
        public static bool IsOutstanding(Requirement requirement)
        {
            return requirement != null
                   && requirement.ParameterValue.Any(parameterValue => VandVDescription.IsDescriptionParameter(parameterValue.ParameterType?.ShortName));
        }

        /// <summary>
        /// Writes the outstanding descriptions of an <see cref="Iteration"/> as a
        /// <see cref="CDP4Common.CommonData.Definition"/>, in one transaction.
        /// </summary>
        /// <remarks>
        /// Only the things the session is permitted to write are included, because one transaction carrying a thing
        /// the participant does not own is rejected whole and would migrate nothing at all.
        /// </remarks>
        /// <param name="session">The <see cref="ISession"/> used to write.</param>
        /// <param name="iteration">The <see cref="Iteration"/> to migrate.</param>
        /// <returns>The number of things migrated; zero when there was nothing to do and nothing was written.</returns>
        public async Task<int> MigrateAsync(ISession session, Iteration iteration)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            // only what this participant may write: one transaction carrying a thing they do not own is rejected
            // whole, which would migrate nothing at all in a multi-domain model
            var outstanding = QueryOutstanding(iteration)
                .Where(thing => session.PermissionService.CanWrite(thing))
                .ToList();

            if (outstanding.Count == 0)
            {
                return 0;
            }

            var transaction = new ThingTransaction(TransactionContextResolver.ResolveContext(iteration), iteration.Clone(false));

            foreach (var thing in outstanding)
            {
                var clone = thing.Clone(true);
                var definition = VandVDescription.Query(thing);

                // the definition wins; a thing carrying more than one legacy value keeps the first and the
                // write drops them all, so nothing is left that no longer reads
                var content = string.IsNullOrWhiteSpace(definition) ? LegacyDescription(thing) : definition;

                VandVDescription.Write(clone, content, transaction);

                transaction.CreateOrUpdate(clone);
            }

            await session.Write(transaction.FinalizeTransaction());

            return outstanding.Count;
        }

        /// <summary>
        /// Returns the description a thing still stores as a <see cref="SimpleParameterValue"/>, the first one
        /// when it carries more than one.
        /// </summary>
        /// <param name="requirement">The V&amp;V item, activity or step.</param>
        /// <returns>The stored description, or null when there is nothing to migrate.</returns>
        private static string LegacyDescription(Requirement requirement)
        {
            return requirement.ParameterValue
                .Where(parameterValue => VandVDescription.IsDescriptionParameter(parameterValue.ParameterType?.ShortName))
                .Select(parameterValue => parameterValue.Value.FirstOrDefault())
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
        }
    }
}
