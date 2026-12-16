// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IParameterSubscriptionBatchService.cs" company="Starion Group S.A.">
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
    using System.Collections.Generic;
    using System.Threading.Tasks;

    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4Dal;

    /// <summary>
    /// The purpose of the <see cref="IParameterSubscriptionBatchService"/> is to create/delete multiple <see cref="ParameterSubscription"/>s
    /// as part of one batch operation. The <see cref="Parameter"/>s and <see cref="ParameterOverride"/>s that are subscribed to are selected
    /// based on provided <see cref="ParameterType"/>s, <see cref="Category"/>s and owning <see cref="DomainOfExpertise"/>
    /// </summary>
    public interface IParameterSubscriptionBatchService
    {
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
        Task Create(ISession session, Iteration iteration, IEnumerable<ParameterOrOverrideBase> parameterOrOverrides);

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
        Task Delete(ISession session, Iteration iteration, IEnumerable<ParameterOrOverrideBase> parameterOrOverrides);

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
        IEnumerable<ParameterOrOverrideBase> QuerySubscribedParameterOrOverrides(ISession session, Iteration iteration, bool isUncategorizedIncluded, IEnumerable<Category> categories, IEnumerable<DomainOfExpertise> domainOfExpertises, IEnumerable<ParameterType> parameterTypes, bool isParameterOverrideIncluded);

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
        IEnumerable<ParameterOrOverrideBase> QueryUnsubscribedParameterOrOverrides(ISession session, Iteration iteration, bool isUncategorizedIncluded, IEnumerable<Category> categories, IEnumerable<DomainOfExpertise> domainOfExpertises, IEnumerable<ParameterType> parameterTypes, bool isParameterOverrideIncluded);
    }
}

