//-------------------------------------------------------------------------------------------------
// <copyright file="TestMonitor.xaml.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.Views
{
    using System;
    using System.ComponentModel;
    using System.Windows;
    using System.Windows.Controls;

    using TestRunner.Utilities;
    using System.Windows.Input;

    /// <summary>
    /// Interaction logic for TestMonitor.xaml
    /// </summary>
    public partial class TestMonitor : UserControl
    {
        private string sortProperty;

        private ListSortDirection sortDirection;
        /// <summary>
        /// Register routed event
        /// </summary>
        public static readonly RoutedEvent ViewTestResultsDetailsForTestMonitorEvent = EventManager.RegisterRoutedEvent(
            "ViewTestResultsDetailsForTestMonitor",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(TestMonitor));

        /// <summary>
        /// Initializes a new instance of the TestMonitor class
        /// </summary>
        public TestMonitor()
        {
            this.InitializeComponent();
        }

        /// <summary>
        /// View test results details
        /// </summary>
        public event RoutedEventHandler ViewTestResultsDetailsForTestMonitor
        {
            add { this.AddHandler(ViewTestResultsDetailsForTestMonitorEvent, value); }
            remove { this.RemoveHandler(ViewTestResultsDetailsForTestMonitorEvent, value); }
        }

        /// <summary>
        /// Raise view test results details event
        /// </summary>
        public void RaiseViewTestResultsDetailsForTestMonitorEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(ViewTestResultsDetailsForTestMonitorEvent);
            this.RaiseEvent(newEventArgs);
        }

        /// <summary>
        /// View test results details
        /// </summary>
        /// <param name="sender">Sender object</param>
        /// <param name="e">Executed routed event args</param>
        private void ViewTestResultsDetailsForTestMonitorExecute(object sender, System.Windows.Input.ExecutedRoutedEventArgs e)
        {
            this.RaiseViewTestResultsDetailsForTestMonitorEvent();
        }

        private void TestPassListMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ItemsControl.ContainerFromElement(testPassList, e.OriginalSource as DependencyObject) is ListViewItem &&
                testPassList.SelectedItem != null)
            {
                this.RaiseViewTestResultsDetailsForTestMonitorEvent();
            }
        }

        private void ResumeClick(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Resume");
        }

        private void PauseClick(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Pause");
        }

        private void StopClick(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Stop");
        }

        private void SendMail(object sender, RoutedEventArgs e)
        {
            OfficeHelper.SendMail(testPassList.ItemsSource as ICollectionView, -1);
        }

        private void ColumnHeaderClick(object sender, RoutedEventArgs e)
        {
            GridViewColumnHeader header = e.OriginalSource as GridViewColumnHeader;
            if (header == null || header.Column == null)
            {
                return;
            }

            string property = this.GetSortProperty(header.Column);
            if (property == null)
            {
                return;
            }

            ListSortDirection direction = this.sortProperty == property && this.sortDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;

            this.sortProperty = property;
            this.sortDirection = direction;
            testPassList.Items.SortDescriptions.Clear();
            testPassList.Items.SortDescriptions.Add(new SortDescription(property, direction));
        }

        private string GetSortProperty(GridViewColumn column)
        {
            if (column == this.ResultColumn) return "State";
            if (column == this.NameColumn) return "Name";
            if (column == this.RerunColumn) return "RerunTimes";
            if (column == this.ClientColumn) return "ClientMachineName";
            if (column == this.ClientInfoColumn) return "ClientMachineInfo";
            if (column == this.DurationColumn) return "Duration";
            if (column == this.StartTimeColumn) return "StartTime";
            if (column == this.EndTimeColumn) return "EndTime";
            if (column == this.ErrorMessageColumn) return "BriefErrorMessage";
            return null;
        }
    }
}
