using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace DriveSyncService
{
    [RunInstaller(true)]
    public class ProjectInstaller : Installer // Change base class to Installer
    {
        private ServiceProcessInstaller processInstaller;
        private ServiceInstaller serviceInstaller;

        public ProjectInstaller()
        {
            processInstaller = new ServiceProcessInstaller();
            serviceInstaller = new ServiceInstaller();

            // Set the account type under which the service will run
            processInstaller.Account = ServiceAccount.LocalSystem;

            // Set the service properties
            serviceInstaller.ServiceName = "DriveSync";
            serviceInstaller.DisplayName = "Drive Sync";
            serviceInstaller.StartType = ServiceStartMode.Automatic;
            serviceInstaller.Description = "A service that synchronizes files between two drives.";
            
            // Add installers to collection
            Installers.Add(processInstaller);
            Installers.Add(serviceInstaller);
        }
    }
}