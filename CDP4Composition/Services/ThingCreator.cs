// -------------------------------------------------------------------------------------------------
// <copyright file="ThingCreator.cs" company="Starion Group S.A.">
//   Copyright (c) 2015-2019 Starion Group S.A.
// </copyright>
// -------------------------------------------------------------------------------------------------

namespace CDP4Composition.Services
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Linq;
    using System.Threading.Tasks;
    using CDP4Common.EngineeringModelData;
    using CDP4Dal.Operations;
    using CDP4Common.SiteDirectoryData;
    using CDP4Dal;
    using NLog;
    
    /// <summary>
    /// The purpose of the <see cref="ThingCreator"/> is to encapsulate create logic for different things
    /// </summary>
    [Export(typeof(IThingCreator))]
    [PartCreationPolicy(CreationPolicy.Shared)]
    public class ThingCreator : IThingCreator
    {
        /// <summary>
        /// The logger for the current class
        /// </summary>
        private static Logger logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Create a new <see cref="Parameter"/>
        /// </summary>
        /// <param name="elementDefinition">
        /// The container <see cref="ElementDefinition"/> of the <see cref="Parameter"/> that is to be created.
        /// </param>
        /// <param name="group">
        /// The <see cref="ParameterGroup"/> that the <see cref="Parameter"/> is to be grouped in.
        /// </param>
        /// <param name="parameterType">
        /// The <see cref="ParameterType"/> that the new <see cref="Parameter"/> references
        /// </param>
        /// <param name="measurementScale">
        /// The <see cref="MeasurementScale"/> that the <see cref="Parameter"/> references in case the <see cref="ParameterType"/> is a <see cref="QuantityKind"/>
        /// </param>
        /// <param name="owner">
        /// The <see cref="DomainOfExpertise"/> that is the owner of the <see cref="Parameter"/> that is to be created.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the current <see cref="Parameter"/> is to be added
        /// </param>
        public async Task CreateParameter(ElementDefinition elementDefinition, ParameterGroup group, ParameterType parameterType, MeasurementScale measurementScale, DomainOfExpertise owner, ISession session)
        {
            if (elementDefinition == null)
            {
                throw new ArgumentNullException(nameof(elementDefinition), "The container ElementDefinition may not be null");
            }

            if (parameterType == null)
            {
                throw new ArgumentNullException(nameof(parameterType), "The ParameterType may not be null");
            }

            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner), "The owner DomainOfExpertise may not be null");
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), "The session may not be null");
            }
            
            var parameter = new Parameter(Guid.NewGuid(), null, null)
                                {
                                    Owner = owner,
                                    ParameterType = parameterType,
                                    Scale = measurementScale,
                                    Group = group
                                };

            var clone = elementDefinition.Clone(false);
            clone.Parameter.Add(parameter);

            var transactionContext = TransactionContextResolver.ResolveContext(elementDefinition);
            var transaction = new ThingTransaction(transactionContext, clone);
            transaction.Create(parameter);

            try
            {
                var operationContainer = transaction.FinalizeTransaction();
                await session.Write(operationContainer);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "The parameter could not be created");
                throw;
            }     
        }

        /// <summary>
        /// Create a new <see cref="UserRuleVerification"/>
        /// </summary>
        /// <param name="ruleVerificationList">
        /// The container <see cref="RuleVerificationList"/> of the <see cref="UserRuleVerification"/> that is to be created.
        /// </param>
        /// <param name="rule">
        /// The <see cref="Rule"/> that the new <see cref="UserRuleVerification"/> references.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the new <see cref="UserRuleVerification"/> is to be added
        /// </param>
        public async Task CreateUserRuleVerification(RuleVerificationList ruleVerificationList, Rule rule, ISession session)
        {
            if (ruleVerificationList == null)
            {
                throw new ArgumentNullException(nameof(ruleVerificationList), "The ruleVerificationList must not be null");
            }

            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule), "The rule must not be null");
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), "The session may not be null");
            }

            var userRuleVerification = new UserRuleVerification(Guid.NewGuid(), null, null)
                                           {
                                               Rule = rule,
                                               IsActive = false,
                                               Status = RuleVerificationStatusKind.NONE
                                           };

            var clone = ruleVerificationList.Clone(false);
            clone.RuleVerification.Add(userRuleVerification);

            var transactionContext = TransactionContextResolver.ResolveContext(ruleVerificationList);
            var transaction = new ThingTransaction(transactionContext, clone);
            transaction.Create(userRuleVerification);

            try
            {
                var operationContainer = transaction.FinalizeTransaction();
                await session.Write(operationContainer);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "The UserRuleVerification could not be created");
                throw;
            }   
        }

        /// <summary>
        /// Create a new <see cref="BuiltInRuleVerification"/>
        /// </summary>
        /// <param name="ruleVerificationList">
        /// The container <see cref="RuleVerificationList"/> of the <see cref="BuiltInRuleVerification"/> that is to be created.
        /// </param>
        /// <param name="name">
        /// The name for the <see cref="BuiltInRuleVerification"/>
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the new <see cref="UserRuleVerification"/> is to be added
        /// </param>
        public async Task CreateBuiltInRuleVerification(RuleVerificationList ruleVerificationList, string name, ISession session)
        {
            if (ruleVerificationList == null)
            {
                throw new ArgumentNullException(nameof(ruleVerificationList), "The ruleVerificationList must not be null");
            }

            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("The name may not be null or empty");
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), "The session may not be null");
            }

            var builtInRuleVerification = new BuiltInRuleVerification(Guid.NewGuid(), null, null)
                {
                    Name = name,
                    IsActive = false,
                    Status = RuleVerificationStatusKind.NONE
                };

            var clone = ruleVerificationList.Clone(false);
            clone.RuleVerification.Add(builtInRuleVerification);

            var transactionContext = TransactionContextResolver.ResolveContext(ruleVerificationList);
            var transaction = new ThingTransaction(transactionContext, clone);
            transaction.Create(builtInRuleVerification);

            try
            {
                var operationContainer = transaction.FinalizeTransaction();
                await session.Write(operationContainer);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "The BuiltInRuleVerification could not be created");
                throw;
            } 
        }

        /// <summary>
        /// Create a new <see cref="ElementUsage"/>
        /// </summary>
        /// <param name="container">
        /// The container <see cref="ElementDefinition"/> of the <see cref="ElementUsage"/> that is to be created.
        /// </param>
        /// <param name="referencedDefinition">
        /// The referenced <see cref="ElementDefinition"/> of the <see cref="ElementUsage"/> that is to be created.
        /// </param>
        /// <param name="owner">
        /// The <see cref="DomainOfExpertise"/> that is the owner of the <see cref="ElementUsage"/> that is to be created.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the current <see cref="Parameter"/> is to be added
        /// </param>
        public Task CreateElementUsage(ElementDefinition container, ElementDefinition referencedDefinition, DomainOfExpertise owner, ISession session) =>
            this.CreateElementUsage(container, referencedDefinition, owner, session, null);

        /// <summary>
        /// Create a new <see cref="ElementUsage"/> that is excluded from the specified <see cref="Option"/>s
        /// </summary>
        /// <param name="container">
        /// The container <see cref="ElementDefinition"/> of the <see cref="ElementUsage"/> that is to be created.
        /// </param>
        /// <param name="referencedDefinition">
        /// The referenced <see cref="ElementDefinition"/> of the <see cref="ElementUsage"/> that is to be created.
        /// </param>
        /// <param name="owner">
        /// The <see cref="DomainOfExpertise"/> that is the owner of the <see cref="ElementUsage"/> that is to be created.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the current <see cref="Parameter"/> is to be added
        /// </param>
        /// <param name="excludedOptions">
        /// The <see cref="Option"/>s the <see cref="ElementUsage"/> is excluded from, or <c>null</c> for none
        /// </param>
        public async Task CreateElementUsage(ElementDefinition container, ElementDefinition referencedDefinition, DomainOfExpertise owner, ISession session, IEnumerable<Option> excludedOptions)
        {
            if (container == null)
            {
                throw new ArgumentNullException(nameof(container), "The container must not be null");
            }

            if (referencedDefinition == null)
            {
                throw new ArgumentNullException(nameof(referencedDefinition), "The referencedDefinition must not be null");
            }

            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner), "The owner must not be null");
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), "The session may not be null");
            }

            var clone = container.Clone(false);
            var usage = new ElementUsage
            {
                Name = referencedDefinition.Name,
                ShortName = referencedDefinition.ShortName,
                Owner = owner,
                ElementDefinition = referencedDefinition
            };

            usage.ExcludeOption.AddRange(excludedOptions ?? Enumerable.Empty<Option>());
            clone.ContainedElement.Add(usage);

            var transactionContext = TransactionContextResolver.ResolveContext(container);
            var transaction = new ThingTransaction(transactionContext, clone);
            transaction.Create(usage);

            try
            {
                var operationContainer = transaction.FinalizeTransaction();
                await session.Write(operationContainer);
            }
            catch (Exception ex)
            {
                logger.Error(ex, "The ElementUsage could not be created");
                throw;
            }
        }

        /// <summary>
        /// Moves an existing <see cref="ElementUsage"/> into another <see cref="ElementDefinition"/>, preserving all of its properties.
        /// </summary>
        /// <param name="elementUsage">
        /// The <see cref="ElementUsage"/> that is to be moved.
        /// </param>
        /// <param name="targetElementDefinition">
        /// The <see cref="ElementDefinition"/> that becomes the new container of the <see cref="ElementUsage"/>.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the move is performed.
        /// </param>
        public Task MoveElementUsage(ElementUsage elementUsage, ElementDefinition targetElementDefinition, ISession session) =>
            this.MoveElementUsage(elementUsage, targetElementDefinition, session, null);

        /// <summary>
        /// Moves an existing <see cref="ElementUsage"/> into another <see cref="ElementDefinition"/> and sets the <see cref="Option"/>s it is excluded from.
        /// </summary>
        /// <param name="elementUsage">
        /// The <see cref="ElementUsage"/> that is to be moved.
        /// </param>
        /// <param name="targetElementDefinition">
        /// The <see cref="ElementDefinition"/> that becomes the new container of the <see cref="ElementUsage"/>.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the move is performed.
        /// </param>
        /// <param name="excludedOptions">
        /// The <see cref="Option"/>s the moved <see cref="ElementUsage"/> is excluded from, or <c>null</c> to keep its current exclusions.
        /// </param>
        /// <exception cref="ArgumentNullException">When <paramref name="elementUsage"/>, <paramref name="targetElementDefinition"/> or <paramref name="session"/> is <c>null</c>.</exception>
        public async Task MoveElementUsage(ElementUsage elementUsage, ElementDefinition targetElementDefinition, ISession session, IEnumerable<Option> excludedOptions)
        {
            if (elementUsage == null)
            {
                throw new ArgumentNullException(nameof(elementUsage), "The elementUsage must not be null");
            }

            if (targetElementDefinition == null)
            {
                throw new ArgumentNullException(nameof(targetElementDefinition), "The targetElementDefinition must not be null");
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), "The session may not be null");
            }

            // re-parent the usage by adding it to the target definition; the same pattern is used to move a Requirement between specifications.
            var transactionContext = TransactionContextResolver.ResolveContext(targetElementDefinition);
            var transaction = new ThingTransaction(transactionContext);

            var usageClone = elementUsage.Clone(false);

            if (excludedOptions != null)
            {
                usageClone.ExcludeOption = excludedOptions.ToList();
            }

            transaction.CreateOrUpdate(usageClone);

            // when the usage stays in its container only its excluded options change
            if (elementUsage.Container != targetElementDefinition)
            {
                var elementDefinitionClone = targetElementDefinition.Clone(false);
                elementDefinitionClone.ContainedElement.Add(usageClone);
                transaction.CreateOrUpdate(elementDefinitionClone);
            }

            try
            {
                await session.Write(transaction.FinalizeTransaction());
            }
            catch (Exception ex)
            {
                logger.Error(ex, "The ElementUsage could not be moved");
                throw;
            }
        }

        /// <summary>
        /// Creates a copy of an existing <see cref="ElementUsage"/> in an <see cref="ElementDefinition"/>, including its aliases, definitions and
        /// hyperlinks but without its contained <see cref="ParameterOverride"/>s.
        /// </summary>
        /// <param name="elementUsage">
        /// The <see cref="ElementUsage"/> that is to be copied.
        /// </param>
        /// <param name="targetElementDefinition">
        /// The <see cref="ElementDefinition"/> that contains the copy.
        /// </param>
        /// <param name="owner">
        /// The <see cref="DomainOfExpertise"/> that owns the copy.
        /// </param>
        /// <param name="session">
        /// The <see cref="ISession"/> in which the copy is created.
        /// </param>
        /// <param name="excludedOptions">
        /// The <see cref="Option"/>s the copy is excluded from, or <c>null</c> to take over the exclusions of <paramref name="elementUsage"/>.
        /// </param>
        /// <exception cref="ArgumentNullException">When <paramref name="elementUsage"/>, <paramref name="targetElementDefinition"/>, <paramref name="owner"/> or <paramref name="session"/> is <c>null</c>.</exception>
        public async Task CopyElementUsage(ElementUsage elementUsage, ElementDefinition targetElementDefinition, DomainOfExpertise owner, ISession session, IEnumerable<Option> excludedOptions)
        {
            if (elementUsage == null)
            {
                throw new ArgumentNullException(nameof(elementUsage), "The elementUsage must not be null");
            }

            if (targetElementDefinition == null)
            {
                throw new ArgumentNullException(nameof(targetElementDefinition), "The targetElementDefinition must not be null");
            }

            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner), "The owner must not be null");
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session), "The session may not be null");
            }

            var copy = new ElementUsage
            {
                Name = elementUsage.Name,
                ShortName = GetUniqueShortName(elementUsage.ShortName, targetElementDefinition),
                Owner = owner,
                ElementDefinition = elementUsage.ElementDefinition,
                InterfaceEnd = elementUsage.InterfaceEnd
            };

            copy.Category.AddRange(elementUsage.Category);
            copy.ExcludeOption.AddRange(excludedOptions ?? elementUsage.ExcludeOption);
            copy.Alias.AddRange(elementUsage.Alias.Select(x => x.Clone(true)));
            copy.Definition.AddRange(elementUsage.Definition.Select(x => x.Clone(true)));
            copy.HyperLink.AddRange(elementUsage.HyperLink.Select(x => x.Clone(true)));

            var clone = targetElementDefinition.Clone(false);
            clone.ContainedElement.Add(copy);

            var transaction = new ThingTransaction(TransactionContextResolver.ResolveContext(targetElementDefinition), clone);
            transaction.CopyDeep(copy);

            try
            {
                await session.Write(transaction.FinalizeTransaction());
            }
            catch (Exception ex)
            {
                logger.Error(ex, "The ElementUsage could not be copied");
                throw;
            }
        }

        /// <summary>
        /// Method for creating a <see cref="BinaryRelationship"/> for requirement verification between a <see cref="ParameterOrOverrideBase"/> and a <see cref="RelationalExpression"/>.
        /// </summary>
        /// <param name="session">The <see cref="Session"/> for which the <see cref="BinaryRelationship"/> will be created</param>
        /// <param name="iteration">The <see cref="Iteration"/> for which the  <see cref="BinaryRelationship"/> will be created</param>
        /// <param name="parameter">The <see cref="ParameterOrOverrideBase"/> that acts as the source of the <see cref="BinaryRelationship"/></param>
        /// <param name="relationalExpression">The <see cref="RelationalExpression"/> that acts as the target of the <see cref="BinaryRelationship"/></param>
        /// <returns>An awaitable <see cref="Task"/></returns>
        public async Task CreateBinaryRelationshipForRequirementVerification(ISession session, Iteration iteration, ParameterOrOverrideBase parameter, RelationalExpression relationalExpression)
        {
            session.OpenIterations.TryGetValue(iteration, out var tuple);

            var binaryRelationship = new BinaryRelationship(Guid.NewGuid(), null, null) { Owner = tuple?.Item1 };

            var transaction = new ThingTransaction(TransactionContextResolver.ResolveContext(relationalExpression));

            binaryRelationship.Container = iteration;
            binaryRelationship.Source = parameter;
            binaryRelationship.Target = relationalExpression;

            var iterationClone = iteration.Clone(false);
            iterationClone.Relationship.Add(binaryRelationship);
            transaction.CreateOrUpdate(iterationClone);
            transaction.Create(binaryRelationship);

            try
            {
                var operationContainer = transaction.FinalizeTransaction();
                await session.Write(operationContainer);
            }
            catch (Exception ex)
            {
                LogManager.GetLogger(typeof(Iteration).FullName).Error("The inline update operation failed: {0}", ex.Message);
            }
        }

        /// <summary>
        /// Checks if creating a <see cref="BinaryRelationship"/> for requirement verification is allowed for these two objects
        /// </summary>
        /// <param name="parameter">The <see cref="ParameterOrOverrideBase"/></param>
        /// <param name="relationalExpression">The <see cref="RelationalExpression"/></param>
        /// <returns>True if creation is allowed</returns>
        public bool IsCreateBinaryRelationshipForRequirementVerificationAllowed(ParameterOrOverrideBase parameter, RelationalExpression relationalExpression)
        {
            return (parameter.ParameterType.Iid == relationalExpression.ParameterType.Iid) &&
                   (!(parameter.ParameterType is QuantityKind) || (parameter.Scale == relationalExpression.Scale)) &&
                   !relationalExpression.QueryRelationships
                       .Any(
                           x => x is BinaryRelationship relationship
                                && (relationship.Source.Iid == parameter.Iid));
        }

        /// <summary>
        /// Gets a short-name that no <see cref="ElementUsage"/> contained in <paramref name="container"/> uses yet.
        /// </summary>
        /// <param name="shortName">The preferred short-name.</param>
        /// <param name="container">The <see cref="ElementDefinition"/> that will contain the <see cref="ElementUsage"/>.</param>
        /// <returns><paramref name="shortName"/> when it is free, otherwise <paramref name="shortName"/> followed by the lowest free <c>_n</c> suffix.</returns>
        private static string GetUniqueShortName(string shortName, ElementDefinition container)
        {
            var takenShortNames = container.ContainedElement.Select(x => x.ShortName).ToHashSet();

            return takenShortNames.Contains(shortName)
                ? Enumerable.Range(1, int.MaxValue).Select(index => $"{shortName}_{index}").First(candidate => !takenShortNames.Contains(candidate))
                : shortName;
        }
    }
}
