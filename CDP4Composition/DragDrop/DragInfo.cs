// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DragInfo.cs" company="Starion Group S.A.">
//   Copyright (c) 2015 Starion Group S.A.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CDP4Composition.DragDrop
{
    using System;
    using System.Collections;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Input;

    using DevExpress.Xpf.Grid;

    using NLog;

    /// <summary>
    /// The purpose of the <see cref="DragInfo"/> class is to carry information about a drag operation
    /// </summary>
    public class DragInfo : IDragInfo
    {
        /// <summary>
        /// The current logger
        /// </summary>
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Initializes a new instance of the <see cref="DragInfo"/> class.
        /// </summary>
        /// <param name="sender">
        /// The sender of the mouse event that initiated the drag.
        /// </param>
        /// <param name="e">
        /// The mouse event that initiated the drag.
        /// </param>
        public DragInfo(object sender, MouseButtonEventArgs e)
        {
            this.DragStartPosition = e.GetPosition(null);
            this.Effects = DragDropEffects.None;
            this.MouseButton = e.ChangedButton;
            this.VisualSource = sender as UIElement;

            var control = sender as Control;            
            if (control != null)
            {
                if (SelectionHelper.IsMultiSelectEnabled(control))
                {
                    var selectedItems = SelectionHelper.GetSelectedItems(control);
                    if (selectedItems.Count > 1)
                    {
                        this.IsMultiSelect = true;
                        this.Payload = selectedItems;
                    }
                    else
                    {
                        this.IsMultiSelect = false;
                        foreach (var selectedItem in selectedItems)
                        {
                            this.Payload = selectedItem;
                        }
                    }
                }
                else
                {
                    this.IsMultiSelect = false;
                    this.Payload = SelectionHelper.GetSelectedItem(control);
                }
            }

            // DevExpress grids may not have updated their selection yet when this mouse-down is handled, so the selection
            // can still hold the previously selected row: drag the row under the mouse unless it is part of the selection
            if (sender is DataControlBase dataControl
                && GetRowUnderMouse(dataControl, e) is { } rowUnderMouse
                && !Equals(this.Payload, rowUnderMouse)
                && !(this.IsMultiSelect && ((IList)this.Payload).Contains(rowUnderMouse)))
            {
                this.IsMultiSelect = false;
                this.Payload = rowUnderMouse;
            }
        }

        /// <summary>
        /// Gets the row of a <see cref="DataControlBase"/> that is under the mouse
        /// </summary>
        /// <param name="dataControl">The <see cref="DataControlBase"/></param>
        /// <param name="e">The mouse event</param>
        /// <returns>The row under the mouse, or null when the mouse is not over a row</returns>
        private static object GetRowUnderMouse(DataControlBase dataControl, MouseButtonEventArgs e)
        {
            try
            {
                IDataViewHitInfo hitInfo = dataControl switch
                {
                    TreeListControl { View: { } treeListView } => treeListView.CalcHitInfo(e.GetPosition(treeListView)),
                    GridControl { View: TreeListView treeListView } => treeListView.CalcHitInfo(e.GetPosition(treeListView)),
                    GridControl { View: TableView tableView } => tableView.CalcHitInfo(e.GetPosition(tableView)),
                    _ => null
                };

                return hitInfo is { InRow: true } ? dataControl.GetRow(hitInfo.RowHandle) : null;
            }
            catch (NullReferenceException ex)
            {
                // Same guard as in DropInfo: when the hit test fails, fall back to the current selection
                Logger.Debug(ex);
                return null;
            }
        }

        /// <summary>
        /// Gets a value indicating whether the Payload is a the result of a Multi-Select or a Single-Select enabled control
        /// </summary>
        public bool IsMultiSelect { get; private set; }

        /// <summary>
        /// Gets or sets the data that is being dragged
        /// </summary>
        public object Payload { get; set; }

        /// <summary>
        /// Gets or sets the allowed effects for the drag.
        /// </summary>
        /// <remarks>
        /// The <see cref="Effects"/> property must be set to a value other than <see cref="DragDropEffects.None"/> by a drag handler in order 
        /// for a drag to start.
        /// </remarks>
        public DragDropEffects Effects { get; set; }

        /// <summary>
        /// Gets the mouse button that initiated the drag.
        /// </summary>
        public MouseButton MouseButton { get; private set; }

        /// <summary>
        /// Gets the position of the mouse-click that initiated the drag, relative to <see cref="VisualSource"/>.
        /// </summary>
        public Point DragStartPosition { get; private set; }

        /// <summary>
        /// Gets the control that initiated the drag.
        /// </summary>
        public UIElement VisualSource { get; private set; }
    }
}
