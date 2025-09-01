using System;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;

namespace DriveSyncService
{
    public partial class DriveSyncService : ServiceBase
    {
        private FileSystemWatcher watcher;
        private readonly string sourceRoot = @"F:\";
        private readonly string targetRoot = @"G:\";
        private EventLog eventLog;

        public DriveSyncService()
        {
            InitializeComponent();
            this.ServiceName = "DriveSyncService";

            string source = "DriveSyncService";
            string logName = "Application";
            eventLog = new EventLog();

            if (!EventLog.SourceExists(source))
            {
                EventLog.CreateEventSource(source, logName);
            }
            eventLog.Source = source;
            eventLog.Log = logName;
        }

        protected override void OnStart(string[] args)
        {
            watcher = new FileSystemWatcher(sourceRoot)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
                Filter = "" // Watch all files and folders
            };

            watcher.Created += OnChanged;
            watcher.Changed += OnChanged;
            watcher.Deleted += OnDeleted;
            watcher.Renamed += OnRenamed;

            watcher.EnableRaisingEvents = true;
            Log("DriveSyncService started.");
        }

        protected override void OnStop()
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
            Log("DriveSyncService stopped.");
        }

        private void OnChanged(object sender, FileSystemEventArgs e)
        {
            Log($"OnChanged event: {e.ChangeType} - {e.FullPath}");

            string relativePath = GetRelativePath(sourceRoot, e.FullPath);
            string targetPath = Path.Combine(targetRoot, relativePath);

            try
            {
                if (File.Exists(e.FullPath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
                    File.Copy(e.FullPath, targetPath, true);
                    Log($"Copied/Updated file: {relativePath}");
                }
                else if (Directory.Exists(e.FullPath))
                {
                    // Create the directory if it doesn't exist in the target
                    if (!Directory.Exists(targetPath))
                    {
                        Directory.CreateDirectory(targetPath);
                        Log($"Created directory: {relativePath}");
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"Error syncing {relativePath}: {ex.Message}");
            }
        }

        private void OnDeleted(object sender, FileSystemEventArgs e)
        {
            string relativePath = GetRelativePath(sourceRoot, e.FullPath);
            string targetPath = Path.Combine(targetRoot, relativePath);

            try
            {
                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                    Log($"Deleted file: {relativePath}");
                }
                else if (Directory.Exists(targetPath))
                {
                    Directory.Delete(targetPath, true);
                    Log($"Deleted directory: {relativePath}");
                }
            }
            catch (Exception ex)
            {
                Log($"Error deleting {relativePath}: {ex.Message}");
            }
        }

        private void OnRenamed(object sender, RenamedEventArgs e)
        {
            string oldRelative = GetRelativePath(sourceRoot, e.OldFullPath);
            string newRelative = GetRelativePath(sourceRoot, e.FullPath);
            string oldTarget = Path.Combine(targetRoot, oldRelative);
            string newTarget = Path.Combine(targetRoot, newRelative);

            try
            {
                if (File.Exists(oldTarget))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(newTarget));
                    File.Move(oldTarget, newTarget);
                    Log($"Renamed file: {oldRelative} -> {newRelative}");
                }
                else if (Directory.Exists(oldTarget))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(newTarget));
                    Directory.Move(oldTarget, newTarget);
                    Log($"Renamed directory: {oldRelative} -> {newRelative}");
                }
            }
            catch (Exception ex)
            {
                Log($"Error renaming {oldRelative}: {ex.Message}");
            }
        }

        private void Log(string message)
        {
            eventLog.WriteEntry(message);
        }

        // .NET Framework 4.8.1 does not have Path.GetRelativePath, so implement it:
        private string GetRelativePath(string basePath, string fullPath)
        {
            if (!basePath.EndsWith(Path.DirectorySeparatorChar.ToString()))
                basePath += Path.DirectorySeparatorChar;
            Uri baseUri = new Uri(basePath);
            Uri fullUri = new Uri(fullPath);
            return Uri.UnescapeDataString(baseUri.MakeRelativeUri(fullUri).ToString().Replace('/', Path.DirectorySeparatorChar));
        }
        
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeWatcher();
            }
            base.Dispose(disposing);
        }

        private void DisposeWatcher()
        {
            if (watcher == null) { return; }

            watcher.EnableRaisingEvents = false;

            watcher.Created -= OnChanged;
            watcher.Changed -= OnChanged;
            watcher.Deleted -= OnDeleted;
            watcher.Renamed -= OnRenamed;

            watcher.Dispose();
            watcher = null;
        }
    }
}