// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VandVDescriptionMigrationTestFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Requirements.Tests.Services
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;

    using CDP4Requirements.Rdl;
    using CDP4Requirements.Services;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.Utilities;

    using CDP4Dal;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using CDP4DalCommon.Protocol.Operations;

    using Moq;

    using NUnit.Framework;

    using DTO = CDP4Common.DTO;

    /// <summary>
    /// Suite of tests for the one-off <see cref="VandVDescriptionMigration"/>, to be deleted with it.
    /// </summary>
    [TestFixture]
    public class VandVDescriptionMigrationTestFixture
    {
        private readonly Uri uri = new Uri("http://test.com");

        private CDPMessageBus messageBus;
        private Assembler assembler;
        private Mock<ISession> session;
        private SiteDirectory siteDirectory;
        private SiteReferenceDataLibrary srdl;
        private ModelReferenceDataLibrary mrdl;
        private EngineeringModel model;
        private EngineeringModelSetup modelSetup;
        private Iteration iteration;
        private RequirementsSpecification specification;
        private DomainOfExpertise domain;

        private OperationContainer capturedOperationContainer;
        private Mock<IPermissionService> permissionService;
        private VandVDescriptionMigration migration;

        [SetUp]
        public void SetUp()
        {
            this.messageBus = new CDPMessageBus();
            this.assembler = new Assembler(this.uri, this.messageBus);
            this.session = new Mock<ISession>();

            this.siteDirectory = new SiteDirectory(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.srdl = new SiteReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "SITERDL" };
            this.mrdl = new ModelReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "MRDL", RequiredRdl = this.srdl };
            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "SYS", Name = "System" };

            this.modelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.modelSetup.RequiredRdl.Add(this.mrdl);
            this.siteDirectory.Model.Add(this.modelSetup);
            this.siteDirectory.SiteReferenceDataLibrary.Add(this.srdl);

            this.model = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri) { EngineeringModelSetup = this.modelSetup };
            this.iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri);
            this.model.Iteration.Add(this.iteration);

            this.specification = new RequirementsSpecification(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = "SPEC", Owner = this.domain };
            this.iteration.RequirementsSpecification.Add(this.specification);

            foreach (var definition in VandVRdlManifest.ParameterTypes)
            {
                this.srdl.ParameterType.Add(new TextParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = definition.ShortName, Name = definition.Name, Symbol = definition.ShortName });
            }

            this.RegisterInCache(this.iteration);
            this.RegisterInCache(this.specification);

            this.capturedOperationContainer = null;
            this.session
                .Setup(x => x.Write(It.IsAny<OperationContainer>()))
                .Callback<OperationContainer>(container => this.capturedOperationContainer = container)
                .Returns(Task.CompletedTask);

            this.permissionService = new Mock<IPermissionService>();
            this.permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);
            this.session.Setup(x => x.PermissionService).Returns(this.permissionService.Object);

            this.migration = new VandVDescriptionMigration();
        }

        [Test]
        public void VerifyQueryOutstanding()
        {
            var legacyItem = this.AddRequirement("VNV_1");
            this.AddLegacyValue(legacyItem, VandVParameter.Description, "the legacy description");

            var legacyStep = this.AddRequirement("VNV_1_S01");
            this.AddLegacyValue(legacyStep, VandVParameter.StepAction, "power on the unit");

            var migrated = this.AddRequirement("VNV_2");
            this.SetDescription(migrated, "already in the definition");

            var plain = this.AddRequirement("REQ_1");
            this.AddLegacyValue(plain, VandVParameter.Status, "Planned");

            Assert.Multiple(() =>
            {
                Assert.That(
                    VandVDescriptionMigration.QueryOutstanding(this.iteration).Select(x => x.ShortName),
                    Is.EquivalentTo(new[] { "VNV_1", "VNV_1_S01" }),
                    "a thing already migrated and a thing with no description at all are left alone");

                Assert.That(() => VandVDescriptionMigration.QueryOutstanding(null), Throws.TypeOf<ArgumentNullException>());
            });
        }

        [Test]
        public async Task VerifyThatMigrateMovesEveryDescriptionInOneTransaction()
        {
            var item = this.AddRequirement("VNV_1");
            this.AddLegacyValue(item, VandVParameter.Description, "the legacy description");

            var step = this.AddRequirement("VNV_1_S01");
            this.AddLegacyValue(step, VandVParameter.StepAction, "power on the unit");

            var migrated = await this.migration.MigrateAsync(this.session.Object, this.iteration);

            Assert.That(migrated, Is.EqualTo(2));
            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once, "the whole model is one transaction");

            var definitions = this.capturedOperationContainer.Operations.Select(o => o.ModifiedThing).OfType<DTO.Definition>().ToList();

            Assert.Multiple(() =>
            {
                Assert.That(definitions.Select(x => x.Content), Is.EquivalentTo(new[] { "the legacy description", "power on the unit" }));
                Assert.That(
                    this.capturedOperationContainer.Operations.Count(o => o.OperationKind == OperationKind.Delete && o.ModifiedThing is DTO.SimpleParameterValue),
                    Is.EqualTo(2),
                    "the parameter values are dropped so the two storages cannot contradict each other");
            });
        }

        [Test]
        public async Task VerifyThatMigrateKeepsADefinitionThatIsAlreadyThere()
        {
            var item = this.AddRequirement("VNV_1");
            this.SetDescription(item, "the current description");
            this.AddLegacyValue(item, VandVParameter.Description, "a stale description");

            var migrated = await this.migration.MigrateAsync(this.session.Object, this.iteration);

            Assert.That(migrated, Is.EqualTo(1));

            var written = this.capturedOperationContainer.Operations.Select(o => o.ModifiedThing).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(written.OfType<DTO.Definition>().Any(x => x.Content == "a stale description"), Is.False, "the definition wins, the stale value is only removed");
                Assert.That(this.capturedOperationContainer.Operations.Any(o => o.OperationKind == OperationKind.Delete && o.ModifiedThing is DTO.SimpleParameterValue), Is.True);
            });
        }

        [Test]
        public async Task VerifyThatAnAlreadyMigratedModelIsNotWrittenTo()
        {
            var item = this.AddRequirement("VNV_1");
            this.SetDescription(item, "the current description");

            var migrated = await this.migration.MigrateAsync(this.session.Object, this.iteration);

            Assert.Multiple(() =>
            {
                Assert.That(migrated, Is.EqualTo(0));
                Assert.That(() => this.migration.MigrateAsync(null, this.iteration), Throws.TypeOf<ArgumentNullException>());
            });

            this.session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never, "running it twice writes nothing the second time");
        }

        [Test]
        public async Task VerifyThatOnlyTheThingsTheParticipantMayWriteAreMigrated()
        {
            var own = this.AddRequirement("VNV_1");
            this.AddLegacyValue(own, VandVParameter.Description, "mine to migrate");

            var other = this.AddRequirement("VNV_2");
            this.AddLegacyValue(other, VandVParameter.Description, "another domain's");

            this.permissionService.Setup(x => x.CanWrite(other)).Returns(false);

            var migrated = await this.migration.MigrateAsync(this.session.Object, this.iteration);

            var contents = this.capturedOperationContainer.Operations
                .Select(o => o.ModifiedThing)
                .OfType<DTO.Definition>()
                .Select(x => x.Content)
                .ToList();

            Assert.Multiple(() =>
            {
                Assert.That(migrated, Is.EqualTo(1), "a transaction carrying a thing the participant may not write is rejected whole");
                Assert.That(contents, Is.EqualTo(new[] { "mine to migrate" }));
            });
        }

        [Test]
        public async Task VerifyThatEveryLegacyValueOfOneThingIsRemoved()
        {
            var item = this.AddRequirement("VNV_1");
            this.AddLegacyValue(item, VandVParameter.Description, "the description");
            this.AddLegacyValue(item, VandVParameter.StepAction, "the step action");

            var migrated = await this.migration.MigrateAsync(this.session.Object, this.iteration);

            var deleted = this.capturedOperationContainer.Operations
                .Where(o => o.OperationKind == OperationKind.Delete)
                .Select(o => o.ModifiedThing)
                .OfType<DTO.SimpleParameterValue>()
                .ToList();

            Assert.Multiple(() =>
            {
                Assert.That(migrated, Is.EqualTo(1));
                Assert.That(deleted, Has.Count.EqualTo(2), "a second value left behind would be read by nothing and lost on the next run");
                Assert.That(
                    this.capturedOperationContainer.Operations.Select(o => o.ModifiedThing).OfType<DTO.Definition>().Single().Content,
                    Is.EqualTo("the description"),
                    "the first value wins");
            });
        }

        [Test]
        public void VerifyIsMigratable()
        {
            Assert.That(VandVDescriptionMigration.IsMigratable(this.iteration), Is.True);

            this.iteration.IterationSetup = new IterationSetup(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                FrozenOn = DateTime.UtcNow
            };

            Assert.That(VandVDescriptionMigration.IsMigratable(this.iteration), Is.False, "a write to a frozen iteration is only rejected");
        }

        private void RegisterInCache(Thing thing)
        {
            this.assembler.Cache.TryAdd(new CacheKey(thing.Iid, thing is Iteration ? (Guid?)null : this.iteration.Iid), new Lazy<Thing>(() => thing));
        }

        private Requirement AddRequirement(string shortName)
        {
            var requirement = new Requirement(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = shortName, Name = shortName, Owner = this.domain };
            this.specification.Requirement.Add(requirement);
            this.RegisterInCache(requirement);

            return requirement;
        }

        private void AddLegacyValue(Requirement requirement, string parameterTypeShortName, string value)
        {
            var simpleParameterValue = new SimpleParameterValue(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ParameterType = new TextParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri) { ShortName = parameterTypeShortName, Name = parameterTypeShortName },
                Value = new ValueArray<string>(new[] { value })
            };

            requirement.ParameterValue.Add(simpleParameterValue);
            this.RegisterInCache(simpleParameterValue);
        }

        private void SetDescription(Requirement requirement, string content)
        {
            var definition = new Definition(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                LanguageCode = CultureInfoUtility.DefaultCultureName,
                Content = content
            };

            requirement.Definition.Add(definition);
            this.RegisterInCache(definition);
        }
    }
}
