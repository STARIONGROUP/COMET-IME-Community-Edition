// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DuplicateElementDefinitionCreator.cs" company="Starion Group S.A.">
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

namespace CDP4EngineeringModel.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4Dal;
    using CDP4Dal.Operations;

    /// <summary>
    /// The class responsible for duplicating an <see cref="ElementDefinition"/>
    /// </summary>
    internal class DuplicateElementDefinitionCreator
    {
        /// <summary>
        /// The string added to the element definition name
        /// </summary>
        private const string DuplicateNameAffix = " - Duplicate";

        /// <summary>
        /// The string added to the element definition short name. It carries no whitespace or dash, because an
        /// <see cref="ElementBase"/> short name must match ^[a-zA-Z][a-zA-Z0-9_]*$
        /// </summary>
        private const string DuplicateShortNameAffix = "_Duplicate";

        /// <summary>
        /// The <see cref="ISession"/> in which the duplication is performed
        /// </summary>
        private readonly ISession session;

        /// <summary>
        /// The original-clone <see cref="ParameterGroup"/> map
        /// </summary>
        private readonly Dictionary<ParameterGroup, ParameterGroup> groupMap = new Dictionary<ParameterGroup, ParameterGroup>();

        /// <summary>
        /// The original-clone <see cref="ParameterValueSetBase"/> map
        /// </summary>
        private readonly Dictionary<ParameterValueSetBase, ParameterValueSetBase> valueSetMap = new Dictionary<ParameterValueSetBase, ParameterValueSetBase>();

        /// <summary>
        /// Initializes a new instance of the <see cref="DuplicateElementDefinitionCreator"/> class
        /// </summary>
        /// <param name="session">The associated <see cref="ISession"/></param>
        public DuplicateElementDefinitionCreator(ISession session)
        {
            this.session = session;
        }

        /// <summary>
        /// Perform the duplicate operation of an <see cref="ElementDefinition"/>
        /// </summary>
        /// <param name="elementDefinition">The <see cref="ElementDefinition"/> to duplicate</param>
        /// <param name="areUsagesDuplicated">A value indicating whether the contained <see cref="ElementUsage"/>s are duplicated as well</param>
        /// <returns>An awaitable <see cref="Task"/></returns>
        public async Task Duplicate(ElementDefinition elementDefinition, bool areUsagesDuplicated)
        {
            var iterationClone = (Iteration)elementDefinition.Container.Clone(false);
            var transactionContext = TransactionContextResolver.ResolveContext(iterationClone);
            var transaction = new ThingTransaction(transactionContext, iterationClone);

            var clone = elementDefinition.Clone(true);

            if (!areUsagesDuplicated)
            {
                clone.ContainedElement.Clear();
            }

            this.ResolveReferences(elementDefinition, clone);
            this.ClaimOwnershipOfNotWritableThings(elementDefinition, clone);

            var duplicateNumber = ComputeDuplicateNumber((Iteration)elementDefinition.Container, elementDefinition.ShortName);

            clone.Iid = Guid.NewGuid();
            clone.Name += $"{DuplicateNameAffix} {duplicateNumber}";
            clone.ShortName += $"{DuplicateShortNameAffix}{duplicateNumber}";

            iterationClone.Element.Add(clone);

            transaction.CopyDeep(clone);
            await this.session.Write(transaction.FinalizeTransaction());
        }

        /// <summary>
        /// Asserts whether the <see cref="IOwnedThing.Owner"/> of the <paramref name="ownedThing"/> may be assigned
        /// </summary>
        /// <param name="ownedThing">The <see cref="IOwnedThing"/> to assert</param>
        /// <returns>
        /// False for a value set, whose owner is derived from the <see cref="ParameterOrOverrideBase"/> or
        /// <see cref="ParameterSubscription"/> that contains it and therefore follows along by itself
        /// </returns>
        private static bool HasAssignableOwner(IOwnedThing ownedThing)
        {
            return !(ownedThing is ParameterValueSetBase || ownedThing is ParameterSubscriptionValueSet);
        }

        /// <summary>
        /// Computes the lowest number that makes the short name of the duplicate unique within the <paramref name="iteration"/>
        /// </summary>
        /// <param name="iteration">The <see cref="Iteration"/> that contains the duplicate</param>
        /// <param name="shortName">The short name of the <see cref="ElementDefinition"/> that is duplicated</param>
        /// <returns>The number that is appended to the short name and the name of the duplicate</returns>
        private static int ComputeDuplicateNumber(Iteration iteration, string shortName)
        {
            var duplicateNumber = 1;

            while (iteration.Element.Any(element => element.ShortName == $"{shortName}{DuplicateShortNameAffix}{duplicateNumber}"))
            {
                duplicateNumber++;
            }

            return duplicateNumber;
        }

        /// <summary>
        /// Makes the currently selected <see cref="DomainOfExpertise"/> the owner of every duplicated <see cref="IOwnedThing"/>
        /// that the active user has no write permission on, so that the duplication is not rejected by the data-source.
        /// A <see cref="ParameterSubscription"/> that the active user has no write permission on is removed from the duplicate instead.
        /// </summary>
        /// <param name="original">The original <see cref="ElementDefinition"/></param>
        /// <param name="deepClone">The clone, which still carries the <see cref="Thing.Iid"/>s of the original</param>
        private void ClaimOwnershipOfNotWritableThings(ElementDefinition original, ElementDefinition deepClone)
        {
            var selectedDomain = this.session.QuerySelectedDomainOfExpertise((Iteration)original.Container);

            if (selectedDomain == null)
            {
                return;
            }

            var notWritableIids = new HashSet<Guid>(original.QueryContainedThingsDeep()
                .OfType<IOwnedThing>()
                .Where(HasAssignableOwner)
                .Where(ownedThing => !this.session.PermissionService.CanWrite((Thing)ownedThing))
                .Select(ownedThing => ((Thing)ownedThing).Iid));

            foreach (var ownedThing in deepClone.QueryContainedThingsDeep().OfType<IOwnedThing>().Where(HasAssignableOwner).Where(ownedThing => notWritableIids.Contains(((Thing)ownedThing).Iid)))
            {
                ownedThing.Owner = selectedDomain;
            }

            // the selected domain never made the claimed subscriptions, and an owner may not subscribe to its own Parameter or ParameterOverride
            foreach (var parameterOrOverride in deepClone.QueryContainedThingsDeep().OfType<ParameterOrOverrideBase>())
            {
                foreach (var parameterSubscription in parameterOrOverride.ParameterSubscription.Where(subscription => notWritableIids.Contains(subscription.Iid) || subscription.Owner == parameterOrOverride.Owner).ToList())
                {
                    parameterOrOverride.ParameterSubscription.Remove(parameterSubscription);
                }
            }
        }

        /// <summary>
        /// Resolve the references of the duplicate
        /// </summary>
        /// <param name="original">The original <see cref="ElementDefinition"/></param>
        /// <param name="deepClone">The clone</param>
        private void ResolveReferences(ElementDefinition original, ElementDefinition deepClone)
        {
            // Order of the item in a list is should be kept when cloning
            // register mapping between original and duplicate
            for (var i = 0; i < original.ParameterGroup.Count; i++)
            {
                this.groupMap.Add(original.ParameterGroup[i], deepClone.ParameterGroup[i]);
            }

            for (var i = 0; i < deepClone.Parameter.Count; i++)
            {
                var originalParameter = original.Parameter[i];
                var cloneParameter = deepClone.Parameter[i];
                for (var j = 0; j < originalParameter.ValueSet.Count; j++)
                {
                    this.valueSetMap.Add(originalParameter.ValueSet[j], cloneParameter.ValueSet[j]);
                }
            }

            for (var i = 0; i < deepClone.ContainedElement.Count; i++)
            {
                var originalUsage = original.ContainedElement[i];
                var cloneUsage = deepClone.ContainedElement[i];
                for (var j = 0; j < originalUsage.ParameterOverride.Count; j++)
                {
                    var originalOverride = originalUsage.ParameterOverride[j];
                    var cloneOverride = cloneUsage.ParameterOverride[j];
                    for (var k = 0; k < originalOverride.ValueSet.Count; k++)
                    {
                        this.valueSetMap.Add(originalOverride.ValueSet[k], cloneOverride.ValueSet[k]);
                    }
                }
            }

            // Resolve references
            foreach (var group in this.groupMap.Values)
            {
                if (group.ContainingGroup != null)
                {
                    // use the mapped group
                    group.ContainingGroup = this.groupMap[group.ContainingGroup];
                }
            }

            // fix the group of the cloned parameters
            foreach (var parameter in deepClone.Parameter)
            {
                if (parameter.Group != null)
                {
                    parameter.Group = this.groupMap[parameter.Group];
                }

                foreach (var parameterSubscription in parameter.ParameterSubscription)
                {
                    foreach (var parameterSubscriptionValueSet in parameterSubscription.ValueSet)
                    {
                        parameterSubscriptionValueSet.SubscribedValueSet =
                            this.valueSetMap[parameterSubscriptionValueSet.SubscribedValueSet];
                    }
                }
            }

            // fix the references of the subscription value set
            foreach (var elementUsage in deepClone.ContainedElement)
            {
                foreach (var parameterOverride in elementUsage.ParameterOverride)
                {
                    foreach (var parameterSubscription in parameterOverride.ParameterSubscription)
                    {
                        foreach (var parameterSubscriptionValueSet in parameterSubscription.ValueSet)
                        {
                            parameterSubscriptionValueSet.SubscribedValueSet =
                                this.valueSetMap[parameterSubscriptionValueSet.SubscribedValueSet];
                        }
                    }
                }
            }
        }
    }
}