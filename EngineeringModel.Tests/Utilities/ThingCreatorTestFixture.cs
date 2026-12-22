// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ThingCreatorTestFixture.cs" company="Starion Group S.A.">
//   Copyright (c) 2015 Starion Group S.A.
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
    using CDP4Composition.Services;
    using CDP4Dal;
    using CDP4Dal.Operations;
    using Moq;
    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="ThingCreator"/> class
    /// </summary>
    [TestFixture]
    public class ThingCreatorTestFixture
    {
        private Mock<ISession> session;
        private Mock<ISession> sessionThatThrowsException;
        private ThingCreator thingCreator;
        private ConcurrentDictionary<CacheKey, Lazy<Thing>> cache;

        [SetUp]
        public void SetUp()
        {
            this.session = new Mock<ISession>();            
            this.cache = new ConcurrentDictionary<CacheKey, Lazy<Thing>>();
            this.sessionThatThrowsException = new Mock<ISession>();
            this.sessionThatThrowsException.Setup(x => x.Write(It.IsAny<OperationContainer>())).Throws<Exception>();

            this.thingCreator = new ThingCreator();
        }

        [Test]
        public void VerifyThatCreateParameterThrowsExceptionWhenElementDefinitionIsNull()
        {
            var elementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, null);
            var group = new ParameterGroup(Guid.NewGuid(), this.cache, null);
            var parameterType = new BooleanParameterType(Guid.NewGuid(), this.cache, null);
            var scale = new RatioScale(Guid.NewGuid(), this.cache, null);
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);

            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateParameter(null, group, parameterType, scale, domainOfExpertise, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateParameter(elementDefinition, group, null, scale, domainOfExpertise, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateParameter(elementDefinition, group, parameterType, scale, null, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateParameter(elementDefinition, group, parameterType, scale, domainOfExpertise, null));
        }
        
        [Test]
        public async Task VerifyThatCreateParameterWriteExceptionsAreThrown()
        {
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);

            var elementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, null);
            iteration.Element.Add(elementDefinition);

            var parameterType = new BooleanParameterType(Guid.NewGuid(), this.cache, null);
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);

            this.cache.TryAdd(new CacheKey(elementDefinition.Iid, iteration.Iid), new Lazy<Thing>(() => elementDefinition));
            Assert.ThrowsAsync<Exception>(async () => await this.thingCreator.CreateParameter(elementDefinition, null, parameterType, null, domainOfExpertise, this.sessionThatThrowsException.Object));
        }

        [Test]
        public async Task VerifyThatWriteIsExecuted()
        {
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);

            var elementDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, null);
            iteration.Element.Add(elementDefinition);

            var parameterType = new BooleanParameterType();
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);

            this.cache.TryAdd(new CacheKey(elementDefinition.Iid, iteration.Iid), new Lazy<Thing>(() => elementDefinition));
            await this.thingCreator.CreateParameter(elementDefinition, null, parameterType, null, domainOfExpertise, this.session.Object);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));
        }
        
        [Test]
        public void VerifyThatArgumentNullExceptionsAreThrowForCreateUserRuleVerification()
        {
            var binaryRelationshipRule = new BinaryRelationshipRule(Guid.NewGuid(), this.cache, null);
            var ruleVerificationList = new RuleVerificationList(Guid.NewGuid(), this.cache, null);

            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateUserRuleVerification(null, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateUserRuleVerification(ruleVerificationList, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateUserRuleVerification(ruleVerificationList, binaryRelationshipRule, null));
        }
        
        [Test]
        public async Task VerifyThatCreateUserRuleVerificationExecutesWrite()
        {
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);
            var ruleVerificationList = new RuleVerificationList(Guid.NewGuid(), this.cache, null);
            iteration.RuleVerificationList.Add(ruleVerificationList);

            var binaryRelationshipRule = new BinaryRelationshipRule(Guid.NewGuid(), this.cache, null);

            await this.thingCreator.CreateUserRuleVerification(ruleVerificationList, binaryRelationshipRule, this.session.Object);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));
        }

        [Test]
        public  void VerifyThatCreateUserRuleVerificationExecutesWriteSessionThrowsException()
        {
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);
            var ruleVerificationList = new RuleVerificationList(Guid.NewGuid(), this.cache, null);
            iteration.RuleVerificationList.Add(ruleVerificationList);

            var binaryRelationshipRule = new BinaryRelationshipRule(Guid.NewGuid(), this.cache, null);

            Assert.ThrowsAsync<Exception>(async() => await this.thingCreator.CreateUserRuleVerification(ruleVerificationList, binaryRelationshipRule, this.sessionThatThrowsException.Object));
        }

        [Test]
        public async Task VerifyThatArgumentNullExceptionsAreThrowForCreateBuiltInRuleVerificationWhenRuleNull()
        {
            var ruleVerificationList = new RuleVerificationList(Guid.NewGuid(), this.cache, null);
            var binaryRelationshipRule = new BinaryRelationshipRule(Guid.NewGuid(), this.cache, null);
            
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateBuiltInRuleVerification(null, null, null));
            Assert.ThrowsAsync<ArgumentException>(async () => await this.thingCreator.CreateBuiltInRuleVerification(ruleVerificationList, null, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateBuiltInRuleVerification(ruleVerificationList, "test", null));
        }
        
        [Test]
        public async Task VerifyThatCreateBuiltInRuleVerificationExecutesWrite()
        {
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);
            var ruleVerificationList = new RuleVerificationList(Guid.NewGuid(), this.cache, null);
            iteration.RuleVerificationList.Add(ruleVerificationList);

            await this.thingCreator.CreateBuiltInRuleVerification(ruleVerificationList, "testrule", this.session.Object);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));
        }

        [Test]
        public void VerifyThatCreateBuiltInRuleVerificationExecutesWriteSessionException()
        {
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);
            var ruleVerificationList = new RuleVerificationList(Guid.NewGuid(), this.cache, null);
            iteration.RuleVerificationList.Add(ruleVerificationList);

            Assert.ThrowsAsync<Exception>(async () => await this.thingCreator.CreateBuiltInRuleVerification(ruleVerificationList, "testrule", this.sessionThatThrowsException.Object));
        }

        [Test]
        public async Task VerifyThatCreateElementUsageExecutesWrite()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);

            var elementDefinitionA = new ElementDefinition(Guid.NewGuid(), this.cache, null);
            var elementDefinitionB = new ElementDefinition(Guid.NewGuid(), this.cache, null);

            iteration.Element.Add(elementDefinitionA);
            iteration.Element.Add(elementDefinitionB);

            await this.thingCreator.CreateElementUsage(elementDefinitionA, elementDefinitionB, domainOfExpertise, this.session.Object);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));

            var excludedOption = new Option(Guid.NewGuid(), this.cache, null);
            iteration.Option.Add(excludedOption);
            OperationContainer writtenContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => writtenContainer = x).Returns(Task.CompletedTask);

            await this.thingCreator.CreateElementUsage(elementDefinitionA, elementDefinitionB, domainOfExpertise, this.session.Object, new[] { excludedOption });

            var createdUsage = writtenContainer.Operations.Select(x => x.ModifiedThing).OfType<CDP4Common.DTO.ElementUsage>().Single();
            Assert.That(createdUsage.ExcludeOption, Is.EquivalentTo(new[] { excludedOption.Iid }));
        }
        
        [Test]
        public void VerifyThatArgumentNullExceptionsAreThrowOnCreateElementUsage()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);

            var elementDefinitionA = new ElementDefinition(Guid.NewGuid(), this.cache, null);
            var elementDefinitionB = new ElementDefinition(Guid.NewGuid(), this.cache, null);

            iteration.Element.Add(elementDefinitionA);
            iteration.Element.Add(elementDefinitionB);

            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateElementUsage(null, elementDefinitionB, domainOfExpertise, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateElementUsage(elementDefinitionA, null, domainOfExpertise, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateElementUsage(elementDefinitionA, elementDefinitionB, null, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CreateElementUsage(elementDefinitionA, elementDefinitionB, domainOfExpertise, null));
        }

        [Test]
        public void VerifyThatExceptionIsThrownWhenCreateElementUsageFails()
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);

            var elementDefinitionA = new ElementDefinition(Guid.NewGuid(), this.cache, null);
            var elementDefinitionB = new ElementDefinition(Guid.NewGuid(), this.cache, null);

            iteration.Element.Add(elementDefinitionA);
            iteration.Element.Add(elementDefinitionB);

            Assert.ThrowsAsync<Exception>(async () => await this.thingCreator.CreateElementUsage(elementDefinitionA, elementDefinitionB, domainOfExpertise, this.sessionThatThrowsException.Object));
        }

        [Test]
        public async Task VerifyThatMoveElementUsageExecutesWrite()
        {
            var elementUsage = this.SetupElementUsageToRelocate(out var targetDefinition);

            await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, this.session.Object);

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()));
        }

        [Test]
        public async Task VerifyThatMoveElementUsageSetsExcludedOptions()
        {
            var elementUsage = this.SetupElementUsageToRelocate(out var targetDefinition);
            var keptOption = new Option(Guid.NewGuid(), null, null);
            var includedOption = new Option(Guid.NewGuid(), null, null);
            elementUsage.ExcludeOption.AddRange(new[] { keptOption, includedOption });

            var writtenExclusions = new List<List<Guid>>();

            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(container => writtenExclusions.Add(
                    container.Operations.Select(x => x.ModifiedThing).OfType<CDP4Common.DTO.ElementUsage>().Single().ExcludeOption.ToList()))
                .Returns(Task.CompletedTask);

            await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, this.session.Object, new[] { keptOption });
            await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, this.session.Object, null);

            Assert.That(writtenExclusions[0], Is.EquivalentTo(new[] { keptOption.Iid }));
            Assert.That(writtenExclusions[1], Is.EquivalentTo(new[] { keptOption.Iid, includedOption.Iid }));
            Assert.That(elementUsage.ExcludeOption, Is.EquivalentTo(new[] { keptOption, includedOption }));
        }

        [Test]
        public void VerifyThatArgumentNullExceptionsAreThrownOnMoveElementUsage()
        {
            var elementUsage = this.SetupElementUsageToRelocate(out var targetDefinition);

            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.MoveElementUsage(null, targetDefinition, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.MoveElementUsage(elementUsage, null, this.session.Object));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, null));
        }

        [Test]
        public void VerifyThatExceptionIsThrownWhenMoveElementUsageFails()
        {
            var elementUsage = this.SetupElementUsageToRelocate(out var targetDefinition);

            Assert.ThrowsAsync<Exception>(async () => await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, this.sessionThatThrowsException.Object));
        }

        /// <summary>
        /// Builds a model with a source and a target <see cref="ElementDefinition"/> and an <see cref="ElementUsage"/> contained by
        /// the source that references a third <see cref="ElementDefinition"/>.
        /// </summary>
        /// <param name="targetDefinition">The target <see cref="ElementDefinition"/> to move the usage into.</param>
        /// <returns>The <see cref="ElementUsage"/> to relocate.</returns>
        private ElementUsage SetupElementUsageToRelocate(out ElementDefinition targetDefinition)
        {
            var domainOfExpertise = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);
            var engineeringModel = new EngineeringModel(Guid.NewGuid(), this.cache, null);
            var iteration = new Iteration(Guid.NewGuid(), this.cache, null);
            engineeringModel.Iteration.Add(iteration);

            var sourceDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, null) { Owner = domainOfExpertise };
            targetDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, null) { Owner = domainOfExpertise };
            var referencedDefinition = new ElementDefinition(Guid.NewGuid(), this.cache, null) { Owner = domainOfExpertise };

            iteration.Element.Add(sourceDefinition);
            iteration.Element.Add(targetDefinition);
            iteration.Element.Add(referencedDefinition);

            var elementUsage = new ElementUsage(Guid.NewGuid(), this.cache, null) { Owner = domainOfExpertise, ElementDefinition = referencedDefinition, Name = "usage", ShortName = "usage" };
            sourceDefinition.ContainedElement.Add(elementUsage);

            // the usage must be cache-resident, as it always is at runtime
            this.cache.TryAdd(new CacheKey(elementUsage.Iid, iteration.Iid), new Lazy<Thing>(() => elementUsage));

            return elementUsage;
        }
    }
}
