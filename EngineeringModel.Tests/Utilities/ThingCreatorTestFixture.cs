// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ThingCreatorTestFixture.cs" company="Starion Group S.A.">
//   Copyright (c) 2015 Starion Group S.A.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------



namespace CDP4EngineeringModel.Tests.Utilities
{
    using System;
    using System.Collections.Concurrent;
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

            var keptOption = new Option(Guid.NewGuid(), this.cache, null);
            var newOption = new Option(Guid.NewGuid(), this.cache, null);
            elementUsage.ExcludeOption.Add(keptOption);
            OperationContainer writtenContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => writtenContainer = x).Returns(Task.CompletedTask);

            await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, this.session.Object, null);
            Assert.That(WrittenUsage(writtenContainer).ExcludeOption, Is.EquivalentTo(new[] { keptOption.Iid }));

            await this.thingCreator.MoveElementUsage(elementUsage, targetDefinition, this.session.Object, new[] { newOption });
            Assert.That(WrittenUsage(writtenContainer).ExcludeOption, Is.EquivalentTo(new[] { newOption.Iid }));
            Assert.That(elementUsage.ExcludeOption, Is.EquivalentTo(new[] { keptOption }));

            // a move within the same container only updates the usage
            await this.thingCreator.MoveElementUsage(elementUsage, (ElementDefinition)elementUsage.Container, this.session.Object, new Option[0]);
            Assert.That(WrittenUsage(writtenContainer).ExcludeOption, Is.Empty);
            Assert.That(writtenContainer.Operations.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task VerifyCopyElementUsage()
        {
            var elementUsage = this.SetupElementUsageToRelocate(out var targetDefinition);
            var category = new Category(Guid.NewGuid(), this.cache, null);
            var keptOption = new Option(Guid.NewGuid(), this.cache, null);
            var newOption = new Option(Guid.NewGuid(), this.cache, null);
            var copyOwner = new DomainOfExpertise(Guid.NewGuid(), this.cache, null);
            elementUsage.Category.Add(category);
            elementUsage.ExcludeOption.Add(keptOption);
            elementUsage.InterfaceEnd = InterfaceEndKind.INPUT;
            var alias = new Alias(Guid.NewGuid(), this.cache, null) { Content = "alias" };
            var hyperLink = new HyperLink(Guid.NewGuid(), this.cache, null) { Content = "link" };
            var definition = new Definition(Guid.NewGuid(), this.cache, null) { Content = "definition" };
            var citation = new Citation(Guid.NewGuid(), this.cache, null) { ShortName = "citation", Source = new ReferenceSource(Guid.NewGuid(), this.cache, null) };
            definition.Citation.Add(citation);
            elementUsage.Alias.Add(alias);
            elementUsage.HyperLink.Add(hyperLink);
            elementUsage.Definition.Add(definition);

            OperationContainer writtenContainer = null;
            this.session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Callback<OperationContainer>(x => writtenContainer = x).Returns(Task.CompletedTask);

            await this.thingCreator.CopyElementUsage(elementUsage, targetDefinition, copyOwner, this.session.Object, null);

            var copy = WrittenUsage(writtenContainer);
            var container = writtenContainer.Operations.Select(x => x.ModifiedThing).OfType<CDP4Common.DTO.ElementDefinition>().Single();

            Assert.That(copy.Iid, Is.Not.EqualTo(elementUsage.Iid));
            Assert.That(copy.Name, Is.EqualTo(elementUsage.Name));
            Assert.That(copy.ShortName, Is.EqualTo(elementUsage.ShortName));
            Assert.That(copy.Owner, Is.EqualTo(copyOwner.Iid));
            Assert.That(copy.ElementDefinition, Is.EqualTo(elementUsage.ElementDefinition.Iid));
            Assert.That(copy.InterfaceEnd, Is.EqualTo(InterfaceEndKind.INPUT));
            Assert.That(copy.Category, Is.EquivalentTo(new[] { category.Iid }));
            Assert.That(copy.ExcludeOption, Is.EquivalentTo(new[] { keptOption.Iid }));
            Assert.That(copy.ParameterOverride, Is.Empty);

            var writtenThings = writtenContainer.Operations.Select(x => x.ModifiedThing).ToList();
            var aliasCopy = writtenThings.OfType<CDP4Common.DTO.Alias>().Single();
            var hyperLinkCopy = writtenThings.OfType<CDP4Common.DTO.HyperLink>().Single();
            var definitionCopy = writtenThings.OfType<CDP4Common.DTO.Definition>().Single();
            var citationCopy = writtenThings.OfType<CDP4Common.DTO.Citation>().Single();
            Assert.That(copy.Alias, Is.EquivalentTo(new[] { aliasCopy.Iid }));
            Assert.That(copy.HyperLink, Is.EquivalentTo(new[] { hyperLinkCopy.Iid }));
            Assert.That(copy.Definition, Is.EquivalentTo(new[] { definitionCopy.Iid }));
            Assert.That(definitionCopy.Citation, Is.EquivalentTo(new[] { citationCopy.Iid }));
            Assert.That(new[] { aliasCopy.Content, hyperLinkCopy.Content, definitionCopy.Content, citationCopy.ShortName }, Is.EqualTo(new[] { "alias", "link", "definition", "citation" }));
            Assert.That(new[] { aliasCopy.Iid, hyperLinkCopy.Iid, definitionCopy.Iid, citationCopy.Iid }, Has.None.AnyOf(alias.Iid, hyperLink.Iid, definition.Iid, citation.Iid));
            Assert.That(elementUsage.Definition, Is.EquivalentTo(new[] { definition }));
            Assert.That(container.Iid, Is.EqualTo(targetDefinition.Iid));
            Assert.That(container.ContainedElement, Does.Contain(copy.Iid));

            await this.thingCreator.CopyElementUsage(elementUsage, targetDefinition, copyOwner, this.session.Object, new[] { newOption });
            Assert.That(WrittenUsage(writtenContainer).ExcludeOption, Is.EquivalentTo(new[] { newOption.Iid }));

            var sourceDefinition = (ElementDefinition)elementUsage.Container;
            sourceDefinition.ContainedElement.Add(new ElementUsage(Guid.NewGuid(), this.cache, null) { ShortName = "usage_1" });
            await this.thingCreator.CopyElementUsage(elementUsage, sourceDefinition, copyOwner, this.session.Object, null);
            Assert.That(WrittenUsage(writtenContainer).ShortName, Is.EqualTo("usage_2"));
            Assert.That(WrittenUsage(writtenContainer).Name, Is.EqualTo("usage_1"));

            await this.thingCreator.CopyElementUsage(elementUsage, targetDefinition, copyOwner, this.session.Object, null);
            Assert.That(WrittenUsage(writtenContainer).Name, Is.EqualTo("usage"));

            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CopyElementUsage(null, targetDefinition, copyOwner, this.session.Object, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CopyElementUsage(elementUsage, null, copyOwner, this.session.Object, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CopyElementUsage(elementUsage, targetDefinition, null, this.session.Object, null));
            Assert.ThrowsAsync<ArgumentNullException>(async () => await this.thingCreator.CopyElementUsage(elementUsage, targetDefinition, copyOwner, null, null));
            Assert.ThrowsAsync<Exception>(async () => await this.thingCreator.CopyElementUsage(elementUsage, targetDefinition, copyOwner, this.sessionThatThrowsException.Object, null));
        }

        private static CDP4Common.DTO.ElementUsage WrittenUsage(OperationContainer operationContainer) =>
            operationContainer.Operations.Select(x => x.ModifiedThing).OfType<CDP4Common.DTO.ElementUsage>().Single();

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
