// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VandVDescription.cs" company="Starion Group S.A.">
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
    using System.Linq;

    using CDP4Requirements.Rdl;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;

    using CDP4Composition.Utilities;

    using CDP4Dal.Operations;

    /// <summary>
    /// The descriptive prose of the V&amp;V things that the metamodel carries as a <see cref="Requirement"/>: where it
    /// is stored, and how it is read and written.
    /// </summary>
    /// <remarks>
    /// A V&amp;V item, activity and procedure step are all <see cref="Requirement"/>s, so their prose belongs in the
    /// <see cref="DefinedThing.Definition"/> the metamodel already gives them rather than in a
    /// <see cref="SimpleParameterValue"/> of their own. Keeping it there is what makes a V&amp;V thing editable in the
    /// stock Requirement dialog (which refuses to save a requirement without text) and visible in the Requirements
    /// browser, the traceability viewer and the diagrams, none of which know anything about V&amp;V parameter types.
    /// The <see cref="Definition"/> is the only place a description is read from: a model written before that move
    /// has to be migrated by <see cref="VandVDescriptionMigration"/>, which the V&amp;V panels require before they
    /// write anything (gh1565).
    /// </remarks>
    public static class VandVDescription
    {
        /// <summary>
        /// Asserts whether a V&amp;V parameter type carries the thing's prose and is therefore stored as a
        /// <see cref="Definition"/> rather than as a <see cref="SimpleParameterValue"/>.
        /// </summary>
        /// <param name="parameterTypeShortName">The parameter type short-name.</param>
        /// <returns>true when the value belongs in the <see cref="DefinedThing.Definition"/>.</returns>
        public static bool IsDescriptionParameter(string parameterTypeShortName)
        {
            return parameterTypeShortName == VandVParameter.Description
                   || parameterTypeShortName == VandVParameter.StepAction;
        }

        /// <summary>
        /// Reads the prose of a V&amp;V thing.
        /// </summary>
        /// <param name="thing">The V&amp;V item, activity or step.</param>
        /// <returns>The content of its first <see cref="Definition"/>, or null when it has none.</returns>
        public static string Query(DefinedThing thing)
        {
            return thing?.Definition.FirstOrDefault()?.Content;
        }

        /// <summary>
        /// Writes the prose onto a V&amp;V thing, creating, updating or removing its <see cref="Definition"/> as
        /// needed. Works both on a thing that is itself being created in the same transaction and on a deep clone of
        /// an existing one.
        /// </summary>
        /// <param name="thing">The V&amp;V item, activity or step, or a clone of it.</param>
        /// <param name="parameterTypeShortName">The short-name of the descriptive attribute being written.</param>
        /// <param name="content">The prose, empty to remove it.</param>
        /// <param name="transaction">The <see cref="ThingTransaction"/> the write is registered on.</param>
        /// <remarks>
        /// A value written before the move to <see cref="DefinedThing.Definition"/> is dropped here, so that editing a
        /// thing migrates it and the two storages can never contradict one another.
        /// </remarks>
        public static void Write(Requirement thing, string parameterTypeShortName, string content, IThingTransaction transaction)
        {
            RemoveLegacyParameterValue(thing, parameterTypeShortName, transaction);

            var existing = thing.Definition.FirstOrDefault();

            if (string.IsNullOrWhiteSpace(content))
            {
                if (existing != null)
                {
                    thing.Definition.Remove(existing);
                    transaction.Delete(existing.Clone(false), thing);
                }

                return;
            }

            if (existing == null)
            {
                var definition = new Definition(Guid.NewGuid(), null, null)
                {
                    LanguageCode = CultureInfoUtility.DefaultCultureName,
                    Content = content
                };

                thing.Definition.Add(definition);
                transaction.Create(definition);

                return;
            }

            if (existing.Content != content)
            {
                existing.Content = content;
                transaction.CreateOrUpdate(existing);
            }
        }

        /// <summary>
        /// Removes the <see cref="SimpleParameterValue"/> a descriptive attribute was stored in before it moved to the
        /// <see cref="DefinedThing.Definition"/>.
        /// </summary>
        /// <param name="thing">The V&amp;V item, activity or step, or a clone of it.</param>
        /// <param name="parameterTypeShortName">The short-name of the descriptive attribute being written.</param>
        /// <param name="transaction">The <see cref="ThingTransaction"/> the delete is registered on.</param>
        private static void RemoveLegacyParameterValue(Requirement thing, string parameterTypeShortName, IThingTransaction transaction)
        {
            var legacy = thing.ParameterValue.FirstOrDefault(x => x.ParameterType != null && x.ParameterType.ShortName == parameterTypeShortName);

            if (legacy == null)
            {
                return;
            }

            thing.ParameterValue.Remove(legacy);
            transaction.Delete(legacy.Clone(false), thing);
        }
    }
}
