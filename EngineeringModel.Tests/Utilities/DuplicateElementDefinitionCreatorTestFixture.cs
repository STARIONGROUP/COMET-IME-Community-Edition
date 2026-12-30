// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DuplicateElementDefinitionCreatorTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Antoine Théate, Omar Elebiary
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

namespace CDP4EngineeringModel.Tests.Utilities
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Dal;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using CDP4DalCommon.Protocol.Operations;

    using CDP4EngineeringModel.Utilities;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="DuplicateElementDefinitionCreator"/> class
    /// </summary>
    [TestFixture]
    public class DuplicateElementDefinitionCreatorTestFixture
    {
        private Uri uri = new Uri("http://test.com");
        private Mock<ISession> session;
        private Mock<IPermissionService> permissionService;
        private Assembler asembler;
        private ConcurrentDictionary<CacheKey, Lazy<Thing>> cache;
        private CDPMessageBus messageBus;

        private EngineeringModel model;
        private Iteration iteration;
        private ElementDefinition elementDef1;
        private ElementDefinition elementDef2;
        private Parameter parameter1;
        private ParameterValueSet valueSet1;
        private Parameter parameter2;
        private ParameterValueSet valueSet2;
        private ParameterOverride parameterOverride;
        private ParameterOverrideValueSet overrideValueset;
        private ElementUsage usage;

        private ParameterSubscription sub1;
        private ParameterSubscriptionValueSet subValueset1;
        private ParameterSubscription sub2;
        private ParameterSubscriptionValueSet subValueset2;

        private DomainOfExpertise selectedDomain;
        private DomainOfExpertise otherDomain;

        [SetUp]
        public void SetUp()
        {
            this.messageBus = new CDPMessageBus();
            this.session = new Mock<ISession>();
            this.asembler = new Assembler(this.uri, this.messageBus);
            this.cache = this.asembler.Cache;

            this.permissionService = new Mock<IPermissionService>();
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);

            this.session.Setup(x => x.Assembler).Returns(this.asembler);
            this.session.Setup(x => x.CDPMessageBus).Returns(this.messageBus);
            this.session.Setup(x => x.PermissionService).Returns(this.permissionService.Object);
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Returns(Task.CompletedTask);

            this.selectedDomain = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri) { ShortName = "SYS" };
            this.otherDomain = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri) { ShortName = "THE" };

            this.model = new EngineeringModel(Guid.NewGuid(), this.cache, this.uri);
            this.iteration = new Iteration(Guid.NewGuid(), this.cache, this.uri);

            this.elementDef1 = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri);
            this.elementDef2 = new ElementDefinition(Guid.NewGuid(), this.cache, this.uri);

            this.parameter1 = new Parameter(Guid.NewGuid(), this.cache, this.uri);
            this.valueSet1 = new ParameterValueSet(Guid.NewGuid(), this.cache, this.uri);
            this.parameter2 = new Parameter(Guid.NewGuid(), this.cache, this.uri);
            this.valueSet2 = new ParameterValueSet(Guid.NewGuid(), this.cache, this.uri);
            this.usage = new ElementUsage(Guid.NewGuid(), this.cache, this.uri);

            this.parameterOverride = new ParameterOverride(Guid.NewGuid(), this.cache, this.uri);
            this.parameterOverride.Parameter = this.parameter2;
            this.overrideValueset = new ParameterOverrideValueSet(Guid.NewGuid(), this.cache, this.uri);
            this.overrideValueset.ParameterValueSet = this.valueSet2;

            this.model.Iteration.Add(this.iteration);
            this.iteration.Element.Add(this.elementDef1);
            this.iteration.Element.Add(this.elementDef2);

            this.elementDef1.Parameter.Add(this.parameter1);
            this.parameter1.ValueSet.Add(this.valueSet1);

            this.usage.ElementDefinition = this.elementDef2;
            this.usage.ParameterOverride.Add(this.parameterOverride);
            this.parameterOverride.ValueSet.Add(this.overrideValueset);

            this.elementDef1.ContainedElement.Add(this.usage);

            this.sub1 = new ParameterSubscription(Guid.NewGuid(), this.cache, this.uri);
            this.sub2 = new ParameterSubscription(Guid.NewGuid(), this.cache, this.uri);
            this.subValueset1 = new ParameterSubscriptionValueSet(Guid.NewGuid(), this.cache, this.uri);
            this.subValueset1.SubscribedValueSet = this.valueSet1;
            this.subValueset2 = new ParameterSubscriptionValueSet(Guid.NewGuid(), this.cache, this.uri);
            this.subValueset2.SubscribedValueSet = this.overrideValueset;

            this.sub1.ValueSet.Add(this.subValueset1);
            this.sub2.ValueSet.Add(this.subValueset2);

            this.parameter1.ParameterSubscription.Add(this.sub1);
            this.parameterOverride.ParameterSubscription.Add(this.sub2);

            this.elementDef1.Name = "the element definition";
            this.elementDef1.ShortName = "theElementDefinition";

            this.elementDef1.Owner = this.selectedDomain;
            this.elementDef2.Owner = this.selectedDomain;
            this.parameter1.Owner = this.selectedDomain;
            this.parameter2.Owner = this.selectedDomain;
            this.usage.Owner = this.selectedDomain;
            this.parameterOverride.Owner = this.selectedDomain;
            this.sub1.Owner = this.otherDomain;
            this.sub2.Owner = this.otherDomain;

            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns(this.selectedDomain);

            this.cache.TryAdd(new CacheKey(this.model.Iid, null), new Lazy<Thing>(() => this.model));
            this.cache.TryAdd(new CacheKey(this.iteration.Iid, null), new Lazy<Thing>(() => this.iteration));
            this.cache.TryAdd(new CacheKey(this.elementDef1.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.elementDef1));
            this.cache.TryAdd(new CacheKey(this.elementDef2.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.elementDef2));
            this.cache.TryAdd(new CacheKey(this.usage.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.usage));
            this.cache.TryAdd(new CacheKey(this.parameter1.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.parameter1));
            this.cache.TryAdd(new CacheKey(this.parameter2.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.parameter2));
            this.cache.TryAdd(new CacheKey(this.valueSet1.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.valueSet1));
            this.cache.TryAdd(new CacheKey(this.valueSet2.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.valueSet2));
            this.cache.TryAdd(new CacheKey(this.parameterOverride.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.parameterOverride));
            this.cache.TryAdd(new CacheKey(this.overrideValueset.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.overrideValueset));
            this.cache.TryAdd(new CacheKey(this.sub1.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.sub1));
            this.cache.TryAdd(new CacheKey(this.sub2.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.sub2));
            this.cache.TryAdd(new CacheKey(this.subValueset1.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.subValueset1));
            this.cache.TryAdd(new CacheKey(this.subValueset2.Iid, this.iteration.Iid), new Lazy<Thing>(() => this.subValueset2));
        }

        [Test]
        public void VerifyThatDuplicateWithUsageWorks()
        {
            var creator = new DuplicateElementDefinitionCreator(this.session.Object);
            creator.Duplicate(this.elementDef1, true);
            this.session.Verify(x => x.Write(It.Is<OperationContainer>(c => c.Operations.Count(op => op.OperationKind == OperationKind.Create) == 10)));
        }

        [Test]
        public void VerifyThatDuplicateWithoutUsageWorks()
        {
            var creator = new DuplicateElementDefinitionCreator(this.session.Object);
            creator.Duplicate(this.elementDef1, false);
            this.session.Verify(x => x.Write(It.Is<OperationContainer>(c => c.Operations.Count(op => op.OperationKind == OperationKind.Create) == 5)));
        }

        [Test]
        public async Task VerifyThatOwnershipOfNotWritableThingsIsClaimedBySelectedDomain()
        {
            this.parameter1.Owner = this.otherDomain;
            this.usage.Owner = this.otherDomain;
            this.sub1.Owner = this.selectedDomain;

            this.permissionService.Setup(x => x.CanWrite(this.parameter1)).Returns(false);
            this.permissionService.Setup(x => x.CanWrite(this.usage)).Returns(false);

            // the value sets of a Parameter the active user may not write are not writable either, and their Owner is derived
            this.permissionService.Setup(x => x.CanWrite(this.valueSet1)).Returns(false);
            this.permissionService.Setup(x => x.CanWrite(this.subValueset1)).Returns(false);

            var createdThings = await this.ExecuteDuplicate();

            Assert.That(createdThings.OfType<CDP4Common.DTO.Parameter>().Select(x => x.Owner), Is.EqualTo(new[] { this.selectedDomain.Iid }));
            Assert.That(createdThings.OfType<CDP4Common.DTO.ElementUsage>().Select(x => x.Owner), Is.EqualTo(new[] { this.selectedDomain.Iid }));

            // the ElementDefinition is writable by the active user, so its owner is preserved
            Assert.That(createdThings.OfType<CDP4Common.DTO.ElementDefinition>().Select(x => x.Owner), Is.EqualTo(new[] { this.selectedDomain.Iid }));

            // the subscription of the selected domain may not survive on a Parameter that domain now owns
            Assert.That(createdThings.OfType<CDP4Common.DTO.ParameterSubscription>().Select(x => x.Owner), Is.EqualTo(new[] { this.otherDomain.Iid }));
            Assert.That(createdThings.OfType<CDP4Common.DTO.ParameterSubscriptionValueSet>().Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task VerifyThatNotWritableSubscriptionsAreNotDuplicated()
        {
            // the second domain of the active user owns the Parameter and the ParameterOverride, so both are writable and keep their owner
            var secondDomain = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri) { ShortName = "AOCS" };
            var powerDomain = new DomainOfExpertise(Guid.NewGuid(), this.cache, this.uri) { ShortName = "PWR" };
            this.parameter1.Owner = secondDomain;
            this.parameterOverride.Owner = secondDomain;

            var powerSubscription = new ParameterSubscription(Guid.NewGuid(), this.cache, this.uri) { Owner = powerDomain };
            this.parameter1.ParameterSubscription.Add(powerSubscription);

            this.permissionService.Setup(x => x.CanWrite(this.sub1)).Returns(false);
            this.permissionService.Setup(x => x.CanWrite(this.sub2)).Returns(false);
            this.permissionService.Setup(x => x.CanWrite(powerSubscription)).Returns(false);

            var createdThings = await this.ExecuteDuplicate();

            Assert.That(createdThings.OfType<CDP4Common.DTO.Parameter>().Single().Owner, Is.EqualTo(secondDomain.Iid));
            Assert.That(createdThings.OfType<CDP4Common.DTO.ParameterOverride>().Single().Owner, Is.EqualTo(secondDomain.Iid));
            Assert.That(createdThings.OfType<CDP4Common.DTO.ParameterSubscription>(), Is.Empty);
            Assert.That(createdThings.OfType<CDP4Common.DTO.ParameterSubscriptionValueSet>(), Is.Empty);

            // a subscription that the selected domain already has is the only one that remains
            var selectedDomainSubscription = new ParameterSubscription(Guid.NewGuid(), this.cache, this.uri) { Owner = this.selectedDomain };
            this.parameter1.ParameterSubscription.Add(selectedDomainSubscription);

            createdThings = await this.ExecuteDuplicate();

            var duplicatedSubscription = createdThings.OfType<CDP4Common.DTO.ParameterSubscription>().Single();
            Assert.That(duplicatedSubscription.Owner, Is.EqualTo(this.selectedDomain.Iid));
            Assert.That(createdThings.OfType<CDP4Common.DTO.Parameter>().Single().ParameterSubscription, Is.EqualTo(new[] { duplicatedSubscription.Iid }));
        }

        [Test]
        public async Task VerifyThatTheNameAndShortNameOfTheDuplicateAreSuffixed()
        {
            var createdThings = await this.ExecuteDuplicate();
            var duplicate = createdThings.OfType<CDP4Common.DTO.ElementDefinition>().Single();

            Assert.That(duplicate.Name, Is.EqualTo("the element definition - Duplicate 1"));
            Assert.That(duplicate.ShortName, Is.EqualTo("theElementDefinition_Duplicate1"));

            // the number is raised until the short name is free within the Iteration
            this.elementDef2.ShortName = "theElementDefinition_Duplicate1";

            var secondDuplicate = (await this.ExecuteDuplicate()).OfType<CDP4Common.DTO.ElementDefinition>().Single();

            Assert.That(secondDuplicate.Name, Is.EqualTo("the element definition - Duplicate 2"));
            Assert.That(secondDuplicate.ShortName, Is.EqualTo("theElementDefinition_Duplicate2"));
        }

        [Test]
        public async Task VerifyThatOwnershipIsPreservedWhenTheUserMayWriteEveryThing()
        {
            var createdThings = await this.ExecuteDuplicate();

            Assert.That(createdThings.Count, Is.EqualTo(10));
            Assert.That(createdThings.OfType<CDP4Common.DTO.ParameterSubscription>().Select(x => x.Owner), Is.EqualTo(new[] { this.otherDomain.Iid, this.otherDomain.Iid }));
        }

        [Test]
        public async Task VerifyThatOwnershipIsPreservedWhenNoDomainOfExpertiseIsSelected()
        {
            this.parameter1.Owner = this.otherDomain;
            this.permissionService.Setup(x => x.CanWrite(this.parameter1)).Returns(false);
            this.session.Setup(x => x.QuerySelectedDomainOfExpertise(this.iteration)).Returns((DomainOfExpertise)null);

            var createdThings = await this.ExecuteDuplicate();

            Assert.That(createdThings.OfType<CDP4Common.DTO.Parameter>().Select(x => x.Owner), Is.EqualTo(new[] { this.otherDomain.Iid }));
        }

        private async Task<List<CDP4Common.DTO.Thing>> ExecuteDuplicate()
        {
            OperationContainer operationContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => operationContainer = x).Returns(Task.CompletedTask);

            await new DuplicateElementDefinitionCreator(this.session.Object).Duplicate(this.elementDef1, true);

            return operationContainer.Operations.Where(x => x.OperationKind == OperationKind.Create).Select(x => x.ModifiedThing).ToList();
        }
    }
}
