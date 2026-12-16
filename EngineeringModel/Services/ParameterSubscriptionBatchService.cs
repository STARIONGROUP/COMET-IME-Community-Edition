// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParameterSubscriptionBatchService.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2021 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Simon Wood
//
//    This file is part of CDP4-IME Community Edition.
//    The CDP4-IME Community Edition is the Starion Concurrent Design Desktop Application and Excel Integration
//    compliant with ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The CDP4-IME Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or any later version.
//
//    The CDP4-IME Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//    GNU Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program. If not, see <http://www.gnu.org/licenses/>.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CDP4EngineeringModel.Services
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Linq;
    using System.Threading.Tasks;

    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Dal;
    using CDP4Dal.Operations;

    /// <summary>
    /// The purpose of the <see cref="ParameterSubscriptionBatchService"/> is to create/delete multiple <see cref="ParameterSubscription"/>s
    /// as part of one batch operation. The <see cref="Parameter"/>s and <see cref="ParameterOverride"/>s that are subscribed to are selected
    /// based on provided <see cref="ParameterType"/>s, <see cref="Category"/>s and owning <see cref="DomainOfExpertise"/>
    /// </summary>
    [Export(typeof(IParameterSubscriptionBatchService))]
    [PartCreationPolicy(CreationPolicy.Shared)]
    public class ParameterSubscriptionBatchService : IParameterSubscriptionBatchService
    {
        /// <summary>
        /// Asserts that the selection criteria that are used to query the <see cref="ParameterOrOverrideBase"/>s are not null
        /// </summary>
        /// <param name="session">
        /// The <see cref="ISession"/> that is used to communicate with the selected data source
        /// </param>
        /// <param name="iteration">
        /// The container <see cref="Iteration"/> that is to be queried
        /// </param>
        /// <param name="categories">
        /// An <see cref="IEnumerable{Category}"/> that is a selection criteria
        /// </param>
        /// <param name="domainOfExpertises">
        /// An <see cref="IEnumerable{DomainOfExpertise}"/> that is a selection criteria
        /// </param>
        /// <param name="parameterTypes">
        /// An <see cref="IEnumerable{ParameterType}"/> that is a selection criteria
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the arguments is null
        /// </exception>
        private static void AssertSelectionCriteriaAreNotNull(ISession session, Iteration iteration, IEnumerable<Category> categories, IEnumerable<DomainOfExpertise> domainOfExpertises, IEnumerable<ParameterType> parameterTypes)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), $"The {nameof(session)} may not be null");
            }

            if (iteration == null)
            {
                throw new ArgumentNullException(nameof(iteration), $"The {nameof(iteration)} may not be null");
            }

            if (parameterTypes == null)
            {
                throw new ArgumentNullException(nameof(parameterTypes), $"The {nameof(parameterTypes)} may not be null");
            }

            if (categories == null)
            {
                throw new ArgumentNullException(nameof(categories), $"The {nameof(categories)} may not be null");
            }

            if (domainOfExpertises == null)
            {
                throw new ArgumentNullException(nameof(domainOfExpertises), $"The {nameof(domainOfExpertises)} may not be null");
            }
        }

        /// <summary>
        /// Creates multiple subscriptions in one batch operation
        /// </summary>
        /// <param name="session">
        /// The <see cref="ISession"/> that is used to communicate with the selected data source
        /// </param>
        /// <param name="iteration">
        /// The container <see cref="Iteration"/> in which the subscriptions are to be created
        /// </param>
        /// <param name="parameterOrOverrides">
        /// The <see cref="ParameterOrOverrideBase"/>s, as queried with <see cref="QueryUnsubscribedParameterOrOverrides"/>, on which a
        /// <see cref="ParameterSubscription"/> for the selected <see cref="DomainOfExpertise"/> is to be created
        /// </param>
        /// <returns>
        /// an awaitable <see cref="Task"/>
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the arguments is null
        /// </exception>
        public async Task Create(ISession session, Iteration iteration, IEnumerable<ParameterOrOverrideBase> parameterOrOverrides)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), $"The {nameof(session)} may not be null");
            }

            if (iteration == null)
            {
                throw new ArgumentNullException(nameof(iteration), $"The {nameof(iteration)} may not be null");
            }

            if (parameterOrOverrides == null)
            {
                throw new ArgumentNullException(nameof(parameterOrOverrides), $"The {nameof(parameterOrOverrides)} may not be null");
            }

            var owner = session.QuerySelectedDomainOfExpertise(iteration);

            var transaction = new ThingTransaction(TransactionContextResolver.ResolveContext(iteration));
            var isTransactionUpdated = false;

            foreach (var parameterOrOverride in parameterOrOverrides)
            {
                if (parameterOrOverride.ParameterSubscription.Any(s => s.Owner == owner))
                {
                    continue;
                }

                var subscription = new ParameterSubscription
                {
                    Owner = owner
                };

                var clone = parameterOrOverride.Clone(false);
                clone.ParameterSubscription.Add(subscription);
                transaction.CreateOrUpdate(clone);
                transaction.Create(subscription);
                isTransactionUpdated = true;
            }

            if (!isTransactionUpdated)
            {
                return;
            }

            await session.Write(transaction.FinalizeTransaction());
        }

        /// <summary>
        /// Deletes multiple subscriptions in one batch operation
        /// </summary>
        /// <param name="session">
        /// The <see cref="ISession"/> that is used to communicate with the selected data source
        /// </param>
        /// <param name="iteration">
        /// The container <see cref="Iteration"/> in which the subscriptions are to be deleted
        /// </param>
        /// <param name="parameterOrOverrides">
        /// The <see cref="ParameterOrOverrideBase"/>s, as queried with <see cref="QuerySubscribedParameterOrOverrides"/>, whose
        /// <see cref="ParameterSubscription"/> of the selected <see cref="DomainOfExpertise"/> is to be deleted
        /// </param>
        /// <returns>
        /// an awaitable <see cref="Task"/>
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the arguments is null
        /// </exception>
        public async Task Delete(ISession session, Iteration iteration, IEnumerable<ParameterOrOverrideBase> parameterOrOverrides)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), $"The {nameof(session)} may not be null");
            }

            if (iteration == null)
            {
                throw new ArgumentNullException(nameof(iteration), $"The {nameof(iteration)} may not be null");
            }

            if (parameterOrOverrides == null)
            {
                throw new ArgumentNullException(nameof(parameterOrOverrides), $"The {nameof(parameterOrOverrides)} may not be null");
            }

            var owner = session.QuerySelectedDomainOfExpertise(iteration);

            var transaction = new ThingTransaction(TransactionContextResolver.ResolveContext(iteration));
            var isTransactionUpdated = false;

            foreach (var parameterOrOverride in parameterOrOverrides)
            {
                var clone = parameterOrOverride.Clone(false);
                var subscription = clone.ParameterSubscription.SingleOrDefault(s => s.Owner == owner);

                if (subscription == null)
                {
                    continue;
                }

                var subscriptionClone = subscription.Clone(false);
                clone.ParameterSubscription.Remove(subscription);
                transaction.CreateOrUpdate(clone);
                transaction.Delete(subscriptionClone);
                isTransactionUpdated = true;
            }

            if (!isTransactionUpdated)
            {
                return;
            }

            await session.Write(transaction.FinalizeTransaction());
        }

        /// <summary>
        /// Queries the <see cref="ParameterOrOverrideBase"/>s of the <see cref="Iteration"/> that satisfy the selection criteria and that
        /// are subscribed to by the selected <see cref="DomainOfExpertise"/>
        /// </summary>
        /// <param name="session">
        /// The <see cref="ISession"/> that is used to communicate with the selected data source
        /// </param>
        /// <param name="iteration">
        /// The container <see cref="Iteration"/> that is to be queried
        /// </param>
        /// <param name="isUncategorizedIncluded">
        /// A value indication whether <see cref="Parameter"/>s contained by <see cref="ElementDefinition"/>s that are
        /// not a member of a <see cref="Category"/> shall be included or not
        /// </param>
        /// <param name="categories">
        /// An <see cref="IEnumerable{Category}"/> that is a selection criteria
        /// </param>
        /// <param name="domainOfExpertises">
        /// An <see cref="IEnumerable{DomainOfExpertise}"/> that is a selection criteria
        /// </param>
        /// <param name="parameterTypes">
        /// An <see cref="IEnumerable{ParameterType}"/> that is a selection criteria
        /// </param>
        /// <param name="isParameterOverrideIncluded">
        /// A value indicating whether the <see cref="ParameterOverride"/>s of the <see cref="ElementUsage"/>s shall be included or not
        /// </param>
        /// <returns>
        /// An <see cref="IEnumerable{ParameterOrOverrideBase}"/> that each carry a <see cref="ParameterSubscription"/> owned by the
        /// selected <see cref="DomainOfExpertise"/>
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the arguments is null
        /// </exception>
        public IEnumerable<ParameterOrOverrideBase> QuerySubscribedParameterOrOverrides(ISession session, Iteration iteration, bool isUncategorizedIncluded, IEnumerable<Category> categories, IEnumerable<DomainOfExpertise> domainOfExpertises, IEnumerable<ParameterType> parameterTypes, bool isParameterOverrideIncluded)
        {
            AssertSelectionCriteriaAreNotNull(session, iteration, categories, domainOfExpertises, parameterTypes);

            var owner = session.QuerySelectedDomainOfExpertise(iteration);

            return this.QueryParameterOrOverrides(iteration, owner, isUncategorizedIncluded, categories, domainOfExpertises, parameterTypes, isParameterOverrideIncluded)
                .Where(p => p.ParameterSubscription.Any(s => s.Owner == owner));
        }

        /// <summary>
        /// Queries the <see cref="ParameterOrOverrideBase"/>s of the <see cref="Iteration"/> that satisfy the selection criteria and that
        /// are not yet subscribed to by the selected <see cref="DomainOfExpertise"/>
        /// </summary>
        /// <param name="session">
        /// The <see cref="ISession"/> that is used to communicate with the selected data source
        /// </param>
        /// <param name="iteration">
        /// The container <see cref="Iteration"/> that is to be queried
        /// </param>
        /// <param name="isUncategorizedIncluded">
        /// A value indication whether <see cref="Parameter"/>s contained by <see cref="ElementDefinition"/>s that are
        /// not a member of a <see cref="Category"/> shall be included or not
        /// </param>
        /// <param name="categories">
        /// An <see cref="IEnumerable{Category}"/> that is a selection criteria
        /// </param>
        /// <param name="domainOfExpertises">
        /// An <see cref="IEnumerable{DomainOfExpertise}"/> that is a selection criteria
        /// </param>
        /// <param name="parameterTypes">
        /// An <see cref="IEnumerable{ParameterType}"/> that is a selection criteria
        /// </param>
        /// <param name="isParameterOverrideIncluded">
        /// A value indicating whether the <see cref="ParameterOverride"/>s of the <see cref="ElementUsage"/>s shall be included or not
        /// </param>
        /// <returns>
        /// An <see cref="IEnumerable{ParameterOrOverrideBase}"/> none of which carry a <see cref="ParameterSubscription"/> owned by the
        /// selected <see cref="DomainOfExpertise"/>, so that subscribing to them twice is not possible
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any of the arguments is null
        /// </exception>
        public IEnumerable<ParameterOrOverrideBase> QueryUnsubscribedParameterOrOverrides(ISession session, Iteration iteration, bool isUncategorizedIncluded, IEnumerable<Category> categories, IEnumerable<DomainOfExpertise> domainOfExpertises, IEnumerable<ParameterType> parameterTypes, bool isParameterOverrideIncluded)
        {
            AssertSelectionCriteriaAreNotNull(session, iteration, categories, domainOfExpertises, parameterTypes);

            var owner = session.QuerySelectedDomainOfExpertise(iteration);

            return this.QueryParameterOrOverrides(iteration, owner, isUncategorizedIncluded, categories, domainOfExpertises, parameterTypes, isParameterOverrideIncluded)
                .Where(p => p.ParameterSubscription.All(s => s.Owner != owner));
        }

        /// <summary>
        /// Iterates through the <see cref="ElementDefinition"/>s of the <see cref="Iteration"/> to find all the <see cref="Parameter"/>s
        /// that satisfy the selection criteratia
        /// </summary>
        /// <param name="iteration">
        /// The container <see cref="Iteration"/> to query the <see cref="Parameter"/>s from
        /// </param>
        /// <param name="owner">
        /// The <see cref="DomainOfExpertise"/> that is be the owner of the created <see cref="ParameterSubscription"/>s and should therefore
        /// not be the owner of the <see cref="Parameter"/>s or <see cref="ParameterOverride"/>s that are subscribed to
        /// </param>
        /// <param name="isUncategorizedIncluded">
        /// A value indication whether <see cref="Parameter"/>s contained by <see cref="ElementDefinition"/>s that are
        /// not a member of a <see cref="Category"/> shall be included or not
        /// </param>
        /// <param name="categories">
        /// An <see cref="IEnumerable{Category}"/> that is a selection criteria to select the <see cref="Parameter"/>s
        /// </param>
        /// <param name="domainOfExpertises">
        /// An <see cref="IEnumerable{DomainOfExpertise}"/> that is a selection criteria to select the <see cref="Parameter"/>s
        /// </param>
        /// <param name="parameterTypes">
        /// An <see cref="IEnumerable{ParameterType}"/> that is a selection criteria to select the <see cref="Parameter"/>s
        /// </param>
        /// <param name="isParameterOverrideIncluded">
        /// A value indicating whether the <see cref="ParameterOverride"/>s of the <see cref="ElementUsage"/>s shall be included or not
        /// </param>
        /// <returns>
        /// An <see cref="IEnumerable{ParameterOrOverrideBase}"/>
        /// </returns>
        private IEnumerable<ParameterOrOverrideBase> QueryParameterOrOverrides(Iteration iteration, DomainOfExpertise owner, bool isUncategorizedIncluded, IEnumerable<Category> categories, IEnumerable<DomainOfExpertise> domainOfExpertises, IEnumerable<ParameterType> parameterTypes, bool isParameterOverrideIncluded)
        {
            var parameterOrOverrides = new List<ParameterOrOverrideBase>();

            var acceptedCategories = new HashSet<Category>(categories);
            var acceptedDomainOfExpertises = new HashSet<DomainOfExpertise>(domainOfExpertises);
            var acceptedParameterTypes = new HashSet<ParameterType>(parameterTypes);

            foreach (var elementDefinition in iteration.Element)
            {
                parameterOrOverrides.AddRange(QuerySelectedParameterOrOverrides(elementDefinition, elementDefinition.Parameter, owner, isUncategorizedIncluded, acceptedCategories, acceptedDomainOfExpertises, acceptedParameterTypes));

                if (!isParameterOverrideIncluded)
                {
                    continue;
                }

                foreach (var elementUsage in elementDefinition.ContainedElement)
                {
                    parameterOrOverrides.AddRange(QuerySelectedParameterOrOverrides(elementUsage, elementUsage.ParameterOverride, owner, isUncategorizedIncluded, acceptedCategories, acceptedDomainOfExpertises, acceptedParameterTypes));
                }
            }

            return parameterOrOverrides;
        }

        /// <summary>
        /// Selects the <see cref="ParameterOrOverrideBase"/>s of a <see cref="ElementDefinition"/> or <see cref="ElementUsage"/> that
        /// satisfy the selection criteria
        /// </summary>
        /// <param name="categorizableThing">
        /// The <see cref="ElementDefinition"/> or <see cref="ElementUsage"/> that contains the <paramref name="parameterOrOverrides"/> and
        /// that is used to verify the <paramref name="acceptedCategories"/> selection criteria
        /// </param>
        /// <param name="parameterOrOverrides">
        /// The <see cref="ParameterOrOverrideBase"/>s that are to be filtered
        /// </param>
        /// <param name="owner">
        /// The <see cref="DomainOfExpertise"/> that is be the owner of the created <see cref="ParameterSubscription"/>s and should therefore
        /// not be the owner of the <see cref="Parameter"/>s or <see cref="ParameterOverride"/>s that are subscribed to
        /// </param>
        /// <param name="isUncategorizedIncluded">
        /// A value indication whether <see cref="ParameterOrOverrideBase"/>s contained by a <see cref="ICategorizableThing"/> that is
        /// not a member of a <see cref="Category"/> shall be included or not
        /// </param>
        /// <param name="acceptedCategories">
        /// The selected <see cref="Category"/>s, expanded with their derived <see cref="Category"/>s, that is a selection criteria
        /// </param>
        /// <param name="acceptedDomainOfExpertises">
        /// The selected <see cref="DomainOfExpertise"/>s that is a selection criteria
        /// </param>
        /// <param name="acceptedParameterTypes">
        /// The selected <see cref="ParameterType"/>s that is a selection criteria
        /// </param>
        /// <returns>
        /// An <see cref="IEnumerable{ParameterOrOverrideBase}"/>
        /// </returns>
        private static IEnumerable<ParameterOrOverrideBase> QuerySelectedParameterOrOverrides(ICategorizableThing categorizableThing, IEnumerable<ParameterOrOverrideBase> parameterOrOverrides, DomainOfExpertise owner, bool isUncategorizedIncluded, HashSet<Category> acceptedCategories, HashSet<DomainOfExpertise> acceptedDomainOfExpertises, HashSet<ParameterType> acceptedParameterTypes)
        {
            var isCategorized = categorizableThing.GetAllCategories().Any(acceptedCategories.Contains);

            if (!isCategorized && !isUncategorizedIncluded)
            {
                return Enumerable.Empty<ParameterOrOverrideBase>();
            }

            return parameterOrOverrides.Where(p => p.Owner != owner
                                                   && acceptedDomainOfExpertises.Contains(p.Owner)
                                                   && acceptedParameterTypes.Contains(p.ParameterType));
        }
    }
}
