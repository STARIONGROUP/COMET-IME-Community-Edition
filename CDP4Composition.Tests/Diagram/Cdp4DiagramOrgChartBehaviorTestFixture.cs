// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Cdp4DiagramOrgChartBehaviorTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2026 Starion Group S.A.
//
//    Author: Sam Gerené, Alex Vorobiev, Alexander van Delft, Nathanael Smiechowski, Antoine Théate, Omar Elebiary
//
//    This file is part of COMET-IME Community Edition.
//    The COMET-IME Community Edition is the Starion Concurrent Design Desktop Application and Excel Integration
//    compliant with ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The COMET-IME Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or any later version.
//
//    The COMET-IME Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//    GNU Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program. If not, see http://www.gnu.org/licenses/.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CDP4Composition.Tests.Diagram
{
    using System.Collections.Generic;
    using System.Reflection;
    using System.Threading;

    using CDP4Common.DiagramData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using CDP4CommonView.Diagram;

    using CDP4Composition.Diagram;
    using CDP4Composition.DragDrop;
    using CDP4Composition.Services;

    using CDP4Dal;

    using DevExpress.Xpf.Diagram;
    using DevExpress.Xpf.Ribbon;

    using CommonServiceLocator;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="Cdp4DiagramOrgChartBehavior"/> class
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class Cdp4DiagramOrgChartBehaviorTestFixture
    {
        private DiagramContentItem diagramContentItem;
        private DiagramObject diagramObject;
        private ElementDefinition elementDefinition;
        private Parameter parameter1;
        private Parameter parameter2;
        private ISession session;
        private Cdp4DiagramOrgChartBehavior cdp4DiagramOrgChartBehavior;
        private Mock<IServiceLocator> serviceLocator;
        private Mock<IDropTarget> dropTarget;
        private Mock<IIDropTarget> iDropTarget;
        private Mock<IDiagramDropInfo> diagramDropInfo;
        private DiagramControl diagramControl;

        [SetUp]
        public void SetUp()
        {
            this.serviceLocator = new Mock<IServiceLocator>();
            ServiceLocator.SetLocatorProvider(() => this.serviceLocator.Object);
            this.serviceLocator.Setup(x => x.GetInstance<IThingCreator>()).Returns(Mock.Of<IThingCreator>());

            this.diagramControl = new DiagramControl();

            this.elementDefinition = new ElementDefinition();
            this.parameter1 = new Parameter { ParameterType = new SimpleQuantityKind() };
            this.parameter2 = new Parameter { ParameterType = new SimpleQuantityKind() };
            this.elementDefinition.Parameter.Add(this.parameter1);
            this.elementDefinition.Parameter.Add(this.parameter2);

            this.diagramObject = new DiagramObject
            {
                DepictedThing = this.elementDefinition
            };

            this.session = Mock.Of<ISession>();

            this.diagramContentItem = new DiagramContentItem();

            this.cdp4DiagramOrgChartBehavior = new Cdp4DiagramOrgChartBehavior();

            this.diagramDropInfo = new Mock<IDiagramDropInfo>();
            this.dropTarget = new Mock<IDropTarget>();
            this.iDropTarget = new Mock<IIDropTarget>();
            this.iDropTarget.Setup(x => x.DropTarget).Returns(this.dropTarget.Object);
        }

        [Test]
        public void VerifyThatHandleDropWorksForHandledIDropTarget()
        {
            this.diagramContentItem.Content = this.dropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(true);

            Assert.IsTrue(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDropWorksForUnhandledIDropTarget()
        {
            this.diagramContentItem.Content = this.dropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(false);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDropWorksForHandledIIDropTarget()
        {
            this.diagramContentItem.Content = this.iDropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(true);

            Assert.IsTrue(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDropWorksForUnhandledIIDropTarget()
        {
            this.diagramContentItem.Content = this.iDropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(false);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDropWorksForUnsupportedObject()
        {
            this.diagramContentItem.Content = "";
            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Never);
        }

        [Test]
        public void VerifyThatHandleDropWorksForDiagramControl()
        {
            this.diagramControl.DataContext = this.dropTarget.Object;
            this.cdp4DiagramOrgChartBehavior.Attach(this.diagramControl);
            this.diagramDropInfo.Setup(x => x.Handled).Returns(true);

            Assert.IsTrue(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDropWorksForDiagramControlWithUnhandledEvent()
        {
            this.diagramControl.DataContext = this.dropTarget.Object;
            this.cdp4DiagramOrgChartBehavior.Attach(this.diagramControl);
            this.diagramDropInfo.Setup(x => x.Handled).Returns(false);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDropWorksForDiagramControlWithUnsupportedDataContext()
        {
            this.diagramControl.DataContext = "";
            this.cdp4DiagramOrgChartBehavior.Attach(this.diagramControl);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDrop(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.Drop(this.diagramDropInfo.Object), Times.Never);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForHandledIDropTarget()
        {
            this.diagramContentItem.Content = this.dropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(true);

            Assert.IsTrue(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForUnhandledIDropTarget()
        {
            this.diagramContentItem.Content = this.dropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(false);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForHandledIIDropTarget()
        {
            this.diagramContentItem.Content = this.iDropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(true);

            Assert.IsTrue(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForUnhandledIIDropTarget()
        {
            this.diagramContentItem.Content = this.iDropTarget.Object;
            this.diagramDropInfo.Setup(x => x.Handled).Returns(false);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForUnsupportedObject()
        {
            this.diagramContentItem.Content = "";
            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Never);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForDiagramControl()
        {
            this.diagramControl.DataContext = this.dropTarget.Object;
            this.cdp4DiagramOrgChartBehavior.Attach(this.diagramControl);
            this.diagramDropInfo.Setup(x => x.Handled).Returns(true);

            Assert.IsTrue(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForDiagramControlWithUnhandledEvent()
        {
            this.diagramControl.DataContext = this.dropTarget.Object;
            this.cdp4DiagramOrgChartBehavior.Attach(this.diagramControl);
            this.diagramDropInfo.Setup(x => x.Handled).Returns(false);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Once);
        }

        [Test]
        public void VerifyThatHandleDragOverWorksForDiagramControlWithUnsupportedDataContext()
        {
            this.diagramControl.DataContext = "";
            this.cdp4DiagramOrgChartBehavior.Attach(this.diagramControl);

            Assert.IsFalse(this.cdp4DiagramOrgChartBehavior.HandleDragOver(this.diagramContentItem, this.diagramDropInfo.Object));

            this.dropTarget.Verify(x => x.DragOver(this.diagramDropInfo.Object), Times.Never);
        }

        [Test]
        public void VerifyClearCategory()
        {
            var homePage = new RibbonPage { Caption = "Home" };
            var defaultCategory = new RibbonDefaultPageCategory();
            defaultCategory.Pages.Add(homePage);

            var shellRibbon = new RibbonControl();
            shellRibbon.Items.Add(defaultCategory);

            var mergeCategory = new RibbonPageCategory { Name = "DiagramCategory" };

            this.SetBehaviorField("parentRibbon", shellRibbon);
            this.SetBehaviorField("mergeCategory", mergeCategory);
            this.SetBehaviorField("mergedCategories", new List<RibbonPageCategoryBase> { new RibbonPageCategory() });

            Assert.That(this.ClearCategory, Throws.Nothing);

            Assert.That(this.GetBehaviorField("mergedCategories"), Is.Null);
            Assert.That(this.GetBehaviorField("mergeCategory"), Is.Null);
            Assert.That(shellRibbon.SelectedPage, Is.EqualTo(homePage));

            // a repeated unload must not unmerge a second time
            Assert.That(this.ClearCategory, Throws.Nothing);

            // the merge was skipped because the category was not visible yet, so mergedCategories was never assigned
            this.SetBehaviorField("mergeCategory", mergeCategory);

            Assert.That(this.ClearCategory, Throws.Nothing);
            Assert.That(shellRibbon.SelectedPage, Is.EqualTo(homePage));

            // a shell ribbon without a default page must keep a selection it still owns rather than be left with none
            var customCategory = new RibbonPageCategory { Name = "Custom" };
            var customPage = new RibbonPage { Caption = "Custom" };
            customCategory.Pages.Add(customPage);

            var ribbonWithoutDefaultPage = new RibbonControl();
            ribbonWithoutDefaultPage.Items.Add(customCategory);
            ribbonWithoutDefaultPage.SelectedPage = customPage;

            this.SetBehaviorField("parentRibbon", ribbonWithoutDefaultPage);
            this.SetBehaviorField("mergeCategory", mergeCategory);

            Assert.That(this.ClearCategory, Throws.Nothing);
            Assert.That(ribbonWithoutDefaultPage.SelectedPage, Is.EqualTo(customPage));

            // a selection the ribbon no longer owns, such as a page the unmerge above has just removed, must be replaced
            var unmergedCategory = new RibbonPageCategory { Name = "Unmerged" };
            var unmergedPage = new RibbonPage { Caption = "Unmerged" };
            unmergedCategory.Pages.Add(unmergedPage);
            ribbonWithoutDefaultPage.SelectedPage = unmergedPage;

            this.SetBehaviorField("mergeCategory", mergeCategory);

            Assert.That(this.ClearCategory, Throws.Nothing);
            Assert.That(ribbonWithoutDefaultPage.SelectedPage, Is.EqualTo(customPage));
        }

        private void ClearCategory()
        {
            typeof(Cdp4DiagramOrgChartBehavior)
                .GetMethod("ClearCategory", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(this.cdp4DiagramOrgChartBehavior, null);
        }

        private void SetBehaviorField(string name, object value)
        {
            typeof(Cdp4DiagramOrgChartBehavior)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(this.cdp4DiagramOrgChartBehavior, value);
        }

        private object GetBehaviorField(string name)
        {
            return typeof(Cdp4DiagramOrgChartBehavior)
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(this.cdp4DiagramOrgChartBehavior);
        }
    }
}
