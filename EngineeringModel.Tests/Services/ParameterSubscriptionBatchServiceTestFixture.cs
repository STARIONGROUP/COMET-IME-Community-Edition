// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParameterSubscriptionBatchServiceTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4EngineeringModel.Tests.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4Dal;
    using CDP4Dal.Operations;

    using CDP4DalCommon.Protocol.Operations;

    using CDP4EngineeringModel.Services;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="ParameterSubscriptionBatchService"/> class
    /// </summary>
    [TestFixture]
    public class ParameterSubscriptionBatchServiceTestFixture
    {
        private ParameterSubscriptionBatchService parameterSubscriptionBatchService;
        private Uri uri;
        private ConcurrentDictionary<CDP4Common.Types.CacheKey, Lazy<Thing>> cache;
        private Mock<ISession> session;
        private Iteration iteration;
        private SiteReferenceDataLibrary siteReferenceDataLibrary;
        private DomainOfExpertise systemEngineering;
        private DomainOfExpertise powerEngineering;
        private SimpleQuantityKind simpleQuantityKind;
        private Category equipments;
        private List<Category> categories;
        private List<DomainOfExpertise> domains;
        private List<ParameterType> parameterTypes;
        private Parameter parameter;
        private ParameterOverride parameterOverride;
        private Parameter unsubscribedParameter;
        private ParameterOverride unsubscribedParameterOverride;
        private ParameterSubscription parameterSubscription;
        private ParameterSubscription parameterOverrideSubscription;

        [SetUp]
        public void SetUp()
        {
            this.uri = new Uri("https://www.stariongroup.eu");
            this.cache = new ConcurrentDictionary<CDP4Common.Types.CacheKey, Lazy<Thing>>();

            this.siteReferenceDataLibrary = new SiteReferenceDataLibrary(Guid.NewGuid(), this.cache, this.uri);

            this.systemEngineering = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri);
            this.powerEngineering = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri);
            this.simpleQuantityKind = new SimpleQuantityKind(Guid.NewGuid(), this.cache, this.uri);
            this.equipments = new Category(Guid.NewGuid(), this.cache, this.uri) { ShortName = "EQT", Name = "Equipments" };

            this.siteReferenceDataLibrary.DefinedCategory.Add(this.equipments);

            this.categories = new List<Category> { this.equipments };
            this.domains = new List<DomainOfExpertise> { this.powerEngineering };
            this.parameterTypes = new List<ParameterType> { this.simpleQuantityKind };

            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, this.uri);
            this.iteration = new Iteration(Guid.NewGuid(), this.cache, this.uri);
            engineeringModel.Iteration.Add(this.iteration);
            var elementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering };
            elementDefinition.Category.Add(this.equipments);
            this.iteration.Element.Add(elementDefinition);
            this.parameter = new Parameter(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ParameterType = this.simpleQuantityKind };
            elementDefinition.Parameter.Add(this.parameter);
            this.parameterSubscription = new ParameterSubscription(Guid.NewGuid(), this.cache, this.uri)
            {
                Owner = this.systemEngineering
            };
            this.parameter.ParameterSubscription.Add(this.parameterSubscription);

            var referencedElementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering };
            this.iteration.Element.Add(referencedElementDefinition);
            var referencedParameter = new Parameter(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ParameterType = this.simpleQuantityKind };
            referencedElementDefinition.Parameter.Add(referencedParameter);

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ElementDefinition = referencedElementDefinition };
            elementUsage.Category.Add(this.equipments);
            elementDefinition.ContainedElement.Add(elementUsage);

            this.parameterOverride = new ParameterOverride(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, Parameter = referencedParameter };
            elementUsage.ParameterOverride.Add(this.parameterOverride);

            this.parameterOverrideSubscription = new ParameterSubscription(Guid.NewGuid(), this.cache, this.uri)
            {
                Owner = this.systemEngineering
            };
            this.parameterOverride.ParameterSubscription.Add(this.parameterOverrideSubscription);

            this.unsubscribedParameter = new Parameter(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ParameterType = this.simpleQuantityKind };
            elementDefinition.Parameter.Add(this.unsubscribedParameter);

            var secondReferencedParameter = new Parameter(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ParameterType = this.simpleQuantityKind };
            referencedElementDefinition.Parameter.Add(secondReferencedParameter);

            this.unsubscribedParameterOverride = new ParameterOverride(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, Parameter = secondReferencedParameter };
            elementUsage.ParameterOverride.Add(this.unsubscribedParameterOverride);

            this.cache.TryAdd(this.parameter.CacheKey, new Lazy<Thing>(() => this.parameter));
            this.cache.TryAdd(this.parameterOverride.CacheKey, new Lazy<Thing>(() => this.parameterOverride));
            this.cache.TryAdd(this.parameterSubscription.CacheKey, new Lazy<Thing>(() => this.parameterSubscription));
            this.cache.TryAdd(this.parameterOverrideSubscription.CacheKey, new Lazy<Thing>(() => this.parameterOverrideSubscription));
            this.cache.TryAdd(this.unsubscribedParameter.CacheKey, new Lazy<Thing>(() => this.unsubscribedParameter));
            this.cache.TryAdd(this.unsubscribedParameterOverride.CacheKey, new Lazy<Thing>(() => this.unsubscribedParameterOverride));

            this.session = new Mock<ISession>();
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.systemEngineering);

            this.parameterSubscriptionBatchService = new ParameterSubscriptionBatchService();
        }

        [Test]
        public void Verify_that_Create_throws_ArgumentNullExceptions()
        {
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.parameterSubscriptionBatchService.Create(null, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.parameterSubscriptionBatchService.Create(this.session.Object, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.parameterSubscriptionBatchService.Create(this.session.Object, this.iteration, null));
        }

        [Test]
        public void Verify_that_QueryUnsubscribedParameterOrOverrides_throws_ArgumentNullExceptions()
        {
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(null, null, false, null, null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, null, false, null, null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, null, null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, new List<Category>(), null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, new List<Category>(), new List<DomainOfExpertise>(), null, false));
        }

        [Test]
        public async Task Verify_that_Create_Executes()
        {
            var parameterOrOverrides = this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, false);

            await this.parameterSubscriptionBatchService.Create(this.session.Object, this.iteration, parameterOrOverrides);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Exactly(1));
        }

        [Test]
        public async Task Verify_that_Create_only_subscribes_to_ParameterOverrides_when_requested()
        {
            OperationContainer writtenContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => writtenContainer = x).Returns(Task.CompletedTask);

            var withoutOverrides = this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, false);

            Assert.That(withoutOverrides.Select(x => x.Iid), Is.EquivalentTo(new[] { this.unsubscribedParameter.Iid }));

            await this.parameterSubscriptionBatchService.Create(this.session.Object, this.iteration, withoutOverrides);

            Assert.That(QueryUpdatedParameterOrOverrideIids(writtenContainer), Is.EquivalentTo(new[] { this.unsubscribedParameter.Iid }));

            var withOverrides = this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, true);

            Assert.That(withOverrides.Select(x => x.Iid), Is.EquivalentTo(new[] { this.unsubscribedParameter.Iid, this.unsubscribedParameterOverride.Iid }));

            await this.parameterSubscriptionBatchService.Create(this.session.Object, this.iteration, withOverrides);

            Assert.That(QueryUpdatedParameterOrOverrideIids(writtenContainer), Is.EquivalentTo(new[] { this.unsubscribedParameter.Iid, this.unsubscribedParameterOverride.Iid }));
        }

        [Test]
        public void Verify_that_a_selected_Category_matches_the_members_of_its_derived_Categories()
        {
            var subEquipments = new Category(Guid.NewGuid(), this.cache, this.uri) { ShortName = "SUBEQT", Name = "Sub Equipments" };
            subEquipments.SuperCategory.Add(this.equipments);
            this.siteReferenceDataLibrary.DefinedCategory.Add(subEquipments);
            this.cache.TryAdd(subEquipments.CacheKey, new Lazy<Thing>(() => subEquipments));

            var subCategorizedElementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering };
            subCategorizedElementDefinition.Category.Add(subEquipments);
            this.iteration.Element.Add(subCategorizedElementDefinition);

            var subCategorizedParameter = new Parameter(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ParameterType = this.simpleQuantityKind };
            subCategorizedElementDefinition.Parameter.Add(subCategorizedParameter);

            var selectedBySuperCategory = this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, false);

            Assert.That(selectedBySuperCategory.Select(x => x.Iid), Is.EquivalentTo(new[] { this.unsubscribedParameter.Iid, subCategorizedParameter.Iid }));

            var selectedBySubCategory = this.parameterSubscriptionBatchService.QueryUnsubscribedParameterOrOverrides(this.session.Object, this.iteration, false, new List<Category> { subEquipments }, this.domains, this.parameterTypes, false);

            Assert.That(selectedBySubCategory.Select(x => x.Iid), Is.EquivalentTo(new[] { subCategorizedParameter.Iid }));
        }

        [Test]
        public async Task Verify_that_Create_is_idempotent()
        {
            OperationContainer writtenContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => writtenContainer = x).Returns(Task.CompletedTask);

            await this.parameterSubscriptionBatchService.Create(this.session.Object, this.iteration, new List<ParameterOrOverrideBase> { this.parameter, this.parameterOverride, this.unsubscribedParameter });

            Assert.That(QueryUpdatedParameterOrOverrideIids(writtenContainer), Is.EquivalentTo(new[] { this.unsubscribedParameter.Iid }));

            this.session.Invocations.Clear();

            await this.parameterSubscriptionBatchService.Create(this.session.Object, this.iteration, new List<ParameterOrOverrideBase> { this.parameter, this.parameterOverride });

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
        }

        [Test]
        public async Task Verify_that_Delete_Executes()
        {
            var parameterOrOverrides = this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, false);

            await this.parameterSubscriptionBatchService.Delete(this.session.Object, this.iteration, parameterOrOverrides);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Exactly(1));
        }

        [Test]
        public void Verify_that_Delete_throws_ArgumentNullExceptions()
        {
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.parameterSubscriptionBatchService.Delete(null, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.parameterSubscriptionBatchService.Delete(this.session.Object, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.parameterSubscriptionBatchService.Delete(this.session.Object, this.iteration, null));
        }

        [Test]
        public void Verify_that_QuerySubscribedParameterOrOverrides_throws_ArgumentNullExceptions()
        {
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(null, null, false, null, null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, null, false, null, null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, null, null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, new List<Category>(), null, null, false));
            Assert.Throws<ArgumentNullException>(() => this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, new List<Category>(), new List<DomainOfExpertise>(), null, false));
        }

        [Test]
        public async Task Verify_that_Delete_only_removes_ParameterOverride_subscriptions_when_requested()
        {
            OperationContainer writtenContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => writtenContainer = x).Returns(Task.CompletedTask);

            var withoutOverrides = this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, false);

            Assert.That(withoutOverrides.Select(x => x.Iid), Is.EquivalentTo(new[] { this.parameter.Iid }));

            await this.parameterSubscriptionBatchService.Delete(this.session.Object, this.iteration, withoutOverrides);

            Assert.That(QueryDeletedSubscriptionIids(writtenContainer), Is.EquivalentTo(new[] { this.parameterSubscription.Iid }));

            var withOverrides = this.parameterSubscriptionBatchService.QuerySubscribedParameterOrOverrides(this.session.Object, this.iteration, false, this.categories, this.domains, this.parameterTypes, true);

            Assert.That(withOverrides.Select(x => x.Iid), Is.EquivalentTo(new[] { this.parameter.Iid, this.parameterOverride.Iid }));

            await this.parameterSubscriptionBatchService.Delete(this.session.Object, this.iteration, withOverrides);

            Assert.That(QueryDeletedSubscriptionIids(writtenContainer), Is.EquivalentTo(new[] { this.parameterSubscription.Iid, this.parameterOverrideSubscription.Iid }));
        }

        [Test]
        public async Task Verify_that_Delete_does_not_write_when_nothing_is_subscribed_to()
        {
            var unsubscribedParameter = new Parameter(Guid.NewGuid(), this.cache, this.uri) { Owner = this.powerEngineering, ParameterType = this.simpleQuantityKind };

            await this.parameterSubscriptionBatchService.Delete(this.session.Object, this.iteration, new List<ParameterOrOverrideBase> { unsubscribedParameter });

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
        }

        private static IEnumerable<Guid> QueryDeletedSubscriptionIids(OperationContainer operationContainer)
        {
            return operationContainer.Operations
                .Where(x => x.OperationKind == OperationKind.Delete)
                .Select(x => x.ModifiedThing)
                .OfType<CDP4Common.DTO.ParameterSubscription>()
                .Select(x => x.Iid);
        }

        private static IEnumerable<Guid> QueryUpdatedParameterOrOverrideIids(OperationContainer operationContainer)
        {
            return operationContainer.Operations
                .Where(x => x.OperationKind == OperationKind.Update)
                .Select(x => x.ModifiedThing)
                .Where(x => x is CDP4Common.DTO.Parameter || x is CDP4Common.DTO.ParameterOverride)
                .Select(x => x.Iid);
        }
    }
}
