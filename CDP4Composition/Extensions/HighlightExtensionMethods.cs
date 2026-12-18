﻿// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HighlightExtensionMethods.cs" company="Starion Group S.A.">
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

namespace CDP4Composition.Extensions
{
    using System.Collections.Generic;
    using System.Linq;

    using CDP4Common.CommonData;

    using CDP4Composition.Events;

    using CDP4Dal;

    /// <summary>
    /// Extension methods that raise the cross-panel row highlighting, so every panel that lets a user jump from one
    /// <see cref="Thing"/> to the rows that stand for it elsewhere does so in exactly the same way.
    /// </summary>
    public static class HighlightExtensionMethods
    {
        /// <summary>
        /// Highlights the rows that stand for the supplied <see cref="Thing"/>s in every open panel, clearing any
        /// highlighting that is still on screen first.
        /// </summary>
        /// <param name="messageBus">The <see cref="ICDPMessageBus"/> the events are raised on.</param>
        /// <param name="things">The <see cref="Thing"/>s to highlight; nulls are ignored.</param>
        /// <remarks>
        /// Both the <see cref="Thing"/>-keyed and the null channel are used: a row subscribes on its own
        /// <see cref="Thing"/>, while panels that listen for any highlight subscribe on the null channel.
        /// </remarks>
        public static void Highlight(this ICDPMessageBus messageBus, params Thing[] things)
        {
            messageBus.Highlight((IEnumerable<Thing>)things);
        }

        /// <summary>
        /// Highlights the rows that stand for the supplied <see cref="Thing"/>s in every open panel, clearing any
        /// highlighting that is still on screen first.
        /// </summary>
        /// <param name="messageBus">The <see cref="ICDPMessageBus"/> the events are raised on.</param>
        /// <param name="things">The <see cref="Thing"/>s to highlight; nulls are ignored.</param>
        public static void Highlight(this ICDPMessageBus messageBus, IEnumerable<Thing> things)
        {
            messageBus.SendMessage(new CancelHighlightEvent());

            foreach (var thing in things.Where(thing => thing != null))
            {
                messageBus.SendMessage(new HighlightEvent(thing), thing);
                messageBus.SendMessage(new HighlightEvent(thing), null);
            }
        }
    }
}
