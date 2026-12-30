// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PythonScriptPanelViewModelTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2025 Starion Group S.A.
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

namespace CDP4Scripting.Tests.ViewModels
{
    using System;
    using System.Linq;
    using System.Reactive.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows.Documents;
    using System.Xml.Xsl;

    using CDP4Composition.Mvvm;
    using CDP4Composition.Navigation;
    using CDP4Composition.Navigation.Interfaces;

    using CDP4Dal;

    using CDP4Scripting.Helpers;
    using CDP4Scripting.Interfaces;
    using CDP4Scripting.ViewModels;

    using ICSharpCode.AvalonEdit;

    using IronPython.Hosting;

    using Microsoft.Scripting;
    using Microsoft.Scripting.Hosting;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <see cref="PythonScriptPanelViewModel"/> class
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class PythonScriptPanelViewModelTestFixture : DispatcherTestFixture
    {
        private PythonScriptPanelViewModel pythonScriptPanelViewModel;
        private Mock<IScriptingProxy> scriptingProxy;
        private ReactiveList<ISession> openSessions;
        private ScriptEngine pythonEngine;
        private ScriptScope scope;
        private CDPMessageBus messageBus;

        [SetUp]
        public void SetUp()
        {
            this.messageBus = new CDPMessageBus();
            this.scriptingProxy = new Mock<IScriptingProxy>();
            this.scriptingProxy.Setup(x => x.ForPanel(It.IsAny<IScriptPanelViewModel>())).Returns(this.scriptingProxy.Object);
            this.openSessions = new ReactiveList<ISession>();
            this.pythonScriptPanelViewModel = new PythonScriptPanelViewModel("python script", this.scriptingProxy.Object, this.messageBus, this.openSessions);

            this.pythonEngine = Python.CreateEngine();
            this.scope = this.pythonEngine.CreateScope();
        }

        [Test]
        public void VerifyThatInitializationWorked()
        {
            Assert.AreEqual("Python", this.pythonScriptPanelViewModel.AvalonEditor.SyntaxHighlighting.Name);
        }

        [Test]
        public async Task VerifyThatPythonCodeCanBeExecuted()
        {
            await this.pythonScriptPanelViewModel.ClearOutputCommand.Execute();
            await this.pythonScriptPanelViewModel.ExecuteAsync("print(\"Hello, world!\")");
            var outputContent = new TextRange(this.pythonScriptPanelViewModel.OutputTerminal.Document.ContentStart, this.pythonScriptPanelViewModel.OutputTerminal.Document.ContentEnd);

            Assert.That(outputContent.Text, Is.EqualTo("Hello, world!\r\n"));

            var command = $"{ScriptPanelViewModel.Command}.Help()";
            Assert.DoesNotThrowAsync(() => this.pythonScriptPanelViewModel.ExecuteAsync(command));
            this.scriptingProxy.Verify(x => x.Help(), Times.Once);
        }

        [Test]
        public void VerifyThatParameterWorks()
        {
            this.pythonEngine = Python.CreateEngine();
            this.scope = this.pythonEngine.CreateScope();

            //warning: if you tab or add space to the python code (to put it in line with C# code).The test will fail (unexpected indent)
            var printHello = @"
def PrintHello(name):
  msg = 'Hello ' + name
  return msg
";

            var source = this.pythonEngine.CreateScriptSourceFromString(printHello, SourceCodeKind.Statements);
            source.Execute(this.scope);

            var fPrintHello = this.scope.GetVariable<Func<string, string>>("PrintHello");
            var result = fPrintHello("Leiden");
            Assert.IsTrue(result == "Hello Leiden");
        }

        [Test]
        public async Task VerifyThatUpdateAndClearScopeVariablesWorks()
        {
            await this.pythonScriptPanelViewModel.ExecuteAsync("a=2");
            await this.pythonScriptPanelViewModel.ExecuteAsync("b=\"hello world\"");

            Assert.That(this.pythonScriptPanelViewModel.ScriptVariables.Count, Is.EqualTo(4));

            var pair = this.pythonScriptPanelViewModel.ScriptVariables.ElementAt(2);
            var key = pair.Key;
            var value = pair.Value;

            Assert.That(key, Is.EqualTo("a"));
            Assert.That(value, Is.EqualTo(2));

            pair = this.pythonScriptPanelViewModel.ScriptVariables.ElementAt(3);
            key = pair.Key;
            value = pair.Value;

            Assert.That(key, Is.EqualTo("b"));
            Assert.That(value, Is.EqualTo("hello world"));

            this.pythonScriptPanelViewModel.ClearScopeVariables();
            Assert.AreEqual(0, this.pythonScriptPanelViewModel.ScriptVariables.Count);
        }

        [Test]
        public async Task VerifyThatConcurrentPanelsKeepTheirOwnOutput()
        {
            var sharedProxy = new ScriptingProxy(new Mock<IThingDialogNavigationService>().Object, new Mock<IPanelNavigationService>().Object, new Mock<IDialogNavigationService>().Object);
            var panelA = new PythonScriptPanelViewModel("panel A", sharedProxy, this.messageBus, this.openSessions);
            var panelB = new PythonScriptPanelViewModel("panel B", sharedProxy, this.messageBus, this.openSessions);
            AppDomain.CurrentDomain.SetData("panelB", panelB);

            // panel B starts a run while the script of panel A is still running, then panel A calls the proxy
            await panelA.ExecuteAsync("from System import AppDomain\nAppDomain.CurrentDomain.GetData('panelB').ExecuteAsync('pass')\nCommand.Help()");

            AppDomain.CurrentDomain.SetData("panelB", null);

            var outputA = new TextRange(panelA.OutputTerminal.Document.ContentStart, panelA.OutputTerminal.Document.ContentEnd).Text;
            var outputB = new TextRange(panelB.OutputTerminal.Document.ContentStart, panelB.OutputTerminal.Document.ContentEnd).Text;

            Assert.That(outputA, Does.Contain("CDP4-COMET Commands"));
            Assert.That(outputB, Does.Not.Contain("CDP4-COMET Commands"));
        }

        [Test]
        public void VerfifyThatShowWhitespacesWorks()
        {
            Assert.That(this.pythonScriptPanelViewModel.IsShowWhitespacesButtonVisible, Is.True);
            Assert.That(this.pythonScriptPanelViewModel.ShowWhitespaces, Is.False);

            Assert.That(this.pythonScriptPanelViewModel.AvalonEditor.Options.ShowTabs, Is.False);
            Assert.That(this.pythonScriptPanelViewModel.AvalonEditor.Options.ShowSpaces, Is.False);

            this.pythonScriptPanelViewModel.ShowWhitespaces = true;

            Assert.That(this.pythonScriptPanelViewModel.AvalonEditor.Options.ShowTabs, Is.True);
            Assert.That(this.pythonScriptPanelViewModel.AvalonEditor.Options.ShowSpaces, Is.True);

            this.pythonScriptPanelViewModel.IsShowWhitespacesButtonVisible = false;

            Assert.That(this.pythonScriptPanelViewModel.ShowWhitespaces, Is.False);

            Assert.That(this.pythonScriptPanelViewModel.AvalonEditor.Options.ShowTabs, Is.False);
            Assert.That(this.pythonScriptPanelViewModel.AvalonEditor.Options.ShowSpaces, Is.False);
        }
    }
}
