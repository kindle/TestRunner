//-------------------------------------------------------------------------------------------------
// <copyright file="TestMachine.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.Models
{
    using System.Collections.ObjectModel;

    /// <summary>
    /// Test machine
    /// </summary>
    public class TestMachine : TestBase
    {
        /// <summary>
        /// Machine name
        /// </summary>
        private string name;

        /// <summary>
        /// Machine tag
        /// </summary>
        private string tag;

        /// <summary>
        /// Test machine state
        /// </summary>
        private TestMachineState state;

        /// <summary>
        /// Is node expanded, default is expanded for the root, only root use this for now.
        /// </summary>
        private bool isNodeExpanded;

        /// <summary>
        /// Is node checked, default is not checked, only checked clients can run tests
        /// </summary>
        private bool isChecked;

        /// <summary>
        /// Is test bits updated, set it True, default is False
        /// </summary>
        public bool IsTestBitsUpdated;

        /// <summary>
        /// Gets or sets machine name
        /// </summary>
        public string Name
        {
            get
            {
                return this.name;
            }

            set
            {
                this.name = value; 
                this.OnPropertyChanged("Name");
                this.OnPropertyChanged("TreeName");
            }
        }

        /// <summary>
        /// Machine display name
        /// </summary>
        private string displayName;

        private string ipAddress;

        /// <summary>
        /// Gets or sets machine display name
        /// </summary>
        public string DisplayName
        {
            get
            {
                return this.displayName;
            }

            set
            {
                this.displayName = value;
                this.OnPropertyChanged("DisplayName");
                this.OnPropertyChanged("TreeName");
            }
        }

        public string IPAddress
        {
            get
            {
                return this.ipAddress;
            }

            set
            {
                this.ipAddress = value;
                this.OnPropertyChanged("IPAddress");
            }
        }

        private string domain;

        private string userName;

        private string password;

        private string rdpPort;

        /// <summary>
        /// Gets or sets the remote desktop logon domain
        /// </summary>
        public string Domain
        {
            get { return this.domain; }
            set { this.domain = value; this.OnPropertyChanged("Domain"); }
        }

        /// <summary>
        /// Gets or sets the remote desktop logon user name
        /// </summary>
        public string UserName
        {
            get { return this.userName; }
            set { this.userName = value; this.OnPropertyChanged("UserName"); }
        }

        /// <summary>
        /// Gets or sets the remote desktop logon password
        /// </summary>
        public string Password
        {
            get { return this.password; }
            set { this.password = value; this.OnPropertyChanged("Password"); }
        }

        /// <summary>
        /// Gets or sets the remote desktop port, empty to detect it automatically
        /// </summary>
        public string RdpPort
        {
            get { return this.rdpPort; }
            set { this.rdpPort = value; this.OnPropertyChanged("RdpPort"); }
        }

        /// <summary>
        /// Gets the name shown in the tree view
        /// </summary>
        public string TreeName
        {
            get
            {
                return string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;
            }
        }

        /// <summary>
        /// Gets or sets machine tag
        /// [Root, Machine] tbd: change to enum later
        /// </summary>
        public string Tag
        {
            get
            {
                return this.tag;
            }

            set
            {
                this.tag = value;
                this.OnPropertyChanged("Tag");
            }
        }

        /// <summary>
        /// Gets or sets test machine state
        /// </summary>
        public TestMachineState State
        {
            get
            {
                return this.state;
            }

            set
            {
                this.state = value; 
                this.OnPropertyChanged("State");
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the node is expanded
        /// </summary>
        public bool IsNodeExpanded
        {
            get
            {
                return this.isNodeExpanded;
            }

            set
            {
                this.isNodeExpanded = value; 
                this.OnPropertyChanged("IsNodeExpanded");
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the node is checked
        /// </summary>
        public bool IsChecked
        {
            get
            {
                return this.isChecked;
            }

            set
            {
                this.isChecked = value;
                this.OnPropertyChanged("IsChecked");
            }
        }

        /// <summary>
        /// Gets or sets clients collection
        /// </summary>
        public ObservableCollection<TestMachine> Children { get; set; }
    }
}
