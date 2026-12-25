//-------------------------------------------------------------------------------------------------
// <copyright file="TestMachinesViewModel.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.ViewModels
{
    using TestRunner.Models;
    using TestRunner.Utilities;

    /// <summary>
    /// Test machines view model
    /// </summary>
    public class TestMachinesViewModel
    {
        /// <summary>
        /// Initializes a new instance of the TestMachinesViewModel class
        /// </summary>
        public TestMachinesViewModel()
        {
            ClientsModel = new ObservableCollectionWrapper<TestMachine>();
            var displayNames = TestMachineTreeViewHelper.LoadDisplayNames();
            var ipAddresses = TestMachineTreeViewHelper.LoadIPAddresses();
            var connectionSettings = TestMachineTreeViewHelper.LoadConnectionSettings();
            foreach (var testMachine in TestMachineTreeViewHelper.LoadSettings())
            {
                string displayName;
                string ipAddress;
                string[] connection;
                displayNames.TryGetValue(testMachine, out displayName);
                ipAddresses.TryGetValue(testMachine, out ipAddress);
                connectionSettings.TryGetValue(testMachine, out connection);
                ClientsModel.Add(new TestMachine()
                {
                    Name = testMachine,
                    DisplayName = displayName,
                    IPAddress = ipAddress,
                    Domain = connection == null ? null : connection[0],
                    UserName = connection == null ? null : connection[1],
                    RdpPort = connection == null ? null : connection[2],
                    Password = connection == null ? null : connection[3],
                    Tag = "Machine",
                    State = TestMachineState.Disconnected
                });
            }

            this.TestMachinesModel = new ObservableCollectionWrapper<TestMachine>
            {
                new TestMachine 
                { 
                    Name = "Client Machines", 
                    Tag = "Root",
                    State = TestMachineState.NotSet,
                    IsNodeExpanded = true,
                    Children = ClientsModel
                }
            };
        }


        /// <summary>
        /// Gets or sets observable machine list
        /// </summary>
        public ObservableCollectionWrapper<TestMachine> TestMachinesModel { get; set; }

        /// <summary>
        /// Gets or sets the data source
        /// </summary>
        public static ObservableCollectionWrapper<TestMachine> ClientsModel { get; set; }
    }
}
