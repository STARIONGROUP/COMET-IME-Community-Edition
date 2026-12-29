// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScriptPanelViewModelTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2015-2024 Starion Group S.A.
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
    using System.Collections.Generic;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Reactive.Threading.Tasks;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows.Documents;

    using CDP4Composition.Mvvm;

    using CDP4Dal;

    using CDP4Scripting.Helpers;
    using CDP4Scripting.Interfaces;
    using CDP4Scripting.ViewModels;

    using ICSharpCode.AvalonEdit;

    using Moq;

    using NUnit.Framework;

    using ReactiveUI;

    /// <summary>
    /// Suite of test for the <see cref="ScriptPanelViewModel"/> class.
    /// </summary>
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ScriptPanelViewModelTestFixture : DispatcherTestFixture
    {
        private Mock<ScriptPanelViewModel> scriptPanelViewModel;
        private Mock<IScriptingProxy> scriptingProxy;
        private ReactiveList<ISession> openSessions;
        private OutputTerminal outputTerminal;

        [SetUp]
        public void SetUp()
        {
            RxApp.MainThreadScheduler = Scheduler.CurrentThread;

            this.scriptingProxy = new Mock<IScriptingProxy>();
            this.openSessions = new ReactiveList<ISession>();
            var avalonEditor = new TextEditor();
            this.outputTerminal = new OutputTerminal();
            this.scriptPanelViewModel = new Mock<ScriptPanelViewModel>("header", this.scriptingProxy.Object, new CDPMessageBus(), "*.lua", this.openSessions, true);
            this.scriptPanelViewModel.SetupProperty(x => x.AvalonEditor, avalonEditor);
            this.scriptPanelViewModel.SetupProperty(x => x.Caption, "header*");
        }

        [Test]
        public void VerifyThatLoadHighlightingSheetWorks()
        {
            var resourcePath = "CDP4Scripting.Resources.languageNotSupported.xshd";
            this.scriptPanelViewModel.Object.LoadHighlightingSheet(resourcePath);
            Assert.AreEqual(null, this.scriptPanelViewModel.Object.AvalonEditor.SyntaxHighlighting);

            resourcePath = "CDP4Scripting.Resources.SyntaxHighlightingSheets.Python.xshd";
            this.scriptPanelViewModel.Object.LoadHighlightingSheet(resourcePath);
            Assert.AreEqual("Python", this.scriptPanelViewModel.Object.AvalonEditor.SyntaxHighlighting.Name);
        }

        [Test]
        public void VerifyThatCommandsWork()
        {
            Assert.DoesNotThrowAsync(async () => await this.scriptPanelViewModel.Object.ExecuteScriptCommand.Execute());
            Assert.DoesNotThrow(() => this.scriptPanelViewModel.Object.StopScriptCommand.Execute());
            Assert.DoesNotThrow(() => this.scriptPanelViewModel.Object.SaveScriptCommand.Execute());
        }

        [Test]
        public void VerfifyThatClearOutputCommandWorks()
        {
            this.scriptPanelViewModel.Object.OutputTerminal.AppendText("Content of the output");
            Assert.DoesNotThrowAsync(async () => await this.scriptPanelViewModel.Object.ClearOutputCommand.Execute());
            var outputContent = new TextRange(this.scriptPanelViewModel.Object.OutputTerminal.Document.ContentStart, this.scriptPanelViewModel.Object.OutputTerminal.Document.ContentEnd);
            Assert.AreEqual(true, outputContent.IsEmpty);
        }

        [Test]
        public async Task VerifyExecuteAsync()
        {
            Assert.DoesNotThrowAsync(() => this.scriptPanelViewModel.Object.ExecuteAsync("without engine"));

            var engine = new Mock<IScriptEngine>();
            var variables = new List<KeyValuePair<string, dynamic>> { new KeyValuePair<string, dynamic>("a", 2) };
            engine.Setup(x => x.GetVariables()).Returns(variables);

            engine.Setup(x => x.ExecuteAsync("print('engine output')", It.IsAny<CancellationToken>()))
                .Callback(() => engine.Raise(x => x.OutputReceived += null, engine.Object, "engine output"))
                .Returns(Task.CompletedTask);

            engine.Setup(x => x.ExecuteAsync("stopped", It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException());

            var panel = new EngineScriptPanelViewModel(engine.Object, this.scriptingProxy.Object, this.openSessions);

            await panel.ExecuteAsync("print('engine output')");

            var outputContent = new TextRange(panel.OutputTerminal.Document.ContentStart, panel.OutputTerminal.Document.ContentEnd);
            Assert.That(outputContent.Text, Does.Contain("engine output"));
            Assert.That(panel.ScriptVariables, Is.SameAs(variables));

            Assert.ThrowsAsync<OperationCanceledException>(() => panel.ExecuteAsync("stopped"));
            engine.Verify(x => x.GetVariables(), Times.Exactly(2));

            panel.Dispose();
            engine.Raise(x => x.OutputReceived += null, engine.Object, "after dispose");
            outputContent = new TextRange(panel.OutputTerminal.Document.ContentStart, panel.OutputTerminal.Document.ContentEnd);
            Assert.That(outputContent.Text, Does.Not.Contain("after dispose"));
        }

        [Test]
        public void VerifyClearScopeVariables()
        {
            Assert.DoesNotThrow(this.scriptPanelViewModel.Object.ClearScopeVariables);

            var engine = new Mock<IScriptEngine>();
            var variables = new List<KeyValuePair<string, dynamic>>();
            engine.Setup(x => x.GetVariables()).Returns(variables);

            var panel = new EngineScriptPanelViewModel(engine.Object, this.scriptingProxy.Object, this.openSessions);
            panel.ClearScopeVariables();

            engine.Verify(x => x.Reset(), Times.Once);
            Assert.That(panel.ScriptVariables, Is.SameAs(variables));
        }

        [Test]
        public async Task VerifyThatStopScriptCommandCancelsTheRun()
        {
            var engine = new Mock<IScriptEngine>();
            engine.Setup(x => x.GetVariables()).Returns(new List<KeyValuePair<string, dynamic>>());

            var started = new TaskCompletionSource<CancellationToken>();
            var finish = new TaskCompletionSource<bool>();

            engine.Setup(x => x.ExecuteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<string, CancellationToken>((script, token) =>
                {
                    started.SetResult(token);
                    return finish.Task;
                });

            var panel = new EngineScriptPanelViewModel(engine.Object, this.scriptingProxy.Object, this.openSessions);

            var run = panel.ExecuteScriptCommand.Execute().ToTask();
            var runToken = await started.Task;

            Assert.That(panel.IsScriptExecuted, Is.True);
            Assert.That(runToken.IsCancellationRequested, Is.False);

            await panel.StopScriptCommand.Execute();

            Assert.That(runToken.IsCancellationRequested, Is.True);

            finish.SetCanceled();
            await run;

            Assert.That(panel.IsScriptExecuted, Is.False);
        }

        private class EngineScriptPanelViewModel : ScriptPanelViewModel
        {
            public EngineScriptPanelViewModel(IScriptEngine engine, IScriptingProxy scriptingProxy, ReactiveList<ISession> openSessions)
                : base("engine panel", scriptingProxy, new CDPMessageBus(), "*.py", openSessions, true)
            {
                this.AttachEngine(engine);
            }
        }
    }
}
