// -------------------------------------------------------------------------------------------------
// <copyright file="ContextMenuBehavior.cs" company="Starion Group S.A.">
//   Copyright (c) 2015-2018 Starion Group S.A.
// </copyright>
// -------------------------------------------------------------------------------------------------

namespace CDP4Composition
{
    using System;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Input;
    using CDP4Common.CommonData;
    using CDP4Composition.Mvvm;
    using DevExpress.Mvvm.UI.Interactivity;
    using DevExpress.Xpf.Grid;
    using NLog;

    /// <summary>
    /// This behavior creates the context menu when the user right mouse clicks on a row in a <see cref="IBrowserViewModelBase"/>.
    /// Also Initializes the commands of the browser when the user left mouse clicks on a row in a <see cref="IBrowserViewModelBase"/>,
    /// and opens the edit (or else inspect) dialog of a row the user double-clicks.
    /// </summary>
    public class ContextMenuBehavior : Behavior<FrameworkElement>
    {
        /// <summary>
        /// The current logger
        /// </summary>
        private static Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// The on attached event handler
        /// </summary>
        protected override void OnAttached()
        {
            base.OnAttached();

            this.AssociatedObject.MouseRightButtonUp += this.PopulateContextMenu;

            if (this.AssociatedObject is Control control)
            {
                control.MouseDoubleClick += this.OpenSelectedThingDialog;
            }
        }

        /// <summary>
        /// Remove the subscription on detaching
        /// </summary>
        protected override void OnDetaching()
        {
            base.OnDetaching();
            this.AssociatedObject.MouseRightButtonUp -= this.PopulateContextMenu;

            if (this.AssociatedObject is Control control)
            {
                control.MouseDoubleClick -= this.OpenSelectedThingDialog;
            }
        }

        /// <summary>
        /// Event handler for the <see cref="Control.MouseDoubleClick"/> event that opens the edit, or else inspect, dialog of the double-clicked row
        /// </summary>
        /// <param name="sender">the sender of the event</param>
        /// <param name="e">the <see cref="MouseButtonEventArgs"/> associated to the event</param>
        private void OpenSelectedThingDialog(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton != MouseButton.Left || sender is not GridDataControlBase { DataContext: IBrowserViewModelBase<Thing> browser })
                {
                    return;
                }

                var source = e.OriginalSource as DependencyObject;

                // only a row cell that is not being edited, so expand buttons, checkboxes, headers, empty space and inline editors keep their own behaviour
                var isInRowCell = sender switch
                {
                    GridControl { View: TableView { ActiveEditor: null } tableView } => tableView.CalcHitInfo(source).InRowCell,
                    TreeListControl { View: TreeListView { ActiveEditor: null } treeListView } => treeListView.CalcHitInfo(source).InRowCell,
                    _ => false
                };

                if (!isInRowCell)
                {
                    return;
                }

                e.Handled = true;
                browser.OpenSelectedThingDialog();
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "A problem occurred when opening the dialog of the double-clicked row");
            }
        }

        /// <summary>
        /// Event handler for the <see cref="MouseRightButtonUp"/> event
        /// </summary>
        /// <remarks>
        /// Occurs when the right mouse button is released while the mouse pointer is over this element.
        /// </remarks>
        /// <param name="sender">the sender of the event</param>
        /// <param name="e">the <see cref="MouseButtonEventArgs"/> associated to the event</param>
        private void PopulateContextMenu(object sender, MouseButtonEventArgs e)
        {
            try
            {
                var control = sender as GridDataControlBase;
                if (control == null)
                {
                    return;
                }

                var browser = control.DataContext as IBrowserViewModelBase<Thing>;
                if (browser == null)
                {
                    return;
                }

                browser.ComputePermission();
                browser.PopulateContextMenu();
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "A problem occurend when populating the ContextMenu");
            }
        }
    }
}