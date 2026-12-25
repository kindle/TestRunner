//-------------------------------------------------------------------------------------------------
// <copyright file="StartPage.xaml.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace TestRunner.Views
{
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Documents;

    using Microsoft.Win32;

    using TestRunner.Utilities;
    using TestRunner.ViewModels;

    /// <summary>
    /// Interaction logic for StartPage.xaml
    /// </summary>
    public partial class StartPage : UserControl, INotifyPropertyChanged
    {
        private const int RecentProjectsPreviewCount = 3;
        private bool showAllRecentProjects;

        /// <summary>
        /// Register routed event for load tests
        /// </summary>
        public static readonly RoutedEvent LoadTestsEvent = EventManager.RegisterRoutedEvent(
            "LoadTests",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(StartPage));

        /// <summary>
        /// Register routed event for new project
        /// </summary>
        public static readonly RoutedEvent NewProjectEvent = EventManager.RegisterRoutedEvent(
            "NewProject",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(StartPage));

        /// <summary>
        /// Register routed event for open project
        /// </summary>
        public static readonly RoutedEvent OpenProjectEvent = EventManager.RegisterRoutedEvent(
            "OpenProject",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(StartPage));

        /// <summary>
        /// Register routed event for create server
        /// </summary>
        public static readonly RoutedEvent CreateServerEvent = EventManager.RegisterRoutedEvent(
            "CreateServer",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(StartPage));

        /// <summary>
        /// Register routed event for open .trx file
        /// </summary>
        public static readonly RoutedEvent OpenTrxEvent = EventManager.RegisterRoutedEvent(
            "OpenTrx",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(StartPage));

        /// <summary>
        /// Initializes a new instance of the StartPage class
        /// </summary>
        public StartPage()
        {
            this.RecentTestBits = new ObservableCollection<RecentTestBit>(
                SettingsHelper.LoadRecentTestBitPaths()
                    .Select(path => new RecentTestBit(Path.GetFileName(path), path)));
            this.VisibleRecentTestBits = new ObservableCollection<RecentTestBit>(
                this.RecentTestBits.Take(RecentProjectsPreviewCount));

            this.InitializeComponent();
            var r = new Random();
            this.TopRightImage.Source = new BitmapImage(new Uri(string.Format("/Resources/StartPageTopRight{0}.png", r.Next(0, 4)), UriKind.Relative));
        }

        public ObservableCollection<RecentTestBit> RecentTestBits { get; private set; }

        public ObservableCollection<RecentTestBit> VisibleRecentTestBits { get; private set; }

        public event PropertyChangedEventHandler PropertyChanged;

        public Visibility RecentSectionVisibility
        {
            get { return this.RecentTestBits != null && this.RecentTestBits.Count > 0 ? Visibility.Visible : Visibility.Collapsed; }
        }

        public Visibility MoreRecentProjectsVisibility
        {
            get { return this.RecentTestBits != null && this.RecentTestBits.Count > RecentProjectsPreviewCount ? Visibility.Visible : Visibility.Collapsed; }
        }

        public string MoreRecentProjectsText
        {
            get { return this.showAllRecentProjects ? "Show less" : "More ..."; }
        }

        public void AddRecentTestBit(string path)
        {
            string fullPath = Path.GetFullPath(path);
            RecentTestBit existing = this.RecentTestBits.FirstOrDefault(
                item => string.Equals(item.Path, fullPath, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                this.RecentTestBits.Remove(existing);
            }

            this.RecentTestBits.Insert(0, new RecentTestBit(Path.GetFileName(fullPath), fullPath));

            SettingsHelper.SaveRecentTestBitPaths(this.RecentTestBits.Select(item => item.Path));
            this.RefreshVisibleRecentTestBits();
            this.OnPropertyChanged("RecentSectionVisibility");
            this.OnPropertyChanged("MoreRecentProjectsVisibility");
        }

        private void MoreRecentProjectsClick(object sender, RoutedEventArgs e)
        {
            this.showAllRecentProjects = !this.showAllRecentProjects;
            this.RefreshVisibleRecentTestBits();
            this.OnPropertyChanged("MoreRecentProjectsText");
            this.OnPropertyChanged("MoreRecentProjectsVisibility");
        }

        private void RefreshVisibleRecentTestBits()
        {
            this.VisibleRecentTestBits.Clear();
            IEnumerable<RecentTestBit> items = this.showAllRecentProjects
                ? this.RecentTestBits
                : this.RecentTestBits.Take(RecentProjectsPreviewCount);
            foreach (RecentTestBit item in items)
            {
                this.VisibleRecentTestBits.Add(item);
            }
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = this.PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        /// <summary>
        /// Load tests
        /// </summary>
        public event RoutedEventHandler LoadTests
        {
            add { this.AddHandler(LoadTestsEvent, value); }
            remove { this.RemoveHandler(LoadTestsEvent, value); }
        }

        /// <summary>
        /// New project
        /// </summary>
        public event RoutedEventHandler NewProject
        {
            add { this.AddHandler(NewProjectEvent, value); }
            remove { this.RemoveHandler(NewProjectEvent, value); }
        }

        /// <summary>
        /// Open project
        /// </summary>
        public event RoutedEventHandler OpenProject
        {
            add { this.AddHandler(OpenProjectEvent, value); }
            remove { this.RemoveHandler(OpenProjectEvent, value); }
        }

        /// <summary>
        /// Create server
        /// </summary>
        public event RoutedEventHandler CreateServer
        {
            add { this.AddHandler(CreateServerEvent, value); }
            remove { this.RemoveHandler(CreateServerEvent, value); }
        }

        /// <summary>
        /// Open .trx
        /// </summary>
        public event RoutedEventHandler OpenTrx
        {
            add { this.AddHandler(OpenTrxEvent, value); }
            remove { this.RemoveHandler(OpenTrxEvent, value); }
        }

        /// <summary>
        /// Raise load tests event
        /// </summary>
        public void RaiseLoadTestsEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(LoadTestsEvent);
            this.RaiseEvent(newEventArgs);
        }

        /// <summary>
        /// Raise new project event
        /// </summary>
        public void RaiseNewProjectEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(NewProjectEvent);
            this.RaiseEvent(newEventArgs);
        }

        /// <summary>
        /// Raise open project event
        /// </summary>
        public void RaiseOpenProjectEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(OpenProjectEvent);
            this.RaiseEvent(newEventArgs);
        }

        /// <summary>
        /// Raise create server event
        /// </summary>
        public void RaiseCreateServerEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(CreateServerEvent);
            this.RaiseEvent(newEventArgs);
        }

        /// <summary>
        /// Raise open .trx event
        /// </summary>
        public void RaiseOpenTrxEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(OpenTrxEvent);
            this.RaiseEvent(newEventArgs);
        }

        /// <summary>
        /// Load tests
        /// </summary>
        /// <param name="sender">Sender object</param>
        /// <param name="e">Request navigate event args</param>
        private void LoadTestsClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = "CodedUI Dll|*.dll" + "|Python Project|pytest.ini" + "|Python File|*.py" + "|All Files|*.*";

            if (d.ShowDialog() == true)
            {
                this.LoadTestBits(d.FileName);
            }
        }

        private void RecentTestBitClick(object sender, RoutedEventArgs e)
        {
            RecentTestBit recentTestBit = (sender as Hyperlink)?.DataContext as RecentTestBit;
            if (recentTestBit != null)
            {
                this.LoadTestBits(recentTestBit.Path);
            }
        }

        private void RemoveRecentTestBitClick(object sender, RoutedEventArgs e)
        {
            RecentTestBit recentTestBit = (sender as Button)?.DataContext as RecentTestBit;
            if (recentTestBit == null)
            {
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                Window.GetWindow(this),
                string.Format("Remove '{0}' from Recent?\n\nThe file will not be deleted.\n{1}", recentTestBit.Name, recentTestBit.Path),
                "Remove Recent Item",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);
            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            this.RecentTestBits.Remove(recentTestBit);
            SettingsHelper.SaveRecentTestBitPaths(this.RecentTestBits.Select(item => item.Path));
            this.RefreshVisibleRecentTestBits();
            this.OnPropertyChanged("RecentSectionVisibility");
            this.OnPropertyChanged("MoreRecentProjectsVisibility");
        }

        private void LoadTestBits(string path)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(
                    string.Format("The test bits file could not be found:\n{0}", path),
                    "Test Bits Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            TestCasesViewModel.SourceTestDllUrl = path;
            this.AddRecentTestBit(path);
            this.RaiseLoadTestsEvent();
        }

        /// <summary>
        /// New project 
        /// </summary>
        /// <param name="sender">Sender object</param>
        /// <param name="e">Request navigate event args</param>
        private void NewProjectClick(object sender, RoutedEventArgs e)
        {
            this.RaiseNewProjectEvent();
        }

        /// <summary>
        /// Open project 
        /// </summary>
        /// <param name="sender">Sender object</param>
        /// <param name="e">Request navigate event args</param>
        private void OpenProjectClick(object sender, RoutedEventArgs e)
        {
            this.RaiseOpenProjectEvent();
        }

        /// <summary>
        /// Create server
        /// </summary>
        /// <param name="sender">Sender object</param>
        /// <param name="e">Request navigate event args</param>
        private void CreateServerClick(object sender, RoutedEventArgs e)
        {
            this.RaiseCreateServerEvent();
        }

        /// <summary>
        /// Open .trx file 
        /// </summary>
        /// <param name="sender">Sender object</param>
        /// <param name="e">Request navigate event args</param>
        private void OpenTrxClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = "TRX File|*.trx" + "|All Files|*.*";

            if (d.ShowDialog() == true)
            {
                TestCasesViewModel.SourceTrxFileUrl = d.FileName;
                this.RaiseOpenTrxEvent();
            }
        }
    }

    public class RecentTestBit
    {
        public RecentTestBit(string name, string path)
        {
            this.Name = name;
            this.Path = path;
        }

        public string Name { get; private set; }

        public string Path { get; private set; }
    }
}
