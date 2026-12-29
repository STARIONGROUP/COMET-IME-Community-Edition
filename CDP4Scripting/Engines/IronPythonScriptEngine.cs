// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IronPythonScriptEngine.cs" company="Starion Group S.A.">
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

namespace CDP4Scripting.Engines
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    using CDP4Scripting.Events;
    using CDP4Scripting.Interfaces;
    using CDP4Scripting.ViewModels;

    using IronPython.Hosting;

    using Microsoft.Scripting;
    using Microsoft.Scripting.Hosting;

    /// <summary>
    /// An <see cref="IScriptEngine"/> that runs Python scripts in process on IronPython.
    /// </summary>
    public class IronPythonScriptEngine : IScriptEngine
    {
        /// <summary>
        /// The scope variables to not show in the local variables panel.
        /// </summary>
        private static readonly string[] IgnoredVariables = { "Command", "__builtins__", "__file__", "__name__", "__doc__" };

        /// <summary>
        /// The object that scripts reach through the <see cref="ScriptPanelViewModel.Command"/> variable.
        /// </summary>
        private readonly object command;

        /// <summary>
        /// The IronPython engine.
        /// </summary>
        private readonly ScriptEngine engine;

        /// <summary>
        /// The <see cref="CancellationToken"/> of the current run, checked whenever the script writes output.
        /// </summary>
        private CancellationToken cancellationToken;

        /// <summary>
        /// The scope that holds the variables of the scripts.
        /// </summary>
        private ScriptScope scope;

        /// <summary>
        /// Initializes a new instance of the <see cref="IronPythonScriptEngine"/> class.
        /// </summary>
        /// <param name="command">The object that scripts reach through the <see cref="ScriptPanelViewModel.Command"/> variable.</param>
        public IronPythonScriptEngine(object command)
        {
            this.command = command;

            var runtime = Python.CreateRuntime();
            runtime.LoadAssembly(typeof(string).Assembly);
            runtime.LoadAssembly(typeof(Uri).Assembly);

            runtime.LoadAssembly(typeof(CDP4Common.EngineeringModelData.ActualFiniteState).Assembly);

            var streamWriter = new EventingMemoryStream();
            streamWriter.OnNewText += this.StreamWriter_OnNewText;

            runtime.IO.SetOutput(streamWriter, Encoding.ASCII);

            this.engine = Python.GetEngine(runtime);

            var searchPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var paths = this.engine.GetSearchPaths();
            paths.Add(searchPath);
            this.engine.SetSearchPaths(paths);

            this.Reset();
        }

        /// <summary>
        /// Occurs when a script, or the engine on behalf of a script, writes text to the output, including error messages.
        /// </summary>
        public event EventHandler<string> OutputReceived;

        /// <summary>
        /// Executes a script in the variable scope of the engine, synchronously on the calling thread.
        /// </summary>
        /// <param name="script">The source code of the script.</param>
        /// <param name="cancellationToken">Stops the script the next time it writes output when cancelled.</param>
        /// <returns>A completed <see cref="Task"/>; errors raised by the script are reported through <see cref="OutputReceived"/>.</returns>
        /// <exception cref="OperationCanceledException">The script was stopped through <paramref name="cancellationToken"/>.</exception>
        public Task ExecuteAsync(string script, CancellationToken cancellationToken)
        {
            this.cancellationToken = cancellationToken;

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var source = this.engine.CreateScriptSourceFromString(script, SourceCodeKind.AutoDetect);

                source.Execute(this.scope);
            }
            catch (ThreadAbortException tae)
            {
                // If a ThreadAbortException occured but the user didn't choose to stop the script
                if (!(tae.ExceptionState is KeyboardInterruptException))
                {
                    this.WriteOutput($"\nAn error occured during the execution of the script !\nError: {tae.Message}\n");
                }

                // The abortion of the thread is cancelled to avoid the loss of data, the cancelletation token is checked and will throw an exception to cancel the task properly if necessary
                Thread.ResetAbort();
                this.engine.Runtime.Shutdown();
                cancellationToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                throw new OperationCanceledException(cancellationToken);
            }
            catch (SyntaxErrorException ex)
            {
                this.WriteOutput($"\nAn error occured during the execution of the script !\nError: {ex.Message} : {ex.ErrorCode} : {ex.RawSpan}\n");
            }
            catch (Exception ex)
            {
                this.WriteOutput($"\nAn error occured during the execution of the script !\nError: {ex.Message} : {ex}\n");
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Gets the variables of the scope that are shown to the user, sorted by name.
        /// </summary>
        /// <returns>The name and value of each variable, without <see cref="ScriptPanelViewModel.Command"/> and the Python built-ins.</returns>
        public IList<KeyValuePair<string, dynamic>> GetVariables()
        {
            return this.scope.GetItems()
                .Where(x => !IgnoredVariables.Contains(x.Key))
                .OrderBy(pair => pair.Key)
                .ToList();
        }

        /// <summary>
        /// Replaces the scope by a new one that only holds the <see cref="ScriptPanelViewModel.Command"/> variable.
        /// </summary>
        public void Reset()
        {
            this.scope = this.engine.CreateScope();
            this.scope.SetVariable(ScriptPanelViewModel.Command, this.command);
        }

        /// <summary>
        /// Raises <see cref="OutputReceived"/>.
        /// </summary>
        /// <param name="text">The text to write to the output.</param>
        private void WriteOutput(string text)
        {
            this.OutputReceived?.Invoke(this, text);
        }

        /// <summary>
        /// Forwards the text written by a script to the output, or stops the script when its run is cancelled.
        /// </summary>
        /// <param name="sender">The sender of the event.</param>
        /// <param name="e">The text written by the script.</param>
        private void StreamWriter_OnNewText(object sender, string e)
        {
            try
            {
                if (this.cancellationToken.IsCancellationRequested)
                {
                    this.WriteOutput("Script Execution Cancelled");

                    throw new OperationCanceledException(this.cancellationToken);
                }
                else
                {
                    this.WriteOutput(e);
                }
            }
            catch (ThreadAbortException tae)
            {
                // If a ThreadAbortException occured but the user didn't choose to stop the script
                if (!(tae.ExceptionState is KeyboardInterruptException))
                {
                    this.WriteOutput($"\nAn error occured during the execution of the script !\nError: {tae.Message}\n");
                }

                // The abortion of the thread is cancelled to avoid the loss of data, the cancelletation token is checked and will throw an exception to cancel the task properly if necessary
                Thread.ResetAbort();
                this.engine.Runtime.Shutdown();
                this.cancellationToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                throw new OperationCanceledException(this.cancellationToken);
            }
            catch (Exception ex)
            {
                this.WriteOutput($"\nAn error occured during the execution of the script !\nError: {ex.Message}\n");
            }
        }
    }
}
