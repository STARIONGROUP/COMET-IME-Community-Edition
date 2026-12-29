// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SampledFunctionParameterTypeDialogViewModelTestFixture.cs" company="Starion Group S.A.">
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

namespace BasicRdl.Tests.ViewModels.Dialogs
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Reactive.Concurrency;

    using BasicRdl.ViewModels;
    using BasicRdl.ViewModels.Dialogs.Rows;

    using CDP4Common.CommonData;
    using CDP4Common.MetaInfo;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;

    using CDP4Dal;
    using CDP4Dal.DAL;
    using CDP4Dal.Operations;
    using CDP4Dal.Permission;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    [TestFixture]
    public class SampledFunctionParameterTypeDialogViewModelTestFixture
    {
        private Mock<ISession> session;
        private SiteReferenceDataLibrary rdl;
        private SimpleQuantityKind length;
        private SimpleQuantityKind temperature;
        private SampledFunctionParameterTypeDialogViewModel viewModel;

        [SetUp]
        public void SetUp()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            var cache = new ConcurrentDictionary<CacheKey, Lazy<Thing>>();

            var permissionService = new Mock<IPermissionService>();
            permissionService.Setup(x => x.CanRead(It.IsAny<Thing>())).Returns(true);
            permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);

            var dal = new Mock<IDal>();
            dal.Setup(x => x.MetaDataProvider).Returns(new MetaDataProvider());

            var siteDirectory = new SiteDirectory(Guid.NewGuid(), cache, null);
            this.rdl = new SiteReferenceDataLibrary(Guid.NewGuid(), cache, null) { Name = "rdl", ShortName = "rdl" };
            var scale = new RatioScale(Guid.NewGuid(), cache, null) { Name = "scale", ShortName = "s" };
            this.rdl.Scale.Add(scale);
            this.length = new SimpleQuantityKind(Guid.NewGuid(), cache, null) { Name = "length", ShortName = "l", DefaultScale = scale };
            this.length.PossibleScale.Add(scale);
            this.temperature = new SimpleQuantityKind(Guid.NewGuid(), cache, null) { Name = "temperature", ShortName = "T", DefaultScale = scale };
            this.temperature.PossibleScale.Add(scale);
            this.rdl.ParameterType.Add(this.length);
            this.rdl.ParameterType.Add(this.temperature);
            siteDirectory.SiteReferenceDataLibrary.Add(this.rdl);
            cache.TryAdd(new CacheKey(this.rdl.Iid, null), new Lazy<Thing>(() => this.rdl));

            this.session = new Mock<ISession>();
            this.session.Setup(x => x.PermissionService).Returns(permissionService.Object);
            this.session.Setup(x => x.RetrieveSiteDirectory()).Returns(siteDirectory);
            this.session.Setup(x => x.OpenReferenceDataLibraries).Returns(new HashSet<ReferenceDataLibrary>(siteDirectory.SiteReferenceDataLibrary));
            this.session.Setup(x => x.DalVersion).Returns(new Version(1, 1, 0));
            this.session.Setup(x => x.Dal).Returns(dal.Object);
            this.session.Setup(x => x.CDPMessageBus).Returns(new CDPMessageBus());

            var transaction = new ThingTransaction(TransactionContextResolver.ResolveContext(siteDirectory), null);

            this.viewModel = new SampledFunctionParameterTypeDialogViewModel(
                new SampledFunctionParameterType(Guid.NewGuid(), cache, null) { Name = "map", ShortName = "map" },
                transaction,
                this.session.Object,
                true,
                ThingDialogKind.Create,
                new Mock<IThingDialogNavigationService>().Object);
        }

        [Test]
        public void VerifyHasDuplicateParameterType()
        {
            Assert.That(this.viewModel.HasDuplicateParameterType, Is.False);

            var firstAxis = this.AddIndependent(this.length);
            this.AddDependent(this.temperature);

            Assert.That(this.viewModel.HasDuplicateParameterType, Is.False);

            this.AddIndependent(this.length);

            Assert.That(this.viewModel.HasDuplicateParameterType, Is.True);
            Assert.That(this.viewModel.OkCanExecute, Is.True);

            firstAxis.ParameterType = this.temperature;

            Assert.That(this.viewModel.HasDuplicateParameterType, Is.True);

            this.viewModel.IndependentParameterTypes.Remove(firstAxis);

            Assert.That(this.viewModel.HasDuplicateParameterType, Is.False);
        }

        private IndependentParameterTypeAssignmentRowViewModel AddIndependent(ParameterType parameterType)
        {
            var row = new IndependentParameterTypeAssignmentRowViewModel(new IndependentParameterTypeAssignment(), string.Empty, this.session.Object, this.viewModel);
            this.viewModel.IndependentParameterTypes.Add(row);
            row.ParameterType = parameterType;

            return row;
        }

        private void AddDependent(ParameterType parameterType)
        {
            var row = new DependentParameterTypeAssignmentRowViewModel(new DependentParameterTypeAssignment(), this.session.Object, this.viewModel);
            this.viewModel.DependentParameterTypes.Add(row);
            row.ParameterType = parameterType;
        }
    }
}
