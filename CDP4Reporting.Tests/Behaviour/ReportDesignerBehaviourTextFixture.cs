// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReportDesignerBehaviourTextFixture.cs" company="Starion Group S.A.">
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

namespace CDP4Reporting.Tests.Behaviour
{
    using System.Collections.Generic;
    using System.Reactive.Concurrency;
    using System.Reflection;
    using System.Threading;

    using CDP4Reporting.Behaviours;

    using DevExpress.Xpf.Ribbon;

    using NUnit.Framework;

    using ReactiveUI;

    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ReportDesignerBehaviourTextFixture
    {
        private ReportDesignerBehaviour reportDesignerBehaviour;

        [SetUp]
        public void SetUp()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            this.reportDesignerBehaviour = new ReportDesignerBehaviour();
        }

        [Test]
        public void VerifyTheDefaultValueOfTheDependencyPropertyContainer()
        {
            Assert.AreEqual("RibbonMergeCategoryName", ReportDesignerBehaviour.RibbonMergeCategoryNameProperty.Name);
        }

        [Test]
        public void VerifyClearCategory()
        {
            var homePage = new RibbonPage { Caption = "Home" };
            var defaultCategory = new RibbonDefaultPageCategory();
            defaultCategory.Pages.Add(homePage);

            var shellRibbon = new RibbonControl();
            shellRibbon.Items.Add(defaultCategory);

            var mergeCategory = new RibbonPageCategory { Name = "ReportingCategory" };

            this.SetBehaviourField("parentRibbon", shellRibbon);
            this.SetBehaviourField("mergeCategory", mergeCategory);
            this.SetBehaviourField("mergedCategories", new List<RibbonPageCategoryBase> { new RibbonPageCategory() });

            Assert.That(this.ClearCategory, Throws.Nothing);

            Assert.That(this.GetBehaviourField("mergedCategories"), Is.Null);
            Assert.That(this.GetBehaviourField("mergeCategory"), Is.Null);
            Assert.That(shellRibbon.SelectedPage, Is.EqualTo(homePage));

            // a repeated unload must not unmerge a second time
            Assert.That(this.ClearCategory, Throws.Nothing);

            // the merge was skipped because the category was not visible yet, so mergedCategories was never assigned
            this.SetBehaviourField("mergeCategory", mergeCategory);

            Assert.That(this.ClearCategory, Throws.Nothing);
            Assert.That(shellRibbon.SelectedPage, Is.EqualTo(homePage));

            // a shell ribbon without a default page must keep a selection it still owns rather than be left with none
            var customCategory = new RibbonPageCategory { Name = "Custom" };
            var customPage = new RibbonPage { Caption = "Custom" };
            customCategory.Pages.Add(customPage);

            var ribbonWithoutDefaultPage = new RibbonControl();
            ribbonWithoutDefaultPage.Items.Add(customCategory);
            ribbonWithoutDefaultPage.SelectedPage = customPage;

            this.SetBehaviourField("parentRibbon", ribbonWithoutDefaultPage);
            this.SetBehaviourField("mergeCategory", mergeCategory);

            Assert.That(this.ClearCategory, Throws.Nothing);
            Assert.That(ribbonWithoutDefaultPage.SelectedPage, Is.EqualTo(customPage));

            // a selection the ribbon no longer owns, such as a page the unmerge above has just removed, must be replaced
            var unmergedCategory = new RibbonPageCategory { Name = "Unmerged" };
            var unmergedPage = new RibbonPage { Caption = "Unmerged" };
            unmergedCategory.Pages.Add(unmergedPage);
            ribbonWithoutDefaultPage.SelectedPage = unmergedPage;

            this.SetBehaviourField("mergeCategory", mergeCategory);

            Assert.That(this.ClearCategory, Throws.Nothing);
            Assert.That(ribbonWithoutDefaultPage.SelectedPage, Is.EqualTo(customPage));
        }

        private void ClearCategory()
        {
            typeof(ReportDesignerBehaviour)
                .GetMethod("ClearCategory", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(this.reportDesignerBehaviour, null);
        }

        private void SetBehaviourField(string name, object value)
        {
            typeof(ReportDesignerBehaviour)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(this.reportDesignerBehaviour, value);
        }

        private object GetBehaviourField(string name)
        {
            return typeof(ReportDesignerBehaviour)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(this.reportDesignerBehaviour);
        }
    }
}
