// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IScriptEngine.cs" company="Starion Group S.A.">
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

namespace CDP4Scripting.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Runs the scripts of one script panel and keeps their variables between runs.
    /// </summary>
    public interface IScriptEngine
    {
        /// <summary>
        /// Occurs when a script, or the engine on behalf of a script, writes text to the output, including error messages.
        /// </summary>
        /// <remarks>
        /// The event can be raised on any thread.
        /// </remarks>
        event EventHandler<string> OutputReceived;

        /// <summary>
        /// Executes a script in the variable scope of the engine.
        /// </summary>
        /// <param name="script">The source code of the script.</param>
        /// <param name="cancellationToken">Interrupts the script when cancelled.</param>
        /// <returns>A <see cref="Task"/> that completes when the run has ended; errors raised by the script are reported through <see cref="OutputReceived"/>.</returns>
        /// <exception cref="OperationCanceledException">The script was stopped through <paramref name="cancellationToken"/>.</exception>
        Task ExecuteAsync(string script, CancellationToken cancellationToken);

        /// <summary>
        /// Gets the variables of the scope that are shown to the user, sorted by name.
        /// </summary>
        /// <returns>The name and value of each variable.</returns>
        IList<KeyValuePair<string, dynamic>> GetVariables();

        /// <summary>
        /// Clears all the variables of the scope.
        /// </summary>
        void Reset();
    }
}
