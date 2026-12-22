// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementUsageClipboard.cs" company="Starion Group S.A.">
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

namespace CDP4ProductTree.Utilities
{
    using System;
    using System.Reactive;
    using System.Reactive.Subjects;

    using CDP4Common.EngineeringModelData;

    /// <summary>
    /// A process-wide clipboard that holds the <see cref="ElementUsage"/> that has been cut, so that it can be pasted in any open product tree.
    /// </summary>
    internal static class ElementUsageClipboard
    {
        /// <summary>
        /// Emits when <see cref="CutElementUsage"/> is set
        /// </summary>
        private static readonly Subject<Unit> ChangedSubject = new Subject<Unit>();

        /// <summary>
        /// The cut <see cref="ElementUsage"/>, held weakly so that the model of a closed session can be garbage collected
        /// </summary>
        private static WeakReference<ElementUsage> cutElementUsage = new WeakReference<ElementUsage>(null);

        /// <summary>
        /// Gets an <see cref="IObservable{T}"/> that emits when <see cref="CutElementUsage"/> is set
        /// </summary>
        public static IObservable<Unit> Changed => ChangedSubject;

        /// <summary>
        /// Gets or sets the <see cref="ElementUsage"/> that is moved by the next paste, or <c>null</c> when nothing is cut
        /// </summary>
        public static ElementUsage CutElementUsage
        {
            get => cutElementUsage.TryGetTarget(out var elementUsage) ? elementUsage : null;
            set
            {
                cutElementUsage = new WeakReference<ElementUsage>(value);
                ChangedSubject.OnNext(Unit.Default);
            }
        }
    }
}
